using Shredsquatch.Sasquatch;
using Shredsquatch.Slalom;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// The chase's and the slalom's achievements: get 1000 m clear of a Sasquatch (Escape Artist),
    /// ride a slalom course with every gate (Slalom Ace). They hear of both only through the news.
    /// </summary>
    public static class ChaseAchievements
    {
        /// <summary>A Sasquatch escaped from view unlocks EscapeArtist; true when the news counted.</summary>
        public static bool OnChase(ChaseMoment moment, IAchievementKeeper keeper)
        {
            if (moment != ChaseMoment.Escaped) return false;
            if (keeper != null) keeper.TryUnlock(AchievementId.EscapeArtist);
            return true;
        }

        /// <summary>A slalom finished clean unlocks SlalomAce; true when the news counted.</summary>
        public static bool OnSlalom(SlalomMoment moment, bool clean, IAchievementKeeper keeper)
        {
            if (moment != SlalomMoment.Finished || !clean) return false;
            if (keeper != null) keeper.TryUnlock(AchievementId.SlalomAce);
            return true;
        }
    }
}
