using System.Collections.Generic;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// The achievements that count up over any number of runs, and how far. Two devices' counts put
    /// together can pass a target neither of them had reached alone (Reached).
    /// </summary>
    public static class LifetimeAchievements
    {
        public const int TricksForNovice = 100;
        public const int TricksForMaster = 1000;
        public const int RailMetersForRider = 1000;

        /// <summary>Add whatever these lifetime counts have earned to the list of unlocked ones, once each.</summary>
        public static void Reached(long tricks, double railMeters, long bears, long flocks, ICollection<int> unlocked)
        {
            if (tricks >= TricksForNovice) Add(unlocked, AchievementId.TrickNovice);
            if (tricks >= TricksForMaster) Add(unlocked, AchievementId.TrickMaster);
            if (railMeters >= RailMetersForRider) Add(unlocked, AchievementId.RailRider);
            if (bears >= WildlifeAchievements.BearsForTracker) Add(unlocked, AchievementId.BearTracker);
            if (flocks >= WildlifeAchievements.FlocksForBirdwatcher) Add(unlocked, AchievementId.Birdwatcher);
        }

        private static void Add(ICollection<int> unlocked, AchievementId id)
        {
            if (!unlocked.Contains((int)id)) unlocked.Add((int)id);
        }
    }
}
