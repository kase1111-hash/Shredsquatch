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
    /// perfect window at its end, and what each grade pays. Pure arithmetic, no engine. Workstream
    /// D owns this file: the constants are final, the methods are added by D.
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
    }
}
