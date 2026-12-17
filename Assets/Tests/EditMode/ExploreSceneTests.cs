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
            Assert.That(root.Choices.Press("12층 공용 공간"), Is.True);

            var senior = root.Explore.Buttons.First(b => b.Id == "senior");
            Assert.That(senior.Figure, Is.EqualTo("senior_normal"));
            Assert.That(root.Explore.Buttons.Where(b => b.Id != "senior").All(b => b.Figure == null), Is.True,
                "사람이 없는 조사 지점에는 인물 그림이 없다.");

            senior.Press();
            Assert.That(root.Explore.IsVisible, Is.False, "대화 중에는 가운데의 인물 그림 하나만 보인다.");
        }

        [Test]
        public void APlaceWithSomethingNewToSayLooksNewAgain()
        {
            PressToEnd();
            root.OpenMoveMenu();
            root.MoveTo("common");
            PressToEnd();
            root.PressHotspot("water");
            PressToEnd();
            Assert.That(root.Explore.Buttons.First(b => b.Id == "water").Seen, Is.True);

            // Something the player now holds changes what is said there: it must not stay greyed out.
            root.State.AddEvidence("power");
            root.ShowExplore();
            Assert.That(root.Explore.Buttons.First(b => b.Id == "water").Seen, Is.False, "새로 들을 말이 생긴 곳은 다시 밝아져야 한다.");

            root.PressHotspot("water");
            PressToEnd();
            Assert.That(root.Explore.Buttons.First(b => b.Id == "water").Seen, Is.True);
        }

        [Test]
        public void WhatAPressItselfChangedIsNotNews()
        {
            PressToEnd();
            root.PressHotspot("tray");
            PressToEnd();
            SolveOpenPuzzle();
            // The tray now has an afterthought to say, but only because its own puzzle was solved.
            Assert.That(root.Explore.Buttons.First(b => b.Id == "tray").Seen, Is.True);
        }

        [Test]
        public void APuzzlePutAsideLeavesItsPlaceLookingUnfinished()
        {
            PressToEnd();
            root.PressHotspot("tray");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            root.LeavePuzzle();
            Assert.That(root.Explore.Buttons.First(b => b.Id == "tray").Seen, Is.False, "풀지 않고 나온 곳은 다 본 곳처럼 보이면 안 된다.");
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
        public void MoveListShowsLockedCorridorWithReason()
        {
            root.Choices.Press(UiText.Move);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Move));
            Assert.That(root.Explore.IsVisible, Is.False);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.MovePrompt));

            var list = root.Choices.Current;
            Assert.That(list.Select(c => c.Label), Is.EqualTo(new[] { "내 자리", "12층 공용 공간", "17층 복도 (답하지 못한 물음이 있다)" }));
            Assert.That(list.Select(c => c.Enabled), Is.EqualTo(new[] { true, true, false }));

            // A locked place cannot be chosen, by button or otherwise.
            Assert.That(root.Choices.Press("17층 복도 (답하지 못한 물음이 있다)"), Is.False);
            Assert.That(root.MoveTo("corr"), Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Move));
            Assert.That(root.State.location, Is.EqualTo("desk"));
        }

        [Test]
        public void CanGoBackAndForthBetweenDeskAndCommonSpace()
        {
            root.OpenMoveMenu();
            Assert.That(root.Choices.Press("12층 공용 공간"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo("common"));
            Assert.That(root.LocationLabel, Is.EqualTo("12층 공용 공간"));
            Assert.That(root.Dialogue.Background.CurrentName, Is.EqualTo("bg_common"));
            Assert.That(HotspotIds(), Is.EqualTo(new[] { "board", "water", "senior", "copier" }));

            root.OpenMoveMenu();
            Assert.That(root.Choices.Press("내 자리"), Is.True);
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
                // What was found at one spot may give another something new to say: that one is lit
                // again. Reading those too leaves nothing new, and it does not go on for ever.
                for (int round = 0; round < 5 && root.Explore.Buttons.Any(b => !b.Seen); round++)
                    foreach (string hotspotId in root.Explore.Buttons.Where(b => !b.Seen).Select(b => b.Id).ToList())
                    {
                        root.PressHotspot(hotspotId);
                        PressToEnd();
                        if (root.Mode == GameMode.Puzzle) SolveOpenPuzzle();
                        if (root.Mode == GameMode.Confront) root.LeaveConfront();
                    }
                Assert.That(root.Explore.Buttons.Where(b => !b.Seen).Select(b => b.Id), Is.Empty.Or.EquivalentTo(new[] { "senior" }),
                    "추궁을 끝내지 않고 나온 사수 말고는 다 본 곳이어야 한다.");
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
            Assert.That(root.Choices.Current.Select(c => c.Label), Does.Contain("17층 복도"));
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
