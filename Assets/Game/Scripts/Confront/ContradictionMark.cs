using System;
using System.Collections.Generic;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Confront
{
    /// <summary>
    /// The emphasis when the right evidence meets the right statement: a red pen underlines the
    /// statement, then a short note is written beside it. Lasts about a second and a half.
    /// </summary>
    public sealed class ContradictionMark : MonoBehaviour
    {
        /// <summary>Covers the same rectangle as the statement text, so text positions can be used as they are.</summary>
        [SerializeField] RectTransform layer;
        [SerializeField] Image lineTemplate;
        [SerializeField] TMP_Text note;
        [SerializeField] float thickness = 5f;
        [SerializeField] float drawSeconds = 0.5f;
        [SerializeField] float holdSeconds = 1.0f;

        readonly List<RectTransform> lines = new List<RectTransform>();
        readonly List<float> widths = new List<float>();
        float elapsed;
        Action onFinished;

        public bool IsPlaying { get; private set; }
        public bool IsVisible => layer.gameObject.activeSelf;
        /// <summary>How many lines of the statement are underlined.</summary>
        public int LineCount => lines.Count;
        public string Note => note.text;

        /// <summary>Starts the mark under this text. finished is called when it is over.</summary>
        public void Play(TMP_Text statement, Action finished)
        {
            Clear();
            statement.ForceMeshUpdate();
            var info = statement.textInfo;
            // Measured from the top-left corner of the text, where the layer's children are anchored,
            // so the mark stays on the words when the screen size changes.
            var corner = new Vector2(statement.rectTransform.rect.xMin, statement.rectTransform.rect.yMax);

            float lastLeft = 0f, lastRight = 0f, lastY = 0f;
            for (int i = 0; i < info.lineCount; i++)
            {
                var line = info.lineInfo[i];
                if (line.characterCount == 0) continue;
                lastLeft = line.lineExtents.min.x - corner.x;
                lastRight = line.lineExtents.max.x - corner.x;
                lastY = line.descender - 2f - corner.y;

                var image = Instantiate(lineTemplate, layer);
                image.gameObject.SetActive(true);
                var rt = image.rectTransform;
                rt.anchoredPosition = new Vector2(lastLeft, lastY);
                rt.sizeDelta = new Vector2(0f, thickness);
                lines.Add(rt);
                widths.Add(lastRight - lastLeft);
            }

            note.text = UiText.ContradictionNote;
            note.rectTransform.anchoredPosition = new Vector2(Mathf.Max(lastRight, lastLeft + 420f), lastY - 14f);
            note.gameObject.SetActive(false);

            elapsed = 0f;
            onFinished = finished;
            IsPlaying = true;
            layer.gameObject.SetActive(true);
        }

        /// <summary>Shows the finished drawing at once: every underline and the note.</summary>
        public void DrawAll()
        {
            for (int i = 0; i < lines.Count; i++) lines[i].sizeDelta = new Vector2(widths[i], thickness);
            note.gameObject.SetActive(true);
        }

        /// <summary>Ends the mark now and moves on.</summary>
        public void Complete()
        {
            if (!IsPlaying) return;
            var callback = onFinished;
            Hide();
            callback?.Invoke();
        }

        public void Hide()
        {
            IsPlaying = false;
            onFinished = null;
            layer.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!IsPlaying) return;
            elapsed += Time.unscaledDeltaTime;

            // The pen moves along the lines one after another at an even speed.
            float total = 0f;
            foreach (float width in widths) total += width;
            float drawn = total * Mathf.Clamp01(elapsed / drawSeconds);
            for (int i = 0; i < lines.Count; i++)
            {
                float part = Mathf.Clamp(drawn, 0f, widths[i]);
                lines[i].sizeDelta = new Vector2(part, thickness);
                drawn -= widths[i];
            }

            if (elapsed >= drawSeconds) note.gameObject.SetActive(true);
            if (elapsed >= drawSeconds + holdSeconds) Complete();
        }

        void Clear()
        {
            foreach (var line in lines)
                if (line != null) UiUtil.Kill(line.gameObject);
            lines.Clear();
            widths.Clear();
        }
    }
}
