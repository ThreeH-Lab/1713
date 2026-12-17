using System;
using System.IO;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// The one save slot (game-spec 3.8): the whole game state as JSON in the device's save folder.
    /// A missing, unreadable or no longer matching save counts as no save, so the game starts over.
    /// </summary>
    public sealed class SaveStore
    {
        public const string FileName = "save.json";
        /// <summary>
        /// Raised when an older save can no longer be played on from. 2: questions in the notebook
        /// open the way forward, and a save from before them has none.
        /// </summary>
        public const int Version = 2;

        /// <summary>
        /// Whether an old save is swapped for the new one in a single step. A browser's file system
        /// cannot do that, so there the new file is copied over the old one instead.
        /// </summary>
        public static bool SwapsInOneStep = Application.platform != RuntimePlatform.WebGLPlayer;

        public static string DefaultPath => PathOn(Application.platform, Application.persistentDataPath);

        /// <summary>
        /// Where the save is kept. In a browser the engine's own folder is named after the page's
        /// address, which changes with every upload, so a folder of the game's own is used there:
        /// a tester's save then outlives a new build.
        /// </summary>
        public static string PathOn(RuntimePlatform platform, string persistentDataPath) =>
            platform == RuntimePlatform.WebGLPlayer
                ? WebFolder + "/" + FileName
                : Path.Combine(persistentDataPath, FileName);

        /// <summary>Under /idbfs, the one place a browser keeps between visits.</summary>
        public const string WebFolder = "/idbfs/1713ho";

        public string FilePath { get; }

        public SaveStore(string filePath) => FilePath = filePath;

        /// <summary>
        /// True when a save is on disk. A game stopped while saving may leave only the file it was
        /// writing; that counts, and is read in place of the missing one.
        /// </summary>
        public bool Exists => File.Exists(FilePath) || File.Exists(FilePath + ".tmp");

        /// <summary>Writes the state. A half-written file never replaces a good one.</summary>
        public void Save(GameState state)
        {
            try
            {
                string dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                state.version = Version;
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(state, true));
                // In one step where the old file exists, so there is no moment without a save.
                if (!File.Exists(FilePath)) File.Move(temp, FilePath);
                else if (SwapsInOneStep) File.Replace(temp, FilePath, null);
                else
                {
                    // The copy that was being written is kept until the new save is in place:
                    // Load reads it if the game stops in between.
                    File.Copy(temp, FilePath, true);
                    File.Delete(temp);
                }
            }
            catch (Exception e)
            {
                // Losing one autosave must not stop the game.
                Debug.LogWarning("[Save] 저장하지 못했다: " + e.Message);
            }
        }

        /// <summary>The saved state, or null when there is none or it cannot be used.</summary>
        public GameState Load()
        {
            if (!Exists) return null;
            try
            {
                string path = File.Exists(FilePath) ? FilePath : FilePath + ".tmp";
                var state = JsonUtility.FromJson<GameState>(File.ReadAllText(path));
                if (state == null || string.IsNullOrEmpty(state.chapter) || string.IsNullOrEmpty(state.location)) return null;
                if (state.version != Version) return null;
                state.evidence ??= new System.Collections.Generic.List<string>();
                state.flags ??= new System.Collections.Generic.List<string>();
                state.seenHotspots ??= new System.Collections.Generic.List<string>();
                state.heardAt ??= new System.Collections.Generic.List<string>();
                return state;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] 저장 파일을 읽을 수 없다: " + e.Message);
                return null;
            }
        }

        public void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
            if (File.Exists(FilePath + ".tmp")) File.Delete(FilePath + ".tmp");
        }

        /// <summary>
        /// Whether a loaded state fits the chapter data: the place exists and can be entered,
        /// and every piece of evidence exists. A save from older data that no longer fits is not used.
        /// </summary>
        public static bool Fits(GameState state, ChapterData data)
        {
            if (state == null || data == null || state.chapter != data.chapter.id) return false;
            var location = data.FindLocation(state.location);
            if (location == null || !Condition.Evaluate(location.unlock, state)) return false;
            foreach (string id in state.evidence)
                if (data.FindEvidence(id) == null) return false;
            return true;
        }
    }
}
