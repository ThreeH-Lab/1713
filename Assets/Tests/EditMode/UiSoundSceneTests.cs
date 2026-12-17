using System.IO;
using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>
    /// What is heard besides the music: the interface's own small sounds, the air of each
    /// place, and the sounds of the notebook. Every one is asked for by name; these tests
    /// check that the right name is asked for at the right moment, and that its file exists.
    /// </summary>
    public class UiSoundSceneTests : SceneTestBase
    {
        static string AudioFolder => Path.Combine(Application.dataPath, "Game", "Audio");
        static string DataRoot => Path.Combine(Application.dataPath, "Game", "Data");

        Button Find(string name) => root.gameObject.scene.GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<Button>(true)).First(b => b.name == name && b.gameObject.activeInHierarchy);

        static void Send<T>(Component c, ExecuteEvents.EventFunction<T> what) where T : IEventSystemHandler =>
            ExecuteEvents.Execute(c.gameObject, new PointerEventData(null), what);

        [Test]
        public void AButtonBreathesUnderThePointerAndClicksWhenPressed()
        {
            root.ShowTitle();
            var button = Find("NewGame");
            int before = root.Sound.UiCount;

            Send(button, ExecuteEvents.pointerEnterHandler);
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiHover));
            Send(button, ExecuteEvents.pointerDownHandler);
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiClick));
            Assert.That(root.Sound.UiCount, Is.EqualTo(before + 2));
        }

        [Test]
        public void AButtonThatCannotBePressedMakesNoSound()
        {
            root.ShowTitle();
            Assert.That(root.Title.ContinueEnabled, Is.False);
            var button = Find("Continue");
            int before = root.Sound.UiCount;
            Send(button, ExecuteEvents.pointerEnterHandler);
            Send(button, ExecuteEvents.pointerDownHandler);
            Assert.That(root.Sound.UiCount, Is.EqualTo(before));
        }

        [Test]
        public void TheButtonSoundsAreTheNamesTheGameKnows()
        {
            Assert.That(HoverTint.HoverSound, Is.EqualTo(SoundRules.UiHover));
            Assert.That(HoverTint.PressSound, Is.EqualTo(SoundRules.UiClick));
        }

        [Test]
        public void StartingTheGameHasItsOwnSound()
        {
            root.ShowTitle();
            root.NewGame();
            // The intro's first line follows at once, with the soft sound of a line being read.
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiNext));
        }

        [Test]
        public void ReadingOnIsHeardLineByLine()
        {
            int before = root.Sound.UiCount;
            PressThroughLine();
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiNext));
            Assert.That(root.Sound.UiCount, Is.EqualTo(before + 1));
        }

        [Test]
        public void TheNotebookOpensClosesAndTurnsItsPagesAudibly()
        {
            PressToEnd();
            root.OpenNotebook();
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiNotebookOpen));
            root.ShowNotebookQuestions();
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiTab));
            root.ShowNotebookEvidence();
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiTab));
            root.CloseNotebook();
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiNotebookClose));

            // Closing what is already closed is not heard.
            int before = root.Sound.UiCount;
            root.CloseNotebook();
            Assert.That(root.Sound.UiCount, Is.EqualTo(before));
        }

        [Test]
        public void AQuestionAndItsAnswerEachHaveASound()
        {
            PressToEnd();
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxQuestion), "도입이 물음을 남길 때 소리가 나야 한다.");

            root.PressHotspot("drawer");
            PressToEnd();
            root.State.AddEvidence("power");
            root.State.AddEvidence("plan");
            root.OpenNotebook();
            root.ShowNotebookQuestions();
            root.OpenQuestion("corridor");

            root.PlaceEvidence("note");
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiPlace));
            root.PlaceEvidence("note");
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiUnplace));
            root.ShowQuestionHint();
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiHint));

            foreach (string id in new[] { "note", "power", "plan" }) root.PlaceEvidence(id);
            root.AnswerQuestion();
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxAnswer));
        }

        [Test]
        public void APuzzleHintIsHeard()
        {
            PressToEnd();
            root.PressHotspot("tray");
            PressToEnd();
            root.ShowPuzzleHint();
            Assert.That(root.Sound.LastUi, Is.EqualTo(SoundRules.UiHint));
        }

        [Test]
        public void EachPlaceHasItsOwnAir()
        {
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo("amb_office"), "도입의 사무실에서부터 들려야 한다.");
            PressToEnd();
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo("amb_office"));

            root.State.SetFlag(QuestionRules.AnsweredFlag("corridor"));
            root.OpenMoveMenu();
            root.MoveTo("corr");
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo("amb_corridor"));

            root.ShowTitle();
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo(""), "제목 화면에는 장소의 소리가 없다.");
        }

        [Test]
        public void WhenThePianoStopsNothingAtAllIsLeft()
        {
            PressToEnd();
            root.State.SetFlag(QuestionRules.AnsweredFlag("corridor"));
            root.OpenMoveMenu();
            root.MoveTo("corr");
            PressToEnd();
            root.PressHotspot("wall");
            for (int i = 0; i < 3; i++) PressThroughLine();
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo("amb_corridor"));
            Assert.That(root.Sound.WasCut, Is.False);

            // "피아노가 멎는다."
            int before = root.Sound.UiCount;
            PressThroughLine();
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo(""));
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo(""), "복도의 소리까지 끊겨야 완전한 침묵이다.");
            Assert.That(root.Sound.WasCut, Is.True, "잦아드는 것이 아니라 뚝 끊겨야 한다.");
            Assert.That(root.Sound.UiCount, Is.EqualTo(before), "이 줄에서는 대사 넘기는 소리도 나지 않는다.");

            // The last line, in the dark, is silent too.
            PressThroughLine();
            Assert.That(root.Sound.UiCount, Is.EqualTo(before));
        }

        [Test]
        public void TheAirComesBackWhenTheSceneThatSilencedItIsOver()
        {
            PressToEnd();
            var scene = new DialogueDef { id = "test_quiet" };
            scene.lines.Add(new LineDef { who = "", text = "조용해진다.", music = "" });
            root.Play(scene, root.ShowExplore);
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo(""));
            PressToEnd();
            Assert.That(root.Sound.CurrentAmbience, Is.EqualTo("amb_office"));
            Assert.That(root.Sound.CurrentMusic, Is.EqualTo("bgm_office"));
        }

        [Test]
        public void AChapterClosesWithASound()
        {
            PressToEnd();
            root.EndChapter();
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxChapter));
        }

        [Test]
        public void EverySoundTheGameAsksForHasAFile()
        {
            var names = new[]
            {
                SoundRules.SfxEvidence, SoundRules.SfxSolved, SoundRules.SfxWrong, SoundRules.SfxContradiction, SoundRules.SfxMove,
                SoundRules.SfxFind, SoundRules.SfxQuestion, SoundRules.SfxAnswer, SoundRules.SfxMessage, SoundRules.SfxSend, SoundRules.SfxChapter,
                SoundRules.UiHover, SoundRules.UiClick, SoundRules.UiNext, SoundRules.UiNotebookOpen, SoundRules.UiNotebookClose,
                SoundRules.UiTab, SoundRules.UiPlace, SoundRules.UiUnplace, SoundRules.UiHint, SoundRules.UiStart, SoundRules.TitleMusic,
            }.ToList();

            // And everything the data names: music, the air of places, the sounds on single lines.
            foreach (string folder in Directory.GetDirectories(DataRoot))
            {
                var data = ChapterLoader.LoadFolder(folder);
                names.Add(data.chapter.music);
                names.Add(data.chapter.ending.music);
                names.AddRange(data.chapter.endings.Select(e => e.music));
                names.AddRange(data.locations.SelectMany(l => new[] { l.music, l.ambience }));
                names.AddRange(data.confronts.Select(c => c.music));
                names.AddRange(data.dialogues.Select(d => d.music));
                names.AddRange(data.dialogues.SelectMany(d => d.lines).SelectMany(l => new[] { l.sfx, l.music, l.ambience }));
            }

            foreach (string name in names.Where(n => !string.IsNullOrEmpty(n)).Distinct())
                Assert.That(File.Exists(Path.Combine(AudioFolder, name + ".wav")), Is.True, $"소리 파일이 없다: {name}.wav");
        }
    }
}
