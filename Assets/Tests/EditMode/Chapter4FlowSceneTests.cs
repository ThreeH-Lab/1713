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
    public class Chapter4FlowSceneTests : SceneTestBase
    {
        // ---- steps a player takes ----

        void ReadLines()
        {
            for (int guard = 0; guard < 300 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
        }

        void Go(string locationId)
        {
            if (root.State.location == locationId && root.Mode == GameMode.Explore) return;
            root.OpenMoveMenu();
            Assert.That(root.MoveTo(locationId), Is.True, $"{locationId}(으)로 갈 수 없다.");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        bool CanGo(string locationId)
        {
            root.OpenMoveMenu();
            bool ok = root.MoveTo(locationId);
            if (ok) PressToEnd();
            else
            {
                // Step back out of the move list the way a player would: go where we already are.
                Assert.That(root.MoveTo(root.State.location), Is.True);
                PressToEnd();
            }
            return ok;
        }

        void Read(string locationId, string hotspotId)
        {
            Go(locationId);
            root.PressHotspot(hotspotId);
            Assert.That(root.Dialogue.IsPlaying, Is.True, $"{locationId}.{hotspotId}를 눌러도 대화가 나오지 않는다.");
            PressToEnd();
        }

        void Solve(string locationId, string hotspotId)
        {
            Go(locationId);
            root.PressHotspot(hotspotId);
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle), $"{locationId}.{hotspotId}에서 퍼즐이 열리지 않는다.");
            SolveOpenPuzzle();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        void Present(string evidenceId)
        {
            root.OpenNotebook();
            root.Notebook.Cards.First(c => c.Id == evidenceId).Present();
            if (root.Mark.IsPlaying) root.Mark.Complete();
            ReadLines();
        }

        void LeaveTheClosingScreen(string nextChapter)
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            root.LeaveEnding();
            PressToEnd();
            Assert.That(root.Data.chapter.id, Is.EqualTo(nextChapter));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        // Chapters 1 to 3 the short way, then chapter 4's intro.
        void EnterChapter4(bool openChat4 = false)
        {
            PressToEnd();
            Read("desk", "drawer");
            Solve("common", "board");
            Solve("common", "copier");
            Go("corr");
            root.PressHotspot("wall");
            PressToEnd();
            LeaveTheClosingScreen("ch2");

            Solve("desk", "tray");
            Solve("guard", "log");
            Read("common", "water");
            Solve("mail", "ledger");
            Read("corr", "cart");
            root.PressHotspot("wall");
            PressToEnd();
            LeaveTheClosingScreen("ch3");

            Read("common", "senior");
            Solve("sec", "cabinet");
            Read("sec", "computer");
            Go("guard");
            root.PressHotspot("chief");
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            root.NextStatement();
            Present("loop");
            root.NextStatement();
            Present("former_talk");
            PressToEnd();
            Read("corr", "nanny");
            Go("street");
            Read("sec", "door");
            Read("common", "senior");
            if (openChat4) Read("sec", "computer");
            Assert.That(root.State.HasFlag("chat4_done"), Is.EqualTo(openChat4));
            Solve("grave", "father");
            root.PressHotspot("father");
            PressToEnd();
            LeaveTheClosingScreen("ch4");

            Assert.That(root.State.location, Is.EqualTo("sec"));
            Assert.That(root.State.evidence.Count, Is.EqualTo(14));
        }

        // The day: read what father wrote, and hear from the cleaning lady when the floor is empty.
        void WaitForTheNight(bool openChat5 = false)
        {
            Read("sec", "bag");
            Assert.That(root.State.HasFlag("read_files2"), Is.True);
            if (openChat5) Read("sec", "computer");
            Assert.That(root.State.HasFlag("chat5_done"), Is.EqualTo(openChat5));
            Read("corr", "nanny");
            Assert.That(root.State.HasEvidence("thursday"), Is.True);
            Assert.That(root.State.HasFlag(GameState.FiredFlag("night_falls")), Is.True);
            Go("lobby");
        }

        void GoUp()
        {
            Read("lobby", "elevator");
            Assert.That(root.State.location, Is.EqualTo("night"));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        void OpenTheWall()
        {
            Solve("night", "wall");
            Assert.That(root.State.HasEvidence("door"), Is.True);
            Read("night", "wall");
            Assert.That(root.State.location, Is.EqualTo("room"), "열린 벽을 누르면 방으로 들어간다.");
        }

        // The room: the papers, who she is, what happened that day, and what she believes she did.
        void HearHerOut()
        {
            Solve("room", "desk");
            Assert.That(root.State.HasEvidence("drafts"), Is.True);
            Read("room", "haewon");
            Assert.That(root.State.HasEvidence("haewon"), Is.True);
            Solve("room", "haewon");
            Assert.That(root.State.HasEvidence("sister"), Is.True);
            Read("room", "haewon");
            Assert.That(root.State.HasEvidence("confession"), Is.True);
            Assert.That(root.State.HasFlag("confessed"), Is.True);
            Assert.That(root.State.HasFlag(GameState.FiredFlag("next_day")), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        void OpenTheAdvisor()
        {
            Go("advisor");
            root.PressHotspot("advisor");
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.StageIndex, Is.EqualTo(0));
        }

        void ConfrontTheAdvisor()
        {
            OpenTheAdvisor();
            Present("files");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront), "1단계를 풀면 2단계가 이어진다.");
            Assert.That(root.StageIndex, Is.EqualTo(1));
            Present("sister");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasEvidence("report"), Is.True);
            Assert.That(root.State.HasFlag("talked_to_advisor"), Is.True);
        }

        void AssertChapter4Ending(int evidenceCount)
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.CurrentEndingCard, Is.Null, "장의 마무리 화면은 결말 카드가 아니다.");
            Assert.That(root.Ending.Title, Is.EqualTo("1713호"));
            Assert.That(root.Ending.Body, Is.EqualTo(root.Data.chapter.ending.body));
            Assert.That(root.Ending.Count, Is.EqualTo($"수첩에 남은 증거 {evidenceCount}/26"));
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo(UiText.BackToTitle), "5장은 아직 없다.");
        }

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

            root.LeaveEnding();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Title));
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

            root.LeaveEnding();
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
