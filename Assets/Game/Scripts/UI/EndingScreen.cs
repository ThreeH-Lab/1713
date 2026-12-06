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
        public string List => listText.text;
        public string ButtonLabel => buttonLabel.text;

        public void Show(string title, string body, string count, IEnumerable<string> evidenceNames, string button)
        {
            titleText.text = title;
            bodyText.text = body;
            countText.text = count;
            // Side by side and wrapped, so twelve names fit as well as three. A name is never split.
            listText.text = string.Join("  ·  ", evidenceNames.Select(n => "<nobr>" + n + "</nobr>"));
            buttonLabel.text = button;
            panel.SetActive(true);
        }

        public void Hide() => panel.SetActive(false);
    }
}
