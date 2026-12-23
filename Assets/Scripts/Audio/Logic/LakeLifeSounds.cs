using Shredsquatch.Audio.Synth;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// The sounds of the skaters and the hockey game on the lake: which clips are theirs (rendered when the
    /// rider first comes near, not in the warm-up, so a phone that never reaches a lake never pays for them), how
    /// loud each is and how far it carries.
    /// </summary>
    public static class LakeLifeSounds
    {
        public const float ScrapeVolume = 0.35f, TapVolume = 0.55f, HitVolume = 0.75f, HornVolume = 0.6f;

        /// <summary>Metres: a blade is heard only close by, the horn over half the lake.</summary>
        public const float ScrapeReach = 28f, TapReach = 60f, HitReach = 90f, HornReach = 170f;

        /// <summary>Seconds between one push of a blade and the next that is heard.</summary>
        public const float ScrapeGap = 0.42f;

        public static bool IsLakeLifeClip(SoundId id)
        {
            return id >= SoundId.SkateScrape && id <= SoundId.GoalHorn;
        }
    }
}
