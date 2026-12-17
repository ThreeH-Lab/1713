using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    public class ExploreSceneTests : SceneTestBase
    {
        [SetUp]
        public void SkipIntro() => PressToEnd();

        [Test]
        public void AfterIntroTheDeskIsShownWithItsHotspots()
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo("desk"));
            Assert.That(root.LocationLabel, Is.EqualTo("내 자리"));
            Assert.That(root.Dialogue.Background.CurrentName, Is.EqualTo("bg_desk"));
            Assert.That(root.Explore.IsVisible, Is.True);
            Assert.That(HotspotIds(), Is.EqualTo(new[] { "memo", "next", "tray", "drawer" }));
            Assert.That(root.Explore.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "메모지", "옆자리", "결재함", "서랍" }));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.ExplorePrompt));
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(new[] { UiText.Move }));
        }

        [Test]
        public void PressingAHotspotPlaysItsDialogueAndReturns()
        {
            root.Explore.Buttons.First(b => b.Id == "drawer").Press();

            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(root.Explore.IsVisible, Is.False, "대화 중에는 조사 지점을 숨긴다.");
            Assert.That(root.Choices.Current, Is.Empty);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("desk_drawer")));

            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.Explore.IsVisible, Is.True);
            Assert.That(root.State.HasEvidence("note"), Is.True);
            Assert.That(root.Dialogue.Background.CurrentName, Is.EqualTo("bg_desk"));
        }

        [Test]
        public void APersonStandsAtTheirSpotAndLeavesTheSceneWhileTalking()
        {
            root.OpenMoveMenu();
            Assert.That(root.Floors.Press("common"), Is.True);

            var senior = root.Explore.Buttons.First(b => b.Id == "senior");
            Assert.That(senior.Figure, Is.EqualTo("senior_normal"));
            Assert.That(root.Explore.Buttons.Where(b => b.Id != "senior").All(b => b.Figure == null), Is.True,
                "사람이 없는 조사 지점에는 인물 그림이 없다.");

            senior.Press();
            Assert.That(root.Explore.IsVisible, Is.False, "대화 중에는 가운데의 인물 그림 하나만 보인다.");
        }

        [Test]
        public void SeenHotspotIsDimmedAndOthersAreNot()
        {
            Assert.That(root.Explore.Buttons.All(b => !b.Seen), Is.True);
            root.PressHotspot("next");
            PressToEnd();

            Assert.That(root.Explore.Buttons.First(b => b.Id == "next").Seen, Is.True);
            Assert.That(root.Explore.Buttons.Where(b => b.Id != "next").All(b => !b.Seen), Is.True);
            Assert.That(root.State.IsSeen("desk", "next"), Is.True);
        }

        [Test]
        public void ReactionDependsOnEvidence()
        {
            root.PressHotspot("tray");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("desk_tray_before")));
            PressToEnd();

            // The tray opens puzzle 01. Solving it gives the order.
            SolveOpenPuzzle();
            Assert.That(root.State.HasEvidence("order"), Is.True);
            root.PressHotspot("tray");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("desk_tray_after")));
            PressToEnd();
        }

        [Test]
        public void MoveListShowsFloorsWithLockedCorridorAndReason()
        {
            root.Choices.Press(UiText.Move);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Move));
            Assert.That(root.Explore.IsVisible, Is.False);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.MovePrompt));
            Assert.That(root.Choices.Current, Is.Empty);
            Assert.That(root.Floors.IsVisible, Is.True);

            var rows = root.Floors.Rows;
            Assert.That(rows.Select(r => r.Label), Is.EqualTo(new[] { "17", "12" }));
            Assert.That(rows.Select(r => r.Current), Is.EqualTo(new[] { false, true }));
            Assert.That(rows[0].Options.Select(o => o.Label), Is.EqualTo(new[] { "17층 복도 (답하지 못한 물음이 있다)" }));
            Assert.That(rows[1].Options.Select(o => o.Label), Is.EqualTo(new[] { "내 자리", "12층 공용 공간" }));
            // What is drawn is what the rows say: a tag per floor, a button per place.
            Assert.That(root.Floors.FloorTags, Is.EqualTo(new[] { "17", "12" }));
            Assert.That(root.Floors.PlaceLabels, Is.EqualTo(new[] { "17층 복도 (답하지 못한 물음이 있다)", "내 자리", "12층 공용 공간" }));

            // A locked place cannot be chosen, by button or otherwise.
            Assert.That(root.Floors.Press("corr"), Is.False);
            Assert.That(root.MoveTo("corr"), Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Move));
            Assert.That(root.State.location, Is.EqualTo("desk"));
        }

        [Test]
        public void PressingAPlaceOnThePanelGoesThere()
        {
            root.OpenMoveMenu();
            Assert.That(root.Floors.Press("common"), Is.True);
            Assert.That(root.State.location, Is.EqualTo("common"));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.Floors.IsVisible, Is.False);
            Assert.That(root.Floors.Press("desk"), Is.False, "닫힌 버튼판은 눌리지 않는다.");
        }

        [Test]
        public void FloorPanelIsHiddenWheneverMoveModeEnds()
        {
            // The notebook brings the player back to the explore screen.
            root.OpenMoveMenu();
            root.OpenNotebook();
            Assert.That(root.Floors.IsVisible, Is.False);
            root.CloseNotebook();

            // Pressing the place the player is in closes the list.
            root.OpenMoveMenu();
            Assert.That(root.Floors.Press("desk"), Is.True);
            Assert.That(root.Floors.IsVisible, Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            // Starting over from the title leaves nothing of the list behind.
            root.OpenMoveMenu();
            RestartGame();
            Assert.That(root.Floors.IsVisible, Is.False);
        }

        // ---- the ride between floors ----

        // Opens the 17th floor the short way. In chapter 1 the desk and the common space are on 12.
        void UnlockCorridor() => root.State.SetFlag("answered_corridor");

        [Test]
        public void SameFloorMoveHasNoRide()
        {
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("common"), Is.True);
            Assert.That(root.Ride.PlayCount, Is.EqualTo(0));
            Assert.That(root.Ride.IsPlaying, Is.False);
        }

        [Test]
        public void RefusedMoveHasNoRide()
        {
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.False);
            Assert.That(root.Ride.PlayCount, Is.EqualTo(0));
            Assert.That(root.Ride.IsPlaying, Is.False);
        }

        [Test]
        public void MovingToAnotherFloorPlaysTheRideOverTheNewPlace()
        {
            UnlockCorridor();
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.True);
            // The place has already changed: the ride is only drawn over it.
            Assert.That(root.State.location, Is.EqualTo("corr"));
            Assert.That(root.Floors.IsVisible, Is.False);
            Assert.That(root.Ride.IsPlaying, Is.True);
            Assert.That(root.Ride.From, Is.EqualTo("12"));
            Assert.That(root.Ride.To, Is.EqualTo("17"));
            Assert.That(root.Ride.Shown, Is.EqualTo("12"));
            Assert.That(root.Ride.PlayCount, Is.EqualTo(1));
        }

        [Test]
        public void RideShowsTheArrivalFloorHalfwayThenEndsByItself()
        {
            UnlockCorridor();
            root.OpenMoveMenu();
            root.MoveTo("corr");
            root.Ride.Tick(FloorRide.Seconds * 0.4f);
            Assert.That(root.Ride.Shown, Is.EqualTo("12"));
            root.Ride.Tick(FloorRide.Seconds * 0.2f);
            Assert.That(root.Ride.Shown, Is.EqualTo("17"));
            Assert.That(root.Ride.IsPlaying, Is.True);
            root.Ride.Tick(FloorRide.Seconds * 0.5f);
            Assert.That(root.Ride.IsPlaying, Is.False);
            Assert.That(root.Ride.IsVisible, Is.False);
        }

        [Test]
        public void PressingTheRideEndsIt()
        {
            UnlockCorridor();
            root.OpenMoveMenu();
            root.MoveTo("corr");
            Assert.That(root.Ride.IsVisible, Is.True);
            root.Ride.Skip();
            Assert.That(root.Ride.IsPlaying, Is.False);
            Assert.That(root.Ride.IsVisible, Is.False);
            Assert.That(root.State.location, Is.EqualTo("corr"));
            // Ticks after the end change nothing.
            root.Ride.Tick(FloorRide.Seconds);
            Assert.That(root.Ride.IsVisible, Is.False);
        }

        [Test]
        public void ASecondRideReplacesTheFirst()
        {
            UnlockCorridor();
            root.OpenMoveMenu();
            root.MoveTo("corr");
            PressToEnd();
            root.Ride.Tick(FloorRide.Seconds * 0.7f);

            // Back down while the first ride is still on screen.
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("desk"), Is.True);
            Assert.That(root.Ride.From, Is.EqualTo("17"));
            Assert.That(root.Ride.To, Is.EqualTo("12"));
            Assert.That(root.Ride.Shown, Is.EqualTo("17"), "새 전환은 처음부터 다시 돈다.");
            Assert.That(root.Ride.PlayCount, Is.EqualTo(2));
            Assert.That(root.Ride.IsPlaying, Is.True);
            root.Ride.Tick(FloorRide.Seconds * 1.1f);
            Assert.That(root.Ride.IsPlaying, Is.False);
        }

        [Test]
        public void CanGoBackAndForthBetweenDeskAndCommonSpace()
        {
            root.OpenMoveMenu();
            Assert.That(root.Floors.Press("common"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo("common"));
            Assert.That(root.LocationLabel, Is.EqualTo("12층 공용 공간"));
            Assert.That(root.Dialogue.Background.CurrentName, Is.EqualTo("bg_common"));
            Assert.That(HotspotIds(), Is.EqualTo(new[] { "board", "water", "senior", "copier" }));

            root.OpenMoveMenu();
            Assert.That(root.Floors.Press("desk"), Is.True);
            Assert.That(root.State.location, Is.EqualTo("desk"));
            Assert.That(HotspotIds(), Is.EqualTo(new[] { "memo", "next", "tray", "drawer" }));
        }

        [Test]
        public void EveryHotspotInDeskAndCommonSpaceCanBeRead()
        {
            foreach (string locationId in new[] { "desk", "common" })
            {
                root.OpenMoveMenu();
                Assert.That(root.MoveTo(locationId), Is.True);
                foreach (string hotspotId in HotspotIds())
                {
                    root.PressHotspot(hotspotId);
                    Assert.That(root.Dialogue.IsPlaying, Is.True, $"{locationId}.{hotspotId}를 눌러도 대화가 나오지 않는다.");
                    PressToEnd();
                    if (root.Mode == GameMode.Puzzle) SolveOpenPuzzle();
                    if (root.Mode == GameMode.Confront) root.LeaveConfront();
                    Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), $"{locationId}.{hotspotId} 뒤에 조사 화면으로 돌아오지 않는다.");
                }
                Assert.That(root.Explore.Buttons.All(b => b.Seen), Is.True);
            }

            // Everything the two places give, the three puzzles included. With it the question
            // about the corridor can be answered, and that opens the corridor.
            Assert.That(root.State.evidence, Is.EquivalentTo(new[] { "memo", "order", "note", "power", "plan" }));
            AnswerQuestion("corridor");
            PressToEnd();
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.True);
        }

        [Test]
        public void ThreeCluesTriggerOneLineThenUnlockTheCorridor()
        {
            root.State.AddEvidence("note");
            root.State.AddEvidence("power");
            root.State.AddEvidence("plan");

            // Coming back to the explore screen plays the trigger once.
            root.PressHotspot("next");
            PressThroughLine();
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("all_clues")));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            root.PressHotspot("next");
            PressThroughLine();
            Assert.That(root.Dialogue.IsPlaying, Is.False, "트리거 대사는 한 번만 나온다.");

            // The clues alone do not open the corridor: the player has to put them together.
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.False);
            root.MoveTo("desk");
            AnswerQuestion("corridor");
            PressToEnd();

            root.OpenMoveMenu();
            Assert.That(root.Floors.PlaceLabels, Does.Contain("17층 복도"));
            Assert.That(root.MoveTo("corr"), Is.True);

            // First entry plays the corridor's opening line, then shows its hotspots.
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("corr_enter")));
            PressToEnd();
            Assert.That(root.State.location, Is.EqualTo("corr"));
            Assert.That(HotspotIds(), Is.EqualTo(new[] { "door", "cctv", "wall" }));

            // Second entry does not replay it.
            root.OpenMoveMenu();
            root.MoveTo("desk");
            root.OpenMoveMenu();
            root.MoveTo("corr");
            Assert.That(root.Dialogue.IsPlaying, Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }
    }
}
