using System;
using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// Serializable save data for achievements.
    /// JsonUtility cannot serialize List of enums directly, so we store them as ints.
    /// </summary>
    [Serializable]
    public class AchievementSaveData
    {
        public List<int> UnlockedIdValues = new List<int>();
        public int TotalTricksLanded;
        public int TotalBearsTagged;
        public int TotalFlocksFlushed;
        public float TotalRailMeters;

        [NonSerialized]
        private List<AchievementId> _cachedIds;

        public List<AchievementId> UnlockedIds
        {
            get
            {
                if (_cachedIds == null)
                {
                    _cachedIds = new List<AchievementId>();
                    foreach (int val in UnlockedIdValues)
                    {
                        _cachedIds.Add((AchievementId)val);
                    }
                }
                return _cachedIds;
            }
        }

        /// <summary>
        /// Up to what a run that was cut off had counted, if that is more: the file it should have been in may not
        /// have reached the disk. No more than that run itself can have added. True when there was something.
        /// </summary>
        public bool CatchUp(KeptRun run)
        {
            if (run?.Stats == null) return false;

            int tricks = Later(TotalTricksLanded, run.LifeTricks, run.Stats.TrickCount);
            int bears = Later(TotalBearsTagged, run.LifeBears, run.BearsTagged);
            int flocks = Later(TotalFlocksFlushed, run.LifeFlocks, run.Stats.Flocks);
            float rails = Math.Max(TotalRailMeters, Math.Min(run.LifeRailMeters, TotalRailMeters + Math.Max(0f, run.Stats.GrindMetres)));
            bool more = tricks != TotalTricksLanded || bears != TotalBearsTagged || flocks != TotalFlocksFlushed || rails > TotalRailMeters;

            TotalTricksLanded = tricks;
            TotalBearsTagged = bears;
            TotalFlocksFlushed = flocks;
            if (more) TotalRailMeters = rails;
            return more;
        }

        private static int Later(int saved, int kept, int fromTheRun)
        {
            return Math.Max(saved, (int)Math.Min(kept, (long)saved + Math.Max(0, fromTheRun)));
        }

        public void Add(AchievementId id)
        {
            int val = (int)id;
            if (!UnlockedIdValues.Contains(val))
            {
                UnlockedIdValues.Add(val);
                _cachedIds?.Add(id);
            }
        }
    }
}
