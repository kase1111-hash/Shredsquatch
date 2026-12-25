using System;
using Shredsquatch.Core;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// How the frozen lake's thin ice (LakeLayout.ThinAt) bears a rider: a fast one it carries, a slow one it
    /// gives way under after a moment. Strain is 0 for sound ice and 1 when it breaks. Below the difficulty's
    /// holding speed it rises, back at speed or on anything else it eases; a little over the holding speed the
    /// ice already cracks, to look at and to hear, and holds. The same at any frame rate. No UnityEngine.
    /// </summary>
    public static class ThinIceRules
    {
        /// <summary>Seconds for a strain of 1 to be gone again.</summary>
        public const float EaseSeconds = 1.5f;

        /// <summary>The ice ahead is named this many seconds before the board is on it, and from no nearer than NearestWarning metres.</summary>
        public const float WarnSeconds = 1.5f, NearestWarning = 14f;

        private static readonly float[] HoldKmh = { 25f, 40f, 50f, 58f };
        private static readonly float[] CrackKmh = { 35f, 52f, 62f, 72f };
        private static readonly float[] Seconds = { 2.5f, 1.2f, 0.8f, 0.5f };

        /// <summary>The slowest the ice carries for ever (km/h). towing: a hurt skier on the sled makes every difficulty as kind as Easy.</summary>
        public static float Holds(Difficulty difficulty, bool towing = false) => HoldKmh[Row(difficulty, towing)];

        /// <summary>Below this it cracks (km/h); below Holds it strains as well.</summary>
        public static float CracksBelow(Difficulty difficulty, bool towing = false) => CrackKmh[Row(difficulty, towing)];

        /// <summary>Seconds below Holds from sound ice to broken.</summary>
        public static float SecondsToBreak(Difficulty difficulty, bool towing = false) => Seconds[Row(difficulty, towing)];

        /// <summary>
        /// The strain after dt seconds. onThin: the board rests on thin ice; false in the air, on a rail, a deck
        /// or thick ice, and for a rider who cannot be put down (already down, getting up or still flashing).
        /// </summary>
        public static float Step(float strain, float kmh, bool onThin, Difficulty difficulty, bool towing, float dt)
        {
            if (!(strain > 0f)) strain = 0f;        // NaN too
            if (!(dt > 0f)) return Math.Min(1f, strain);
            bool gives = onThin && !(kmh >= Holds(difficulty, towing));
            strain += gives ? dt / SecondsToBreak(difficulty, towing) : -dt / EaseSeconds;
            return Math.Max(0f, Math.Min(1f, strain));
        }

        /// <summary>True when it gives way under the rider.</summary>
        public static bool Breaks(float strain) => strain >= 1f;

        /// <summary>Seconds from one crack to the next: unhurried on sound ice, a crackle as it is about to go.</summary>
        public static float CrackGap(float strain)
        {
            float s = Math.Max(0f, Math.Min(1f, strain));
            return 0.62f - 0.46f * s;
        }

        /// <summary>How far ahead of a rider at this speed thin ice is looked for (m).</summary>
        public static float WarnAhead(float kmh) => Math.Max(NearestWarning, Math.Max(0f, kmh) / 3.6f * WarnSeconds);

        /// <summary>Is there thin ice on the way the rider goes, within reach metres of (x, z)? (dirX, dirZ) is that way, of any length; with none it is only looked for underfoot.</summary>
        public static bool IsAhead(int seed, double x, double z, double dirX, double dirZ, double reach)
        {
            double length = Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (!(length > 1e-6)) return LakeLayout.ThinAt(seed, x, z);
            dirX /= length;
            dirZ /= length;
            for (double d = 0; d < reach; d += LookStep)
            {
                if (LakeLayout.ThinAt(seed, x + dirX * d, z + dirZ * d)) return true;
            }
            return LakeLayout.ThinAt(seed, x + dirX * reach, z + dirZ * reach);
        }

        private const double LookStep = 3;      // under a cell of the ice (GlacierLayout.Quad)

        private static int Row(Difficulty difficulty, bool towing)
        {
            if (towing) return 0;
            switch (difficulty)
            {
                case Difficulty.Easy: return 0;
                case Difficulty.Hard: return 2;
                case Difficulty.Extreme: return 3;
                default: return 1;
            }
        }
    }
}
