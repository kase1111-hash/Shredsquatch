using Shredsquatch.Core;

namespace Shredsquatch.Powerups
{
    /// <summary>
    /// The speed the power-ups and the gold skis give, through SnowboardPhysics.SetSpeedScale:
    /// the gold skis for the rest of the run, Nitro while it lasts. No engine, so the tests
    /// can pin the numbers.
    /// </summary>
    public static class SpeedPerks
    {
        /// <summary>The gold skis: the top and cruise speeds times this, for the rest of the run.</summary>
        public const float GoldSkisScale = 1.08f;

        /// <summary>Nitro: the top speed times this while it lasts (120 + 50 km/h over 120).</summary>
        public const float NitroScale = (Constants.Speed.TuckMax + Constants.Powerup.NitroBoost) / Constants.Speed.TuckMax;

        /// <summary>Over its last this many seconds Nitro's scale eases back to 1, so the speed comes down rather than stopping dead.</summary>
        public const float NitroFadeSeconds = 1.5f;

        /// <summary>Nitro's speed scale with remaining seconds left: NitroScale, easing to 1 over the last NitroFadeSeconds.</summary>
        public static float NitroScaleAt(float remaining)
        {
            if (!(remaining > 0f)) return 1f;
            float k = remaining >= NitroFadeSeconds ? 1f : remaining / NitroFadeSeconds;
            return 1f + (NitroScale - 1f) * k;
        }
    }
}
