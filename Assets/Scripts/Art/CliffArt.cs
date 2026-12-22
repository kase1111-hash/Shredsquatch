using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The loose rock round a cliff jump, whose face is RockFaceArt's: two short bands of broken
    /// ledges on the sides of the table above, outcrops beside the lip and boulders out on the
    /// table's shoulders (upright, fractured blocks of the face's own grey with snow on top),
    /// slabs fallen from the face lying in the snow below it, and the orange-and-black hazard
    /// poles that mark the lip.
    ///
    /// The cliff's own lane (its core, where riders go over and land) stays clean snow. The rock
    /// above the lip is solid: BuildRocks hands back a box for each piece (RockCollider), which
    /// the generator turns into a collider tagged Rock, so riding into it beside the lane is
    /// riding into rock. Nothing solid of it stands below the lip, where riders launched at up to
    /// 45 degrees off the lane come down: the fallen slabs there lie flush with the snow
    /// (FlushHeight) and the board rides over them. The rock of one chunk is one model in the
    /// chunk's own space, a piece belonging to the chunk its centre stands in, and every piece
    /// depends only on the seed and its cliff, so a cliff split between chunks is built the same
    /// whichever loads first.
    /// </summary>
    public static class CliffArt
    {
        /// <summary>Part names. Snow on the rock is GroundScatter.SnowPart, so it is drawn with the terrain's snow.</summary>
        public const string RockPart = "CliffRock";
        public const string HazardOrangePart = "HazardOrange";
        public const string HazardBlackPart = "HazardBlack";

        /// <summary>Rock keeps at least this far outside the cliff's core (its lane), measured across the slope.</summary>
        public const float LaneMargin = 1.5f;

        /// <summary>Solid rock (and its collider) ends at least this far above the lip, so the landing stays clear.</summary>
        public const float LipClearance = 0.8f;

        /// <summary>The fallen slabs below the lip stand no higher than this above the snow.</summary>
        public const float FlushHeight = 0.3f;

        /// <summary>Hazard pole height above the snow.</summary>
        public const float PoleHeight = 2.55f;

        public const int SaltRocks = 0x5A1B;

        private const float Sink = 0.4f;            // rock reaches this far into the snow
        private const int SlabCorners = 6;
        private const float RockSmoothness = 0.12f;

        // A collider is the piece's bounding box on the snow, pulled in a little at the sides
        // (rock is more ragged than a box) and reaching no deeper than this into the snow
        private const float ColliderShrink = 0.85f;
        private const float ColliderSink = 0.4f;

        // The grey of the mountain's other boulders (ArtLibrary's rock greys), and their snow
        private static readonly ArtColor RockColor = new ArtColor(0.53f, 0.54f, 0.59f);
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor HazardOrange = new ArtColor(1.00f, 0.42f, 0.06f);
        private static readonly ArtColor HazardBlack = new ArtColor(0.07f, 0.07f, 0.08f);

        public enum RockKind
        {
            Ledge,      // a broken slab of a band on the table, snow on most tops (solid)
            Outcrop,    // a big stack of blocks beside the lip, snow on its top (solid)
            Boulder,    // a stack of blocks out on the table's shoulders, snow on its top (solid)
            Stratum     // a slab fallen from the face, lying flush in the snow below it (not solid)
        }

        /// <summary>One piece of a cliff's rock, in world space.</summary>
        public struct Rock
        {
            public RockKind Kind;
            public double X;
            public double Z;

            /// <summary>Slabs: half size across and along the slope (before Yaw). Stacks: radius in HalfWidth.</summary>
            public float HalfWidth;
            public float HalfDepth;

            /// <summary>Slabs: how far the top stands above the snow. Stacks: height squash.</summary>
            public float Thickness;

            public float Yaw;
            public bool SnowTop;
            public int Seed;

            /// <summary>Solid pieces stand above the lip and get a collider; strata lie flush and do not.</summary>
            public bool Solid => Kind != RockKind.Stratum;

            /// <summary>How far the piece reaches from its centre across the slope (x), whatever its turn.</summary>
            public float ReachX
            {
                get
                {
                    float yaw = Yaw * (MathF.PI / 180f);
                    if (IsSlab(Kind))
                    {
                        return HalfWidth * MathF.Abs(MathF.Cos(yaw)) + HalfDepth * MathF.Abs(MathF.Sin(yaw));
                    }
                    return HalfWidth * RoundStretch * (1f + RoundRoughness);
                }
            }

            /// <summary>
            /// How far the piece and its collider reach from its centre down the slope (z),
            /// whatever its turn: a stack's box reaches further than its blocks at the corners.
            /// </summary>
            public float ReachZ
            {
                get
                {
                    float yaw = Yaw * (MathF.PI / 180f);
                    if (IsSlab(Kind))
                    {
                        return HalfWidth * MathF.Abs(MathF.Sin(yaw)) + HalfDepth * MathF.Abs(MathF.Cos(yaw));
                    }
                    return HalfWidth * (1f + RoundRoughness) * ColliderShrink * MathF.Sqrt(RoundStretch * RoundStretch + 1f);
                }
            }
        }

        /// <summary>
        /// The collider of one solid piece of rock, in the chunk's own space: a box with its
        /// centre, its half size along its own axes and its turn (its up and forward, at right
        /// angles; right is Cross(Up, Forward), as Unity's LookRotation(Forward, Up) has it).
        /// </summary>
        public struct RockCollider
        {
            public Vec3 Centre;
            public Vec3 HalfSize;
            public Vec3 Up;
            public Vec3 Forward;

            public Vec3 Right => Vec3.Cross(Up, Forward);

            /// <summary>One of the box's eight corners: sx, sy and sz are each -1 or +1.</summary>
            public Vec3 Corner(int sx, int sy, int sz)
            {
                return Centre + Right * (sx * HalfSize.X) + Up * (sy * HalfSize.Y) + Forward * (sz * HalfSize.Z);
            }
        }

        // A stack's blocks reach no further than its radius stretched this much across and roughened this much
        private const float RoundStretch = 1.3f;
        private const float RoundRoughness = 0.28f;

        private static bool IsSlab(RockKind kind) => kind == RockKind.Ledge || kind == RockKind.Stratum;

        #region Plan

        /// <summary>How one row of slabs is laid: its pieces' sizes, how high they stand and the gaps between them.</summary>
        private struct RowStyle
        {
            public RockKind Kind;
            public float HalfWidthMin, HalfWidthMax;
            public float HalfDepthMin, HalfDepthMax;
            public float ThicknessMin, ThicknessMax;
            public float YawMax;
            public float GapMin, GapMax;    // edge to edge across the slope; below zero the slabs overlap
            public float SnowChance;
        }

        // The short bands on the table's sides
        private static readonly RowStyle TableBand = new RowStyle
        {
            Kind = RockKind.Ledge,
            HalfWidthMin = 1.8f, HalfWidthMax = 3.2f,
            HalfDepthMin = 1.2f, HalfDepthMax = 2.0f,
            ThicknessMin = 0.9f, ThicknessMax = 1.6f,
            YawMax = 8f,
            GapMin = -1.0f, GapMax = 0.3f,
            SnowChance = 0.75f
        };

        // Slabs fallen from the face: broken small, turned every way, sparser than the rubble above them
        private static readonly RowStyle Fallen = new RowStyle
        {
            Kind = RockKind.Stratum,
            HalfWidthMin = 0.5f, HalfWidthMax = 1.5f,
            HalfDepthMin = 0.4f, HalfDepthMax = 1.0f,
            ThicknessMin = 0.12f, ThicknessMax = 0.26f,
            YawMax = 80f,
            GapMin = 0.2f, GapMax = 4.5f,
            SnowChance = 0.35f
        };

        /// <summary>
        /// Adds the rock pieces of cliff (i, j) to output and returns how many. Always the same
        /// pieces for the same seed and cliff. Solid pieces (Rock.Solid) all end LipClearance or
        /// more above the lip, colliders included (ReachZ); fallen slabs lie below its foot. Pieces that
        /// would stand on a run or the strip kept clear beside it (RunLayout.ClearsTrees) are
        /// left out, as scattered rocks are: a rider on the run would pass through them.
        /// </summary>
        public static int PlanRocks(int seed, TerrainFeatureSettings s, int i, int j, DropFeature cliff, List<Rock> output)
        {
            if (output == null || !cliff.IsCliff) return 0;

            int before = output.Count;
            var pieces = new List<Rock>();
            var random = new ArtRandom(unchecked((int)TerrainFeatures.Hash(seed, i, j, SaltRocks)));
            float core = (float)cliff.Core;
            float shoulder = (float)cliff.Shoulder;
            float landing = (float)cliff.Landing;
            bool big = cliff.Height >= 12;

            // Two short bands on the sides of the table, so the lip reads as a rock step from the run-up
            for (int r = 0; r < 2; r++)
            {
                float u = -9.5f - 9f * r + random.Range(-1.5f, 1.5f);
                for (int side = -1; side <= 1; side += 2)
                {
                    AddRow(ref random, cliff, side, u, core + 3f + random.Range(0f, 2f), core + shoulder * 0.7f, 4,
                        TableBand, pieces);
                }
            }

            // Slabs that rolled out past the rubble, thinning down the landing
            int rows = big ? 5 : 4;
            float uTop = 14f;
            float uBottom = 0.7f * landing;
            for (int r = 0; r < rows; r++)
            {
                float u = uTop + (uBottom - uTop) * r * r / ((rows - 1) * (rows - 1)) + random.Range(-1f, 1f);
                for (int side = -1; side <= 1; side += 2)
                {
                    AddRow(ref random, cliff, side, u, core + LaneMargin + random.Range(0f, 4f),
                        core + shoulder * 0.72f, 6 - r, Fallen, pieces);
                }
            }

            // Outcrops either side of the lip, behind the face's horns
            for (int side = -1; side <= 1; side += 2)
            {
                int count = random.Range(1, 3);
                for (int k = 0; k < count; k++)
                {
                    var rock = RoundRock(ref random, RockKind.Outcrop, random.Range(1.5f, 2.2f), random.Range(0.75f, 0.95f));
                    float u = -rock.ReachZ - LipClearance - random.Range(0f, 3f) - 5f * k;
                    float dx = core + LaneMargin + rock.ReachX + random.Range(0.2f, 2.5f) + 4f * k;
                    rock.X = cliff.LipX + side * dx;
                    rock.Z = cliff.LipZ + u;
                    pieces.Add(rock);
                }
            }

            // Boulders out on the table's shoulders, beside the bands
            for (int side = -1; side <= 1; side += 2)
            {
                int count = random.Range(2, 4);
                for (int k = 0; k < count; k++)
                {
                    var rock = RoundRock(ref random, RockKind.Boulder, random.Range(0.9f, 1.6f), random.Range(0.7f, 0.9f));
                    float uLow = -rock.ReachZ - LipClearance - 1f;
                    float u = random.Range(-21f, uLow);
                    float dxMin = core + 0.62f * shoulder;
                    float dxMax = Math.Max(dxMin, core + shoulder - rock.ReachX - 1f);
                    float dx = random.Range(dxMin, dxMax);
                    rock.X = cliff.LipX + side * dx;
                    rock.Z = cliff.LipZ + u;
                    pieces.Add(rock);
                }
            }

            for (int k = 0; k < pieces.Count; k++)
            {
                if (!OnARun(seed, s, pieces[k])) output.Add(pieces[k]);
            }
            return output.Count - before;
        }

        private static Rock RoundRock(ref ArtRandom random, RockKind kind, float radius, float squash)
        {
            return new Rock
            {
                Kind = kind,
                HalfWidth = radius,
                HalfDepth = radius,
                Thickness = squash,
                Yaw = random.Range(0f, 360f),
                SnowTop = true,
                Seed = random.Range(1, 1 << 20)
            };
        }

        // True if any part of the piece (or its collider) stands where runs keep the ground clear
        private static bool OnARun(int seed, TerrainFeatureSettings s, Rock rock)
        {
            float reach = rock.ReachX;
            float depth = rock.ReachZ;
            for (int sx = -1; sx <= 1; sx++)
            {
                for (int sz = -1; sz <= 1; sz++)
                {
                    if (RunLayout.ClearsTrees(seed, s, rock.X + sx * reach, rock.Z + sz * depth)) return true;
                }
            }
            return false;
        }

        // Slabs side by side across the slope, from inner (distance from the lip line) outward
        private static void AddRow(ref ArtRandom random, DropFeature cliff, int side, float u, float inner,
            float outer, int maxPieces, in RowStyle style, List<Rock> output)
        {
            float edge = inner;
            for (int k = 0; k < maxPieces; k++)
            {
                var rock = new Rock
                {
                    Kind = style.Kind,
                    HalfWidth = random.Range(style.HalfWidthMin, style.HalfWidthMax),
                    HalfDepth = random.Range(style.HalfDepthMin, style.HalfDepthMax),
                    Thickness = random.Range(style.ThicknessMin, style.ThicknessMax),
                    Yaw = random.Range(-style.YawMax, style.YawMax),
                    SnowTop = random.Next() < style.SnowChance,
                    Seed = random.Range(1, 1 << 20)
                };
                float along = random.Range(-0.7f, 0.7f);
                float gap = random.Range(style.GapMin, style.GapMax);

                float reach = rock.ReachX;
                if (edge + 2f * reach > outer) break;

                rock.X = cliff.LipX + side * (edge + reach);
                rock.Z = cliff.LipZ + u + along;
                output.Add(rock);
                edge += 2f * reach + gap;
            }
        }

        #endregion

        #region Build

        /// <summary>
        /// The rock of every cliff piece whose centre stands on chunk (chunkX, chunkZ), in the
        /// chunk's own space. height gives the snow's height at a chunk-local point (it is asked
        /// a few metres past the chunk's edges too). colliders (optional) gets a box for every
        /// solid piece built, in the same space.
        /// </summary>
        public static ArtModel BuildRocks(int seed, TerrainFeatureSettings s, int chunkX, int chunkZ, float chunkSize,
            Func<float, float, float> height, List<RockCollider> colliders = null)
        {
            var b = new ModelBuilder("CliffRocks_" + chunkX + "_" + chunkZ);
            ArtModel model = b.Build();
            if (height == null || s == null || !s.Enabled || !s.Drops || !s.Cliffs || !(chunkSize > 0f)) return model;

            double half = chunkSize * 0.5;
            double originX = chunkX * (double)chunkSize;
            double originZ = chunkZ * (double)chunkSize;
            double minX = originX - half, maxX = originX + half;
            double minZ = originZ - half, maxZ = originZ + half;

            // Every cell whose cliff can reach the chunk: pieces stand within 60 m of the lip
            // across the slope, and from 25 m above it to the landing's foot below
            int iMin = (int)Math.Floor((minX - 60) / TerrainFeatures.DropCellX);
            int iMax = (int)Math.Floor((maxX + 60) / TerrainFeatures.DropCellX);
            int jMin = (int)Math.Floor((minZ - 100) / TerrainFeatures.DropCellZ);
            int jMax = (int)Math.Floor((maxZ + 30) / TerrainFeatures.DropCellZ);

            var rocks = new List<Rock>();
            for (int i = iMin; i <= iMax; i++)
            {
                for (int j = jMin; j <= jMax; j++)
                {
                    if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature cliff) || !cliff.IsCliff) continue;

                    rocks.Clear();
                    PlanRocks(seed, s, i, j, cliff, rocks);
                    for (int k = 0; k < rocks.Count; k++)
                    {
                        Rock rock = rocks[k];
                        if (rock.X < minX || rock.X >= maxX || rock.Z < minZ || rock.Z >= maxZ) continue;

                        float x = (float)(rock.X - originX);
                        float z = (float)(rock.Z - originZ);
                        int rockStart = VertexCount(model, RockPart);
                        int snowStart = VertexCount(model, GroundScatter.SnowPart);

                        if (rock.Kind == RockKind.Stratum) Slab(b, rock, x, z, height);
                        else if (rock.Kind == RockKind.Ledge) Ledge(b, rock, x, z, height);
                        else Stack(b, rock, x, z, height);

                        if (colliders != null && rock.Solid) AddCollider(model, rockStart, snowStart, rock, x, z, height, colliders);
                    }
                }
            }

            return model;
        }

        /// <summary>
        /// A slab fallen in the snow: an irregular six-sided block whose foot follows the snow, sunk
        /// into it, its top only a hand's breadth above the snow and a little higher on one edge.
        /// </summary>
        private static void Slab(ModelBuilder b, Rock rock, float x, float z, Func<float, float, float> height)
        {
            float centreY = height(x, z);
            if (!Finite(centreY)) return;

            float yaw = rock.Yaw * (MathF.PI / 180f);
            float acrossX = MathF.Cos(yaw), acrossZ = -MathF.Sin(yaw);
            float alongX = MathF.Sin(yaw), alongZ = MathF.Cos(yaw);
            var random = new ArtRandom(rock.Seed);

            var foot = new Vec3[SlabCorners];
            var top = new Vec3[SlabCorners];
            float step = 2f * MathF.PI / SlabCorners;
            float turn = random.Range(0f, step);
            float sum = 0f;
            for (int c = 0; c < SlabCorners; c++)
            {
                // Corners round the slab, each a little in from its half size, so its outline is ragged
                float angle = turn + (c + random.Range(-0.42f, 0.42f)) * step;
                float reach = random.Range(0.68f, 1f);
                float a = MathF.Cos(angle) * rock.HalfWidth * reach;
                float f = MathF.Sin(angle) * rock.HalfDepth * reach;

                float fx = x + (acrossX * a + alongX * f) * 0.9f;
                float fz = z + (acrossZ * a + alongZ * f) * 0.9f;
                foot[c] = new Vec3(fx, SnowAt(height, fx, fz, centreY) - Sink, fz);

                float tx = x + (acrossX * a + alongX * f) * 0.86f;
                float tz = z + (acrossZ * a + alongZ * f) * 0.86f;
                top[c] = new Vec3(tx, SnowAt(height, tx, tz, centreY) + rock.Thickness * (0.8f + 0.2f * f / rock.HalfDepth), tz);
                sum += top[c].Y;
            }

            float peakY = centreY + Math.Min(Math.Max(sum / SlabCorners - centreY, 0.6f * rock.Thickness), rock.Thickness) + 0.02f;
            var peak = new Vec3(x, peakY, z);

            b.Paint(RockPart, RockColor, RockSmoothness).Texture(ArtTexture.Rock);
            var centre = new Vec3(x, centreY, z);
            for (int c = 0; c < SlabCorners; c++)
            {
                int n = (c + 1) % SlabCorners;
                Vec3 outward = Outward(foot[c], foot[n], centre);
                b.Triangle(foot[c], foot[n], top[n], outward);
                b.Triangle(foot[c], top[n], top[c], outward);
            }

            if (rock.SnowTop) b.Paint(GroundScatter.SnowPart, SnowColor, 0.3f);
            for (int c = 0; c < SlabCorners; c++)
            {
                b.Triangle(top[c], top[(c + 1) % SlabCorners], peak, Vec3.Up);
            }
        }

        /// <summary>
        /// A broken ledge: three upright blocks shoulder to shoulder across the slope, each with its own
        /// height, depth and tilted top, standing up out of the snow under it.
        /// </summary>
        private static void Ledge(ModelBuilder b, Rock rock, float x, float z, Func<float, float, float> height)
        {
            float centreY = height(x, z);
            if (!Finite(centreY)) return;

            float yaw = rock.Yaw * (MathF.PI / 180f);
            float acrossX = MathF.Cos(yaw), acrossZ = -MathF.Sin(yaw);
            float alongX = MathF.Sin(yaw), alongZ = MathF.Cos(yaw);
            var random = new ArtRandom(rock.Seed);
            float cutA = random.Range(-0.45f, -0.1f), cutB = random.Range(0.1f, 0.5f);
            for (int k = 0; k < 3; k++)
            {
                float from = k == 0 ? -1f : k == 1 ? cutA : cutB, to = k == 0 ? cutA : k == 1 ? cutB : 1f;
                float half = 0.5f * (to - from) * rock.HalfWidth;
                float deep = Math.Min(rock.HalfDepth, half * 1.7f) * random.Range(0.75f, 1f);
                float across = 0.5f * (from + to) * rock.HalfWidth;
                float along = (rock.HalfDepth - deep) * random.Range(-1f, 1f);
                float cx = x + acrossX * across + alongX * along, cz = z + acrossZ * across + alongZ * along;
                float under = SnowAt(height, cx, cz, centreY);
                float top = under + rock.Thickness * random.Range(0.6f, 1.15f);
                LedgeBlock(b, rock, cx, cz, half * 1.08f, deep, yaw, under - 0.5f * rock.Thickness, top, ref random);
            }
        }

        // One four-sided block of a ledge, its corners knocked about and its top tilted
        private static void LedgeBlock(ModelBuilder b, Rock rock, float x, float z, float half, float deep, float yaw, float low, float top, ref ArtRandom random)
        {
            float acrossX = MathF.Cos(yaw), acrossZ = -MathF.Sin(yaw);
            float alongX = MathF.Sin(yaw), alongZ = MathF.Cos(yaw);
            float tiltA = random.Range(-0.16f, 0.16f), tiltF = random.Range(-0.2f, 0.2f);
            var foot = new Vec3[4];
            var head = new Vec3[4];
            float sum = 0f;
            for (int c = 0; c < 4; c++)
            {
                float a = (c == 0 || c == 3 ? -1f : 1f) * half * random.Range(0.8f, 1f);
                float f = (c < 2 ? 1f : -1f) * deep * random.Range(0.75f, 1f);
                float lean = random.Range(0.84f, 1f);
                foot[c] = new Vec3(x + acrossX * a + alongX * f, low - Sink, z + acrossZ * a + alongZ * f);
                head[c] = new Vec3(x + (acrossX * a + alongX * f) * lean, top + tiltA * a + tiltF * f, z + (acrossZ * a + alongZ * f) * lean);
                sum += head[c].Y;
            }
            Upright(b, rock, foot, head, new Vec3(x, sum / 4f + (rock.SnowTop ? 0.12f : 0.02f), z));
        }

        // The sides of an upright block from its foot to its head, and its top rising to peak
        private static void Upright(ModelBuilder b, Rock rock, Vec3[] foot, Vec3[] head, Vec3 peak)
        {
            b.Paint(RockPart, RockColor, RockSmoothness).Texture(ArtTexture.Rock);
            for (int c = 0; c < foot.Length; c++)
            {
                int n = (c + 1) % foot.Length;
                Vec3 outward = Outward(foot[c], foot[n], peak);
                b.Triangle(foot[c], foot[n], head[n], outward);
                b.Triangle(foot[c], head[n], head[c], outward);
            }

            if (rock.SnowTop) b.Paint(GroundScatter.SnowPart, SnowColor, 0.3f);
            for (int c = 0; c < foot.Length; c++) b.Triangle(head[c], head[(c + 1) % foot.Length], peak, Vec3.Up);
        }

        private static Vec3 Outward(Vec3 a, Vec3 b, Vec3 centre)
        {
            Vec3 middle = (a + b) * 0.5f;
            return new Vec3(middle.X - centre.X, 0f, middle.Z - centre.Z);
        }

        /// <summary>
        /// An outcrop or a boulder: a tall upright block with two lower ones broken from its sides,
        /// each with a tilted top that snow lies on. On a slope it settles into the snow, so its
        /// lowest side meets the snow as it would on the flat.
        /// </summary>
        private static void Stack(ModelBuilder b, Rock rock, float x, float z, Func<float, float, float> height)
        {
            float y = height(x, z);
            if (!Finite(y)) return;

            float radius = rock.HalfWidth;
            float tall = radius * rock.Thickness * 1.35f;
            float reach = radius * RoundStretch;
            float low = y;
            for (int k = 0; k < 8; k++)
            {
                float angle = k * (MathF.PI / 4f);
                low = Math.Min(low, SnowAt(height, x + MathF.Cos(angle) * reach, z + MathF.Sin(angle) * reach, y));
            }
            low = Math.Max(low, y - 0.6f * tall);

            var random = new ArtRandom(rock.Seed);
            float yaw = rock.Yaw * (MathF.PI / 180f);
            float acrossX = MathF.Cos(yaw), acrossZ = -MathF.Sin(yaw);
            float side = random.Next() < 0.5f ? -1f : 1f;
            Column(b, rock, x - acrossX * side * 0.15f * radius, z - acrossZ * side * 0.15f * radius, low, y + tall, 0.72f * radius, ref random);
            Column(b, rock, x + acrossX * side * 0.62f * radius, z + acrossZ * side * 0.62f * radius, low, y + tall * random.Range(0.5f, 0.72f),
                0.58f * radius, ref random);
            Column(b, rock, x + acrossZ * side * 0.45f * radius, z - acrossX * side * 0.45f * radius, low, y + tall * random.Range(0.3f, 0.5f),
                0.6f * radius, ref random);
        }

        // One upright, five-sided block of a stack, from under the snow at low to its broken top
        private static void Column(ModelBuilder b, Rock rock, float x, float z, float low, float top, float radius, ref ArtRandom random)
        {
            const int corners = 5;
            var foot = new Vec3[corners];
            var head = new Vec3[corners];
            float turn = random.Range(0f, 2f * MathF.PI);
            float tiltX = random.Range(-0.22f, 0.22f), tiltZ = random.Range(-0.22f, 0.22f);
            float sum = 0f;
            for (int c = 0; c < corners; c++)
            {
                float angle = turn + (c + random.Range(-0.28f, 0.28f)) * (2f * MathF.PI / corners);
                float reach = radius * random.Range(0.82f, 1.05f);
                float dx = MathF.Cos(angle) * reach, dz = MathF.Sin(angle) * reach;
                float lean = random.Range(0.8f, 0.97f);
                foot[c] = new Vec3(x + dx, low - Sink, z + dz);
                head[c] = new Vec3(x + dx * lean, top - 0.2f * radius + dx * tiltX + dz * tiltZ + random.Range(-0.08f, 0.08f) * radius, z + dz * lean);
                sum += head[c].Y;
            }
            Upright(b, rock, foot, head, new Vec3(x, sum / corners + (rock.SnowTop ? 0.16f : 0.05f) * radius, z));
        }

        /// <summary>
        /// The box of a solid piece just built: square to the snow under it (its slope across and
        /// along the piece), around every vertex the piece added to the rock and snow parts.
        /// </summary>
        private static void AddCollider(ArtModel model, int rockStart, int snowStart, Rock rock, float x, float z,
            Func<float, float, float> height, List<RockCollider> colliders)
        {
            float centreY = height(x, z);
            if (!Finite(centreY)) return;

            float yaw = rock.Yaw * (MathF.PI / 180f);
            var across = new Vec3(MathF.Cos(yaw), 0f, -MathF.Sin(yaw));
            var along = new Vec3(MathF.Sin(yaw), 0f, MathF.Cos(yaw));
            bool slab = IsSlab(rock.Kind);
            float ra = slab ? rock.HalfWidth : rock.HalfWidth * RoundStretch;
            float rf = slab ? rock.HalfDepth : rock.HalfWidth;

            float slopeA = (SnowAt(height, x + across.X * ra, z + across.Z * ra, centreY)
                - SnowAt(height, x - across.X * ra, z - across.Z * ra, centreY)) / (2f * ra);
            float slopeF = (SnowAt(height, x + along.X * rf, z + along.Z * rf, centreY)
                - SnowAt(height, x - along.X * rf, z - along.Z * rf, centreY)) / (2f * rf);

            Vec3 tangentA = across + Vec3.Up * slopeA;
            Vec3 tangentF = along + Vec3.Up * slopeF;
            Vec3 up = Vec3.Cross(tangentF, tangentA).Normalized();
            Vec3 forward = (tangentF - up * Vec3.Dot(tangentF, up)).Normalized();
            Vec3 right = Vec3.Cross(up, forward);

            var ground = new Vec3(x, centreY, z);
            var min = new Vec3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vec3(float.MinValue, float.MinValue, float.MinValue);
            Enclose(Part(model, RockPart), rockStart, ground, right, up, forward, ref min, ref max);
            Enclose(Part(model, GroundScatter.SnowPart), snowStart, ground, right, up, forward, ref min, ref max);
            if (max.X < min.X) return;

            float bottom = Math.Max(min.Y, -ColliderSink);
            if (max.Y - bottom < 0.1f) return;

            float midR = (min.X + max.X) * 0.5f;
            float midN = (bottom + max.Y) * 0.5f;
            float midF = (min.Z + max.Z) * 0.5f;
            colliders.Add(new RockCollider
            {
                Centre = ground + right * midR + up * midN + forward * midF,
                HalfSize = new Vec3((max.X - min.X) * 0.5f * ColliderShrink, (max.Y - bottom) * 0.5f, (max.Z - min.Z) * 0.5f * ColliderShrink),
                Up = up,
                Forward = forward
            });
        }

        // Grows min and max (x right, y up, z forward from ground) round the part's vertices from start on
        private static void Enclose(ArtPart part, int start, Vec3 ground, Vec3 right, Vec3 up, Vec3 forward,
            ref Vec3 min, ref Vec3 max)
        {
            if (part == null) return;
            for (int v = start; v < part.Vertices.Count; v++)
            {
                Vec3 d = part.Vertices[v] - ground;
                float r = Vec3.Dot(d, right), n = Vec3.Dot(d, up), f = Vec3.Dot(d, forward);
                min = new Vec3(Math.Min(min.X, r), Math.Min(min.Y, n), Math.Min(min.Z, f));
                max = new Vec3(Math.Max(max.X, r), Math.Max(max.Y, n), Math.Max(max.Z, f));
            }
        }

        private static ArtPart Part(ArtModel model, string name)
        {
            for (int i = 0; i < model.Parts.Count; i++)
            {
                if (model.Parts[i].Name == name) return model.Parts[i];
            }
            return null;
        }

        private static int VertexCount(ArtModel model, string part)
        {
            ArtPart found = Part(model, part);
            return found != null ? found.Vertices.Count : 0;
        }

        // The snow height at a point, falling back on the centre's if the point is unknown
        private static float SnowAt(Func<float, float, float> height, float x, float z, float fallback)
        {
            float y = height(x, z);
            return Finite(y) ? y : fallback;
        }

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        #endregion

        #region Hazard pole

        /// <summary>
        /// The pole that marks each end of a cliff's lip: chunky, banded orange and black like a
        /// hazard post, with an orange pennant flying out to the side (+x) and a ball on top. It
        /// stands on y = 0 with its foot 0.45 m into the snow. The orange glows a little so it
        /// still reads at dusk.
        /// </summary>
        public static ArtModel BuildHazardPole()
        {
            const int Bands = 9;
            const float Bottom = -0.45f;
            const float Radius = 0.085f;

            var b = new ModelBuilder("CliffHazardPole");
            float band = (PoleHeight - Bottom) / Bands;
            for (int k = 0; k < Bands; k++)
            {
                if (k % 2 == 0) b.Paint(HazardOrangePart, HazardOrange, HazardOrange.Scaled(0.15f), 0.55f);
                else b.Paint(HazardBlackPart, HazardBlack, 0.55f);

                float y0 = Bottom + band * k;
                b.Tube(new Vec3(0f, y0, 0f), new Vec3(0f, y0 + band, 0f), Radius, Radius, 6, k == 0, k == Bands - 1);
            }

            b.Paint(HazardOrangePart, HazardOrange, HazardOrange.Scaled(0.15f), 0.55f).Soft(PropArt.RoundCrease);
            b.Push().Translate(0f, PoleHeight + 0.07f, 0f).Ball(0.11f, 0).Pop();

            // The pennant, seen from either side
            var a = new Vec3(Radius, PoleHeight - 0.08f, 0f);
            var c = new Vec3(Radius, PoleHeight - 0.62f, 0f);
            var tip = new Vec3(0.8f, PoleHeight - 0.35f, 0f);
            b.Triangle(a, c, tip, new Vec3(0f, 0f, 1f));
            b.Triangle(a, c, tip, new Vec3(0f, 0f, -1f));

            return b.Build();
        }

        #endregion
    }
}
