using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What makes a cliff jump look like a cliff: bands of dark rock stepping down the face either
    /// side of the landing (snow lying on most ledges), chunky outcrops framing the lip, a few
    /// boulders beside the landing, and the orange-and-black hazard poles that mark the lip.
    ///
    /// The cliff's own lane (its core, where riders go over and land) stays clean snow, and none
    /// of this can be hit: it is looked at, never collided with. The rock of one chunk is one
    /// model in the chunk's own space, a piece belonging to the chunk its centre stands in, and
    /// every piece depends only on the seed and its cliff, so a cliff split between chunks is
    /// built the same whichever loads first.
    /// </summary>
    public static class CliffArt
    {
        /// <summary>Part names. Snow on the ledges is GroundScatter.SnowPart, so it is drawn with the terrain's snow.</summary>
        public const string RockPart = "CliffRock";
        public const string HazardOrangePart = "HazardOrange";
        public const string HazardBlackPart = "HazardBlack";

        /// <summary>Rock keeps at least this far outside the cliff's core (its lane), measured across the slope.</summary>
        public const float LaneMargin = 1.5f;

        /// <summary>Hazard pole height above the snow.</summary>
        public const float PoleHeight = 2.55f;

        public const int SaltRocks = 0x5A1B;

        private const float Sink = 0.4f;            // ledges reach this far into the snow
        private const float MinExposed = 0.22f;     // a ledge's top never sits lower than this above the snow under it
        private const float LedgeFlatten = 0.45f;   // a ledge's top is this steep relative to the face: the rest is its step

        private static readonly ArtColor RockColor = new ArtColor(0.31f, 0.32f, 0.36f);
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor HazardOrange = new ArtColor(1.00f, 0.42f, 0.06f);
        private static readonly ArtColor HazardBlack = new ArtColor(0.07f, 0.07f, 0.08f);

        public enum RockKind
        {
            Ledge,      // a slab of the rock band, stepping out of the face
            Outcrop,    // a big rounded rock beside the lip, snow on its top
            Boulder     // a fallen rock beside the landing
        }

        /// <summary>One piece of a cliff's rock, in world space.</summary>
        public struct Rock
        {
            public RockKind Kind;
            public double X;
            public double Z;

            /// <summary>Ledges: half size across and along the slope (before Yaw). Rounded rocks: radius in HalfWidth.</summary>
            public float HalfWidth;
            public float HalfDepth;

            /// <summary>Ledges: how far the top stands above the snow at the centre. Rounded rocks: height squash.</summary>
            public float Thickness;

            public float Yaw;
            public bool SnowTop;
            public int Seed;

            /// <summary>How far the piece reaches from its centre across the slope (x), whatever its turn.</summary>
            public float ReachX
            {
                get
                {
                    float yaw = Yaw * (MathF.PI / 180f);
                    if (Kind == RockKind.Ledge)
                    {
                        return HalfWidth * MathF.Abs(MathF.Cos(yaw)) + HalfDepth * MathF.Abs(MathF.Sin(yaw));
                    }
                    return HalfWidth * RoundStretch * (1f + RoundRoughness);
                }
            }
        }

        // Rounded rocks are stretched this much across and roughened this much
        private const float RoundStretch = 1.3f;
        private const float RoundRoughness = 0.28f;

        #region Plan

        /// <summary>
        /// Adds the rock pieces of cliff (i, j) to output and returns how many. Always the same
        /// pieces for the same seed and cliff. Pieces that would stand on a run or the strip kept
        /// clear beside it (RunLayout.ClearsTrees) are left out, as scattered rocks are: a rider
        /// on the run would pass through them.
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

            // Rock bands down the face, from the lip to most of the way down the landing
            int rows = big ? 7 : 6;
            float uTop = -3f;
            float uBottom = 0.85f * landing;
            for (int r = 0; r < rows; r++)
            {
                float u = uTop + (uBottom - uTop) * r / (rows - 1) + random.Range(-1f, 1f);
                for (int side = -1; side <= 1; side += 2)
                {
                    AddLedgeRow(ref random, cliff, side, u, core + LaneMargin + random.Range(0f, 0.8f),
                        core + shoulder * 0.66f, 6, pieces);
                }
            }

            // Two shorter bands on the sides of the table, so the lip reads as a rock step from the run-up
            for (int r = 0; r < 2; r++)
            {
                float u = -9f - 9f * r + random.Range(-1.5f, 1.5f);
                for (int side = -1; side <= 1; side += 2)
                {
                    AddLedgeRow(ref random, cliff, side, u, core + 3f + random.Range(0f, 2f),
                        core + shoulder * 0.7f, 3, pieces);
                }
            }

            // Outcrops either side of the lip
            for (int side = -1; side <= 1; side += 2)
            {
                int count = random.Range(1, 3);
                for (int k = 0; k < count; k++)
                {
                    float radius = random.Range(1.5f, 2.2f);
                    var rock = new Rock
                    {
                        Kind = RockKind.Outcrop,
                        HalfWidth = radius,
                        HalfDepth = radius,
                        Thickness = random.Range(0.75f, 0.95f),
                        Yaw = random.Range(0f, 360f),
                        SnowTop = true,
                        Seed = random.Range(1, 1 << 20)
                    };
                    float u = random.Range(-4f, 1.5f) - 5f * k;
                    float dx = core + LaneMargin + rock.ReachX + random.Range(0.2f, 2.5f) + 4f * k;
                    rock.X = cliff.LipX + side * dx;
                    rock.Z = cliff.LipZ + u;
                    pieces.Add(rock);
                }
            }

            // Boulders that came down beside the landing
            for (int side = -1; side <= 1; side += 2)
            {
                int count = random.Range(2, 4);
                for (int k = 0; k < count; k++)
                {
                    float radius = random.Range(0.9f, 1.7f);
                    var rock = new Rock
                    {
                        Kind = RockKind.Boulder,
                        HalfWidth = radius,
                        HalfDepth = radius,
                        Thickness = random.Range(0.7f, 0.9f),
                        Yaw = random.Range(0f, 360f),
                        Seed = random.Range(1, 1 << 20)
                    };
                    float u = random.Range(0.65f * landing, landing + 22f);
                    float dx = Math.Max(core + 5f + random.Range(0f, shoulder - 3f), core + LaneMargin + rock.ReachX);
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

        // True if any part of the piece stands where runs keep the ground clear
        private static bool OnARun(int seed, TerrainFeatureSettings s, Rock rock)
        {
            float reach = rock.ReachX;
            float depth = rock.Kind == RockKind.Ledge ? reach : rock.HalfWidth * (1f + RoundRoughness);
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
        private static void AddLedgeRow(ref ArtRandom random, DropFeature cliff, int side, float u, float inner,
            float outer, int maxPieces, List<Rock> output)
        {
            float edge = inner;
            for (int k = 0; k < maxPieces; k++)
            {
                var rock = new Rock
                {
                    Kind = RockKind.Ledge,
                    HalfWidth = random.Range(2.0f, 3.6f),
                    HalfDepth = random.Range(1.2f, 2.0f),
                    Thickness = random.Range(1.0f, 1.7f),
                    Yaw = random.Range(-7f, 7f),
                    SnowTop = random.Next() < 0.6f,
                    Seed = 0
                };
                float along = random.Range(-0.7f, 0.7f);
                float gap = random.Range(0.3f, 1.2f);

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
        /// a few metres past the chunk's edges too).
        /// </summary>
        public static ArtModel BuildRocks(int seed, TerrainFeatureSettings s, int chunkX, int chunkZ, float chunkSize,
            Func<float, float, float> height)
        {
            var b = new ModelBuilder("CliffRocks_" + chunkX + "_" + chunkZ);
            if (height == null || s == null || !s.Enabled || !s.Drops || !s.Cliffs || !(chunkSize > 0f)) return b.Build();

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
                        if (rock.Kind == RockKind.Ledge) Ledge(b, rock, x, z, height);
                        else Rounded(b, rock, x, z, height);
                    }
                }
            }

            return b.Build();
        }

        /// <summary>
        /// A slab of rock band: its foot follows the snow, sunk into it, and its top is flatter
        /// than the face, so the downhill side stands out as a dark step under a snowy ledge.
        /// </summary>
        private static void Ledge(ModelBuilder b, Rock rock, float x, float z, Func<float, float, float> height)
        {
            float centreY = height(x, z);
            if (float.IsNaN(centreY) || float.IsInfinity(centreY)) return;

            float yaw = rock.Yaw * (MathF.PI / 180f);
            float acrossX = MathF.Cos(yaw), acrossZ = -MathF.Sin(yaw);
            float alongX = MathF.Sin(yaw), alongZ = MathF.Cos(yaw);

            var foot = new Vec3[4];
            var top = new Vec3[4];
            for (int c = 0; c < 4; c++)
            {
                // Corners in order round the slab: (-,-), (+,-), (+,+), (-,+)
                float sa = c == 1 || c == 2 ? 1f : -1f;
                float sb = c >= 2 ? 1f : -1f;

                float fx = x + (acrossX * sa * rock.HalfWidth) + (alongX * sb * rock.HalfDepth);
                float fz = z + (acrossZ * sa * rock.HalfWidth) + (alongZ * sb * rock.HalfDepth);
                foot[c] = new Vec3(fx, SnowAt(height, fx, fz, centreY) - Sink, fz);

                float tx = x + (acrossX * sa * rock.HalfWidth * 0.82f) + (alongX * sb * rock.HalfDepth * 0.7f);
                float tz = z + (acrossZ * sa * rock.HalfWidth * 0.82f) + (alongZ * sb * rock.HalfDepth * 0.7f);
                float under = SnowAt(height, tx, tz, centreY);
                float flat = centreY + rock.Thickness + (under - centreY) * LedgeFlatten;
                top[c] = new Vec3(tx, Math.Max(under + MinExposed, flat), tz);
            }

            if (rock.SnowTop) b.Paint(GroundScatter.SnowPart, SnowColor, 0.3f);
            else b.Paint(RockPart, RockColor, 0.25f);
            b.Triangle(top[0], top[1], top[2], Vec3.Up);
            b.Triangle(top[0], top[2], top[3], Vec3.Up);

            b.Paint(RockPart, RockColor, 0.25f);
            var centre = new Vec3(x, 0f, z);
            for (int c = 0; c < 4; c++)
            {
                int n = (c + 1) % 4;
                Vec3 mid = (foot[c] + foot[n]) * 0.5f;
                var outward = new Vec3(mid.X - centre.X, 0f, mid.Z - centre.Z);
                b.Triangle(foot[c], foot[n], top[n], outward);
                b.Triangle(foot[c], top[n], top[c], outward);
            }
        }

        /// <summary>An outcrop (big, a cap of snow on top) or a boulder, sunk a third into the snow.</summary>
        private static void Rounded(ModelBuilder b, Rock rock, float x, float z, Func<float, float, float> height)
        {
            float y = height(x, z);
            if (float.IsNaN(y) || float.IsInfinity(y)) return;

            float radius = rock.HalfWidth;
            float squash = rock.Thickness;
            int detail = rock.Kind == RockKind.Outcrop ? 1 : 0;
            float rise = radius * squash * 0.35f;

            b.Paint(RockPart, RockColor, 0.25f);
            b.Push()
                .Translate(x, y + rise, z)
                .RotateY(rock.Yaw)
                .Scale(RoundStretch, squash, 1f)
                .Ball(radius, detail, RoundRoughness, rock.Seed)
                .Pop();

            if (!rock.SnowTop) return;

            b.Paint(GroundScatter.SnowPart, SnowColor, 0.3f);
            b.Push()
                .Translate(x, y + rise + radius * squash * 0.62f, z)
                .RotateY(rock.Yaw + 20f)
                .Scale(RoundStretch * 0.78f, 0.32f, 0.82f)
                .Ball(radius * 0.92f, 0, 0.12f, rock.Seed + 1)
                .Pop();
        }

        // The snow height at a point, falling back on the centre's if the point is unknown
        private static float SnowAt(Func<float, float, float> height, float x, float z, float fallback)
        {
            float y = height(x, z);
            return float.IsNaN(y) || float.IsInfinity(y) ? fallback : y;
        }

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

            b.Paint(HazardOrangePart, HazardOrange, HazardOrange.Scaled(0.15f), 0.55f);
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
