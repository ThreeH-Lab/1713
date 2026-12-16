using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Keeps Assets/Game/Data/ContentCatalog.asset in step with the chapter folders and the
    /// art folders. Runs whenever a file under those folders is added, changed or removed.
    /// </summary>
    public sealed class ContentCatalogBuilder : AssetPostprocessor
    {
        public const string CatalogPath = "Assets/Game/Data/ContentCatalog.asset";
        const string DataRoot = "Assets/Game/Data";
        const string FinalArt = "Assets/Game/Art/Final";
        const string PlaceholderArt = "Assets/Game/Art/Placeholder";
        const string AudioRoot = "Assets/Game/Audio";

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool relevant = imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p =>
                p != CatalogPath && (p.StartsWith(DataRoot + "/") || p.StartsWith("Assets/Game/Art/") || p.StartsWith(AudioRoot + "/")));
            if (relevant) EditorApplication.delayCall += () => Rebuild();
        }

        [MenuItem("Tools/1713/Rebuild Content Catalog")]
        public static ContentCatalog Rebuild()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ContentCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var chapters = new List<ContentCatalog.Chapter>();
            foreach (string folder in AssetDatabase.GetSubFolders(DataRoot).OrderBy(f => f))
            {
                chapters.Add(new ContentCatalog.Chapter
                {
                    id = Path.GetFileName(folder),
                    chapter = Load(folder, "chapter"),
                    evidence = Load(folder, "evidence"),
                    locations = Load(folder, "locations"),
                    dialogues = Load(folder, "dialogues"),
                    puzzles = Load(folder, "puzzles"),
                    confronts = Load(folder, "confronts"),
                    chats = Load(folder, "chats"),
                    links = Load(folder, "links"),
                    questions = Load(folder, "questions"),
                });
            }
            var finalArt = Sprites(FinalArt);
            var placeholderArt = Sprites(PlaceholderArt);
            var audio = Clips(AudioRoot);

            if (!Same(catalog, chapters, finalArt, placeholderArt) || !catalog.audio.SequenceEqual(audio))
            {
                catalog.audio = audio;
                catalog.chapters = chapters;
                catalog.finalArt = finalArt;
                catalog.placeholderArt = placeholderArt;
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            return catalog;
        }

        static TextAsset Load(string folder, string name) =>
            AssetDatabase.LoadAssetAtPath<TextAsset>($"{folder}/{name}.json");

        static List<AudioClip> Clips(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new List<AudioClip>();
            return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .Where(c => c != null)
                .ToList();
        }

        static List<Sprite> Sprites(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new List<Sprite>();
            return AssetDatabase.FindAssets("t:Sprite", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .Where(s => s != null)
                .ToList();
        }

        static bool Same(ContentCatalog c, List<ContentCatalog.Chapter> chapters, List<Sprite> finalArt, List<Sprite> placeholderArt)
        {
            if (c.chapters.Count != chapters.Count) return false;
            for (int i = 0; i < chapters.Count; i++)
            {
                var a = c.chapters[i];
                var b = chapters[i];
                if (a.id != b.id || a.chapter != b.chapter || a.evidence != b.evidence || a.locations != b.locations ||
                    a.dialogues != b.dialogues || a.puzzles != b.puzzles || a.confronts != b.confronts || a.chats != b.chats || a.links != b.links || a.questions != b.questions) return false;
            }
            return c.finalArt.SequenceEqual(finalArt) && c.placeholderArt.SequenceEqual(placeholderArt);
        }
    }
}
