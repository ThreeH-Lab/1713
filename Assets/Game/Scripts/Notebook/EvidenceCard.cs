using System;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Notebook
{
    /// <summary>
    /// One piece of evidence in the notebook: picture, name, description. While someone is
    /// being questioned it also carries a button to present it.
    /// </summary>
    public sealed class EvidenceCard : MonoBehaviour
    {
        [SerializeField] ArtSlot picture;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text descText;
        [SerializeField] Button presentButton;
        /// <summary>Room kept free on the right of the description for the present button.</summary>
        [SerializeField] float presentButtonRoom = 170f;
        [SerializeField] float rightMargin = 20f;

        Action onPresent;

        public string Id { get; private set; }
        public string Name => nameText.text;
        public string Description => descText.text;
        public string PictureName => picture.CurrentName;
        public bool CanPresent => presentButton.gameObject.activeSelf;
        public string ButtonLabel => presentButton.GetComponentInChildren<TMP_Text>(true).text;
        /// <summary>True while this card is the first of two being joined.</summary>
        public bool Picked { get; private set; }

        /// <summary>Marks the card as the first of a pair, or clears the mark.</summary>
        public void SetPicked(bool picked)
        {
            Picked = picked;
            nameText.fontStyle = picked ? FontStyles.Underline : FontStyles.Normal;
        }

        /// <summary>present is null outside a confrontation; the card then has no button.</summary>
        public void Setup(EvidenceDef evidence, Action present = null, string label = null)
        {
            presentButton.GetComponentInChildren<TMP_Text>(true).text = label ?? UiText.Present;
            SetPicked(false);
            onPresent = present;
            presentButton.gameObject.SetActive(present != null);
            presentButton.onClick.RemoveAllListeners();
            presentButton.onClick.AddListener(Present);
            var descRect = descText.rectTransform;
            descRect.offsetMax = new Vector2(-(present != null ? presentButtonRoom : rightMargin), descRect.offsetMax.y);

            Id = evidence.id;
            nameText.text = evidence.name;
            descText.text = evidence.desc;
            picture.Show(evidence.image);
        }

        public void Present()
        {
            if (CanPresent) onPresent?.Invoke();
        }
    }
}
