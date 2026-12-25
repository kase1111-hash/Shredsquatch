using System;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The tracks everybody before you left on the groomed snow, as one picture that is laid over it
    /// (SnowGround.shader): skis' pairs in long and in short turns, boards' carves with the snow thrown up on
    /// the outside, sleds' runners, and a few boots that walked across. No mesh and no draw of its own, and no
    /// place in the live tracks' ring (SnowTrackSystem).
    ///
    /// Two bytes a pixel, row by row from the top of the hill (the smallest z): how light the snow is (cut snow is
    /// darker, thrown-up snow lighter) and which way it leans across the hill. Data, not colours, 128 being "no
    /// change", and each averages 128, so far off the tracks melt into the snow in its own colour. The picture is as
    /// wide as a groomed run and so long that its next copy down the hill is too far off to see; it repeats
    /// without a seam, and comes round exactly when the world is shifted under the rider (CourseOriginMath.Step).
    ///
    /// A pixel is twice as long down the hill as it is wide: the lines run down the hill and are looked at along it.
    /// </summary>
    public static class OldTracks
    {
        public const int Width = 512;
        public const int Length = 1024;

        /// <summary>What it covers, metres across the hill and down it.</summary>
        public const float MetresAcross = 32f;
        public const float MetresDown = 128f;

        private enum Rider
        {
            Skier,
            Boarder,
            Sled
        }

        // One rider's line: turns (Swing, metres) on a slower wandering (Wander), each in whole waves of the picture's
        // length, so its end meets its beginning. It is there from From for Share of the picture (round the end);
        // the rest the snow has filled in, or it went another way. One with a Share of 1 or more never ends.
        private struct Line
        {
            public Rider Rider;
            public double Start, Swing, SwingPhase, Wander, WanderPhase, Swell;
            public int Waves, WanderWaves;
            public double Depth, From, Share;
        }

        private const int Seed = 7041;
        private const int Riders = 40, Walks = 4;

        // How far across the hill a rider goes for each metre down it, at the most, in the middle of a turn
        private const double Steepest = 0.62;

        // Grooves, metres: how wide either side of their middle, and how far apart a pair's are from its middle
        private const double SkiHalf = 0.052, SkiSpread = 0.14;
        private const double RunnerHalf = 0.045, RunnerSpread = 0.23;
        private const double BoardFlat = 0.13, BoardEdge = 0.062;

        // Level and lean for a depth of 1, in 255ths
        private const double LevelContrast = 95;
        private const double LeanContrast = 88;

        /// <summary>The picture: Width x Length pixels of two bytes.</summary>
        public static byte[] Pixels()
        {
            Line[] lines = Lines();
            double[] prints = Prints();
            var row = new double[Width];

            // A row at a time, twice (once for the mean): the picture itself is all the memory this takes
            double mean = 0;
            for (int y = 0; y < Length; y++)
            {
                Row(lines, prints, y, row);
                for (int x = 0; x < Width; x++) mean += row[x];
            }
            mean /= (double)Width * Length;

            var pixels = new byte[2 * Width * Length];
            double carriedLevel = 0, carriedLean = 0;
            for (int y = 0; y < Length; y++)
            {
                Row(lines, prints, y, row);
                for (int x = 0; x < Width; x++)
                {
                    int i = 2 * (y * Width + x);
                    pixels[i] = Byte((row[x] - mean) * LevelContrast, ref carriedLevel);
                    pixels[i + 1] = Byte((row[(x + Width - 1) % Width] - row[(x + 1) % Width]) * LeanContrast, ref carriedLean);
                }
            }
            return pixels;
        }

        // Who went by, oldest first: each later one cuts through those before
        private static Line[] Lines()
        {
            var lines = new Line[Riders];
            for (int i = 0; i < lines.Length; i++)
            {
                // Dealt out in turns, so no kind lies on top of all the others: of ten, five skiers, four boarders and a sled
                int kind = i % 10;
                Rider rider = kind == 9 ? Rider.Sled : kind % 2 == 0 ? Rider.Skier : Rider.Boarder;
                double roll = Roll(i, 1), bend;
                var line = new Line
                {
                    Rider = rider,

                    // Spread across the hill by turns too, never two on one line
                    Start = MetresAcross * ((i * 0.618034 + 0.05 * Roll(i, 2)) % 1.0),
                    SwingPhase = 2 * Math.PI * Roll(i, 3),
                    WanderPhase = 2 * Math.PI * Roll(i, 4),
                    WanderWaves = 1 + (int)(2 * Roll(i, 5)),
                    Wander = 1.2 + 1.8 * Roll(i, 6),
                    Swell = 0.25 + 0.3 * Roll(i, 7),
                    Depth = 0.22 + 0.78 * Math.Pow(i / (lines.Length - 1.0), 1.4),
                    From = Roll(i, 8),
                    Share = 0.45 + 0.65 * Roll(i, 9)
                };

                if (rider == Rider.Sled)
                {
                    line.Waves = 3 + (int)(2 * roll);
                    bend = 0.10 + 0.08 * Roll(i, 10);
                }
                else if (roll < 0.45)
                {
                    // Short turns
                    line.Waves = 7 + (int)(5 * Roll(i, 11));
                    bend = 0.28 + 0.24 * Roll(i, 10);
                }
                else
                {
                    // Long ones, right across the run
                    line.Waves = 3 + (int)(3 * Roll(i, 11));
                    bend = 0.34 + 0.28 * Roll(i, 10);
                }
                line.Swing = Math.Min(bend, Steepest) * MetresDown / (2 * Math.PI * line.Waves);
                lines[i] = line;
            }
            return lines;
        }

        // Boot prints, three numbers each: x, z (metres) and which way they point (radians from down the hill)
        private static double[] Prints()
        {
            const int steps = 14;
            var prints = new double[3 * steps * Walks];
            for (int w = 0; w < Walks; w++)
            {
                double x = MetresAcross * Roll(w, 21), z = MetresDown * (w + 0.7 * Roll(w, 22)) / Walks;
                double way = (Roll(w, 23) < 0.5 ? 1 : -1) * (0.9 + 0.7 * Roll(w, 24));
                for (int s = 0; s < steps; s++)
                {
                    int i = 3 * (w * steps + s);
                    double foot = (s & 1) == 0 ? 0.13 : -0.13;
                    prints[i] = x + foot * Math.Cos(way);
                    prints[i + 1] = z - foot * Math.Sin(way);
                    prints[i + 2] = way;
                    way += 0.22 * (Roll(i, 25) - 0.5);
                    x += 0.62 * Math.Sin(way);
                    z += 0.62 * Math.Cos(way);
                }
            }
            return prints;
        }

        // How high the snow stands along one row, in cuts of a fresh track (below zero is cut)
        private static void Row(Line[] lines, double[] prints, int y, double[] row)
        {
            Array.Clear(row, 0, Width);
            double z = (y + 0.5) * MetresDown / Length;
            for (int i = 0; i < lines.Length; i++) Cut(lines[i], z, row);
            for (int i = 0; i < prints.Length; i += 3) Print(prints[i], prints[i + 1], prints[i + 2], z, row);
        }

        private static void Cut(in Line line, double z, double[] row)
        {
            double t = z / MetresDown, depth = line.Depth * Lasting(line, t);
            if (depth < 0.02) return;

            const double round = 2 * Math.PI;
            double wander = round * line.WanderWaves * t + line.WanderPhase, swing = round * line.Waves * t + line.SwingPhase;
            // The turns swell and shrink on the way down, and no two take the same time
            double swell = 1 + line.Swell * Math.Sin(wander + 1.3), hurry = line.Swell * Math.Sin(wander);
            double swingAt = swing + hurry;
            double x = line.Start + line.Wander * Math.Sin(wander) + line.Swing * swell * Math.Sin(swingAt);

            // How far it runs across for each metre down, and how hard it turns (-1..1)
            double slope = round / MetresDown * (line.Wander * line.WanderWaves * Math.Cos(wander)
                + line.Swing * swell * Math.Cos(swingAt) * (line.Waves + line.Swell * line.WanderWaves * Math.Cos(wander))
                + line.Swing * line.Swell * line.WanderWaves * Math.Cos(wander + 1.3) * Math.Sin(swingAt));
            double stretch = Math.Sqrt(1 + slope * slope), turn = -Math.Sin(swingAt);

            switch (line.Rider)
            {
                case Rider.Skier:
                    // The outside ski cuts deeper, and they part a little in the turn
                    double apart = (SkiSpread + 0.05 * Math.Abs(turn)) * stretch;
                    Groove(row, x - apart, SkiHalf * stretch, depth * (0.85 + 0.25 * turn), 0.25 * depth * Math.Max(0, turn), 0);
                    Groove(row, x + apart, SkiHalf * stretch, depth * (0.85 - 0.25 * turn), 0, 0.25 * depth * Math.Max(0, -turn));
                    break;
                case Rider.Boarder:
                    // Flat between turns, on its edge in them, the snow thrown to the outside
                    double edge = Math.Min(1, 1.6 * Math.Abs(turn));
                    double half = (BoardFlat + (BoardEdge - BoardFlat) * edge) * stretch;
                    Groove(row, x, half, depth * (0.5 + 0.55 * edge), 0.6 * depth * Math.Max(0, turn), 0.6 * depth * Math.Max(0, -turn));
                    break;
                default:
                    Groove(row, x - RunnerSpread * stretch, RunnerHalf * stretch, depth, 0.15 * depth, 0.15 * depth);
                    Groove(row, x + RunnerSpread * stretch, RunnerHalf * stretch, depth, 0.15 * depth, 0.15 * depth);
                    break;
            }
        }

        // 0..1: how much of its depth a line still has, t (0..1) down the picture
        private static double Lasting(in Line line, double t)
        {
            if (line.Share >= 1) return 1;
            double into = t - line.From;
            into -= Math.Floor(into);
            double ease = Math.Min(into, line.Share - into) / 0.07;
            ease = Math.Min(1, Math.Max(0, ease));
            return ease * ease * (3 - 2 * ease);
        }

        // One groove across the row: cut to its depth whatever lay there, a rim of snow each side of it
        private static void Groove(double[] row, double x, double half, double depth, double rimLeft, double rimRight)
        {
            const double pixel = MetresAcross / (double)Width, rim = 0.10;
            int first = (int)Math.Floor((x - half - rim) / pixel), last = (int)Math.Ceiling((x + half + rim) / pixel);
            for (int i = first; i <= last; i++)
            {
                double off = (i + 0.5) * pixel - x, past = Math.Abs(off) - half;
                int at = (i % Width + Width) % Width;

                // Its wall takes a pixel, so that a thin line has no steps in it
                double inside = Math.Min(1, Math.Max(0, 0.5 - past / pixel));
                double thrown = past > -pixel && past < rim ? (off < 0 ? rimLeft : rimRight) * (1 - Math.Abs(past - 0.03) / rim) : 0;
                row[at] += (-depth - row[at]) * inside + Math.Max(0, thrown) * (1 - inside);
            }
        }

        // A boot's sole: 30 cm by 12 cm, deeper than a ski goes
        private static void Print(double x, double z, double way, double atZ, double[] row)
        {
            double dz = atZ - z;
            dz -= MetresDown * Math.Round(dz / MetresDown);
            if (Math.Abs(dz) > 0.3) return;

            const double pixel = MetresAcross / (double)Width;
            double sin = Math.Sin(way), cos = Math.Cos(way);
            int middle = (int)Math.Floor(x / pixel);
            for (int i = middle - 5; i <= middle + 5; i++)
            {
                double dx = (i + 0.5) * pixel - x;
                double along = (dx * sin + dz * cos) / 0.17, across = (dx * cos - dz * sin) / 0.075;
                double inside = Math.Min(1, Math.Max(0, 2.2 - 1.7 * Math.Sqrt(along * along + across * across)));
                int at = (i % Width + Width) % Width;
                row[at] += (-0.95 - row[at]) * inside;
            }
        }

        // The rounding, and whatever does not fit, go on to the next pixel: the mean stays 128
        private static byte Byte(double value, ref double carried)
        {
            double wanted = 128 + value + carried;
            double level = Math.Min(255, Math.Max(0, Math.Round(wanted)));
            carried = Math.Min(4, Math.Max(-4, wanted - level));
            return (byte)level;
        }

        // 0 to 1
        private static double Roll(int index, int salt)
        {
            unchecked
            {
                uint h = (uint)Seed * 374761393u + (uint)index * 668265263u + (uint)salt * 2147483647u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 16)) * 2246822519u;
                return (h ^ (h >> 13)) / 4294967296.0;
            }
        }
    }
}
