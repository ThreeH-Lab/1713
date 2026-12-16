using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// The steps a player takes through chapters 1 to 4, shared by the tests of chapter 4 and
    /// of the chapter after it.
    /// </summary>
    public abstract class Chapter4Steps : SceneTestBase
    {
        // ---- steps a player takes ----

        protected void ReadLines()
        {
            for (int guard = 0; guard < 300 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
        }

        protected void Go(string locationId)
        {
            if (root.State.location == locationId && root.Mode == GameMode.Explore) return;
            root.OpenMoveMenu();
            Assert.That(root.MoveTo(locationId), Is.True, $"{locationId}(으)로 갈 수 없다.");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        protected bool CanGo(string locationId)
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

        protected void Read(string locationId, string hotspotId)
        {
            Go(locationId);
            root.PressHotspot(hotspotId);
            Assert.That(root.Dialogue.IsPlaying, Is.True, $"{locationId}.{hotspotId}를 눌러도 대화가 나오지 않는다.");
            PressToEnd();
        }

        protected void Solve(string locationId, string hotspotId)
        {
            Go(locationId);
            root.PressHotspot(hotspotId);
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle), $"{locationId}.{hotspotId}에서 퍼즐이 열리지 않는다.");
            SolveOpenPuzzle();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        protected void Present(string evidenceId)
        {
            root.OpenNotebook();
            root.Notebook.Cards.First(c => c.Id == evidenceId).Present();
            if (root.Mark.IsPlaying) root.Mark.Complete();
            ReadLines();
        }

        protected void LeaveTheClosingScreen(string nextChapter)
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            LeaveClosing();
            PressToEnd();
            Assert.That(root.Data.chapter.id, Is.EqualTo(nextChapter));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        // Chapters 1 to 3 the short way, then chapter 4's intro.
        protected void EnterChapter4(bool openChat4 = false)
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
        protected void WaitForTheNight(bool openChat5 = false)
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

        protected void GoUp()
        {
            Read("lobby", "elevator");
            Assert.That(root.State.location, Is.EqualTo("night"));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        protected void OpenTheWall()
        {
            Solve("night", "wall");
            Assert.That(root.State.HasEvidence("door"), Is.True);
            Read("night", "wall");
            Assert.That(root.State.location, Is.EqualTo("room"), "열린 벽을 누르면 방으로 들어간다.");
        }

        // The room: the papers, who she is, what happened that day, and what she believes she did.
        protected void HearHerOut()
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

        protected void OpenTheAdvisor()
        {
            Go("advisor");
            root.PressHotspot("advisor");
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.StageIndex, Is.EqualTo(0));
        }

        protected void ConfrontTheAdvisor()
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

        protected void AssertChapter4Ending(int evidenceCount)
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.CurrentEndingCard, Is.Null, "장의 마무리 화면은 결말 카드가 아니다.");
            Assert.That(root.Ending.Title, Is.EqualTo("1713호"));
            Assert.That(root.Ending.Body, Is.EqualTo(root.Data.chapter.ending.body));
            Assert.That(root.Ending.Count, Is.EqualTo($"수첩에 남은 증거 {evidenceCount}/26"));
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo(UiText.NextChapter), "5장으로 이어진다.");
        }
    }
}
