using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// When the rabbits come and how many, by distance down the slope: the first meeting at
    /// 650-900 m, then one every 600-1000 m on the animals' stretches (about ten on the mountain),
    /// the first of a high-country stretch soon after it starts. Every roll is
    /// TerrainFeatures.U01 of the run's seed with the rabbits' own salts, so a seed gives the
    /// same meetings every run (where the snow lets them be placed). z is course z.
    /// </summary>
    public sealed class RabbitSchedule
    {
        // Looking for the next stretch: this step, and no further than a cycle and a half of the course
        private const float SearchStep = 40f;
        private const float SearchMost = 18000f;

        private int _seed;

        /// <summary>The meeting that is due next: 0 for the run's first.</summary>
        public int Serial { get; private set; }

        /// <summary>How many times this meeting has been tried and put off (each try rolls fresh spots).</summary>
        public int Tries { get; private set; }

        /// <summary>The rider's z at which the next rabbits are placed.</summary>
        public float NextZ { get; private set; }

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

        /// <summary>The meeting that was due is on (or was let go): draw the next one.</summary>
        public void Advance()
        {
            Serial++;
            Tries = 0;
            NextZ = OntoSnow(_seed, NextZ + Gap(_seed, Serial));
        }

        /// <summary>No spot would do: again RetryStep further down at fresh spots, and after MaxTries this meeting is let go.</summary>
        public void Retry()
        {
            if (Tries + 1 >= RabbitRules.MaxTries)
            {
                Advance();
                return;
            }
            Tries++;
            NextZ += RabbitRules.RetryStep;
        }

        /// <summary>The rider is far past meetings that were due (moved there, not ridden): they are let go. Returns how many.</summary>
        public int CatchUp(float riderZ)
        {
            int skipped = 0;
            while (riderZ - NextZ > RabbitRules.MissedBy && skipped < 10000)
            {
                Advance();
                skipped++;
            }
            return skipped;
        }

        #region The rolls

        /// <summary>The rider's z for the run's first rabbits.</summary>
        public static float FirstZ(int seed)
        {
            return Lerp(RabbitRules.FirstMinZ, RabbitRules.FirstMaxZ, Roll(seed, 0, 0, RabbitRules.SaltRabbitSchedule));
        }

        /// <summary>How much further down meeting serial (1 and on) comes after the one before it.</summary>
        public static float Gap(int seed, int serial)
        {
            return Lerp(RabbitRules.GapMin, RabbitRules.GapMax, Roll(seed, serial, 0, RabbitRules.SaltRabbitSchedule));
        }

        /// <summary>
        /// z where rabbits placed ahead of a rider there are on snow of theirs; otherwise a little
        /// way into the next stretch that is.
        /// </summary>
        public static float OntoSnow(int seed, float z)
        {
            if (Suits(z)) return z;
            for (float on = SearchStep; on < SearchMost; on += SearchStep)
            {
                double at = z + on;
                if (!WildlifeRange.TryGetStretch(at + RabbitRules.AheadMin, out double start, out _)) continue;

                double into = Lerp(RabbitRules.StretchMin, RabbitRules.StretchMax,
                    Roll(seed, (int)Math.Round(start), 0, RabbitRules.SaltRabbitStretch));
                return (float)(start + into - RabbitRules.AheadMin);
            }
            return z;
        }

        // Room ahead for the spot and the run-out below it, on one stretch
        private static bool Suits(float z)
        {
            double near = z + RabbitRules.AheadMin;
            double far = z + RabbitRules.AheadMax + RabbitRules.RunOut;
            return WildlifeRange.Contains(near) && WildlifeRange.End(near) >= far;
        }

        /// <summary>How many rabbits meeting serial has, 1 to MaxAlive.</summary>
        public static int Count(int seed, int serial)
        {
            double u = Roll(seed, serial, 0, RabbitRules.SaltRabbitGroup);
            return u < RabbitRules.AloneChance ? 1 : u < RabbitRules.AloneChance + RabbitRules.PairChance ? 2 : 3;
        }

        /// <summary>Where rabbit index (1 and on) of a group sits from the one before it, metres in x and z.</summary>
        public static void Offset(int seed, int serial, int index, out float dx, out float dz)
        {
            float gap = Lerp(RabbitRules.GroupMinGap, RabbitRules.GroupMaxGap, Roll(seed, serial, 2 * index - 1, RabbitRules.SaltRabbitGroup));

            // Below the one before and to one side, within 60 degrees of straight down: no two sit on one spot
            double angle = (Roll(seed, serial, 2 * index, RabbitRules.SaltRabbitGroup) - 0.5) * Math.PI * 2.0 / 3.0;
            dx = (float)Math.Sin(angle) * gap;
            dz = (float)Math.Cos(angle) * gap;
        }

        /// <summary>How long after the group's cue rabbit index goes (0 for the first).</summary>
        public static float Delay(int seed, int serial, int index)
        {
            float delay = 0f;
            for (int i = 1; i <= index; i++)
            {
                delay += Lerp(RabbitRules.FollowMin, RabbitRules.FollowMax, Roll(seed, serial, 10 + i, RabbitRules.SaltRabbitChance));
            }
            return delay;
        }

        /// <summary>How long rabbit index of a group runs ahead of the rider: the group's own time, give or take a little.</summary>
        public static float LeadSeconds(int seed, int serial, int index, bool brief)
        {
            float shared = brief
                ? Lerp(RabbitRules.ShortLeadMin, RabbitRules.ShortLeadMax, Roll(seed, serial, 0, RabbitRules.SaltRabbitChance))
                : Lerp(RabbitRules.LeadMin, RabbitRules.LeadMax, Roll(seed, serial, 0, RabbitRules.SaltRabbitChance));
            if (index <= 0) return shared;
            return shared + (float)(Roll(seed, serial, 20 + index, RabbitRules.SaltRabbitChance) * 2.0 - 1.0) * RabbitRules.LeadJitter;
        }

        /// <summary>How far ahead of the rider try number attempt of meeting serial puts its rabbits.</summary>
        public static float Ahead(int seed, int serial, int attempt)
        {
            return Lerp(RabbitRules.AheadMin, RabbitRules.AheadMax, Roll(seed, serial, attempt, RabbitRules.SaltRabbitPlace));
        }

        /// <summary>How far to the side of the rider's line (+ right of it), SideMin-SideMax either way.</summary>
        public static float Side(int seed, int serial, int attempt)
        {
            double u = Roll(seed, serial, attempt, RabbitRules.SaltRabbitSide);
            float distance = Lerp(RabbitRules.SideMin, RabbitRules.SideMax, u < 0.5 ? u * 2.0 : u * 2.0 - 1.0);
            return u < 0.5 ? -distance : distance;
        }

        /// <summary>Which way rabbit index sits facing, degrees about +Y from +Z: across the slope and a little up it.</summary>
        public static float Facing(int seed, int serial, int index)
        {
            double side = Roll(seed, serial, 30 + index, RabbitRules.SaltRabbitChance) < 0.5 ? -1.0 : 1.0;
            return (float)(side * (75.0 + 60.0 * Roll(seed, serial, 40 + index, RabbitRules.SaltRabbitChance)));
        }

        /// <summary>The seed of rabbit index's own small choices.</summary>
        public static uint BrainSeed(int seed, int serial, int index)
        {
            uint hash = TerrainFeatures.Hash(seed, serial, 50 + index, RabbitRules.SaltRabbitChance);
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
