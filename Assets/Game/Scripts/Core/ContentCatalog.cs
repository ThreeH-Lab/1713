using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Index of the chapter data files and art, so a built game can find them by name.
    /// Rebuilt automatically by the editor whenever something under Assets/Game/Data or
    /// Assets/Game/Art changes. Do not edit by hand.
    /// </summary>
    public sealed class ContentCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Chapter
        {
            public string id;
            public TextAsset chapter;
            public TextAsset evidence;
            public TextAsset locations;
            public TextAsset dialogues;
            public TextAsset puzzles;
            public TextAsset confronts;
            public TextAsset chats;
            public TextAsset links;
            public TextAsset questions;
        }

        public List<Chapter> chapters = new List<Chapter>();
        /// <summary>Sprites in Art/Final. Looked up first.</summary>
        public List<Sprite> finalArt = new List<Sprite>();
        /// <summary>Sprites in Art/Placeholder. Used when Art/Final has no sprite of that name.</summary>
        public List<Sprite> placeholderArt = new List<Sprite>();
        /// <summary>Music and sound effects in Assets/Game/Audio, found by file name.</summary>
        public List<AudioClip> audio = new List<AudioClip>();

        public bool HasChapter(string id) => chapters.Exists(c => c.id == id);

        public ChapterData LoadChapter(string id)
        {
            var c = chapters.Find(x => x.id == id);
            if (c == null) throw new DataException($"목록에 없는 장: {id}");
            var data = ChapterLoader.Parse(new ChapterFiles
            {
                chapter = Text(c.chapter, id, "chapter.json"),
                evidence = Text(c.evidence, id, "evidence.json"),
                locations = Text(c.locations, id, "locations.json"),
                dialogues = Text(c.dialogues, id, "dialogues.json"),
                puzzles = c.puzzles != null ? c.puzzles.text : "[]",
                confronts = c.confronts != null ? c.confronts.text : "[]",
                chats = c.chats != null ? c.chats.text : "{}",
                links = c.links != null ? c.links.text : "[]",
                questions = c.questions != null ? c.questions.text : "[]",
            });

            // The notebook is carried over, so the chapter also knows the evidence of the chapters before it.
            var earlierLinks = new List<KeyValuePair<int, List<LinkDef>>>();
            var earlierQuestions = new List<KeyValuePair<int, List<QuestionDef>>>();
            var earlier = new List<KeyValuePair<int, List<EvidenceDef>>>();
            foreach (var other in chapters)
            {
                if (other == c || other.chapter == null || other.evidence == null) continue;
                int number = ChapterLoader.ParseChapterFile(other.chapter.text).number;
                if (number < data.chapter.number && other.links != null)
                    earlierLinks.Add(new KeyValuePair<int, List<LinkDef>>(number, ChapterLoader.ParseLinksFile(other.links.text)));
                if (number < data.chapter.number && other.questions != null)
                    earlierQuestions.Add(new KeyValuePair<int, List<QuestionDef>>(number, ChapterLoader.ParseQuestionsFile(other.questions.text)));
                if (number < data.chapter.number)
                    earlier.Add(new KeyValuePair<int, List<EvidenceDef>>(number, ChapterLoader.ParseEvidenceFile(other.evidence.text)));
            }
            earlier.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var pair in earlier) data.carriedEvidence.AddRange(pair.Value);
            earlierLinks.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var pair in earlierLinks) data.carriedLinks.AddRange(pair.Value);
            earlierQuestions.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var pair in earlierQuestions) data.carriedQuestions.AddRange(pair.Value);
            return data;
        }

        static string Text(TextAsset asset, string chapterId, string file)
        {
            if (asset == null) throw new DataException($"{chapterId}: {file} 파일이 없다.");
            return asset.text;
        }

        /// <summary>Clip for a sound name, or null when no file of that name exists yet: the game is then silent there.</summary>
        public AudioClip FindClip(string soundName) =>
            string.IsNullOrEmpty(soundName) ? null : audio.Find(c => c != null && c.name == soundName);

        /// <summary>Sprite for an image name, or null when no file of that name exists yet.</summary>
        public Sprite FindSprite(string imageName) => FindSprite(imageName, out _);

        /// <summary>Same, and tells whether the sprite is final art (Art/Final) or a placeholder.</summary>
        public Sprite FindSprite(string imageName, out bool isFinal)
        {
            isFinal = false;
            if (string.IsNullOrEmpty(imageName)) return null;
            var sprite = finalArt.Find(s => s != null && s.name == imageName);
            isFinal = sprite != null;
            return isFinal ? sprite : placeholderArt.Find(s => s != null && s.name == imageName);
        }
    }
}
