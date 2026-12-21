using Shredsquatch.Core;

namespace Shredsquatch.Progression
{
    /// <summary>The business mogul's achievement: mug him once (Hostile Takeover).</summary>
    public static class MogulAchievements
    {
        /// <summary>
        /// A target was scored: mugging the business mogul unlocks Hostile Takeover. True when
        /// this unlocked it (false for any other kind, or when it was already unlocked).
        /// </summary>
        public static bool OnTargetScored(ScoreTargetKind kind, IAchievementKeeper keeper)
        {
            return kind == ScoreTargetKind.Mogul && keeper != null && keeper.TryUnlock(AchievementId.HostileTakeover);
        }
    }
}
