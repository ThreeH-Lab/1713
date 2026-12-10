using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// The jolt when something lands: the screen flashes white once and the scene area shakes
    /// for a third of a second. Used when a contradiction is caught and when two pieces of
    /// evidence come together.
    /// </summary>
    public sealed class ImpactEffect : MonoBehaviour
    {
        [SerializeField] Image flash;
        [SerializeField] RectTransform shaken;
        [SerializeField] float flashSeconds = 0.35f;
        [SerializeField] float shakeSeconds = 0.35f;
        [SerializeField] float shakePixels = 18f;
        [SerializeField] float flashAlpha = 0.55f;

        float elapsed;
        float strength;
        Vector2 home;

        public bool IsPlaying { get; private set; }
        /// <summary>How many times the effect has been asked for.</summary>
        public int PlayCount { get; private set; }

        /// <summary>strength 1 is the full jolt; smaller is gentler.</summary>
        public void Play(float amount = 1f)
        {
            if (IsPlaying) Finish();
            PlayCount++;
            strength = Mathf.Clamp01(amount);
            elapsed = 0f;
            home = shaken.anchoredPosition;
            flash.color = new Color(1, 1, 1, flashAlpha * strength);
            flash.gameObject.SetActive(true);
            IsPlaying = true;
        }

        void Update()
        {
            if (!IsPlaying) return;
            elapsed += Time.unscaledDeltaTime;
            float f = 1f - Mathf.Clamp01(elapsed / flashSeconds);
            flash.color = new Color(1, 1, 1, flashAlpha * strength * f * f);
            float s = 1f - Mathf.Clamp01(elapsed / shakeSeconds);
            shaken.anchoredPosition = home + Random.insideUnitCircle * (shakePixels * strength * s);
            if (elapsed >= Mathf.Max(flashSeconds, shakeSeconds)) Finish();
        }

        void Finish()
        {
            IsPlaying = false;
            shaken.anchoredPosition = home;
            flash.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            if (IsPlaying) Finish();
        }
    }
}
