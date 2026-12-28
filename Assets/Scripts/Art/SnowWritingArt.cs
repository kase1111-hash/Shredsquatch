using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The writing in the snow (SnowWriting) as flat ribbons of yellow on the drawn snow, by an unsteady hand: long down the
    /// slope as the words on a road are, to be read by who comes down to them. The line read first lies furthest down.
    /// Heights come from outside. No engine.
    /// </summary>
    public static class SnowWritingArt
    {
        public const string Part = "SoakedSnow";

        /// <summary>How far it lies over the snow (m): the ribbons are straight between places half a metre apart, and the snow is not.</summary>
        public const float Lift = 0.05f;

        // How much of a line one picture is long, in strips
        private const float Picture = 3.2f;
        private const float Step = 0.5f;     // m

        /// <summary>
        /// How wide the pen's line is, in letter widths: thin enough for the gaps in a letter to stay open. The smaller
        /// writing's is wider for its size, or it would be gone at the distance it is read from.
        /// </summary>
        public static float Pen(SnowNote note) => note == SnowNote.Thanks ? 0.17f : 0.20f;

        // The letters are stretched down the slope, and the pen not quite as much: a crossbar is no thicker to the eye than an upright
        private const float Flat = 0.65f;

        // The picture's strip that holds the line and its frayed edges
        private static float Strip(SnowNote note) => Pen(note) / SoakedSnow.Core;

        /// <summary>One line of a piece of writing (or all of it, for a line below 0), the dog's share with the last, in the space of a chunk whose middle is (originX, originZ) on the course. ground: the drawn snow's height at a course place.</summary>
        public static ArtModel Build(in SnowWritingPlace place, int seed, double originX, double originZ, Func<double, double, float> ground, int line = -1)
        {
            var part = new ArtPart { Name = Part, Color = SoakedSnow.Yellow, Emission = SoakedSnow.Glow, Smoothness = SoakedSnow.Smoothness, Spray = SprayKind.Soaked }.Borrow();
            var model = new ArtModel { Name = "SnowWriting" };
            model.Parts.Add(part);

            float wide = (float)SnowWriting.LetterWide(place.Note), tall = (float)SnowWriting.LetterLong(place.Note) / SnowLetters.Tall;
            var pen = new Hand { Part = part, X = place.X, Z = place.Z, OriginX = originX, OriginZ = originZ, Wide = wide, Tall = tall, Strip = Strip(place.Note), Ground = ground };

            string[] lines = SnowWriting.Lines(place.Note);
            for (int n = 0; n < lines.Length; n++)
            {
                if (line >= 0 && n != line) continue;
                var hand = new ArtRandom(unchecked(seed * 31 + (int)Math.Round(place.X) * 7 + (int)place.Note + n * 1013));
                float foot = (float)((lines.Length * 0.5 - 1 - n) * (SnowWriting.LetterLong(place.Note) + SnowWriting.LineGap(place.Note)) + 0.5 * SnowWriting.LineGap(place.Note)) / tall;
                float x = -0.5f * SnowLetters.WidthOf(lines[n]);
                foreach (char letter in lines[n])
                {
                    if (SnowLetters.TryGet(letter, out SnowLetters.Stroke[] strokes)) Letter(ref pen, ref hand, strokes, x, foot);
                    x += SnowLetters.WidthOf(letter) + SnowLetters.Between;
                }

                if (n < lines.Length - 1 || !place.HasDog) continue;
                // The dog's own share, by where it stands
                var at = new Vec2((float)(place.DogX - place.X) / wide, (float)(place.DogZ - place.Z) / tall);
                Splash(ref pen, ref hand, new Vec2(at.X + place.DogSide * 0.75f / wide, at.Y - 0.9f / tall), 0.6f / wide, 0.95f / 0.6f * wide / tall);
                Splash(ref pen, ref hand, new Vec2(at.X + place.DogSide * 1.5f / wide, at.Y - 0.1f / tall), 0.26f / wide, 0.4f / 0.26f * wide / tall);
            }
            return model;
        }

        /// <summary>How wide a piece of writing comes out (m), its frayed edges and all.</summary>
        public static double WidthOf(SnowNote note)
        {
            float most = 0f;
            foreach (string line in SnowWriting.Lines(note)) most = Math.Max(most, SnowLetters.WidthOf(line));
            return (most + 2f * Strip(note)) * SnowWriting.LetterWide(note);
        }

        // A corner of the drawn pieces: read off the snow once, for all the triangles that meet there
        private struct Spot
        {
            public Vec2 At, Uv;
            public Vec3 Point, Normal;
        }

        // Where the writing lies and what it is drawn into; its own units are letter widths
        private struct Hand
        {
            public ArtPart Part;
            public double X, Z, OriginX, OriginZ;
            public float Wide, Tall, Strip;
            public Func<double, double, float> Ground;

            public Spot Read(Vec2 at, Vec2 uv)
            {
                double x = X + at.X * Wide, z = Z + at.Y * Tall;
                const double d = 1.0;
                float height = Ground(x, z);
                return new Spot
                {
                    At = at,
                    Uv = uv,
                    Point = new Vec3((float)(x - OriginX), height + Lift, (float)(z - OriginZ)),
                    Normal = new Vec3(height - Ground(x + d, z), (float)d, height - Ground(x, z + d)).Normalized()
                };
            }

            private void Corner(in Spot spot)
            {
                Part.Vertices.Add(spot.Point);
                Part.Normals.Add(spot.Normal);
                Part.Uvs.Add(spot.Uv);
            }

            // Seen from above, whichever way round its corners come
            private void Triangle(in Spot a, in Spot b, in Spot c)
            {
                float turn = (b.At.Y - a.At.Y) * (c.At.X - a.At.X) - (b.At.X - a.At.X) * (c.At.Y - a.At.Y);
                if (Math.Abs(turn) < 1e-7f) return;
                Corner(in a);
                if (turn > 0f)
                {
                    Corner(in b);
                    Corner(in c);
                }
                else
                {
                    Corner(in c);
                    Corner(in b);
                }
            }

            /// <summary>The strip between two rows of corners.</summary>
            public void Between(Spot[] row, Spot[] next, int pieces)
            {
                for (int k = 0; k < pieces; k++)
                {
                    Triangle(in row[k], in next[k], in next[k + 1]);
                    Triangle(in row[k], in next[k + 1], in row[k + 1]);
                }
            }

            public int Pieces(float x, float y) => Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(x * x * Wide * Wide + y * y * Tall * Tall) / Step));
        }

        private static void Letter(ref Hand pen, ref ArtRandom hand, SnowLetters.Stroke[] strokes, float x, float foot)
        {
            // No two letters stand quite alike
            float size = hand.Range(0.95f, 1.04f), lean = hand.Range(-0.055f, 0.055f), up = foot + hand.Range(-0.035f, 0.035f);
            foreach (SnowLetters.Stroke stroke in strokes)
            {
                var way = new List<Vec2>();
                SnowLetters.Follow(in stroke, Step / pen.Tall, way);
                float a = hand.Next() * 6.28f, b = hand.Next() * 6.28f, along = hand.Next();
                for (int i = 0; i < way.Count; i++)
                {
                    Vec2 p = way[i];
                    float wobble = 0.022f * (MathF.Sin(i * 0.55f + a) + 0.6f * MathF.Sin(i * 1.3f + b));
                    way[i] = new Vec2(x + p.X * size + lean * p.Y + wobble, up + p.Y * size + wobble * 0.7f);
                }

                Ribbon(ref pen, ref hand, way, along);
                Splash(ref pen, ref hand, way[0], hand.Range(0.52f, 0.62f) * pen.Strip, Flat);
                Splash(ref pen, ref hand, way[way.Count - 1], hand.Range(0.55f, 0.70f) * pen.Strip, Flat);
            }

            // What went beside it
            for (int n = hand.Range(1, 4); n > 0; n--)
            {
                Splash(ref pen, ref hand, new Vec2(x + hand.Range(-0.3f, 1.2f), up + hand.Range(-0.2f, SnowLetters.Tall + 0.1f)), hand.Range(0.16f, 0.45f) * pen.Strip, Flat);
            }
        }

        private static void Ribbon(ref Hand pen, ref ArtRandom hand, List<Vec2> way, float along)
        {
            int many = way.Count;
            var side = new Vec2[many];
            int across = 1;
            for (int i = 0; i < many; i++)
            {
                Vec2 a = way[Math.Max(0, i - 1)], b = way[Math.Min(many - 1, i + 1)];
                float dx = b.X - a.X, dy = b.Y - a.Y, length = MathF.Max(1e-5f, MathF.Sqrt(dx * dx + dy * dy));
                float half = 0.5f * pen.Strip * hand.Range(0.93f, 1.07f);
                side[i] = new Vec2(dy / length * half, -dx / length * half * Flat);
                across = Math.Max(across, pen.Pieces(2f * side[i].X, 2f * side[i].Y));
            }

            Spot[] row = new Spot[across + 1], last = new Spot[across + 1];
            for (int i = 0; i < many; i++)
            {
                if (i > 0)
                {
                    float dx = way[i].X - way[i - 1].X, dy = way[i].Y - way[i - 1].Y;
                    along += MathF.Sqrt(dx * dx + dy * dy) / (Picture * pen.Strip);
                }
                for (int k = 0; k <= across; k++)
                {
                    float s = (float)k / across;
                    row[k] = pen.Read(Beside(way[i], side[i], s), SoakedSnow.Line(s, along));
                }
                if (i > 0) pen.Between(last, row, across);
                (row, last) = (last, row);
            }
        }

        private static Vec2 Beside(Vec2 at, Vec2 side, float share) => new Vec2(at.X + side.X * (2f * share - 1f), at.Y + side.Y * (2f * share - 1f));

        // half its width across, and along so many times that down the slope, in letter widths and letters' lengths
        private static void Splash(ref Hand pen, ref ArtRandom hand, Vec2 at, float half, float along)
        {
            along *= half;
            int which = hand.Range(0, SoakedSnow.Splashes), rows = pen.Pieces(0f, 2f * along), columns = pen.Pieces(2f * half, 0f);
            Spot[] row = new Spot[columns + 1], last = new Spot[columns + 1];
            for (int j = 0; j <= rows; j++)
            {
                float t = (float)j / rows;
                for (int i = 0; i <= columns; i++)
                {
                    float s = (float)i / columns;
                    row[i] = pen.Read(In(at, half, along, s, t), SoakedSnow.Splash(which, s, t));
                }
                if (j > 0) pen.Between(last, row, columns);
                (row, last) = (last, row);
            }
        }

        private static Vec2 In(Vec2 at, float half, float along, float s, float t) => new Vec2(at.X + half * (2f * s - 1f), at.Y + along * (2f * t - 1f));
    }
}
