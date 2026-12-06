using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// M11: the closing screen of a chapter leads on to the next one, the notebook and the story
    /// flags come along, and the save remembers which chapter the player is in.
    /// </summary>
    public class ChapterChainSceneTests : SceneTestBase
    {
        // Chapter 1 closed with some evidence and a story flag in hand, without playing it through.
        void CloseChapter1()
        {
            PressToEnd();
            root.GiveEvidence("note");
            root.GiveEvidence("plan");
            root.State.SetFlag("talked_to_senior");
            root.State.SetFlag(GameState.FiredFlag("all_clues"));
            root.State.MarkSeen("desk", "drawer");
            root.EndChapter();
        }

        void GoOnToChapter2()
        {
            CloseChapter1();
            root.LeaveEnding();
        }

        [Test]
        public void ClosingScreenOffersTheNextChapter()
        {
            CloseChapter1();
            Assert.That(root.HasNextChapter, Is.True);
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo(UiText.NextChapter));
        }

        [Test]
        public void NextChapterStartsWithItsIntroAndKeepsTheNotebook()
        {
            GoOnToChapter2();

            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
            Assert.That(root.State.chapter, Is.EqualTo("ch2"));
            Assert.That(root.Ending.IsVisible, Is.False);
            Assert.That(root.Dialogue.IsPlaying, Is.True, "2장은 도입 대화로 시작한다.");
            PressToEnd();

            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo(root.Data.chapter.startLocation));
            Assert.That(root.State.evidence, Is.EqualTo(new[] { "note", "plan" }));
            Assert.That(root.State.HasFlag("talked_to_senior"), Is.True, "이야기 플래그는 다음 장으로 이어진다.");
            Assert.That(root.Notebook.CountLabel, Is.EqualTo(string.Format(UiText.NotebookButton, 2)));

            // The notebook still knows what chapter 1's evidence is called.
            root.OpenNotebook();
            Assert.That(root.Notebook.Cards.Select(c => c.Id), Is.EqualTo(new[] { "note", "plan" }));
        }

        [Test]
        public void PlaceMarksOfTheChapterLeftBehindAreDropped()
        {
            GoOnToChapter2();
            Assert.That(root.State.seenHotspots, Is.Empty);
            Assert.That(root.State.HasFlag(GameState.FiredFlag("all_clues")), Is.False);
            // Chapter 2 has a desk of its own; having entered chapter 1's desk must not count.
            Assert.That(root.State.HasFlag(GameState.EnteredFlag("desk")), Is.False);
        }

        [Test]
        public void SaveRemembersTheChapter()
        {
            GoOnToChapter2();
            PressToEnd();

            RestartGame();
            Assert.That(root.CanContinue, Is.True);
            root.ContinueGame();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.evidence, Is.EqualTo(new[] { "note", "plan" }));
            Assert.That(root.State.HasFlag("talked_to_senior"), Is.True);
        }

        [Test]
        public void LastChapterClosesBackToTheTitle()
        {
            GoOnToChapter2();
            PressToEnd();
            // Walk to the last chapter there is, then close it.
            while (root.HasNextChapter)
            {
                root.EndChapter();
                root.LeaveEnding();
                PressToEnd();
            }
            root.EndChapter();
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo(UiText.BackToTitle));
            Assert.That(root.Ending.Count, Is.EqualTo(string.Format(UiText.EndingEvidence, 2, root.Data.EvidenceTotal)));
            Assert.That(root.Data.EvidenceTotal, Is.GreaterThanOrEqualTo(6), "앞 장의 증거도 세어야 한다.");

            root.LeaveEnding();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Title));
        }
    }
}
