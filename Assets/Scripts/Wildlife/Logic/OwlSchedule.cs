using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// When an owl comes and which, by distance down the slope: the first placed at 520-800 m, then
    /// one every 550-850 m of the owls' own stretches. They come in pairs of one brown and one
    /// snow owl, in either order, so nobody rides far without meeting both. Every roll is
    /// TerrainFeatures.U01 of the run's seed with the owls' own salts: a seed gives the same owls
    /// every run, where the mountain has seats for them. z is course z.
    /// </summary>
    public sealed class OwlSchedule
    {
        // Looking for the next stretch: this step, and no further than a cycle and a half of the course
        private const float SearchStep = 20f;
        private const float SearchMost = 24000f;

        private int _seed;

        /// <summary>The owl that is due next: 0 for the run's first.</summary>
        public int Serial { get; private set; }

        /// <summary>How many times this one has been tried and put off.</summary>
        public int Tries { get; private set; }

        /// <summary>The rider's z at which it is placed.</summary>
        public float NextZ { get; private set; }

        /// <summary>The kind it is meant to be.</summary>
        public OwlKind Kind => KindOf(_seed, Serial);

        public void Start(int seed)
        {
            _seed = seed;
            Serial = 0;
            Tries = 0;
            NextZ = FirstZ(seed);
        }

        public bool IsDue(float riderZ)
        {
            return riderZ >= NextZ;
        }

        /// <summary>The owl that was due sits (or was let go): the next one.</summary>
        public void Advance()
        {
            Serial++;
            Tries = 0;
            NextZ = OntoStretch(_seed, NextZ + Gap(_seed, Serial));
        }

        /// <summary>No seat would do: again a little further down, and after MaxTries this owl is let go.</summary>
        public void Retry()
        {
            if (Tries + 1 >= OwlRules.MaxTries)
            {
                Advance();
                return;
            }
            Tries++;
            NextZ += OwlRules.RetryStep;
        }

        /// <summary>The rider is far past owls that were due (moved there, not ridden): they are let go. Returns how many.</summary>
        public int CatchUp(float riderZ)
        {
            int skipped = 0;
            while (riderZ - NextZ > OwlRules.MissedBy && skipped < 10000)
            {
                Advance();
                skipped++;
            }
            return skipped;
        }

        #region The rolls

        public static float FirstZ(int seed)
        {
            return Lerp(OwlRules.FirstMinZ, OwlRules.FirstMaxZ, Roll(seed, 0, OwlRules.SaltOwlSchedule));
        }

        /// <summary>How much further down owl serial (1 and on) comes after the one before it.</summary>
        public static float Gap(int seed, int serial)
        {
            return Lerp(OwlRules.GapMin, OwlRules.GapMax, Roll(seed, serial, OwlRules.SaltOwlSchedule));
        }

        /// <summary>Which owl: of every two, one of each kind, the order rolled.</summary>
        public static OwlKind KindOf(int seed, int serial)
        {
            bool brownFirst = Roll(seed, serial / 2, OwlRules.SaltOwlKind) < 0.5;
            return brownFirst == (serial % 2 == 0) ? OwlKind.Brown : OwlKind.Snow;
        }

        /// <summary>z where the seats ahead of a rider there are on a stretch of the owls'; otherwise a little way into the next one.</summary>
        public static float OntoStretch(int seed, float z)
        {
            if (Suits(z)) return z;
            for (float on = SearchStep; on < SearchMost; on += SearchStep)
            {
                float at = z + on;
                if (!Suits(at)) continue;
                int stretch = (int)Math.Round(at / 100.0);
                return at + Lerp(OwlRules.StretchMin, OwlRules.StretchMax, Roll(seed, stretch, OwlRules.SaltOwlStretch));
            }
            return z;
        }

        // Room for the whole circle the seats are looked for in
        private static bool Suits(float z)
        {
            return OwlRules.Contains(z + OwlRules.AheadMin, OwlKind.Snow) && OwlRules.Contains(z + OwlRules.AheadMax, OwlKind.Snow);
        }

        /// <summary>The seed of one owl's own small choices.</summary>
        public static uint BrainSeed(int seed, int serial)
        {
            uint hash = TerrainFeatures.Hash(seed, serial, 7, OwlRules.SaltOwlChance);
            return hash != 0u ? hash : 1u;
        }

        #endregion

        private static double Roll(int seed, int a, int salt)
        {
            return TerrainFeatures.U01(seed, a, 0, salt);
        }

        private static float Lerp(float from, float to, double t)
        {
            return from + (to - from) * (float)t;
        }
    }
}
