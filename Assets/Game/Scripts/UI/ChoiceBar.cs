using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class Choice
    {
        public string Label;
        public bool Enabled = true;
        public Action OnPress;

        public Choice(string label, Action onPress, bool enabled = true)
        {
            Label = label;
            OnPress = onPress;
            Enabled = enabled;
        }
    }

    /// <summary>The row of buttons at the bottom right of the dialogue box.</summary>
    public sealed class ChoiceBar : MonoBehaviour
    {
        [SerializeField] RectTransform row;
        [SerializeField] Button template;
        [SerializeField] Color enabledColor = new Color(0.165f, 0.224f, 0.337f);
        [SerializeField] Color disabledColor = new Color(0.106f, 0.133f, 0.192f);

        readonly List<Choice> current = new List<Choice>();
        readonly List<GameObject> spawned = new List<GameObject>();

        public IReadOnlyList<Choice> Current => current;

        public void Show(IEnumerable<Choice> choices)
        {
            Clear();
            foreach (var choice in choices)
            {
                var captured = choice;
                var button = Instantiate(template, row);
                button.gameObject.name = choice.Label;
                button.gameObject.SetActive(true);
                button.interactable = choice.Enabled;
                button.GetComponent<Image>().color = choice.Enabled ? enabledColor : disabledColor;
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.text = choice.Label;
                // A choice that cannot be pressed is dimmed, words and all.
                label.alpha = choice.Enabled ? 1f : 0.4f;
                button.onClick.AddListener(() => Press(captured));
                current.Add(choice);
                spawned.Add(button.gameObject);
            }
            row.gameObject.SetActive(current.Count > 0);
        }

        public void Clear()
        {
            foreach (var go in spawned) UiUtil.Kill(go);
            spawned.Clear();
            current.Clear();
            row.gameObject.SetActive(false);
        }

        /// <summary>Presses the choice with this label. Does nothing when it is disabled or absent.</summary>
        public bool Press(string label)
        {
            var choice = current.Find(c => c.Label == label);
            if (choice == null || !choice.Enabled) return false;
            Press(choice);
            return true;
        }

        static void Press(Choice choice)
        {
            if (choice.Enabled) choice.OnPress?.Invoke();
        }
    }
}
