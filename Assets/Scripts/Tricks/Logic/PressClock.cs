namespace Shredsquatch.Tricks
{
    /// <summary>
    /// When one direction (a key, a bumper, a stick's way) was last pushed, for the take-off guards: one
    /// pushed together with the jump's release is meant for the air. Fed every frame. No engine.
    /// </summary>
    public struct PressClock
    {
        /// <summary>A direction pushed this long (s) before the air began, or later, is meant for the air; one held for longer was tucking, braking or steering.</summary>
        public const float FreshSeconds = 0.3f;

        /// <summary>For the steer of a jump off a rail: there it is the balance, corrected in short pushes, so only one this close (s) to the jump's release is meant for the air.</summary>
        public const float RailSeconds = 0.1f;

        /// <summary>It is pushed now.</summary>
        public bool Down { get; private set; }

        /// <summary>When the push began, on the caller's clock.</summary>
        public float Since { get; private set; }

        /// <summary>push: how far it is pushed its way, 0 to 1. It is down past SpinRules.SteerPush, until it is back inside SteerRelease.</summary>
        public void Feed(float push, float now)
        {
            bool down = Down ? push >= SpinRules.SteerRelease : push > SpinRules.SteerPush;
            if (down && !Down) Since = now;
            Down = down;
        }

        /// <summary>
        /// Whether a push held as the air begins is a fresh one: it began FreshSeconds ago or less, or since the
        /// jump was let go (a jump let go on a kicker waits for its lip). One not seen yet began this very frame.
        /// </summary>
        public bool Fresh(float now, float jumpLetGoAt) => !Down || now - Since <= FreshSeconds || Since >= jumpLetGoAt;

        /// <summary>The same for the steer of a jump off a rail: it began RailSeconds before the jump was let go, or later.</summary>
        public bool FreshOffRail(float now, float jumpLetGoAt) => !Down || Since >= jumpLetGoAt - RailSeconds;
    }
}
