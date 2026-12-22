using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The numbers the three board trails are drawn by, and the small sums behind their motion. Every
    /// colour is linear light. By day everything covers what is behind it: light added to white snow
    /// cannot be seen. At night a share of it is added instead, so it glows.
    /// </summary>
    public static class TrailLooks
    {
        /// <summary>The trail begins this far ahead of the board's middle, under its nose: the chase view sees next to nothing behind the tail.</summary>
        public const float NoseReach = 0.7f;

        /// <summary>Metres from the board's middle line to its edge.</summary>
        public const float EdgeReach = 0.16f;

        #region Fire

        public const float ScorchSeconds = 0.5f;
        public const float ScorchAlpha = 0.72f;
        public const float FlameSeconds = 0.6f;
        public const float FlameAtNose = 0.20f;     // metres high
        public const float FlameAtTail = 0.62f;
        public const float FlameTile = 1.5f;        // metres of trail before the flames repeat
        public const float FlameRun = 1.3f;         // m/s the flames run back along it
        public const float FlameOut = 0.34f;        // how far the curtains lean out, share of their height
        public const float FlameBack = 0.45f;       // and back
        public const float FlameAlpha = 0.86f;
        public const int Licks = 20;
        public const int LightLicks = 12;
        public const int Embers = 24;
        public const int LightEmbers = 12;
        public const float EmberRate = 24f;
        public const float EmberCarveRate = 44f;

        public static readonly ArtColor FlameFoot = SoftMesh.Linear(1f, 0.90f, 0.42f);
        public static readonly ArtColor FlameTip = SoftMesh.Linear(0.86f, 0.13f, 0.03f);
        public static readonly ArtColor ScorchHot = SoftMesh.Linear(1f, 0.46f, 0.08f);
        public static readonly ArtColor ScorchCold = SoftMesh.Linear(0.92f, 0.32f, 0.06f);
        public static readonly ArtColor EmberNew = SoftMesh.Linear(1f, 0.72f, 0.24f);
        public static readonly ArtColor EmberOld = SoftMesh.Linear(0.72f, 0.10f, 0.02f);

        /// <summary>
        /// 0 to 1, how high the flames stand: growing from the nose back to the tail, then dying down
        /// over FlameSeconds; behind is metres behind the trail's end, seed tells the curtains apart.
        /// </summary>
        public static float FlameHeight(float behind, float age, float time, int seed)
        {
            float grown = FlameAtNose + (FlameAtTail - FlameAtNose) * Smooth(behind / (2f * NoseReach));
            float left = Clamp01(1f - age / FlameSeconds);
            float flicker = 1f + 0.10f * MathF.Sin(time * 23f + behind * 5f + seed * 2.1f)
                + 0.08f * MathF.Sin(time * 37f - behind * 9f + seed);
            return grown * MathF.Pow(left, 0.7f) * flicker;
        }

        #endregion

        #region Lightning

        public const float StrikesPerSecond = 12f;

        /// <summary>The bolt changes its shape twelve times a second, but hardly its brightness: no more than this either way, so nothing on the screen flashes.</summary>
        public const float FlashLimit = 0.12f;

        public const float ChargeSeconds = 0.38f;
        public const float ChargeWidth = 0.95f;
        public const float ChargeAlpha = 0.46f;
        public const float BoltSpacing = 0.26f;     // metres between two of its corners
        public const float BoltAside = 0.22f;       // thrown this far aside at most
        public const float BoltHigh = 0.34f;        // and this far up
        public const float CoreWidth = 0.045f;
        public const float HaloAlpha = 0.52f;
        public const float CoreAlpha = 0.97f;
        public const int Forks = 4;
        public const int LightForks = 2;
        public const int Sparks = 14;
        public const int LightSparks = 7;
        public const float SparkRate = 26f;

        public static readonly ArtColor Charge = SoftMesh.Linear(0.13f, 0.20f, 0.74f);
        public static readonly ArtColor Halo = SoftMesh.Linear(0.20f, 0.34f, 1f);
        public static readonly ArtColor Spark = SoftMesh.Linear(0.70f, 0.86f, 1f);

        /// <summary>The number of the strike showing at time.</summary>
        public static int StrikeAt(float time) => (int)MathF.Floor(time * StrikesPerSecond);

        /// <summary>How bright strike is, within FlashLimit of 1.</summary>
        public static float StrikeBrightness(int strike) => 1f + FlashLimit * (2f * Hash(strike, 0, 91) - 1f);

        /// <summary>Which way (each -1 to 1) corner number corner of a bolt is thrown in a strike.</summary>
        public static void BoltOffset(int corner, int strike, int bolt, out float aside, out float up)
        {
            aside = 2f * Hash(corner, strike, 11 + bolt) - 1f;
            up = Hash(corner, strike, 23 + bolt);

            // Every other corner to the other side, or neighbours thrown the same way leave it straight
            if ((corner & 1) == 0) aside = -MathF.Abs(aside);
            else aside = MathF.Abs(aside);
        }

        #endregion

        #region Rainbow

        public const int Bands = 6;
        public const float BandAlpha = 0.72f;
        public const float YellowAlpha = 0.78f;     // the weakest of them on white snow
        public const float SoftEdge = 0.05f;        // metres
        public const float RibbonLift = 0.03f;
        public const float RibbonHigh = 0.30f;
        public const float RibbonHighAt = 0.5f;     // seconds
        public const float RippleHigh = 0.045f;
        public const float RippleLength = 1.6f;
        public const float RippleRun = 4f;
        public const float BandSeconds = 3f;        // the colours drift across by one band in this
        public const float SheenSeconds = 0.9f;
        public const float SheenLength = 0.55f;     // metres
        public const float UnderSeconds = 0.5f;
        public const float UnderWidth = 1.0f;
        public const float UnderAlpha = 0.24f;
        public const int Glints = 18;
        public const int LightGlints = 9;
        public const float GlintRate = 34f;

        private static readonly ArtColor[] s_bands =
        {
            SoftMesh.Linear(0.95f, 0.14f, 0.18f),
            SoftMesh.Linear(1f, 0.50f, 0.06f),
            SoftMesh.Linear(1f, 0.84f, 0.08f),
            SoftMesh.Linear(0.13f, 0.78f, 0.30f),
            SoftMesh.Linear(0.12f, 0.46f, 1f),
            SoftMesh.Linear(0.56f, 0.24f, 0.95f)
        };

        /// <summary>The colour at, counted in bands from the left (it goes round); each band is plain over its middle and runs into the next.</summary>
        public static ArtColor Band(float at)
        {
            Split(at, out int a, out int b, out float t);
            return ArtColor.Lerp(s_bands[a], s_bands[b], t);
        }

        /// <summary>How thick the ribbon is there.</summary>
        public static float BandThickness(float at)
        {
            Split(at, out int a, out int b, out float t);
            float here = a == 2 ? YellowAlpha : BandAlpha, next = b == 2 ? YellowAlpha : BandAlpha;
            return here + (next - here) * t;
        }

        private static void Split(float at, out int a, out int b, out float t)
        {
            float wrapped = at - Bands * MathF.Floor(at / Bands);
            int whole = Math.Min(Bands - 1, (int)wrapped);
            a = whole;
            b = (whole + 1) % Bands;
            t = Smooth((wrapped - whole - 0.5f) / 0.5f);
        }

        /// <summary>Metres the ribbon floats over the snow, age seconds and behind metres back from its end.</summary>
        public static float RibbonHeight(float behind, float age, float time)
        {
            float clear = Clamp01((behind - 1.2f) / 1.2f);
            float up = Smooth(age / RibbonHighAt) * (1f - 0.55f * Smooth((age - RibbonHighAt) / 0.9f));
            float ripple = RippleHigh * MathF.Sin((behind - time * RippleRun) * 6.2831853f / RippleLength);
            return RibbonLift + clear * MathF.Max(0f, up * (RibbonHigh - RibbonLift) + ripple * MathF.Min(1f, up * 2f));
        }

        #endregion

        /// <summary>A number from 0 to 1 that is always the same for the same three.</summary>
        public static float Hash(int a, int b, int c)
        {
            uint h = unchecked((uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2246822519u);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) >> 8) * (1f / 16777216f);
        }

        /// <summary>Eased from 0 to 1.</summary>
        public static float Smooth(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float Clamp01(float t) => t > 0f ? (t < 1f ? t : 1f) : 0f;
    }
}
