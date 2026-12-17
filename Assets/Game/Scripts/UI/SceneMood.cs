using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// How dark the scene is. A place can be dim by itself (a corridor at night), and a line of
    /// dialogue can make the lights flicker or take them away for a moment. A shade lies over
    /// the picture, the people and the hotspots; the dialogue box and the buttons stay as they are.
    /// </summary>
    public sealed class SceneMood : MonoBehaviour
    {
        [SerializeField] Image shade;
        /// <summary>How long one flicker lasts.</summary>
        [SerializeField] float flickerSeconds = 0.9f;
        /// <summary>How much darker than the resting level the scene gets in a flicker.</summary>
        [SerializeField] float flickerDepth = 0.45f;

        float flickerLeft;

        /// <summary>The resting darkness of the scene, 0 (as drawn) to 1 (black).</summary>
        public float Level { get; private set; }
        /// <summary>True while the scene is blacked out altogether.</summary>
        public bool IsBlack { get; private set; }
        /// <summary>How many times the lights have flickered since the screens were last reset.</summary>
        public int FlickerCount { get; private set; }
        public bool IsFlickering => flickerLeft > 0f;

        public void SetLevel(float level)
        {
            Level = Mathf.Clamp01(level);
            Apply();
        }

        public void SetBlack(bool black)
        {
            IsBlack = black;
            // A flicker still running would light the scene again for a moment.
            if (black) flickerLeft = 0f;
            Apply();
        }

        /// <summary>The lights stutter once and come back to where they were.</summary>
        public void Flicker()
        {
            FlickerCount++;
            flickerLeft = flickerSeconds;
        }

        /// <summary>Back to a lit scene with nothing counted. Used when a chapter starts.</summary>
        public void ResetAll()
        {
            Level = 0f;
            IsBlack = false;
            FlickerCount = 0;
            flickerLeft = 0f;
            Apply();
        }

        void Update()
        {
            if (flickerLeft <= 0f) return;
            flickerLeft -= Time.unscaledDeltaTime;
            if (flickerLeft <= 0f)
            {
                Apply();
                return;
            }
            // An uneven stutter rather than a pulse: two frequencies that never line up.
            float t = flickerSeconds - flickerLeft;
            bool low = Mathf.Sin(t * 47f) + Mathf.Sin(t * 31f) > 0.3f;
            Show(Mathf.Clamp01(Level + (low ? flickerDepth : 0f)));
        }

        void Apply() => Show(IsBlack ? 1f : Level);

        void Show(float alpha)
        {
            var color = shade.color;
            color.a = alpha;
            shade.color = color;
            shade.gameObject.SetActive(alpha > 0.001f);
        }
    }
}
