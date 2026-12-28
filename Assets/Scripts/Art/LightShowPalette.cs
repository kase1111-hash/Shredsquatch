using System;

namespace Shredsquatch.Art
{
    /// <summary>The colours a bulb of the light show comes in.</summary>
    public enum ShowLight { Red, Green, Blue, Gold, Pink, Ice, Orange, Warm }

    /// <summary>What everything at the light show that is not a bulb is painted with.</summary>
    public enum ShowPaint
    {
        Hedge, HedgeDark, HedgePale, Needle, NeedleDark, Snow, SnowShade, Frost,
        Red, DarkRed, White, Cream, Gold, Brass, Black, Steel,
        Wood, WoodDark, Plank, Stone, Blue, DarkBlue, Green, Pink,
        Purple, Orange, Fur, FurDark, Skin, Straw, Glass, Leather,
        // The sled teams' coats, and what they wear and look with (HuskyArt)
        CoatGrey, CoatBlack, CoatCopper, CoatPale, CoatSable, CoatSand, IceEye, Tongue
    }

    /// <summary>
    /// Every colour of the light show as a square of one small picture, so that a chunk's worth of hedges, arches and
    /// some two thousand bulbs is one mesh in one draw (as CarPalette does for the cars). The lower half is the
    /// bulbs': a row a colour, a column a turn (when in the round the bulb lights up). LightShowGlow says how bright each
    /// turn is at a moment, and one picture of 256 squares written anew makes every bulb on the mountain
    /// chase, blink and twinkle. By day a bulb shows its colour like anything painted. The upper half is the
    /// paints', which shine only as much as things among so many lights would: without it the moon would leave
    /// a red coat black. No engine.
    /// </summary>
    public static class LightShowPalette
    {
        public const int Size = 16, Cells = Size * Size;
        public const int Lights = 8, Turns = Size;

        /// <summary>The turns a string's bulbs run through one after the other: light runs from a turn to the next.</summary>
        public const int Chase = 8;
        /// <summary>The turns that twinkle, each at times of its own.</summary>
        public const int Twinkle = 8, Twinkles = 4;
        /// <summary>Two turns that are lit by turns, one that only breathes, and one that never changes.</summary>
        public const int BlinkA = 12, BlinkB = 13, Breathe = 14, Steady = 15;

        private const int FirstPaint = Lights * Turns;

        /// <summary>One finish for all of it.</summary>
        public const float Smoothness = 0.15f;

        public static int Cell(ShowLight light, int turn) => (int)light * Turns + (turn & (Turns - 1));
        public static int Cell(ShowPaint paint) => FirstPaint + (int)paint;

        public static bool IsLight(int cell) => cell < FirstPaint;
        public static ShowLight LightOf(int cell) => (ShowLight)(cell / Turns);
        public static int TurnOf(int cell) => cell % Turns;

        /// <summary>The same bulb some turns on: only the chasing ones move, the others keep their turn.</summary>
        public static int Later(int cell, int turns)
        {
            int turn = TurnOf(cell);
            return IsLight(cell) && turn < Chase ? cell - turn + (turn + turns) % Chase : cell;
        }

        /// <summary>The middle of a square on the picture.</summary>
        public static Vec2 Uv(int cell) => new Vec2((cell % Size + 0.5f) / Size, (cell / Size + 0.5f) / Size);

        /// <summary>The light a bulb of that colour gives, as a display colour.</summary>
        public static ArtColor LightColor(ShowLight light) => LightColors[(int)light];

        /// <summary>A square's colour in daylight.</summary>
        public static ArtColor Color(int cell)
        {
            if (IsLight(cell)) return LightColors[cell / Turns];
            int paint = cell - FirstPaint;
            return paint < Paints.Length ? Paints[paint] : Paints[0];
        }

        private static readonly ArtColor[] LightColors =
        {
            new ArtColor(1f, 0.13f, 0.12f), new ArtColor(0.16f, 1f, 0.34f), new ArtColor(0.18f, 0.44f, 1f), new ArtColor(1f, 0.80f, 0.24f),
            new ArtColor(1f, 0.30f, 0.80f), new ArtColor(0.72f, 0.92f, 1f), new ArtColor(1f, 0.48f, 0.10f), new ArtColor(1f, 0.86f, 0.56f)
        };

