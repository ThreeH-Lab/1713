using Game.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>
    /// The game is drawn for 1920x1080. In a window of another shape the picture keeps that
    /// shape, with bars around it, instead of being stretched to fit.
    /// </summary>
    public class ScreenShapeSceneTests : SceneTestBase
    {
        // The canvas of the game scene itself, not of whatever else the editor has open.
        Canvas Canvas()
        {
            foreach (var go in root.gameObject.scene.GetRootGameObjects())
            {
                var canvas = go.GetComponentInChildren<Canvas>(true);
                if (canvas != null) return canvas;
            }
            return null;
        }

        RectTransform Frame() => (RectTransform)Canvas().transform.Find("Frame");

        [Test]
        public void EverythingSitsInsideASixteenByNineFrame()
        {
            var frame = Frame();
            Assert.That(frame, Is.Not.Null, "캔버스 바로 아래에 Frame이 있어야 한다.");
            var fitter = frame.GetComponent<AspectRatioFitter>();
            Assert.That(fitter, Is.Not.Null);
            Assert.That(fitter.aspectMode, Is.EqualTo(AspectRatioFitter.AspectMode.FitInParent));
            Assert.That(fitter.aspectRatio, Is.EqualTo(16f / 9f).Within(0.001f));
            Assert.That(frame.GetComponent<RectMask2D>(), Is.Not.Null, "틀 밖으로 나간 것은 보이지 않아야 한다.");

            // Only the bars and the frame hang from the canvas itself: nothing else may stretch with the window.
            foreach (Transform child in Canvas().transform)
                Assert.That(child.name, Is.EqualTo("Letterbox").Or.EqualTo("Frame"), "틀 밖에 놓인 것: " + child.name);
        }

        [Test]
        public void TheCanvasScalesSoTheWholeFrameAlwaysFits()
        {
            var scaler = Canvas().GetComponent<CanvasScaler>();
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920, 1080)));
            Assert.That(scaler.screenMatchMode, Is.EqualTo(CanvasScaler.ScreenMatchMode.Expand));
        }

        [Test]
        public void TheNewQuestionDotStaysInsideTheNotebookButton()
        {
            PressToEnd();
            Assert.That(root.Notebook.UnseenMark, Is.True);
            var dot = (RectTransform)Frame().Find("StatusBar/NotebookButton/UnseenDot");
            Assert.That(dot, Is.Not.Null);
            var button = (RectTransform)dot.parent;
            // Anchored to the button's top right corner: its whole square has to lie left of and below that corner.
            Assert.That(dot.anchoredPosition.x + dot.sizeDelta.x * (1 - dot.pivot.x), Is.LessThanOrEqualTo(0f));
            Assert.That(dot.anchoredPosition.y + dot.sizeDelta.y * (1 - dot.pivot.y), Is.LessThanOrEqualTo(0f));
            Assert.That(button.rect.width, Is.GreaterThan(dot.sizeDelta.x));
        }

        // Every button that can be seen has to lie wholly inside the frame. A button in a
        // scrolling list is left out: it is meant to slide out of view.
        void AssertButtonsInsideFrame(string screen)
        {
            var frame = Frame();
            LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
            UnityEngine.Canvas.ForceUpdateCanvases();
            var edge = new Vector3[4];
            frame.GetWorldCorners(edge);
            float slack = (edge[2].y - edge[0].y) * 0.001f;
            int seen = 0;
            foreach (var button in frame.GetComponentsInChildren<Button>(false))
            {
                if (button.GetComponentInParent<ScrollRect>() != null) continue;
                var at = new Vector3[4];
                ((RectTransform)button.transform).GetWorldCorners(at);
                string name = screen + ": " + button.name;
                Assert.That(at[0].x, Is.GreaterThanOrEqualTo(edge[0].x - slack), name + " 왼쪽으로 나갔다.");
                Assert.That(at[0].y, Is.GreaterThanOrEqualTo(edge[0].y - slack), name + " 아래로 나갔다.");
                Assert.That(at[2].x, Is.LessThanOrEqualTo(edge[2].x + slack), name + " 오른쪽으로 나갔다.");
                Assert.That(at[2].y, Is.LessThanOrEqualTo(edge[2].y + slack), name + " 위로 나갔다.");
                seen++;
            }
            Assert.That(seen, Is.GreaterThan(0), screen + ": 버튼이 하나도 보이지 않는다.");
        }

        [Test]
        public void TitleButtonsFitOnTheScreen()
        {
            root.ShowTitle();
            AssertButtonsInsideFrame("제목 화면");
        }

        [Test]
        public void ButtonsFitOnEveryScreenOfChapterOne()
        {
            PressToEnd();
            AssertButtonsInsideFrame("조사");

            root.OpenNotebook();
            AssertButtonsInsideFrame("수첩");
            root.ShowNotebookQuestions();
            root.OpenQuestion("corridor");
            AssertButtonsInsideFrame("물음에 답하기");
            root.CloseNotebook();

            root.OpenMoveMenu();
            AssertButtonsInsideFrame("이동");
            root.MoveTo("desk");

            root.PressHotspot("tray");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            AssertButtonsInsideFrame("퍼즐 01");
            SolveOpenPuzzle();

            root.OpenMoveMenu();
            root.MoveTo("common");
            foreach (string hotspot in new[] { "board", "copier" })
            {
                root.PressHotspot(hotspot);
                PressToEnd();
                Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
                AssertButtonsInsideFrame("퍼즐 " + hotspot);
                SolveOpenPuzzle();
            }

            root.PressHotspot("senior");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            AssertButtonsInsideFrame("추궁");
            root.LeaveConfront();

            root.EndChapter();
            AssertButtonsInsideFrame("장 마무리");
        }
    }
}
