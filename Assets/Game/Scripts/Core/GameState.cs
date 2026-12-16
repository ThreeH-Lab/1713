using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Everything the game remembers (game-spec 3.7): chapter and location, evidence, flags,
    /// seen hotspots. No numeric meters. Serializable so the save system can write it as JSON.
    /// </summary>
    [Serializable]
    public sealed class GameState
    {
        /// <summary>
        /// Which shape of save this was written as. Stamped by SaveStore when it writes. It has no
        /// initial value on purpose: a file from before versions existed must read as 0.
        /// </summary>
        public int version;
        public string chapter = "";
        public string location = "";
        public List<string> evidence = new List<string>();
        public List<string> flags = new List<string>();
        public List<string> seenHotspots = new List<string>();

        public bool HasEvidence(string id) => evidence.Contains(id);

        /// <summary>Returns true when the evidence is new.</summary>
        public bool AddEvidence(string id)
        {
            if (evidence.Contains(id)) return false;
            evidence.Add(id);
            return true;
        }

        public bool HasFlag(string id) => flags.Contains(id);

        /// <summary>Returns true when the flag was not set before.</summary>
        public bool SetFlag(string id)
        {
            if (flags.Contains(id)) return false;
            flags.Add(id);
            return true;
        }

        public bool IsSeen(string locationId, string hotspotId) =>
            seenHotspots.Contains(HotspotKey(locationId, hotspotId));

        public void MarkSeen(string locationId, string hotspotId)
        {
            string key = HotspotKey(locationId, hotspotId);
            if (!seenHotspots.Contains(key)) seenHotspots.Add(key);
        }

        /// <summary>Forgets that a hotspot was looked at, so it shows as new again.</summary>
        public void Unsee(string locationId, string hotspotId) =>
            seenHotspots.Remove(HotspotKey(locationId, hotspotId));

        /// <summary>
        /// Moves on to another chapter. Evidence and story flags are kept. What belongs to the places of
        /// the chapter left behind (seen marks, "entered" and "fired" flags) is dropped, because the next
        /// chapter may use the same place and trigger ids.
        /// </summary>
        public void StartChapter(string chapterId, string startLocation)
        {
            chapter = chapterId;
            location = startLocation;
            seenHotspots.Clear();
            flags.RemoveAll(f => f.StartsWith(EnteredPrefix) || f.StartsWith(FiredPrefix));
        }

        const string EnteredPrefix = "entered_";
        const string FiredPrefix = "fired_";

        public static string HotspotKey(string locationId, string hotspotId) => locationId + "." + hotspotId;

        /// <summary>Flag the game sets after a location's enterOnce dialogue has played.</summary>
        public static string EnteredFlag(string locationId) => EnteredPrefix + locationId;

        /// <summary>Flag the game sets after a chapter trigger has fired.</summary>
        public static string FiredFlag(string triggerId) => FiredPrefix + triggerId;
    }
}
