using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The title screen: covers the whole game screen, with "start over" and "continue".
    /// The buttons call GameRoot directly (wired by GameSceneBuilder); this only shows and hides.
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Button newGameButton;
        [SerializeField] Button continueButton;
        [SerializeField] TMPro.TMP_Text soundLabel;
        [SerializeField] Color enabledColor = new Color(0.890f, 0.722f, 0.400f);
        [SerializeField] Color disabledColor = new Color(0.290f, 0.337f, 0.427f);

        public bool IsVisible => panel.activeSelf;
        public bool ContinueEnabled => continueButton.interactable;

        /// <summary>Continue can be pressed only when there is something to continue.</summary>
        public void Show(bool canContinue)
        {
            panel.SetActive(true);
            continueButton.interactable = canContinue;
            continueButton.GetComponent<Image>().color = canContinue ? enabledColor : disabledColor;
            newGameButton.GetComponent<Image>().color = enabledColor;
        }

        /// <summary>The sound button says which way the sound is now.</summary>
        public void ShowSound(bool on)
        {
            if (soundLabel != null) soundLabel.text = on ? UiText.SoundOn : UiText.SoundOff;
        }
        public string SoundLabel => soundLabel != null ? soundLabel.text : "";

        public void Hide() => panel.SetActive(false);
    }
}
