using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The two pictures of a ski jump's board, in lamps: the upper one stands still and has the points in figures as large as they
    /// go in, the lower is a line that runs round and round, so its picture closes on itself. Text goes into fields of lamps, the
    /// fields into the bytes of a texture. The screen is Columns x Rows lamps, the running line's picture is longer: Loop. No engine.
    /// </summary>
    public static class SkiJumpScreen
    {
        /// <summary>The lamps of the board's face, and how many of its rows (the lowest) belong to the running line.</summary>
        public const int Columns = 80, Rows = 28, LineRows = 10, TopRows = Rows - LineRows;

        /// <summary>The lamps the running line is long before it begins again.</summary>
        public const int Loop = 512;

        /// <summary>Lamps between the end of the line and its next beginning, at least.</summary>
        public const int Pause = 24;

        /// <summary>The longest text the running line holds, in lamps.</summary>
        public const int MaxLine = Loop - Pause;

        /// <summary>Lamps the running line moves a second: a word of six letters is on the board for five seconds.</summary>
        public const int LampsPerSecond = 22;

        /// <summary>
        /// Writes text into the middle of the upper field (Columns x TopRows, rows from the top): in figures twice as large if they go in,
        /// else only twice as high, else as they are.
        /// </summary>
        public static void WriteTop(string text, bool[] lamps)
        {
            Array.Clear(lamps, 0, lamps.Length);
            int width = SkiJumpFont.Width(text);
            int wide = width * 2 <= Columns - 2 ? 2 : 1, high = width <= Columns ? 2 : 1;
            int x = (Columns - width * wide) / 2, y = (TopRows - SkiJumpFont.Height * high) / 2 + 1;
            Write(text, lamps, Columns, TopRows, x, y, wide, high, false);
        }

        /// <summary>Writes the running line (Loop x LineRows), as often round as it goes in, evenly spaced.</summary>
        public static void WriteLine(string text, bool[] lamps)
        {
            Array.Clear(lamps, 0, lamps.Length);
            int width = SkiJumpFont.Width(text);
            if (width == 0) return;
            int times = Math.Max(1, Loop / (width + Pause));
            for (int i = 0; i < times; i++)
            {
                Write(text, lamps, Loop, LineRows, (int)Math.Round((double)Loop * i / times), (LineRows - SkiJumpFont.Height) / 2, 1, 1, true);
            }
        }

        private static void Write(string text, bool[] lamps, int columns, int rows, int x, int y, int wide, int high, bool round)
        {
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                int width = SkiJumpFont.Width(c);
                for (int row = 0; row < SkiJumpFont.Height * high; row++)
                {
                    if (y + row < 0 || y + row >= rows) continue;
                    for (int column = 0; column < width * wide; column++)
                    {
                        if (!SkiJumpFont.IsLit(c, column / wide, row / high)) continue;
                        int at = x + column;
                        if (round) at %= columns;
                        else if (at < 0 || at >= columns) continue;
                        lamps[(y + row) * columns + at] = true;
                    }
                }
                x += (width + SkiJumpFont.Gap) * wide;
            }
        }

        /// <summary>How far the running line has moved at a time, as a share of its picture: whole lamps, as such boards do.</summary>
        public static float Shift(double seconds)
        {
            long lamps = (long)Math.Floor(seconds * LampsPerSecond) % Loop;
            return (float)lamps / Loop;
        }

        // The colours of the board: a lamp lit, its rim, a lamp that is out, and what is between them
        private static readonly byte[] Lit = { 255, 178, 40 }, Rim = { 206, 112, 12 }, Out = { 34, 30, 30 }, Between = { 14, 14, 18 };

        /// <summary>
        /// A field of lamps as the bytes of a texture (red, green, blue and full alpha, its lowest row first, as the engine takes them),
        /// dots x dots of them to a lamp (2 or 4).
        /// </summary>
        public static void Paint(bool[] lamps, int columns, int rows, int dots, byte[] bytes)
        {
            int at = 0;
            for (int y = rows * dots - 1; y >= 0; y--)
            {
                int row = y / dots * columns, dy = y % dots;
                bool edgeY = dy == dots - 1;
                for (int column = 0; column < columns; column++)
                {
                    bool lit = lamps[row + column];
                    for (int dx = 0; dx < dots; dx++)
                    {
                        // One dot of each lamp's side is the dark between it and the next; of four the first is its rim
                        bool edge = edgeY || dx == dots - 1;
                        byte[] colour = dots < 3 ? lit ? edgeY && dx == dots - 1 ? Rim : Lit : Out
                            : edge ? lit ? Rim : Between : lit ? Lit : Out;
                        bytes[at++] = colour[0];
                        bytes[at++] = colour[1];
                        bytes[at++] = colour[2];
                        bytes[at++] = 255;
                    }
                }
            }
        }
    }
}
