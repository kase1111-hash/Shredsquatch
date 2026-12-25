using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>A light with a glow round it (LightShowLamps draws it): a lamp in the air, or a pool of its light on the snow.</summary>
    public struct ShowLamp
    {
        public Vec3 At;
        /// <summary>How far the glow reaches (m).</summary>
        public float Size;
        /// <summary>Its colour and when it is lit (LightShowPalette).</summary>
        public byte Cell;
        public bool OnSnow;
        /// <summary>How the snow under a pool leans: metres up for a metre along x and along z.</summary>
        public float SlopeX, SlopeZ;
    }

    /// <summary>One piece of the light show, built once and copied into every chunk it stands in: its triangles, each with its square of LightShowPalette, and its lamps. No engine.</summary>
    public sealed class LightShowModel
    {
        public Vec3[] Vertices, Normals;
        /// <summary>One square a triangle.</summary>
        public byte[] Cells;
        public ShowLamp[] Lamps;

        public int Triangles => Cells.Length;

        /// <summary>The box round it.</summary>
        public Vec3 Min, Max;
    }

    /// <summary>
    /// What the light show's models are made with: ModelBuilder with the show's paints and bulbs, and the shapes
    /// they have in common. Lamps go through the same turns and moves as the solids.
    /// </summary>
    internal sealed class LightShowKit
    {
        /// <summary>The solids are drawn straight into this one.</summary>
        public readonly ModelBuilder B;
        /// <summary>Fewer bulbs and simpler shapes, for phones.</summary>
        public readonly bool Light;

        private const string LampPart = "Lamp ", PoolPart = "Pool ";

        // A part a square, and a part each for the lamps and pools of it
        private static readonly string[] CellNames = Names(string.Empty), LampNames = Names(LampPart), PoolNames = Names(PoolPart);

        private static string[] Names(string kind)
        {
            var names = new string[LightShowPalette.Cells];
            for (int i = 0; i < names.Length; i++) names[i] = kind + i;
            return names;
        }

        public LightShowKit(string name, bool light)
        {
            B = new ModelBuilder(name);
            Light = light;
        }

        public LightShowKit Paint(ShowPaint paint) => Use(LightShowPalette.Cell(paint));
        public LightShowKit Shine(ShowLight light, int turn) => Use(LightShowPalette.Cell(light, turn));

        private LightShowKit Use(int cell)
        {
            B.Paint(CellNames[cell], LightShowPalette.Color(cell));
            return this;
        }

        #region Bulbs

        /// <summary>One bulb that points along out: three faces, its foot open.</summary>
        public void Bulb(Vec3 at, Vec3 outward, float size, ShowLight light, int turn)
        {
            Shine(light, turn);
            // A little over its size: from up the hill it is only a dot
            size *= 1.35f;
            Vec3 n = outward.Normalized();
            Vec3 u = Vec3.Cross(MathF.Abs(n.Y) < 0.9f ? Vec3.Up : new Vec3(1f, 0f, 0f), n).Normalized(), v = Vec3.Cross(n, u);
            Vec3 tip = at + n * (size * 1.5f);
            Vec3 a = at + v * size, b = at + u * (0.87f * size) - v * (0.5f * size), c = at - u * (0.87f * size) - v * (0.5f * size);
            B.Triangle(a, b, tip, a + b - at * 2f);
            B.Triangle(b, c, tip, b + c - at * 2f);
            B.Triangle(c, a, tip, c + a - at * 2f);
        }

        /// <summary>
        /// Strings of bulbs wound round an egg at the origin from its top down, turns times round, their colours in the order given and
        /// the light running along them. Every glowEvery-th also has a glow.
        /// </summary>
        public void Wrap(float rx, float ry, float rz, float turns, int count, float size, ShowLight[] colors, int glowEvery = 3, float from = 0.92f, float to = -0.8f)
        {
            if (Light) count = count * 3 / 5;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count, y = from + (to - from) * t, r = MathF.Sqrt(MathF.Max(0f, 1f - y * y)), a = turns * 2f * MathF.PI * t;
                var n = new Vec3(r * MathF.Cos(a), y, r * MathF.Sin(a));
                var at = new Vec3(n.X * rx * 1.02f, n.Y * ry * 1.02f, n.Z * rz * 1.02f);
                One(at, new Vec3(n.X / rx, n.Y / ry, n.Z / rz), size, colors, i, glowEvery);
            }
        }

        /// <summary>The same round a cone or a leg.</summary>
        public void WrapTube(Vec3 from, Vec3 to, float r0, float r1, float turns, int count, float size, ShowLight[] colors, int glowEvery = 3)
        {
            if (Light) count = count * 3 / 5;
            Vec3 axis = (to - from).Normalized();
            Vec3 u = Vec3.Cross(MathF.Abs(axis.Y) < 0.95f ? Vec3.Up : new Vec3(1f, 0f, 0f), axis).Normalized(), v = Vec3.Cross(axis, u);
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count, a = turns * 2f * MathF.PI * t;
                Vec3 n = u * MathF.Cos(a) + v * MathF.Sin(a);
                One(Vec3.Lerp(from, to, t) + n * (r0 + (r1 - r0) * t), n, size, colors, i, glowEvery);
            }
        }

        /// <summary>Bulbs along a line of points, all pointing one way, sagging by sag between two points.</summary>
        public void Line(Vec3[] points, Vec3 outward, float spacing, float size, ShowLight[] colors, float sag = 0f, int glowEvery = 3, int firstTurn = 0)
        {
            int n = firstTurn;
            for (int p = 0; p + 1 < points.Length; p++)
            {
                int count = Math.Max(1, (int)MathF.Round((points[p + 1] - points[p]).Length / (Light ? spacing * 1.6f : spacing)));
                for (int i = 0; i < count; i++, n++)
                {
                    float t = (i + 0.5f) / count;
                    One(Vec3.Lerp(points[p], points[p + 1], t) - new Vec3(0f, sag * 4f * t * (1f - t), 0f), outward, size, colors, n, glowEvery);
                }
            }
        }

        private void One(Vec3 at, Vec3 outward, float size, ShowLight[] colors, int i, int glowEvery)
        {
            ShowLight light = colors[i % colors.Length];
            int turn = i % LightShowPalette.Chase;
            Bulb(at, outward, size, light, turn);
            if (glowEvery > 0 && i % glowEvery == 0) Lamp(at + outward.Normalized() * size, 0.55f + size * 3.2f, light, turn);
        }

        /// <summary>
        /// A rope of light along points: what a lit figure is drawn with, thick enough to be read from up the hill. The light
        /// runs along it when run is on, otherwise all of it keeps the turn.
        /// </summary>
        public void Rope(float radius, ShowLight light, int turn, bool run, params Vec3[] points)
        {
            for (int i = 0; i + 1 < points.Length; i++)
            {
                Shine(light, run ? (turn + i) % LightShowPalette.Chase : turn);
                B.Tube(points[i], points[i + 1], radius, radius, 3, false, false);
            }
        }

        /// <summary>A ring of rope light round axis, from angle a0 to a1 (degrees).</summary>
        public void Hoop(Vec3 middle, Vec3 across, Vec3 up, float rx, float ry, float radius, int pieces, ShowLight light, int turn, bool run, float a0 = 0f, float a1 = 360f)
        {
            var points = new Vec3[pieces + 1];
            for (int i = 0; i <= pieces; i++)
            {
                float a = (a0 + (a1 - a0) * i / pieces) * MathF.PI / 180f;
                points[i] = middle + across * (rx * MathF.Cos(a)) + up * (ry * MathF.Sin(a));
            }
            Rope(radius, light, turn, run, points);
        }

        #endregion

        #region Glow

        /// <summary>A glow in the air.</summary>
        public void Lamp(Vec3 at, float size, ShowLight light, int turn) => Mark(LampNames, at, size, light, turn);

        /// <summary>A pool of light on the snow round a place on it.</summary>
        public void Pool(float x, float z, float radius, ShowLight light, int turn) => Mark(PoolNames, new Vec3(x, 0f, z), radius, light, turn);

        // Drawn as a triangle of its own part, so that it is moved, turned and scaled like everything else; Finish reads it back
        private void Mark(string[] names, Vec3 at, float size, ShowLight light, int turn)
        {
            int cell = LightShowPalette.Cell(light, turn);
            B.Paint(names[cell], ArtColor.Black);
            B.Triangle(at, at + new Vec3(size, 0f, 0f), at + new Vec3(0f, size, 0f), new Vec3(0f, 0f, 1f));
        }

        #endregion

        #region Shapes

        /// <summary>An egg, lumpy when rough: clipped hedge, snow, a head.</summary>
        public void Blob(ShowPaint paint, float x, float y, float z, float rx, float ry, float rz, int detail = 1, float rough = 0f, int seed = 1)
        {
            Paint(paint);
            // What is smaller than a football is a lump, on a phone all but the big ones are
            detail = Math.Min(detail, MathF.Max(rx, MathF.Max(ry, rz)) < (Light ? 0.6f : 0.3f) ? 0 : Light ? 1 : 2);
            B.Push().Translate(x, y, z).Scale(rx, ry, rz).Ball(1f, detail, rough, seed);
            B.Pop();
        }

        /// <summary>Hedge with its strings of lights.</summary>
        public void Bush(ShowPaint paint, float x, float y, float z, float rx, float ry, float rz, ShowLight[] colors, float turns, int bulbs, int seed, float size = 0.11f)
        {
            Blob(paint, x, y, z, rx, ry, rz, 1, 0.07f, seed);
            B.Push().Translate(x, y, z);
            Wrap(rx, ry, rz, turns, bulbs, size, colors);
            B.Pop();
        }

        public void Limb(ShowPaint paint, Vec3 from, Vec3 to, float r0, float r1, int sides = 6)
        {
            Paint(paint);
            B.Tube(from, to, r0, r1, Light && sides > 5 ? sides - 2 : sides);
        }

        public void Block(ShowPaint paint, float x, float y, float z, float w, float h, float d)
        {
            Paint(paint);
            B.Push().Translate(x, y, z).Box(w, h, d);
            B.Pop();
        }

        /// <summary>A striped pole from one place to another: a candy cane's, an arch's.</summary>
        public void Stripes(Vec3 from, Vec3 to, float radius, int bands, int sides, ShowPaint one, ShowPaint two, int first = 0)
        {
            for (int i = 0; i < bands; i++)
            {
                Paint(((i + first) & 1) == 0 ? one : two);
                B.Tube(Vec3.Lerp(from, to, i / (float)bands), Vec3.Lerp(from, to, (i + 1f) / bands), radius, radius, sides, false, i == bands - 1);
            }
        }

        /// <summary>A snowflake flat on the plane of z, of rope light.</summary>
        public void Snowflake(Vec3 middle, float radius, float thick, ShowLight arms, ShowLight tips, int skip = -1)
        {
            for (int arm = 0; arm < 6; arm++)
            {
                if (arm == skip) continue;
                float a = (90f + arm * 60f) * MathF.PI / 180f;
                var d = new Vec3(MathF.Cos(a), MathF.Sin(a), 0f);
                var side = new Vec3(-d.Y, d.X, 0f);
                Rope(thick, arms, 0, true, middle, middle + d * (radius * 0.33f), middle + d * (radius * 0.66f), middle + d * radius);
                foreach (float at in new[] { 0.45f, 0.72f })
                {
                    Vec3 fork = middle + d * (radius * at);
                    float reach = radius * (at < 0.6f ? 0.30f : 0.20f);
                    Rope(thick * 0.85f, tips, at < 0.6f ? 1 : 2, true, fork, fork + (d + side * 0.9f).Normalized() * reach);
                    Rope(thick * 0.85f, tips, at < 0.6f ? 1 : 2, true, fork, fork + (d - side * 0.9f).Normalized() * reach);
                }
                Lamp(middle + d * radius, radius * 0.22f + 0.5f, tips, 3);
            }
            Lamp(middle, radius * 0.55f, arms, 0);
        }

        /// <summary>A five-pointed star that shines, facing both ways along z.</summary>
        public void Star(Vec3 middle, float radius, float deep, ShowLight light, int turn)
        {
            Shine(light, turn);
            Vec3 front = middle - new Vec3(0f, 0f, deep), back = middle + new Vec3(0f, 0f, deep);
            for (int i = 0; i < 10; i++)
            {
                Vec3 a = Point(i), b = Point(i + 1);
                B.Triangle(front, a, b, new Vec3(0f, 0f, -1f));
                B.Triangle(back, a, b, new Vec3(0f, 0f, 1f));
            }

            Vec3 Point(int i)
            {
                float a = (90f + i * 36f) * MathF.PI / 180f, r = i % 2 == 0 ? radius : radius * 0.45f;
                return middle + new Vec3(MathF.Cos(a) * r, MathF.Sin(a) * r, 0f);
            }
        }

        /// <summary>A wrapped gift standing on y = 0 at the current place, its ribbon lit when light is.</summary>
        public void Gift(float w, float h, float d, ShowPaint paper, ShowPaint ribbon, ShowLight glow, bool lit)
        {
            Block(paper, 0f, h * 0.5f, 0f, w, h, d);
            float t = MathF.Max(0.06f, w * 0.05f), band = w * 0.16f;
            if (lit) Shine(glow, LightShowPalette.Breathe);
            else Paint(ribbon);
            B.Push().Translate(0f, h * 0.5f, 0f).Box(band, h + t, d + t);
            B.Pop();
            B.Push().Translate(0f, h * 0.5f, 0f).Box(w + t, h * 0.999f, band);
            B.Pop();

            // The bow: two leaning loops
            for (int side = -1; side <= 1; side += 2)
            {
                var foot = new Vec3(0f, h + t * 0.5f, 0f);
                B.Tube(foot, foot + new Vec3(side * w * 0.26f, w * 0.22f, 0f), w * 0.03f, w * 0.12f, 4);
            }
        }

        #endregion

        #region Letters

        private const int LetterWide = 5, LetterHigh = 7;

        /// <summary>
        /// A line of text in bulbs, facing up the hill (-z), its middle at the origin of the current space. pitch is the space between two
        /// bulbs; the letters breathe together, so that they can be read whatever else runs round them.
        /// </summary>
        public void Letters(string text, float pitch, ShowLight light, int turn = LightShowPalette.Steady, int glowEvery = 9)
        {
            Shine(light, turn);
            float width = (text.Length * (LetterWide + 1) - 1) * pitch, half = pitch * 0.46f;
            int lit = 0;
            for (int i = 0; i < text.Length; i++)
            {
                byte[] rows = Letter(text[i]);
                for (int row = 0; row < LetterHigh; row++)
                {
                    for (int column = 0; column < LetterWide; column++)
                    {
                        if ((rows[row] >> (LetterWide - 1 - column) & 1) == 0) continue;
                        // Seen by one who looks down the hill (+z), +x is on the right
                        var at = new Vec3(-width * 0.5f + (i * (LetterWide + 1) + column + 0.5f) * pitch, (LetterHigh * 0.5f - row - 0.5f) * pitch, 0f);
                        Vec3 l = at - new Vec3(half, 0f, 0f), r = at + new Vec3(half, 0f, 0f), u = at + new Vec3(0f, half, 0f), d = at - new Vec3(0f, half, 0f);
                        B.Triangle(l, u, r, new Vec3(0f, 0f, -1f));
                        B.Triangle(l, r, d, new Vec3(0f, 0f, -1f));
                        if (glowEvery > 0 && lit++ % glowEvery == 0)
                        {
                            Lamp(at, pitch * 2.6f, light, turn);
                            Shine(light, turn);
                        }
                    }
                }
            }
        }

        // Seven rows of five bulbs, the top row first, the left bulb the highest bit
        private static byte[] Letter(char c)
        {
            switch (c)
            {
                case 'A': return new byte[] { 14, 17, 17, 31, 17, 17, 17 };
                case 'C': return new byte[] { 14, 17, 16, 16, 16, 17, 14 };
                case 'D': return new byte[] { 30, 17, 17, 17, 17, 17, 30 };
                case 'E': return new byte[] { 31, 16, 16, 30, 16, 16, 31 };
                case 'F': return new byte[] { 31, 16, 16, 30, 16, 16, 16 };
                case 'G': return new byte[] { 14, 17, 16, 23, 17, 17, 14 };
                case 'H': return new byte[] { 17, 17, 17, 31, 17, 17, 17 };
                case 'I': return new byte[] { 14, 4, 4, 4, 4, 4, 14 };
                case 'K': return new byte[] { 17, 18, 20, 24, 20, 18, 17 };
                case 'L': return new byte[] { 16, 16, 16, 16, 16, 16, 31 };
                case 'N': return new byte[] { 17, 25, 21, 19, 17, 17, 17 };
                case 'O': return new byte[] { 14, 17, 17, 17, 17, 17, 14 };
                case 'P': return new byte[] { 30, 17, 17, 30, 16, 16, 16 };
                case 'R': return new byte[] { 30, 17, 17, 30, 20, 18, 17 };
                case 'S': return new byte[] { 15, 16, 16, 14, 1, 1, 30 };
                case 'T': return new byte[] { 31, 4, 4, 4, 4, 4, 4 };
                case 'U': return new byte[] { 17, 17, 17, 17, 17, 17, 14 };
                case 'W': return new byte[] { 17, 17, 17, 21, 21, 27, 17 };
                case 'Y': return new byte[] { 17, 17, 10, 4, 4, 4, 4 };
                case '!': return new byte[] { 4, 4, 4, 4, 4, 0, 4 };
                case ' ': return new byte[] { 0, 0, 0, 0, 0, 0, 0 };
                default: throw new ArgumentException("The light show has no bulbs for the letter " + c);
            }
        }

        #endregion

        /// <summary>All of it as one model.</summary>
        public LightShowModel Finish()
        {
            ArtModel built = B.Build();
            int triangles = 0, lamps = 0;
            foreach (ArtPart part in built.Parts)
            {
                if (IsMark(part)) lamps += part.TriangleCount;
                else triangles += part.TriangleCount;
            }

            var model = new LightShowModel
            {
                Vertices = new Vec3[triangles * 3], Normals = new Vec3[triangles * 3], Cells = new byte[triangles], Lamps = new ShowLamp[lamps],
                Min = new Vec3(float.MaxValue, float.MaxValue, float.MaxValue), Max = new Vec3(float.MinValue, float.MinValue, float.MinValue)
            };
            int next = 0, lamp = 0;
            foreach (ArtPart part in built.Parts)
            {
                List<Vec3> v = part.Vertices;
                if (IsMark(part))
                {
                    byte lampCell = byte.Parse(part.Name.Substring(LampPart.Length));
                    bool pool = part.Name.StartsWith(PoolPart, StringComparison.Ordinal);
                    for (int i = 0; i < v.Count; i += 3)
                    {
                        // Which of its other two corners is which is the builder's business: they are as far off
                        float size = MathF.Max((v[i + 1] - v[i]).Length, (v[i + 2] - v[i]).Length);
                        model.Lamps[lamp++] = new ShowLamp { At = MarkAt(v, i), Size = size, Cell = lampCell, OnSnow = pool };
                    }
                    continue;
                }

                byte cell = byte.Parse(part.Name);
                for (int i = 0; i < v.Count; i++)
                {
                    model.Vertices[next] = v[i];
                    model.Normals[next] = part.Normals[i];
                    if (i % 3 == 0) model.Cells[next / 3] = cell;
                    model.Min = new Vec3(MathF.Min(model.Min.X, v[i].X), MathF.Min(model.Min.Y, v[i].Y), MathF.Min(model.Min.Z, v[i].Z));
                    model.Max = new Vec3(MathF.Max(model.Max.X, v[i].X), MathF.Max(model.Max.Y, v[i].Y), MathF.Max(model.Max.Z, v[i].Z));
                    next++;
                }
            }
            return model;
        }

        private static bool IsMark(ArtPart part) => part.Name.StartsWith(LampPart, StringComparison.Ordinal) || part.Name.StartsWith(PoolPart, StringComparison.Ordinal);

        // The corner with the right angle: the only one both others are square to
        private static Vec3 MarkAt(List<Vec3> v, int i)
        {
            for (int k = 0; k < 3; k++)
            {
                Vec3 at = v[i + k], a = v[i + (k + 1) % 3] - at, b = v[i + (k + 2) % 3] - at;
                if (MathF.Abs(Vec3.Dot(a, b)) < 0.2f * a.Length * b.Length) return at;
            }
            return v[i];
        }
    }
}
