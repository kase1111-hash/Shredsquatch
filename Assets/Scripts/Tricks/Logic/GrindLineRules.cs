using System;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// The grind lines' rules (benches, ledges, scattered rails and lift cables): when a line's deck
    /// opens under the rider, what a metre of it pays and how much one grind may pay. Pure
    /// arithmetic, no engine.
    /// </summary>
    public static class GrindLineRules
    {
        /// <summary>Half the width (m) a line catches the rider over.</summary>
        public const float CaptureHalfWidth = 0.9f;
        /// <summary>The deck colliders' thickness (m).</summary>
        public const float DeckThickness = 0.25f;
        /// <summary>In the air the feet may be this far below the line and still land on it (m).</summary>
        public const float FromAirMargin = 0.05f;
        /// <summary>On the snow the line's low end may be this far above the feet (m).</summary>
        public const float StepUpHeight = 0.25f;
        /// <summary>The line's ends reach this far along beyond its points (m).</summary>
        public const float AlongMargin = 0.25f;
        /// <summary>Degrees off the line's axis it can be ridden onto (Constants.Box.LockMaxEntryAngle).</summary>
        public const float MaxEntryAngle = 50f;
        /// <summary>Scattered and town lines run within this many degrees of downhill.</summary>
        public const float MaxAxisFromFallLine = 75f;
        /// <summary>Seconds a dropped line stays closed.</summary>
        public const float DropTime = 0.6f;
        /// <summary>Seconds a dropped high line (a cable) stays closed.</summary>
        public const float HighDropTime = 1.5f;
        /// <summary>A dropped line may reopen once the feet are this far below it (m).</summary>
        public const float DropClearBelow = 0.5f;
        /// <summary>A rail's solid side stays away this long (s) after the rider comes off it...</summary>
        public const float SidesAwayTime = 0.6f;
        /// <summary>...and until they are this far (m) from its side: half the rider's width and some room.</summary>
        public const float SidesClear = 0.65f;
        /// <summary>A grind shorter than this (m) pays nothing.</summary>
        public const float MinSlideDistance = 1.5f;
        /// <summary>A grind that covers this share of the line earns the clear bonus...</summary>
        public const float ClearShare = 0.75f;
        /// <summary>...when it reaches this share of the way along.</summary>
        public const float ClearEnd = 0.9f;
        /// <summary>A lift cable's cap on one grind's points.</summary>
        public const int CableCap = 4000;
        /// <summary>A bench's cap on one grind's points.</summary>
        public const int BenchCap = 1000;
        /// <summary>A ledge's cap on one grind's points.</summary>
        public const int LedgeCap = 1500;
        /// <summary>How far round the rider GrindLineIndex looks (m).</summary>
        public const float QueryRadius = 24f;
        /// <summary>GrindLineIndex's cell size (m).</summary>
        public const float CellSize = 32f;
        /// <summary>
        /// A grind on a grouped line (GrindSurface.LineGroup) carries on when the rider is back on a
        /// line of the group within this many seconds of leaving it, or of the board meeting
        /// something again after a hop (a jump off the line).
        /// </summary>
        public const float ResnapTime = 0.25f;
        /// <summary>The longest hop (s) off a grouped line that may still land back on it and carry the grind on.</summary>
        public const float HopTime = 1.5f;

        /// <summary>A grouped line longer than this in all (m) is a long line: GrindBalance's slow lean, and a fall pays its metres.</summary>
        public const float LongLine = 40f;

        /// <summary>Whether a line is a long one: grouped (GrindSurface.LineGroup) and more than LongLine in all (GrindSurface.GroupLength).</summary>
        public static bool IsLong(int lineGroup, float groupLength)
        {
            return lineGroup != 0 && groupLength > LongLine;
        }

        /// <summary>Points a metre of grinding pays on this type: FallenPine 30, FenceRail 40, LogPile 35, MetalBarrier 45, CabinRidge 45, PipeRail 50, ChairliftCable 30, Bench 60, Ledge 45, Cable 30, else 40.</summary>
        public static float PointsPerMetre(RailType t)
        {
            switch (t)
            {
                case RailType.FallenPine: return 30f;
                case RailType.FenceRail: return 40f;
                case RailType.LogPile: return 35f;
                case RailType.MetalBarrier: return 45f;
                case RailType.CabinRidge: return 45f;
                case RailType.PipeRail: return 50f;
                case RailType.ChairliftCable: return 30f;
                case RailType.Bench: return 60f;
                case RailType.Ledge: return 45f;
                case RailType.Cable: return 30f;
                default: return 40f;
            }
        }

        /// <summary>Most points one grind pays: surfaceCap when over 0 (GrindSurface.PointsCap); else Bench 1000, Ledge 1500, Cable and ChairliftCable 4000; else 0 (no cap).</summary>
        public static int Cap(RailType t, int surfaceCap)
        {
            if (surfaceCap > 0) return surfaceCap;
            switch (t)
            {
                case RailType.Bench: return BenchCap;
                case RailType.Ledge: return LedgeCap;
                case RailType.Cable:
                case RailType.ChairliftCable: return CableCap;
                default: return 0;
            }
        }

        /// <summary>A heading off the line's axis folded to 0-90 degrees: riding it switch counts as along.</summary>
        public static float FoldHeading(float offAxisDeg)
        {
            float d = Math.Abs(offAxisDeg) % 360f;
            if (d > 180f) d = 360f - d;
            return d > 90f ? 180f - d : d;
        }

        /// <summary>
        /// Whether a line's deck should be open under the rider: always while riding it
        /// (grindingThis); never while locked onto another surface or just dropped off this one;
        /// otherwise within AlongMargin of its ends, CaptureHalfWidth of its axis and MaxEntryAngle
        /// of its heading (either way along), with the feet no lower than FromAirMargin under the
        /// line in the air (coming down onto it) or StepUpHeight on the snow (stepping onto its low end).
        /// </summary>
        public static bool Open(float along, float length, float lateral, float feetAboveLine, bool grounded,
            float headingOffAxisDeg, bool locked, bool grindingThis, bool dropped)
        {
            if (grindingThis) return true;
            if (locked || dropped) return false;
            if (along < -AlongMargin || along > length + AlongMargin) return false;
            if (Math.Abs(lateral) > CaptureHalfWidth) return false;
            if (FoldHeading(headingOffAxisDeg) > MaxEntryAngle) return false;
            float below = grounded ? StepUpHeight : FromAirMargin;
            return feetAboveLine >= -below;
        }

        /// <summary>Whether a dropped line may reopen: the feet clear below it by DropClearBelow, or DropTime (HighDropTime when high) has passed.</summary>
        public static bool DropOver(float feetAboveLine, float secondsSinceDrop, bool high)
        {
            return feetAboveLine < -DropClearBelow || secondsSinceDrop >= (high ? HighDropTime : DropTime);
        }

        /// <summary>
        /// Whether a rail's solid side should be away: while the rail or another of its group is open to the
        /// rider, ridden, or hopped off with the hop still held (inUse), for SidesAwayTime after they came off
        /// it, and once away until the rider is clear, or the box would close on them. along, length, lateral:
        /// where the rider is on the line; halfWidth: half the boxes' width; feetAboveLine: metres.
        /// </summary>
        public static bool SidesAway(bool awayNow, bool inUse, float secondsSinceDrop, float along, float length,
            float lateral, float halfWidth, float feetAboveLine)
        {
            if (inUse || secondsSinceDrop < SidesAwayTime) return true;
            if (!awayNow) return false;
            bool clear = Math.Abs(lateral) > halfWidth + SidesClear || along < -SidesClear || along > length + SidesClear
                || feetAboveLine > 0f;
            return !clear;
        }

        /// <summary>The grind's duration multiplier: 1, 1.33 after 2 s, 2 after 5 s.</summary>
        public static float DurationScale(float seconds)
        {
            if (seconds > 5f) return 2f;
            if (seconds > 2f) return 1.33f;
            return 1f;
        }

        /// <summary>Whether a grind from entryProgress to exitProgress (0-1 along) cleared the line: ClearShare of it covered and ClearEnd reached.</summary>
        public static bool Cleared(float entryProgress, float exitProgress)
        {
            return exitProgress >= ClearEnd && exitProgress - entryProgress >= ClearShare;
        }

        /// <summary>A rail at least this long (m) pays WholeLongBonus when it is ridden from end to end, and one at least this long WholeSuperBonus.</summary>
        public const float WholeLong = 78f, WholeSuper = 230f;
        /// <summary>What riding a whole long rail pays on top, and a whole 250 m one.</summary>
        public const int WholeLongBonus = 1000, WholeSuperBonus = 2500;

        // The grind began with at least this share of the rail still ahead: over the ramp and a little further in
        private const float WholeAhead = 0.8f;

        /// <summary>
        /// Whether a grind rode a whole long rail. ahead: metres of it, in plan, that lay ahead where the
        /// grind began; length: its whole length (GrindSurface.GroupLength); exitProgress: how far along its
        /// last piece the rider left it.
        /// </summary>
        public static bool WholeRail(float ahead, float length, float exitProgress)
        {
            return length >= WholeLong && ahead >= WholeAhead * length && exitProgress >= ClearEnd;
        }

        /// <summary>The bonus for the whole of a rail this long; 0 for a short one.</summary>
        public static int WholeRailBonus(float length)
        {
            return length >= WholeSuper ? WholeSuperBonus : length >= WholeLong ? WholeLongBonus : 0;
        }

        /// <summary>Box-like types balance at the boxes' sensitivity: FunBox, FlatBox, DownBox, Bench, Ledge.</summary>
        public static bool BoxLike(RailType t)
        {
            return t == RailType.FunBox || t == RailType.FlatBox || t == RailType.DownBox
                || t == RailType.Bench || t == RailType.Ledge;
        }

        /// <summary>The line's height at a along, from its points' along (rising) and y, held at the end heights beyond the ends.</summary>
        public static float HeightAt(float[] along, float[] y, float a)
        {
            int n = along.Length;
            if (n == 0) return 0f;
            if (a <= along[0]) return y[0];
            for (int i = 1; i < n; i++)
            {
                if (a <= along[i])
                {
                    float span = along[i] - along[i - 1];
                    float t = span > 1e-6f ? (a - along[i - 1]) / span : 1f;
                    return y[i - 1] + (y[i] - y[i - 1]) * t;
                }
            }
            return y[n - 1];
        }

        /// <summary>GrindLineIndex's cell key of a world x, z: ((long)floor(x / CellSize) &lt;&lt; 32) ^ (uint)floor(z / CellSize).</summary>
        public static long CellOf(float x, float z)
        {
            long cx = (long)Math.Floor(x / CellSize);
            long cz = (long)Math.Floor(z / CellSize);
            return (cx << 32) ^ (uint)cz;
        }
    }
}
