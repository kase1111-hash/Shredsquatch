namespace Shredsquatch.UI
{
    /// <summary>
    /// The first-runs tutorial's lines in the words of the keys and the gamepad (TutorialPrompts
    /// shows TouchText's instead on the touch controls). Each fits the HUD's prompt panel: two
    /// lines at most, each no longer than the longest line it has always held. Engine-free.
    /// </summary>
    public static class TutorialText
    {
        public const string Steer = "A / D or left stick to steer, hold Q / E or LB / RB to carve\nHold W, stick up or (X) to tuck - holding jump tucks too";
        public const string Jump = "Tap SPACE or (A) for a small hop - hold for a big jump\nOn a kicker, let go in the green band at the lip";
        public const string Air = "In the air: steer to spin, W / S to flip, 1-4 to grab\nQ / E or LB / RB for a rodeo. Land straight to stomp it";
        public const string Trees = "Trees and rocks: brush past slowly, or hit them fast and wipe out\nS brakes";
        public const string Balance = "Sliding! Tap A / D (or the stick) to keep the BALANCE marker centred";
        public const string Boxes = "Ride straight onto a coloured box to slide it\nChain tricks within a second of landing to build a combo";

        /// <summary>The panel holds lines this long (the Balance line, unchanged since the tutorial began).</summary>
        public const int LineLength = 68;

        /// <summary>Every line above, for checks that each fits and names the controls in use.</summary>
        public static readonly string[] Prompts = { Steer, Jump, Air, Trees, Balance, Boxes };
    }
}
