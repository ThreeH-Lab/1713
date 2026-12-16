using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The chapter's closing screen: its title and body from chapter.json, the evidence left in
    /// the notebook, and one button. The button calls GameRoot directly (wired by GameSceneBuilder).
    /// </summary>
    public sealed class EndingScreen : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] TMP_Text countText;
        [SerializeField] TMP_Text listText;
        [SerializeField] TMP_Text buttonLabel;

        public bool IsVisible => panel.activeSelf;
        public string Title => titleText.text;
        public string Body => bodyText.text;
        public string Count => countText.text;
        /// <summary>The evidence names, without the questions under them.</summary>
        public string List { get; private set; } = "";
        /// <summary>The questions still open, under their heading. "" when there are none.</summary>
        public string Questions { get; private set; } = "";
        /// <summary>No more questions than this are written out; a last line of dots stands for the rest.</summary>
        public const int MaxQuestions = 4;
        public string ButtonLabel => buttonLabel.text;

        public void Show(string title, string body, string count, IEnumerable<string> evidenceNames, string button,
            IEnumerable<string> openQuestions = null)
        {
            titleText.text = title;
            bodyText.text = body;
            countText.text = count;
            // Side by side and wrapped, so twelve names fit as well as three. A name is never split.
            List = string.Join("  ·  ", evidenceNames.Select(n => "<nobr>" + n + "</nobr>"));
            var open = openQuestions != null ? openQuestions.ToList() : new List<string>();
            var shown = open.Take(MaxQuestions).ToList();
            if (open.Count > shown.Count) shown.Add("…");
            Questions = open.Count == 0 ? "" : UiText.OpenQuestions + "\n" + string.Join("\n", shown);
            listText.text = Questions == "" ? List : List + "\n\n" + Questions;
            buttonLabel.text = button;
            panel.SetActive(true);
        }

        public void Hide() => panel.SetActive(false);
    }
}
