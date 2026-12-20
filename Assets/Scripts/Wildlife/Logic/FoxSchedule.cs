using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// When and where the snow foxes come, by distance down the slope. Encounter n (its serial)
    /// is due when the rider reaches NextZ; once it is placed (or passed over) the next one is
    /// drawn GapMin-GapMax further down. Every roll is TerrainFeatures.U01 of the run's seed with
    /// the foxes' own salts, the same roll WildlifeDirector.Roll makes, so a seed gives the same
    /// foxes in the same places every run (where the snow lets them be placed).
    /// </summary>
    public sealed class FoxSchedule
    {
        private int _seed;

        /// <summary>The encounter that is due next: 0 for the run's first fox.</summary>
        public int Serial { get; private set; }

        /// <summary>How many times this encounter has been tried and put off (each try rolls fresh spots).</summary>
        public int Attempt { get; private set; }

        /// <summary>The rider's z at which the next fox is placed.</summary>
        public float NextZ { get; private set; }

        /// <summary>The run starts: the first fox is drawn from the seed.</summary>
        public void Start(int seed)
        {
            _seed = seed;
            Serial = 0;
            Attempt = 0;
            NextZ = FirstZ(seed);
        }

        /// <summary>The rider has come far enough down for the next fox.</summary>
        public bool IsDue(float riderZ)
        {
            return riderZ >= NextZ;
        }

        /// <summary>The fox that was due is out (or was passed over): draw the next one.</summary>
        public void Advance()
        {
            Serial++;
            Attempt = 0;
            NextZ += Gap(_seed, Serial);
        }

        /// <summary>No spot would do (or the slope is full): try again RetryStep further down, at fresh spots.</summary>
        public void Retry()
        {
            Attempt++;
            NextZ += FoxRules.RetryStep;
        }

        /// <summary>
        /// The rider is far past the foxes that were due (moved there, not ridden): those are
        /// passed over rather than all placed at once. Returns how many were passed over.
        /// </summary>
        public int CatchUp(float riderZ)
        {
            int skipped = 0;
            while (riderZ - NextZ > FoxRules.MissedBy && skipped < 10000)
            {
                Advance();
                skipped++;
            }
            return skipped;
        }

        #region The rolls

        /// <summary>The rider's z for the run's first fox.</summary>
        public static float FirstZ(int seed)
        {
            return Lerp(FoxRules.FirstMinZ, FoxRules.FirstMaxZ, Roll(seed, 0, 0, WildlifeRules.SaltFoxSchedule));
        }

        /// <summary>How much further down encounter serial (1 and on) comes after the one before it.</summary>
        public static float Gap(int seed, int serial)
        {
            return Lerp(FoxRules.GapMin, FoxRules.GapMax, Roll(seed, serial, 0, WildlifeRules.SaltFoxSchedule));
        }

        /// <summary>Encounter serial is a pair of foxes.</summary>
        public static bool IsPair(int seed, int serial)
        {
            return Roll(seed, serial, 0, WildlifeRules.SaltFoxPair) < FoxRules.PairChance;
        }

        /// <summary>Where the partner of a pair lies, from the first fox (metres in x and z).</summary>
        public static void PairOffset(int seed, int serial, out float dx, out float dz)
        {
            float gap = Lerp(FoxRules.PairMinGap, FoxRules.PairMaxGap, Roll(seed, serial, 1, WildlifeRules.SaltFoxPair));
            float angle = (float)(Roll(seed, serial, 2, WildlifeRules.SaltFoxPair) * 2.0 * Math.PI);
            dx = MathF.Sin(angle) * gap;
            dz = MathF.Cos(angle) * gap;
        }

        /// <summary>How far ahead of the rider try number attempt of encounter serial places its fox.</summary>
        public static float Ahead(int seed, int serial, int attempt)
        {
            return Lerp(FoxRules.AheadMin, FoxRules.AheadMax, Roll(seed, serial, attempt, WildlifeRules.SaltFoxPlace));
        }

        /// <summary>How far to the side of the rider's line (+ right of it, - left), SideMin-SideMax either way.</summary>
        public static float Side(int seed, int serial, int attempt)
        {
            double u = Roll(seed, serial, attempt, WildlifeRules.SaltFoxSide);
            double half = u < 0.5 ? u * 2.0 : u * 2.0 - 1.0;
            float distance = Lerp(FoxRules.SideMin, FoxRules.SideMax, half);
            return u < 0.5 ? -distance : distance;
        }

        /// <summary>
        /// Which way fox index (0, or 1 for a partner) of encounter serial faces when placed,
        /// degrees about +Y from +Z: across the slope, one way or the other, give or take 40.
        /// </summary>
        public static float Facing(int seed, int serial, int index)
        {
            double u = Roll(seed, serial, 2 * index, WildlifeRules.SaltFoxChance);
            double jitter = Roll(seed, serial, 2 * index + 1, WildlifeRules.SaltFoxChance) * 2.0 - 1.0;
            return (float)((u < 0.5 ? -90.0 : 90.0) + 40.0 * jitter);
        }

        /// <summary>The seed of fox index's own small choices (stand or trot, how quick, how fast it runs).</summary>
        public static uint BrainSeed(int seed, int serial, int index)
        {
            uint hash = TerrainFeatures.Hash(seed, serial, 16 + index, WildlifeRules.SaltFoxChance);
            return hash != 0u ? hash : 1u;
        }

        #endregion

        private static double Roll(int seed, int a, int b, int salt)
        {
            return TerrainFeatures.U01(seed, a, b, salt);
        }

        private static float Lerp(float from, float to, double t)
        {
            return from + (to - from) * (float)t;
        }
    }
}
