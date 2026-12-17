using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Tests
{
    /// <summary>A button shows that the pointer is on it, so the player can tell what can be pressed.</summary>
    public class HoverSceneTests : SceneTestBase
    {
        Button Find(string name) => root.gameObject.scene.GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<Button>(true)).First(b => b.name == name && b.gameObject.activeInHierarchy);

        static void Enter(Component c) =>
            ExecuteEvents.Execute(c.gameObject, new PointerEventData(null), ExecuteEvents.pointerEnterHandler);

        static void Leave(Component c) =>
            ExecuteEvents.Execute(c.gameObject, new PointerEventData(null), ExecuteEvents.pointerExitHandler);

        [Test]
        public void EveryButtonAnswersToThePointer()
        {
            var buttons = root.gameObject.scene.GetRootGameObjects()
                .SelectMany(go => go.GetComponentsInChildren<Button>(true)).ToList();
            Assert.That(buttons, Is.Not.Empty);
            // All but the screen-wide press areas, which are no buttons to look at: the two for reading on,
            // and the veil of the ride between floors, which a press only ends.
            foreach (var button in buttons.Where(b => b.name != "PressArea" && b.name != "ChatPressArea" && b.name != "FloorRide"))
                Assert.That(button.GetComponent<HoverTint>(), Is.Not.Null, button.name + "에 호버 표시가 없다.");
        }

        [Test]
        public void HoveringLightsAButtonAndLeavingPutsItBack()
        {
            root.ShowTitle();
            var button = Find("NewGame");
            var tint = button.GetComponent<HoverTint>();
            Assert.That(tint.Hovered, Is.False);

            Enter(button);
            Assert.That(tint.Hovered, Is.True);
            Assert.That(button.transform.localScale.x, Is.GreaterThan(1f));
            Assert.That(button.transform.Find("Hover").gameObject.activeSelf, Is.True);

            Leave(button);
            Assert.That(tint.Hovered, Is.False);
            Assert.That(button.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(button.transform.Find("Hover").gameObject.activeSelf, Is.False);
        }

        [Test]
        public void AButtonThatCannotBePressedDoesNotLight()
        {
            root.ShowTitle();
            Assert.That(root.Title.ContinueEnabled, Is.False);
            var button = Find("Continue");
            Enter(button);
            Assert.That(button.GetComponent<HoverTint>().Hovered, Is.False);
            Assert.That(button.transform.localScale, Is.EqualTo(Vector3.one));
        }

        [Test]
        public void AHotspotLiftsItsNameTagInsteadOfItsWholeArea()
        {
            PressToEnd();
            var spot = root.Explore.Buttons.First(b => b.Id == "memo");
            var tint = spot.GetComponent<HoverTint>();
            Enter(spot);
            Assert.That(tint.Hovered, Is.True);
            Assert.That(spot.transform.localScale, Is.EqualTo(Vector3.one), "조사 지점의 영역 자체는 커지지 않는다.");
            Assert.That(spot.transform.Find("Hover"), Is.Null, "조사 지점에는 덮개를 씌우지 않는다.");
            Leave(spot);
            Assert.That(tint.Hovered, Is.False);
        }
    }
}
