namespace Shredsquatch.UI
{
    /// <summary>
    /// The one-time hints for the throwing toys, shown on the HUD's prompt panel (two lines of
    /// 28 px at most, each under the panel's 840 px). Every rider sees them once, new or not:
    /// the first-runs tutorial only reaches riders with fewer than three runs.
    /// </summary>
    public static class ToyHints
    {
        /// <summary>PlayerPrefs keys that remember a hint was shown.</summary>
        public const string ThrowSeenKey = "HintThrowSeen";
        public const string StunSeenKey = "HintStunSeen";

        /// <summary>The throw hint comes on the first run that gets this far (km).</summary>
        public const float ThrowHintKm = 0.2f;

        /// <summary>The stun hint waits this long after the Sasquatch shows up, for its announcement to clear.</summary>
        public const float StunHintDelay = 4f;

        public const string ThrowAndAim = "F, left click or (X) throws - hold right click or (Y) to aim";
        public const string CrosshairAndView = "C or R3 shows the crosshair - V or SELECT for the chase view";
        public const string Stun = "Look back and hit the Sasquatch with a throw to daze it";

        /// <summary>
        /// The throw hint for what this rider has not found yet: both lines, one of them, or null
        /// when they have already thrown, aimed, switched the crosshair and changed the view.
        /// </summary>
        public static string ThrowHint(bool thrown, bool aimed, bool crosshairToggled, bool viewToggled)
        {
            bool throwing = !(thrown && aimed);
            bool looking = !(crosshairToggled && viewToggled);

            if (throwing && looking) return ThrowAndAim + "\n" + CrosshairAndView;
            if (throwing) return ThrowAndAim;
            if (looking) return CrosshairAndView;
            return null;
        }
    }
}
