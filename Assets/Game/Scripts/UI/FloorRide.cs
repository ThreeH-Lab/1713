using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The second in the lift between two floors: a dark veil over the whole screen with the floor
    /// in large figures, the one left first and the one arrived at after. It is only drawn over
    /// the game. The place has already changed underneath, and nothing waits for the ride to end.
    /// A press ends it at once.
    /// </summary>
    public sealed class FloorRide : MonoBehaviour
    {
        public const float Seconds = 1f;

        [SerializeField] GameObject veil;
        [SerializeField] CanvasGroup fade;
        [SerializeField] TMP_Text label;

        float elapsed;

        public bool IsPlaying { get; private set; }
        public bool IsVisible => veil.activeSelf;
        /// <summary>How many rides have been asked for.</summary>
        public int PlayCount { get; private set; }
        public string From { get; private set; } = "";
        public string To { get; private set; } = "";
        /// <summary>The floor in figures right now.</summary>
        public string Shown => label.text;

        /// <summary>Starts a ride. One already on screen starts over with the new floors.</summary>
        public void Play(string fromLabel, string toLabel)
        {
            PlayCount++;
            From = fromLabel;
            To = toLabel;
            elapsed = 0f;
            IsPlaying = true;
            veil.SetActive(true);
            Draw();
        }

        /// <summary>Ends the ride now. Bound to a press on the veil.</summary>
        public void Skip()
        {
            IsPlaying = false;
            veil.SetActive(false);
        }

        /// <summary>Moves the ride on by this much time.</summary>
        public void Tick(float seconds)
        {
            if (!IsPlaying) return;
            elapsed += seconds;
            if (elapsed >= Seconds) Skip();
            else Draw();
        }

        void Draw()
        {
            float t = elapsed / Seconds;
            label.text = t < 0.5f ? From : To;
            // Dark at once, so the change of place is never seen; it clears over the last fifth.
            fade.alpha = t < 0.8f ? 1f : Mathf.Clamp01((1f - t) / 0.2f);
        }

        void Update() => Tick(Time.unscaledDeltaTime);

        void OnDisable() => Skip();
    }
}
