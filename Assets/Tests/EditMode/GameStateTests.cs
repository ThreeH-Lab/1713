using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class GameStateTests
    {
        [Test]
        public void UnseeingAHotspotForgetsOnlyThatOne()
        {
            var state = new GameState();
            state.MarkSeen("desk", "next");
            state.MarkSeen("desk", "tray");

            state.Unsee("desk", "next");
            Assert.That(state.IsSeen("desk", "next"), Is.False);
            Assert.That(state.IsSeen("desk", "tray"), Is.True);

            state.Unsee("desk", "never_seen");
            Assert.That(state.seenHotspots.Count, Is.EqualTo(1));
        }

        [Test]
        public void AFreshStateCarriesNoSaveVersion()
        {
            // The save store stamps the version when it writes. A file without one reads as 0.
            Assert.That(new GameState().version, Is.EqualTo(0));
        }
    }
}
