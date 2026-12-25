using System;
using Shredsquatch.Core;

namespace Shredsquatch.MiniGames
{
    /// <summary>What a difficulty makes of the shuffleboard: how sure the other side's hand is, how quick the bar goes, and how much of the way is shown.</summary>
    public sealed class ShuffleLevel
    {
        /// <summary>The bar goes from its one end to the other in this long (s).</summary>
        public float FillSeconds;

        /// <summary>The other side misses the speed by up to this share, and the far edge's middle by up to this much (m).</summary>
        public float SpeedOff, AimOff;

        /// <summary>So many pushes she thinks about, before she takes the best.</summary>
        public int Thinks;

        /// <summary>The dotted line shows the way this far (m).</summary>
        public float WayShown;

        /// <summary>The player's hand sways so much while aiming (m at the far edge).</summary>
        public float Sway;

        public static readonly ShuffleLevel Easy = new ShuffleLevel { FillSeconds = 1.7f, SpeedOff = 0.23f, AimOff = 0.42f, Thinks = 2, WayShown = 9f, Sway = 0f };
        public static readonly ShuffleLevel Normal = new ShuffleLevel { FillSeconds = 1.4f, SpeedOff = 0.175f, AimOff = 0.35f, Thinks = 3, WayShown = 6f, Sway = 0f };
        public static readonly ShuffleLevel Hard = new ShuffleLevel { FillSeconds = 1.15f, SpeedOff = 0.115f, AimOff = 0.24f, Thinks = 5, WayShown = 3.5f, Sway = 0.05f };
        public static readonly ShuffleLevel Extreme = new ShuffleLevel { FillSeconds = 1.0f, SpeedOff = 0.09f, AimOff = 0.18f, Thinks = 7, WayShown = 2f, Sway = 0.09f };

        public static ShuffleLevel For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Easy;
                case Difficulty.Hard: return Hard;
                case Difficulty.Extreme: return Extreme;
                default: return Normal;
            }
        }

        // ---- The bar, the same on every one ----------------------------------------------------

        /// <summary>The push at the bar's left and at its right end (m/s).</summary>
        public const float Slowest = 2.7f, Fastest = 4.75f;

        /// <summary>A press shorter than this pushes nothing: it was a tap (s).</summary>
        public const float ShortestPress = 0.2f;

        /// <summary>Where the bar stands after so long: up, and down again.</summary>
        public float BarAt(float seconds)
        {
            float t = seconds / FillSeconds % 2f;
            return t <= 1f ? t : 2f - t;
        }

        public static float Speed(float bar) => Slowest + (Fastest - Slowest) * Math.Clamp(bar, 0f, 1f);
        public static float BarFor(float speed) => Math.Clamp((speed - Slowest) / (Fastest - Slowest), 0f, 1f);

        /// <summary>The green part: let go in it a puck stops where it counts two or three, with nothing in its way.</summary>
        public static readonly float GreenFrom = BarFor(ShuffleSim.SpeedFor(ShuffleTable.TwoZ)), GreenTo = BarFor(ShuffleSim.SpeedFor(ShuffleTable.Length));
    }
}
