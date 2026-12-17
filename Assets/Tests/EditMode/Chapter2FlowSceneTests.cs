using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// M15: chapter 2 played the way a player would, from the first press of chapter 1 to the
    /// closing screen of chapter 2, in more than one order, with and without the optional parts.
    /// </summary>
    public class Chapter2FlowSceneTests : SceneTestBase
    {
        // ---- steps a player takes ----

        void Go(string locationId)
        {
            if (root.State.location == locationId && root.Mode == GameMode.Explore) return;
            root.OpenMoveMenu();
            Assert.That(root.MoveTo(locationId), Is.True, $"{locationId}(으)로 갈 수 없다.");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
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
            for (int guard = 0; guard < 200 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle), $"{locationId}.{hotspotId}에서 퍼즐이 열리지 않는다.");
            SolveOpenPuzzle();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        // Chapter 1 the short way: the three clues and the wall.
        void PlayChapter1()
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
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo(UiText.NextChapter));
        }

        // On to chapter 2, through its intro, answering the first chat with the given option.
        void EnterChapter2(int chat1Answer = 0)
        {
            PlayChapter1();
            LeaveClosing();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
            for (int guard = 0; guard < 200 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Chat));
            for (int guard = 0; guard < 100 && !root.ChatChoosing; guard++) root.AdvanceChat();
            root.ChooseChatOption(chat1Answer);
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo("desk"));
        }

        void ConfrontNanny()
        {
            Go("corr");
            root.PressHotspot("nanny");
            for (int guard = 0; guard < 200 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            root.OpenNotebook();
            root.Notebook.Cards.First(c => c.Id == "sheet").Present();
            root.Mark.Complete();
            PressToEnd();
            Assert.That(root.State.HasEvidence("nanny"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        // The wall, the second chat with the given answer, and the closing talk.
        void WallToTheEnd(int chat2Answer = 0)
        {
            Go("corr");
            root.PressHotspot("wall");
            for (int guard = 0; guard < 200 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Chat), "복도 끝을 조사하면 두 번째 채팅이 열려야 한다.");
            Assert.That(root.CurrentChat.id, Is.EqualTo("chat2"));
            for (int guard = 0; guard < 100 && !root.ChatChoosing; guard++) root.AdvanceChat();
            root.ChooseChatOption(chat2Answer);
            PressToEnd();
        }

        void AssertChapter2Ending(int evidenceCount)
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.Ending.IsVisible, Is.True);
            Assert.That(root.Ending.Title, Is.EqualTo("비서실로"));
            Assert.That(root.Ending.Body, Is.EqualTo(root.Data.chapter.ending.body));
            Assert.That(root.Ending.Count, Is.EqualTo($"수첩에 남은 증거 {evidenceCount}/12"));
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo(UiText.NextChapter));
            Assert.That(root.Chat.IsOpen, Is.False);
            Assert.That(root.Explore.IsVisible, Is.False);
        }

        // ---- whole runs ----

        [Test]
        public void FromChapter1ToTheEndOfChapter2()
        {
            EnterChapter2(0);
            Assert.That(root.State.HasFlag("chat1_vault"), Is.True);

            Read("desk", "monitor");
            Solve("desk", "tray");
            Read("common", "water");
            Solve("mail", "ledger");
            Solve("guard", "log");
            Assert.That(root.State.HasFlag(GameState.FiredFlag("all_clues")), Is.True, "세 단서를 모으면 서진이 한마디 한다.");

            Read("corr", "cart");
            WallToTheEnd(0);

            // Chapter 1: note, power, plan. Chapter 2: empno, flight, parcel, loop, sheet.
            AssertChapter2Ending(8);
            Assert.That(root.State.HasFlag("chat2_care"), Is.True);
            foreach (string id in new[] { "note", "flight", "sheet" })
                Assert.That(root.Ending.List, Does.Contain(root.Data.FindEvidence(id).name));

            LeaveClosing();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch3"), "2장이 끝나면 3장으로 넘어간다.");
        }

        [Test]
        public void AnotherOrderWithTheNannyAndTheOtherAnswers()
        {
            EnterChapter2(1);
            Assert.That(root.State.HasFlag("chat1_who"), Is.True);
            Assert.That(root.State.HasFlag("chat1_vault"), Is.False);

            Solve("guard", "log");
            Read("guard", "chief");
            Read("common", "water");
            Solve("mail", "ledger");
            Read("mail", "scale");
            Solve("desk", "tray");

            Read("corr", "cart");
            ConfrontNanny();
            Read("corr", "nanny");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "추궁을 끝낸 뒤에는 다시 시작되지 않는다.");
            WallToTheEnd(1);

            // No monitor this time: flight, parcel, loop, sheet, nanny. Plus chapter 1's three.
            AssertChapter2Ending(8);
            Assert.That(root.State.HasFlag("chat2_self"), Is.True);
            Assert.That(root.State.HasFlag("talked_to_nanny"), Is.True);
        }

        // ---- gates ----

        [Test]
        public void RideToTheBasementShowsB1()
        {
            EnterChapter2();
            Assert.That(root.State.location, Is.EqualTo("desk"));
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("guard"), Is.True);
            Assert.That(root.Ride.From, Is.EqualTo("12"));
            Assert.That(root.Ride.To, Is.EqualTo("B1"));
        }

        [Test]
        public void MailRoomOpensOnlyAfterHearingAboutTheParcel()
        {
            EnterChapter2();
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("mail"), Is.False);
            Assert.That(root.Floors.PlaceLabels.Any(l => l.Contains("갈 이유가 없다")), Is.True);
            root.MoveTo("common");
            PressToEnd();
            Read("common", "water");
            Go("mail");
            Assert.That(root.State.location, Is.EqualTo("mail"));
        }

        [Test]
        public void CorridorOpensOnlyWithAllThreeClues()
        {
            EnterChapter2();
            Solve("desk", "tray");
            Solve("guard", "log");
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.False, "택배 단서 없이는 17층 복도에 갈 수 없다.");
            root.MoveTo("common");
            PressToEnd();
            Read("common", "water");
            Solve("mail", "ledger");
            Go("corr");
            Assert.That(root.State.location, Is.EqualTo("corr"));
        }

        [Test]
        public void WallDoesNotEndTheChapterBeforeTheBoxIsSeen()
        {
            EnterChapter2();
            Solve("desk", "tray");
            Solve("guard", "log");
            Read("common", "water");
            Solve("mail", "ledger");

            Read("corr", "wall");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "상자를 보기 전에는 벽에 다가갈 수 없다.");
            Read("corr", "nanny");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "상자를 보기 전에는 추궁이 시작되지 않는다.");
        }

        // ---- save ----

        [Test]
        public void QuittingInChapter2AndContinuingFinishesTheChapter()
        {
            EnterChapter2(1);
            Solve("guard", "log");
            Read("common", "water");

            RestartGame();
            Assert.That(root.CanContinue, Is.True);
            root.ContinueGame();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
            Assert.That(root.State.location, Is.EqualTo("common"));
            Assert.That(root.State.HasEvidence("loop"), Is.True);
            Assert.That(root.State.HasEvidence("plan"), Is.True, "1장의 증거도 남아 있다.");
            Assert.That(root.State.HasFlag("chat1_who"), Is.True);
            Assert.That(root.State.HasFlag("heard_parcel"), Is.True);

            Solve("mail", "ledger");
            Solve("desk", "tray");
            Read("corr", "cart");
            WallToTheEnd();
            AssertChapter2Ending(7);
        }

        // ---- status bar ----

        [Test]
        public void StatusBarNamesThePlaceOnlyWhileTheSceneShowsIt()
        {
            EnterChapter2();
            Assert.That(root.LocationLabel, Is.EqualTo("내 자리"));
            Solve("desk", "tray");
            Solve("guard", "log");
            Assert.That(root.LocationLabel, Is.EqualTo("지하 1층 경비실"));
            Read("common", "water");
            Solve("mail", "ledger");
            Read("corr", "cart");
            Assert.That(root.LocationLabel, Is.EqualTo("17층 복도"));

            // The closing talk happens in the office on another day, not in the corridor.
            Go("corr");
            root.PressHotspot("wall");
            for (int guard = 0; guard < 200 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
            for (int guard = 0; guard < 100 && root.Mode == GameMode.Chat; guard++)
            {
                if (root.ChatChoosing) root.ChooseChatOption(0);
                else root.AdvanceChat();
            }
            Assert.That(root.Dialogue.IsPlaying, Is.True, "채팅이 끝나면 마무리 대화가 나온다.");
            Assert.That(root.Dialogue.Background.CurrentName, Is.EqualTo("bg_office"));
            Assert.That(root.LocationLabel, Is.Empty, "다른 곳의 장면에서는 장소 이름을 비운다.");
        }
    }
}
