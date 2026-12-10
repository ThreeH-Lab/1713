using Game.Core;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Plays the music and the sound effects. A sound is asked for by name; when no file of
    /// that name is in Assets/Game/Audio the game is simply silent there, so sounds can be
    /// added one at a time. Music changes by fading the old track out and the new one in.
    /// </summary>
    public sealed class AudioPlayer : MonoBehaviour
    {
        const string MutedKey = "sound_muted";

        [SerializeField] ContentCatalog catalog;
        [SerializeField] AudioSource musicA;
        [SerializeField] AudioSource musicB;
        [SerializeField] AudioSource sfx;
        [SerializeField] float fadeSeconds = 0.8f;
        [SerializeField] float musicVolume = 0.55f;
        [SerializeField] float sfxVolume = 0.9f;

        AudioSource current;
        float duckUntil;

        /// <summary>Pulls the music down for a moment, so what happens on screen is heard alone.</summary>
        public void Duck(float seconds) => duckUntil = Time.unscaledTime + seconds;
        public bool Ducked => Time.unscaledTime < duckUntil;
        bool muted;
        bool loaded;

        /// <summary>The music asked for last, whether or not a file exists for it. "" is silence.</summary>
        public string CurrentMusic { get; private set; } = "";
        /// <summary>The effect asked for last.</summary>
        public string LastSfx { get; private set; } = "";

        /// <summary>Everything off. Remembered between runs of the game.</summary>
        public bool Muted
        {
            get { Load(); return muted; }
            set
            {
                Load();
                muted = value;
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                Apply();
            }
        }

        void Load()
        {
            if (loaded) return;
            loaded = true;
            muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
            Apply();
        }

        void Apply()
        {
            musicA.mute = musicB.mute = sfx.mute = muted;
        }

        void Awake() => Load();

        /// <summary>Changes the music. Asking for what is already playing does nothing.</summary>
        public void PlayMusic(string name)
        {
            name ??= "";
            if (name == CurrentMusic) return;
            CurrentMusic = name;
            Load();

            var next = current == musicA ? musicB : musicA;
            next.clip = catalog != null ? catalog.FindClip(name) : null;
            next.volume = 0;
            if (next.clip != null && Application.isPlaying) next.Play();
            current = next;
        }

        public void PlaySfx(string name)
        {
            LastSfx = name ?? "";
            Load();
            var clip = catalog != null ? catalog.FindClip(name) : null;
            if (clip != null && Application.isPlaying) sfx.PlayOneShot(clip, sfxVolume);
        }

        void Update()
        {
            float step = fadeSeconds > 0 ? Time.unscaledDeltaTime / fadeSeconds * musicVolume : musicVolume;
            Fade(musicA, step);
            Fade(musicB, step);
        }

        void Fade(AudioSource source, float step)
        {
            float target = source == current && source.clip != null ? musicVolume : 0;
            if (Ducked) { target *= 0.12f; step *= 6f; }
            source.volume = Mathf.MoveTowards(source.volume, target, step);
            if (source != current && source.volume <= 0 && source.isPlaying) source.Stop();
        }
    }
}
