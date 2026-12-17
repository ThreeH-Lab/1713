using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// M18: chapter 3 played the way a player would, from the first press of chapter 1 to the
    /// closing screen of chapter 3. The required two-stage confrontation, the gates between the
    /// two halves of the chapter, the optional chat, and continuing from a save.
    /// </summary>
    public class Chapter3FlowSceneTests : SceneTestBase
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

        // Chapters 1 and 2 the short way, then chapter 3's intro.
        void EnterChapter3()
        {
            PressToEnd();
            Read("desk", "drawer");
            Solve("common", "board");
            Solve("common", "copier");
            AnswerQuestion("corridor");
            PressToEnd();
            Go("corr");
            root.PressHotspot("wall");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            LeaveClosing();
            PressToEnd();

            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
            Solve("desk", "tray");
            Solve("guard", "log");
            Read("common", "water");
            Solve("mail", "ledger");
            Read("corr", "cart");
            root.PressHotspot("wall");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            LeaveClosing();
            PressToEnd();

            Assert.That(root.Data.chapter.id, Is.EqualTo("ch3"));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo("sec"));
        }

        // Ask the senior, find the predecessor in the list, and hear him out.
        void FindThePredecessor(int chatAnswer = 0)
        {
            Read("common", "senior");
            Solve("sec", "cabinet");
            Go("sec");
            root.PressHotspot("computer");
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Chat));
            Assert.That(root.Chat.Title, Is.EqualTo("사내 메신저"));
            for (int guard = 0; guard < 100 && !root.ChatChoosing; guard++) root.AdvanceChat();
            root.ChooseChatOption(chatAnswer);
            PressToEnd();
            Assert.That(root.State.HasEvidence("former_talk"), Is.True);
        }

        void OpenTheConfrontation()
        {
            Go("guard");
            root.PressHotspot("chief");
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront), "전임자의 말을 들은 뒤에는 경비실장을 추궁할 수 있다.");
            Assert.That(root.StageIndex, Is.EqualTo(0));
        }

        void Present(string evidenceId)
        {
            root.OpenNotebook();
            root.Notebook.Cards.First(c => c.Id == evidenceId).Present();
            if (root.Mark.IsPlaying) root.Mark.Complete();
            ReadLines();
        }

        void ConfrontTheGuard()
        {
            OpenTheConfrontation();
            root.NextStatement();
            Present("loop");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront), "1단계를 풀면 2단계가 이어진다.");
            Assert.That(root.StageIndex, Is.EqualTo(1));
            root.NextStatement();
            Present("former_talk");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasEvidence("driver"), Is.True);
        }

        // The first half: three people each give up a piece.
        void GatherThePieces()
        {
            FindThePredecessor();
            ConfrontTheGuard();
            Read("corr", "nanny");
            Assert.That(root.State.HasEvidence("caretaker"), Is.True);
        }

        [Test]
        public void GoingOutsideAndComingBackIsNotARide()
        {
            EnterChapter3();
            foreach (string id in new[] { "former_talk", "driver", "caretaker" }) root.State.AddEvidence(id);
            Go("sec");
            int before = root.Ride.PlayCount;
            Go("street");
            Assert.That(root.State.location, Is.EqualTo("street"));
            Go("sec");
            Assert.That(root.Ride.PlayCount, Is.EqualTo(before));
        }

        // The second half up to the cemetery gate.
        void BeRecognised()
        {
            Go("street");
            Assert.That(root.State.HasEvidence("father"), Is.True);
            Read("sec", "door");
            Assert.That(root.State.HasFlag("chairman_knows"), Is.True);
            Read("common", "senior");
            Assert.That(root.State.HasEvidence("transfer"), Is.True);
        }

        void ReadTheFilesToTheEnd()
        {
            Solve("grave", "father");
            Assert.That(root.State.HasEvidence("files"), Is.True);
            root.PressHotspot("father");
            PressToEnd();
        }

        void AssertChapter3Ending(int evidenceCount)
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.Ending.Title, Is.EqualTo("들켰다"));
            Assert.That(root.Ending.Body, Is.EqualTo(root.Data.chapter.ending.body));
            Assert.That(root.Ending.Count, Is.EqualTo($"수첩에 남은 증거 {evidenceCount}/19"));
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo(UiText.NextChapter), "4장으로 이어진다.");
        }

        // ---- whole run ----

        [Test]
        public void FromChapter1ToTheEndOfChapter3()
        {
            EnterChapter3();
            GatherThePieces();
            Assert.That(root.State.HasFlag(GameState.FiredFlag("all_pieces")), Is.True);
            BeRecognised();
            Assert.That(root.State.HasFlag(GameState.FiredFlag("sunday")), Is.True);
            ReadTheFilesToTheEnd();

            // Chapter 1: 3. Chapter 2: flight, loop, parcel, sheet. Chapter 3: all 7.
            AssertChapter3Ending(14);
            foreach (string id in new[] { "plan", "loop", "driver", "father", "files" })
                Assert.That(root.Ending.List, Does.Contain(root.Data.FindEvidence(id).name));

            LeaveClosing();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch4"), "3장이 끝나면 4장으로 넘어간다.");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
        }

        // ---- gates ----

        [Test]
        public void EachPersonSpeaksOnlyAfterTheOneBefore()
        {
            EnterChapter3();

            // The list cannot be searched before the senior says when the man left.
            Read("sec", "cabinet");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasEvidence("former"), Is.False);

            // The guard is not questioned before the predecessor has spoken.
            Read("guard", "chief");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            // The cleaning lady says nothing before the guard has.
            Read("corr", "nanny");
            Assert.That(root.State.HasEvidence("caretaker"), Is.False);

            Assert.That(CanGo("street"), Is.False, "세 사람의 말을 모으기 전에는 본사 앞에 나갈 일이 없다.");

            FindThePredecessor();
            Assert.That(CanGo("street"), Is.False);
            ConfrontTheGuard();
            Assert.That(CanGo("street"), Is.False);
            Read("corr", "nanny");
            Assert.That(CanGo("street"), Is.True);
        }

        [Test]
        public void CemeteryOpensOnlyAfterTheChairmanAndTheTransfers()
        {
            EnterChapter3();
            GatherThePieces();
            Assert.That(CanGo("grave"), Is.False);

            Go("street");
            Assert.That(CanGo("grave"), Is.False);

            // The senior is still at his desk until the chairman has learned who she is.
            Read("common", "senior");
            Assert.That(root.State.HasEvidence("transfer"), Is.False);

            Read("sec", "door");
            Assert.That(CanGo("grave"), Is.False, "발령 소식을 듣기 전에는 묘지에 가지 않는다.");
            Read("common", "senior");
            Assert.That(CanGo("grave"), Is.True);
        }

        // ---- the confrontation ----

        [Test]
        public void WrongEvidenceCostsNothingAndLeavingStartsOver()
        {
            EnterChapter3();
            FindThePredecessor();
            OpenTheConfrontation();

            // The right evidence against the wrong statement.
            Present("loop");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.StageIndex, Is.EqualTo(0));
            Assert.That(root.State.HasEvidence("driver"), Is.False);

            // The wrong evidence against the right statement.
            root.NextStatement();
            Present("former_talk");
            Assert.That(root.StageIndex, Is.EqualTo(0));

            Present("loop");
            Assert.That(root.StageIndex, Is.EqualTo(1));

            // Walking away in the middle loses nothing, and coming back starts from the first stage.
            root.LeaveConfront();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasEvidence("driver"), Is.False);
            ConfrontTheGuard();
        }

        // ---- optional chat ----

        [TestCase(true)]
        [TestCase(false)]
        public void TheChatWithThirteenIsOptional(bool open)
        {
            EnterChapter3();
            GatherThePieces();
            BeRecognised();
            if (open)
            {
                Go("sec");
                root.PressHotspot("computer");
                ReadLines();
                Assert.That(root.Mode, Is.EqualTo(GameMode.Chat));
                Assert.That(root.Chat.Title, Is.EqualTo(UiText.ChatTitle));
                for (int guard = 0; guard < 100 && !root.ChatChoosing; guard++) root.AdvanceChat();
                root.ChooseChatOption(1);
                PressToEnd();
                Assert.That(root.State.HasFlag("chat4_why"), Is.True);
            }
            Assert.That(root.State.HasFlag("chat4_done"), Is.EqualTo(open));
            ReadTheFilesToTheEnd();
            AssertChapter3Ending(14);
        }

        // ---- the old man ----

        [Test]
        public void TheOldManIsCalledFatherOnlyOnceHeIsRecognised()
        {
            EnterChapter3();
            GatherThePieces();
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("street"), Is.True);

            bool sawOldMan = false, sawFather = false;
            for (int guard = 0; guard < 100 && root.Dialogue.IsPlaying; guard++)
            {
                string speaker = root.Dialogue.View.Speaker;
                if (root.Dialogue.View.NameTagVisible && speaker == "노인")
                {
                    Assert.That(sawFather, Is.False, "아버지라고 부른 뒤에 다시 노인이라고 하면 안 된다.");
                    Assert.That(root.State.HasEvidence("father"), Is.False);
                    sawOldMan = true;
                }
                if (root.Dialogue.View.NameTagVisible && speaker == "아버지") sawFather = true;
                PressThroughLine();
            }
            Assert.That(sawOldMan, Is.True);
            Assert.That(sawFather, Is.True);
            Assert.That(root.State.HasEvidence("father"), Is.True);
            Assert.That(root.State.HasFlag("seen_by_guard"), Is.True);
            Assert.That(root.LocationLabel, Is.EqualTo("본사 정문 앞"));
        }

        // ---- save ----

        [Test]
        public void QuittingInChapter3AndContinuingFinishesTheChapter()
        {
            EnterChapter3();
            GatherThePieces();
            Go("street");

            RestartGame();
            Assert.That(root.CanContinue, Is.True);
            root.ContinueGame();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch3"));
            Assert.That(root.State.location, Is.EqualTo("street"));
            Assert.That(root.State.HasFlag("seen_by_guard"), Is.True);
            Assert.That(root.State.HasEvidence("loop"), Is.True, "2장의 증거도 남아 있다.");

            Read("sec", "door");
            Read("common", "senior");
            ReadTheFilesToTheEnd();
            AssertChapter3Ending(14);
        }
    }
}
