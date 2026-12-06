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
    }
}
