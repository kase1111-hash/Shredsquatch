using System;

namespace Shredsquatch.Tricks
{
    /// <summary>What an air's trick is worth before its landing: the spin, the grab and the flips, and the bonus for doing them in one jump. No engine.</summary>
    public static class TrickPay
    {
        /// <summary>A spin's points by its tier of half turns (TrickDatabase.Spins): the 180's 500 to the 1080's 12,000; 0 under one.</summary>
        public static int SpinPoints(int tier) => tier switch
        {
            <= 0 => 0,
            1 => 500,
            2 => 1500,
            3 => 3000,
            4 => 5000,
            5 => 8000,
            _ => 12000
        };

        /// <summary>A grab's points: more the later it is taken, and 50 for each half second held, up to two seconds.</summary>
        public static int GrabPoints(float startedAt, float held)
        {
            int points = startedAt >= 1.0f ? 600 : startedAt >= 0.6f ? 450 : startedAt >= 0.3f ? 300 : 150;
            return points + (int)MathF.Floor(MathF.Min(held, 2f) / 0.5f) * 50;
        }

        /// <summary>Times this for more than one in a jump: a flip with a spin 2, with a grab too 3, a spin with a grab 1.5. A rodeo is a flip with a spin.</summary>
        public static float StyleFactor(bool spin, bool grab, bool flip)
        {
            if (flip && spin) return grab ? 3f : 2f;
            return spin && grab ? 1.5f : 1f;
        }

        /// <summary>
        /// The whole trick: spinTier the paid one (0 for a rodeo), rodeoHalfTurns its yaw, grabPoints 0 without a
        /// grab, repeat the share left of a move done over and over (ComboRules.RepeatFactor), taken off it all.
        /// </summary>
        public static int Total(int spinTier, int flips, bool rodeo, int rodeoHalfTurns, int grabPoints, float repeat = 1f)
        {
            int total = SpinPoints(rodeo ? 0 : spinTier) + grabPoints
                + (rodeo ? FlipRules.RodeoPoints(flips, rodeoHalfTurns) : FlipRules.FlipPoints(flips));
            float style = StyleFactor(rodeo || spinTier > 0, grabPoints > 0, flips > 0);
            return (int)MathF.Round((int)MathF.Round(total * style) * repeat);
        }
    }
}
