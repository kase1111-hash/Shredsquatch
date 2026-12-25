using Shredsquatch.Core;
using Shredsquatch.MiniGames;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// The achievements of the games on the lake and in the lodge. Gone Fishing and Bullseye are for something done,
    /// whether the game is played out or not; House Champion is for all three games of one lodge won.
    /// </summary>
    public static class MiniGameAchievements
    {
        /// <summary>Grams: the fish that is worth telling of.</summary>
        public const int BigFish = 5000;

        /// <summary>Something counted in a game (GameManager.OnMiniGameNoted). True when this unlocked one.</summary>
        public static bool OnNoted(in MiniGameResult soFar, IAchievementKeeper keeper)
        {
            if (keeper == null) return false;
            if (soFar.Kind == MiniGameKind.IceFishing) return soFar.BestGrams >= BigFish && keeper.TryUnlock(AchievementId.GoneFishing);
            return soFar.Kind == MiniGameKind.Darts && soFar.Bullseye && keeper.TryUnlock(AchievementId.Bullseye);
        }

        /// <summary>A game was played to its end. swept: all of its lodge's have been won with it.</summary>
        public static bool OnFinished(in MiniGameResult result, bool swept, IAchievementKeeper keeper)
        {
            return keeper != null && swept && MiniGameVisit.IsInTheLodge(result.Kind) && result.Outcome == MiniGameOutcome.Won
                && keeper.TryUnlock(AchievementId.HouseChampion);
        }
    }

    /// <summary>The achievements of the ice river and the mine shafts.</summary>
    public static class RideAchievements
    {
        /// <summary>A snow gauntlet was ridden to its end: a win is Snow Gauntlet's.</summary>
        public static bool OnGauntlet(YukigassenResult result, IAchievementKeeper keeper)
        {
            return result == YukigassenResult.Won && keeper != null && keeper.TryUnlock(AchievementId.SnowGauntlet);
        }

        /// <summary>From RideFeats. True when this unlocked one.</summary>
        public static bool OnFeat(RideFeat feat, IAchievementKeeper keeper)
        {
            if (keeper == null) return false;
            switch (feat)
            {
                case RideFeat.UnderTheIce: return keeper.TryUnlock(AchievementId.UnderTheIce);
                case RideFeat.SecondRail: return keeper.TryUnlock(AchievementId.SecondRail);
                default: return false;
            }
        }
    }
}
