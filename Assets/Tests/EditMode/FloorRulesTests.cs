using System.Linq;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Floors of the building: which values are floors, their order, and the move list by floor.</summary>
    public class FloorRulesTests
    {
        static string Place(string id, string name, string floor, string unlock = "", string locked = "") => $@"
 {{ ""id"": ""{id}"", ""name"": ""{name}"", ""floor"": ""{floor}"", ""background"": ""bg"",
    ""unlock"": ""{unlock}"", ""lockedLabel"": ""{locked}"", ""hotspots"": [] }}";

        static ChapterData Data(string corrFloor = "17", string guardFloor = "B1") => ChapterLoader.Parse(new ChapterFiles
        {
            chapter = @"{ ""id"": ""t"", ""number"": 1, ""title"": ""t"", ""startLocation"": ""desk"" }",
            evidence = "[]",
            locations = "[" + string.Join(",",
                Place("desk", "내 자리", "12"),
                Place("guard", "지하 1층 경비실", guardFloor),
                Place("street", "본사 정문 앞", "out"),
                Place("corr", "17층 복도", corrFloor, "flag:x", "단서 부족"),
                Place("common", "12층 공용 공간", "12")) + "]",
            dialogues = "{}",
        });

        [Test]
        public void ValidFloors()
        {
            foreach (var f in new[] { "1", "17", "20", "B1", "B2", "out" }) Assert.That(FloorRules.IsValid(f), Is.True, f);
            foreach (var f in new[] { "", "0", "017", "b1", "B0", "17층", "옥상", "OUT" }) Assert.That(FloorRules.IsValid(f), Is.False, f);
        }

        [Test]
        public void LabelsAreAsWrittenExceptOutside()
        {
            Assert.That(FloorRules.Label("17"), Is.EqualTo("17"));
            Assert.That(FloorRules.Label("B1"), Is.EqualTo("B1"));
            Assert.That(FloorRules.Label("out"), Is.EqualTo("밖"));
        }

        [Test]
        public void ElevatorRunsOnlyBetweenTwoDifferentFloorsInside()
        {
            Assert.That(FloorRules.RidesElevator("12", "17"), Is.True);
            Assert.That(FloorRules.RidesElevator("17", "B1"), Is.True);
            Assert.That(FloorRules.RidesElevator("17", "17"), Is.False);
            Assert.That(FloorRules.RidesElevator("12", "out"), Is.False);
            Assert.That(FloorRules.RidesElevator("out", "12"), Is.False);
            Assert.That(FloorRules.RidesElevator("", "12"), Is.False);
        }

        [Test]
        public void BasementsSitBelowTheGroundFloorInOrder()
        {
            var order = new[] { "B2", "out", "1", "20", "B1", "3" }.OrderBy(FloorRules.Rank);
            Assert.That(order, Is.EqualTo(new[] { "20", "3", "1", "B1", "B2", "out" }));
        }

        [Test]
        public void FloorsAreListedTopDownWithPlacesInDataOrder()
        {
            var data = Data();
            var state = new GameState { location = "common" };
            var rows = ExploreRules.MoveFloors(data, state);
            Assert.That(rows.Select(r => r.Label), Is.EqualTo(new[] { "17", "12", "B1", "밖" }));
            Assert.That(rows.Select(r => r.Floor), Is.EqualTo(new[] { "17", "12", "B1", "out" }));
            Assert.That(rows[1].Options.Select(o => o.Location.id), Is.EqualTo(new[] { "desk", "common" }));
            Assert.That(rows.Select(r => r.Current), Is.EqualTo(new[] { false, true, false, false }));
            Assert.That(rows[0].Options[0].Label, Is.EqualTo("17층 복도 (단서 부족)"));
            Assert.That(rows[0].Options[0].Unlocked, Is.False);
        }

        [Test]
        public void UnknownFloorSortsLastAndShowsAsWritten()
        {
            var odd = Data(corrFloor: "옥상", guardFloor: "");
            var rows = ExploreRules.MoveFloors(odd, new GameState { location = "desk" });
            Assert.That(rows.Select(r => r.Label).Take(2), Is.EqualTo(new[] { "12", "밖" }));
            Assert.That(rows.Select(r => r.Label).Skip(2), Is.EquivalentTo(new[] { "옥상", "" }));
            Assert.That(rows.Sum(r => r.Options.Count), Is.EqualTo(odd.locations.Count));
        }
    }
}
