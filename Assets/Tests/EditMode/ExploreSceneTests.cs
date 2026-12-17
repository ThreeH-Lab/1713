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

            // The end of the chapter closes it too.
            root.OpenMoveMenu();
            root.EndChapter();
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
        public void InTheEditorARideEndsAsItStarts()
        {
            // No frames run here, so nothing would ever end a ride: it is over at once and the place opens.
            UnlockCorridor();
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.True);
            Assert.That(root.State.location, Is.EqualTo("corr"));
            Assert.That(root.Ride.PlayCount, Is.EqualTo(1));
            Assert.That(root.Ride.From, Is.EqualTo("12"));
            Assert.That(root.Ride.To, Is.EqualTo("17"));
            Assert.That(root.Ride.IsPlaying, Is.False);
            Assert.That(root.Ride.IsVisible, Is.False);
        }

        // The ride as the player gets it: it stays on screen until time passes or a press ends it.
        void RideToTheCorridor()
        {
            UnlockCorridor();
            root.Ride.Stepped = true;
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.True);
        }

        [Test]
        public void ThePlaceOpensWhenTheRideIsOver()
        {
            RideToTheCorridor();
            Assert.That(root.Floors.IsVisible, Is.False);
            Assert.That(root.Ride.IsPlaying, Is.True);
            Assert.That(root.Ride.IsVisible, Is.True);
            Assert.That(root.Ride.Shown, Is.EqualTo("12"));
            Assert.That(root.State.location, Is.EqualTo("desk"), "전환이 끝나기 전에는 아직 떠난 곳이다.");
            Assert.That(root.Dialogue.IsPlaying, Is.False, "도착한 곳의 첫 장면은 막 뒤에서 시작하지 않는다.");

            root.Ride.Tick(FloorRide.Seconds * 0.4f);
            Assert.That(root.Ride.Shown, Is.EqualTo("12"));
            root.Ride.Tick(FloorRide.Seconds * 0.2f);
            Assert.That(root.Ride.Shown, Is.EqualTo("17"));
            Assert.That(root.State.location, Is.EqualTo("desk"));

            root.Ride.Tick(FloorRide.Seconds * 0.5f);
            Assert.That(root.Ride.IsPlaying, Is.False);
            Assert.That(root.Ride.IsVisible, Is.False);
            Assert.That(root.State.location, Is.EqualTo("corr"));
            // The corridor's opening scene starts now, in sight.
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf(root.CurrentLocation.enterOnce)));
        }

        [Test]
        public void PressingTheRideEndsItAndOpensThePlace()
        {
            RideToTheCorridor();
            root.Ride.Skip();
            Assert.That(root.Ride.IsPlaying, Is.False);
            Assert.That(root.Ride.IsVisible, Is.False);
            Assert.That(root.State.location, Is.EqualTo("corr"));
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            // Nothing happens twice: more time, or another press, changes nothing.
            root.Ride.Tick(FloorRide.Seconds);
            root.Ride.Skip();
            Assert.That(root.Ride.PlayCount, Is.EqualTo(1));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf(root.CurrentLocation.enterOnce)));
        }

        [Test]
        public void ALongFrameDoesNotSwallowTheRide()
        {
            RideToTheCorridor();
            // The frame in which the new picture loads can be long. The ride still gets its time.
            root.Ride.Tick(5f);
            Assert.That(root.Ride.IsPlaying, Is.True);
            Assert.That(root.Ride.Shown, Is.EqualTo("12"));
        }

        [Test]
        public void NoOtherMoveDuringARide()
        {
            RideToTheCorridor();
            Assert.That(root.MoveTo("common"), Is.False);
            Assert.That(root.Ride.PlayCount, Is.EqualTo(1));
            root.Ride.Skip();
            Assert.That(root.State.location, Is.EqualTo("corr"));
        }

        [Test]
        public void TheTitleLeavesNothingOfTheMoveBehind()
        {
            root.OpenMoveMenu();
            root.ShowTitle();
            Assert.That(root.Floors.IsVisible, Is.False);

            // A ride cut short by the title goes nowhere.
            RestartGame();
            root.NewGame();
            PressToEnd();
            RideToTheCorridor();
            root.ShowTitle();
            Assert.That(root.Ride.IsVisible, Is.False);
            Assert.That(root.Ride.IsPlaying, Is.False);
            Assert.That(root.State.location, Is.EqualTo("desk"));
        }

        [Test]
        public void TheVeilOfTheRideIsPressedToEndIt()
        {
            var veil = root.gameObject.scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<UnityEngine.UI.Button>(true)).Single(b => b.name == "FloorRide");
            Assert.That(veil.onClick.GetPersistentEventCount(), Is.EqualTo(1));
            Assert.That(veil.onClick.GetPersistentMethodName(0), Is.EqualTo(nameof(FloorRide.Skip)));
        }

        [Test]
        public void ManyLongPlacesOnOneFloorWrapAndStayInsideThePanel()
        {
            // Chapter 5 has five places on the 17th floor, most with a reason after the name.
            MoveOption Option(string id, string label, bool unlocked) =>
                new MoveOption { Location = new LocationDef { id = id, name = label, floor = "17" }, Unlocked = unlocked, Label = label };
            var rows = new[] { "20", "17", "12", "1", "B1", "out" }.Select(f => new FloorRow { Floor = f, Label = FloorRules.Label(f) }).ToList();
            rows[1].Current = true;
            rows[1].Options.AddRange(new[]
            {
                Option("sec", "비서실", true), Option("corr", "17층 복도", true),
                Option("chair", "회장실 (회장님이 부르시면)", false), Option("night", "17층 복도, 밤 (회장님을 만난 뒤에)", false),
                Option("room", "1713호 (17층으로 올라가야)", false),
            });
            foreach (var row in rows.Where(r => r.Options.Count == 0))
                row.Options.Add(Option("p" + row.Floor, "아주 긴 이름을 가진 어느 장소 (아직 갈 이유가 없다고 길게 적은 이유)", false));

            root.Floors.Show(rows, _ => { });
            var area = root.Floors.Area.rect.size;
            var pieces = root.Floors.Pieces.ToList();
            Assert.That(pieces.Count, Is.EqualTo(6 + 10));
            var rects = pieces.Select(p => new UnityEngine.Rect(p.anchoredPosition.x, -p.anchoredPosition.y, p.sizeDelta.x, p.sizeDelta.y)).ToList();
            for (int i = 0; i < rects.Count; i++)
            {
                Assert.That(rects[i].xMin >= 0 && rects[i].yMin >= 0 && rects[i].xMax <= area.x && rects[i].yMax <= area.y, Is.True,
                    $"{pieces[i].name}이 버튼판 밖으로 나갔다: {rects[i]}");
                for (int j = i + 1; j < rects.Count; j++)
                    Assert.That(rects[i].Overlaps(rects[j]), Is.False, $"{pieces[i].name}과 {pieces[j].name}이 겹친다.");
            }
            // Every button is as wide as its words need.
            foreach (var button in pieces.Skip(6))
            {
                var label = button.GetComponentInChildren<TMPro.TMP_Text>();
                Assert.That(label.preferredWidth, Is.GreaterThan(40f), button.name + "의 글자 폭을 잴 수 없다.");
                Assert.That(button.sizeDelta.x, Is.GreaterThanOrEqualTo(label.preferredWidth), button.name);
            }
            // The 17th floor went on to a second line under its one tag.
            Assert.That(root.Floors.FloorTags.Count(t => t == "17"), Is.EqualTo(1));
            var seventeenth = pieces.Where(p => new[] { "sec", "corr", "chair", "night", "room" }.Contains(p.name))
                .Select(p => p.anchoredPosition.y).Distinct().Count();
            Assert.That(seventeenth, Is.EqualTo(2));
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
