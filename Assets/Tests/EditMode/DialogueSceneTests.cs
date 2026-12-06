using System.Collections.Generic;
using Game.Core;
using NUnit.Framework;
using UnityEditor;

namespace Game.Tests
{
    public class DialogueSceneTests : SceneTestBase
    {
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
                Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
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
            Assert.That(player.Portrait.CurrentName, Is.Null, "대화가 끝나면 인물 그림을 치운다.");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "도입 대화가 끝나면 조사 화면으로 간다.");
        }

        [Test]
        public void MissingArtShowsStandInBoxWithFileName()
        {
            Assert.That(root.Dialogue.Background.CurrentName, Is.EqualTo("bg_street"));
            // A name with no file in Art/Final or Art/Placeholder falls back to the stand-in box.
            root.Dialogue.Background.Show("no_such_picture");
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
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("desk_drawer")));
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
