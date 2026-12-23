using Shredsquatch.Lake.Curling;

namespace Shredsquatch.Progression
{
    /// <summary>The curling's achievement: Sweeping Victory, for the first game won against the Keeper of the ice.</summary>
    public static class CurlingAchievements
    {
        /// <summary>A game was played to its end. True when this unlocked it.</summary>
        public static bool OnFinished(CurlingResult result, IAchievementKeeper keeper)
        {
            return result == CurlingResult.Won && keeper != null && keeper.TryUnlock(AchievementId.CurlingWin);
        }
    }
}
