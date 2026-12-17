using System;
using Game.Core;
using Game.UI;
using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>
    /// Plays one dialogue line by line. A press finishes the line that is still appearing,
    /// or moves to the next line. Background and portrait change as the lines ask.
    /// </summary>
    public sealed class DialoguePlayer : MonoBehaviour
    {
        [SerializeField] DialogueView view;
        [SerializeField] ArtSlot background;
        [SerializeField] ArtSlot portrait;
        /// <summary>Whole-screen press area. On only while a dialogue plays, so it never covers hotspots.</summary>
        [SerializeField] GameObject pressArea;

        DialogueDef current;
        Action onFinished;

        public bool IsPlaying { get; private set; }
        public int LineIndex { get; private set; }
        public DialogueView View => view;
        public ArtSlot Background => background;
        public ArtSlot Portrait => portrait;

        /// <summary>Called with the image name whenever a line changes the background.</summary>
        public Action<string> BackgroundChanged;

        /// <summary>Called with each line as it appears, after its background and portrait are in place.</summary>
        public Action<LineDef> LineShown;

        public void Play(DialogueDef dialogue, Action finished)
        {
            current = dialogue;
            onFinished = finished;
            LineIndex = 0;
            IsPlaying = true;
            pressArea.SetActive(true);
            if (current == null || current.lines.Count == 0) Finish();
            else ShowLine();
        }

        /// <summary>Called when the player presses the screen.</summary>
        public void Advance()
        {
            if (!IsPlaying) return;
            if (view.IsTyping)
            {
                view.CompleteTyping();
                return;
            }
            LineIndex++;
            if (LineIndex < current.lines.Count) ShowLine();
            else Finish();
        }

        void ShowLine()
        {
            var line = current.lines[LineIndex];
            if (line.background != null)
            {
                background.Show(line.background);
                BackgroundChanged?.Invoke(line.background);
            }
            if (line.portrait != null)
            {
                if (line.portrait == "") portrait.Hide();
                else portrait.Show(line.PortraitImage);
            }
            view.ShowLine(line.who, line.text, line.pace == LineFx.SlowPace);
            LineShown?.Invoke(line);
        }

        void Finish()
        {
            IsPlaying = false;
            pressArea.SetActive(false);
            view.Hide();
            portrait.Hide();
            var callback = onFinished;
            onFinished = null;
            current = null;
            callback?.Invoke();
        }
    }
}
