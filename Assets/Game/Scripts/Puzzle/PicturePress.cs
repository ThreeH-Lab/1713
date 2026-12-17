using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Puzzle
{
    /// <summary>Turns a press on a picture into the place pressed, for the board that owns the picture.</summary>
    public sealed class PicturePress : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] FindDifferencesBoard board;

        public void OnPointerClick(PointerEventData eventData)
        {
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out var local)) return;
            var rect = rt.rect;
            if (rect.width <= 0f || rect.height <= 0f) return;
            board.Press((local.x - rect.xMin) / rect.width, 1f - (local.y - rect.yMin) / rect.height);
        }
    }
}
