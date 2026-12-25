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
        public const string Balance = "Sliding! Tap A / D (or the stick) a little and early to stay up";
        public const string Boxes = "Ride straight onto a coloured box to slide it\nChain tricks within a second of landing to build a combo";

        /// <summary>Kilometres down the run from which each of its steps is due, in order: steering, the hop, the air, the trees, the boxes.</summary>
        public static readonly float[] StepsFromKm = { 0f, 0.12f, 0.35f, 0.9f, 1.4f };

        /// <summary>
        /// The first step still ahead of a run taken up this far down (StepsFromKm.Length: none). The ones behind it
        /// had their moment before, and would all come at once.
        /// </summary>
        public static int FirstStepAhead(float km)
        {
            int step = 0;
            while (step < StepsFromKm.Length && km >= StepsFromKm[step]) step++;
            return step;
        }

        /// <summary>The panel holds lines this long (the longest they have always held).</summary>
        public const int LineLength = 68;

        /// <summary>Every line above, for checks that each fits and names the controls in use.</summary>
        public static readonly string[] Prompts = { Steer, Jump, Air, Trees, Balance, Boxes };
    }
}
