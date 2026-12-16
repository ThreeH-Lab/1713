using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Notebook
{
    public enum NotebookPage
    {
        /// <summary>The evidence, as cards.</summary>
        Evidence,
        /// <summary>The questions the story has left, open and answered.</summary>
        Questions,
        /// <summary>One question, its slots, and the evidence to put into them.</summary>
        Answering,
    }

    /// <summary>One line of the questions page.</summary>
    public sealed class QuestionEntry
    {
        public QuestionDef Question;
        public bool Answered;
        public bool Past;
        /// <summary>"" per empty slot while open; the evidence names once answered.</summary>
        public List<string> Slots = new List<string>();
    }

    /// <summary>
    /// The notebook: a panel over the scene with two pages, the evidence and the questions,
    /// and the count on the status bar button.
    /// </summary>
    public sealed class NotebookView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] RectTransform list;
        [SerializeField] EvidenceCard template;
        [SerializeField] GameObject emptyNote;
        [SerializeField] TMP_Text countLabel;
        [SerializeField] TMP_Text hint;
        [SerializeField] GameObject unseenDot;
        [SerializeField] RectTransform evidenceScroll;
        [SerializeField] GameObject questionScroll;
        [SerializeField] RectTransform questionList;
        [SerializeField] QuestionCard questionTemplate;
        [SerializeField] GameObject pastHeaderTemplate;
        [SerializeField] GameObject answerHeader;
        [SerializeField] TMP_Text answerQuestion;
        [SerializeField] TMP_Text answerSlots;
        [SerializeField] TMP_Text answerMessage;
        [SerializeField] Button answerButton;
        [SerializeField] CanvasGroup answerButtonGroup;
        [SerializeField] GameObject evidenceTabMark;
        [SerializeField] GameObject questionsTabMark;
        /// <summary>How far below the top of the page the evidence list starts.</summary>
        [SerializeField] float listTop = 96f;
        /// <summary>The same while a question sits above the list.</summary>
        [SerializeField] float listTopAnswering = 316f;
        [SerializeField] float disabledAlpha = 0.4f;

        readonly List<EvidenceCard> cards = new List<EvidenceCard>();
        readonly List<EvidenceCard> insightCards = new List<EvidenceCard>();
        readonly List<QuestionCard> questionCards = new List<QuestionCard>();
        readonly List<GameObject> headers = new List<GameObject>();
        string[] slotLabels = new string[0];

        public NotebookPage Page { get; private set; }
        /// <summary>The questions as listed: open ones, the ones left from earlier chapters, then the answered.</summary>
        public IReadOnlyList<QuestionCard> Questions => questionCards;
        /// <summary>The dot on the status bar button: a question has come up that was not looked at yet.</summary>
        public bool UnseenMark => unseenDot.activeSelf;
        /// <summary>While answering: the evidence name in each slot, "" for an empty one.</summary>
        public IReadOnlyList<string> SlotLabels => slotLabels;
        public bool AnswerEnabled => answerButton.interactable;

        /// <summary>True when the open cards carry a button that joins two of them.</summary>
        public bool Linking { get; private set; }
        /// <summary>What the player has worked out by joining evidence, as shown after the cards.</summary>
        public IEnumerable<string> Insights { get { foreach (var c in insightCards) yield return c.Description; } }
        public string Hint => hint.text;

        /// <summary>The line of guidance. While answering it is shown under the question instead.</summary>
        public void SetHint(string text)
        {
            hint.text = text;
            answerMessage.text = text;
        }

        public void SetUnseen(bool on) => unseenDot.SetActive(on);

        /// <summary>Marks one card as the first of a pair. null clears every mark.</summary>
        public void SetPicked(string evidenceId)
        {
            foreach (var c in cards) c.SetPicked(evidenceId != null && c.Id == evidenceId);
        }

        public bool IsOpen => panel.activeSelf;
        /// <summary>True when the open cards carry a present button.</summary>
        public bool Presenting { get; private set; }
        public IReadOnlyList<EvidenceCard> Cards => cards;
        public bool EmptyNoteVisible => emptyNote.activeSelf;
        public string CountLabel => countLabel.text;

        public void SetCount(int count) => countLabel.text = string.Format(UiText.NotebookButton, count);

        /// <summary>
        /// Opens the evidence page with what the player holds, in the order it was found.
        /// With onPresent, every card gets a button that presents that evidence.
        /// </summary>
        public void Open(ChapterData data, GameState state, Action<string> onPresent = null,
            Action<string> onLink = null, IEnumerable<string> insights = null)
        {
            Clear();
            Presenting = onPresent != null;
            Linking = onPresent == null && onLink != null;
            SetHint("");
            var press = onPresent ?? onLink;
            AddEvidence(data, state, id => press != null ? () => press(id) : (Action)null,
                id => Presenting ? UiText.Present : UiText.Link);
            // What was worked out comes after the evidence, as cards without a picture or a button.
            if (insights != null)
                foreach (string note in insights)
                {
                    var card = Instantiate(template, list);
                    card.gameObject.name = "insight";
                    card.gameObject.SetActive(true);
                    card.Setup(new EvidenceDef { id = "", name = UiText.Insight, desc = note, image = "" });
                    insightCards.Add(card);
                }
            emptyNote.SetActive(cards.Count == 0);
            ShowPage(NotebookPage.Evidence);
        }

        /// <summary>The questions page. An open question can be pressed when onOpen is given.</summary>
        public void ShowQuestions(IEnumerable<QuestionEntry> entries, Action<string> onOpen)
        {
            Clear();
            Presenting = false;
            Linking = false;
            bool pastHeaderShown = false;
            foreach (var entry in entries)
            {
                if (entry.Past && !entry.Answered && !pastHeaderShown)
                {
                    var header = Instantiate(pastHeaderTemplate, questionList);
                    header.name = "past";
                    header.SetActive(true);
                    headers.Add(header);
                    pastHeaderShown = true;
                }
                var card = Instantiate(questionTemplate, questionList);
                card.gameObject.name = entry.Question.id;
                card.gameObject.SetActive(true);
                string id = entry.Question.id;
                card.Setup(entry.Question, entry.Answered, entry.Past, entry.Slots,
                    onOpen != null ? () => onOpen(id) : (Action)null);
                questionCards.Add(card);
            }
            emptyNote.SetActive(questionCards.Count == 0);
            ShowPage(NotebookPage.Questions);
        }

        /// <summary>
        /// One question with its slots, over the evidence. Each card carries a button that puts
        /// it into a slot, or takes it out again. The line of guidance is left as it was.
        /// </summary>
        public void ShowAnswering(ChapterData data, GameState state, QuestionDef question,
            IReadOnlyList<string> placed, Action<string> onPlace)
        {
            Clear();
            Presenting = false;
            Linking = false;
            AddEvidence(data, state, id => () => onPlace(id),
                id => placed.Contains(id) ? UiText.Unplace : UiText.Place);

            slotLabels = new string[question.answer.Count];
            for (int i = 0; i < slotLabels.Length; i++)
                slotLabels[i] = i < placed.Count ? data.FindEvidence(placed[i])?.name ?? placed[i] : "";
            answerQuestion.text = question.text;
            answerSlots.text = QuestionCard.SlotLine(slotLabels);
            bool full = placed.Count == question.answer.Count;
            answerButton.interactable = full;
            answerButtonGroup.alpha = full ? 1f : disabledAlpha;
            emptyNote.SetActive(false);
            ShowPage(NotebookPage.Answering);
        }

        public void Close()
        {
            Presenting = false;
            Linking = false;
            panel.SetActive(false);
        }

        void AddEvidence(ChapterData data, GameState state, Func<string, Action> press, Func<string, string> label)
        {
            foreach (string id in state.evidence)
            {
                var evidence = data.FindEvidence(id);
                if (evidence == null) continue;
                var card = Instantiate(template, list);
                card.gameObject.name = id;
                card.gameObject.SetActive(true);
                card.Setup(evidence, press(id), label(id));
                cards.Add(card);
            }
        }

        void ShowPage(NotebookPage page)
        {
            Page = page;
            bool questions = page == NotebookPage.Questions;
            bool answering = page == NotebookPage.Answering;
            evidenceScroll.gameObject.SetActive(!questions);
            evidenceScroll.offsetMax = new Vector2(evidenceScroll.offsetMax.x, -(answering ? listTopAnswering : listTop));
            questionScroll.SetActive(questions);
            answerHeader.SetActive(answering);
            hint.gameObject.SetActive(!answering);
            evidenceTabMark.SetActive(page == NotebookPage.Evidence);
            questionsTabMark.SetActive(!evidenceTabMark.activeSelf);
            panel.SetActive(true);
        }

        void Clear()
        {
            foreach (var card in cards)
                if (card != null) UiUtil.Kill(card.gameObject);
            cards.Clear();
            foreach (var card in insightCards)
                if (card != null) UiUtil.Kill(card.gameObject);
            insightCards.Clear();
            foreach (var card in questionCards)
                if (card != null) UiUtil.Kill(card.gameObject);
            questionCards.Clear();
            foreach (var header in headers) UiUtil.Kill(header);
            headers.Clear();
            slotLabels = new string[0];
        }
    }
}
