using Shredsquatch.Core;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// How a moose takes to being ridden at, by difficulty. The warning is what gets shorter; on Easy it is long and
    /// the charge short and slow to turn, but whoever rides straight on is knocked down there too: launch, turn and lead
    /// reach everybody who holds a line that passes within near, so nobody is paid for a dodge they never made.
    /// </summary>
    public sealed class MooseLevel
    {
        //                                                         warn   launch  near  speed  length  turn   lead
        public static readonly MooseLevel Easy = new MooseLevel(1.5f, 0.85f, 4.5f, 8f, 13f, 45f, 0.7f);
        public static readonly MooseLevel Normal = new MooseLevel(1.15f, 0.75f, 6f, 10f, 17f, 70f, 0.8f);
        public static readonly MooseLevel Hard = new MooseLevel(1f, 0.75f, 7.5f, 12f, 20f, 85f, 0.9f);
        public static readonly MooseLevel Extreme = new MooseLevel(0.85f, 0.75f, 9f, 13.5f, 24f, 100f, 1f);

        /// <summary>It snorts and stamps for this long before it can come, seconds: the time there is to turn away.</summary>
        public readonly float WarnSeconds;

        /// <summary>It comes once whoever is heading at it is this many seconds away.</summary>
        public readonly float LaunchSeconds;

        /// <summary>Too close, metres: standing there, or on a line that will pass as near as this.</summary>
        public readonly float TooClose;

        /// <summary>The charge: how fast it runs (m/s), how far it goes at most (m) and how fast it can turn (degrees a second).</summary>
        public readonly float ChargeSpeed;
        public readonly float ChargeLength;
        public readonly float TurnRate;

        /// <summary>How much of the rider's way it allows for when it aims: 0 at where they are, 1 at where they will be.</summary>
        public readonly float Lead;

        private MooseLevel(float warnSeconds, float launchSeconds, float tooClose, float chargeSpeed, float chargeLength, float turnRate, float lead)
        {
            WarnSeconds = warnSeconds;
            LaunchSeconds = launchSeconds;
            TooClose = tooClose;
            ChargeSpeed = chargeSpeed;
            ChargeLength = chargeLength;
            TurnRate = turnRate;
            Lead = lead;
        }

        public static MooseLevel For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Easy;
                case Difficulty.Hard: return Hard;
                case Difficulty.Extreme: return Extreme;
                default: return Normal;
            }
        }
    }
}
