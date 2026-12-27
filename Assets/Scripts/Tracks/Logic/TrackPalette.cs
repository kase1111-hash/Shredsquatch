using System;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The small texture every mark is coloured from (URP Lit ignores vertex colours, so the look
    /// comes from where each vertex samples this). U is time: the columns fade from nothing (U 0,
    /// gone) to full strength (U 1, six seconds or more left); see TrackFade. V is the kind and
    /// strength: each kind has a pair of rows, "clear" (its colour, alpha 0) below "core" (the
    /// full mark), and a V between the two gives any strength between nothing and full. Below
    /// the groove's clear row is the berm row, the snow a carve throws up beside it.
    /// </summary>
    public static class TrackPalette
    {
        public const int Columns = TrackFade.Columns;
        public const int Rows = 16;

        public const int BermRow = 0;
        public const int GrooveClear = 1;
        public const int SkidClear = 3;
        public const int ScratchClear = 5;
        public const int PrintClear = 7;
        public const int SlideClear = 9;
        public const int GiantPrintClear = 11;

        /// <summary>The snow the marks lie on (Snow.mat's colour).</summary>
        public const float SnowR = 0.95f, SnowG = 0.97f, SnowB = 1f;

        /// <summary>The clear row of a kind's pair (its core is the row above).</summary>
        public static int ClearRow(TrackKind kind)
        {
            switch (kind)
            {
                case TrackKind.Skid: return SkidClear;
                case TrackKind.Scratch: return ScratchClear;
                case TrackKind.Print: return PrintClear;
                case TrackKind.Slide: return SlideClear;
                case TrackKind.GiantPrint: return GiantPrintClear;
                default: return GrooveClear;   // Groove, Carve, Skis, Snowmobile, Runners
            }
        }

        /// <summary>
        /// The V that samples amount of the way from a clear row toward its core (0..1), or, when
        /// amount is negative, toward the berm row below the groove's clear row.
        /// </summary>
        public static float V(int clearRow, float amount)
        {
            return (clearRow + 0.5f + amount) / Rows;
        }

        /// <summary>A row's colour and opacity at full strength (before the fade).</summary>
        public static void RowColour(int row, out float r, out float g, out float b, out float a)
        {
            switch (row)
            {
                case BermRow:
                    // Thrown-up snow: as white as the snow, a little brighter where the light catches it
                    Set(0.97f, 0.985f, 1f, 0.5f, out r, out g, out b, out a);
                    return;
                case GrooveClear + 1:
                    // Packed snow in a cut: a cool, slightly blue grey
                    Set(0.70f, 0.78f, 0.92f, 0.85f, out r, out g, out b, out a);
                    return;
                case SkidClear + 1:
                    // Scraped flat: paler and thinner than a cut
                    Set(0.80f, 0.86f, 0.95f, 0.5f, out r, out g, out b, out a);
                    return;
                case ScratchClear + 1:
                    // On ice: a pale, frosted line
                    Set(0.93f, 0.96f, 1f, 0.5f, out r, out g, out b, out a);
                    return;
                case PrintClear + 1:
                    // Pressed down hard: the darkest of the everyday marks, so a line of prints reads from far off
                    Set(0.70f, 0.77f, 0.92f, 0.85f, out r, out g, out b, out a);
                    return;
                case SlideClear + 1:
                    // Smoothed by a body: broad and softer than a cut
                    Set(0.76f, 0.83f, 0.94f, 0.7f, out r, out g, out b, out a);
                    return;
                case GiantPrintClear + 1:
                    // A hole the sun does not reach: the blue of a shadow on the snow
                    Set(0.30f, 0.39f, 0.62f, 0.94f, out r, out g, out b, out a);
                    return;
            }

            // A clear row: its core's colour, no opacity (so blending toward the core never greys)
            if (row > BermRow && row < GiantPrintClear + 1 && (row - GrooveClear) % 2 == 0)
            {
                RowColour(row + 1, out r, out g, out b, out _);
                a = 0f;
                return;
            }

            // Spare rows
            Set(SnowR, SnowG, SnowB, 0f, out r, out g, out b, out a);
        }

        /// <summary>One texel: the row's colour with its opacity faded by the column (time left).</summary>
        public static void Pixel(int column, int row, out float r, out float g, out float b, out float a)
        {
            RowColour(row, out r, out g, out b, out a);
            a *= TrackFade.ColumnAlpha(column);
        }

        /// <summary>Relative luminance (Rec. 709 weights) of a colour.</summary>
        public static float Luminance(float r, float g, float b)
        {
            return 0.2126f * r + 0.7152f * g + 0.0722f * b;
        }

        /// <summary>
        /// How much darker than the snow a row looks laid over it at full strength: 0 for no
        /// change, 0.2 for a fifth darker; negative when it is brighter.
        /// </summary>
        public static float Contrast(int row)
        {
            RowColour(row, out float r, out float g, out float b, out float a);
            float snow = Luminance(SnowR, SnowG, SnowB);
            float over = snow + (Luminance(r, g, b) - snow) * a;
            return (snow - over) / snow;
        }

        private static void Set(float r0, float g0, float b0, float a0, out float r, out float g, out float b, out float a)
        {
            r = r0;
            g = g0;
            b = b0;
            a = Math.Max(0f, Math.Min(1f, a0));
        }
    }
}
