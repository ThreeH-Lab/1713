using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Shows that the pointer is on a button: it grows a little and a pale veil lies over it.
    /// The veil is a sheet of its own, so whatever colour the button has at the moment (picked,
    /// dimmed, amber) is left alone. A button that cannot be pressed does not respond.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class HoverTint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        /// <summary>Whether a pale sheet is laid over the button. Off for a hotspot, whose area is not a button face.</summary>
        [SerializeField] bool veil = true;
        /// <summary>What grows: the button itself, or a part of it (a hotspot's name tag). None means nothing grows.</summary>
        [SerializeField] RectTransform grow;
        [SerializeField] float scale = 1.04f;
        /// <summary>Pale on a dark button. On paper a pale veil would not show, so a sheet's parts use amber.</summary>
        [SerializeField] Color veilColor = new Color(1f, 1f, 1f, 0.12f);

        const string VeilName = "Hover";
        GameObject sheet;

        public bool Hovered { get; private set; }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!GetComponent<Button>().interactable) return;
            Hovered = true;
            Apply();
            UiSound.Play?.Invoke(HoverSound);
        }

        /// <summary>The sounds of a button: a breath when the pointer comes onto it, a click as it goes down.</summary>
        public const string HoverSound = "ui_hover", PressSound = "ui_click";

        // On the press, not the release: the sound has to land with the finger.
        public void OnPointerDown(PointerEventData eventData)
        {
            if (GetComponent<Button>().interactable) UiSound.Play?.Invoke(PressSound);
        }

        public void OnPointerExit(PointerEventData eventData) => Clear();

        // A button hidden while the pointer is on it never hears the pointer leave.
        void OnDisable() => Clear();

        void Clear()
        {
            Hovered = false;
            Apply();
        }

        void Apply()
        {
            if (grow != null) grow.localScale = Hovered ? Vector3.one * scale : Vector3.one;
            if (!veil) return;
            if (Hovered && sheet == null) sheet = MakeSheet();
            if (sheet != null) sheet.SetActive(Hovered);
        }

        // Under the label, over the button's own face, in the same shape as the face.
        GameObject MakeSheet()
        {
            var go = new GameObject(VeilName, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.SetAsFirstSibling();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = veilColor;
            var face = GetComponent<Image>();
            if (face != null)
            {
                image.sprite = face.sprite;
                image.type = face.type;
            }
            return go;
        }
    }
}
