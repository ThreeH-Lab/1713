using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The chat screen: an office PC window over the scene area. Messages pile up from the bottom,
    /// the other side's on the left and the player's on the right. No counters of any kind.
    /// </summary>
    public sealed class ChatView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text titleText;
        [SerializeField] RectTransform list;
        [SerializeField] ChatBubble otherTemplate;
        [SerializeField] ChatBubble meTemplate;
        [SerializeField] ChatBubble noteTemplate;
        /// <summary>Whole-screen press area. On only while a chat is open.</summary>
        [SerializeField] GameObject pressArea;

        readonly List<ChatBubble> bubbles = new List<ChatBubble>();

        public bool IsOpen => panel.activeSelf;
        public string Title => titleText.text;
        public IReadOnlyList<ChatBubble> Bubbles => bubbles;

        public void Open(string title)
        {
            Clear();
            titleText.text = title;
            panel.SetActive(true);
            pressArea.SetActive(true);
        }

        public void Add(ChatSide side, string sender, string text)
        {
            var template = side == ChatSide.Me ? meTemplate : side == ChatSide.Note ? noteTemplate : otherTemplate;
            var bubble = Instantiate(template, list);
            bubble.gameObject.name = side.ToString();
            bubble.gameObject.SetActive(true);
            bubble.Setup(sender, text);
            bubbles.Add(bubble);
            LayoutRebuilder.ForceRebuildLayoutImmediate(list);
        }

        public void Close()
        {
            Clear();
            panel.SetActive(false);
            pressArea.SetActive(false);
        }

        void Clear()
        {
            foreach (var bubble in bubbles)
                if (bubble != null) UiUtil.Kill(bubble.gameObject);
            bubbles.Clear();
        }
    }
}
