using System;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>
    /// A sheet of paper on a puzzle board: caption, picture, and the words written on it.
    /// Either something to compare against (not pressable) or one of the options.
    /// </summary>
    public sealed class PaperCard : MonoBehaviour
    {
        [SerializeField] ArtSlot picture;
        [SerializeField] TMP_Text caption;
        [SerializeField] TMP_Text writing;
        [SerializeField] Image captionBack;
        [SerializeField] Button button;
        [SerializeField] Color optionColor = new Color(0.184f, 0.365f, 0.549f);
        [SerializeField] Color referenceColor = new Color(0.133f, 0.176f, 0.259f);

        Action onPress;

        public string Caption => caption.text;
        public string PictureName => picture.CurrentName;
        public bool PictureIsStandIn => picture.IsStandIn;
        /// <summary>True when the picture comes from Art/Final. Its writing is then part of the picture.</summary>
        public bool PictureIsFinal => picture.IsFinal;
        /// <summary>The words shown on the paper. Empty when the picture already carries them.</summary>
        public string Writing => writing.gameObject.activeSelf ? writing.text : "";
        /// <summary>True when the words on the paper lean.</summary>
        public bool WritingSlanted => (writing.fontStyle & FontStyles.Italic) != 0;
        public bool Pressable => button.interactable;

        /// <summary>pressed is null for a paper that is only there to compare against.</summary>
        public void Setup(string label, string image, string text, bool slant, Action pressed)
        {
            onPress = pressed;
            caption.text = label;
            captionBack.color = pressed != null ? optionColor : referenceColor;
            picture.Show(image);

            // Final art has the handwriting drawn in. Placeholder art leaves room for these words.
            writing.text = text;
            writing.fontStyle = slant ? FontStyles.Italic : FontStyles.Normal;
            writing.gameObject.SetActive(!string.IsNullOrEmpty(text) && !picture.IsFinal);

            button.interactable = pressed != null;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Press);
        }

        public void Press()
        {
            if (button.interactable) onPress?.Invoke();
        }
    }
}
