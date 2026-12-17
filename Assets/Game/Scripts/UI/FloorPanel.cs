using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The move list as the button panel of a lift: one row per floor, top floor first, with the
    /// places on that floor beside its tag. Pieces are laid out by hand inside a fixed area, so
    /// where they land does not depend on the window.
    /// </summary>
    public sealed class FloorPanel : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        /// <summary>Everything is drawn inside this, pinned to its top left corner.</summary>
        [SerializeField] RectTransform area;
        [SerializeField] TMP_Text tagTemplate;
        [SerializeField] Button placeTemplate;
        [SerializeField] Color currentFloorColor = new Color(0.890f, 0.722f, 0.400f);
        [SerializeField] Color otherFloorColor = new Color(0.663f, 0.706f, 0.776f);
        [SerializeField] Color enabledColor = new Color(0.165f, 0.224f, 0.337f);
        [SerializeField] Color disabledColor = new Color(0.106f, 0.133f, 0.192f);
        [SerializeField] float tagWidth = 150f;
        [SerializeField] float lineHeight = 64f;
        [SerializeField] float lineGap = 12f;
        [SerializeField] float floorGap = 22f;
        [SerializeField] float buttonGap = 16f;
        [SerializeField] float buttonPadding = 72f;
        /// <summary>A floor with more places than this goes on under the same tag.</summary>
        [SerializeField] int placesPerLine = 3;

        sealed class Place
        {
            public MoveOption Option;
            public RectTransform Rect;
            public float Width;
        }

        readonly List<FloorRow> rows = new List<FloorRow>();
        readonly List<Place> places = new List<Place>();
        readonly List<TMP_Text> tags = new List<TMP_Text>();
        Action<string> onPick;

        public bool IsVisible => panel.activeSelf;
        /// <summary>The floors on show, top first.</summary>
        public IReadOnlyList<FloorRow> Rows => rows;
        public RectTransform Area => area;
        /// <summary>What the floor tags say, top first.</summary>
        public IEnumerable<string> FloorTags => tags.Select(t => t.text);
        /// <summary>What the place buttons say, in the order they are drawn.</summary>
        public IEnumerable<string> PlaceLabels => places.Select(p => p.Option.Label);
        /// <summary>Every tag and button drawn, for checking where they landed.</summary>
        public IEnumerable<RectTransform> Pieces => tags.Select(t => t.rectTransform).Concat(places.Select(p => p.Rect));

        /// <summary>onPick receives the id of the place pressed. Locked places cannot be pressed.</summary>
        public void Show(IReadOnlyList<FloorRow> floors, Action<string> onPick)
        {
            Clear();
            this.onPick = onPick;
            rows.AddRange(floors);
            panel.SetActive(true);

            // Lines first, so the block can be centred in the area.
            float roomForPlaces = area.rect.width - tagWidth;
            var lines = new List<(FloorRow floor, bool first, List<Place> places)>();
            foreach (var floor in rows)
            {
                var line = new List<Place>();
                float used = 0f;
                bool first = true;
                foreach (var option in floor.Options)
                {
                    var place = MakePlace(option, roomForPlaces);
                    float needed = used + (line.Count > 0 ? buttonGap : 0f) + place.Width;
                    if (line.Count > 0 && (line.Count >= placesPerLine || needed > roomForPlaces))
                    {
                        lines.Add((floor, first, line));
                        first = false;
                        line = new List<Place>();
                        needed = place.Width;
                    }
                    line.Add(place);
                    used = needed;
                }
                lines.Add((floor, first, line));
            }

            float widest = lines.Max(l => l.places.Sum(p => p.Width) + buttonGap * Mathf.Max(0, l.places.Count - 1));
            float height = 0f;
            for (int i = 0; i < lines.Count; i++)
                height += lineHeight + (i == 0 ? 0f : lines[i].first ? floorGap : lineGap);
            // Too many lines for the area: they close up rather than run off the edge.
            float squeeze = height > area.rect.height ? area.rect.height / height : 1f;

            float left = Mathf.Max(0f, (area.rect.width - tagWidth - widest) / 2f);
            float y = Mathf.Max(0f, (area.rect.height - height * squeeze) / 2f);
            for (int i = 0; i < lines.Count; i++)
            {
                var (floor, first, line) = lines[i];
                if (i > 0) y += (first ? floorGap : lineGap) * squeeze;
                if (first) MakeTag(floor, left, y, lineHeight * squeeze);
                float x = left + tagWidth;
                foreach (var place in line)
                {
                    Pin(place.Rect, x, y, place.Width, lineHeight * squeeze);
                    x += place.Width + buttonGap;
                }
                y += lineHeight * squeeze;
            }
        }

        public void Hide()
        {
            Clear();
            panel.SetActive(false);
        }

        /// <summary>Presses the button of this place. False when it is locked, absent, or the panel is closed.</summary>
        public bool Press(string locationId)
        {
            if (!IsVisible) return false;
            var place = places.Find(p => p.Option.Location.id == locationId);
            if (place == null || !place.Option.Unlocked) return false;
            Pick(place.Option);
            return true;
        }

        void Pick(MoveOption option)
        {
            if (option.Unlocked) onPick?.Invoke(option.Location.id);
        }

        Place MakePlace(MoveOption option, float widest)
        {
            var button = Instantiate(placeTemplate, area);
            button.gameObject.name = option.Location.id;
            button.gameObject.SetActive(true);
            button.interactable = option.Unlocked;
            button.GetComponent<Image>().color = option.Unlocked ? enabledColor : disabledColor;
            var label = button.GetComponentInChildren<TMP_Text>(true);
            label.text = option.Label;
            // A place that cannot be entered is dimmed, words and all.
            label.alpha = option.Unlocked ? 1f : 0.4f;
            button.onClick.AddListener(() => Pick(option));
            var place = new Place
            {
                Option = option,
                Rect = (RectTransform)button.transform,
                Width = Mathf.Min(widest, label.GetPreferredValues(option.Label).x + buttonPadding),
            };
            places.Add(place);
            return place;
        }

        void MakeTag(FloorRow floor, float x, float y, float height)
        {
            var tag = Instantiate(tagTemplate, area);
            tag.gameObject.name = "Floor " + floor.Label;
            tag.gameObject.SetActive(true);
            tag.text = floor.Label;
            tag.color = floor.Current ? currentFloorColor : otherFloorColor;
            Pin(tag.rectTransform, x, y, tagWidth - buttonGap, height);
            tags.Add(tag);
        }

        // From the area's top left corner, y downwards.
        static void Pin(RectTransform rt, float x, float y, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(width, height);
        }

        void Clear()
        {
            foreach (var place in places) UiUtil.Kill(place.Rect.gameObject);
            foreach (var tag in tags) UiUtil.Kill(tag.gameObject);
            places.Clear();
            tags.Clear();
            rows.Clear();
            onPick = null;
        }
    }
}
