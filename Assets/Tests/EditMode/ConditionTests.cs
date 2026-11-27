using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    public class ConditionTests
    {
        static GameState State(string[] evidence, string[] flags)
        {
            var s = new GameState();
            foreach (string e in evidence) s.AddEvidence(e);
            foreach (string f in flags) s.SetFlag(f);
            return s;
        }

        [Test]
        public void EmptyConditionIsTrue()
        {
            var s = new GameState();
            Assert.That(Condition.Evaluate("", s), Is.True);
            Assert.That(Condition.Evaluate(null, s), Is.True);
            Assert.That(Condition.Evaluate("   ", s), Is.True);
        }

        [Test]
        public void HasAndNotHas()
        {
            var s = State(new[] { "note" }, new string[0]);
            Assert.That(Condition.Evaluate("has:note", s), Is.True);
            Assert.That(Condition.Evaluate("has:power", s), Is.False);
            Assert.That(Condition.Evaluate("!has:power", s), Is.True);
            Assert.That(Condition.Evaluate("!has:note", s), Is.False);
        }

        [Test]
        public void Flags()
        {
            var s = State(new string[0], new[] { "talked_to_senior" });
            Assert.That(Condition.Evaluate("flag:talked_to_senior", s), Is.True);
            Assert.That(Condition.Evaluate("!flag:talked_to_senior", s), Is.False);
            Assert.That(Condition.Evaluate("flag:seen_board", s), Is.False);
            // Evidence and flags are separate name spaces.
            Assert.That(Condition.Evaluate("has:talked_to_senior", s), Is.False);
        }

        [Test]
        public void AndNeedsEveryTerm()
        {
            var s = State(new[] { "note", "power" }, new string[0]);
            Assert.That(Condition.Evaluate("has:note & has:power & has:plan", s), Is.False);
            s.AddEvidence("plan");
            Assert.That(Condition.Evaluate("has:note & has:power & has:plan", s), Is.True);
            Assert.That(Condition.Evaluate("has:note&!has:order", s), Is.True);
        }

        [Test]
        public void BadSyntaxIsRejected()
        {
            Assert.That(Condition.TryParse("note", out _, out string error), Is.False);
            Assert.That(error, Is.Not.Empty);
            Assert.That(Condition.TryParse("has:", out _, out _), Is.False);
            Assert.That(Condition.TryParse("has:a & ", out _, out _), Is.False);
            Assert.That(Condition.TryParse("has:a b", out _, out _), Is.False);
            Assert.Throws<FormatException>(() => Condition.Parse("got:note"));
        }

        [Test]
        public void GameStateKeepsEachItemOnce()
        {
            var s = new GameState();
            Assert.That(s.AddEvidence("memo"), Is.True);
            Assert.That(s.AddEvidence("memo"), Is.False);
            Assert.That(s.evidence.Count, Is.EqualTo(1));
            Assert.That(s.SetFlag("a"), Is.True);
            Assert.That(s.SetFlag("a"), Is.False);
            s.MarkSeen("desk", "drawer");
            s.MarkSeen("desk", "drawer");
            Assert.That(s.seenHotspots.Count, Is.EqualTo(1));
            Assert.That(s.IsSeen("desk", "drawer"), Is.True);
            Assert.That(s.IsSeen("common", "drawer"), Is.False);
        }
    }
}
