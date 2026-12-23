using System;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// What a spin pays and when the rider is in the air for tricks (decision 3), engine-free. A spin's
    /// tier is its half turns (135 degrees or more is a 180); it pays the best tier its airtime met
    /// (half a second per half turn, TrickDatabase's MinAirtime), so a 540 with 1.2 s of air pays a
    /// 360 rather than nothing. In the air the steer spins too, but a steer already held as the board
    /// leaves the snow waits to be let go first (the touch pad's take-off guard). Flips and rodeos
    /// follow the same full spin air (FlipRules).
    /// </summary>
    public static class SpinRules
    {
        public const float TierStep = 180f;
        public const float TierSlack = 45f;

        /// <summary>Seconds of air each half turn needs to pay (TrickDatabase: 180 needs 0.5 s ... 1080 needs 3.0 s).</summary>
        public const float AirPerHalfTurn = 0.5f;

        /// <summary>Degrees a second a full push spins the rider in the air (TrickController._spinSpeed): a 180 in 0.67 s, a 360 in 1.33 s.</summary>
        public const float SpinRate = 270f;

        /// <summary>The 1080.</summary>
        public const int TopTier = 6;

        /// <summary>|spin rate| at or under this does not turn the rider (the trick controller's 0.1, kept).</summary>
        public const float DeadZone = 0.1f;

        /// <summary>A steer held past this as the air begins does not spin until it comes back inside SteerRelease (TouchPad.TakeOffPush/TakeOffRelease).</summary>
        public const float SteerPush = 0.3f;
        public const float SteerRelease = 0.25f;

        /// <summary>Seconds: an air that began without a launch is trick air once the board has been off the snow this long (Constants.Launch.CoyoteTime).</summary>
        public const float AirGrace = 0.12f;

        /// <summary>
        /// Seconds: in an air that began without a launch (a roller, a mogul, rolling off a lip or a
        /// deck) the steer and the mouse spin at full speed once the board has been off the snow this
        /// long; a very short pop under it only steers, at the carve rate (HopSteerShare), and the
        /// mouse keeps looking round. A launch spins at once.
        /// </summary>
        public const float SteerAirGrace = 0.2f;

        /// <summary>The share of full spin speed the steer turns the rider at in a short free air: the carve rate on the snow (100 degrees a second).</summary>
        public const float HopSteerShare = 100f / SpinRate;

        /// <summary>Whether the steer and the mouse spin at full speed: in a launched air at once, in any other air once it has lasted SteerAirGrace.</summary>
        public static bool FullSteerSpin(bool launched, float airTime) => launched || airTime >= SteerAirGrace;

        /// <summary>Seconds: a grab in an air that began without a launch pays only with this much air (TrickDatabase's grab MinAirtime).</summary>
        public const float MinFreeGrabAir = 0.5f;

        /// <summary>Half turns the rotation (degrees, either way) makes: 0 under 135, 1 from 135, 2 from 315 ... capped at TopTier.</summary>
        public static int TierFor(float rotation)
        {
            float a = MathF.Abs(rotation);
            if (float.IsNaN(a)) return 0;
            if (float.IsInfinity(a)) return TopTier;
            int k = (int)MathF.Floor((a + TierSlack) / TierStep);
            return k < 0 ? 0 : (k > TopTier ? TopTier : k);
        }

        /// <summary>The most half turns this much air pays for (1e-4 s of slack for frame sums).</summary>
        public static int TierForAir(float airTime)
        {
            if (!(airTime > 0f)) return 0;
            int k = (int)MathF.Floor(airTime / AirPerHalfTurn + 1e-4f);
            return k > TopTier ? TopTier : k;
        }

        /// <summary>The tier paid: the rotation's, or the best one the airtime met if that is lower.</summary>
        public static int PaidTier(float rotation, float airTime) => Math.Min(TierFor(rotation), TierForAir(airTime));

        /// <summary>A tier's degrees (1: 180 ... 6: 1080).</summary>
        public static int Degrees(int tier) => tier * 180;

        /// <summary>Whichever of two inputs (-1..1) is pushed harder; a tie goes to a. NaN counts as 0.</summary>
        public static float Strongest(float a, float b)
        {
            if (float.IsNaN(a)) a = 0f;
            if (float.IsNaN(b)) b = 0f;
            return MathF.Abs(b) > MathF.Abs(a) ? b : a;
        }
    }
}
