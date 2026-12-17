using System;
using System.Collections.Generic;
using Game.Core;
using Game.UI;
using UnityEngine;

namespace Game.Explore
{
    /// <summary>Lays a location's hotspots over the background.</summary>
    public sealed class ExploreView : MonoBehaviour
    {
        [SerializeField] RectTransform layer;
        [SerializeField] HotspotButton template;

        readonly List<HotspotButton> buttons = new List<HotspotButton>();

        public bool IsVisible => layer.gameObject.activeSelf;
        public IReadOnlyList<HotspotButton> Buttons => buttons;

        public void Show(LocationDef location, GameState state, Action<HotspotDef> onPress)
        {
            Clear();
            foreach (var hotspot in location.hotspots)
            {
                var captured = hotspot;
                var button = Instantiate(template, layer);
                button.gameObject.name = hotspot.id;
                button.gameObject.SetActive(true);
                button.Setup(hotspot, ExploreRules.LooksSeen(location.id, hotspot, state),
                    ExploreRules.FigureFor(hotspot, state), () => onPress(captured));
                buttons.Add(button);
            }
            layer.gameObject.SetActive(true);
        }

        public void Hide() => layer.gameObject.SetActive(false);

        void Clear()
        {
            foreach (var button in buttons)
                if (button != null) UiUtil.Kill(button.gameObject);
            buttons.Clear();
        }
    }
}
