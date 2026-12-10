using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// Which music the game asks for as the player moves through chapter 1, and which effects.
    /// The tests look at the names asked for: no sound file has to exist.
    /// </summary>
    public class SoundSceneTests : SceneTestBase
    {
        bool mutedBefore;

        [SetUp]
        public void RememberSetting() => mutedBefore = root.Sound.Muted;

        [TearDown]
        public void RestoreSetting()
        {
            if (root != null && root.Sound != null) root.Sound.Muted = mutedBefore;
        }

        void GoTo(string location)
        {
            root.OpenMoveMenu();
            Assert.That(root.MoveTo(location), Is.True);
            PressToEnd();
        }

        [Test]
        public void ChapterMusicPlaysFromTheIntro()
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_office"));
            PressToEnd();
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_office"));
        }

        [Test]
        public void TitleHasItsOwnMusic()
        {
            RestartGame();
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo(SoundRules.TitleMusic));
        }

        [Test]
        public void MusicWithNoFileIsSilenceNotAnError()
        {
            // No sound has been made yet, and the game still runs.
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        [Test]
        public void QuestioningChangesTheMusicAndLeavingPutsItBack()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();
            root.PressHotspot("tray");
            PressToEnd();
            SolveOpenPuzzle();
            Assert.That(root.Sound.LastSfx, Is.Not.EqualTo(""), "퍼즐을 풀어도 효과음을 부르지 않는다.");

            root.OpenMoveMenu();
            Assert.That(root.MoveTo("common"), Is.True);
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxMove));
            root.PressHotspot("senior");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_confront"));

            root.PressStatement();
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_confront"), "캐묻는 대화 중에 음악이 바뀐다.");
            PressToEnd();

            root.LeaveConfront();
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_office"));
        }

        [Test]
        public void NewEvidenceAsksForItsSound()
        {
            PressToEnd();
            int before = root.State.evidence.Count;
            root.PressHotspot("memo");
            PressToEnd();
            Assert.That(root.State.evidence.Count, Is.GreaterThan(before));
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxEvidence));
        }

        [Test]
        public void ChapterEndKeepsTheMusicWhenItNamesNone()
        {
            PressToEnd();
            Assert.That(SoundRules.MusicFor(GameMode.Ending, root.Data, root.State, null, null, null), Is.Null);
        }

        [Test]
        public void SoundButtonTurnsEverythingOffAndOn()
        {
            RestartGame();
            root.Sound.Muted = false;
            root.ShowTitle();
            Assert.That(root.Title.SoundLabel, Is.EqualTo(UiText.SoundOn));

            root.ToggleSound();
            Assert.That(root.Sound.Muted, Is.True);
            Assert.That(root.Title.SoundLabel, Is.EqualTo(UiText.SoundOff));

            root.ToggleSound();
            Assert.That(root.Sound.Muted, Is.False);
            Assert.That(root.Title.SoundLabel, Is.EqualTo(UiText.SoundOn));
        }
    }
}
