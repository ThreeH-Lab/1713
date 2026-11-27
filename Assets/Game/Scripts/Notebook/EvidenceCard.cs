using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;

namespace Game.Notebook
{
    /// <summary>One piece of evidence in the notebook: picture, name, description.</summary>
    public sealed class EvidenceCard : MonoBehaviour
    {
        [SerializeField] ArtSlot picture;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text descText;

        public string Id { get; private set; }
        public string Name => nameText.text;
        public string Description => descText.text;
        public string PictureName => picture.CurrentName;

        public void Setup(EvidenceDef evidence)
        {
            Id = evidence.id;
            nameText.text = evidence.name;
            descText.text = evidence.desc;
            picture.Show(evidence.image);
        }
    }
}
