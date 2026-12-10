using System.IO;
using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// Joining two pieces of evidence in the notebook, the jolt when something lands, and the
    /// card about the next chapter. Played in chapter 1.
    /// </summary>
    public class LinkSceneTests : SceneTestBase
    {
        static string DataRoot => Path.Combine(Application.dataPath, "Game", "Data");

        // The welcome memo and the directive: the first pair a player can join.
        void HoldMemoAndOrder()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();
            root.PressHotspot("tray");
            PressToEnd();
            SolveOpenPuzzle();
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasEvidence("memo") && root.State.HasEvidence("order"), Is.True);
        }

        [Test]
        public void NotebookOffersJoiningOnlyWhileLookingAround()
        {
            HoldMemoAndOrder();
            root.OpenNotebook();
            Assert.That(root.Notebook.Linking, Is.True);
            Assert.That(root.Notebook.Cards.All(c => c.CanPresent && c.ButtonLabel == UiText.Link), Is.True);
            Assert.That(root.Notebook.Hint, Is.EqualTo(UiText.LinkHint));
            root.CloseNotebook();

            root.PressHotspot("memo");
            root.OpenNotebook();
            Assert.That(root.Notebook.Linking, Is.False, "대화 중에도 잇기 버튼이 보인다.");
            Assert.That(root.Notebook.Cards.Any(c => c.CanPresent), Is.False);
        }

        [Test]
        public void JoiningARightPairPlaysItsSceneAndLeavesANote()
        {
            HoldMemoAndOrder();
            var link = root.Data.links.Find(l => l.id == "hand");
            int jolts = root.Impact.PlayCount;

            root.OpenNotebook();
            root.PickForLink("memo");
            Assert.That(root.Notebook.Cards.Single(c => c.Picked).Id, Is.EqualTo("memo"));
            Assert.That(root.Notebook.Hint, Is.EqualTo(string.Format(UiText.LinkPickSecond, "환영 메모")));
            root.PickForLink("order");

            Assert.That(root.Notebook.IsOpen, Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(link.scene.lines[0].text));
            Assert.That(root.State.HasFlag(LinkRules.Flag("hand")), Is.True);
            Assert.That(root.Impact.PlayCount, Is.EqualTo(jolts + 1));
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxSolved));

            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            root.OpenNotebook();
            Assert.That(root.Notebook.Insights, Is.EqualTo(new[] { link.note }));
            Assert.That(root.Notebook.Cards.Count, Is.EqualTo(root.State.evidence.Count), "알아낸 것이 증거로 세어진다.");
        }

        [Test]
        public void JoiningTheSamePairAgainOnlySaysSo()
        {
            HoldMemoAndOrder();
            root.OpenNotebook();
            root.PickForLink("order");
            root.PickForLink("memo");
            PressToEnd();

            root.OpenNotebook();
            root.PickForLink("memo");
            root.PickForLink("order");
            Assert.That(root.Notebook.IsOpen, Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.Notebook.Hint, Is.EqualTo(UiText.LinkAlready));
        }

        [Test]
        public void PickingTheSameCardTwiceLetsGo()
        {
            HoldMemoAndOrder();
            root.OpenNotebook();
            root.PickForLink("memo");
            root.PickForLink("memo");
            Assert.That(root.Notebook.Cards.Any(c => c.Picked), Is.False);
            Assert.That(root.Notebook.Hint, Is.EqualTo(UiText.LinkHint));
            Assert.That(root.State.flags.Any(f => f.StartsWith("linked_")), Is.False);
        }

        [Test]
        public void APairThatMeansNothingCostsNothing()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            Assert.That(LinkRules.Find(data, "memo", "plan"), Is.Null);
            Assert.That(LinkRules.Find(data, "plan", "power").id, Is.EqualTo("wall"), "순서를 바꿔 골라도 이어져야 한다.");
        }

        [Test]
        public void InsightsAreKeptAcrossASave()
        {
            HoldMemoAndOrder();
            root.OpenNotebook();
            root.PickForLink("memo");
            root.PickForLink("order");
            PressToEnd();

            RestartGame();
            root.ContinueGame();
            root.OpenNotebook();
            Assert.That(root.Notebook.Insights.Count(), Is.EqualTo(1));
        }

        [Test]
        public void EveryChapterHasPairsToJoin()
        {
            foreach (string id in new[] { "ch1", "ch2", "ch3", "ch4", "ch5" })
            {
                var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, id));
                Assert.That(data.links.Count, Is.GreaterThanOrEqualTo(2), id);
                // Loaded on its own a chapter cannot see the chapters before it, so only the pairs are looked at.
                Assert.That(ChapterValidator.Validate(data).Where(e => e.Contains("links.json")), Is.Empty, id);
            }
        }

        [Test]
        public void LinkToEvidenceOfAnotherChapterIsCaught()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            var scene = new DialogueDef();
            scene.lines.Add(data.links[0].scene.lines[0]);
            data.links.Add(new LinkDef { id = "bad", a = "memo", b = "report", note = "x", scene = scene });
            Assert.That(ChapterValidator.Validate(data).Any(e => e.Contains("links.json bad")), Is.True);
        }

        [Test]
        public void CatchingAContradictionJoltsTheScreenAndChangesTheFace()
        {
            HoldMemoAndOrder();
            root.OpenMoveMenu();
            root.MoveTo("common");
            root.PressHotspot("senior");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            int jolts = root.Impact.PlayCount;

            var stage = root.CurrentConfront.stages[0];
            int at = stage.statements.FindIndex(s => s.contradiction != "");
            for (int i = 0; i < at; i++) root.NextStatement();
            root.PresentEvidence(stage.statements[at].contradiction);

            Assert.That(root.Mark.IsPlaying, Is.True);
            Assert.That(root.Impact.PlayCount, Is.EqualTo(jolts + 1));
            Assert.That(root.Sound.Ducked, Is.True);
            Assert.That(root.Dialogue.Portrait.CurrentName, Is.EqualTo("senior_troubled"));
        }

        [Test]
        public void ClosingScreenShowsWhatComesNextBeforeTheNextChapter()
        {
            PressToEnd();
            root.EndChapter();
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo(UiText.NextChapter));

            root.LeaveEnding();
            Assert.That(root.ShowingPreview, Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.Ending.Title, Is.EqualTo(UiText.PreviewTitle));
            Assert.That(root.Ending.Body, Is.EqualTo(root.Data.chapter.ending.preview));
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch1"));

            root.LeaveEnding();
            Assert.That(root.ShowingPreview, Is.False);
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
        }
    }
}
