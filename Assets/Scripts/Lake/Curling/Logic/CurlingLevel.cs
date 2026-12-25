using System;
using Shredsquatch.Core;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>What a difficulty makes of the game: the bar's pace, how much of the way is drawn on the ice, and how good the Keeper is.</summary>
    public sealed class CurlingLevel
    {
        /// <summary>Seconds the weight bar takes from empty to full (and as long back).</summary>
        public float FillSeconds;

        /// <summary>How much of the stone's way is drawn on the ice, from the let-go line.</summary>
        public float LineShown;

        /// <summary>The spot on the ice where a sliding stone will stop is shown.</summary>
        public bool StopShown;

        /// <summary>How far off the middle a new stone may point before it is aimed (radians).</summary>
        public float StartAim;

        /// <summary>The Keeper's hand: how far a throw strays (a standard deviation of the aim in radians, and of the speed as a share).</summary>
        public float KeeperAim, KeeperSpeed;

        public static readonly CurlingLevel Easy = new CurlingLevel
        {
            FillSeconds = 2.4f, LineShown = 1f, StopShown = true, StartAim = 0f, KeeperAim = 0.05f, KeeperSpeed = 0.075f
        };

        public static readonly CurlingLevel Normal = new CurlingLevel
        {
            FillSeconds = 1.8f, LineShown = 0.55f, StopShown = true, StartAim = 0.03f, KeeperAim = 0.03f, KeeperSpeed = 0.045f
        };

        public static readonly CurlingLevel Hard = new CurlingLevel
        {
            FillSeconds = 1.3f, LineShown = 0.18f, StopShown = false, StartAim = 0.05f, KeeperAim = 0.014f, KeeperSpeed = 0.022f
        };

        public static readonly CurlingLevel Extreme = new CurlingLevel
        {
            FillSeconds = 1.05f, LineShown = 0.08f, StopShown = false, StartAim = 0.06f, KeeperAim = 0.01f, KeeperSpeed = 0.016f
        };

        public static CurlingLevel For(Difficulty difficulty)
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

    /// <summary>The weight bar: it fills while the button is held, empties again, and so on until it is let go.</summary>
    public static class CurlingBar
    {
        /// <summary>The speed of a stone let go with the bar empty, and full.</summary>
        public const float Slowest = 4.2f, Fastest = 6.4f;

        /// <summary>A press shorter than this throws nothing: it was a tap.</summary>
        public const float ShortestPress = 0.25f;

        /// <summary>Where the bar stands (0-1) after so long.</summary>
        public static float At(float seconds, float fillSeconds)
        {
            float t = seconds / fillSeconds % 2f;
            return t <= 1f ? t : 2f - t;
        }

        public static float Speed(float bar) => Slowest + (Fastest - Slowest) * Math.Clamp(bar, 0f, 1f);

        public static float For(float speed) => Math.Clamp((speed - Slowest) / (Fastest - Slowest), 0f, 1f);

        /// <summary>The green part: a stone let go in it stops in the rings by itself.</summary>
        public static readonly float GreenFrom = For(CurlingSim.SpeedFor(CurlingRink.TeeDistance - CurlingRink.HouseRadius));
        public static readonly float GreenTo = For(CurlingSim.SpeedFor(CurlingRink.TeeDistance + CurlingRink.HouseRadius));

        /// <summary>The bar's place for a stone that stops in the very middle.</summary>
        public static readonly float Middle = For(CurlingSim.SpeedFor(CurlingRink.TeeDistance));

        public static bool IsGreen(float bar) => bar >= GreenFrom && bar <= GreenTo;
    }
}
