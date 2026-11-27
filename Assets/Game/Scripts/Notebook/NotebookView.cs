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

        readonly List<EvidenceCard> cards = new List<EvidenceCard>();

        public bool IsOpen => panel.activeSelf;
        public IReadOnlyList<EvidenceCard> Cards => cards;
        public bool EmptyNoteVisible => emptyNote.activeSelf;
        public string CountLabel => countLabel.text;

        public void SetCount(int count) => countLabel.text = string.Format(UiText.NotebookButton, count);

        /// <summary>Opens the panel with the evidence the player holds, in the order it was found.</summary>
        public void Open(ChapterData data, GameState state)
        {
            Clear();
            foreach (string id in state.evidence)
            {
                var evidence = data.FindEvidence(id);
                if (evidence == null) continue;
                var card = Instantiate(template, list);
                card.gameObject.name = id;
                card.gameObject.SetActive(true);
                card.Setup(evidence);
                cards.Add(card);
            }
            emptyNote.SetActive(cards.Count == 0);
            panel.SetActive(true);
        }

        public void Close() => panel.SetActive(false);

        void Clear()
        {
            foreach (var card in cards)
                if (card != null) UiUtil.Kill(card.gameObject);
            cards.Clear();
        }
    }
}
