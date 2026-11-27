using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    /// <summary>
    /// Drives the real game scene without entering play mode: starts the chapter and presses
    /// through dialogues, checking what the screen shows on every line.
    /// </summary>
    public class DialogueSceneTests
    {
        const string ScenePath = "Assets/Game/Scenes/Game.unity";

        Scene scene;
        GameRoot root;

        [SetUp]
        public void OpenScene()
        {
            // Additive, and closed without saving, so the scene the user has open is untouched.
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            foreach (var go in scene.GetRootGameObjects())
            {
                root = go.GetComponentInChildren<GameRoot>(true);
                if (root != null) break;
            }
            Assert.That(root, Is.Not.Null, "Game 장면에 GameRoot가 없다.");
            root.Begin();
        }

        [TearDown]
        public void CloseScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        /// <summary>One press finishes the line that is appearing, the next press moves on.</summary>
        void PressThroughLine()
        {
            var player = root.Dialogue;
            if (player.View.IsTyping)
            {
                player.Advance();
                Assert.That(player.View.IsTyping, Is.False, "글자가 나오는 중에 누르면 그 줄을 다 보여줘야 한다.");
            }
            player.Advance();
        }

        void PressToEnd()
        {
            for (int guard = 0; guard < 200 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
            Assert.That(root.Dialogue.IsPlaying, Is.False);
        }

        [Test]
        public void IntroPlaysFiveLinesWithBackgroundAndPortraitChanges()
        {
            var player = root.Dialogue;
            var intro = root.Data.FindDialogue("intro");
            Assert.That(intro.lines.Count, Is.EqualTo(5));

            string[] backgrounds = { "bg_street", "bg_street", "bg_office", "bg_office", "bg_office" };
            string[] portraits = { null, null, "senior_normal", "senior_normal", "senior_normal" };
            string[] speakers = { "", "", "사수", "사수", "사수" };

            for (int i = 0; i < 5; i++)
            {
                Assert.That(player.IsPlaying, Is.True, $"{i + 1}번째 줄에서 대화가 끝나 버렸다.");
                Assert.That(player.LineIndex, Is.EqualTo(i));
                Assert.That(player.View.IsVisible, Is.True);
                Assert.That(player.Background.CurrentName, Is.EqualTo(backgrounds[i]), $"{i + 1}번째 줄 배경");
                Assert.That(player.Portrait.CurrentName, Is.EqualTo(portraits[i]), $"{i + 1}번째 줄 인물");
                Assert.That(player.View.NameTagVisible, Is.EqualTo(speakers[i] != ""), $"{i + 1}번째 줄 이름표");
                if (speakers[i] != "") Assert.That(player.View.Speaker, Is.EqualTo(speakers[i]));
                Assert.That(player.View.Body, Is.EqualTo(intro.lines[i].text));
                Assert.That(player.View.IsTyping, Is.True, "새 줄은 한 글자씩 나오기 시작해야 한다.");
                PressThroughLine();
            }

            Assert.That(player.IsPlaying, Is.False);
            Assert.That(player.View.IsVisible, Is.False, "대화가 끝나면 대화 상자를 닫는다.");
            Assert.That(root.IntroFinished, Is.True);
        }

        [Test]
        public void MissingArtShowsStandInBoxWithFileName()
        {
            var background = root.Dialogue.Background;
            Assert.That(background.CurrentName, Is.EqualTo("bg_street"));
            // No bg_street file exists yet, so the stand-in is used.
            Assert.That(root.Dialogue.Background.IsStandIn, Is.True);
        }

        [Test]
        public void GiveEvidenceRunsWhenDialogueEnds()
        {
            PressToEnd();
            Assert.That(root.State.HasEvidence("memo"), Is.False);

            bool finished = false;
            root.PlayDialogue("desk_memo", () => finished = true);
            Assert.That(root.State.HasEvidence("memo"), Is.False, "증거는 대화가 끝난 뒤에 얻는다.");
            PressToEnd();
            Assert.That(root.State.HasEvidence("memo"), Is.True);
            Assert.That(finished, Is.True);
        }

        [Test]
        public void SetFlagAndPlayDialogueRunInOrder()
        {
            PressToEnd();

            var def = new DialogueDef { id = "test" };
            def.lines.Add(new LineDef { who = "", text = "첫 대화." });
            def.then.Add(new ActionDef { type = ActionDef.SetFlag, id = "before" });
            def.then.Add(new ActionDef { type = ActionDef.PlayDialogue, id = "desk_drawer" });
            def.then.Add(new ActionDef { type = ActionDef.SetFlag, id = "after" });

            bool finished = false;
            root.Play(def, () => finished = true);
            PressThroughLine();

            // The chained dialogue is now on screen; actions after it wait until it ends.
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(root.Data.FindDialogue("desk_drawer").lines[0].text));
            Assert.That(root.State.HasFlag("before"), Is.True);
            Assert.That(root.State.HasFlag("after"), Is.False);
            Assert.That(finished, Is.False);

            PressToEnd();
            Assert.That(root.State.HasEvidence("note"), Is.True);
            Assert.That(root.State.HasFlag("after"), Is.True);
            Assert.That(finished, Is.True);
        }

        [Test]
        public void CatalogListsEveryChapterFolder()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/Game/Data/ContentCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            var folders = new List<string>(AssetDatabase.GetSubFolders("Assets/Game/Data"));
            Assert.That(catalog.chapters.Count, Is.EqualTo(folders.Count));
            foreach (var chapter in catalog.chapters)
                Assert.That(ChapterValidator.Validate(catalog.LoadChapter(chapter.id)), Is.Empty);
        }
    }
}
