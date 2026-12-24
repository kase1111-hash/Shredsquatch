namespace Shredsquatch.Progression
{
    /// <summary>The achievement for the hiker who hides on the mountain: found once, with a throw or by riding into him.</summary>
    public static class HikerAchievements
    {
        /// <summary>From the hiker's news (HikerEvents). True when this unlocked it.</summary>
        public static bool OnTagged(IAchievementKeeper keeper)
        {
            return keeper != null && keeper.TryUnlock(AchievementId.NotWaldo);
        }
    }
}
