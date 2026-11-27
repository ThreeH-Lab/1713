using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>One area of a picture that can be pressed. Its name tag is always visible.</summary>
    public sealed class RegionButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text label;

        Action onPress;

        public string Label => label.text;

        /// <summary>rect is left, top, width, height as fractions of the picture.</summary>
        public void Setup(string name, float[] rect, Action pressed)
        {
            onPress = pressed;
            label.text = name;

            var rt = (RectTransform)transform;
            float left = rect[0], top = rect[1], width = rect[2], height = rect[3];
            rt.anchorMin = new Vector2(left, 1f - (top + height));
            rt.anchorMax = new Vector2(left + width, 1f - top);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Press);
        }

        public void Press() => onPress?.Invoke();
    }
}
