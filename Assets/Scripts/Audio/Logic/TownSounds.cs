using Shredsquatch.Audio.Synth;
using Shredsquatch.Terrain;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// The town's sounds: the bells that drift over its streets while the rider is in it, and
    /// which synth clips belong to the town. Those clips are rendered on the first town entry, not
    /// in the warm-up, so a phone that never reaches the town never pays for them.
    /// </summary>
    public static class TownSounds
    {
        /// <summary>
        /// The bells' hash salt, in the chase, HUD and audio block (220-224). Named so that the
        /// salt registry, which gives every type whose name starts "Town" the town's block, does
        /// not count it: the audio workstream owns it.
        /// </summary>
        public const int BellsSalt = 221;

        /// <summary>The shortest and longest gap between two peals, seconds.</summary>
        public const float MinBellGap = 7f;
        public const float MaxBellGap = 12f;

        /// <summary>The first peal comes this long after the rider rides into the town, seconds.</summary>
        public const float FirstBell = 2f;

        /// <summary>The bells' level.</summary>
        public const float BellVolume = 0.35f;

        /// <summary>Seconds to the next peal after the count-th, 7 to 12, the same for a seed every run.</summary>
        public static float NextBellGap(int seed, int count)
        {
            double u = TerrainFeatures.U01(seed, count, 0, BellsSalt);
            return (float)(MinBellGap + (MaxBellGap - MinBellGap) * u);
        }

        /// <summary>The clips heard only in or near the town, rendered when the rider first gets there.</summary>
        public static bool IsTownClip(SoundId id)
        {
            return id == SoundId.CarHorn || id == SoundId.PlowScrape || id == SoundId.TownBells;
        }
    }
}
