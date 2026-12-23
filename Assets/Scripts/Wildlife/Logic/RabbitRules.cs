using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The numbers of the rabbits: grey decoys that sit beside the rider's line, dash out in
    /// front of the board, zigzag there for about three seconds at the rider's own pace, then
    /// shoot off to one side and dive into the snow. They touch nothing, pay nothing and cost
    /// nothing. Engine-free; metres, seconds and radians.
    /// </summary>
    public static class RabbitRules
    {
        #region How many and where

        /// <summary>At most this many out at once on their own, and in one meeting.</summary>
        public const int MaxAlive = 3;

        /// <summary>The first meeting comes when the rider is this far down.</summary>
        public const float FirstMinZ = 650f;
        public const float FirstMaxZ = 900f;

        /// <summary>From one meeting to the next.</summary>
        public const float GapMin = 600f;
        public const float GapMax = 1000f;

        /// <summary>On a stretch of the high country the first meeting comes this far into it.</summary>
        public const float StretchMin = 80f;
        public const float StretchMax = 250f;

        /// <summary>No two meetings are closer than this in time, and none comes this soon after the rider was down.</summary>
        public const float RestSeconds = 20f;
        public const float AfterFallSeconds = 10f;

        /// <summary>Slower than this the rider is not on the way anywhere: nothing is placed.</summary>
        public const float PlaceMinSpeed = 5f;

        /// <summary>Placed this far ahead of the rider, and this far off the line of travel.</summary>
        public const float AheadMin = 110f;
        public const float AheadMax = 170f;
        public const float SideMin = 4f;
        public const float SideMax = 12f;

        /// <summary>Spots tried at a time, how much further down it is tried again, and how often before the meeting is let go.</summary>
        public const int PlaceAttempts = 3;
        public const float RetryStep = 50f;
        public const int MaxTries = 6;

        /// <summary>The rider is this far past a meeting that was due (moved there, not ridden): it is let go.</summary>
        public const float MissedBy = 300f;

        /// <summary>The snow a meeting needs below it, free of everything that reserves ground, looked at every so often.</summary>
        public const float RunOut = 90f;
        public const float RunOutStep = 15f;

        public const float MinGroundUp = 0.8f;
        public const float ClearRadius = 1f;

        /// <summary>Other animals this close already have the rider's eye.</summary>
        public const float OthersApart = 40f;

        /// <summary>No meeting starts with the Sasquatch this close.</summary>
        public const float SasquatchApart = 150f;

        /// <summary>One rabbit in this share of the meetings, two in the next, three in the rest.</summary>
        public const float AloneChance = 0.55f;
        public const float PairChance = 0.3f;

        /// <summary>How far apart the rabbits of a group sit.</summary>
        public const float GroupMinGap = 0.8f;
        public const float GroupMaxGap = 1.6f;

        /// <summary>Each rabbit of a group goes this long after the one before it.</summary>
        public const float FollowMin = 0.15f;
        public const float FollowMax = 0.35f;

        #endregion

        #region Seeing the rider

        /// <summary>It hears the board from this many times the distance it goes at, and no further than AlertMost.</summary>
        public const float AlertTimes = 1.6f;
        public const float AlertMost = 70f;

        /// <summary>From making up its mind to its first bound.</summary>
        public const float ReactSeconds = 0.12f;

        /// <summary>A rider passing further to the side than this is let go by.</summary>
        public const float SideReach = 32f;

        /// <summary>Slower than this there is nothing to run ahead of: it waits until CreepRange, then goes aside.</summary>
        public const float CreepSpeed = 3f;
        public const float CreepRange = 6f;

        #endregion

        #region Running ahead

        /// <summary>How hard it takes off, and how hard it turns away (m/s each second).</summary>
        public const float LeadAccel = 45f;
        public const float BoltAccel = 70f;

        public const float TopSpeed = 58f;

        /// <summary>How long the rider's line is smoothed over: it answers a carve, not a wobble.</summary>
        public const float LineSeconds = 0.35f;

        /// <summary>It runs about this far to one side of the rider's line, so the chase view's rider never hides it...</summary>
        public const float Lane = 1.6f;

        /// <summary>...swinging this far either way, a new way every so often.</summary>
        public const float ZigZag = 1.8f;
        public const float ZigMin = 0.45f;
        public const float ZigMax = 0.8f;

        /// <summary>The next rabbit of a group runs this much further ahead.</summary>
        public const float FollowGap = 2.4f;

        /// <summary>How long it runs ahead (rolled), and how far a group's rabbits differ. Short: a sled in tow, where nobody should swerve.</summary>
        public const float LeadMin = 2.6f;
        public const float LeadMax = 4.2f;
        public const float ShortLeadMin = 2f;
        public const float ShortLeadMax = 3f;
        public const float LeadJitter = 0.4f;

        /// <summary>Counting coming in from the side and waiting for the rider, it is off again by then.</summary>
        public const float LeadMost = 6f;

        /// <summary>One hop in this many, running ahead, is a binky: a twist in the air for joy.</summary>
        public const float BinkyChance = 1f / 6f;

        #endregion

        #region What sends it off early

        public const float TooClose = 5f;
        public const float TurnedAwayDegrees = 60f;
        public const float StoppedSeconds = 0.5f;
        public const float AirSeconds = 1.2f;
        public const float SasquatchRange = 14f;
        public const float NearMiss = 4f;

        /// <summary>Two things in the way within this long: it has run out of ways round.</summary>
        public const float DodgeSeconds = 0.5f;
        public const float DodgeWidth = 4f;

        #endregion

        #region Shooting off, and going

        /// <summary>Within this of the rider's line it goes the way the rider is turning away from; further off, the side it is on.</summary>
        public const float NearLine = 1.5f;

        /// <summary>It keeps drawing ahead until it is this far aside, and only then falls back.</summary>
        public const float ClearAside = 5f;

        /// <summary>Nobody sees it any more after this long: gone. It dives at BoltSeconds, while it is still in the view.</summary>
        public const float BoltUnseenSeconds = 0.8f;
        public const float BoltSeconds = 1.1f;
        public const float BoltFar = 45f;

        /// <summary>The last hop: up, over and nose first into the snow.</summary>
        public const float DiveSeconds = 0.36f;
        public const float DiveSpeed = 12f;

        /// <summary>The hole it leaves.</summary>
        public const float HoleLength = 0.55f;
        public const float HoleWidth = 0.48f;

        /// <summary>Prints and the hole last this long.</summary>
        public const float TrackLife = 40f;

        #endregion

        // Hash salts (TerrainFeatures.Hash/U01, last argument): 500-509 are the rabbits' (506 on are spare)
        public const int SaltRabbitSchedule = 500;
        public const int SaltRabbitPlace = 501;
        public const int SaltRabbitSide = 502;
        public const int SaltRabbitGroup = 503;
        public const int SaltRabbitChance = 504;
        public const int SaltRabbitStretch = 505;

        /// <summary>How far ahead of a rider at speed (m/s) it runs.</summary>
        public static float Gap(float speed)
        {
            return Math.Clamp(7.5f + 0.2f * Known(speed), 8.5f, 14f);
        }

        /// <summary>
        /// How far ahead of a rider at speed (m/s) it takes off: the gap it wants, plus what the
        /// rider closes while it reacts and gets up to speed (v squared over twice its
        /// take-off). Any later and the board would run over it.
        /// </summary>
        public static float Trigger(float speed)
        {
            float v = Known(speed);
            return Math.Clamp(Gap(v) + ReactSeconds * v + v * v / (2f * LeadAccel) + 2f, 14f, 60f);
        }

        /// <summary>How far ahead of a rider at speed (m/s) it sits up.</summary>
        public static float AlertAt(float speed)
        {
            return Math.Min(AlertTimes * Trigger(speed), AlertMost);
        }

        /// <summary>Hops a second at this speed (m/s): quicker, and much longer, as it speeds up.</summary>
        public static float HopRate(float speed)
        {
            return Math.Clamp(2.2f + 0.11f * Known(speed), 2.5f, 5.5f);
        }

        /// <summary>How high a hop at this speed (m/s) clears the snow.</summary>
        public static float HopHeight(float speed)
        {
            return Math.Min(0.7f, 0.26f + 0.014f * Known(speed));
        }

        /// <summary>A throw that landed this far away (dx, dy, dz) scares it.</summary>
        public static bool IsNearMiss(float dx, float dy, float dz)
        {
            return dx * dx + dy * dy + dz * dz <= NearMiss * NearMiss;
        }

        /// <summary>How far ahead it looks for things in its way at this speed.</summary>
        public static float LookAhead(float speed)
        {
            return Math.Clamp(0.35f * Known(speed), 4f, 14f);
        }

        /// <summary>How far ahead of itself the snow must stay free for it to keep running there.</summary>
        public static float SnowAhead(float speed)
        {
            return Math.Clamp(0.9f * Known(speed), 15f, 40f);
        }

        // A speed that is no number is no speed
        private static float Known(float speed)
        {
            return speed > 0f ? Math.Min(speed, 100f) : 0f;
        }
    }
}
