using System;
using System.Collections.Generic;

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
