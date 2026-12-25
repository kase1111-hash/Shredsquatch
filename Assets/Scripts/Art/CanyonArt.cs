using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What stands in a canyon beside its walls (CanyonShape's dressing): the split rock in the chamber, logs drifted over to hop,
    /// bridges of rock from rim to rim, falls of blue ice down the walls, lanterns, strings of flags and the lime band on the lip. All
    /// of it goes into the same model as the walls (CanyonFaces), in the drawing chunk's space, and each piece belongs to the stretch
    /// its own middle lies in. The colours are a holiday's: nothing here is a hazard's orange or a crevasse's black.
    /// </summary>
    public static class CanyonArt
    {
        public const string IcePart = "CanyonFall", DeepIcePart = "CanyonFallDeep", WoodPart = "CanyonWood", LampPart = "CanyonLamp", LimePart = "CanyonLime", FlagPart = "CanyonFlag";
        public const int SaltCanyonArt = 691;

        /// <summary>Where the lime band on the lip begins, metres before it, and half its width.</summary>
        public const double LipBand = 3.2, LipBandHalf = 7;

        /// <summary>A lantern hangs this high over the foot of its wall (m) and this far out from the rock's line.</summary>
        public const double LampHigh = 5, LampOut = 1.9;

        private static readonly ArtColor Ice = new ArtColor(0.62f, 0.88f, 1.00f), IceGlow = new ArtColor(0.03f, 0.08f, 0.12f);
        private static readonly ArtColor Deep = new ArtColor(0.24f, 0.62f, 0.92f), DeepGlow = new ArtColor(0.01f, 0.06f, 0.12f);
        private static readonly ArtColor Bark = new ArtColor(0.45f, 0.28f, 0.17f), CutEnd = new ArtColor(0.86f, 0.66f, 0.42f);
        private static readonly ArtColor Warm = new ArtColor(1.00f, 0.80f, 0.42f), WarmGlow = new ArtColor(1.10f, 0.62f, 0.20f);
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor[] Flags = { new ArtColor(1.00f, 0.80f, 0.16f), new ArtColor(0.10f, 0.72f, 0.72f), new ArtColor(1.00f, 0.36f, 0.42f) };

        // One canyon being dressed: heights are asked for in course metres, points are put down in the drawing space
        private sealed class Work
        {
            public BigRide Ride;
            public CanyonShape.Canyon C;
            public CanyonWall Left, Right;
            public Func<double, double, double> Snow;
            public double OriginX, OriginZ;
            public bool Light;
            public ModelBuilder B;
            public RockFaceArt.Built Out;

            public Vec3 At(double u, double y, double v) => new Vec3((float)(Ride.X + u - OriginX), (float)y, (float)(Ride.Z + v - OriginZ));

            public double Ground(double u, double v) => Snow(Ride.X + u, Ride.Z + v);

            /// <summary>The slope as it would be without the canyon.</summary>
            public double Rim(double u, double v) => Left.Bare(Ride.X + u, Ride.Z + v);

            public double Middle(double v) => CanyonShape.MiddleAt(in C, v);

            public double Rock(int side, double v) => CanyonShape.RockAt(in C, side, v);

            public double Dice(int a, int b) => TerrainFeatures.U01(Ride.Id, a, b, SaltCanyonArt);

            public void Rocky(int layer) => B.Paint(layer == 0 ? RockFaceArt.RockPart : RockFaceArt.RockPart + (layer + 1), CanyonFaces.RockOf(Ride.Id, layer), 0.1f);

            public void Shade() => B.Paint(RockFaceArt.DarkPart, CanyonFaces.RockOf(Ride.Id, 0).Scaled(0.7f), 0.1f);

            public void White() => B.Paint(GroundScatter.SnowPart, CanyonArt.Snow, 0.3f);
        }

        /// <summary>
        /// Adds everything of the canyon whose middle lies in course z [minZ, maxZ) to a model: what is drawn, what is ridden into
        /// (its own solids) and what is ridden on (the cap). snow: the drawn snow's height at a course (x, z), as the walls have it.
        /// </summary>
        public static void AddTo(RockFaceArt.Built into, in BigRide ride, double minZ, double maxZ, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            if (into == null || snow == null) return;
            var w = new Work
            {
                Ride = ride, C = CanyonShape.Of(in ride), Snow = snow, OriginX = originX, OriginZ = originZ, Light = light,
                Left = new CanyonWall(in ride, -1, snow), Right = new CanyonWall(in ride, 1, snow), B = new ModelBuilder("CanyonDressing"), Out = into
            };
            bool Here(double v) => w.Ride.Z + v >= minZ && w.Ride.Z + v < maxZ;

            if (Here(CanyonShape.LipV - 1)) PutLipBand(w);
            CanyonShape.Island(in w.C, out double islandU, out double islandV);
            if (Here(islandV)) PutIsland(w, islandU, islandV);
            for (int k = 0; k < CanyonShape.Logs; k++)
            {
                double v = CanyonShape.LogV(in w.C, k);
                if (Here(v)) PutLog(w, k, v);
            }
            for (int k = 0; k < CanyonShape.Bridges; k++)
            {
                if (CanyonShape.TryBridge(in w.C, k, out double v) && Here(v)) PutBridge(w, k, v);
            }
            for (int k = 0; k < CanyonShape.Falls; k++)
            {
                if (CanyonShape.TryFall(in w.C, k, out int side, out double v, out double half) && Here(v)) PutFall(w, k, side, v, half);
            }
            for (int k = 0; k < CanyonShape.Lamps; k++)
            {
                CanyonShape.Lamp(in w.C, k, out int side, out double v);
                if (Here(v)) PutLamp(w, side, v);
            }
            for (int k = 0; k < 2; k++)
            {
                if (Here(CanyonShape.FlagsV(k))) PutFlags(w, k, CanyonShape.FlagsV(k));
            }

            // The rock wears the walls' own texture, laid on it as on theirs when the mesh is made
            ArtModel model = w.B.Build();
            for (int i = 0; i < model.Parts.Count; i++)
            {
                if (model.Parts[i].Name.StartsWith(RockFaceArt.RockPart, StringComparison.Ordinal)) model.Parts[i].Texture = ArtTexture.Rock;
            }
            CouloirFaces.Merge(new RockFaceArt.Built { Model = model }, into);
        }

        #region Rock

        // The split rock: two halves of one boulder fallen apart along a crack, snow on their heads. The solid is one boat, point up the hill
        private static void PutIsland(Work w, double u, double v)
        {
            double across = u, at = v, foot = w.Ground(u, v);
            const double crack = 0.6;
            for (int half = 0; half < 2; half++)
            {
                double from = half == 0 ? -CanyonShape.IslandLong + 0.5 : crack, to = half == 0 ? -0.1 : CanyonShape.IslandLong - 0.5;
                double tall = CanyonShape.IslandHigh * (half == 0 ? 1 : 0.72);
                Vec3[] last = null;
                int rings = w.Light ? 3 : 4;
                for (int r = 0; r <= rings; r++)
                {
                    double up = r / (double)rings, y = r == 0 ? -1.2 : tall * up, share = 1 - 0.42 * up * up;

                    // The front half leans back against the other, which leans away
                    double lean = up * (half == 0 ? 0.5 : 0.9), mid = 0.5 * (from + to);
                    var ring = new Vec3[8];
                    for (int k = 0; k < 8; k++)
                    {
                        double angle = Math.PI * (k + 0.5) / 4, down = mid + (to - mid) * share * Math.Max(-1, Math.Min(1, 1.25 * Math.Sin(angle)));
                        double wide = Math.Max(0.35, CanyonShape.IslandAt(down) - 0.12) * share * Math.Max(-1, Math.Min(1, 1.3 * Math.Cos(angle)));
                        double rough = 0.9 + 0.1 * w.Dice(40 + half * 10 + r, k);
                        ring[k] = w.At(across + wide * rough, foot + y + (r == 0 ? 0 : 0.5 * (w.Dice(60 + half * 10 + r, k) - 0.5) * (r == rings ? 1.6 : 1)), at + down + lean);
                    }
                    if (last != null)
                    {
                        if (r == 2) w.Rocky(1);
                        else if (r == 1) w.Shade();
                        else w.Rocky(0);
                        Skin(w, last, ring);
                    }
                    last = ring;
                }
                w.White();
                Crown(w, last, 0.35f);
            }

            // A boat of eight corners, upright. Its lid is a deck that falls away down the hill, for whoever comes down on it from the rim
            var hull = new Vec3[8];
            double[] downs = { -1, -0.4, 0.2, 0.6, 1, 0.6, 0.2, -0.4 };
            for (int k = 0; k < 8; k++)
            {
                double down = downs[k] * CanyonShape.IslandLong, wide = CanyonShape.IslandAt(down * 0.9999);
                hull[k] = w.At(across + (k < 4 ? wide : -wide), foot, at + down);
            }
            List<Vec3> solid = w.Out.NewSolid();
            float low = (float)foot - 4f;
            double Lid(double down) => foot + CanyonShape.IslandHigh * 0.92 - 0.17 * (down + CanyonShape.IslandLong);
            Vec3 core0 = w.At(across, foot, at), top = w.At(across, Lid(0) + 0.25, at);
            for (int k = 0; k < 8; k++)
            {
                Vec3 a = hull[k], b = hull[(k + 1) % 8];
                var a0 = new Vec3(a.X, low, a.Z);
                var a1 = new Vec3(a.X, (float)Lid(downs[k] * CanyonShape.IslandLong), a.Z);
                var b0 = new Vec3(b.X, low, b.Z);
                var b1 = new Vec3(b.X, (float)Lid(downs[(k + 1) % 8] * CanyonShape.IslandLong), b.Z);
                Vec3 outward = (a + b) * 0.5f - core0;
                Wall(solid, a0, b0, b1, outward);
                Wall(solid, a0, b1, a1, outward);
                Wall(w.Out.Cap, a1, b1, top, Vec3.Up);
            }
        }

        // A bridge of rock from rim to rim: thick where it springs from the walls, thin over the middle, its back level with the rims under snow
        private static void PutBridge(Work w, int k, double v)
        {
            double middle = w.Middle(v), left = middle - w.Rock(-1, v), right = middle + w.Rock(1, v);
            const double into = 5.5;
            int pieces = w.Light ? 6 : 10;
            const int corners = 8;
            var rings = new Vec3[pieces + 1][];
            var tops = new Vec3[pieces + 1][];
            for (int p = 0; p <= pieces; p++)
            {
                double t = p / (double)pieces, u = left - into + (right - left + 2 * into) * t, out1 = Math.Abs(2 * t - 1);
                double back = 0.55 - 1.3 * Math.Pow(out1, 4), thick = CanyonShape.BridgeThick + 5.5 * out1 * out1 * out1 + 0.5 * w.Dice(100 + k, p);
                double half = CanyonShape.BridgeLong * (0.72 + 0.5 * out1 * out1) + 0.4 * (w.Dice(110 + k, p) - 0.5), shift = 0.8 * (w.Dice(120 + k, p) - 0.5);
                double Y(double down) => w.Rim(u, v + down) + back;
                var ring = new Vec3[corners];

                // Round from the back's upper edge: over it, down the lower side, under and up the side that faces the rider
                double[] down1 = { -0.72, 0.72, 1, 0.92, 0.55, -0.55, -0.92, -1 }, deep = { 0, 0, 0.3, 0.68, 1, 1, 0.68, 0.3 };
                for (int c = 0; c < corners; c++)
                {
                    double down = shift + half * down1[c] * (1 + (c > 1 ? 0.12 * (w.Dice(130 + 10 * k + c, p) - 0.5) : 0));
                    ring[c] = w.At(u, Y(down) - thick * deep[c] - (c > 1 ? 0.35 * w.Dice(150 + 10 * k + c, p) : 0), v + down);
                }
                rings[p] = ring;
                tops[p] = new[] { w.At(u, Y(shift - half * 0.8) + 0.02, v + shift - half * 0.8), w.At(u, Y(shift) + 0.38, v + shift), w.At(u, Y(shift + half * 0.8) + 0.02, v + shift + half * 0.8) };
            }

            for (int p = 0; p < pieces; p++)
            {
                Vec3[] a = rings[p], b = rings[p + 1];
                Vec3 core = Vec3.Zero;
                for (int c = 0; c < corners; c++) core += (a[c] + b[c]) * (0.5f / corners);
                for (int c = 1; c < corners; c++)
                {
                    int next = (c + 1) % corners;
                    if (c == 4) w.Shade();
                    else if (c == 2 || c == 6) w.Rocky(1);
                    else w.Rocky(0);
                    Vec3 outward = (a[c] + a[next] + b[c] + b[next]) * 0.25f - core;
                    w.B.Triangle(a[c], b[c], b[next], outward);
                    w.B.Triangle(a[c], b[next], a[next], outward);
                }

                // The snow on its back, a pillow over the edges
                w.White();
                Vec3[] s = tops[p], n = tops[p + 1];
                for (int c = 0; c < 2; c++)
                {
                    w.B.Triangle(s[c], n[c], n[c + 1], Vec3.Up);
                    w.B.Triangle(s[c], n[c + 1], s[c + 1], Vec3.Up);
                }
                Vec3 up1 = new Vec3(0f, 0f, -1f), down2 = new Vec3(0f, 0f, 1f);
                w.B.Triangle(a[0], b[0], n[0], up1);
                w.B.Triangle(a[0], n[0], s[0], up1);
                w.B.Triangle(a[1], b[1], n[2], down2);
                w.B.Triangle(a[1], n[2], s[2], down2);
            }

            // To ride over: the snow; to hit: the rest of it, one body
            List<Vec3> solid = w.Out.NewSolid();
            int step = pieces / 2;
            for (int p = 0; p < pieces; p += step)
            {
                Vec3[] a = rings[p], b = rings[p + step], s = tops[p], n = tops[p + step];
                Wall(w.Out.Cap, s[0], n[0], n[2], Vec3.Up);
                Wall(w.Out.Cap, s[0], n[2], s[2], Vec3.Up);
                Vec3 core = Vec3.Zero;
                for (int c = 0; c < corners; c++) core += (a[c] + b[c]) * (0.5f / corners);
                int[] rim = { 1, 2, 4, 5, 7, 0 };
                for (int c = 0; c + 1 < rim.Length; c++)
                {
                    Vec3 a0 = a[rim[c]], a1 = a[rim[c + 1]], b0 = b[rim[c]], b1 = b[rim[c + 1]], outward = (a0 + a1 + b0 + b1) * 0.25f - core;
                    Wall(solid, a0, b0, b1, outward);
                    Wall(solid, a0, b1, a1, outward);
                }
            }

            // Icicles under it, in two rows
            w.B.Paint(IcePart, Ice, IceGlow, 0.55f);
            int many = w.Light ? 4 : 9;
            for (int i = 0; i < many; i++)
            {
                double t = 0.28 + 0.44 * (i + 0.7 * w.Dice(170 + k, i)) / many;
                int p = Math.Min(pieces - 1, (int)(t * pieces));
                Vec3 at = rings[p][i % 2 == 0 ? 5 : 4], to = rings[p + 1][i % 2 == 0 ? 5 : 4];
                Vec3 root = at + (to - at) * (float)(t * pieces - p) + Vec3.Up * 0.25f;
                float tall = 0.9f + 1.5f * (float)w.Dice(180 + k, i);
                Icicle(w.B, root, tall, 0.14f + 0.08f * tall);
            }
        }

        #endregion

        #region Ice, wood and light

        // A frozen fall: ribs of ice side by side from the edge down to a spread foot, now light now deep
        private static void PutFall(Work w, int k, int side, double v, double half)
        {
            CanyonWall wall = side < 0 ? w.Left : w.Right;
            int ribs = w.Light ? 3 : 2 * (int)Math.Round(half) + 1, rows = w.Light ? 3 : 5;
            Vec3[] before = null, beforeRidge = null;
            for (int r = 0; r <= ribs; r++)
            {
                double s = -1 + 2.0 * r / ribs;
                Vec3[] edge = Rib(w, wall, side, v + s * half, 1 - 0.25 * s * s, 1.3, rows, k * 100 + r * 2);
                if (before != null)
                {
                    double m = s - 1.0 / ribs;
                    beforeRidge = Rib(w, wall, side, v + m * half, 1 - 0.25 * m * m, 1.95, rows, k * 100 + r * 2 + 1);
                    if ((r + k) % 3 == 0) w.B.Paint(DeepIcePart, Deep, DeepGlow, 0.55f);
                    else w.B.Paint(IcePart, Ice, IceGlow, 0.55f);
                    var outward = new Vec3(-side, 0.2f, 0f);
                    for (int i = 0; i < rows; i++)
                    {
                        w.B.Triangle(before[i], beforeRidge[i], beforeRidge[i + 1], outward);
                        w.B.Triangle(before[i], beforeRidge[i + 1], before[i + 1], outward);
                        w.B.Triangle(beforeRidge[i], edge[i], edge[i + 1], outward);
                        w.B.Triangle(beforeRidge[i], edge[i + 1], beforeRidge[i + 1], outward);
                    }
                }
                before = edge;
            }
        }

        // One line down a fall, from the rim to the foot: out over the rock by far (m), wider towards the foot
        private static Vec3[] Rib(Work w, CanyonWall wall, int side, double v, double share, double far, int rows, int key)
        {
            double z = w.Ride.Z + v, rock = w.Rock(side, v), x = wall.X(z), rim = wall.Lip(x, z) - 0.1, foot = wall.Foot(x, z) - 0.4;
            var line = new Vec3[rows + 1];
            for (int i = 0; i <= rows; i++)
            {
                double t = i / (double)rows, out1 = (far + 0.35 * (w.Dice(200 + key, i) - 0.5)) * share;
                double bulge = i == 0 ? -0.6 : out1 * (0.78 + 0.32 * t) + (i == rows ? 0.35 : 0);
                line[i] = w.At(w.Middle(v) + side * (rock - bulge), rim + (foot - rim) * (i == 0 ? 0 : t + 0.05 * (w.Dice(300 + key, i) - 0.5)), v);
            }
            return line;
        }

        private static void Icicle(ModelBuilder b, Vec3 root, float tall, float thick)
        {
            Vec3 tip = root - Vec3.Up * tall;
            for (int k = 0; k < 4; k++)
            {
                float one = k * MathF.PI / 2f, two = (k + 1) * MathF.PI / 2f;
                var a = new Vec3(MathF.Cos(one) * thick, 0f, MathF.Sin(one) * thick);
                var c = new Vec3(MathF.Cos(two) * thick, 0f, MathF.Sin(two) * thick);
                b.Triangle(root + a, root + c, tip, a + c);
            }
        }

        /// <summary>
        /// A log across the whole floor with the snow blown up against it from up the hill, so that the board rides up the drift and
        /// hops off the log: it is never a wall. The drift and the log's back are the cap.
        /// </summary>
        private static void PutLog(Work w, int k, double v)
        {
            // Square to the way the floor runs there
            double lean = CanyonShape.MiddleAt(in w.C, v + 1) - CanyonShape.MiddleAt(in w.C, v - 1), way = 0.5 * lean, long1 = Math.Sqrt(1 + way * way);
            double middle = w.Middle(v), wide = Math.Min(w.Rock(-1, v), w.Rock(1, v)) - 0.2, radius = 0.55 + 0.1 * w.Dice(400, k);
            double top = w.Ground(middle, v) + CanyonShape.LogHigh;
            double tilt = w.Rim(middle + 4, v - 4 * way) - w.Rim(middle - 4, v + 4 * way);

            // The log's back stands clear of the drift that is drawn; what is ridden goes right up to it
            const double bare = 0.4;

            // s metres along the log, d metres down the hill from it
            double U(double s, double d) => middle + (s + way * d) / long1;
            double V(double s, double d) => v + (d - way * s) / long1;
            double Back(double s) => top + tilt * s / 8;

            const int across = 6;
            double[] rows = { -CanyonShape.LogRamp, -4.2, -2.1, -0.25, 0.35, 0.8 };
            Vec3[] last = null, lastDrawn = null;
            for (int a = 0; a <= across; a++)
            {
                double s = -wide + 2 * wide * a / across;
                var line = new Vec3[rows.Length];
                var drawn = new Vec3[4];
                for (int r = 0; r < rows.Length; r++)
                {
                    double d = rows[r], snow = w.Ground(U(s, d), V(s, d)), t = 1 + d / CanyonShape.LogRamp;
                    double y = r < 4 ? snow - 0.12 + (Math.Max(Back(s), snow + 0.1) - 0.03 - snow + 0.12) * Math.Pow(t, 1.35) : r == 4 ? Math.Max(Back(s), snow + 0.1) - 0.06 : snow - 0.3;
                    line[r] = w.At(U(s, d), y, V(s, d));
                    if (r < 4) drawn[r] = line[r] - Vec3.Up * (float)(bare * Math.Pow(t, 4));
                }
                if (a > 0)
                {
                    for (int r = 0; r + 1 < rows.Length; r++)
                    {
                        Wall(w.Out.Cap, last[r], line[r], line[r + 1], Vec3.Up);
                        Wall(w.Out.Cap, last[r], line[r + 1], last[r + 1], Vec3.Up);

                        if (r > 2) continue;
                        w.White();
                        w.B.Triangle(lastDrawn[r], drawn[r], drawn[r + 1], Vec3.Up);
                        w.B.Triangle(lastDrawn[r], drawn[r + 1], lastDrawn[r + 1], Vec3.Up);
                    }
                }
                last = line;
                lastDrawn = drawn;
            }

            // The log, its two ends in the banks, a few stubs of branches and the cut face of one of them
            w.B.Paint(WoodPart, Bark, 0.15f).Texture(ArtTexture.Wood);
            Vec3 one = w.At(U(-wide - 1, 0.1), Back(-wide - 1) - radius, V(-wide - 1, 0.1)), two = w.At(U(wide + 1, 0.1), Back(wide + 1) - radius, V(wide + 1, 0.1));
            w.B.Tube(one, two, (float)radius, (float)radius * 0.86f, w.Light ? 6 : 8);
            for (int i = 0; i < (w.Light ? 2 : 5); i++)
            {
                double s = -wide + 2 * wide * (i + 0.2 + 0.6 * w.Dice(410 + k, i)) / 5, y = Back(s) - radius;
                Vec3 root = w.At(U(s, 0.3), y, V(s, 0.3));
                w.B.Tube(root, root + new Vec3((float)(w.Dice(420 + k, i) - 0.5), 0.1f, 0.75f), 0.13f, 0.07f, 5);
            }

            // Red and white rings painted round it, so that it is seen from above
            for (int i = -1; i <= 1; i++)
            {
                double s = i * 0.55 * wide;
                w.B.Paint(FlagPart + 2, Flags[2], 0.3f);
                Vec3 from = one + (two - one) * (float)((s - 0.45 + wide + 1) / (2 * wide + 2)), to = one + (two - one) * (float)((s + 0.45 + wide + 1) / (2 * wide + 2));
                w.B.Tube(from, to, (float)radius * 1.05f, (float)radius * 1.05f, w.Light ? 6 : 8, true, true);
            }
        }

        // A lantern on an arm out of the wall, with a cap of snow; its glass glows of itself, there is no light on it
        private static void PutLamp(Work w, int side, double v)
        {
            CanyonWall wall = side < 0 ? w.Left : w.Right;
            double z = w.Ride.Z + v, x = wall.X(z), rock = w.Rock(side, v), y = wall.Foot(x, z) + LampHigh, middle = w.Middle(v);
            Vec3 root = w.At(middle + side * (rock + 0.6), y + 0.5, v), end = w.At(middle + side * (rock - LampOut), y + 0.75, v);
            w.B.Paint(WoodPart, Bark, 0.15f).Texture(ArtTexture.Wood);
            w.B.Tube(root, end, 0.09f, 0.07f, 5);
            w.B.Push().Translate(end.X, end.Y - 0.98f, end.Z).Box(0.62f, 0.08f, 0.62f).Pop();
            w.B.Push().Translate(end.X, end.Y - 0.18f, end.Z).Box(0.62f, 0.1f, 0.62f).Pop();
            w.B.Paint(LampPart, Warm, WarmGlow, 0.5f);
            w.B.Push().Translate(end.X, end.Y - 0.58f, end.Z).Box(0.5f, 0.72f, 0.5f).Pop();
            w.White();
            w.B.Push().Translate(end.X, end.Y - 0.13f, end.Z).Cone(0.42f, 0.12f, 0.24f, 6, true, false).Pop();
        }

        // Flags in three colours on a line from a pole on one rim to a pole on the other
        private static void PutFlags(Work w, int k, double v)
        {
            double middle = w.Middle(v), left = middle - w.Rock(-1, v) - 1.2, right = middle + w.Rock(1, v) + 1.2;
            var ends = new Vec3[2];
            w.B.Paint(WoodPart, Bark, 0.15f).Texture(ArtTexture.Wood);
            for (int i = 0; i < 2; i++)
            {
                double u = i == 0 ? left : right, y = w.Rim(u, v);
                ends[i] = w.At(u, y + 3.2, v);
                w.B.Tube(w.At(u, y - 0.8, v), ends[i] + Vec3.Up * 0.2f, 0.12f, 0.09f, 6);
            }

            double span = right - left, sag = 0.11 * span;
            int many = (int)(span / 1.25);
            Vec3 Line(double t) => ends[0] + (ends[1] - ends[0]) * (float)t - Vec3.Up * (float)(4 * sag * t * (1 - t));
            Vec3 last = ends[0];
            for (int i = 1; i <= 8; i++)
            {
                Vec3 next = Line(i / 8.0);
                w.B.Tube(last, next, 0.035f, 0.035f, 3, false, false);
                last = next;
            }
            for (int i = 0; i < many; i++)
            {
                int colour = (i + k) % Flags.Length;
                w.B.Paint(FlagPart + colour, Flags[colour], 0.3f);
                Vec3 a = Line((i + 0.12) / many), b = Line((i + 0.88) / many), tip = (a + b) * 0.5f - Vec3.Up * 1.15f + new Vec3(0f, 0f, 0.35f * (float)(w.Dice(430 + k, i) - 0.3));
                w.B.Triangle(a, b, tip, new Vec3(0f, 0f, -1f));
                w.B.Triangle(a, b, tip, new Vec3(0f, 0f, 1f));
            }
        }

        // The lip's mark is that of every other takeoff on the mountain
        private static void PutLipBand(Work w)
        {
            SprayPaint.Paint(w.B, LimePart);
            // Three pieces side by side, each about as wide as a kicker's band, in facets small enough to follow the snow
            const int pieces = 3, facets = 3;
            const double lip = CanyonShape.LipV - 0.15, length = LipBand - 0.15;
            float[] backs = { 0f, 0.5f, 1f, 1f + SprayPaint.Over };
            Vec3 P(double u, float back) => w.At(u, w.Ground(u, lip - length * back) + 0.05, lip - length * back);
            for (int a = 0; a < pieces * facets; a++)
            {
                double u0 = LipBandHalf * (2.0 * a / (pieces * facets) - 1), u1 = LipBandHalf * (2.0 * (a + 1) / (pieces * facets) - 1);
                SprayPaint.Along(a / facets, pieces, out float from, out float to);
                float c0 = from + (to - from) * (a % facets) / facets, c1 = from + (to - from) * (a % facets + 1) / facets;
                for (int r = 0; r + 1 < backs.Length; r++)
                {
                    SprayBoards.Face(w.B, P(u0, backs[r]), P(u1, backs[r]), P(u1, backs[r + 1]), P(u0, backs[r + 1]), Vec3.Up,
                        SprayPaint.At(c0, backs[r]), SprayPaint.At(c1, backs[r]), SprayPaint.At(c1, backs[r + 1]), SprayPaint.At(c0, backs[r + 1]));
                }
            }
        }

        #endregion

        // The faces between two rings of corners, away from their middle
        private static void Skin(Work w, Vec3[] low, Vec3[] high)
        {
            Vec3 core = Vec3.Zero;
            for (int k = 0; k < low.Length; k++) core += (low[k] + high[k]) * (0.5f / low.Length);
            for (int k = 0; k < low.Length; k++)
            {
                int next = (k + 1) % low.Length;
                Vec3 outward = (low[k] + low[next] + high[k] + high[next]) * 0.25f - core;
                w.B.Triangle(low[k], low[next], high[next], outward);
                w.B.Triangle(low[k], high[next], high[k], outward);
            }
        }

        private static void Crown(Work w, Vec3[] ring, float lift)
        {
            Vec3 middle = Vec3.Zero;
            for (int k = 0; k < ring.Length; k++) middle += ring[k] * (1f / ring.Length);
            middle += Vec3.Up * lift;
            for (int k = 0; k < ring.Length; k++) w.B.Triangle(ring[k], ring[(k + 1) % ring.Length], middle, Vec3.Up);
        }

        // A triangle of a collider, facing outward
        private static void Wall(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-4f) return;
            bool flip = Vec3.Dot(normal, outward) < 0f;
            solid.Add(a);
            solid.Add(flip ? c : b);
            solid.Add(flip ? b : c);
        }
    }
}
