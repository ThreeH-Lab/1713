using System;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Explore
{
    /// <summary>One spot on the background that can be pressed. Its name tag is always visible.</summary>
    public sealed class HotspotButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image fill;
        [SerializeField] Image tagImage;
        [SerializeField] TMP_Text label;

        Action onPress;

        public string Id { get; private set; }
        public string Label => label.text;
        /// <summary>True when the player has pressed this spot before; the tag is dimmed.</summary>
        public bool Seen { get; private set; }

        public void Setup(HotspotDef def, bool seen, Action pressed)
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

            fill.color = new Color(1f, 1f, 1f, seen ? 0.05f : 0.16f);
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
