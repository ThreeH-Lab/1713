using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>One card of a match_pairs puzzle. A linked card carries the number of its pair.</summary>
    public sealed class MatchCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text label;
        [SerializeField] GameObject badge;
        [SerializeField] TMP_Text badgeText;
        [SerializeField] GameObject highlight;

        Action onPress;

        public string Text => label.text;
        /// <summary>The pair number shown on the card, or "" when it is not linked.</summary>
        public string Badge => badge.activeSelf ? badgeText.text : "";
        public bool IsSelected => highlight.activeSelf;

        public void Setup(string text, Action pressed)
        {
            onPress = pressed;
            label.text = text;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Press);
        }

        public void Show(string pairNumber, bool selected)
        {
            badge.SetActive(pairNumber != "");
            badgeText.text = pairNumber;
            highlight.SetActive(selected);
        }

        public void Press() => onPress?.Invoke();
    }
}
