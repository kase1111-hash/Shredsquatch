using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The boulders of the boulder field (BoulderFieldLayout.RocksInRect): blocks the ice carried down and
    /// left, chiselled flat on a few sides, half sunk in the snow, in three greys of stone with snow lying
    /// on whatever faces the sky. Great blocks of two pieces, waist-high ones, and
    /// small stones. Each family's shapes are made once, a metre in radius and a metre high, and stamped
    /// into a chunk's model turned, stretched and let into the snow at each place. What lies under the snow is
    /// never drawn. Merged: one part to a colour. Engine-free.
    /// </summary>
    public static class BoulderArt
    {
        /// <summary>Part names: three stones, and their snow in the terrain's own snow (GroundScatter.SnowPart).</summary>
        public const string StonePart = "BoulderStone";
        public const string DarkPart = "BoulderStoneDark";
        public const string PalePart = "BoulderStonePale";
        public const string SnowPart = GroundScatter.SnowPart;

        /// <summary>A boulder this big across (radius, m) or bigger is one of the great blocks.</summary>
        public const double GreatFrom = 1.8;

        /// <summary>From this radius (m) on a boulder is finely cut.</summary>
        public const double FineFrom = 1.3;

        /// <summary>Triangles of all the boulders of a chunk at most, on the full and the light quality.</summary>
        public const int MaxTriangles = 23000, LightMaxTriangles = 14500;

        /// <summary>Boulders stamped in one step of a chunk's build.</summary>
        public const int RocksPerStep = 60;

        /// <summary>How far a boulder reaches down into the snow, in radii: enough on the steepest bank.</summary>
        public const float Sunk = 0.42f;

        // What lies wholly below this many radii under the snow is never seen, on the slope boulders stand on
        private const float Hidden = 0.27f;

        private static readonly ArtColor StoneColor = new ArtColor(0.44f, 0.42f, 0.41f);
        private static readonly ArtColor DarkColor = new ArtColor(0.32f, 0.31f, 0.33f);
        private static readonly ArtColor PaleColor = new ArtColor(0.57f, 0.53f, 0.48f);
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);

        // One shape: its corners, three to a triangle, and which of those triangles hold snow
        private sealed class Shape
        {
            public Vec3[] Corners;
            public bool[] Snowy;
            public int Triangles => Snowy.Length;
        }

        private enum Family
        {
            Great = 0,      // two pieces, the first finely cut
            Middle = 1,     // one finely cut piece; the great ones of the light build too
            Pair = 2,       // two rough pieces: the lesser solid ones, and every third small stone
            Single = 3      // one rough piece: the small stones, and every solid one under a great one's size in the light build
        }

        private const int Families = 4;

        // Built on first use and never changed
        private static Shape[][] _shapes;

        private static Shape ShapeOf(in BoulderRock rock, bool light)
        {
            Shape[][] shapes = _shapes;
            if (shapes == null)
            {
                shapes = new Shape[Families][];
                for (int f = 0; f < shapes.Length; f++)
                {
                    shapes[f] = new Shape[BoulderFieldLayout.Variants];
                    for (int v = 0; v < shapes[f].Length; v++) shapes[f][v] = Make((Family)f, v);
                }
                _shapes = shapes;
            }

            Family family;
            if (rock.Radius >= GreatFrom) family = light ? Family.Middle : Family.Great;
            else if (light) family = Family.Single;
            else if (rock.Radius >= FineFrom) family = Family.Middle;
            else family = rock.Solid || rock.Variant % 3 == 0 ? Family.Pair : Family.Single;
            return shapes[(int)family][rock.Variant % BoulderFieldLayout.Variants];
        }

        /// <summary>How many triangles a boulder is drawn with.</summary>
        public static int TrianglesOf(in BoulderRock rock, bool light) => ShapeOf(in rock, light).Triangles;

        // A shape of a family: balls pushed out of round and cut flat, then only what stands over the snow
        private static Shape Make(Family family, int variant)
        {
            var random = new ArtRandom(6151 + (int)family * 911 + variant * 131);
            var corners = new List<Vec3>();
            switch (family)
            {
                case Family.Great:
                    Lump(corners, ref random, Vec3.Zero, 1f, 1f, 1);
                    Beside(corners, ref random, 0.55f, 0.6f);
                    break;
                case Family.Middle:
                    Lump(corners, ref random, Vec3.Zero, 1f, 1f, 1);
                    break;
                case Family.Pair:
                    Lump(corners, ref random, Vec3.Zero, 1f, 1f, 0);
                    Beside(corners, ref random, 0.6f, 0.5f);
                    break;
                default:
                    Lump(corners, ref random, Vec3.Zero, 1f, 1f, 0);
                    break;
            }

            // As wide as its radius and as high as its height, whatever the cuts left of it
            float reach = 0f, top = 0f;
            foreach (Vec3 c in corners)
            {
                reach = Math.Max(reach, MathF.Sqrt(c.X * c.X + c.Z * c.Z));
                top = Math.Max(top, c.Y);
            }

            var kept = new List<Vec3>();
            var snowy = new List<bool>();
            for (int t = 0; t < corners.Count; t += 3)
            {
                Vec3 a = Fit(corners[t], reach, top), b = Fit(corners[t + 1], reach, top), c = Fit(corners[t + 2], reach, top);
                if (Math.Max(a.Y, Math.Max(b.Y, c.Y)) < -Hidden) continue;
                kept.Add(a);
                kept.Add(b);
                kept.Add(c);
                snowy.Add(Vec3.Cross(b - a, c - a).Normalized().Y > 0.74f);
            }
            return new Shape { Corners = kept.ToArray(), Snowy = snowy.ToArray() };
        }

        // A lesser rough piece leaning on the first, off to one side
        private static void Beside(List<Vec3> corners, ref ArtRandom random, float off, float radius)
        {
            float side = random.Range(0f, 360f) * (MathF.PI / 180f);
            Lump(corners, ref random, new Vec3(MathF.Sin(side) * off, -0.1f, MathF.Cos(side) * off), radius, radius * 1.1f, 0);
        }

        private static Vec3 Fit(Vec3 p, float reach, float top)
        {
            // Below the snow it goes straight down to Sunk, so no light shows under it
            float y = p.Y / top;
            return new Vec3(p.X / reach, Math.Max(y, -Sunk), p.Z / reach);
        }

        // One rough ball with flats cut on it, centred a little over the snow
        private static void Lump(List<Vec3> corners, ref ArtRandom random, Vec3 at, float radius, float high, int detail)
        {
            ArtModel ball = new ModelBuilder("Lump").Ball(1f, detail, 0.17f, random.Range(0, 99999)).Build();

            const int cuts = 5;
            var normals = new Vec3[cuts];
            var depths = new float[cuts];
            for (int i = 0; i < cuts; i++)
            {
                float around = (i * 72f + random.Range(-24f, 24f)) * (MathF.PI / 180f);
                normals[i] = i == 0
                    ? new Vec3(random.Range(-0.3f, 0.3f), 1f, random.Range(-0.3f, 0.3f)).Normalized()
                    : new Vec3(MathF.Sin(around), random.Range(-0.1f, 0.5f), MathF.Cos(around)).Normalized();
                depths[i] = random.Range(0.62f, 0.86f);
            }
            float wide = random.Range(0.72f, 1f), lift = 0.18f;

            foreach (Vec3 v in ball.Parts[0].Vertices)
            {
                Vec3 p = v;
                for (int i = 0; i < cuts; i++)
                {
                    float over = Vec3.Dot(p, normals[i]) - depths[i];
                    if (over > 0f) p = p - normals[i] * over;
                }
                corners.Add(new Vec3(p.X * radius * wide, (p.Y + lift) * high, p.Z * radius) + at);
            }
        }

        /// <summary>
        /// A chunk's boulders, RocksPerStep of them at a time: call Step until Done. ground gives
        /// the snow's height (chunk-local) at a course x and z. The light build draws simpler shapes. Past the
        /// budget the last of the small stones are left out, never a solid boulder.
        /// </summary>
        public sealed class ChunkBuild
        {
            private readonly IReadOnlyList<BoulderRock> _rocks;
            private readonly double _originX, _originZ;
            private readonly Func<double, double, float> _ground;
            private readonly bool _light;
            private readonly ArtPart[] _tall, _low;     // the three stones and the snow of each model
            private int _next, _triangles;
            private bool _smallTurn;

            /// <summary>True once Model is ready.</summary>
            public bool Done { get; private set; }

            /// <summary>
            /// The boulders tall enough to throw a shadow that reads (FineFrom and up), and the rest, in the
            /// chunk's own frame. The light build throws none: all of them are in Low, and Tall is empty.
            /// </summary>
            public ArtModel Tall { get; } = new ArtModel { Name = "Boulders" };
            public ArtModel Low { get; } = new ArtModel { Name = "BouldersLow" };

            public ChunkBuild(IReadOnlyList<BoulderRock> rocks, double originX, double originZ, Func<double, double, float> ground, bool light)
            {
                _rocks = rocks;
                _originX = originX;
                _originZ = originZ;
                _ground = ground;
                _light = light;

                _tall = PartsOf(Tall);
                _low = PartsOf(Low);
            }

            private static ArtPart[] PartsOf(ArtModel model)
            {
                var parts = new[]
                {
                    Part(StonePart, StoneColor, 0.1f, ArtTexture.Rock), Part(DarkPart, DarkColor, 0.1f, ArtTexture.Rock),
                    Part(PalePart, PaleColor, 0.1f, ArtTexture.Rock), Part(SnowPart, SnowColor, 0.3f, ArtTexture.None)
                };
                model.Parts.AddRange(parts);
                return parts;
            }

            private static ArtPart Part(string name, ArtColor color, float smoothness, ArtTexture texture)
            {
                return new ArtPart { Name = name, Color = color, Emission = ArtColor.Black, Smoothness = smoothness, Texture = texture };
            }

            /// <summary>Stamps the next few boulders, the solid ones first; nothing once Done.</summary>
            public void Step()
            {
                if (Done) return;

                int budget = _light ? LightMaxTriangles : MaxTriangles, stamped = 0;
                while (stamped < RocksPerStep)
                {
                    if (_next >= _rocks.Count)
                    {
                        if (_smallTurn)
                        {
                            Done = true;
                            return;
                        }
                        _smallTurn = true;
                        _next = 0;
                        continue;
                    }

                    BoulderRock rock = _rocks[_next++];
                    if (rock.Solid == _smallTurn) continue;
                    Shape shape = ShapeOf(in rock, _light);
                    if (_smallTurn && _triangles + shape.Triangles > budget) continue;
                    Stamp(in rock, shape);
                    stamped++;
                }
            }

            private void Stamp(in BoulderRock rock, Shape shape)
            {
                float r = (float)rock.Radius, h = (float)rock.Height;
                float cos = MathF.Cos(rock.Yaw * (MathF.PI / 180f)), sin = MathF.Sin(rock.Yaw * (MathF.PI / 180f));
                var at = new Vec3((float)(rock.X - _originX), _ground(rock.X, rock.Z), (float)(rock.Z - _originZ));
                ArtPart[] parts = !_light && rock.Radius >= FineFrom ? _tall : _low;
                ArtPart stone = parts[rock.Variant % 7 < 3 ? 0 : (rock.Variant % 7 < 5 ? 1 : 2)], snow = parts[3];

                for (int t = 0; t < shape.Triangles; t++)
                {
                    Vec3 a = Place(shape.Corners[t * 3], r, h, cos, sin, at);
                    Vec3 b = Place(shape.Corners[t * 3 + 1], r, h, cos, sin, at);
                    Vec3 c = Place(shape.Corners[t * 3 + 2], r, h, cos, sin, at);
                    Vec3 normal = Vec3.Cross(b - a, c - a);
                    if (normal.Length < 1e-8f) continue;
                    normal = normal.Normalized();

                    ArtPart part = shape.Snowy[t] ? snow : stone;
                    part.Vertices.Add(a);
                    part.Vertices.Add(b);
                    part.Vertices.Add(c);
                    part.Normals.Add(normal);
                    part.Normals.Add(normal);
                    part.Normals.Add(normal);
                    _triangles++;
                }
            }

            // A corner over the snow keeps to the boulder's height, one under it goes down by its radius
            private static Vec3 Place(Vec3 p, float r, float h, float cos, float sin, Vec3 at)
            {
                float x = p.X * r, z = p.Z * r;
                return new Vec3(at.X + x * cos + z * sin, at.Y + p.Y * (p.Y > 0f ? h : Math.Max(h, r)), at.Z + z * cos - x * sin);
            }
        }
    }
}
