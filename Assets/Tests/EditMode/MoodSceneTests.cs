using System.IO;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// How a scene is staged beyond its words: how dark the place is, and what a line does to
    /// the lights, the music and the pace. Played at the end of chapter 1, on the 17th floor at night.
    /// </summary>
    public class MoodSceneTests : SceneTestBase
    {
        static string DataRoot => Path.Combine(Application.dataPath, "Game", "Data");

        // The corridor opens once its question is answered; the tests here are about what happens there.
        void GoUpToTheCorridor()
        {
            PressToEnd();
            root.State.SetFlag(QuestionRules.AnsweredFlag("corridor"));
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.True);
        }

        [Test]
        public void ALineCanChangeTheAirOfThePlace()
        {
            GoUpToTheCorridor();
            PressToEnd();
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo("amb_corridor"));

            // A scene played here but set in the office, as the close of chapter 2 is.
            var scene = root.Data.FindDialogue("corr_door");
            scene.lines[0].ambience = "amb_office";
            root.PressHotspot("door");
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo("amb_office"));
            PressToEnd();
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo("amb_corridor"), "조사 화면으로 돌아오면 그 장소의 소리가 돌아온다.");
        }

        [Test]
        public void EvidenceFoundInASilenceMakesNoSound()
        {
            PressToEnd();
            var scene = root.Data.FindDialogue("desk_memo");
            scene.lines[scene.lines.Count - 1].music = "";
            root.PressHotspot("memo");
            PressToEnd();
            Assert.That(root.State.HasEvidence("memo"), Is.True);
            Assert.That(root.Sound.LastSfx, Is.Not.EqualTo(SoundRules.SfxEvidence), "침묵을 깨지 않는다.");
        }

        [Test]
        public void EvidenceFoundOtherwiseStillSounds()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxEvidence));
        }

        [Test]
        public void TheSecondChapterClosesInTheOfficeNotTheCorridor()
        {
            var closing = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch2")).FindDialogue("closing");
            Assert.That(closing.lines[0].ambience, Is.EqualTo("amb_office"));
        }

        [Test]
        public void TheGuardIsNotStandingThereOnceHeIsSaidToBeGone()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch3"));
            var chief = data.FindLocation("guard").hotspots.Single(h => h.id == "chief");
            var state = new GameState();
            Assert.That(ExploreRules.FigureFor(chief, state), Is.EqualTo("guard_normal"));
            state.SetFlag("seen_by_guard");
            Assert.That(ExploreRules.FigureFor(chief, state), Is.EqualTo(""));
        }

        [Test]
        public void TheOfficeIsLitAndTheCorridorAtNightIsNot()
        {
            PressToEnd();
            Assert.That(root.Mood.Level, Is.EqualTo(0f));

            root.State.SetFlag(QuestionRules.AnsweredFlag("corridor"));
            root.OpenMoveMenu();
            root.MoveTo("corr");
            // Dark from the first line there, not only once the player can look around.
            Assert.That(root.Mood.Level, Is.EqualTo(0.4f).Within(0.001f));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.Mood.Level, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_night"));

            root.OpenMoveMenu();
            root.MoveTo("desk");
            Assert.That(root.Mood.Level, Is.EqualTo(0f), "밝은 곳으로 돌아오면 다시 밝아야 한다.");
        }

        [Test]
        public void ComingOutOfTheLiftTheWordsSlowDownAndTheLightsStutter()
        {
            GoUpToTheCorridor();
            Assert.That(root.Dialogue.View.Slow, Is.False);
            int flickers = root.Mood.FlickerCount;

            PressThroughLine();
            Assert.That(root.Dialogue.View.Body, Does.StartWith("등 뒤에서 문이 닫힌다."));
            Assert.That(root.Dialogue.View.Slow, Is.True);

            PressThroughLine();
            Assert.That(root.Dialogue.View.Slow, Is.False);
            Assert.That(root.Mood.FlickerCount, Is.EqualTo(flickers + 1));
        }

        [Test]
        public void AtTheWallThePianoPlaysThenStops()
        {
            GoUpToTheCorridor();
            PressToEnd();
            root.PressHotspot("wall");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("corr_wall")));
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_night"));

            // The piano, from inside the wall.
            PressThroughLine();
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_room"));
            Assert.That(root.Dialogue.View.Slow, Is.True);

            // The knock.
            int jolts = root.Impact.PlayCount;
            PressThroughLine();
            Assert.That(root.Sound.LastSfx, Is.EqualTo("sfx_knock"));
            Assert.That(root.Impact.PlayCount, Is.EqualTo(jolts + 1));
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_room"), "두드리는 동안에도 피아노는 이어진다.");

            // The card reader.
            PressThroughLine();
            Assert.That(root.Sound.LastSfx, Is.EqualTo("sfx_beep"));

            // And then nothing.
            int flickers = root.Mood.FlickerCount;
            PressThroughLine();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("피아노가 멎는다."));
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo(""), "피아노가 멎으면 아무 소리도 없어야 한다.");
            Assert.That(root.Mood.FlickerCount, Is.EqualTo(flickers + 1));
            Assert.That(root.Mood.IsBlack, Is.False);

            // The last line is read in the dark.
            PressThroughLine();
            Assert.That(root.Mood.IsBlack, Is.True);
            Assert.That(root.Dialogue.View.Slow, Is.True);

            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.Mood.IsBlack, Is.False);
        }

        [Test]
        public void ABlackoutLastsOneLine()
        {
            PressToEnd();
            var scene = new DialogueDef { id = "test_black" };
            scene.lines.Add(new LineDef { who = "", text = "불이 나간다.", fx = LineFx.Black });
            scene.lines.Add(new LineDef { who = "", text = "다시 들어온다." });
            root.Play(scene, root.ShowExplore);

            Assert.That(root.Mood.IsBlack, Is.True);
            PressThroughLine();
            Assert.That(root.Mood.IsBlack, Is.False);
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        [Test]
        public void ALineCanDimTheSceneUntilTheDialogueEnds()
        {
            PressToEnd();
            var scene = new DialogueDef { id = "test_dark" };
            scene.lines.Add(new LineDef { who = "", text = "어두워진다.", fx = LineFx.Dark });
            scene.lines.Add(new LineDef { who = "", text = "그대로다." });
            scene.lines.Add(new LineDef { who = "", text = "밝아진다.", fx = LineFx.Light });
            root.Play(scene, root.ShowExplore);

            Assert.That(root.Mood.Level, Is.GreaterThan(0.5f));
            PressThroughLine();
            Assert.That(root.Mood.Level, Is.GreaterThan(0.5f), "다음 줄에서도 어두운 채여야 한다.");
            PressThroughLine();
            Assert.That(root.Mood.Level, Is.EqualTo(0f));
            PressToEnd();

            // Left dark by its last line, the scene is still lit again once the player looks around.
            var stays = new DialogueDef { id = "test_dark2" };
            stays.lines.Add(new LineDef { who = "", text = "어두워진다.", fx = LineFx.Dark });
            root.Play(stays, root.ShowExplore);
            PressToEnd();
            Assert.That(root.Mood.Level, Is.EqualTo(0f));
        }

        [Test]
        public void AnUnknownEffectIsCaught()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            data.FindDialogue("corr_door").lines[0].fx = "thunder";
            Assert.That(ChapterValidator.Validate(data).Any(e => e.Contains("대화 corr_door: 알 수 없는 연출 \"thunder\"")), Is.True);

            data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            data.FindDialogue("corr_door").lines[0].pace = "fast";
            Assert.That(ChapterValidator.Validate(data).Any(e => e.Contains("대화 corr_door: 알 수 없는 속도 \"fast\"")), Is.True);
        }

        [Test]
        public void APlaceTooDarkToSearchIsCaught()
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            data.FindLocation("corr").dark = 0.95f;
            Assert.That(ChapterValidator.Validate(data).Any(e => e.Contains("장소 corr: dark는 0부터 0.9까지여야 한다")), Is.True);
        }

        [Test]
        public void ChapterOneStaysLitUntilTheCorridor()
        {
            // The game turns frightening as it goes on. Chapter 1 is an ordinary office until its last place.
            var data = ChapterLoader.LoadFolder(Path.Combine(DataRoot, "ch1"));
            Assert.That(data.locations.Where(l => l.dark > 0f).Select(l => l.id), Is.EqualTo(new[] { "corr" }));
            var staged = data.dialogues.Where(d => d.lines.Any(l => l.fx != "" || l.pace != "" || l.music != null)).Select(d => d.id);
            Assert.That(staged, Is.EquivalentTo(new[] { "corr_enter", "corr_wall" }));
            Assert.That(ChapterValidator.Validate(data), Is.Empty);
        }
    }
}
