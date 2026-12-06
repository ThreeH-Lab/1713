using System.IO;
using System.Linq;
using Game.Core;
using Game.Puzzle;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// M16: the match_pairs puzzle, and a chat window that carries its own title.
    /// Cards are joined by pressing a left one and then a right one; a wrong set of pairs costs
    /// nothing and stays as it was left.
    /// </summary>
    public class MatchPairsSceneTests : SceneTestBase
    {
        MatchPairsBoard Board => root.Puzzle.Board<MatchPairsBoard>();
        PuzzleDef Def => root.Data.FindPuzzle("p08");

        // Chapter 3, the short way: close the two chapters before it.
        void EnterChapter3()
        {
            PressToEnd();
            root.EndChapter();
            root.LeaveEnding();
            PressToEnd();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
            root.EndChapter();
            root.LeaveEnding();
            PressToEnd();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch3"));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        void OpenPuzzle08()
        {
            EnterChapter3();
            root.StartPuzzle("p08");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
        }

        // The place in the right column where the partner of this left card is shown.
        int PlaceOfPartner(int left) => Def.rightOrder.IndexOf(left);

        [Test]
        public void BoardShowsBothColumnsWithTheRightOneShuffled()
        {
            OpenPuzzle08();
            Assert.That(root.Puzzle.Number, Is.EqualTo("퍼즐 08"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Def.question));

            Assert.That(Board.LeftCards.Select(c => c.Text), Is.EqualTo(Def.pairs.Select(p => p.left)));
            Assert.That(Board.RightCards.Select(c => c.Text), Is.EqualTo(Def.rightOrder.Select(i => Def.pairs[i].right)));
            Assert.That(Board.RightCards.Select(c => c.Text), Is.Not.EqualTo(Def.pairs.Select(p => p.right)),
                "오른쪽은 섞여 있어야 한다.");
            Assert.That(Board.Links, Is.All.EqualTo(-1));
            Assert.That(Board.LeftCards.All(c => c.Badge == ""), Is.True);
            Assert.That(Board.CanConfirm, Is.False);
        }

        [Test]
        public void PressingLeftThenRightJoinsThemUnderOneNumber()
        {
            OpenPuzzle08();
            Board.PressLeft(1);
            Assert.That(Board.SelectedLeft, Is.EqualTo(1));
            Assert.That(Board.LeftCards[1].IsSelected, Is.True);

            int place = PlaceOfPartner(1);
            Board.PressRight(place);
            Assert.That(Board.SelectedLeft, Is.EqualTo(-1));
            Assert.That(Board.Links[1], Is.EqualTo(1));
            Assert.That(Board.LeftCards[1].Badge, Is.EqualTo("2"));
            Assert.That(Board.RightCards[place].Badge, Is.EqualTo("2"), "이어진 두 카드는 같은 번호를 단다.");
            Assert.That(Board.RightCards.Count(c => c.Badge != ""), Is.EqualTo(1));
        }

        [Test]
        public void ARightCardBelongsToOnlyOneLeftCard()
        {
            OpenPuzzle08();
            Board.PressLeft(0);
            Board.PressRight(0);
            Board.PressLeft(2);
            Board.PressRight(0);

            Assert.That(Board.Links[0], Is.EqualTo(-1), "같은 오른쪽 카드를 다른 왼쪽 카드에 이으면 앞의 짝은 풀린다.");
            Assert.That(Board.Links[2], Is.EqualTo(Def.rightOrder[0]));
            Assert.That(Board.LeftCards[0].Badge, Is.EqualTo(""));
            Assert.That(Board.RightCards[0].Badge, Is.EqualTo("3"));
        }

        [Test]
        public void PickingUpAJoinedLeftCardUndoesItsPair()
        {
            OpenPuzzle08();
            Board.PressLeft(0);
            Board.PressRight(1);
            Board.PressLeft(0);
            Assert.That(Board.Links[0], Is.EqualTo(-1));
            Assert.That(Board.RightCards[1].Badge, Is.EqualTo(""));
            // Pressing the same card again just puts it down.
            Board.PressLeft(0);
            Assert.That(Board.SelectedLeft, Is.EqualTo(-1));
        }

        [Test]
        public void PressingAJoinedRightCardWithNothingPickedUpFreesIt()
        {
            OpenPuzzle08();
            Board.PressLeft(3);
            Board.PressRight(2);
            Board.PressRight(2);
            Assert.That(Board.Links[3], Is.EqualTo(-1));
        }

        [Test]
        public void ConfirmWaitsUntilEveryCardIsJoined()
        {
            OpenPuzzle08();
            for (int left = 0; left < 3; left++)
            {
                Board.PressLeft(left);
                Board.PressRight(PlaceOfPartner(left));
            }
            Assert.That(Board.CanConfirm, Is.False);
            Board.Confirm();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Def.question), "다 잇기 전에는 확인해도 아무 일도 없다.");
        }

        [Test]
        public void WrongPairsSayWhyAndStayAsTheyWereLeft()
        {
            OpenPuzzle08();
            // Straight across: every left card with the right card at the same height. All wrong or mostly wrong.
            for (int left = 0; left < Def.pairs.Count; left++)
            {
                Board.PressLeft(left);
                Board.PressRight(left);
            }
            var left0 = Board.Links.ToArray();
            Assert.That(Board.CanConfirm, Is.True);

            Board.Confirm();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Def.wrong));
            Assert.That(Board.Links, Is.EqualTo(left0), "틀려도 이어 놓은 그대로 남는다.");
            Assert.That(root.State.HasEvidence("files"), Is.False);

            root.ShowPuzzleHint();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(string.Format(UiText.HintLine, Def.hints[0])));
        }

        [Test]
        public void RightPairsGiveTheEvidence()
        {
            OpenPuzzle08();
            SolveOpenPuzzle();
            Assert.That(root.Puzzle.IsOpen, Is.False);
            Assert.That(root.State.HasEvidence("files"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        // ---- chat window title ----

        [Test]
        public void AChatCanNameItsOwnWindow()
        {
            EnterChapter3();
            root.StartChat("chat3");
            Assert.That(root.Chat.Title, Is.EqualTo("사내 메신저"));
            Assert.That(root.Chat.Bubbles.Count, Is.EqualTo(1));
            root.AdvanceChat();
            Assert.That(root.Chat.Bubbles[1].Sender, Is.EqualTo("전임자"));

            PressToEnd();
            Assert.That(root.State.HasEvidence("former_talk"), Is.True, "채팅이 끝나면 증거를 얻는다.");
        }

        // ---- data rules ----

        static ChapterFiles Ch3Files() =>
            ChapterLoader.ReadFolder(Path.Combine(Application.dataPath, "Game", "Data", "ch3"));

        static void AssertError(ChapterFiles files, string part)
        {
            var errors = ChapterValidator.Validate(ChapterLoader.Parse(files));
            Assert.That(errors.Any(e => e.Contains(part)), Is.True, "나온 오류:\n" + string.Join("\n", errors));
        }

        [Test]
        public void ValidatorRefusesRightCardsInTheSameOrderAsTheLeft()
        {
            var f = Ch3Files();
            Assert.That(f.puzzles, Does.Contain("\"rightOrder\": [2, 3, 0, 1]"));
            f.puzzles = f.puzzles.Replace("\"rightOrder\": [2, 3, 0, 1]", "\"rightOrder\": [0, 1, 2, 3]");
            AssertError(f, "섞어서 놓는다");
        }

        [Test]
        public void ValidatorRefusesARightOrderThatMissesACard()
        {
            var f = Ch3Files();
            f.puzzles = f.puzzles.Replace("\"rightOrder\": [2, 3, 0, 1]", "\"rightOrder\": [2, 3, 0, 0]");
            AssertError(f, "한 번씩 있어야 한다");
        }
    }
}
