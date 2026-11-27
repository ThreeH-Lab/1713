using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Shows one picture by file name. When no file of that name exists in Art/Final or
    /// Art/Placeholder, shows a plain colored box with the file name written on it.
    /// </summary>
    public sealed class ArtSlot : MonoBehaviour
    {
        [SerializeField] ContentCatalog catalog;
        [SerializeField] Image image;
        [SerializeField] TMP_Text label;

        /// <summary>Image name currently shown, or null when hidden.</summary>
        public string CurrentName { get; private set; }

        /// <summary>True when the current picture is the stand-in box, not a real file.</summary>
        public bool IsStandIn { get; private set; }

        /// <summary>True when the current picture comes from Art/Final.</summary>
        public bool IsFinal { get; private set; }

        public void Show(string imageName)
        {
            if (string.IsNullOrEmpty(imageName))
            {
                Hide();
                return;
            }

            CurrentName = imageName;
            bool isFinal = false;
            var sprite = catalog != null ? catalog.FindSprite(imageName, out isFinal) : null;
            IsStandIn = sprite == null;
            IsFinal = isFinal;
            image.sprite = sprite;
            image.color = IsStandIn ? StandInColor(imageName) : Color.white;
            label.gameObject.SetActive(IsStandIn);
            label.text = imageName;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            CurrentName = null;
            IsStandIn = false;
            IsFinal = false;
            gameObject.SetActive(false);
        }

        // Same name, same muted color, so each stand-in is recognizable.
        static Color StandInColor(string imageName)
        {
            uint hash = 2166136261;
            foreach (char c in imageName) hash = (hash ^ c) * 16777619;
            return Color.HSVToRGB((hash % 360) / 360f, 0.28f, 0.42f);
        }
    }
}
