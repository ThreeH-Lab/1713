using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class PuzzleRulesTests
    {
        static PuzzleDef Puzzle() => new PuzzleDef
        {
            wrong = "퍼즐의 문구",
            hints = { "첫째", "둘째" },
        };

        [Test]
        public void WrongMessagePrefersTheAnswersOwnSentence()
        {
            Assert.That(PuzzleRules.WrongMessage(Puzzle(), "보기의 문구"), Is.EqualTo("보기의 문구"));
            Assert.That(PuzzleRules.WrongMessage(Puzzle(), ""), Is.EqualTo("퍼즐의 문구"));
            Assert.That(PuzzleRules.WrongMessage(new PuzzleDef(), ""), Is.EqualTo(""));
        }

        [Test]
        public void HintsComeInOrderAndStartOver()
        {
            var puzzle = Puzzle();
            Assert.That(PuzzleRules.Hint(puzzle, 0), Is.EqualTo("첫째"));
            Assert.That(PuzzleRules.Hint(puzzle, 1), Is.EqualTo("둘째"));
            Assert.That(PuzzleRules.Hint(puzzle, 2), Is.EqualTo("첫째"));
            Assert.That(PuzzleRules.Hint(new PuzzleDef(), 0), Is.EqualTo(""));
        }

        [Test]
        public void CardsAreInOrderOnlyWhenEveryPlaceHoldsItsOwnCard()
        {
            Assert.That(PuzzleRules.IsInOrder(new[] { 0, 1, 2, 3 }), Is.True);
            Assert.That(PuzzleRules.IsInOrder(new[] { 0, 2, 1, 3 }), Is.False);
            Assert.That(PuzzleRules.IsInOrder(new[] { 3, 2, 1, 0 }), Is.False);
        }

        [Test]
        public void DigitsAreAddedUpToTheLimitAndNeverBehindAZero()
        {
            Assert.That(PuzzleRules.AddDigit("", 3, 4), Is.EqualTo("3"));
            Assert.That(PuzzleRules.AddDigit("38", 0, 4), Is.EqualTo("380"));
            Assert.That(PuzzleRules.AddDigit("3800", 5, 4), Is.EqualTo("3800"), "자릿수를 넘는 누름은 무시한다.");
            Assert.That(PuzzleRules.AddDigit("", 0, 4), Is.EqualTo("0"));
            Assert.That(PuzzleRules.AddDigit("0", 0, 4), Is.EqualTo("0"));
            Assert.That(PuzzleRules.AddDigit("0", 7, 4), Is.EqualTo("7"), "앞자리 0은 남지 않는다.");
            Assert.That(PuzzleRules.AddDigit("3", 12, 4), Is.EqualTo("3"));
        }

        [Test]
        public void ErasingTakesTheLastDigit()
        {
            Assert.That(PuzzleRules.EraseDigit("380"), Is.EqualTo("38"));
            Assert.That(PuzzleRules.EraseDigit("3"), Is.EqualTo(""));
            Assert.That(PuzzleRules.EraseDigit(""), Is.EqualTo(""));
        }

        [Test]
        public void OnlyTheExactNumberIsRight()
        {
            var puzzle = new PuzzleDef { answer = 380, digits = 4 };
            Assert.That(PuzzleRules.IsRightNumber(puzzle, "380"), Is.True);
            Assert.That(PuzzleRules.IsRightNumber(puzzle, "580"), Is.False);
            Assert.That(PuzzleRules.IsRightNumber(puzzle, ""), Is.False);
            Assert.That(PuzzleRules.IsRightNumber(new PuzzleDef { answer = 0, digits = 1 }, ""), Is.False, "아무것도 넣지 않은 것은 0이 아니다.");
        }

        [Test]
        public void APressFindsTheDifferenceItLandsOn()
        {
            var puzzle = new PuzzleDef();
            puzzle.spots.Add(new SpotDef { rects = { new[] { 0.1f, 0.1f, 0.2f, 0.2f } } });
            // Something that moved: where it was and where it is are the same difference.
            puzzle.spots.Add(new SpotDef { rects = { new[] { 0.5f, 0.5f, 0.1f, 0.1f }, new[] { 0.8f, 0.5f, 0.1f, 0.1f } } });

            Assert.That(PuzzleRules.SpotAt(puzzle, 0.2f, 0.2f), Is.EqualTo(0));
            Assert.That(PuzzleRules.SpotAt(puzzle, 0.55f, 0.55f), Is.EqualTo(1));
            Assert.That(PuzzleRules.SpotAt(puzzle, 0.85f, 0.55f), Is.EqualTo(1));
            Assert.That(PuzzleRules.SpotAt(puzzle, 0.7f, 0.55f), Is.EqualTo(-1), "두 자리 사이는 같은 곳이다.");
            Assert.That(PuzzleRules.SpotAt(puzzle, 0.2f, 0.9f), Is.EqualTo(-1));
        }
    }
}
