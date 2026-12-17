using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Plays everything that is heard, on four layers: the music, the air of the place under
    /// it (a room's hum, a corridor at night), the sounds of what happens, and the small
    /// sounds of the interface itself. A sound is asked for by name; when no file of that name
    /// is in Assets/Game/Audio the game is simply silent there, so sounds can be added one at
    /// a time. Music and air change by fading; silence can be asked for outright.
    /// </summary>
    public sealed class AudioPlayer : MonoBehaviour
    {
        const string MutedKey = "sound_muted";

        [SerializeField] ContentCatalog catalog;
        [SerializeField] AudioSource musicA;
        [SerializeField] AudioSource musicB;
        [SerializeField] AudioSource sfx;
        /// <summary>The air of the place: a loop under the music.</summary>
        [SerializeField] AudioSource ambience;
        /// <summary>Interface sounds. Kept apart so their slight change of pitch touches nothing else.</summary>
        [SerializeField] AudioSource ui;
        [SerializeField] float fadeSeconds = 0.8f;
        [SerializeField] float musicVolume = 0.55f;
        [SerializeField] float sfxVolume = 0.9f;
        [SerializeField] float ambienceVolume = 0.32f;
        [SerializeField] float uiVolume = 0.55f;
        /// <summary>How far an interface sound's pitch may stray, so the same click twice is not the same sound twice.</summary>
        [SerializeField] float uiPitchSpread = 0.04f;
        /// <summary>The same interface sound is not started again within this many seconds.</summary>
        [SerializeField] float uiMinGap = 0.05f;

        AudioSource current;
        float duckUntil;
        bool cutNow;
        readonly Dictionary<string, float> lastUiAt = new Dictionary<string, float>();

        /// <summary>Pulls the music down for a moment, so what happens on screen is heard alone.</summary>
        public void Duck(float seconds) => duckUntil = Time.unscaledTime + seconds;
        public bool Ducked => Time.unscaledTime < duckUntil;
        bool muted;
        bool loaded;

        /// <summary>The music asked for last, whether or not a file exists for it. "" is silence.</summary>
        public string CurrentMusic { get; private set; } = "";
        /// <summary>The air of the place asked for last. "" is none.</summary>
        public string CurrentAmbience { get; private set; } = "";
        /// <summary>The effect asked for last.</summary>
        public string LastSfx { get; private set; } = "";
        /// <summary>The interface sound asked for last.</summary>
        public string LastUi { get; private set; } = "";
        /// <summary>How many interface sounds have been asked for. Lets a test tell "none" from "the same again".</summary>
        public int UiCount { get; private set; }

        /// <summary>Everything off. Remembered between runs of the game.</summary>
        public bool Muted
        {
            get { Load(); return muted; }
            set
            {
                Load();
                muted = value;
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                // A browser tab is closed without warning: written at once, not when the game quits.
                PlayerPrefs.Save();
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
            if (ambience != null) ambience.mute = muted;
            if (ui != null) ui.mute = muted;
        }

        void Awake()
        {
            Load();
            UiSound.Play = PlayUi;
        }

        void OnDestroy()
        {
            if (UiSound.Play == PlayUi) UiSound.Play = null;
        }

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

        /// <summary>
        /// Silence, at once: the music and the air stop without fading. For the moment something
        /// that was playing in the story stops; a fade would say "the scene is ending" instead.
        /// </summary>
        public void CutToSilence()
        {
            PlayMusic("");
            PlayAmbience("");
            cutNow = true;
            if (!Application.isPlaying) return;
            musicA.volume = musicB.volume = 0;
            musicA.Stop();
            musicB.Stop();
            if (ambience != null) { ambience.volume = 0; ambience.Stop(); }
        }

        /// <summary>True when the last change of music was a cut to silence rather than a fade.</summary>
        public bool WasCut => cutNow && CurrentMusic == "" && CurrentAmbience == "";

        /// <summary>Changes the air of the place. Asking for what is already playing does nothing.</summary>
        public void PlayAmbience(string name)
        {
            name ??= "";
            if (name == CurrentAmbience) return;
            CurrentAmbience = name;
            cutNow = false;
            Load();
            if (ambience == null) return;
            pendingAmbience = catalog != null ? catalog.FindClip(name) : null;
            ambienceChanging = true;
        }

        AudioClip pendingAmbience;
        bool ambienceChanging;

        public void PlaySfx(string name)
        {
            LastSfx = name ?? "";
            Load();
            var clip = catalog != null ? catalog.FindClip(name) : null;
            if (clip != null && Application.isPlaying) sfx.PlayOneShot(clip, sfxVolume);
        }

        /// <summary>
        /// A sound of the interface: a press, a page turned. Quieter than what happens in the
        /// story, a hair different in pitch each time, and never stacked on itself.
        /// </summary>
        public void PlayUi(string name)
        {
            LastUi = name ?? "";
            UiCount++;
            Load();
            if (ui == null || !Application.isPlaying || string.IsNullOrEmpty(name)) return;
            float now = Time.unscaledTime;
            if (lastUiAt.TryGetValue(name, out float last) && now - last < uiMinGap) return;
            lastUiAt[name] = now;
            var clip = catalog != null ? catalog.FindClip(name) : null;
            if (clip == null) return;
            ui.pitch = 1f + Random.Range(-uiPitchSpread, uiPitchSpread);
            ui.PlayOneShot(clip, uiVolume);
        }

        void Update()
        {
            float step = fadeSeconds > 0 ? Time.unscaledDeltaTime / fadeSeconds * musicVolume : musicVolume;
            Fade(musicA, step);
            Fade(musicB, step);
            FadeAmbience();
        }

        void Fade(AudioSource source, float step)
        {
            float target = source == current && source.clip != null ? musicVolume : 0;
            if (Ducked) { target *= 0.12f; step *= 6f; }
            source.volume = Mathf.MoveTowards(source.volume, target, step);
            if (source != current && source.volume <= 0 && source.isPlaying) source.Stop();
        }

        // One source: the old air fades out, then the new one fades in.
        void FadeAmbience()
        {
            if (ambience == null) return;
            float step = fadeSeconds > 0 ? Time.unscaledDeltaTime / fadeSeconds * ambienceVolume : ambienceVolume;
            if (ambienceChanging)
            {
                ambience.volume = Mathf.MoveTowards(ambience.volume, 0, step * 2f);
                if (ambience.volume > 0) return;
                ambience.Stop();
                ambience.clip = pendingAmbience;
                ambienceChanging = false;
                if (ambience.clip != null) ambience.Play();
                return;
            }
            float target = ambience.clip != null ? ambienceVolume * (Ducked ? 0.3f : 1f) : 0;
            ambience.volume = Mathf.MoveTowards(ambience.volume, target, step);
        }
    }

    /// <summary>
    /// Where a button sends its own small sounds, without knowing who plays them. The audio
    /// player listens here; with nobody listening a press is simply silent.
    /// </summary>
    public static class UiSound
    {
        public static System.Action<string> Play;
    }
}
