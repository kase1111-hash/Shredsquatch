using System;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The numbers of the owls: a brown one on a bough, or a snow owl on a stump, a log, a
    /// boulder or a mound of snow, about one every 700 m. It turns its head after the rider,
    /// blinks, and glides away low without a sound when they come close. It touches nothing, pays
    /// nothing and costs nothing, on every difficulty alike. Engine-free; metres, seconds, radians.
    /// </summary>
    public static class OwlRules
    {
        #region How many and where

        /// <summary>The first owl is placed when the rider is this far down.</summary>
        public const float FirstMinZ = 520f;
        public const float FirstMaxZ = 800f;

        /// <summary>From one owl to the next.</summary>
        public const float GapMin = 550f;
        public const float GapMax = 850f;

        /// <summary>On a stretch further down the course the first owl comes this far into it.</summary>
        public const float StretchMin = 30f;
        public const float StretchMax = 160f;

        /// <summary>Slower than this the rider is not on the way anywhere: nothing is placed.</summary>
        public const float PlaceMinSpeed = 5f;

        /// <summary>Seats are looked for this far ahead of the rider, and this far off the line of travel.</summary>
        public const float AheadMin = 75f;
        public const float AheadMax = 160f;
        public const float SideMin = 5f;
        public const float SideMax = 28f;

        /// <summary>The middle of the circle seats are looked for in, ahead of the rider, and its radius.</summary>
        public const float ProbeAhead = 118f;
        public const float ProbeRadius = 42f;

        /// <summary>An owl is only put where the camera cannot see it, or at least this far from it: a few dots on the screen.</summary>
        public const float QuietDistance = 85f;

        /// <summary>Tried again this much further down, and let go after so many tries. From the third the other kind of owl will do.</summary>
        public const float RetryStep = 30f;
        public const int MaxTries = 9;
        public const int EitherKindFrom = 2;

        /// <summary>From this try on a snow owl brings its own mound of snow, where there is nothing to sit on.</summary>
        public const int MoundFrom = 1;

        /// <summary>The rider is this far past an owl that was due (moved there, not ridden): it is let go.</summary>
        public const float MissedBy = 300f;

        /// <summary>The boulder field's owls keep to its own stones: this far into it, to here.</summary>
        public const double BouldersFrom = 70;
        public const double BouldersTo = 885;

        /// <summary>
        /// May an owl of this kind be at course z? Where the other animals are; and a snow owl also
        /// on the stones of the boulder field, which is ridden at night.
        /// </summary>
        public static bool Contains(double z, OwlKind kind)
        {
            if (WildlifeRange.Contains(z)) return true;
            return kind == OwlKind.Snow && InBoulders(z);
        }

        /// <summary>On the boulder field's stones, of any lap.</summary>
        public static bool InBoulders(double z)
        {
            if (z < CourseMap.HighCountryZ) return false;
            CourseSpan span = CourseMap.SpanAt(z);
            return span.Section == CourseSection.Boulders && z - span.Start >= BouldersFrom && z - span.Start <= BouldersTo;
        }

        /// <summary>Dusk or night at course z: the brown owls are awake and call more often.</summary>
        public static bool IsDark(double z)
        {
            TimeOfDay phase = DayCycle.PhaseAt((float)(z / 1000.0));
            return phase == TimeOfDay.Dusk || phase == TimeOfDay.Night;
        }

        #endregion

        #region Seats

        /// <summary>The most trees or stones looked at when one owl is placed.</summary>
        public const int MostSeats = 160;

        /// <summary>A stump, a log or a stone is a seat when its top is this high over the snow...</summary>
        public const float SeatMinTop = 0.28f;
        public const float SeatMaxTop = 2.4f;

        /// <summary>...it is at least this wide (half of it), and nowhere wider than a big boulder.</summary>
        public const float SeatMinHalf = 0.16f;
        public const float SeatMaxHalf = 3.4f;

        /// <summary>A bare stump's or log's cap of snow stands this much over the box that makes it solid.</summary>
        public const float SnowCap = 0.05f;

        /// <summary>Is a solid thing this wide (half sizes), its top this high over the snow, a snow owl's seat?</summary>
        public static bool IsSeat(float halfX, float halfZ, float top)
        {
            if (!(top >= SeatMinTop) || !(top <= SeatMaxTop)) return false;
            return Math.Min(halfX, halfZ) >= SeatMinHalf && Math.Max(halfX, halfZ) <= SeatMaxHalf;
        }

        /// <summary>
        /// How good a seat is, more is better, below 0 not at all: the rider goes by at (ahead,
        /// side) of it, and it is seen best a little off the line and high up. roll (0..1) keeps two runs' seats apart.
        /// </summary>
        public static float SeatScore(float ahead, float side, float height, float roll)
        {
            side = Math.Abs(side);
            if (ahead < AheadMin || ahead > AheadMax || side < SideMin || side > SideMax) return -1f;
            float near = 1f - (side - SideMin) / (SideMax - SideMin);
            return 0.2f + near + 0.12f * Math.Min(height, 4f) + 0.5f * roll;
        }

        /// <summary>The mound a snow owl sits on where there is nothing else: how high, the room it needs, and how far off the rider's line it lies.</summary>
        public const float MoundHeight = 0.52f;
        public const float MoundClear = 1.6f;
        public const float MoundSideMin = 9f;
        public const float MoundSideMax = 20f;
        public const float MinGroundUp = 0.8f;

        #endregion

        #region Watching

        /// <summary>It turns its head after a rider this close.</summary>
        public const float WatchRange = 65f;

        /// <summary>Its neck goes this far round; beyond it the whole owl shuffles about.</summary>
        public const float NeckMost = 2.35f;

        /// <summary>From one quick turn of the head to the next, watching the rider, and looking about.</summary>
        public const float WatchStep = 0.32f;
        public const float LookMin = 1.6f;
        public const float LookMax = 4.5f;

        /// <summary>How fast the head turns, radians a second.</summary>
        public const float HeadSpeed = 11f;
        public const float ShuffleSpeed = 5f;

        public const float BlinkSeconds = 0.17f;
        public const float BlinkMin = 1.4f;
        public const float BlinkMax = 4.5f;

        /// <summary>A brown owl calls when the rider is between these, this long after they came near, and then every so often.</summary>
        public const float HootNear = 18f;
        public const float HootFar = 120f;
        public const float FirstHootMin = 0.4f;
        public const float FirstHootMax = 2.5f;
        public const float DarkHootMin = 6f;
        public const float DarkHootMax = 11f;
        public const float DayHootMin = 13f;
        public const float DayHootMax = 24f;

        /// <summary>By day only so many of them call at all.</summary>
        public const float DayHootShare = 0.5f;

        #endregion

        #region What makes it go

        /// <summary>The rider this close, or about to pass this close within this many seconds.</summary>
        public const float FlushRange = 15f;
        public const float PassRange = 16f;
        public const float PassSeconds = 1.1f;

        /// <summary>A throw that lands this close, and the Sasquatch.</summary>
        public const float NearMiss = 6f;
        public const float SasquatchRange = 25f;

        /// <summary>The rider is this far past it and nobody looks: it is put away.</summary>
        public const float BehindMargin = 12f;

        public static bool RiderFlushes(float dx, float dz, float vx, float vz)
        {
            if (dx * dx + dz * dz <= FlushRange * FlushRange) return true;
            return BirdRules.PassDistance(dx, dz, vx, vz, PassSeconds) <= PassRange;
        }

        /// <summary>Would a rider going on as they are see it off in a moment? No owl is put there.</summary>
        public static bool CanPerch(float dx, float dz, float vx, float vz)
        {
            float range = FlushRange + 10f;
            if (dx * dx + dz * dz <= range * range) return false;
            return BirdRules.PassDistance(dx, dz, vx, vz, PassSeconds + 1f) > PassRange;
        }

        #endregion

        #region Flying

        /// <summary>From making up its mind to letting go of its seat, and to its wings being wide open.</summary>
        public const float OpenSeconds = 0.18f;
        public const float SpreadSeconds = 0.42f;

        /// <summary>Its pace letting go and gliding.</summary>
        public const float StartSpeed = 4f;
        public const float TopSpeed = 12.5f;
        public const float Accel = 9f;

        /// <summary>It drops to this far over the snow and stays there, then rises a little as it goes.</summary>
        public const float LowHeight = 1.7f;
        public const float LaterHeight = 4f;
        public const float LaterAfter = 4f;
        public const float SinkMost = 5.5f;
        public const float ClimbMost = 4.5f;

        /// <summary>Slow beats: this many a second, a few together, and then a glide.</summary>
        public const float BeatRate = 2.2f;
        public const float BeatAngle = 0.72f;
        public const float GlideAngle = 0.13f;
        public const float FirstBeats = 1.5f;
        public const float GlideSeconds = 1.25f;
        public const float BeatSeconds = 0.8f;

        /// <summary>It turns this hard out of the way of a tree, and looks this far ahead for one.</summary>
        public const float TurnRate = 1.7f;
        public const float LookAhead = 13f;

        /// <summary>Gone this long after it left, or sooner once it is this far from the camera or out of sight.</summary>
        public const float FlightSeconds = 9f;
        public const float MinFlightSeconds = 1.8f;
        public const float LeaveDistance = 95f;

        /// <summary>The way it means to go, off the rider's own way and to its side of it; the next ones if a tree is in the way.</summary>
        public static readonly float[] LeaveAngles = { 0.6f, 0.95f, 0.3f, 1.35f, 0f, 1.8f };
        public const float LeaveClear = 26f;

        #endregion

        // Hash salts (TerrainFeatures.Hash/U01, last argument): 755-759 are the owls'
        public const int SaltOwlSchedule = 755;
        public const int SaltOwlStretch = 756;
        public const int SaltOwlKind = 757;
        public const int SaltOwlSeat = 758;
        public const int SaltOwlChance = 759;
    }
}
