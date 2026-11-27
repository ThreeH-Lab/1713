using UnityEngine;

namespace Game.UI
{
    /// <summary>Fixed interface wording. Story text lives in the JSON data, not here.</summary>
    public static class UiText
    {
        public const string ExplorePrompt = "조사할 곳을 누른다. 다른 곳으로 가려면 이동을 누른다.";
        public const string MovePrompt = "어디로 갈까?";
        public const string Move = "이동";
    }

    public static class UiUtil
    {
        /// <summary>Removes an object now, in play mode and in the editor alike.</summary>
        public static void Kill(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }
    }
}
