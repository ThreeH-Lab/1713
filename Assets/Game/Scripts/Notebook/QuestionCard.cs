using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Notebook
{
    /// <summary>
    /// One question in the notebook. While it is open it shows an empty slot for each piece of
    /// evidence the answer takes; once answered, the evidence and the answer in red pen.
    /// </summary>
    public sealed class QuestionCard : MonoBehaviour
    {
        [SerializeField] TMP_Text markText;
        [SerializeField] TMP_Text questionText;
        [SerializeField] TMP_Text slotsText;
        [SerializeField] TMP_Text noteText;
        [SerializeField] Button button;
        /// <summary>The button that says the card can be pressed. The whole card takes the press too.</summary>
        [SerializeField] Button openButton;
        [SerializeField] CanvasGroup group;
        [SerializeField] LayoutElement row;
        /// <summary>An open question needs no room for an answer; an answered one does.</summary>
        [SerializeField] float openHeight = 128f;
        [SerializeField] float answeredHeight = 200f;
        /// <summary>How faint a question left over from an earlier chapter is drawn.</summary>
        [SerializeField] float pastAlpha = 0.6f;

        Action onPress;
        string[] slots = new string[0];

        public string Id { get; private set; }
        public string Text => questionText.text;
        public bool Answered { get; private set; }
        /// <summary>True for a question left open in an earlier chapter.</summary>
        public bool Past { get; private set; }
        /// <summary>One entry per piece of evidence: "" for an empty slot, the evidence name once answered.</summary>
        public IReadOnlyList<string> Slots => slots;
        /// <summary>True when the card shows its button: the question is open and can be answered right now.</summary>
        public bool CanOpen => openButton.gameObject.activeSelf;
        public Button OpenButton => openButton;
        public string OpenLabel => openButton.GetComponentInChildren<TMP_Text>(true).text;
        /// <summary>The answer in red pen, or "" while the question is open.</summary>
        public string Note => noteText.text;

        public void Setup(QuestionDef question, bool answered, bool past, IEnumerable<string> slotLabels, Action press)
        {
            Id = question.id;
            Answered = answered;
            Past = past;
            slots = slotLabels.ToArray();
            onPress = press;

            questionText.text = question.text;
            markText.gameObject.SetActive(!answered);
            slotsText.text = SlotLine(slots);
            noteText.text = answered ? question.note : "";
            group.alpha = past && !answered ? pastAlpha : 1f;
            row.preferredHeight = answered ? answeredHeight : openHeight;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Press);
            openButton.gameObject.SetActive(!answered && press != null);
            openButton.onClick.RemoveAllListeners();
            openButton.onClick.AddListener(Press);
        }

        public void Press()
        {
            if (!Answered) onPress?.Invoke();
        }

        /// <summary>Slots side by side as they are written on the card: a name, or a blank to fill.</summary>
        public static string SlotLine(IEnumerable<string> labels) =>
            string.Join("   ", labels.Select(l => l == "" ? "[              ]" : "[ " + l + " ]"));
    }
}
