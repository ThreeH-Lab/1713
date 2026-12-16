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
    }
}
