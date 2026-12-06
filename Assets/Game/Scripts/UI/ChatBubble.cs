using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public enum ChatSide
    {
        /// <summary>Someone else's message, on the left with their name.</summary>
        Other,
        /// <summary>The player's own message, on the right.</summary>
        Me,
        /// <summary>A line that nobody typed, small and in the middle.</summary>
        Note,
    }

    /// <summary>One message in the chat screen.</summary>
    public sealed class ChatBubble : MonoBehaviour
    {
        [SerializeField] ChatSide side;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] LayoutElement bodySize;
        [SerializeField] float maxWidth = 1000f;

        public ChatSide Side => side;
        public string Sender => nameText != null ? nameText.text : "";
        public string Text => bodyText.text;

        public void Setup(string sender, string text)
        {
            if (nameText != null) nameText.text = sender;
            bodyText.text = text;
            // As wide as the words need, up to a limit; longer messages wrap.
            float wanted = bodyText.GetPreferredValues(text, maxWidth, 0).x;
            bodySize.preferredWidth = Mathf.Min(Mathf.Ceil(wanted) + 1f, maxWidth);
        }
    }
}
