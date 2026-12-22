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
    /// 900-1600 m after each herd is placed, each 140-260 m ahead of the rider (further out when
    /// the fog would show it there: PastFog) and 20-60 m to one side of its line, facing that
    /// line. When a spot will not do (trees, a run, in sight), the next try is 50 m further on,
    /// with fresh rolls.
    /// </summary>
    public sealed class ElkSchedule
    {
        public const float FirstMin = 700f;
        public const float FirstMax = 1100f;
        public const float GapMin = 900f;
        public const float GapMax = 1600f;

        /// <summary>A high-country stretch's first herd is due at most this far into it.</summary>
        public const float FirstInStretch = 600f;
        public const float RetryStep = 50f;
        public const float AheadMin = 140f;
        public const float AheadMax = 260f;
        public const float SideMin = 20f;
        public const float SideMax = 60f;

        /// <summary>A herd faces the rider's line, give or take this many degrees.</summary>
        public const float FacingJitter = 30f;

        /// <summary>
        /// A herd moved out of the fog stands this far past the fog line: room for its elk around
        /// its middle and for the chase camera sitting behind the rider.
        /// </summary>
        public const float FogMargin = 20f;

        /// <summary>
        /// The fog line is taken as no further off than this, so a herd is never moved more than
        /// FogReach + FogMargin ahead (well inside WildlifeRules.DespawnDistance and the loaded snow).
        /// </summary>
        public const float FogReach = 300f;

        // Where the next herd is due by the schedule alone: the first herd's z plus every gap and
        // retry since. Its rolls are keyed by this, never by where the rider happened to be on the
        // frame a herd was placed, so a seed gives the same herds whatever the speed or frame rate
        private float _keyZ;

        /// <summary>The rider's z at which the next herd is tried.</summary>
        public float NextZ { get; private set; }

        /// <summary>Herds placed so far this run.</summary>
        public int Placed { get; private set; }

        /// <summary>A run starts: the first herd's distance from the seed.</summary>
        public void Reset(int seed)
        {
            NextZ = FirstZ(seed);
            _keyZ = NextZ;
            Placed = 0;
        }

        /// <summary>How far down the rider is when the first herd is tried.</summary>
        public static float FirstZ(int seed)
        {
            return Lerp(FirstMin, FirstMax, TerrainFeatures.U01(seed, 0, 0, WildlifeRules.SaltElkSchedule));
        }

        /// <summary>How much further down the next herd is tried after the one due at triedZ (by the schedule) was placed.</summary>
        public static float Gap(int seed, float triedZ)
        {
            return Lerp(GapMin, GapMax, TerrainFeatures.U01(seed, Key(triedZ), 1, WildlifeRules.SaltElkSchedule));
        }

        /// <summary>
        /// The rider is at riderZ. On coming onto a stretch of the high country the herds that were
        /// due before it are let go and its first is rolled afresh, FirstInStretch into it at most.
        /// </summary>
        public void Reach(int seed, float riderZ)
        {
            if (riderZ < NextZ || !WildlifeRange.TryGetStretch(riderZ, out double start, out _) || NextZ >= start) return;

            float from = (float)start;
            _keyZ = from + Lerp(0f, FirstInStretch, TerrainFeatures.U01(seed, Key(from), 0, WildlifeRules.SaltElkStretch));
            NextZ = _keyZ;
        }

        /// <summary>The rider has come far enough for the next herd, and there is still room for one before the end of its snow.</summary>
        public bool IsDue(float riderZ)
        {
            return riderZ >= NextZ && riderZ + AheadMin <= WildlifeRange.End(riderZ);
        }

        /// <summary>The spot for the herd tried now, with the rider at (riderX, riderZ).</summary>
        public ElkSpot Spot(int seed, float riderX, float riderZ)
        {
            return SpotAt(seed, Key(_keyZ), riderX, riderZ);
        }

        /// <summary>The spot for the herd tried at key (the scheduled z in whole metres) with the rider at (riderX, riderZ).</summary>
        public static ElkSpot SpotAt(int seed, int key, float riderX, float riderZ)
        {
            var end = (float)WildlifeRange.End(riderZ);
            float ahead = Lerp(AheadMin, AheadMax, TerrainFeatures.U01(seed, key, 0, WildlifeRules.SaltElkPlace));
            ahead = Math.Min(ahead, Math.Max(AheadMin, end - riderZ));

            float side = TerrainFeatures.U01(seed, key, 0, WildlifeRules.SaltElkSide) < 0.5 ? -1f : 1f;
            float offset = Lerp(SideMin, SideMax, TerrainFeatures.U01(seed, key, 1, WildlifeRules.SaltElkSide));

            // Facing the rider's line, so it sees them side on as it comes down and they see it go by
            double turn = TerrainFeatures.U01(seed, key, 1, WildlifeRules.SaltElkPlace) * 2.0 - 1.0;
            float yaw = (side > 0f ? -90f : 90f) + (float)turn * FacingJitter;

            return new ElkSpot
            {
                X = riderX + side * offset,
                Z = Math.Min(riderZ + ahead, end),
                Count = ElkRules.HerdSize(TerrainFeatures.U01(seed, key, 0, WildlifeRules.SaltElkHerd)),
                Yaw = ElkRules.Wrap180(yaw),
                Key = key
            };
        }

        /// <summary>The herd tried now was placed, with the rider at riderZ: the next one is a gap further on.</summary>
        public void Place(int seed, float riderZ)
        {
            Placed++;

            // Due a gap past where the rider really is, but rolled from where the schedule says
            float gap = Gap(seed, _keyZ);
            _keyZ += gap;
            NextZ = Math.Max(NextZ, riderZ) + gap;
        }

        /// <summary>No room for the herd tried now: try again a little further on.</summary>
        public void Miss()
        {
            _keyZ += RetryStep;
            NextZ += RetryStep;
        }

        /// <summary>
        /// Where the middle of a herd rolled at spotZ stands, with the rider at riderZ and the fog
        /// hiding a new thing fogHidden metres along the view (MaxValue: no fog): where it was
        /// rolled when that is past the fog, else FogMargin past the fog line (taken as no further
        /// than FogReach), so nobody sees it appear; never past the end of the animals' snow there.
        /// </summary>
        public static float PastFog(float spotZ, float riderZ, float fogHidden)
        {
            float fog = float.IsNaN(fogHidden) ? FogReach : Math.Min(fogHidden, FogReach);
            float clear = riderZ + fog + FogMargin;
            return spotZ >= clear ? spotZ : Math.Min(clear, (float)WildlifeRange.End(riderZ));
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
