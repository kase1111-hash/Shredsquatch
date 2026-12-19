using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>Where a herd is tried: its middle, how many elk, the way it faces and the key its elk are arranged by.</summary>
    public struct ElkSpot
    {
        public float X;
        public float Z;
        public int Count;

        /// <summary>The way the herd faces, degrees about +Y from +Z.</summary>
        public float Yaw;

        /// <summary>The roll key for the herd's own layout (ElkRules.Arrange, ElkRules.MemberYaw).</summary>
        public int Key;
    }

    /// <summary>
    /// When and where the elk herds appear down a run, from the run's seed and the distance down
    /// the slope alone: the first herd once the rider is 700-1100 m down, then one every
    /// 900-1600 m after each herd is placed, each 140-260 m ahead of the rider and 20-60 m to one
    /// side of its line, facing that line. When a spot will not do (trees, a run, in sight), the
    /// next try is 50 m further on, with fresh rolls.
    /// </summary>
    public sealed class ElkSchedule
    {
        public const float FirstMin = 700f;
        public const float FirstMax = 1100f;
        public const float GapMin = 900f;
        public const float GapMax = 1600f;
        public const float RetryStep = 50f;
        public const float AheadMin = 140f;
        public const float AheadMax = 260f;
        public const float SideMin = 20f;
        public const float SideMax = 60f;

        /// <summary>A herd faces the rider's line, give or take this many degrees.</summary>
        public const float FacingJitter = 30f;

        /// <summary>The rider's z at which the next herd is tried.</summary>
        public float NextZ { get; private set; }

        /// <summary>Herds placed so far this run.</summary>
        public int Placed { get; private set; }

        /// <summary>A run starts: the first herd's distance from the seed.</summary>
        public void Reset(int seed)
        {
            NextZ = FirstZ(seed);
            Placed = 0;
        }

        /// <summary>How far down the rider is when the first herd is tried.</summary>
        public static float FirstZ(int seed)
        {
            return Lerp(FirstMin, FirstMax, TerrainFeatures.U01(seed, 0, 0, WildlifeRules.SaltElkSchedule));
        }

        /// <summary>How much further down the next herd is tried after the one tried at triedZ was placed.</summary>
        public static float Gap(int seed, float triedZ)
        {
            return Lerp(GapMin, GapMax, TerrainFeatures.U01(seed, Key(triedZ), 1, WildlifeRules.SaltElkSchedule));
        }

        /// <summary>The rider has come far enough for the next herd, and there is still room for one before the glacier.</summary>
        public bool IsDue(float riderZ)
        {
            return riderZ >= NextZ && riderZ + AheadMin <= WildlifeRules.LimitZ;
        }

        /// <summary>The spot for the herd tried now, with the rider at (riderX, riderZ).</summary>
        public ElkSpot Spot(int seed, float riderX, float riderZ)
        {
            return SpotAt(seed, Key(NextZ), riderX, riderZ);
        }

        /// <summary>The spot for the herd tried at key (the scheduled z in whole metres) with the rider at (riderX, riderZ).</summary>
        public static ElkSpot SpotAt(int seed, int key, float riderX, float riderZ)
        {
            float ahead = Lerp(AheadMin, AheadMax, TerrainFeatures.U01(seed, key, 0, WildlifeRules.SaltElkPlace));
            ahead = Math.Min(ahead, Math.Max(AheadMin, WildlifeRules.LimitZ - riderZ));

            float side = TerrainFeatures.U01(seed, key, 0, WildlifeRules.SaltElkSide) < 0.5 ? -1f : 1f;
            float offset = Lerp(SideMin, SideMax, TerrainFeatures.U01(seed, key, 1, WildlifeRules.SaltElkSide));

            // Facing the rider's line, so it sees them side on as it comes down and they see it go by
            double turn = TerrainFeatures.U01(seed, key, 1, WildlifeRules.SaltElkPlace) * 2.0 - 1.0;
            float yaw = (side > 0f ? -90f : 90f) + (float)turn * FacingJitter;

            return new ElkSpot
            {
                X = riderX + side * offset,
                Z = Math.Min(riderZ + ahead, WildlifeRules.LimitZ),
                Count = ElkRules.HerdSize(TerrainFeatures.U01(seed, key, 0, WildlifeRules.SaltElkHerd)),
                Yaw = ElkRules.Wrap180(yaw),
                Key = key
            };
        }

        /// <summary>The herd tried now was placed, with the rider at riderZ: the next one is a gap further on.</summary>
        public void Place(int seed, float riderZ)
        {
            Placed++;
            NextZ = Math.Max(NextZ, riderZ) + Gap(seed, NextZ);
        }

        /// <summary>No room for the herd tried now: try again a little further on.</summary>
        public void Miss()
        {
            NextZ += RetryStep;
        }

        private static int Key(float z)
        {
            return (int)Math.Floor(z);
        }

        private static float Lerp(float from, float to, double roll)
        {
            return from + (to - from) * (float)roll;
        }
    }
}
