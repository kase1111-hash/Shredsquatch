using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Capital letters as the lines a hand draws them with: for writing that is not type (SnowWritingArt). A letter stands
    /// on y = 0, is Tall high and about 1 wide. No engine.
    /// </summary>
    public static class SnowLetters
    {
        public const float Tall = 1.4f, Space = 0.62f, Between = 0.46f;

        /// <summary>One line of a letter: its points, and whether it runs round them or straight from one to the next.</summary>
        public readonly struct Stroke
        {
            public readonly bool Round;
            public readonly Vec2[] Points;

            public Stroke(bool round, Vec2[] points)
            {
                Round = round;
                Points = points;
            }
        }

        private static readonly Dictionary<char, Stroke[]> Letters = Draw();

        public static bool TryGet(char letter, out Stroke[] strokes) => Letters.TryGetValue(letter, out strokes);

        /// <summary>How far to the right a letter reaches; a space's own width for a space, 0 for what there is no letter for.</summary>
        public static float WidthOf(char letter)
        {
            if (letter == ' ') return Space;
            if (!Letters.TryGetValue(letter, out Stroke[] strokes)) return 0f;
            float most = 0f;
            foreach (Stroke stroke in strokes) foreach (Vec2 p in stroke.Points) most = Math.Max(most, p.X);
            return most;
        }

        /// <summary>How wide a line of writing is.</summary>
        public static float WidthOf(string line)
        {
            float width = 0f;
            for (int i = 0; i < line.Length; i++) width += WidthOf(line[i]) + (i > 0 ? Between : 0f);
            return width;
        }

        /// <summary>The way along a stroke in steps no longer than step.</summary>
        public static void Follow(in Stroke stroke, float step, List<Vec2> output)
        {
            Vec2[] p = stroke.Points;
            output.Add(p[0]);
            bool closed = stroke.Round && p[0].X == p[p.Length - 1].X && p[0].Y == p[p.Length - 1].Y;
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vec2 a = p[i], b = p[i + 1];
                float dx = b.X - a.X, dy = b.Y - a.Y;
                int steps = Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(dx * dx + dy * dy) / step));
                Vec2 before = i > 0 ? p[i - 1] : closed ? p[p.Length - 2] : a, after = i + 2 < p.Length ? p[i + 2] : closed ? p[1] : b;
                for (int k = 1; k <= steps; k++)
                {
                    float t = (float)k / steps;
                    output.Add(stroke.Round
                        ? new Vec2(Bend(before.X, a.X, b.X, after.X, t), Bend(before.Y, a.Y, b.Y, after.Y, t))
                        : new Vec2(a.X + dx * t, a.Y + dy * t));
                }
            }
        }

        // Catmull-Rom from b to c
        private static float Bend(float a, float b, float c, float d, float t)
        {
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        }

        private static Stroke Line(params float[] xy) => new Stroke(false, Points(xy));
        private static Stroke Curve(params float[] xy) => new Stroke(true, Points(xy));

        private static Vec2[] Points(float[] xy)
        {
            var points = new Vec2[xy.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vec2(xy[2 * i], xy[2 * i + 1]);
            return points;
        }

        private static Dictionary<char, Stroke[]> Draw()
        {
            Stroke stem = Line(0f, 1.4f, 0f, 0f);
            Stroke bowl = Curve(0f, 1.4f, 0.5f, 1.38f, 0.84f, 1.22f, 0.84f, 0.88f, 0.5f, 0.70f, 0f, 0.68f);
            return new Dictionary<char, Stroke[]>
            {
                ['A'] = new[] { Line(0f, 0f, 0.5f, 1.4f), Line(0.5f, 1.4f, 1f, 0f), Line(0.2f, 0.46f, 0.8f, 0.46f) },
                ['B'] = new[] { stem, Curve(0f, 1.4f, 0.48f, 1.38f, 0.76f, 1.22f, 0.76f, 0.92f, 0.46f, 0.76f, 0f, 0.74f), Curve(0f, 0.74f, 0.56f, 0.70f, 0.9f, 0.52f, 0.9f, 0.2f, 0.54f, 0.02f, 0f, 0f) },
                ['C'] = new[] { Curve(0.96f, 1.14f, 0.78f, 1.34f, 0.48f, 1.4f, 0.14f, 1.25f, 0f, 0.92f, 0f, 0.48f, 0.14f, 0.15f, 0.48f, 0f, 0.78f, 0.06f, 0.96f, 0.26f) },
                ['D'] = new[] { stem, Curve(0f, 1.4f, 0.48f, 1.36f, 0.86f, 1.08f, 0.94f, 0.7f, 0.86f, 0.32f, 0.48f, 0.04f, 0f, 0f) },
                ['E'] = new[] { stem, Line(0f, 1.4f, 0.82f, 1.4f), Line(0f, 0.72f, 0.66f, 0.72f), Line(0f, 0f, 0.82f, 0f) },
                ['H'] = new[] { stem, Line(0.92f, 1.4f, 0.92f, 0f), Line(0f, 0.7f, 0.92f, 0.7f) },
                ['I'] = new[] { stem },
                ['K'] = new[] { stem, Line(0.86f, 1.4f, 0.04f, 0.56f), Line(0.32f, 0.84f, 0.92f, 0f) },
                ['L'] = new[] { Line(0f, 1.4f, 0f, 0f, 0.78f, 0f) },
                ['M'] = new[] { Line(0f, 0f, 0.06f, 1.4f), Line(0.06f, 1.4f, 0.58f, 0.42f), Line(0.58f, 0.42f, 1.1f, 1.4f), Line(1.1f, 1.4f, 1.16f, 0f) },
                ['N'] = new[] { Line(0f, 0f, 0f, 1.4f), Line(0f, 1.4f, 0.92f, 0f), Line(0.92f, 0f, 0.92f, 1.4f) },
                ['O'] = new[] { Curve(0.5f, 1.4f, 0.13f, 1.22f, 0f, 0.7f, 0.13f, 0.18f, 0.5f, 0f, 0.87f, 0.18f, 1f, 0.7f, 0.87f, 1.22f, 0.5f, 1.4f) },
                ['P'] = new[] { stem, bowl },
                ['R'] = new[] { stem, bowl, Line(0.4f, 0.68f, 0.92f, 0f) },
                ['S'] = new[] { Curve(0.88f, 1.2f, 0.64f, 1.38f, 0.32f, 1.38f, 0.06f, 1.2f, 0.08f, 0.92f, 0.42f, 0.74f, 0.8f, 0.54f, 0.9f, 0.26f, 0.66f, 0.03f, 0.28f, 0.01f, 0.02f, 0.2f) },
                ['T'] = new[] { Line(0f, 1.4f, 0.96f, 1.4f), Line(0.48f, 1.4f, 0.48f, 0f) },
                ['U'] = new[] { Curve(0f, 1.4f, 0f, 0.95f, 0f, 0.46f, 0.14f, 0.12f, 0.47f, 0f, 0.8f, 0.12f, 0.94f, 0.46f, 0.94f, 0.95f, 0.94f, 1.4f) },
                ['W'] = new[] { Line(0f, 1.4f, 0.28f, 0f), Line(0.28f, 0f, 0.6f, 1f), Line(0.6f, 1f, 0.92f, 0f), Line(0.92f, 0f, 1.2f, 1.4f) },
                ['Y'] = new[] { Line(0f, 1.4f, 0.48f, 0.68f), Line(0.96f, 1.4f, 0.48f, 0.68f), Line(0.48f, 0.68f, 0.48f, 0f) },
                ['+'] = new[] { Line(0f, 0.68f, 0.8f, 0.68f), Line(0.4f, 1.1f, 0.4f, 0.26f) },
                [','] = new[] { Line(0.14f, 0.1f, 0f, -0.22f) }
            };
        }
    }
}
