using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A snow belt (SnowBeltLayout): a dark rubber belt with cream chevrons that run down the hill between two orange kerbs, snow banked
    /// against its sides, a fat striped arch over it with a board that says HOP ON!, and beside that the little cabin of its motor
    /// with a cog on its wall, a lit window and a windsock on its roof. All of it follows the snow it lies on.
    /// Engine-free: SnowBeltSolid and TerrainGenerator.Belts make the objects.
    /// </summary>
    public static class SnowBeltArt
    {
        /// <summary>What the board says.</summary>
        public const string Words = "HOP ON!";

        public const string OrangePart = "BeltOrange", CreamPart = "BeltCream", DarkPart = "BeltDark", WoodPart = "BeltWood", GlowPart = "BeltGlow";

        /// <summary>The moving part lies at least this far over the snow under it (m).</summary>
        public const float Rise = (float)SnowBelt.Rise;

        /// <summary>Its plates and side slopes end this far under the snow (m), so that no edge stands up to be hit.</summary>
        public const float Under = 0.07f;

        /// <summary>Metres between two rows of the deck's corners.</summary>
        public const float Step = 2f;

        /// <summary>The kerbs stand this high over the belt; they are only drawn (m).</summary>
        public const float Kerb = 0.06f;

        /// <summary>Nothing hangs lower than this over the belt (m).</summary>
        public const float Headroom = 3.7f;

        /// <summary>How thick the arch is, and how high its top stands over the snow (m).</summary>
        public const float ArchRadius = 0.30f, ArchHigh = 6.1f;

        /// <summary>One chevron to this many metres of belt.</summary>
        public const float ChevronLength = 2f;

        /// <summary>The motor cabin's walls: how high over the snow (m).</summary>
        public const float CabinHigh = 2.1f;

        private const float Buried = 0.9f, Cell = 0.23f, BoardHigh = 1.55f;

        private static readonly ArtColor Orange = new ArtColor(1.00f, 0.42f, 0.06f), Cream = new ArtColor(1.00f, 0.93f, 0.72f);
        private static readonly ArtColor Dark = new ArtColor(0.13f, 0.14f, 0.17f), Wood = new ArtColor(0.70f, 0.44f, 0.24f);
        private static readonly ArtColor Glow = new ArtColor(1.00f, 0.80f, 0.42f), Snow = new ArtColor(0.95f, 0.97f, 1.00f);

        /// <summary>A box that is hit: its middle and its size (m), square to the course.</summary>
        public struct Block
        {
            public Vec3 Middle, Size;
        }

        /// <summary>One belt, in the space whose origin was asked for.</summary>
        public sealed class Built
        {
            /// <summary>All that stands still, to look at.</summary>
            public ArtModel Model;

            /// <summary>The moving part to look at: loose triangles, and where their corners lie on the chevrons' picture.</summary>
            public readonly List<Vec3> Belt = new List<Vec3>();
            public readonly List<Vec2> BeltUv = new List<Vec2>();

            /// <summary>What is ridden: the belt with its plates and side slopes, one smooth sheet with shared corners.</summary>
            public Vec3[] Deck;
            public int[] DeckTriangles;

            /// <summary>What is run into: the arch's two posts and the cabin.</summary>
            public readonly List<Block> Blocks = new List<Block>();
        }

        // Metres down the belt of every row of the deck's corners: the end of a plate, the belt, the end of the other plate
        private const int Rows = (int)(SnowBelt.Length / Step) + 3;
        private static double Down(int row) => row == 0 ? -SnowBelt.Lead : row == Rows - 1 ? SnowBelt.Length + SnowBelt.Lead : (row - 1) * Step;

        /// <summary>
        /// Builds a belt. originX and originZ are the course place of the space's origin; ground is the drawn snow's height at a
        /// course (x, z), in that space. light: a little less of everything, for phones.
        /// </summary>
        public static Built Build(in SnowBelt belt, double originX, double originZ, Func<double, double, double> ground, bool light)
        {
            Built built = BuildDeck(in belt, originX, originZ, ground);
            var b = new ModelBuilder("SnowBelt");
            float x = (float)(belt.X - originX), z = (float)(belt.Z - originZ);
            AddSides(b, built);
            AddArch(b, in belt, x, z, originX, originZ, ground, built, light);
            AddCabin(b, in belt, x, z, originX, originZ, ground, built, light);
            built.Model = b.Build();
            return built;
        }

        /// <summary>Only what is ridden, for whoever needs it at once (the start of a run). Build gives the same deck.</summary>
        public static Built BuildDeck(in SnowBelt belt, double originX, double originZ, Func<double, double, double> ground)
        {
            if (ground == null) throw new ArgumentNullException(nameof(ground));
            const double half = SnowBelt.HalfWidth, side = SnowBelt.Skirt;
            SnowBelt at = belt;
            double At(double a, double b) => ground(at.X + a, at.Z + b);

            var left = new double[Rows];
            var right = new double[Rows];
            for (int row = 0; row < Rows; row++)
            {
                double b = Down(row);
                bool plate = row == 0 || row == Rows - 1;
                double l = At(-half, b), r = At(half, b);
                if (plate)
                {
                    // The plate's end is under the snow all the way across, in a hollow too
                    double high = 0;
                    for (int k = 1; k < 4; k++) high = Math.Max(high, l + (r - l) * k / 4 - At(-half + 2 * half * k / 4, b));
                    left[row] = l - Under - high;
                    right[row] = r - Under - high;
                }
                else
                {
                    left[row] = l + Rise;
                    right[row] = r + Rise;
                }
            }

            // Wherever the snow would come through the belt, the rows above and below it are lifted
            for (int row = 1; row < Rows - 2; row++)
            {
                double through = 0;
                for (int i = 0; i <= 4; i++)
                {
                    double t = i / 4.0, b = Down(row) + t * Step;
                    for (int k = 0; k <= 4; k++)
                    {
                        double a = k / 4.0, y = (left[row] + (left[row + 1] - left[row]) * t) * (1 - a) + (right[row] + (right[row + 1] - right[row]) * t) * a;
                        through = Math.Max(through, At(-half + 2 * half * a, b) + 0.75 * Rise - y);
                    }
                }
                left[row] += through;
                right[row] += through;
                left[row + 1] += through;
                right[row + 1] += through;
            }

            var built = new Built { Deck = new Vec3[Rows * 4], DeckTriangles = new int[(Rows - 1) * 3 * 6] };
            for (int row = 0; row < Rows; row++)
            {
                double b = Down(row);
                float z = (float)(at.Z + b - originZ), x = (float)(at.X - originX);
                built.Deck[row * 4] = new Vec3((float)(x - half - side), (float)(At(-half - side, b) - Under), z);
                built.Deck[row * 4 + 1] = new Vec3((float)(x - half), (float)left[row], z);
                built.Deck[row * 4 + 2] = new Vec3((float)(x + half), (float)right[row], z);
                built.Deck[row * 4 + 3] = new Vec3((float)(x + half + side), (float)(At(half + side, b) - Under), z);
            }

            int n = 0;
            for (int row = 0; row + 1 < Rows; row++)
            {
                for (int k = 0; k < 3; k++)
                {
                    int p = row * 4 + k, q = p + 4;
                    built.DeckTriangles[n++] = p;
                    built.DeckTriangles[n++] = q;
                    built.DeckTriangles[n++] = p + 1;
                    built.DeckTriangles[n++] = p + 1;
                    built.DeckTriangles[n++] = q;
                    built.DeckTriangles[n++] = q + 1;
                }
                if (row == 0 || row == Rows - 2) continue;

                Vec3 a = built.Deck[row * 4 + 1], c = built.Deck[row * 4 + 2], d = built.Deck[row * 4 + 5], e = built.Deck[row * 4 + 6];
                float v0 = (float)Down(row) / ChevronLength, v1 = (float)Down(row + 1) / ChevronLength;
                built.Belt.AddRange(new[] { a, d, c, c, d, e });
                built.BeltUv.AddRange(new[] { new Vec2(0f, v0), new Vec2(0f, v1), new Vec2(1f, v0), new Vec2(1f, v0), new Vec2(0f, v1), new Vec2(1f, v1) });
            }
            return built;
        }

        // The banked snow along both sides, the kerbs, and the plates with a roller each
        private static void AddSides(ModelBuilder b, Built built)
        {
            Vec3[] deck = built.Deck;
            const float wide = 0.13f;
            for (int row = 0; row + 1 < Rows; row++)
            {
                int p = row * 4, q = p + 4;
                b.Paint(GroundScatter.SnowPart, Snow);
                Sheet(b, deck[p], deck[q], deck[q + 1], deck[p + 1]);
                Sheet(b, deck[p + 2], deck[q + 2], deck[q + 3], deck[p + 3]);

                bool plate = row == 0 || row == Rows - 2;
                if (plate)
                {
                    b.Paint(DarkPart, Dark, 0.35f);
                    Sheet(b, deck[p + 1], deck[q + 1], deck[q + 2], deck[p + 2]);
                    continue;
                }
                b.Paint(OrangePart, Orange, Orange.Scaled(0.10f));
                for (int side = 0; side < 2; side++)
                {
                    // Peaked, so that it has a lit face from either side
                    Vec3 from = deck[p + 1 + side], to = deck[q + 1 + side], up = new Vec3(0f, Kerb, 0f), out1 = new Vec3(wide, 0.005f, 0f), in1 = new Vec3(-wide, 0.005f, 0f);
                    Sheet(b, from + in1, to + in1, to + up, from + up);
                    Sheet(b, from + up, to + up, to + out1, from + out1);
                }
            }

            b.Paint(CreamPart, Cream, Cream.Scaled(0.15f));
            for (int end = 0; end < 2; end++)
            {
                int p = (end == 0 ? 1 : Rows - 2) * 4;
                Vec3 lift = new Vec3(0f, -0.045f, 0f);
                b.Tube(deck[p + 1] + lift, deck[p + 2] + lift, 0.07f, 0.07f, 6, false, false);
            }
        }

        // Four corners in order round it, seen from above
        private static void Sheet(ModelBuilder b, Vec3 p, Vec3 q, Vec3 r, Vec3 s)
        {
            b.Triangle(p, q, r, Vec3.Up);
            b.Triangle(p, r, s, Vec3.Up);
        }

        #region The arch

        // Its line from the left foot (0) over the top (1) to the right foot (2), over the snow's middle height
        private static Vec3 ArchLine(float t)
        {
            float side = t < 1f ? -1f : 1f, up = t < 1f ? t : 2f - t;
            const float shoulder = 0.55f, straight = 3.6f;
            if (up < shoulder) return new Vec3(side * (float)SnowBelt.PostAcross, straight * up / shoulder, 0f);
            float round = (up - shoulder) / (1f - shoulder) * MathF.PI * 0.5f;
            return new Vec3(side * (float)SnowBelt.PostAcross * MathF.Cos(round), straight + (ArchHigh - ArchRadius - straight) * MathF.Sin(round), 0f);
        }

        private static void AddArch(ModelBuilder b, in SnowBelt belt, float x, float z, double originX, double originZ, Func<double, double, double> ground, Built built, bool light)
        {
            double course = belt.Z + belt.Arch;
            float at = z + (float)belt.Arch;
            float left = (float)ground(belt.X - SnowBelt.PostAcross, course), right = (float)ground(belt.X + SnowBelt.PostAcross, course);
            float y = Math.Max(left, right);

            // A fat soft tube in stripes, its feet deep in the snow
            int sides = light ? 6 : 8, pieces = light ? 12 : 16;
            Vec3 foot = new Vec3(x, y, at);
            for (int i = 0; i < pieces; i++)
            {
                if ((i & 1) == 0 == i < pieces / 2) b.Paint(OrangePart, Orange, Orange.Scaled(0.10f));
                else b.Paint(CreamPart, Cream, Cream.Scaled(0.15f));
                b.Tube(foot + ArchLine(2f * i / pieces), foot + ArchLine(2f * (i + 1) / pieces), ArchRadius, ArchRadius, sides, false, false);
            }
            b.Paint(DarkPart, Dark, 0.35f);
            for (int side = -1; side <= 1; side += 2)
            {
                float low = side < 0 ? left : right, post = x + side * (float)SnowBelt.PostAcross;
                b.Tube(new Vec3(post, low - Buried, at), new Vec3(post, y + 0.35f, at), ArchRadius + 0.07f, ArchRadius + 0.07f, sides, false, true);
                built.Blocks.Add(new Block
                {
                    Middle = new Vec3(post, 0.5f * (low - Buried + y + 3.2f), at),
                    Size = new Vec3(2f * ArchRadius, y + 3.2f - low + Buried, 2f * ArchRadius)
                });
            }

            // The board: dark with cream letters, as the belt, in an orange frame, before the arch, to be read by who comes down the hill
            float middle = y + Headroom + 0.12f + 0.5f * BoardHigh, wide = PropArt.TextWidth(Words, Cell) + 0.5f, before = at - ArchRadius - 0.10f;
            b.Paint(OrangePart, Orange, Orange.Scaled(0.10f));
            b.Push().Translate(x, middle, before).Box(wide + 0.2f, BoardHigh + 0.2f, 0.16f).Pop();
            b.Paint(DarkPart, Dark, 0.35f);
            b.Push().Translate(x, middle, before).Box(wide, BoardHigh, 0.24f).Pop();
            b.Paint(CreamPart, Cream, Cream.Scaled(0.15f));
            b.Push().Translate(x, middle, before);
            PropArt.BlockText(b, Words, Cell, -0.12f - PropArt.DecalLift);
            b.Pop();
        }

        #endregion

        #region The motor cabin

        private static void AddCabin(ModelBuilder b, in SnowBelt belt, float x, float z, double originX, double originZ, Func<double, double, double> ground, Built built, bool light)
        {
            const float half = (float)SnowBelt.CabinHalf, over = 0.28f, eave = CabinHigh, ridge = CabinHigh + 0.85f;
            double across = belt.X + belt.Side * SnowBelt.CabinAcross, down = belt.Z + belt.Cabin;
            double low = double.MaxValue, high = double.MinValue;
            for (int i = -1; i <= 1; i++)
            {
                for (int k = -1; k <= 1; k++)
                {
                    double h = ground(across + i * half, down + k * half);
                    low = Math.Min(low, h);
                    high = Math.Max(high, h);
                }
            }

            // From here on in the cabin's own space: the snow at y = 0, up the hill -z, the belt toward -Side x
            float floor = (float)high, deep = (float)(high - low) + 0.5f, toBelt = -belt.Side;
            b.Push().Translate((float)(across - originX), floor, (float)(down - originZ));
            built.Blocks.Add(new Block
            {
                Middle = new Vec3((float)(across - originX), floor + 0.5f * (2.6f - deep), (float)(down - originZ)),
                Size = new Vec3(2f * half, 2.6f + deep, 2f * half)
            });

            b.Paint(WoodPart, Wood).Texture(ArtTexture.Wood);
            b.Push().Translate(0f, 0.5f * (eave - deep), 0f).Sleeve(2f * half, eave + deep, 2f * half).Pop();
            for (int end = -1; end <= 1; end += 2)
            {
                b.Triangle(new Vec3(-half, eave, end * half), new Vec3(half, eave, end * half), new Vec3(0f, ridge, end * half), new Vec3(0f, 0f, end));
            }

            // Two slabs of snow for a roof, a dark board under each
            float slope = MathF.Sqrt((half + over) * (half + over) + (ridge - eave) * (ridge - eave) * (half + over) / half * (half + over) / half);
            float lean = MathF.Atan2(ridge - eave, half) * (180f / MathF.PI);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(0f, ridge, 0f).RotateZ(-side * lean).Translate(side * slope * 0.5f, 0f, 0f);
                b.Paint(DarkPart, Dark, 0.35f);
                b.Push().Translate(0f, 0.03f, 0f).Box(slope, 0.07f, 2f * (half + over)).Pop();
                b.Paint(GroundScatter.SnowPart, Snow);
                b.Push().Translate(0f, 0.06f, 0f).TaperedBox(slope + 0.1f, 2f * (half + over) + 0.1f, 0.24f, slope - 0.12f, 2f * (half + over) - 0.12f).Pop();
                b.Pop();
            }

            // A door up the hill, a lit window over it to the belt
            b.Paint(OrangePart, Orange, Orange.Scaled(0.10f));
            b.Push().Translate(0f, 0.85f, -half - 0.02f).Box(0.86f, 1.7f, 0.08f).Pop();
            b.Paint(GlowPart, Glow, Glow.Scaled(0.75f));
            b.Push().Translate(0f, 1.25f, -half - 0.07f).Box(0.42f, 0.42f, 0.03f).Pop();
            b.Push().Translate(toBelt * (half + 0.02f), 1.55f, 0.28f).Box(0.05f, 0.6f, 0.6f).Pop();
            b.Paint(CreamPart, Cream, Cream.Scaled(0.15f));
            b.Push().Translate(toBelt * (half + 0.03f), 1.55f, 0.28f).Box(0.06f, 0.05f, 0.7f).Pop();
            b.Push().Translate(toBelt * (half + 0.03f), 1.55f, 0.28f).Box(0.06f, 0.7f, 0.05f).Pop();

            // The motor's cog on the wall beside the belt
            var hub = new Vec3(toBelt * (half + 0.02f), 0.62f, -0.12f);
            Vec3 face = new Vec3(toBelt * 0.10f, 0f, 0f);
            b.Paint(OrangePart, Orange, Orange.Scaled(0.10f));
            b.Tube(hub, hub + face, 0.42f, 0.42f, light ? 8 : 12, false, true);
            int teeth = light ? 6 : 8;
            for (int i = 0; i < teeth; i++)
            {
                b.Push().Translate(hub.X + face.X * 0.5f, hub.Y, hub.Z).RotateX(360f * i / teeth).Translate(0f, 0.47f, 0f).Box(0.10f, 0.20f, 0.17f).Pop();
            }
            b.Paint(DarkPart, Dark, 0.35f);
            b.Tube(hub + face, hub + face * 1.4f, 0.16f, 0.12f, 6, false, true);

            // The windsock on the roof: it blows down the hill, and hangs a little
            const float mast = 5.4f;
            b.Paint(CreamPart, Cream, Cream.Scaled(0.15f));
            b.Tube(new Vec3(0f, ridge - 0.1f, half * 0.6f), new Vec3(0f, mast, half * 0.6f), 0.05f, 0.04f, 5, false, true);
            Vec3 from = new Vec3(0f, mast - 0.25f, half * 0.6f + 0.05f);
            const int rings = 5;
            for (int i = 0; i < rings; i++)
            {
                if ((i & 1) == 0) b.Paint(OrangePart, Orange, Orange.Scaled(0.10f));
                else b.Paint(CreamPart, Cream, Cream.Scaled(0.15f));
                Vec3 to = from + new Vec3(belt.Side * 0.10f, -0.05f - 0.045f * i, 0.36f);
                b.Tube(from, to, 0.27f - 0.032f * i, 0.27f - 0.032f * (i + 1), light ? 6 : 8, i == 0, i == rings - 1);
                from = to;
            }
            b.Pop();
        }

        #endregion

        #region The chevrons

        /// <summary>
        /// The picture on the belt, size x size colours, row 0 the furthest up the hill: dark rubber with ribs across it and one cream chevron
        /// that points down the hill. It repeats down the belt, and lies once across it.
        /// </summary>
        public static ArtColor[] Chevrons(int size)
        {
            var picture = new ArtColor[size * size];
            const float arm = 0.75f, thick = 0.30f, edge = 0.04f;
            for (int row = 0; row < size; row++)
            {
                for (int column = 0; column < size; column++)
                {
                    float u = (column + 0.5f) / size, v = (row + 0.5f) / size, off = MathF.Abs(u - 0.5f);

                    // How far this place is down the hill of the chevron's upper edge, round and round
                    float along = v - (0.86f - thick - arm * off * 2f);
                    along -= MathF.Floor(along);
                    float inside = Math.Min(along, thick - along), ends = 0.42f - off;
                    float cream = Math.Clamp(Math.Min(inside, ends) / edge + 0.5f, 0f, 1f);

                    float rib = v * 8f - MathF.Floor(v * 8f) < 0.3f ? 0.75f : 1f;
                    ArtColor rubber = Dark.Scaled(1.25f * rib), paint = Cream.Scaled(0.94f + 0.06f * rib);
                    picture[row * size + column] = new ArtColor(rubber.R + (paint.R - rubber.R) * cream, rubber.G + (paint.G - rubber.G) * cream,
                        rubber.B + (paint.B - rubber.B) * cream);
                }
            }
            return picture;
        }

        #endregion
    }
}
