using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>A short notice at the top of the scene that goes away by itself.</summary>
    public sealed class Toast : MonoBehaviour
    {
        [SerializeField] GameObject box;
        [SerializeField] TMP_Text label;
        [SerializeField] float seconds = 2.5f;

        float remaining;

        public bool IsVisible => box.activeSelf;
        public string Text => label.text;
        /// <summary>How many notices have been shown since the game started.</summary>
        public int ShownCount { get; private set; }

        public void Show(string text)
        {
            label.text = text;
            remaining = seconds;
            ShownCount++;
            box.SetActive(true);
        }

        public void Hide() => box.SetActive(false);

        public void ResetCount() => ShownCount = 0;

        void Update()
        {
            if (!box.activeSelf) return;
            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0f) Hide();
        }
    }
}
