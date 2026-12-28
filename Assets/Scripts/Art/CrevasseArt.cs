using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The crevasses of one terrain chunk, drawn. The chunk's mesh already leaves their quads out
    /// (GlacierMesh); this lines every edge of those holes with a torn face of ice that drops 26 m:
    /// glowing pale at the lip, then blue with a dark band of old ice through it, darker with depth and
    /// black at the bottom. The face is broken: every corner of it stands out into the hole by its own
    /// amount at every band, so ledges catch the light. A snow cornice hangs over the lip, reaching far
    /// out in some places and hardly at all in others, with icicles under it. Across some crevasses
    /// the stumps of a collapsed snow bridge still hang from both lips, its middle wedged between the
    /// walls below. Bamboo marker wands with glowing tips stand along both long sides, so a
    /// rider can see the slot coming at night and line up beside it.
    ///
    /// One model per chunk in the chunk's own space (x and z from -size/2 to +size/2), a part per
    /// surface. Walls are built from the chunk's own rim heights and only ever stand out into the
    /// hole, so they meet the surface with no gap, and what is random about a place comes from where it
    /// is on the course, so the pieces of two chunks meet too. Each wall belongs to the chunk holding
    /// its hole cell, each wand to the chunk holding its foot, so a crevasse across a chunk edge is
    /// drawn once, whole.
    /// </summary>
    public static class CrevasseArt
    {
        /// <summary>Part names. The overhang is the terrain's own snow (GroundDetail draws it with the terrain material).</summary>
        public const string LipPart = "IceLip";
        public const string WallPart = "IceWall";
        public const string DeepPart = "IceDeep";
        public const string AbyssPart = "Abyss";
        public const string SnowPart = GroundScatter.SnowPart;
        public const string PolePart = "WandPole";
        public const string TipPart = "WandTip";

        /// <summary>
        /// Where each band of the walls ends, metres below the rim, before each place shifts it by up to
        /// StrataShift of its depth: the pale lip, blue ice, a dark band of old ice, blue ice again, the
        /// deep. The floor is at FloorDepth everywhere.
        /// </summary>
        public const float LipDepth = 1.3f;
        public const float WallDepth = 3.4f;
        public const float OldIceDepth = 4.2f;
        public const float LowerWallDepth = 7.5f;
        public const float DeepDepth = 13f;
        public const float FloorDepth = 26f;
        public const float StrataShift = 0.08f;

        /// <summary>The furthest any of a wall, or of the snow over it, stands out into the hole (m).</summary>
        public const float MostReach = 1.9f;

        /// <summary>The wall bands painted in each of the four ice surfaces, for every edge of a hole.</summary>
        public const int LipBands = 1, WallBands = 2, DeepBands = 2, AbyssBands = 1;

        /// <summary>Marker wands stand this far outside the edge beside them...</summary>
        public const double WandOffset = 3;

        /// <summary>... this far apart down its length (metres), and across the slope above a hole that lies across it...</summary>
        public const double WandSpacing = 16;
        public const double FrontSpacing = 13;

        /// <summary>... but on a snow bridge only this far from its edge, to leave the middle clear...</summary>
        public const double BridgeWandOffset = 1.5;

        // Between a fork's arms, a wand of one is this far from the other: far enough for that one's own to stand apart from it
        private const double InForkRoom = 6;

        /// <summary>... and this tall above the snow, tip included.</summary>
        public const float WandHeight = 2.7f;

        /// <summary>Salts for the torn walls and cornice, place by place, and for the collapsed bridges.</summary>
        public const int SaltTear = 293;
        public const int SaltBridge = 294;

        /// <summary>Salt for each wand's lean and flag (glacier detail: 67-69).</summary>
        public const int WandSalt = 69;

        private static readonly ArtColor LipColor = new ArtColor(0.70f, 0.93f, 1.00f);
        private static readonly ArtColor LipGlow = new ArtColor(0.12f, 0.30f, 0.40f);
        private static readonly ArtColor WallColor = new ArtColor(0.38f, 0.72f, 0.96f);
        private static readonly ArtColor WallGlow = new ArtColor(0.03f, 0.09f, 0.15f);
        private static readonly ArtColor DeepColor = new ArtColor(0.12f, 0.34f, 0.66f);
        private static readonly ArtColor DeepGlow = new ArtColor(0.01f, 0.04f, 0.10f);
        private static readonly ArtColor AbyssColor = new ArtColor(0.02f, 0.03f, 0.07f);
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor PoleColor = new ArtColor(0.86f, 0.70f, 0.34f);
        private static readonly ArtColor TipColor = new ArtColor(1.00f, 0.34f, 0.06f);
        private static readonly ArtColor TipGlow = new ArtColor(1.00f, 0.30f, 0.04f);

        // The cornice: where its back edge is buried in the snow, and the longest straight piece of it
        private const float OverhangBack = 0.9f;
        private const float OverhangPiece = 2f;

        // The other kinds have half as much edge again as a slot, and so longer pieces: a chunk of them costs no more
        private const float OtherOverhangPiece = 4f;

        // The bands of a wall from the rim down: how deep each corner line is, and how far it stands out
        // into the hole at least and at most (m). The dark band's foot is a ledge
        private static readonly float[] LineDepth = { 0.12f, LipDepth, WallDepth, OldIceDepth, LowerWallDepth, DeepDepth, FloorDepth };
        private static readonly float[] LineLeast = { 0.05f, 0.20f, 0.00f, 0.30f, 0.05f, 0.10f, 0.00f };
        private static readonly float[] LineMost = { 0.20f, 0.75f, 0.45f, 1.15f, 0.80f, 1.10f, 0.00f };

        // A corner where the hole is a notch is filled out, a corner that juts into it hardly at all, so
        // the steps of the grid read as one ragged edge
        private const float NotchReach = 1.6f;
        private const float JutReach = 0.45f;

        // How far past the chunk's edges holes are looked for (m): its wands' feet and its walls' next cells
        private const double NextCells = 5;

        /// <summary>
        /// Build a chunk's crevasses. height gives the surface height at chunk-local (x, z), as the
        /// chunk's SampleHeight does; resolution is the chunk mesh's vertices per side.
        /// </summary>
        public static ArtModel Build(int seed, TerrainFeatureSettings s, int chunkX, int chunkZ,
            float chunkSize, int resolution, Func<float, float, float> height)
        {
            var b = new ModelBuilder("Crevasses_" + chunkX + "_" + chunkZ);
            if (height == null || resolution < 2 || !(chunkSize > 0f) || !GlacierLayout.Enabled(s)) return b.Build();

            var chunk = new Grid(chunkX, chunkZ, chunkSize, resolution);
            if (chunk.MaxZ < GlacierLayout.StartZ + GlacierLayout.SchrundInset) return b.Build();

            var crevasses = new List<Crevasse>(8);
            GlacierLayout.CrevassesInRect(seed, s, chunk.MinX - NextCells, chunk.MinZ - NextCells,
                chunk.MaxX + NextCells, chunk.MaxZ + NextCells, crevasses);
            if (crevasses.Count == 0) return b.Build();
            chunk.Tear(crevasses);

            for (int k = 0; k < crevasses.Count; k++)
            {
                Crevasse c = crevasses[k];
                Walls(b, seed, c, chunk, height);
                Bridges(b, seed, c, chunk, height);
                Wands(b, seed, c, GlacierLayout.PiecesOf(seed, s, c.Column, c.Row), chunk, height);
            }

            return b.Build();
        }

        /// <summary>Where a marker wand stands: its foot (world X and Z), and the way out from the hole beside it (one long).</summary>
        public struct WandFoot
        {
            public double X, Z;
            public int AwayX, AwayZ;
        }

        /// <summary>
        /// Fills feet with the marker wands of one hole of a cell (GlacierLayout.PiecesOf): all of them, in whatever
        /// chunk. A long hole has one every WandSpacing down both sides, WandOffset outside the edge there as it wanders;
        /// a rung and the crack at the ice's head one at each end; and one that lies across the slope a row of them above it too, for that is the
        /// side a rider comes from. On a bridge they stand nearer the edge (BridgeWandOffset), and never between
        /// two holes with no room for them.
        /// </summary>
        public static void WandFeet(Crevasse c, Crevasse[] cell, List<WandFoot> feet)
        {
            feet.Clear();
            if (c.Kind == CrevasseKind.Ladder || c.Kind == CrevasseKind.Schrund)
            {
                double middle = (c.MinZ + c.MaxZ) * 0.5;
                Plant(feet, c, cell, c.MinX - WandOffset, middle, -1, 0, WandOffset);
                Plant(feet, c, cell, c.MaxX + WandOffset, middle, 1, 0, WandOffset);
                WandsAbove(c, cell, feet);
                return;
            }

            double length = c.MaxZ - c.MinZ;
            int count = Math.Max(2, (int)Math.Floor((length - 8) / WandSpacing) + 1);
            double first = c.MinZ + (length - (count - 1) * WandSpacing) * 0.5;

            for (int side = -1; side <= 1; side += 2)
            {
                bool onBridge = c.Kind == CrevasseKind.Bowl && side < 0 == (c.Piece == 1);
                bool inFork = c.Kind == CrevasseKind.Fork && side < 0 == (c.Piece == 1);
                double offset = onBridge ? BridgeWandOffset : WandOffset;
                for (int k = 0; k < count; k++)
                {
                    double z = first + k * WandSpacing;

                    // Nobody rides down between a fork's arms who has not jumped in: every other one will do
                    if (inFork && (k & 1) == 1 && z > cell[1].MinZ) continue;
                    double x = c.EdgeX(side, z, c.Kind == CrevasseKind.Slot ? 2.4 : WandOffset) + side * offset;
                    Plant(feet, c, cell, x, z, side, 0, inFork ? InForkRoom : offset);
                }
            }
            if (c.Kind == CrevasseKind.Bowl) WandsAbove(c, cell, feet);
        }

        // A row of wands along the uphill edge of a hole that lies across the slope
        private static void WandsAbove(Crevasse c, Crevasse[] cell, List<WandFoot> feet)
        {
            const double q = GlacierLayout.Quad;
            double width = c.MaxX - c.MinX;
            int count = Math.Max(2, (int)Math.Round(width / FrontSpacing));
            for (int k = 0; k < count; k++)
            {
                double x = c.MinX + (k + 0.5) * width / count;
                int top = c.Bottom;
                for (int qa = (int)Math.Floor((x - WandOffset) / q); qa <= (int)Math.Floor((x + WandOffset) / q); qa++)
                {
                    for (int qb = c.Top; qb < top; qb++)
                    {
                        if (c.ContainsQuad(qa, qb)) top = qb;
                    }
                }
                Plant(feet, c, cell, x, top * q - WandOffset, 0, -1, WandOffset);
            }
        }

        // Stands a wand there, unless another hole of the cell is nearer than room to it or one of this hole's stands there already
        private static void Plant(List<WandFoot> feet, Crevasse c, Crevasse[] cell, double x, double z, int awayX, int awayZ, double room)
        {
            for (int k = 0; k < cell.Length; k++)
            {
                if (k != c.Piece && cell[k].Distance(x, z) < room - 1e-6) return;
            }
            foreach (WandFoot foot in feet)
            {
                if (Math.Abs(foot.X - x) < WandOffset && Math.Abs(foot.Z - z) < WandOffset) return;
            }
            feet.Add(new WandFoot { X = x, Z = z, AwayX = awayX, AwayZ = awayZ });
        }

        #region Walls

        // One place on a hole's rim (a corner of the ground's grid or the middle of an edge): where it is,
        // which way the hole lies (not a unit vector: 1 across each edge it is on) and its own dice
        private struct Station
        {
            public Vec3 Rim;
            public float InX, InZ;
            public float Stretch;       // how much of the usual reach it has
            public int KeyX, KeyZ;
            public int Seed;

            public float U(int line) => (float)TerrainFeatures.U01(Seed, unchecked(KeyX * 32 + line), KeyZ, SaltTear);

            /// <summary>The point out metres into the hole and down metres below the rim.</summary>
            public Vec3 At(float reach, float down)
            {
                return new Vec3(Rim.X + InX * reach * Stretch, Rim.Y - down, Rim.Z + InZ * reach * Stretch);
            }

            /// <summary>The corner of the wall on line k.</summary>
            public Vec3 Line(int k)
            {
                float reach = LineLeast[k] + (LineMost[k] - LineLeast[k]) * U(k);
                bool shifts = k > 0 && k < LineDepth.Length - 1;
                float depth = shifts ? LineDepth[k] * (1f + StrataShift * (2f * U(k + 8) - 1f)) : LineDepth[k];
                return At(reach, k == 0 ? 0f : depth);
            }
        }

        private static void Walls(ModelBuilder b, int seed, Crevasse c, Grid chunk, Func<float, float, float> height)
        {
            int n = chunk.Cells;
            int i0 = Math.Max(0, (int)Math.Floor((c.MinX - chunk.MinX) / chunk.Spacing));
            int i1 = Math.Min(n - 1, (int)Math.Ceiling((c.MaxX - chunk.MinX) / chunk.Spacing));
            int j0 = Math.Max(0, (int)Math.Floor((c.MinZ - chunk.MinZ) / chunk.Spacing));
            int j1 = Math.Min(n - 1, (int)Math.Ceiling((c.MaxZ - chunk.MinZ) / chunk.Spacing));

            float piece = c.Kind == CrevasseKind.Slot ? OverhangPiece : OtherOverhangPiece;
            for (int j = j0; j <= j1; j++)
            {
                // The black floor, far below: the row's open cells in one piece, level across
                int from = -1, to = -1;
                for (int i = i0; i <= i1; i++)
                {
                    if (!Holds(c, chunk.CellX(i), chunk.CellZ(j))) continue;
                    if (from < 0) from = i;
                    to = i + 1;
                }
                if (from < 0) continue;
                Floor(b, chunk, from, to, j, height);

                for (int i = from; i < to; i++)
                {
                    // A wall wherever the next cell is solid, facing into the hole. Two holes of a cell may
                    // meet: then there is none between them
                    if (!chunk.Open(i - 1, j)) Wall(b, seed, piece, chunk, i, j, i, j + 1, 1, 0, height);
                    if (!chunk.Open(i + 1, j)) Wall(b, seed, piece, chunk, i + 1, j, i + 1, j + 1, -1, 0, height);
                    if (!chunk.Open(i, j - 1)) Wall(b, seed, piece, chunk, i, j, i + 1, j, 0, 1, height);
                    if (!chunk.Open(i, j + 1)) Wall(b, seed, piece, chunk, i, j + 1, i + 1, j + 1, 0, -1, height);
                }
            }
        }

        private static void Floor(ModelBuilder b, Grid chunk, int from, int to, int j, Func<float, float, float> height)
        {
            float x0 = chunk.LocalX(from), x1 = chunk.LocalX(to), z0 = chunk.LocalZ(j), z1 = chunk.LocalZ(j + 1);
            b.Paint(AbyssPart, AbyssColor, 0.2f);
            Vec3 f00 = new Vec3(x0, height(x0, z0) - FloorDepth, z0), f10 = new Vec3(x1, height(x1, z0) - FloorDepth, z0);
            Vec3 f01 = new Vec3(x0, height(x0, z1) - FloorDepth, z1), f11 = new Vec3(x1, height(x1, z1) - FloorDepth, z1);
            b.Triangle(f00, f01, f11, Vec3.Up);
            b.Triangle(f00, f11, f10, Vec3.Up);
        }

        // The corner (i, j) of the ground's grid as a place on a hole's rim: the hole lies toward its open cells
        private static Station Corner(int seed, Grid chunk, int i, int j, Func<float, float, float> height)
        {
            double wx = chunk.VertexX(i), wz = chunk.VertexZ(j);
            float x = chunk.LocalX(i), z = chunk.LocalZ(j);
            var station = new Station { Rim = new Vec3(x, height(x, z), z), Seed = seed, KeyX = Key(wx), KeyZ = Key(wz) };

            int open = 0;
            float ix = 0f, iz = 0f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    if (!chunk.Open(sx < 0 ? i - 1 : i, sz < 0 ? j - 1 : j)) continue;
                    open++;
                    ix += sx;
                    iz += sz;
                }
            }

            station.InX = Math.Sign(ix);
            station.InZ = Math.Sign(iz);
            station.Stretch = open == 1 ? NotchReach : (open == 3 ? JutReach : 1f);
            return station;
        }

        private static int Key(double world) => (int)Math.Round(world * 2);

        /// <summary>One edge of a hole, corner (i0, j0) to corner (i1, j1): the torn wall below it, the cornice and icicles over it.</summary>
        private static void Wall(ModelBuilder b, int seed, float piece, Grid chunk, int i0, int j0, int i1, int j1, int inX, int inZ,
            Func<float, float, float> height)
        {
            var inward = new Vec3(inX, 0f, inZ);
            Station p = Corner(seed, chunk, i0, j0, height), q = Corner(seed, chunk, i1, j1, height);

            Vec3 pt = p.Line(0), qt = q.Line(0);
            for (int k = 1; k < LineDepth.Length; k++)
            {
                switch (k)
                {
                    case 1: b.Paint(LipPart, LipColor, LipGlow, 0.8f); break;
                    case 2: case 4: b.Paint(WallPart, WallColor, WallGlow, 0.8f); break;
                    case 3: case 5: b.Paint(DeepPart, DeepColor, DeepGlow, 0.7f); break;
                    default: b.Paint(AbyssPart, AbyssColor, ArtColor.Black, 0.2f); break;
                }
                Vec3 pb = p.Line(k), qb = q.Line(k);
                b.Triangle(pt, qt, qb, inward);
                b.Triangle(pt, qb, pb, inward);
                pt = pb;
                qt = qb;
            }

            // The rim is straight between the two corners, so the places between them are on it too
            int pieces = Math.Max(1, (int)Math.Round(chunk.Spacing / piece));
            Station a = p;
            for (int k = 1; k <= pieces; k++)
            {
                Station d = q;
                if (k < pieces)
                {
                    double t = k / (double)pieces;
                    d = new Station
                    {
                        Rim = Vec3.Lerp(p.Rim, q.Rim, (float)t), InX = inX, InZ = inZ, Stretch = 1f, Seed = seed,
                        KeyX = Key(chunk.VertexX(i0) + (chunk.VertexX(i1) - chunk.VertexX(i0)) * t),
                        KeyZ = Key(chunk.VertexZ(j0) + (chunk.VertexZ(j1) - chunk.VertexZ(j0)) * t)
                    };
                }
                Cornice(b, a, d, inward, height);
                if (d.U(24) < 0.42f) Icicle(b, a, d);
                a = d;
            }
        }

        // How much the wind has built the cornice out at a place, 0 to 1, over some 20 m of the lip
        private static float Blown(in Station s)
        {
            float blown = (float)TerrainFeatures.ValueNoise(s.Seed, s.KeyX * 0.04 + 0.3, s.KeyZ * 0.028 + 0.7, SaltTear);
            return Math.Max(0f, Math.Min(1f, 1.8f * blown - 0.45f));
        }

        // How far the cornice reaches over the hole at a place: a hand's breadth where it has just broken
        // away, a metre and a half where it is built out
        private static float CorniceReach(in Station s)
        {
            float reach = 0.18f + 0.42f * s.U(20) + 0.95f * Blown(in s) * (0.55f + 0.45f * s.U(23));
            return Math.Min(reach * s.Stretch, MostReach) / Math.Max(0.01f, s.Stretch);
        }

        private static float CorniceDrop(in Station s) => 0.35f + 0.35f * s.U(21) + 0.5f * Blown(in s);

        // The cornice's section at a place: its back buried in the snow, its crest, its edge and its foot on the wall
        private static void Section(in Station s, Func<float, float, float> height, out Vec3 back, out Vec3 crest, out Vec3 edge, out Vec3 foot)
        {
            float bx = s.Rim.X - s.InX * OverhangBack, bz = s.Rim.Z - s.InZ * OverhangBack;
            float y = height(bx, bz);
            if (float.IsNaN(y) || float.IsInfinity(y)) y = s.Rim.Y;

            // Behind the lip, a little under the snow, so it never floats
            back = new Vec3(bx, y - 0.12f, bz);
            crest = new Vec3(s.Rim.X - s.InX * 0.2f, s.Rim.Y + 0.14f + 0.22f * s.U(22) + 0.35f * Blown(in s), s.Rim.Z - s.InZ * 0.2f);
            edge = s.At(CorniceReach(in s), -0.02f);
            foot = s.At(0.02f, CorniceDrop(in s));
        }

        /// <summary>The snow over the lip from one place to the next. Its edge is as jagged as the places' reaches differ.</summary>
        private static void Cornice(ModelBuilder b, in Station p, in Station q, Vec3 inward, Func<float, float, float> height)
        {
            Section(in p, height, out Vec3 a0, out Vec3 a1, out Vec3 a2, out Vec3 a3);
            Section(in q, height, out Vec3 c0, out Vec3 c1, out Vec3 c2, out Vec3 c3);

            b.Paint(SnowPart, SnowColor, 0.3f);
            Vec3 up = Vec3.Up;
            b.Triangle(a0, c0, c1, up - inward * 0.5f);
            b.Triangle(a0, c1, a1, up - inward * 0.5f);
            b.Triangle(a1, c1, c2, up + inward * 0.5f);
            b.Triangle(a1, c2, a2, up + inward * 0.5f);
            b.Triangle(a2, c2, c3, inward - up);
            b.Triangle(a2, c3, a3, inward - up);
        }

        // An icicle from the cornice's underside, between the two places
        private static void Icicle(ModelBuilder b, in Station p, in Station q)
        {
            float at = 0.2f + 0.6f * q.U(25), length = 0.5f + 1.1f * q.U(26), radius = 0.09f + 0.1f * q.U(27);
            Vec3 edge = Vec3.Lerp(p.At(CorniceReach(in p), 0.02f), q.At(CorniceReach(in q), 0.02f), at);
            Vec3 foot = Vec3.Lerp(p.At(0.02f, CorniceDrop(in p)), q.At(0.02f, CorniceDrop(in q)), at);
            Vec3 top = Vec3.Lerp(foot, edge, 0.55f) + Vec3.Up * 0.08f;

            b.Paint(LipPart, LipColor, LipGlow, 0.8f);
            b.Tube(top, top - Vec3.Up * length, radius, 0f, 3, false, false);
        }

        #endregion

        #region Bridges

        /// <summary>
        /// Where a crevasse's snow bridges have fallen in: the first row of each on the quad grid (their
        /// middle stands two metres into it). None on most, one or two on some, always well inside it; only on
        /// the long kinds, for a rung is too short and a bowl has a bridge that stands.
        /// </summary>
        public static int BridgeRows(int seed, Crevasse c, int[] rows)
        {
            if (c.Kind == CrevasseKind.Ladder || c.Kind == CrevasseKind.Bowl || c.Kind == CrevasseKind.Schrund || c.Piece > 0) return 0;
            double u = TerrainFeatures.U01(seed, c.Column, c.Row, SaltBridge);
            int count = u < 0.45 ? 0 : (u < 0.85 ? 1 : 2);
            int length = c.Bottom - c.Top;
            for (int k = 0; k < count; k++)
            {
                double at = (k + 0.25 + 0.5 * TerrainFeatures.U01(seed, c.Column * 4 + k, ~c.Row, SaltBridge)) / count;
                rows[k] = c.Top + 11 + (int)Math.Floor(at * (length - 22));
            }
            return count;
        }

        private static void Bridges(ModelBuilder b, int seed, Crevasse c, Grid chunk, Func<float, float, float> height)
        {
            var rows = new int[2];
            int count = BridgeRows(seed, c, rows);
            for (int k = 0; k < count; k++)
            {
                if (!c.TryGetSpan(rows[k], out int first, out int end) || end - first < 2) continue;

                // Only where the whole of it hangs from this chunk's own snow
                double left = first * GlacierLayout.Quad, right = end * GlacierLayout.Quad, z = (rows[k] + 0.5) * GlacierLayout.Quad;
                if (left < chunk.MinX + 1 || right > chunk.MaxX - 1 || z < chunk.MinZ + 6 || z > chunk.MaxZ - 6) continue;

                var look = new ArtRandom(unchecked((int)TerrainFeatures.Hash(seed, c.Column, rows[k], SaltBridge)));
                float x0 = (float)(left - chunk.CentreX), x1 = (float)(right - chunk.CentreX), mid = (float)(z - chunk.CentreZ);
                float wide = x1 - x0;
                Stump(b, ref look, x0, 1f, mid, wide * look.Range(0.18f, 0.32f), height);
                Stump(b, ref look, x1, -1f, mid, wide * look.Range(0.18f, 0.32f), height);

                // The middle of it, wedged askew between the walls
                float low = Math.Min(height(x0, mid), height(x1, mid));
                b.Push();
                b.Translate(x0 + wide * look.Range(0.42f, 0.58f), low - look.Range(4.2f, 6.2f), mid + look.Range(-1f, 1f));
                b.RotateY(look.Range(-25f, 25f));
                b.RotateZ(look.Range(14f, 30f) * (look.Next() < 0.5f ? -1f : 1f));
                b.RotateX(look.Range(-14f, 14f));
                int dice = look.Range(0, 9999);
                b.Scale(wide * look.Range(0.2f, 0.27f), look.Range(0.9f, 1.3f), look.Range(1.9f, 2.7f));
                b.Paint(LipPart, LipColor, LipGlow, 0.8f);
                b.Ball(1f, 1, 0.16f, dice);
                b.Translate(0f, 0.35f, 0f);
                b.Paint(SnowPart, SnowColor, 0.3f);
                b.Scale(0.95f, 0.75f, 0.95f);
                b.Ball(1f, 1, 0.12f, dice + 1);
                b.Pop();
            }
        }

        /// <summary>
        /// What is left of a bridge at one lip: a slab of snow on blue ice that sags out over the
        /// hole and ends in a broken edge, a different length at every place across it.
        /// </summary>
        private static void Stump(ModelBuilder b, ref ArtRandom look, float x, float side, float z, float reach, Func<float, float, float> height)
        {
            const int Places = 5;
            float half = look.Range(2.6f, 3.8f);
            var root = new Vec3[Places];
            var tip = new Vec3[Places];
            var under = new Vec3[Places];
            var foot = new Vec3[Places];
            for (int i = 0; i < Places; i++)
            {
                float t = i / (Places - 1f) * 2f - 1f;
                float at = z + t * half;
                float y = height(x, at);
                float far = reach * (1f - 0.45f * t * t) * look.Range(0.72f, 1.2f);
                float sag = far * look.Range(0.24f, 0.36f);
                root[i] = new Vec3(x - side * 0.6f, y + 0.12f, at);
                tip[i] = new Vec3(x + side * far, y - sag, at + look.Range(-0.35f, 0.35f));
                under[i] = new Vec3(tip[i].X - side * look.Range(0.1f, 0.7f), tip[i].Y - look.Range(0.6f, 1.1f), tip[i].Z);
                foot[i] = new Vec3(x + side * 0.05f, y - look.Range(2.1f, 3.1f), at);
            }

            Vec3 outward = new Vec3(side, 0f, 0f);
            for (int i = 0; i + 1 < Places; i++)
            {
                b.Paint(SnowPart, SnowColor, 0.3f);
                b.Triangle(root[i], root[i + 1], tip[i + 1], Vec3.Up);
                b.Triangle(root[i], tip[i + 1], tip[i], Vec3.Up);
                b.Paint(LipPart, LipColor, LipGlow, 0.8f);
                b.Triangle(tip[i], tip[i + 1], under[i + 1], outward);
                b.Triangle(tip[i], under[i + 1], under[i], outward);
                b.Triangle(under[i], under[i + 1], foot[i + 1], outward - Vec3.Up);
                b.Triangle(under[i], foot[i + 1], foot[i], outward - Vec3.Up);
            }
            for (int e = 0; e < Places; e += Places - 1)
            {
                var away = new Vec3(0f, 0f, e == 0 ? -1f : 1f);
                b.Triangle(root[e], tip[e], under[e], away);
                b.Triangle(root[e], under[e], foot[e], away);
            }
        }

        #endregion

        #region Wands

        private static void Wands(ModelBuilder b, int seed, Crevasse c, Crevasse[] cell, Grid chunk, Func<float, float, float> height)
        {
            var feet = new List<WandFoot>(32);
            WandFeet(c, cell, feet);

            foreach (WandFoot foot in feet)
            {
                double wx = foot.X, wz = foot.Z;

                // Every wand belongs to the one chunk its foot is in
                if (wx < chunk.MinX || wx >= chunk.MaxX || wz < chunk.MinZ || wz >= chunk.MaxZ) continue;

                float x = (float)(wx - chunk.CentreX);
                float z = (float)(wz - chunk.CentreZ);
                float y = height(x, z);
                if (float.IsNaN(y) || float.IsInfinity(y)) continue;

                var look = new ArtRandom(unchecked((int)TerrainFeatures.Hash(seed, (int)Math.Floor(wx), (int)Math.Floor(wz), WandSalt)));
                Wand(b, ref look, x, y, z, foot.AwayX < 0 ? 180f : foot.AwayX > 0 ? 0f : 90f, c.Kind == CrevasseKind.Slot);
            }
        }

        /// <summary>
        /// A bamboo marker wand: a pole, with a knuckle where there are only a few of them, its top painted and glowing, a pennant
        /// and a knob. The pennant flies away from the crevasse (away: degrees from +x), so the tips read as a fence line.
        /// </summary>
        private static void Wand(ModelBuilder b, ref ArtRandom look, float x, float y, float z, float away, bool knuckle)
        {
            float lean = look.Range(-5f, 5f);
            float tilt = look.Range(-4f, 4f);
            float flagYaw = look.Range(-30f, 30f);

            b.Push();
            b.Translate(x, y, z);
            b.RotateZ(lean);
            b.RotateX(tilt);

            // Ends buried in the snow or hidden under the tip need no caps
            b.Paint(PolePart, PoleColor, 0.45f);
            b.Tube(new Vec3(0f, -0.3f, 0f), new Vec3(0f, 2.2f, 0f), 0.08f, 0.065f, 4, false, false);
            if (knuckle) b.Tube(new Vec3(0f, 1.1f, 0f), new Vec3(0f, 1.2f, 0f), 0.1f, 0.1f, 4, false, false);

            b.Paint(TipPart, TipColor, TipGlow, 0.5f);
            b.Tube(new Vec3(0f, 2.2f, 0f), new Vec3(0f, WandHeight - 0.08f, 0f), 0.075f, 0.065f, 4, false, false);
            b.Tube(new Vec3(0f, WandHeight - 0.13f, 0f), new Vec3(0f, WandHeight - 0.02f, 0f), 0f, 0.12f, 4, false, false);
            b.Tube(new Vec3(0f, WandHeight - 0.02f, 0f), new Vec3(0f, WandHeight + 0.09f, 0f), 0.12f, 0f, 4, false, false);

            // The pennant, flying outward from the crevasse
            b.Push();
            b.RotateY(away + flagYaw);
            Vec3 high = new Vec3(0.05f, WandHeight - 0.1f, 0f);
            Vec3 low = new Vec3(0.05f, WandHeight - 0.55f, 0f);
            Vec3 point = new Vec3(0.72f, WandHeight - 0.34f, 0f);
            b.Triangle(high, low, point, new Vec3(0f, 0f, 1f));
            b.Triangle(high, low, point, new Vec3(0f, 0f, -1f));
            b.Pop();

            b.Pop();
        }

        #endregion

        private static bool Holds(Crevasse c, double x, double z)
        {
            return c.ContainsQuad((int)Math.Floor(x / GlacierLayout.Quad), (int)Math.Floor(z / GlacierLayout.Quad));
        }

        /// <summary>A chunk's vertex grid in world and chunk-local terms (the same sums as its mesh).</summary>
        private readonly struct Grid
        {
            private readonly int _chunkX;
            private readonly int _chunkZ;
            private readonly double _size;
            private readonly int _resolution;

            public readonly int Cells;
            public readonly double Spacing;
            public readonly double MinX, MaxX, MinZ, MaxZ;
            public readonly double CentreX, CentreZ;

            // Which cells are holes, with a row of the neighbours' all round
            private readonly bool[] _open;

            public Grid(int chunkX, int chunkZ, double size, int resolution)
            {
                _chunkX = chunkX;
                _chunkZ = chunkZ;
                _size = size;
                _resolution = resolution;
                Cells = resolution - 1;
                Spacing = size / Cells;
                MinX = GlacierMesh.VertexCoord(chunkX, size, resolution, 0);
                MaxX = GlacierMesh.VertexCoord(chunkX, size, resolution, Cells);
                MinZ = GlacierMesh.VertexCoord(chunkZ, size, resolution, 0);
                MaxZ = GlacierMesh.VertexCoord(chunkZ, size, resolution, Cells);
                CentreX = chunkX * size;
                CentreZ = chunkZ * size;
                _open = new bool[(Cells + 2) * (Cells + 2)];
            }

            /// <summary>Marks the cells these holes leave out of the mesh.</summary>
            public void Tear(List<Crevasse> holes)
            {
                for (int j = -1; j <= Cells; j++)
                {
                    double z = CellZ(j);
                    foreach (Crevasse c in holes)
                    {
                        if (z < c.MinZ || z > c.MaxZ) continue;
                        for (int i = -1; i <= Cells; i++)
                        {
                            if (Holds(c, CellX(i), z)) _open[(j + 1) * (Cells + 2) + i + 1] = true;
                        }
                    }
                }
            }

            /// <summary>True where cell (i, j) is a hole: a chunk's own, or one of the row round it (-1 or Cells).</summary>
            public bool Open(int i, int j) => _open[(j + 1) * (Cells + 2) + i + 1];

            public double VertexX(int i) => GlacierMesh.VertexCoord(_chunkX, _size, _resolution, i);
            public double VertexZ(int j) => GlacierMesh.VertexCoord(_chunkZ, _size, _resolution, j);
            public double CellX(int i) => GlacierMesh.CellCentre(_chunkX, _size, _resolution, i);
            public double CellZ(int j) => GlacierMesh.CellCentre(_chunkZ, _size, _resolution, j);

            // Chunk-local vertex positions, as the chunk lays its vertices out
            public float LocalX(int i) => (float)(-_size / 2 + i * Spacing);
            public float LocalZ(int j) => (float)(-_size / 2 + j * Spacing);
        }
    }
}
