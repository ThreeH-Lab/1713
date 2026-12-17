using System.IO;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Autosave and continue (game-spec 3.8), through the real game scene.</summary>
    public class SaveSceneTests : SceneTestBase
    {
        void Go(string locationId)
        {
            root.OpenMoveMenu();
            Assert.That(root.MoveTo(locationId), Is.True);
            PressToEnd();
        }

        [Test]
        public void NoSaveMeansContinueCannotBePressed()
        {
            root.ShowTitle();
            Assert.That(File.Exists(TestSavePath), Is.False);
            Assert.That(root.Title.ContinueEnabled, Is.False);
            root.ContinueGame();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Title));
        }

        [Test]
        public void QuittingAndContinuingKeepsThePlaceAndTheEvidence()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();
            root.PressHotspot("drawer");
            PressToEnd();
            Go("common");
            root.PressHotspot("water");
            PressToEnd();

            var before = root.State;
            RestartGame();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Title));
            Assert.That(root.Title.ContinueEnabled, Is.True);

            root.ContinueGame();
            Assert.That(root.Title.IsVisible, Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.Dialogue.IsPlaying, Is.False, "이어하기는 대화를 다시 틀지 않는다.");
            Assert.That(root.State.location, Is.EqualTo("common"));
            Assert.That(root.LocationLabel, Is.EqualTo("12층 공용 공간"));
            Assert.That(root.State.evidence, Is.EqualTo(new[] { "memo", "note" }));
            Assert.That(root.State.flags, Is.EquivalentTo(before.flags));
            Assert.That(root.State.seenHotspots, Is.EquivalentTo(before.seenHotspots));
            Assert.That(root.Notebook.CountLabel, Is.EqualTo(string.Format(UiText.NotebookButton, 2)));
            Assert.That(root.Explore.IsVisible, Is.True);
        }

        [Test]
        public void RideAfterContinueStartsFromTheSavedPlacesFloor()
        {
            PressToEnd();
            root.State.SetFlag("answered_corridor");
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.True);
            PressToEnd();

            RestartGame();
            root.ContinueGame();
            Assert.That(root.State.location, Is.EqualTo("corr"));
            Assert.That(root.Ride.PlayCount, Is.EqualTo(0), "이어하기는 전환 없이 그 자리에서 시작한다.");
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("desk"), Is.True);
            Assert.That(root.Ride.From, Is.EqualTo("17"));
            Assert.That(root.Ride.To, Is.EqualTo("12"));
        }

        [Test]
        public void FlagsSetAtTheEndOfADialogueAreKept()
        {
            root.State.AddEvidence("note");
            root.State.AddEvidence("power");
            root.State.AddEvidence("plan");
            PressToEnd();

            // The three clues' line played on the way to the explore screen.
            Assert.That(root.State.HasFlag(GameState.FiredFlag("all_clues")), Is.True);
            AnswerQuestion("corridor");
            PressToEnd();
            RestartGame();
            root.ContinueGame();
            Assert.That(root.Dialogue.IsPlaying, Is.False, "한 번만 나오는 대사가 이어하기 뒤에 다시 나오면 안 된다.");
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.True);
        }

        [TestCase("")]
        [TestCase("{ this is not json")]
        [TestCase("{\"version\":2,\"chapter\":\"ch1\",\"location\":\"nowhere\"}")]
        [TestCase("{\"version\":2,\"chapter\":\"ch9\",\"location\":\"desk\"}")]
        [TestCase("{\"version\":2,\"chapter\":\"ch1\",\"location\":\"desk\",\"evidence\":[\"no_such_thing\"]}")]
        [TestCase("{\"version\":2,\"chapter\":\"ch1\",\"location\":\"corr\",\"evidence\":[\"note\"]}")]
        [TestCase("{\"chapter\":\"ch1\",\"location\":\"desk\"}")]
        public void BrokenSaveStartsFromTheBeginning(string contents)
        {
            File.WriteAllText(TestSavePath, contents);
            RestartGame();
            Assert.That(root.Title.ContinueEnabled, Is.False);
            root.ContinueGame();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Title));

            root.NewGame();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf(root.Data.chapter.intro)));
            PressToEnd();
            Assert.That(root.State.location, Is.EqualTo("desk"));
            Assert.That(root.State.evidence, Is.Empty);

            // The first autosave replaces the broken file with a good one.
            Assert.That(new SaveStore(TestSavePath).Load(), Is.Not.Null);
        }

        [Test]
        public void StartingOverReplacesTheOldSave()
        {
            PressToEnd();
            root.PressHotspot("drawer");
            PressToEnd();
            RestartGame();

            root.NewGame();
            PressToEnd();
            RestartGame();
            root.ContinueGame();
            Assert.That(root.State.evidence, Is.Empty);
            Assert.That(root.State.location, Is.EqualTo("desk"));
        }

        [Test]
        public void ASaveWrittenNowIsContinued()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();

            RestartGame();
            Assert.That(root.CanContinue, Is.True);
        }

        [Test]
        public void SaveFromBeforeQuestionsIsNotContinued()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();

            // The same file as an older build wrote it: no version in it.
            var old = UnityEngine.JsonUtility.FromJson<GameState>(File.ReadAllText(TestSavePath));
            old.version = 0;
            File.WriteAllText(TestSavePath, UnityEngine.JsonUtility.ToJson(old, true));

            RestartGame();
            Assert.That(root.CanContinue, Is.False);
            Assert.That(root.Title.ContinueEnabled, Is.False);
            root.NewGame();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue), "처음부터는 시작할 수 있어야 한다.");
        }
    }
}
