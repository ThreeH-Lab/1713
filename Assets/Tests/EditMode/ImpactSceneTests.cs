using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// The jolt when a contradiction lands, and the card about the next chapter. Played in chapter 1.
    /// </summary>
    public class ImpactSceneTests : SceneTestBase
    {
        // The directive in hand: what the senior can be questioned with.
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
        public void AStatementCanBeExposedByMoreThanOnePieceOfEvidence()
        {
            HoldMemoAndOrder();
            root.OpenMoveMenu();
            root.MoveTo("common");
            root.PressHotspot("senior");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));

            var stage = root.CurrentConfront.stages[0];
            int at = stage.statements.FindIndex(s => s.contradiction != "");
            // Another thing the player holds says the same: it has to be taken as well.
            string other = stage.statements[at].contradiction == "memo" ? "order" : "memo";
            stage.statements[at].also.Add(other);
            for (int i = 0; i < at; i++) root.NextStatement();
            int jolts = root.Impact.PlayCount;
            root.PresentEvidence(other);

            Assert.That(root.Mark.IsPlaying, Is.True, "같은 것을 말해 주는 다른 증거도 받아들여야 한다.");
            Assert.That(root.Impact.PlayCount, Is.EqualTo(jolts + 1));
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
