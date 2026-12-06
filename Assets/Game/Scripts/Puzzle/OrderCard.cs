using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>One place in the row of an order_cards puzzle, showing the card that lies there now.</summary>
    public sealed class OrderCard : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text positionText;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text noteText;
        [SerializeField] GameObject highlight;

        Action onPress;

        public string Title => titleText.text;
        public string Note => noteText.text;
        public string Position => positionText.text;
        public bool IsSelected => highlight.activeSelf;

        public void Setup(int position, Action pressed)
        {
            onPress = pressed;
            positionText.text = position.ToString();
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Press);
        }

        public void Show(string title, string note, bool selected)
        {
            titleText.text = title;
            noteText.text = note;
            highlight.SetActive(selected);
        }

        public void Press() => onPress?.Invoke();
    }
}
