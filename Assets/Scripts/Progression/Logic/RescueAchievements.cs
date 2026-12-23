using Shredsquatch.Modes;

namespace Shredsquatch.Progression
{
    /// <summary>The ski rescue's achievement: Safe Hands, for three hurt skiers brought in on one run.</summary>
    public static class RescueAchievements
    {
        /// <summary>Skiers to bring in on one run.</summary>
        public const int Skiers = 3;

        /// <summary>From the rescue's news (RescueEvents). True when this unlocked it.</summary>
        public static bool OnNews(in RescueNews news, IAchievementKeeper keeper)
        {
            return news.Moment == RescueMoment.Delivered && news.Delivered >= Skiers && keeper != null
                && keeper.TryUnlock(AchievementId.SkiPatrol);
        }
    }
}
