using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// M21: chapter 4 played the way a player would, from the first press of chapter 1 to the
    /// closing screen of chapter 4. The night's gates, the ending card at the front door, the
    /// optional advisor, what is left on record for the last chapter, and continuing from a save.
    /// </summary>
    public class Chapter4FlowSceneTests : Chapter4Steps
    {
        // ---- whole run ----

        [Test]
        public void FromChapter1ToTheEndOfChapter4WithoutTheAdvisor()
        {
            EnterChapter4();
            WaitForTheNight();
            GoUp();
            OpenTheWall();
            HearHerOut();

            // The first press only asks. The second one ends the day.
            Read("sec", "leave");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasFlag("asked_leave"), Is.True);
            root.PressHotspot("leave");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("sec_leave_plain")));
            PressToEnd();

            // Chapters 1 to 3: 14. Chapter 4: thursday, door, drafts, haewon, sister, confession.
            AssertChapter4Ending(20);
            foreach (string id in new[] { "files", "door", "haewon", "sister", "confession" })
                Assert.That(root.Ending.List, Does.Contain(root.Data.FindEvidence(id).name));

            // Nothing that the last chapter looks for was done on this run.
            Assert.That(root.State.HasEvidence("report"), Is.False);
            foreach (string flag in new[] { "chat4_done", "chat5_done", "stayed", "talked_to_advisor", "seen_dropout" })
                Assert.That(root.State.HasFlag(flag), Is.False, flag);

            // The closing screen leads on to the last chapter.
            LeaveTheClosingScreen("ch5");
        }

        [Test]
        public void HearingEverythingLeavesTheRecordTheLastChapterLooksFor()
        {
            EnterChapter4(openChat4: true);
            WaitForTheNight(openChat5: true);
            GoUp();
            OpenTheWall();
            HearHerOut();
            Read("room", "piano");
            Assert.That(root.State.HasFlag("stayed"), Is.True);
            ConfrontTheAdvisor();

            // With the report in the bag the day ends on the first press, with its own words.
            Go("sec");
            root.PressHotspot("leave");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("sec_leave_report")));
            bool sawTheReport = false;
            string line = root.Data.FindDialogue("sec_leave_report").lines[3].text;
            for (int guard = 0; guard < 100 && root.Dialogue.IsPlaying; guard++)
            {
                if (root.Dialogue.View.Body == line) sawTheReport = true;
                PressThroughLine();
            }
            Assert.That(sawTheReport, Is.True);

            AssertChapter4Ending(21);
            Assert.That(root.Ending.List, Does.Contain(root.Data.FindEvidence("report").name));
            foreach (string flag in new[] { "chat4_done", "chat5_done", "stayed" })
                Assert.That(root.State.HasFlag(flag), Is.True, flag);
        }

        // ---- gates ----

        [Test]
        public void SeventeenthFloorRowFitsOnScreenInChapterFour()
        {
            EnterChapter4();
            root.OpenMoveMenu();
            var row = root.Floors.Rows.Single(r => r.Label == "17");
            Assert.That(row.Options.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(row.Options.Count(o => !o.Unlocked), Is.GreaterThanOrEqualTo(2), "잠긴 이유가 붙은 긴 이름이 있어야 한다.");

            // Measured in the panel's own area, which has a fixed size inside the 1920x1080 frame.
            var area = root.Floors.Area.rect.size;
            Assert.That(area.x, Is.LessThanOrEqualTo(1920f));
            Assert.That(area.y, Is.LessThanOrEqualTo(720f));
            var pieces = root.Floors.Pieces.Select(p => (p.name, rect: TopLeftRect(p))).ToList();
            Assert.That(pieces.Count, Is.EqualTo(root.Floors.FloorTags.Count() + root.Floors.PlaceLabels.Count()));
            foreach (var p in pieces)
            {
                Assert.That(p.rect.width, Is.GreaterThan(60f), p.name);
                Assert.That(p.rect.xMin >= 0 && p.rect.yMin >= 0 && p.rect.xMax <= area.x && p.rect.yMax <= area.y, Is.True,
                    $"{p.name}이 버튼판 밖으로 나갔다: {p.rect}");
            }
            for (int i = 0; i < pieces.Count; i++)
                for (int j = i + 1; j < pieces.Count; j++)
                    Assert.That(pieces[i].rect.Overlaps(pieces[j].rect), Is.False, $"{pieces[i].name}과 {pieces[j].name}이 겹친다.");
        }

        // A piece is pinned to the area's top left corner; y grows downwards here.
        static UnityEngine.Rect TopLeftRect(UnityEngine.RectTransform rt) =>
            new UnityEngine.Rect(rt.anchoredPosition.x, -rt.anchoredPosition.y, rt.sizeDelta.x, rt.sizeDelta.y);

        [Test]
        public void TheLiftInTheStoryIsNotARide()
        {
            EnterChapter4();
            WaitForTheNight();
            Go("lobby");
            int before = root.Ride.PlayCount;
            Assert.That(before, Is.GreaterThan(0), "17층에서 로비로 내려올 때는 전환이 나온다.");

            // The lift she takes at night is a scene of its own: the dialogue moves her, no ride over it.
            root.PressHotspot("elevator");
            PressToEnd();
            Assert.That(root.State.location, Is.EqualTo("night"));
            Assert.That(root.Ride.PlayCount, Is.EqualTo(before));
        }

        [Test]
        public void EachPlaceOpensOnlyAfterTheOneBefore()
        {
            EnterChapter4();
            foreach (string place in new[] { "lobby", "night", "room", "advisor" })
                Assert.That(CanGo(place), Is.False, place);

            // The cleaning lady says nothing until father's second bundle has been read.
            Read("corr", "nanny");
            Assert.That(root.State.HasEvidence("thursday"), Is.False);
            // The day cannot be ended before the night.
            Read("sec", "leave");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            Read("sec", "bag");
            Assert.That(CanGo("lobby"), Is.False);
            Read("corr", "nanny");
            Assert.That(CanGo("lobby"), Is.True);
            Assert.That(CanGo("night"), Is.False, "엘리베이터를 타야 올라간다.");

            GoUp();
            Assert.That(CanGo("room"), Is.False, "문을 찾기 전에는 방에 들어갈 수 없다.");
            OpenTheWall();
            Assert.That(CanGo("advisor"), Is.False, "고백을 듣기 전에는 고문을 찾아갈 이유가 없다.");
            Read("sec", "leave");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "방에 들어간 것만으로는 하루가 끝나지 않는다.");
            Assert.That(root.State.HasFlag("asked_leave"), Is.False);

            HearHerOut();
            Assert.That(CanGo("advisor"), Is.True);
        }

        [Test]
        public void SheTellsHerStoryInOrderAndIsNamedOnlyOnceSheSaysHerName()
        {
            EnterChapter4();
            WaitForTheNight();
            GoUp();
            OpenTheWall();

            // Before the papers she only points at the desk, and the piano is only a piano.
            Read("room", "haewon");
            Assert.That(root.State.HasEvidence("haewon"), Is.False);
            Read("room", "piano");
            Assert.That(root.State.HasFlag("stayed"), Is.False);
            Read("room", "photos");
            Read("room", "door");

            Solve("room", "desk");
            root.PressHotspot("haewon");
            bool sawUnknown = false, sawName = false;
            for (int guard = 0; guard < 100 && root.Dialogue.IsPlaying; guard++)
            {
                string speaker = root.Dialogue.View.Speaker;
                if (root.Dialogue.View.NameTagVisible && speaker == "???")
                {
                    Assert.That(sawName, Is.False, "이름을 밝힌 뒤에 다시 ???라고 하면 안 된다.");
                    sawUnknown = true;
                }
                if (root.Dialogue.View.NameTagVisible && speaker == "해원") sawName = true;
                PressThroughLine();
            }
            Assert.That(sawUnknown, Is.True);
            Assert.That(sawName, Is.True);
            Assert.That(root.State.HasEvidence("haewon"), Is.True);

            // The piano scene waits for the confession.
            Read("room", "piano");
            Assert.That(root.State.HasFlag("stayed"), Is.False);
            Solve("room", "haewon");
            Read("room", "haewon");
            Assert.That(root.State.HasFlag("confessed"), Is.True);
            Read("room", "piano");
            Assert.That(root.State.HasFlag("stayed"), Is.True);
        }

        // ---- the ending card ----

        [Test]
        public void WalkingOutShowsTheDropoutCardAndLeadsBackToTheLobby()
        {
            EnterChapter4();
            WaitForTheNight();
            int evidence = root.State.evidence.Count;

            root.PressHotspot("gate");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.CurrentEndingCard.id, Is.EqualTo("dropout"));
            Assert.That(root.Ending.Title, Is.EqualTo("탈락"));
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo("로비로 돌아간다"));
            Assert.That(root.Ending.Count, Is.EqualTo(""));

            LeaveClosing();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch4"));
            Assert.That(root.State.location, Is.EqualTo("lobby"));
            Assert.That(root.State.evidence.Count, Is.EqualTo(evidence));
            Assert.That(root.State.HasFlag("seen_dropout"), Is.True);

            // The door does not show the card twice.
            root.PressHotspot("gate");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("lobby_gate_seen")));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            // And the night goes on from there to the chapter's own end.
            GoUp();
            OpenTheWall();
            HearHerOut();
            Read("sec", "leave");
            root.PressHotspot("leave");
            PressToEnd();
            AssertChapter4Ending(20);
        }

        // ---- the advisor ----

        [Test]
        public void WrongEvidenceCostsNothingAndTheAdvisorCanBeLeftAlone()
        {
            EnterChapter4();
            WaitForTheNight();
            GoUp();
            OpenTheWall();
            HearHerOut();
            OpenTheAdvisor();

            Present("thursday");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.StageIndex, Is.EqualTo(0));

            // The right evidence against the wrong statement.
            root.NextStatement();
            Present("files");
            Assert.That(root.StageIndex, Is.EqualTo(0));

            root.PreviousStatement();
            Present("files");
            Assert.That(root.StageIndex, Is.EqualTo(1));

            // Walking away in the middle loses nothing, and the chapter still ends without him.
            root.LeaveConfront();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasEvidence("report"), Is.False);
            Read("advisor", "safe");
            Read("advisor", "award");

            Read("sec", "leave");
            root.PressHotspot("leave");
            PressToEnd();
            AssertChapter4Ending(20);
        }

        [Test]
        public void TheAdvisorCanBeMetAfterDecidingNotTo()
        {
            EnterChapter4();
            WaitForTheNight();
            GoUp();
            OpenTheWall();
            HearHerOut();

            Read("sec", "leave");
            Assert.That(root.State.HasFlag("asked_leave"), Is.True);
            ConfrontTheAdvisor();
            Read("advisor", "advisor");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "보고서를 받은 뒤에는 다시 추궁하지 않는다.");

            Go("sec");
            root.PressHotspot("leave");
            PressToEnd();
            AssertChapter4Ending(21);
        }

        // ---- optional chat ----

        [Test]
        public void TheLastChatIsOnlyThereBeforeTheDoorOpens()
        {
            EnterChapter4();

            // Nothing from '13' before father's second bundle has been read.
            Read("sec", "computer");
            Assert.That(root.State.HasFlag("chat5_done"), Is.False);

            WaitForTheNight();
            GoUp();
            OpenTheWall();
            Read("sec", "computer");
            Assert.That(root.State.HasFlag("chat5_done"), Is.False, "문이 열린 뒤에는 '13'이 글을 쓰지 않는다.");
        }

        [Test]
        public void TheSecondAnswerOfTheLastChatIsRemembered()
        {
            EnterChapter4();
            Read("sec", "bag");
            Go("sec");
            root.PressHotspot("computer");
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Chat));
            Assert.That(root.Chat.Title, Is.EqualTo(UiText.ChatTitle));
            for (int guard = 0; guard < 100 && !root.ChatChoosing; guard++) root.AdvanceChat();
            root.ChooseChatOption(1);
            PressToEnd();
            Assert.That(root.State.HasFlag("chat5_who"), Is.True);
            Assert.That(root.State.HasFlag("chat5_go"), Is.False);
            Assert.That(root.State.HasFlag("chat5_done"), Is.True);

            // Once read, the board is quiet again.
            Read("sec", "computer");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        // ---- save ----

        [Test]
        public void QuittingInTheRoomAndContinuingFinishesTheChapter()
        {
            EnterChapter4();
            WaitForTheNight();
            GoUp();
            OpenTheWall();
            Solve("room", "desk");

            RestartGame();
            Assert.That(root.CanContinue, Is.True);
            root.ContinueGame();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch4"));
            Assert.That(root.State.location, Is.EqualTo("room"));
            Assert.That(root.State.HasEvidence("drafts"), Is.True);
            Assert.That(root.State.HasEvidence("files"), Is.True, "3장의 증거도 남아 있다.");
            Assert.That(root.State.HasFlag("went_up"), Is.True);

            Read("room", "haewon");
            Solve("room", "haewon");
            Read("room", "haewon");
            Assert.That(root.State.HasFlag("confessed"), Is.True);
            Read("sec", "leave");
            root.PressHotspot("leave");
            PressToEnd();
            AssertChapter4Ending(20);
        }
    }
}
