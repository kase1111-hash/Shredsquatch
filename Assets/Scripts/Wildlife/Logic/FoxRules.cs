using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The snow foxes' numbers, and their rules as plain numbers: when a fox sees the rider, how it
    /// hides and when it breaks cover, how fast and which way it runs, and where one may be placed.
    /// Distances are metres across the snow, times are seconds, speeds metres a second, headings
    /// radians about +Y from +Z (0 straight downhill, + toward +X).
    /// </summary>
    public static class FoxRules
    {
        #region Seeing, hiding and breaking cover

        /// <summary>The rider this close (across the snow): the fox stops, faces the rider, ears up, and then hides.</summary>
        public const float AlertRange = 55f;

        /// <summary>The rider this close: the fox breaks cover (or runs before it could hide).</summary>
        public const float BoltRange = 6.5f;

        /// <summary>A rider creeping up (slower than CreepSpeed) gets this close before the fox breaks cover.</summary>
        public const float CreepBoltRange = 5f;

        /// <summary>Below this the rider is barely moving: creeping up on a fox.</summary>
        public const float CreepSpeed = 2f;

        /// <summary>A throw that lands this close to a fox makes it bolt.</summary>
        public const float NearMissRange = 4f;

        /// <summary>The Sasquatch stomping this close makes a fox bolt.</summary>
        public const float SasquatchBoltRange = 12f;

        /// <summary>How long it stands and stares at the rider before it lies down (rolled per fox).</summary>
        public const float AlertMinSeconds = 0.3f;
        public const float AlertMaxSeconds = 0.5f;

        /// <summary>How long lying down and curling up takes (rolled per fox).</summary>
        public const float HideMinSeconds = 1f;
        public const float HideMaxSeconds = 1.5f;

        /// <summary>The coat takes on the snow over this long, finishing as the fox settles.</summary>
        public const float CamouflageInSeconds = 1f;

        /// <summary>... and gets its own colour back this fast when it breaks cover.</summary>
        public const float CamouflageOutSeconds = 0.2f;

        /// <summary>Springing up out of the curl takes this long.</summary>
        public const float RiseSeconds = 0.2f;

        /// <summary>A curled fox lies this far down in the snow, like a drift, so it neither floats nor shows an edge.</summary>
        public const float SinkDepth = 0.06f;

        /// <summary>A fox that breaks cover with its coat at least this far into the snow's colour was found hiding.</summary>
        public const float BlendedIn = 0.5f;

        #endregion

        #region Idling and running

        /// <summary>A wandering fox stands sniffing for a while, then trots a little way, then stands again.</summary>
        public const float StandMinSeconds = 2f;
        public const float StandMaxSeconds = 5f;
        public const float TrotMinSeconds = 1.5f;
        public const float TrotMaxSeconds = 3.5f;

        /// <summary>A slow trot across the slope, nose down.</summary>
        public const float TrotSpeed = 1.4f;

        /// <summary>A running fox's top speed (rolled per fox).</summary>
        public const float RunMinSpeed = 11f;
        public const float RunMaxSpeed = 14f;

        /// <summary>How hard it pushes off when it bolts, m/s^2.</summary>
        public const float RunAccel = 30f;

        /// <summary>Each leg of the zig-zag cuts this far either side of the way it is fleeing.</summary>
        public const float ZigZagAngle = 0.45f;

        /// <summary>How long each leg of the zig-zag lasts (rolled per leg).</summary>
        public const float ZigZagMinSeconds = 0.35f;
        public const float ZigZagMaxSeconds = 0.6f;

        /// <summary>
        /// How hard a running fox veers off the rider's line, against running straight away from
        /// it: it gets out of the rider's way instead of being run down.
        /// </summary>
        public const float SideStep = 1.2f;

        /// <summary>A running fox runs at least this long before it may leave (out of sight).</summary>
        public const float MinRunSeconds = 1.5f;

        #endregion

        #region Placing

        /// <summary>The first fox of a run comes when the rider has come this far down (rolled per seed).</summary>
        public const float FirstMinZ = 1200f;
        public const float FirstMaxZ = 1800f;

        /// <summary>... and the next one this much further down each time (rolled per fox).</summary>
        public const float GapMin = 700f;
        public const float GapMax = 1300f;

        /// <summary>One fox in five has a partner close by.</summary>
        public const double PairChance = 0.2;

        /// <summary>The partner lies this far from the first one.</summary>
        public const float PairMinGap = 2f;
        public const float PairMaxGap = 4f;

        /// <summary>No more foxes than this are placed on the slope at once (scripted ones count).</summary>
        public const int MaxAlive = 2;

        /// <summary>A fox is placed this far ahead of the rider ...</summary>
        public const float AheadMin = 90f;
        public const float AheadMax = 160f;

        /// <summary>... and this far to one side of the rider's line (groomed runs are fine: a fox on the run is fun to spot).</summary>
        public const float SideMin = 8f;
        public const float SideMax = 28f;

        /// <summary>Spots tried each time a fox is due; when none will do, it is tried again RetryStep further down.</summary>
        public const int PlaceAttempts = 3;
        public const float RetryStep = 50f;

        /// <summary>A fox the rider has left this far behind (a teleport) is not placed late: the schedule moves on.</summary>
        public const float MissedBy = 300f;

        /// <summary>No tree, rock or park piece this close to a new fox.</summary>
        public const float ClearRadius = 1.2f;

        /// <summary>Snow steeper than this (the up component of its normal; 0.85 is a grade of about 0.6) is no place to lie.</summary>
        public const float MinGroundUp = 0.85f;

        /// <summary>A new fox this far ahead may be placed in view (it is a speck); a nearer one only out of sight.</summary>
        public const float UnseenAhead = 120f;

        /// <summary>No fox is placed this close to the end of its stretch of snow, and a running fox turns across the slope there.</summary>
        public const float EndMargin = 100f;

        /// <summary>Where that is on the mountain.</summary>
        public const float LastZ = WildlifeRules.LimitZ - EndMargin;

        #endregion

        /// <summary>How close the rider gets before a fox breaks cover: closer when the rider creeps up.</summary>
        public static float BoltRangeFor(float riderSpeed)
        {
            return riderSpeed < CreepSpeed ? CreepBoltRange : BoltRange;
        }

        /// <summary>A throw landed (dx, dy, dz) from a fox: near enough to make it run.</summary>
        public static bool IsNearMiss(float dx, float dy, float dz)
        {
            return dx * dx + dy * dy + dz * dz <= NearMissRange * NearMissRange;
        }

        /// <summary>A fox may be placed this far down the course: on one of the animals' stretches, short of its end.</summary>
        public static bool MayPlaceAt(double z)
        {
            return WildlifeRange.Contains(z) && !NearTheEnd(z);
        }

        /// <summary>The fox's snow is about to end.</summary>
        public static bool NearTheEnd(double z)
        {
            return WildlifeRange.SnowLeft(z) < EndMargin;
        }

        /// <summary>
        /// Which way a fox at (foxX, foxZ) runs from a threat at (threatX, threatZ) that moves at
        /// (threatVx, threatVz): away from it, and off to the side of its line when it is moving,
        /// so a rider coming down does not simply run the fox down. Never toward the threat.
        /// </summary>
        public static float FleeHeading(float foxX, float foxZ, float threatX, float threatZ, float threatVx, float threatVz)
        {
            float awayX = foxX - threatX;
            float awayZ = foxZ - threatZ;
            float away = MathF.Sqrt(awayX * awayX + awayZ * awayZ);
            if (away < 0.01f)
            {
                // Right on top of it: run across the slope
                awayX = 1f;
                awayZ = 0f;
            }
            else
            {
                awayX /= away;
                awayZ /= away;
            }

            float speed = MathF.Sqrt(threatVx * threatVx + threatVz * threatVz);
            if (speed > CreepSpeed)
            {
                // The right of the threat's line, flipped to the side the fox is on
                float rightX = threatVz / speed;
                float rightZ = -threatVx / speed;
                float side = awayX * rightX + awayZ * rightZ >= 0f ? 1f : -1f;
                awayX += rightX * side * SideStep;
                awayZ += rightZ * side * SideStep;
            }

            return MathF.Atan2(awayX, awayZ);
        }

        /// <summary>The cut of zig-zag leg number leg: alternately one side and the other of the way it flees.</summary>
        public static float ZigZag(int leg)
        {
            return (leg & 1) == 0 ? ZigZagAngle : -ZigZagAngle;
        }

        /// <summary>The shortest turn from one heading to another, radians in (-pi, pi].</summary>
        public static float DeltaAngle(float from, float to)
        {
            float delta = (to - from) % (2f * MathF.PI);
            if (delta > MathF.PI) delta -= 2f * MathF.PI;
            else if (delta <= -MathF.PI) delta += 2f * MathF.PI;
            return delta;
        }
    }
}
