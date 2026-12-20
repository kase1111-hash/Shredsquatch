using Shredsquatch.Wildlife;

namespace Shredsquatch.Progression
{
    /// <summary>What the achievement rules need from whoever keeps the achievements (AchievementManager).</summary>
    public interface IAchievementKeeper
    {
        /// <summary>Unlock it; true when it was not unlocked before.</summary>
        bool TryUnlock(AchievementId id);

        /// <summary>Move a cumulative one on to this count; it unlocks at its target.</summary>
        void UpdateProgress(AchievementId id, float currentValue);
    }

    /// <summary>
    /// The animals' achievements: tag a bear, tag five, flush 25 flocks, find a fox hidden in the
    /// snow. They hear of the animals only through the wildlife news; the two lifetime counts
    /// live in the achievements' save.
    /// </summary>
    public static class WildlifeAchievements
    {
        /// <summary>Bears to tag for BearTracker, over any number of runs.</summary>
        public const int BearsForTracker = 5;

        /// <summary>Flocks to flush for Birdwatcher, over any number of runs.</summary>
        public const int FlocksForBirdwatcher = 25;

        /// <summary>
        /// Count one piece of wildlife news toward the achievements: a tag unlocks BearTag and
        /// moves BearTracker on, a flushed flock moves Birdwatcher on, and a fox that bolts from
        /// hiding (the rider rode up to it, or hit it) unlocks FoxSpotter. Returns true when it
        /// changed one of the lifetime counts.
        /// </summary>
        public static bool Count(WildlifeMoment moment, bool wasHidden, ref int bearsTagged, ref int flocksFlushed,
            IAchievementKeeper keeper)
        {
            switch (moment)
            {
                case WildlifeMoment.BearTagged:
                    bearsTagged = Increment(bearsTagged);
                    if (keeper != null)
                    {
                        keeper.TryUnlock(AchievementId.BearTag);
                        keeper.UpdateProgress(AchievementId.BearTracker, bearsTagged);
                    }
                    return true;

                case WildlifeMoment.FlockFlushed:
                    flocksFlushed = Increment(flocksFlushed);
                    if (keeper != null) keeper.UpdateProgress(AchievementId.Birdwatcher, flocksFlushed);
                    return true;

                case WildlifeMoment.FoxBolted:
                    // Only a fox that had blended in counts as found; one that ran before it could
                    // hide was in plain sight
                    if (wasHidden && keeper != null) keeper.TryUnlock(AchievementId.FoxSpotter);
                    return false;

                default:
                    return false;
            }
        }

        private static int Increment(int count)
        {
            return count < int.MaxValue ? count + 1 : count;
        }
    }
}
