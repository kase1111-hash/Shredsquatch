namespace Shredsquatch.Throwing
{
    /// <summary>
    /// The numbers behind the throwing arm, in one place for the thrower, the camera and the tests.
    /// Speeds in m/s, gravity in m/s² (the world's own is 20), times in seconds, angles in degrees.
    /// </summary>
    public static class ThrowTuning
    {
        // Snowballs: lobbed one at a time on a toy arc. Gravity is softer than the world's so the
        // arc reads from the saddle and still reaches about 120 m.
        public const float SnowballSpeed = 38f;
        public const float SnowballInterval = 0.45f;
        public const float SnowballRadius = 0.12f;
        public const float SnowballGravity = 12f;
        public const float SnowballKick = 1.4f;
        public const float SnowballSpread = 1.1f;      // wobble on a quick throw the cone did not steer onto a target

        // Toy pellets: fast, nearly flat, and they keep coming while the trigger is held
        public const float PelletSpeed = 65f;
        public const float PelletInterval = 0.16f;
        public const float PelletRadius = 0.05f;
        public const float PelletGravity = 2f;
        public const float PelletKick = 0.6f;
        public const float PelletSpread = 1.6f;
        public const float PelletAimedSpread = 0.2f;

        /// <summary>
        /// The share of its full speed the lightest throw goes at (strength 0): a quick tap of a
        /// snowball (ThrowCharge) by a rider standing still, or a pellet at a fifth of a pull
        /// (TriggerPull). A fully charged snowball, a pellet at a full pull or from a key, and scripted
        /// throws go at the full speed (strength 1).
        /// </summary>
        public const float MinSpeedShare = 0.45f;

        /// <summary>
        /// The share of its full speed a throw of this strength goes at: MinSpeedShare at 0, the
        /// full speed at 1, in a straight line between (held to 0-1; not a number counts as full).
        /// The quick pellets' mark comes in by the same share (QuickAim.MarkDistance); a snowball's
        /// speed and mark also go by how fast the rider goes (QuickAim.SnowballSpeed, SnowballMark).
        /// </summary>
        public static float SpeedShare(float strength)
        {
            if (float.IsNaN(strength)) return 1f;
            float s = strength < 0f ? 0f : (strength > 1f ? 1f : strength);
            return MinSpeedShare + (1f - MinSpeedShare) * s;
        }

        /// <summary>
        /// A snowball goes at least OutrunShare of the rider's speed along its way plus OutrunLight m/s
        /// (a tap) to OutrunLight + OutrunFull (a full throw), up to SnowballSpeed: it keeps only
        /// CarryShare of the rider's speed, and a light toss any slower would be ridden down.
        /// </summary>
        public const float OutrunShare = 0.6f;
        public const float OutrunLight = 8f;
        public const float OutrunFull = 12f;

        /// <summary>The share of the rider's own velocity a throw keeps (enough not to be overtaken, little enough to throw back uphill).</summary>
        public const float CarryShare = 0.4f;

        /// <summary>How far along the view the aim looks for something to land on, metres.</summary>
        public const float AimRange = 160f;

        /// <summary>A pellet that has hit nothing after this long is gone.</summary>
        public const float PelletLifetime = 3f;

        /// <summary>
        /// A snowball gets longer: its highest throws (along an aim line 30 degrees up, about 4.5 s;
        /// ThrowAt's 45 degree lob, about 4.5 s; a look-back throw at the Sasquatch 120 m off, under
        /// 3.5 s) must land rather than vanish in the air.
        /// </summary>
        public const float SnowballLifetime = 5f;

        /// <summary>A throw near the end of its life shrinks away over this long instead of blinking out.</summary>
        public const float FadeSeconds = 0.2f;

        /// <summary>Throws in the air at once, at most (the oldest is recycled beyond this).</summary>
        public const int PoolSize = 24;

        /// <summary>A press this long before the arm is ready still throws, as soon as it is.</summary>
        public const float PressBuffer = 0.15f;

        /// <summary>The view while aiming: narrower, and the look slowed for a steady hand.</summary>
        public const float AimFov = 58f;
        public const float AimLookScale = 0.6f;
    }
}
