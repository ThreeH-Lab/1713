using System.IO;
using System.Linq;
using Game.Core;
using Game.Puzzle;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The puzzles of chapters 2 to 5 as they were made again on 2026-12-17: what each one must keep
    /// for its trap to work, and that the three whose kind changed can be played.
    /// </summary>
    public class RedesignedPuzzleTests : SceneTestBase
    {
        static ChapterData Load(string folder) =>
            ChapterLoader.LoadFolder(Path.Combine(Application.dataPath, "Game", "Data", folder));

        static bool Overlap(float[] a, float[] b) =>
            a[0] < b[0] + b[2] && b[0] < a[0] + a[2] && a[1] < b[1] + b[3] && b[1] < a[1] + a[3];

        [TestCase("ch2")]
        [TestCase("ch3")]
        [TestCase("ch4")]
        [TestCase("ch5")]
        public void EveryPuzzleHasThreeHintsAndAPlainNo(string folder)
        {
            foreach (var puzzle in Load(folder).puzzles)
            {
                Assert.That(puzzle.hints.Count, Is.GreaterThanOrEqualTo(3), puzzle.id + ": 힌트는 세 단계다.");
                Assert.That(puzzle.wrong, Is.Not.Empty, puzzle.id);
                Assert.That(puzzle.hints.Distinct().Count(), Is.EqualTo(puzzle.hints.Count), puzzle.id);
            }
        }

        [Test]
        public void Puzzle05IsTheScreenThatDidNotChange()
        {
            var p = Load("ch2").FindPuzzle("p05");
            Assert.That(p.type, Is.EqualTo(PuzzleDef.SpotRegion));
            Assert.That(p.image, Is.EqualTo("p05_screens"));
            Assert.That(p.regions.Select(r => r.label), Is.EqualTo(new[] { "1층 로비", "15층", "16층", "17층" }));
            Assert.That(p.regions.Single(r => r.correct).label, Is.EqualTo("17층"));
            // Each wrong screen says why it is alive; none of them is waved away with the general line.
            foreach (var region in p.regions.Where(r => !r.correct)) Assert.That(region.wrong, Is.Not.Empty, region.label);
            // Neither the question nor the first two hints name the floor or the number.
            foreach (string text in new[] { p.question, p.hints[0], p.hints[1] })
            {
                Assert.That(text, Does.Not.Contain("17층"), text);
                Assert.That(text, Does.Not.Contain("13분"), text);
            }
        }

        [Test]
        public void Puzzle06HasThreeRoomsEndingInThirteenAndOnlyOneIsMissing()
        {
            var p = Load("ch2").FindPuzzle("p06");
            Assert.That(p.type, Is.EqualTo(PuzzleDef.PickOne));
            Assert.That(p.options.Select(o => o.label), Is.EqualTo(new[] { "1213호", "1510호", "1613호", "1713호" }));
            Assert.That(p.options.Single(o => o.correct).label, Is.EqualTo("1713호"));
            Assert.That(p.table.rows.Count(r => r[0].EndsWith("13호")), Is.EqualTo(3));
            // The counts the answer rests on are in front of the player.
            foreach (string count in new[] { "12층 14실", "15층 10실", "16층 13실", "17층 12실" })
                Assert.That(p.question, Does.Contain(count));
        }

        [Test]
        public void Puzzle12HasFourDifferencesThatDoNotOverlap()
        {
            var p = Load("ch5").FindPuzzle("p12");
            Assert.That(p.type, Is.EqualTo(PuzzleDef.FindDifferences));
            Assert.That(p.reference.Single().image, Is.EqualTo("p12_floor12"));
            Assert.That(p.image, Is.EqualTo("p12_floor13"));
            Assert.That(p.spots.Count, Is.EqualTo(4));
            for (int i = 0; i < p.spots.Count; i++)
                for (int k = i + 1; k < p.spots.Count; k++)
                    foreach (var a in p.spots[i].rects)
                        foreach (var b in p.spots[k].rects)
                            Assert.That(Overlap(a, b), Is.False, $"다른 곳 {i + 1}과 {k + 1}이 겹친다.");
            // No place is a smaller target than the smallest one of the model puzzle in chapter 1.
            float smallest = Load("ch1").FindPuzzle("p03").spots.SelectMany(s => s.rects).Min(r => r[2] * r[3]);
            foreach (var rect in p.spots.SelectMany(s => s.rects))
                Assert.That(rect[2] * rect[3], Is.GreaterThanOrEqualTo(smallest - 0.0001f));
        }

        void GoToChapter2()
        {
            PressToEnd();
            root.EndChapter();
            LeaveClosing();
            PressToEnd();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
        }

        [Test]
        public void Puzzle05TakesTheWrongScreensWithoutEndingAndThenTheRightOne()
        {
            GoToChapter2();
            root.StartPuzzle("p05");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            var board = root.Puzzle.Board<SpotRegionBoard>();
            Assert.That(board.PictureName, Is.EqualTo("p05_screens"));
            Assert.That(board.PictureIsStandIn, Is.False, "퍼즐 05의 그림 파일이 있어야 한다.");
            Assert.That(board.Regions.Count, Is.EqualTo(4));

            board.Pick(2);
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle), "틀려도 퍼즐은 그대로다.");
            Assert.That(root.State.HasEvidence("loop"), Is.False);

            root.Puzzle.Board<SpotRegionBoard>().Pick(3);
            PressToEnd();
            Assert.That(root.State.HasEvidence("loop"), Is.True);
        }

        [Test]
        public void Puzzle06ShowsTheLedgerAsATable()
        {
            GoToChapter2();
            root.StartPuzzle("p06");
            var board = root.Puzzle.Board<PickOneBoard>();
            Assert.That(board.TextOptionLabels, Is.EqualTo(new[] { "1213호", "1510호", "1613호", "1713호" }));

            board.Pick(0);
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.State.HasEvidence("parcel"), Is.False);

            root.Puzzle.Board<PickOneBoard>().Pick(3);
            PressToEnd();
            Assert.That(root.State.HasEvidence("parcel"), Is.True);
        }
    }
}
