using System.Text.RegularExpressions;
using Game.UI;

namespace Game.Core
{
    /// <summary>
    /// Floors of the building as locations.json writes them: "17" above ground, "B1" below,
    /// "out" for a place outside. Which floors a chapter has comes from its data alone.
    /// </summary>
    public static class FloorRules
    {
        public const string Outside = "out";

        static readonly Regex Above = new Regex("^[1-9][0-9]*$");
        static readonly Regex Below = new Regex("^B[1-9][0-9]*$");

        public static bool IsValid(string floor) =>
            floor != null && (floor == Outside || Above.IsMatch(floor) || Below.IsMatch(floor));

        /// <summary>
        /// Place in the list, smaller is higher up: the top floor first, basements under the ground
        /// floor, outside under those. A value that is no floor goes last and nothing breaks.
        /// </summary>
        public static int Rank(string floor)
        {
            if (floor == Outside) return int.MaxValue - 1;
            if (floor != null && Above.IsMatch(floor) && int.TryParse(floor, out int up)) return -up;
            if (floor != null && Below.IsMatch(floor) && int.TryParse(floor.Substring(1), out int down)) return down;
            return int.MaxValue;
        }

        /// <summary>What the floor's name tag says.</summary>
        public static string Label(string floor) => floor == Outside ? UiText.FloorOutside : floor ?? "";

        /// <summary>True when going from one to the other is a ride: two different floors, both inside.</summary>
        public static bool RidesElevator(string from, string to) =>
            IsValid(from) && IsValid(to) && from != Outside && to != Outside && from != to;
    }
}
