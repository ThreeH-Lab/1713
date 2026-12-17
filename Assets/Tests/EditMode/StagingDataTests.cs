using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// The staging of chapters 2 to 5 (story-bible, "연출 방향: 뒤로 갈수록 공포"): what must stay true
    /// whoever edits the lines later.
    /// </summary>
    public class StagingDataTests
    {
        static ChapterData Load(string folder) =>
            ChapterLoader.LoadFolder(Path.Combine(Application.dataPath, "Game", "Data", folder));

        static IEnumerable<LineDef> Lines(ChapterData data) => data.dialogues.SelectMany(d => d.lines);

        static bool Staged(LineDef l) => l.fx != "" || l.pace != "" || !string.IsNullOrEmpty(l.sfx) || l.music != null;

        [TestCase("ch2")]
        [TestCase("ch3")]
        [TestCase("ch4")]
        [TestCase("ch5")]
        public void AChapterIsStagedButSparingly(string folder)
        {
            var data = Load(folder);
            int staged = Lines(data).Count(Staged);
            Assert.That(staged, Is.GreaterThanOrEqualTo(4), "연출이 붙은 줄이 있어야 한다.");
            Assert.That(staged, Is.LessThanOrEqualTo(12), "연출은 아껴 쓴다.");
            Assert.That(Lines(data).Count(l => l.fx == LineFx.Jolt), Is.LessThanOrEqualTo(1), "놀래키기는 장마다 한 번까지다.");
            Assert.That(Lines(data).Count(l => l.fx == LineFx.Black), Is.LessThanOrEqualTo(1));
        }

        [TestCase("ch2")]
        [TestCase("ch3")]
        [TestCase("ch4")]
        [TestCase("ch5")]
        public void HaewonIsNeverStagedAsFrightening(string folder)
        {
            var data = Load(folder);
            foreach (var line in Lines(data).Where(l => l.who == "해원" || l.who == "???"))
                Assert.That(Staged(line), Is.False, line.text);
            // Her room stays as it is: no dimming on top of the picture.
            var room = data.FindLocation("room");
            if (room != null) Assert.That(room.dark, Is.EqualTo(0f));
        }

        [Test]
        public void TheDarkGrowsTowardsChapterFourAndNeverHidesAHotspot()
        {
            float Darkest(string folder) => Load(folder).locations.Max(l => l.dark);
            Assert.That(Darkest("ch2"), Is.LessThan(Darkest("ch3")));
            Assert.That(Darkest("ch3"), Is.LessThan(Darkest("ch4")));
            Assert.That(Darkest("ch5"), Is.LessThan(Darkest("ch4")), "5장은 어둠이 아니라 사람이 무섭다.");
            foreach (string folder in new[] { "ch2", "ch3", "ch4", "ch5" })
                Assert.That(Darkest(folder), Is.LessThanOrEqualTo(0.5f), folder + ": 조사 지점이 보여야 한다.");
        }

        [Test]
        public void TheChairmansRoomsStayBright()
        {
            Assert.That(Load("ch5").FindLocation("chair").dark, Is.EqualTo(0f));
            foreach (string folder in new[] { "ch3", "ch4", "ch5" })
                Assert.That(Load(folder).FindLocation("sec").dark, Is.EqualTo(0f));
        }

        [Test]
        public void TheSecondChapterDoesNotEndInBlackLikeTheFirst()
        {
            var last = Load("ch2").FindDialogue("closing").lines.Last();
            Assert.That(last.fx, Is.Not.EqualTo(LineFx.Black));
            Assert.That(last.music, Is.EqualTo(""), "소리는 끊긴다.");
        }
    }
}
