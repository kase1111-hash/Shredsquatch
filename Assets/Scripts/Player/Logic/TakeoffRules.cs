using System;

namespace Shredsquatch.Player
{
    /// <summary>How a launch was timed against a kicker's lip (JumpController.LastTakeoff).</summary>
    public enum TakeoffGrade
    {
        /// <summary>Not a kicker takeoff (a plain jump, a drop, a cliff, a halfpipe, a box).</summary>
        None,
        /// <summary>Released on the deck before the takeoff zone: pops at once with EarlyShare of the ramp's bonus.</summary>
        Early,
        /// <summary>Released in the takeoff zone (the last Window seconds before the lip): pops at the lip with the full bonus.</summary>
        Zone,
        /// <summary>Released in the last PerfectWindow seconds: the full bonus, HeightScale more height and PerfectPopPoints.</summary>
        Perfect
    }

    /// <summary>
    /// The kicker takeoff's timing rules: the zone before the lip the player wants to jump in, the
    /// perfect window at its end, and what each grade pays. Pure arithmetic, no engine.
    /// </summary>
    public static class TakeoffRules
    {
        /// <summary>The takeoff zone: this many seconds or less to the lip (s).</summary>
        public const float Window = 0.35f;
        /// <summary>A PERFECT POP: this many seconds or less to the lip (s).</summary>
        public const float PerfectWindow = 0.12f;
        /// <summary>The closing speed the time to the lip is never divided by less than (m/s).</summary>
        public const float MinClosingSpeed = 1f;
        /// <summary>An Early pop's share of the ramp's bonus height and speed boost.</summary>
        public const float EarlyShare = 0.5f;
        /// <summary>A Perfect pop's launch height scale.</summary>
        public const float PerfectHeightScale = 1.10f;
        /// <summary>A PERFECT POP's points (GameManager.AddBonusScore, then JumpController.OnPerfectPop).</summary>
        public const int PerfectPopPoints = 250;
        /// <summary>A release this far before the deck's entry edge still counts as on the deck (m).</summary>
        public const float DeckMargin = 0.25f;
        /// <summary>An armed pop that has not reached the lip after Window + ArmGrace is judged where it is and fired (s).</summary>
        public const float ArmGrace = 0.15f;
        /// <summary>The lime band's length as a share of the deck's slope length...</summary>
        public const float BandShare = 0.45f;
        /// <summary>...at least this long (m)...</summary>
        public const float BandMin = 2.0f;
        /// <summary>...and at most this long (m).</summary>
        public const float BandMax = 3.5f;
        /// <summary>The lip stripe's depth along the deck (m).</summary>
        public const float LipStripe = 0.3f;
        /// <summary>The run-up the takeoff zone covers before the deck (m).</summary>
        public const float RunUp = 8f;
        /// <summary>A takeoff counts within DeckHalfWidth + this of the deck's axis (m).</summary>
        public const float LateralMargin = 0.25f;
        /// <summary>The takeoff zone reaches this far past the lip (m).</summary>
        public const float PastLip = 0.5f;

        /// <summary>Seconds to the lip: metresToLip over the closing speed, never divided by less than MinClosingSpeed.</summary>
        public static float TimeToLip(float metresToLip, float closingSpeed)
        {
            float v = closingSpeed > MinClosingSpeed ? closingSpeed : MinClosingSpeed;
            return metresToLip / v;
        }

        /// <summary>Whether a button pop may use the ramp: fast enough and heading within maxEntryDeg of its axis.</summary>
        public static bool Gates(float speed, float minSpeed, float headingOffDeg, float maxEntryDeg)
        {
            return speed >= minSpeed && Math.Abs(headingOffDeg) <= maxEntryDeg;
        }

        /// <summary>
        /// How a release is timed: None when the gates fail; Zone at or past the lip (a late release);
        /// Perfect within PerfectWindow of it and Zone within Window; before that Early on the deck
        /// (metresFromDeckStart at least -DeckMargin) and None on the run-up.
        /// </summary>
        public static TakeoffGrade Judge(float metresToLip, float closingSpeed, float metresFromDeckStart, bool gates)
        {
            if (!gates) return TakeoffGrade.None;
            if (metresToLip <= 0f) return TakeoffGrade.Zone;
            float t = TimeToLip(metresToLip, closingSpeed);
            if (t <= PerfectWindow) return TakeoffGrade.Perfect;
            if (t <= Window) return TakeoffGrade.Zone;
            return metresFromDeckStart >= -DeckMargin ? TakeoffGrade.Early : TakeoffGrade.None;
        }

        /// <summary>The share of the ramp's bonus height and speed boost a grade gets: EarlyShare for Early, else 1.</summary>
        public static float BonusShare(TakeoffGrade grade)
        {
            return grade == TakeoffGrade.Early ? EarlyShare : 1f;
        }

        /// <summary>The launch height scale of a grade: PerfectHeightScale for Perfect, else 1.</summary>
        public static float HeightScale(TakeoffGrade grade)
        {
            return grade == TakeoffGrade.Perfect ? PerfectHeightScale : 1f;
        }

        /// <summary>Whether a grade waits for the lip to pop (Zone and Perfect); Early pops at once.</summary>
        public static bool PopsAtLip(TakeoffGrade grade)
        {
            return grade == TakeoffGrade.Zone || grade == TakeoffGrade.Perfect;
        }

        /// <summary>
        /// How far through the takeoff zone a rider timeToLip seconds from the lip is: 0 at its entry
        /// (Window seconds out), 1 at the lip; -1 outside it (further out, or no zone: +Infinity).
        /// </summary>
        public static float ZoneShare(float timeToLip)
        {
            if (!(timeToLip <= Window)) return -1f;
            if (timeToLip <= 0f) return 1f;
            return 1f - timeToLip / Window;
        }

        /// <summary>
        /// The lime band's length on a deck deckSlopeLength long: BandShare of it, held to
        /// BandMin..BandMax, and never longer than the deck left uphill of the lip stripe.
        /// </summary>
        public static float BandLength(float deckSlopeLength)
        {
            float band = deckSlopeLength * BandShare;
            if (band < BandMin) band = BandMin;
            if (band > BandMax) band = BandMax;
            float room = deckSlopeLength - LipStripe;
            if (band > room) band = room;
            return band > 0f ? band : 0f;
        }
    }
}