        // In the order of ShowPaint
        private static readonly ArtColor[] Paints =
        {
            new ArtColor(0.16f, 0.42f, 0.20f), new ArtColor(0.10f, 0.30f, 0.16f), new ArtColor(0.34f, 0.58f, 0.32f), new ArtColor(0.12f, 0.36f, 0.24f),
            new ArtColor(0.08f, 0.26f, 0.19f), new ArtColor(0.96f, 0.97f, 1f), new ArtColor(0.80f, 0.86f, 0.95f), new ArtColor(0.62f, 0.80f, 0.92f),
            new ArtColor(0.86f, 0.13f, 0.14f), new ArtColor(0.55f, 0.08f, 0.10f), new ArtColor(0.95f, 0.94f, 0.92f), new ArtColor(0.95f, 0.87f, 0.70f),
            new ArtColor(0.95f, 0.73f, 0.20f), new ArtColor(0.72f, 0.52f, 0.18f), new ArtColor(0.11f, 0.11f, 0.13f), new ArtColor(0.45f, 0.48f, 0.53f),
            new ArtColor(0.52f, 0.33f, 0.18f), new ArtColor(0.32f, 0.19f, 0.11f), new ArtColor(0.68f, 0.45f, 0.25f), new ArtColor(0.50f, 0.50f, 0.54f),
            new ArtColor(0.16f, 0.38f, 0.80f), new ArtColor(0.12f, 0.20f, 0.46f), new ArtColor(0.14f, 0.62f, 0.28f), new ArtColor(0.95f, 0.45f, 0.66f),
            new ArtColor(0.50f, 0.28f, 0.72f), new ArtColor(0.96f, 0.50f, 0.12f), new ArtColor(0.55f, 0.36f, 0.22f), new ArtColor(0.36f, 0.23f, 0.15f),
            new ArtColor(0.96f, 0.76f, 0.62f), new ArtColor(0.90f, 0.75f, 0.36f), new ArtColor(0.30f, 0.38f, 0.48f), new ArtColor(0.24f, 0.14f, 0.09f),
            new ArtColor(0.44f, 0.48f, 0.55f), new ArtColor(0.17f, 0.18f, 0.22f), new ArtColor(0.66f, 0.35f, 0.17f), new ArtColor(0.84f, 0.81f, 0.75f),
            new ArtColor(0.36f, 0.30f, 0.27f), new ArtColor(0.80f, 0.56f, 0.29f), new ArtColor(0.36f, 0.74f, 1f), new ArtColor(0.95f, 0.42f, 0.48f)
        };

        #region When a bulb is lit

        /// <summary>Seconds a light takes through the eight turns of a string.</summary>
        public const float ChaseRound = 1.6f;
        private const float BlinkRound = 1.8f, BreatheRound = 5f;

        /// <summary>The share of the light that falls on it by day that a paint gives back at night, in the light of all the bulbs round it.</summary>
        public const float Floodlit = 0.30f;

        /// <summary>A bulb between two flashes still shows its colour.</summary>
        public const float Low = 0.38f;

        /// <summary>How brightly the bulbs of a turn burn at a time in seconds: Low to 1.</summary>
        public static float Level(int turn, double seconds)
        {
            if (turn < Chase)
            {
                // One bright bulb with a tail behind it: quick to light, slower to go out
                float since = Fraction(seconds / ChaseRound - turn / (double)Chase);
                float lit = since < 0.12f ? since / 0.12f : MathF.Max(0f, 1f - (since - 0.12f) / 0.75f);
                return Low + (1f - Low) * lit;
            }
            if (turn < Twinkle + Twinkles)
            {
                // Three slow waves that never meet twice the same way: mostly lit, dipping now and then
                float own = 1f + 0.31f * (turn - Twinkle), t = (float)(seconds % 3600.0);
                float wave = MathF.Sin(t * 2.3f * own) + MathF.Sin(t * 3.7f * own + 1.3f * turn) + MathF.Sin(t * 5.9f * own + 2.1f * turn);
                return Clamp(0.75f + 0.28f * wave);
            }
            switch (turn)
            {
                case BlinkA: return Blink(Fraction(seconds / BlinkRound));
                case BlinkB: return Blink(Fraction(seconds / BlinkRound + 0.5));
                case Breathe: return 0.8f + 0.2f * MathF.Sin(Fraction(seconds / BreatheRound) * 2f * MathF.PI);
                default: return 1f;
            }
        }

        // Lit for one half of the round, with a tenth of it to change over
        private static float Blink(float at)
        {
            float lit = at < 0.5f ? MathF.Min(1f, at / 0.05f) : MathF.Max(0f, 1f - (at - 0.5f) / 0.05f);
            return Low + (1f - Low) * lit;
        }

        private static float Fraction(double x) => (float)(x - Math.Floor(x));
        private static float Clamp(float level) => level < Low ? Low : level > 1f ? 1f : level;

        /// <summary>
        /// The picture of what shines at a time, linear light, four bytes a square, rows from the bottom up, into rgba (Cells * 4 long).
        /// </summary>
        public static void WriteLights(double seconds, byte[] rgba)
        {
            for (int turn = 0; turn < Turns; turn++)
            {
                float level = Level(turn, seconds);
                for (int light = 0; light < Lights; light++)
                {
                    ArtColor c = LightColors[light];
                    int at = (light * Turns + turn) * 4;
                    rgba[at] = Byte(Linear(c.R) * level);
                    rgba[at + 1] = Byte(Linear(c.G) * level);
                    rgba[at + 2] = Byte(Linear(c.B) * level);
                    rgba[at + 3] = 255;
                }
            }
            for (int cell = FirstPaint; cell < Cells; cell++)
            {
                ArtColor c = cell - FirstPaint < Paints.Length ? Paints[cell - FirstPaint] : ArtColor.Black;
                rgba[cell * 4] = Byte(Linear(c.R) * Floodlit);
                rgba[cell * 4 + 1] = Byte(Linear(c.G) * Floodlit);
                rgba[cell * 4 + 2] = Byte(Linear(c.B) * Floodlit);
                rgba[cell * 4 + 3] = 255;
            }
        }

        // A display (sRGB) channel as linear light
        private static float Linear(float display) => display <= 0.04045f ? display / 12.92f : MathF.Pow((display + 0.055f) / 1.055f, 2.4f);
        private static byte Byte(float x) => (byte)(MathF.Min(1f, MathF.Max(0f, x)) * 255f + 0.5f);

        #endregion
    }
}
