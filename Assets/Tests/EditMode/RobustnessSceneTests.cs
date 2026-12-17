using System.IO;
using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>
    /// The game at its edges: quitting at an awkward moment, pressing things in an order
    /// nobody planned for. None of it may lose what the player did or leave them stuck.
    /// </summary>
    public class RobustnessSceneTests : SceneTestBase
    {
        GameState Saved() => new SaveStore(TestSavePath).Load();

        void OpenTheCorridor()
        {
            PressToEnd();
            root.State.SetFlag(QuestionRules.AnsweredFlag("corridor"));
            root.ShowExplore();
        }

        [Test]
        public void QuittingDuringAFirstVisitSceneDoesNotSkipIt()
        {
            OpenTheCorridor();
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.True);
            Assert.That(root.Dialogue.IsPlaying, Is.True, "처음 들어갈 때의 장면이 나와야 한다.");

            // The game is closed in the middle of that scene.
            var saved = Saved();
            Assert.That(saved.location, Is.EqualTo("desk"), "장면이 끝나기 전에는 그곳에 들어간 것으로 저장하지 않는다.");
            Assert.That(saved.HasFlag(GameState.EnteredFlag("corr")), Is.False);

            RestartGame();
            root.ContinueGame();
            Assert.That(root.State.location, Is.EqualTo("desk"));
            root.OpenMoveMenu();
            root.MoveTo("corr");
            Assert.That(root.Dialogue.IsPlaying, Is.True, "이어한 뒤 다시 가면 그 장면이 처음부터 나와야 한다.");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("corr_enter")));

            PressToEnd();
            Assert.That(Saved().location, Is.EqualTo("corr"));
            Assert.That(Saved().HasFlag(GameState.EnteredFlag("corr")), Is.True);
        }

        [Test]
        public void APlaceWithNoSceneIsSavedOnArrival()
        {
            PressToEnd();
            root.OpenMoveMenu();
            root.MoveTo("common");
            Assert.That(Saved().location, Is.EqualTo("common"));
        }

        [Test]
        public void AFirstVisitSceneIsPlayedInItsOwnPlace()
        {
            OpenTheCorridor();
            // A scene that names no background of its own, as chapter 5's do.
            foreach (var line in root.Data.FindDialogue("corr_enter").lines) line.background = null;

            root.OpenMoveMenu();
            root.MoveTo("corr");
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            Assert.That(root.Dialogue.Background.CurrentName, Is.EqualTo("bg_corr"), "앞 장소의 그림 위에서 장면이 나오면 안 된다.");
            Assert.That(root.Mood.Level, Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(root.LocationLabel, Is.EqualTo("17층 복도"));
        }

        [Test]
        public void WhatWasDoneBeforeATriggerSceneIsSavedBeforeItPlays()
        {
            PressToEnd();
            foreach (string id in new[] { "note", "power", "plan" }) root.State.AddEvidence(id);
            root.PressHotspot("next");
            PressThroughLine();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("all_clues")), "세 단서의 대사가 이어져야 한다.");

            // Closed during that line: looking at the next desk must not be forgotten.
            Assert.That(Saved().IsSeen("desk", "next"), Is.True);
        }

        [Test]
        public void TheNotebookOpenedFromTheMoveListCanAnswer()
        {
            PressToEnd();
            root.OpenMoveMenu();
            root.OpenNotebook();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "수첩을 열면 이동 목록에서 조사 화면으로 돌아온다.");
            root.ShowNotebookQuestions();
            Assert.That(root.Notebook.Hint, Is.EqualTo(UiText.QuestionsHint));
            root.OpenQuestion("corridor");
            Assert.That(root.CurrentQuestion, Is.Not.Null);
        }

        [Test]
        public void AnEndingCardThatLeadsToTheChapterEndLeavesTheClosingScreenWorking()
        {
            PressToEnd();
            root.Data.chapter.endings.Add(new EndingCardDef { id = "test_card", title = "카드", body = "본문", button = "닫는다" });
            root.ShowEndingCard("test_card", root.EndChapter);
            Assert.That(root.Ending.Title, Is.EqualTo("카드"));

            root.LeaveEnding();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.Ending.IsVisible, Is.True);
            Assert.That(root.Ending.Title, Is.EqualTo(root.Data.chapter.ending.title), "장 마무리 화면이 떠 있어야 한다.");

            // And its button still works.
            root.LeaveEnding();
            Assert.That(root.ShowingPreview, Is.True);
        }

        [Test]
        public void AnEndingCardWithNothingAfterItComesBackToTheGame()
        {
            PressToEnd();
            root.Data.chapter.endings.Add(new EndingCardDef { id = "test_card", title = "카드", body = "본문", button = "닫는다" });
            root.ShowEndingCard("test_card");
            root.LeaveEnding();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.Ending.IsVisible, Is.False);
        }

        [Test]
        public void GoingToAPlaceThatDoesNotExistLeavesThePlayerWhereTheyWere()
        {
            PressToEnd();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("없는 장소 id"));
            root.EnterLocation("nowhere");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo("desk"));
            Assert.That(root.Explore.IsVisible, Is.True);
        }

        [Test]
        public void ASaveCutOffMidWriteIsStillFound()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();
            Assert.That(File.Exists(TestSavePath), Is.True);

            // The game was killed after the new save was written but before it took the old one's place.
            File.Move(TestSavePath, TestSavePath + ".tmp");
            var found = Saved();
            Assert.That(found, Is.Not.Null);
            Assert.That(found.HasEvidence("memo"), Is.True);
            File.Delete(TestSavePath + ".tmp");
        }

        [Test]
        public void InABrowserTheSaveHasAPlaceOfItsOwn()
        {
            // The engine's folder there is named after the page's address and changes with each upload.
            Assert.That(SaveStore.PathOn(RuntimePlatform.WebGLPlayer, "/idbfs/0123abcd"), Is.EqualTo("/idbfs/1713ho/save.json"));
            Assert.That(SaveStore.PathOn(RuntimePlatform.WindowsPlayer, "C:/saves"), Is.EqualTo(Path.Combine("C:/saves", "save.json")));
        }

        [Test]
        public void WhereFilesCannotBeSwappedTheNewestSaveStillWins()
        {
            // A browser's file system has no one-step swap. The save must work without it.
            bool before = SaveStore.SwapsInOneStep;
            SaveStore.SwapsInOneStep = false;
            try
            {
                var store = new SaveStore(TestSavePath);
                var state = new GameState { chapter = "ch1", location = "desk" };
                store.Save(state);
                state.AddEvidence("memo");
                store.Save(state);
                state.location = "common";
                store.Save(state);

                var found = store.Load();
                Assert.That(found, Is.Not.Null);
                Assert.That(found.location, Is.EqualTo("common"));
                Assert.That(found.HasEvidence("memo"), Is.True);
                Assert.That(File.Exists(TestSavePath + ".tmp"), Is.False, "쓰던 파일이 남으면 안 된다.");
            }
            finally { SaveStore.SwapsInOneStep = before; }
        }

        [Test]
        public void ABlackoutIsNotUndoneByAFlickerStillRunning()
        {
            root.Mood.Flicker();
            Assert.That(root.Mood.IsFlickering, Is.True);
            root.Mood.SetBlack(true);
            Assert.That(root.Mood.IsFlickering, Is.False, "암전이 시작되면 깜빡임은 끝나야 한다.");
            root.Mood.SetBlack(false);
        }

        [Test]
        public void ABlackoutOnTheLastLineDoesNotOutliveTheDialogue()
        {
            PressToEnd();
            root.PressHotspot("tray");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            root.LeavePuzzle();

            // The lead-in to a puzzle ends in the dark: the puzzle must still be lit.
            var lines = root.Data.FindDialogue("desk_tray_before").lines;
            lines[lines.Count - 1].fx = LineFx.Black;
            root.PressHotspot("tray");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.Mood.IsBlack, Is.False);
        }

        [Test]
        public void TheScreenWidePressAreasDoNotBehaveLikeButtons()
        {
            var areas = root.gameObject.scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Button>(true))
                .Where(b => b.name == "PressArea" || b.name == "ChatPressArea").ToList();
            Assert.That(areas.Count, Is.EqualTo(2));
            // Pressing the screen to read on is not pressing a button: no veil, no growing, no click.
            foreach (var area in areas)
                Assert.That(area.GetComponent<HoverTint>(), Is.Null, area.name);
        }
    }
}
