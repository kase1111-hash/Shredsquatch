using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>Where a moose is tried: its place, the way it faces, its looks and the key it is rolled by.</summary>
    public struct MooseSpot
    {
        public float X;
        public float Z;
        public float Yaw;

        /// <summary>Which of WildlifeArt's moose it is (a cow about every other time).</summary>
        public int Look;
        public int Key;
    }

    /// <summary>
    /// When and where a moose stands down a run, from the run's seed and the distance alone: the first once the rider
    /// is 1300-2000 m down, then one every 1500-2500 m (about one in two kilometres), near the line the rider is on:
    /// StandMin to StandMax to one side of where it leads. A moose that could be seen appearing where it was rolled
    /// is tried again a little further on, and after a few of those put past the fog instead (Spot's far). In the
    /// high country a stretch of tree line or moguls has its first within FirstInStretch.
    /// </summary>
    public sealed class MooseSchedule
    {
        public const float FirstMin = 1300f;
        public const float FirstMax = 2000f;
        public const float GapMin = 1500f;
        public const float GapMax = 2500f;
        public const float FirstInStretch = 900f;
        public const float RetryStep = 30f;

        public const float AheadMin = 120f;
        public const float AheadMax = 190f;

        /// <summary>It stands this far to the side of the rider's line, metres: near enough to warn whoever holds it (MooseRules.WarnPass), and now and then to come.</summary>
        public const float StandMin = 3f;
        public const float StandMax = 12f;

        /// <summary>This many tries near by before it is placed far off, past the fog.</summary>
        public const int NearTries = 5;

        /// <summary>How far down the rider's drift across the slope is followed: nobody holds a slant for longer (m).</summary>
        public const float FollowLine = 110f;

        /// <summary>It stands broadside to the rider, give or take this many degrees.</summary>
        public const float FacingJitter = 40f;

        private float _keyZ;
        private int _tries;

        public float NextZ { get; private set; }

        public int Placed { get; private set; }

        /// <summary>Tried near by often enough: put this one past the fog.</summary>
        public bool Far => _tries >= NearTries;

        public void Reset(int seed)
        {
            NextZ = FirstZ(seed);
            _keyZ = NextZ;
            _tries = 0;
            Placed = 0;
        }

        public static float FirstZ(int seed)
        {
            return Lerp(FirstMin, FirstMax, TerrainFeatures.U01(seed, 0, 0, MooseRules.SaltSchedule));
        }

        public static float Gap(int seed, float triedZ)
        {
            return Lerp(GapMin, GapMax, TerrainFeatures.U01(seed, Key(triedZ), 1, MooseRules.SaltSchedule));
        }

        /// <summary>The rider is at riderZ. Coming onto a stretch of the high country, what was due before it is let go and its own first one rolled.</summary>
        public void Reach(int seed, float riderZ)
        {
            if (riderZ < NextZ || !WildlifeRange.TryGetStretch(riderZ, out double start, out _) || NextZ >= start) return;

            float from = (float)start;
            _keyZ = from + Lerp(0f, FirstInStretch, TerrainFeatures.U01(seed, Key(from), 0, MooseRules.SaltStretch));
            _tries = 0;
            NextZ = _keyZ;
        }

        public bool IsDue(float riderZ)
        {
            return riderZ >= NextZ && riderZ + AheadMin <= WildlifeRange.End(riderZ);
        }

        /// <summary>
        /// The spot for the moose tried now, with the rider at (riderX, riderZ) drifting drift metres across for each
        /// metre down. fogHidden is where the fog hides a new thing (MaxValue: no fog), for one that is due Far.
        /// </summary>
        public MooseSpot Spot(int seed, float riderX, float riderZ, float drift, float fogHidden)
        {
            MooseSpot spot = SpotAt(seed, Key(_keyZ), riderX, riderZ, drift);
            if (Far) spot.Z = ElkSchedule.PastFog(spot.Z, riderZ, fogHidden);
            return spot;
        }

        public static MooseSpot SpotAt(int seed, int key, float riderX, float riderZ, float drift)
        {
            var end = (float)WildlifeRange.End(riderZ);
            float ahead = Lerp(AheadMin, AheadMax, TerrainFeatures.U01(seed, key, 0, MooseRules.SaltPlace));
            ahead = Math.Min(ahead, Math.Max(AheadMin, end - riderZ));

            float side = TerrainFeatures.U01(seed, key, 0, MooseRules.SaltSide) < 0.5 ? -1f : 1f;
            float offset = Lerp(StandMin, StandMax, TerrainFeatures.U01(seed, key, 1, MooseRules.SaltSide));

            // Broadside, head to either end: from up the slope that is the shape everybody knows
            float way = TerrainFeatures.U01(seed, key, 1, MooseRules.SaltPlace) < 0.5 ? -90f : 90f;
            float jitter = (float)(TerrainFeatures.U01(seed, key, 2, MooseRules.SaltPlace) * 2.0 - 1.0) * FacingJitter;

            return new MooseSpot
            {
                X = riderX + drift * Math.Min(ahead, FollowLine) + side * offset,
                Z = Math.Min(riderZ + ahead, end),
                Yaw = ElkRules.Wrap180(way + jitter),
                Look = LookOf(TerrainFeatures.U01(seed, key, 0, MooseRules.SaltLook)),
                Key = key
            };
        }

        /// <summary>From a roll in [0, 1): the full palms, the young bull's, or the cow, who is nearly half of them.</summary>
        public static int LookOf(double roll)
        {
            return roll < 0.33 ? 0 : roll < 0.55 ? 1 : 2;
        }

        public void Place(int seed, float riderZ)
        {
            Placed++;
            _tries = 0;
            float gap = Gap(seed, _keyZ);
            _keyZ += gap;
            NextZ = Math.Max(NextZ, riderZ) + gap;
        }

        public void Miss()
        {
            _tries++;
            _keyZ += RetryStep;
            NextZ += RetryStep;
        }

        private static int Key(float z) => (int)Math.Floor(z);

        private static float Lerp(float from, float to, double roll) => from + (to - from) * (float)roll;
    }
}
