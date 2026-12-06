using System;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Explore
{
    /// <summary>
    /// One spot on the background that can be pressed. Its name tag is always visible.
    /// A spot where a person stands shows that person's picture instead of the pale box.
    /// </summary>
    public sealed class HotspotButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image fill;
        [SerializeField] Image tagImage;
        [SerializeField] TMP_Text label;
        [SerializeField] ArtSlot figure;

        Action onPress;

        public string Id { get; private set; }
        public string Label => label.text;
        /// <summary>True when the player has pressed this spot before; the tag is dimmed.</summary>
        public bool Seen { get; private set; }
        /// <summary>Picture of the person standing here, or null when nobody is.</summary>
        public string Figure => figure.CurrentName;

        public void Setup(HotspotDef def, bool seen, string figureName, Action pressed)
        {
            Id = def.id;
            Seen = seen;
            onPress = pressed;
            label.text = def.label;

            // rect is left, top, width, height as fractions of the background.
            var rt = (RectTransform)transform;
            float left = def.rect[0], top = def.rect[1], width = def.rect[2], height = def.rect[3];
            rt.anchorMin = new Vector2(left, 1f - (top + height));
            rt.anchorMax = new Vector2(left + width, 1f - top);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            bool person = !string.IsNullOrEmpty(figureName);
            figure.Show(figureName);
            // A person needs no box around them. Their name tag sits at their waist, off the face.
            fill.color = new Color(1f, 1f, 1f, person ? 0f : seen ? 0.05f : 0.16f);
            var tagRect = tagImage.rectTransform;
            tagRect.anchorMin = tagRect.anchorMax = tagRect.pivot = person ? new Vector2(0.5f, 0f) : new Vector2(0f, 1f);
            tagRect.anchoredPosition = person ? new Vector2(0f, 20f) : Vector2.zero;
            var tagColor = tagImage.color;
            tagColor.a = seen ? 0.45f : 1f;
            tagImage.color = tagColor;
            label.alpha = seen ? 0.55f : 1f;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Press);
        }

        public void Press() => onPress?.Invoke();
    }
}
