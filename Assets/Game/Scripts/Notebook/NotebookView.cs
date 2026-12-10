using System;
using System.Collections.Generic;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;

namespace Game.Notebook
{
    /// <summary>
    /// The notebook: a panel over the scene that lists the evidence as cards, and the
    /// count on the status bar button.
    /// </summary>
    public sealed class NotebookView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] RectTransform list;
        [SerializeField] EvidenceCard template;
        [SerializeField] GameObject emptyNote;
        [SerializeField] TMP_Text countLabel;
        [SerializeField] TMP_Text hint;

        readonly List<EvidenceCard> cards = new List<EvidenceCard>();
        readonly List<EvidenceCard> insightCards = new List<EvidenceCard>();

        /// <summary>True when the open cards carry a button that joins two of them.</summary>
        public bool Linking { get; private set; }
        /// <summary>What the player has worked out by joining evidence, as shown after the cards.</summary>
        public IEnumerable<string> Insights { get { foreach (var c in insightCards) yield return c.Description; } }
        public string Hint => hint != null ? hint.text : "";

        public void SetHint(string text)
        {
            if (hint != null) hint.text = text;
        }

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
        /// Opens the panel with the evidence the player holds, in the order it was found.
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
            foreach (string id in state.evidence)
            {
                var evidence = data.FindEvidence(id);
                if (evidence == null) continue;
                var card = Instantiate(template, list);
                card.gameObject.name = id;
                card.gameObject.SetActive(true);
                string captured = id;
                card.Setup(evidence, press != null ? () => press(captured) : (Action)null, Presenting ? UiText.Present : UiText.Link);
                cards.Add(card);
            }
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
            panel.SetActive(true);
        }

        public void Close()
        {
            Presenting = false;
            Linking = false;
            panel.SetActive(false);
        }

        void Clear()
        {
            foreach (var card in cards)
                if (card != null) UiUtil.Kill(card.gameObject);
            cards.Clear();
            foreach (var card in insightCards)
                if (card != null) UiUtil.Kill(card.gameObject);
            insightCards.Clear();
        }
    }
}
