using System;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The second in the lift between two floors: a dark veil over the whole screen with the floor
    /// in large figures, the one left first and the one arrived at after. The place opens when the
    /// ride is over, so the first scene of the new place is never played behind the veil.
    /// A press ends the ride at once.
    /// </summary>
    public sealed class FloorRide : MonoBehaviour
    {
        public const float Seconds = 1f;
        /// <summary>The most one frame can take. The frame after a press can be long; the ride keeps its first half.</summary>
        const float LongestStep = Seconds * 0.45f;

        [SerializeField] GameObject veil;
        [SerializeField] CanvasGroup fade;
        [SerializeField] TMP_Text label;

        float elapsed;
        Action onArrive;

        public bool IsPlaying { get; private set; }
        public bool IsVisible => veil.activeSelf;
        /// <summary>How many rides have been asked for.</summary>
        public int PlayCount { get; private set; }
        public string From { get; private set; } = "";
        public string To { get; private set; } = "";
        /// <summary>The floor in figures right now.</summary>
        public string Shown => label.text;

        /// <summary>
        /// In the editor no frames run, so nothing would end a ride and it is over as it starts.
        /// Set this to move it by hand with Tick and Skip instead, the way the game does.
        /// </summary>
        public bool Stepped { get; set; }

        /// <summary>Starts a ride. onArrive is called once, when it is over or pressed away.</summary>
        public void Play(string fromLabel, string toLabel, Action onArrive)
        {
            Cancel();
            PlayCount++;
            From = fromLabel;
            To = toLabel;
            if (!Application.isPlaying && !Stepped)
            {
                onArrive?.Invoke();
                return;
            }
            this.onArrive = onArrive;
            elapsed = 0f;
            IsPlaying = true;
            veil.SetActive(true);
            Draw();
        }

        /// <summary>Ends the ride now and arrives. Bound to a press on the veil.</summary>
        public void Skip()
        {
            if (!IsPlaying) return;
            var arrive = onArrive;
            Cancel();
            arrive?.Invoke();
        }

        /// <summary>Takes the ride off the screen without arriving anywhere.</summary>
        public void Cancel()
        {
            IsPlaying = false;
            onArrive = null;
            if (veil != null) veil.SetActive(false);
        }

        /// <summary>Moves the ride on by this much time.</summary>
        public void Tick(float seconds)
        {
            if (!IsPlaying) return;
            elapsed += Mathf.Min(seconds, LongestStep);
            if (elapsed >= Seconds) Skip();
            else Draw();
        }

        void Draw()
        {
            float t = elapsed / Seconds;
            label.text = t < 0.5f ? From : To;
            // The dark comes down quickly and stays: the place underneath changes when the ride ends.
            fade.alpha = Mathf.Clamp01(t / 0.12f);
        }

        void Update() => Tick(Time.unscaledDeltaTime);

        void OnDisable() => Cancel();
    }
}
