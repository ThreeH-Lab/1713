using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>
    /// A card of a fill_blanks puzzle: either a blank inside a sentence or a word to put in one.
    /// </summary>
    public sealed class FillCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text label;
        [SerializeField] GameObject highlight;

        Action onPress;

        /// <summary>The word on the card. Empty for a blank nothing has been put in.</summary>
        public string Text => label.text;
        public bool IsSelected => highlight.activeSelf;

        public void Setup(string text, Action pressed)
        {
            onPress = pressed;
            Show(text, false);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Press);
        }

        public void Show(string text, bool selected)
        {
            label.text = text;
            highlight.SetActive(selected);
        }

        public void Press() => onPress?.Invoke();
    }
}
