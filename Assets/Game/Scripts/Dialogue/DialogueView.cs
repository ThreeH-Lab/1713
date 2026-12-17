using TMPro;
using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>The dialogue box: name tag, body text that appears one character at a time.</summary>
    public sealed class DialogueView : MonoBehaviour
    {
        [SerializeField] GameObject box;
        [SerializeField] GameObject nameTag;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] GameObject nextMarker;
        /// <summary>A small line at the bottom of the box that stays while the body changes: the puzzle's question.</summary>
        [SerializeField] TMP_Text noteText;
        [SerializeField] float charactersPerSecond = 45f;
        /// <summary>The pace of a line that is held back: a sentence the player has to wait for.</summary>
        [SerializeField] float slowCharactersPerSecond = 13f;

        float visible;
        int total;

        public bool IsTyping { get; private set; }
        /// <summary>True while the line on screen is one that comes out slowly.</summary>
        public bool Slow { get; private set; }
        public bool IsVisible => box.activeSelf;
        public bool NameTagVisible => nameTag.activeSelf;
        public string Speaker => nameText.text;
        public string Body => bodyText.text;
        public TMP_Text BodyText => bodyText;
        /// <summary>The line kept under the body, or "".</summary>
        public string Note => noteText.text;

        /// <summary>An empty speaker means narration: the name tag is hidden.</summary>
        public void ShowLine(string speaker, string text, bool slow = false)
        {
            Slow = slow;
            box.SetActive(true);
            noteText.text = "";
            bool narration = string.IsNullOrEmpty(speaker);
            nameTag.SetActive(!narration);
            nameText.text = speaker ?? "";

            bodyText.text = text;
            bodyText.maxVisibleCharacters = 0;
            bodyText.ForceMeshUpdate();
            total = bodyText.textInfo.characterCount;
            visible = 0f;
            IsTyping = total > 0;
            nextMarker.SetActive(!IsTyping);
            if (!IsTyping) CompleteTyping();
        }

        /// <summary>
        /// Shows a plain guide sentence at once: no name tag, no "next" marker. The note is a
        /// smaller line kept under it, so what the player is asked stays on screen while the
        /// body says something else.
        /// </summary>
        public void ShowPrompt(string text, string note = "")
        {
            Slow = false;
            box.SetActive(true);
            noteText.text = note;
            nameTag.SetActive(false);
            nameText.text = "";
            bodyText.text = text;
            bodyText.maxVisibleCharacters = 99999;
            IsTyping = false;
            nextMarker.SetActive(false);
        }

        /// <summary>Shows a sentence at once under a name tag, with no "next" marker. Used for statements.</summary>
        public void ShowStatement(string tag, string text)
        {
            ShowPrompt(text);
            nameTag.SetActive(true);
            nameText.text = tag;
        }

        /// <summary>Shows the whole line at once.</summary>
        public void CompleteTyping()
        {
            IsTyping = false;
            bodyText.maxVisibleCharacters = 99999;
            nextMarker.SetActive(true);
        }

        public void Hide()
        {
            IsTyping = false;
            box.SetActive(false);
        }

        void Update()
        {
            if (!IsTyping) return;
            visible += (Slow ? slowCharactersPerSecond : charactersPerSecond) * Time.unscaledDeltaTime;
            if (visible >= total) CompleteTyping();
            else bodyText.maxVisibleCharacters = (int)visible;
        }
    }
}
