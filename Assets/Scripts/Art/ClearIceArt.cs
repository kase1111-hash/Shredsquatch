using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The formations of clear blue ice in the ice river's tunnel (ClearIceLayout). Each is a shell of flat faces that is seen through
    /// (GlassPart: ClearIceMaterial), with pale edges, cracks and a deep heart inside it and a collar of frost round its foot (IcicleArt's two
    /// parts, opaque): so it is seen in time at any speed, and is a handsome lump of blue ice should the glass ever come out opaque. Faces
    /// that are seen through are not sorted when they are drawn, and riders come from uphill: Finish puts those furthest down the slope
    /// first. Solid is the shell again, to ride into. In a chunk's own space. Engine-free.
    /// </summary>
    public static class ClearIceArt
    {
        public const string GlassPart = "ClearIce";

        public static readonly ArtColor Glass = new ArtColor(0.12f, 0.64f, 1.00f), GlassGlow = new ArtColor(0.01f, 0.17f, 0.29f);
        public const float Smoothness = 0.85f;

        /// <summary>How much of what is behind the glass it hides.</summary>
        public const float Alpha = 0.55f;

        /// <summary>Triangles of one formation at most, all its parts together, and of its solid.</summary>
        public const int MaxTriangles = 345, MaxSolid = 130;

        // The foot is this far under the bed (m)
        private const float Sink = 0.7f;

        public static ArtPart NewGlass() => new ArtPart { Name = GlassPart, Color = Glass, Emission = GlassGlow, Smoothness = Smoothness };

        // One formation being built
        private sealed class Work
        {
            public ClearIce Ice;
            public Vec3 Foot;           // its middle on the bed, in the chunk's space
            public Func<float, float, float> Bed;   // the bed's height at a place in the chunk's space
            public ArtPart Glass, Pale, Deep;
            public List<Vec3> Solid;
            public ArtRandom Dice;
            public bool Light;

            // Nothing sticks out of the room the layout has given it
            public Vec3 Within(Vec3 p)
            {
                p.X = Math.Max(Foot.X - Ice.HalfWide, Math.Min(Foot.X + Ice.HalfWide, p.X));
                p.Z = Math.Max(Foot.Z - Ice.HalfLong, Math.Min(Foot.Z + Ice.HalfLong, p.Z));
                return p;
            }
        }

        /// <summary>
        /// Adds one formation to the three parts and to the solid; any of them may be null, and is then left out. originX, originZ: the chunk's middle on the course; snow: the bed's height
        /// at a course place, in the chunk's heights. light: no heart, no cracks, for a shell that is opaque.
        /// </summary>
        public static void Add(in ClearIce ice, double originX, double originZ, Func<double, double, double> snow, ArtPart glass, ArtPart pale, ArtPart deep,
            List<Vec3> solid, bool light)
        {
            float x = (float)(ice.X - originX), z = (float)(ice.Z - originZ);
            var w = new Work
            {
                Ice = ice, Foot = new Vec3(x, (float)snow(ice.X, ice.Z), z), Bed = (a, b) => (float)snow(originX + a, originZ + b),
                Glass = glass, Pale = pale, Deep = deep, Solid = solid, Dice = new ArtRandom(ice.Id), Light = light
            };
            switch (ice.Kind)
            {
                case ClearIceKind.Column: Column(w); break;
                case ClearIceKind.Slab: Slab(w); break;
                case ClearIceKind.Fin: Fin(w); break;
                case ClearIceKind.Boulder: Boulder(w); break;
                case ClearIceKind.Crystals: Crystals(w); break;
                default: Arch(w); break;
            }
        }

        /// <summary>Adds what is to be ridden into: a body to each formation, two to an arch, for a rider slides off round the middle of what they touch.</summary>
        public static void AddSolids(in ClearIce ice, double originX, double originZ, Func<double, double, double> snow, RockFaceArt.Built built)
        {
            var solid = new List<Vec3>();
            Add(in ice, originX, originZ, snow, null, null, null, solid, true);
            if (ice.Kind != ClearIceKind.Arch)
            {
                built.NewSolid().AddRange(solid);
                return;
            }

            float middle = (float)(ice.X - originX);
            List<Vec3> left = built.NewSolid(), right = built.NewSolid();
            for (int i = 0; i < solid.Count; i += 3)
            {
                List<Vec3> leg = solid[i].X + solid[i + 1].X + solid[i + 2].X < 3f * middle ? left : right;
                leg.Add(solid[i]);
                leg.Add(solid[i + 1]);
                leg.Add(solid[i + 2]);
            }
        }

        /// <summary>Puts the glass's faces in the order they are to be drawn in: furthest down the slope first.</summary>
        public static void Finish(ArtPart glass)
        {
            int count = glass.TriangleCount;
            var order = new int[count];
            var far = new float[count];
            for (int i = 0; i < count; i++)
            {
                order[i] = i;
                far[i] = -(glass.Vertices[3 * i].Z + glass.Vertices[3 * i + 1].Z + glass.Vertices[3 * i + 2].Z);
            }
            Array.Sort(far, order);
            var vertices = new List<Vec3>(glass.Vertices);
            var normals = new List<Vec3>(glass.Normals);
            for (int i = 0; i < 3 * count; i++)
            {
                int from = 3 * order[i / 3] + i % 3;
                glass.Vertices[i] = vertices[from];
                glass.Normals[i] = normals[from];
            }
        }

        #region Shapes

        private static readonly float[] ColumnUp = { 0f, 0.07f, 0.26f, 0.52f, 0.78f, 0.93f, 1f }, ColumnWide = { 0.98f, 0.76f, 0.53f, 0.44f, 0.54f, 0.80f, 1f };
        private static readonly float[] BoulderUp = { 0f, 0.28f, 0.62f, 0.90f, 1f }, BoulderWide = { 0.90f, 1f, 0.84f, 0.50f, 0.20f };
        private static readonly float[] ArchTurn = { 0f, 14f, 38f, 64f, 90f, 116f, 142f, 166f, 180f };

        private static void Column(Work w)
        {
            const int sides = 7;
            float turn = w.Dice.Range(0f, 6f), lean = w.Dice.Range(-0.35f, 0.35f);
            var rings = new Vec3[ColumnUp.Length][];
            for (int r = 0; r < rings.Length; r++)
            {
                float t = ColumnUp[r];
                var middle = w.Foot + new Vec3(lean * MathF.Sin(3.14f * t), t * w.Ice.Height, 0f);
                rings[r] = Round(w, middle, ColumnWide[r] * w.Ice.HalfWide, ColumnWide[r] * w.Ice.HalfLong, sides, turn, 0.14f, r == 0 ? 0f : 0.02f * w.Ice.Height, r == 0);
            }
            Loft(w, rings, false, 0.36f);
            Collar(w, rings[0], 0.55f);
        }

        private static void Boulder(Work w)
        {
            const int sides = 7;
            float turn = w.Dice.Range(0f, 6f);
            var rings = new Vec3[BoulderUp.Length][];
            for (int r = 0; r < rings.Length; r++)
            {
                rings[r] = Round(w, w.Foot + Vec3.Up * (BoulderUp[r] * w.Ice.Height), BoulderWide[r] * w.Ice.HalfWide, BoulderWide[r] * w.Ice.HalfLong, sides, turn + 0.22f * r, 0.2f,
                    r == 0 ? 0f : 0.07f * w.Ice.Height, r == 0);
            }
            Loft(w, rings, true, 0.5f);
            Collar(w, rings[0], 0.5f);
        }

        private static void Slab(Work w)
        {
            float turn = w.Dice.Range(-0.35f, 0.35f), side = w.Dice.Next() < 0.5f ? -1f : 1f, lean = side * w.Dice.Range(0.35f, 0.95f), back = w.Dice.Range(-0.35f, 0.35f);
            float wide = w.Ice.HalfWide - Math.Abs(lean) * 0.6f - 0.1f, thick = w.Dice.Range(0.55f, 0.8f), cos = MathF.Cos(turn), sin = MathF.Sin(turn);
            float[] across = { -1f, -0.62f, 0.5f, 1f, 0.66f, -0.5f }, along = { 0.1f, 1f, 1f, -0.05f, -1f, -1f };
            float[] up = { 0f, 0.34f, 0.72f, 1f }, scale = { 1f, 0.98f, 0.80f, 0.42f };
            var rings = new Vec3[up.Length][];
            for (int r = 0; r < up.Length; r++)
            {
                rings[r] = new Vec3[across.Length];
                for (int k = 0; k < across.Length; k++)
                {
                    float a = across[k] * wide * scale[r] * w.Dice.Range(0.9f, 1.04f), b = along[k] * thick * (1f - 0.45f * up[r]) * w.Dice.Range(0.85f, 1.1f);

                    // Its top runs up to the side it leans to, broken off
                    float height = up[r] * w.Ice.Height * (1f - (r == 0 ? 0f : 0.16f * up[r] * (1f - side * across[k]))) - (r == 3 ? w.Dice.Range(0f, 0.35f) : 0f);
                    Vec3 p = w.Within(w.Foot + new Vec3(a * cos + b * sin + lean * (up[r] - 0.35f), 0f, b * cos - a * sin + back * up[r]));
                    p.Y = r == 0 ? w.Bed(p.X, p.Z) - Sink : w.Foot.Y + height;
                    rings[r][k] = p;
                }
            }
            Loft(w, rings, true, 0.45f);
            Collar(w, rings[0], 0.5f);
        }

        // Lofted down the river, not upward: from a point in the snow to its crest and a broken end
        private static void Fin(Work w)
        {
            float[] down = { 0f, 0.2f, 0.45f, 0.7f, 0.88f, 1f }, high = { 0.06f, 0.36f, 0.72f, 1f, 0.92f, 0.5f }, wide = { 0.12f, 0.55f, 0.92f, 1f, 0.82f, 0.45f };
            const int points = 6;
            float lean = w.Dice.Range(-0.5f, 0.5f), curve = w.Dice.Range(-0.35f, 0.35f);
            var rings = new Vec3[down.Length][];
            for (int r = 0; r < down.Length; r++)
            {
                float z = w.Foot.Z + (2f * down[r] - 1f) * w.Ice.HalfLong, half = wide[r] * w.Ice.HalfWide * 0.8f, tall = high[r] * w.Ice.Height * w.Dice.Range(0.94f, 1f);
                float middle = w.Foot.X + curve * (4f * down[r] * (1f - down[r]) - 0.5f), bed = w.Bed(middle, z);
                Vec3 P(float a, float h) => w.Within(new Vec3(middle + a * half + lean * (h / w.Ice.Height), bed + h, z));
                rings[r] = new Vec3[points]
                {
                    P(-1f, -Sink), P(-w.Dice.Range(0.7f, 0.86f), 0.46f * tall), P(-0.22f, tall * w.Dice.Range(0.93f, 1f)), P(0.18f, tall), P(w.Dice.Range(0.66f, 0.84f), 0.52f * tall), P(1f, -Sink)
                };
            }

            for (int r = 0; r + 1 < rings.Length; r++)
            {
                for (int k = 0; k + 1 < points; k++)
                {
                    Vec3 outward = new Vec3(k < 2 ? -1f : k > 2 ? 1f : 0f, k == 2 ? 1f : 0.5f, 0f);
                    Shell(w, rings[r][k], rings[r + 1][k], rings[r + 1][k + 1], outward);
                    Shell(w, rings[r][k], rings[r + 1][k + 1], rings[r][k + 1], outward);
                    if (k > 0) Edge(w, rings[r][k], rings[r + 1][k], outward, k == 2 || k == 3 ? 0.16f : 0.09f);
                }
                if (r > 0 && r % 2 == 1) for (int k = 0; k + 1 < points; k++) Edge(w, rings[r][k], rings[r][k + 1], new Vec3(k < 2 ? -1f : k > 2 ? 1f : 0f, 0.5f, -0.3f), 0.06f);
            }
            for (int end = 0; end < 2; end++)
            {
                Vec3[] ring = rings[end == 0 ? 0 : rings.Length - 1];
                for (int k = 2; k < points; k++) Shell(w, ring[0], ring[k - 1], ring[k], new Vec3(0f, 0.1f, end == 0 ? -1f : 1f));
            }

            if (w.Deep != null && !w.Light)
            {
                for (int r = 1; r + 2 < rings.Length; r++)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vec3 In(int q, float t, float a) => new Vec3(0.5f * (rings[q][2].X + rings[q][3].X) * t + 0.5f * (rings[q][0].X + rings[q][5].X) * (1f - t) + s * a, rings[q][0].Y + t * (rings[q][2].Y - rings[q][0].Y), rings[q][0].Z);
                        IcicleArt.Quad(w.Deep, In(r, 0f, 0.32f), In(r + 1, 0f, 0.32f), In(r + 1, 0.72f, 0.06f), In(r, 0.72f, 0.06f), new Vec3(s, 0.2f, -0.2f));
                    }
                }
                Cracks(w, w.Foot + Vec3.Up * (0.5f * w.Ice.Height) + new Vec3(0f, 0f, 0.3f * w.Ice.HalfLong), 0.55f * w.Ice.HalfWide, 0.32f * w.Ice.Height, 3);
            }

            // The frost along both its sides
            var foot = new Vec3[2 * down.Length];
            for (int r = 0; r < down.Length; r++)
            {
                foot[r] = rings[r][0];
                foot[foot.Length - 1 - r] = rings[r][points - 1];
            }
            Collar(w, foot, 0.4f);
        }

        private static void Crystals(Work w)
        {
            int count = w.Dice.Range(5, 7);
            float turn = w.Dice.Range(0f, 6f), room = Math.Min(w.Ice.HalfWide, w.Ice.HalfLong);
            for (int c = 0; c < count; c++)
            {
                // The tallest stands nearly upright, the others lean away round it
                bool tallest = c == 0;
                float way = turn + 6.2832f * c / Math.Max(1, count - 1) + w.Dice.Range(-0.3f, 0.3f), tilt = tallest ? w.Dice.Range(0.02f, 0.12f) : w.Dice.Range(0.28f, 0.62f);
                float length = tallest ? w.Ice.Height : w.Ice.Height * w.Dice.Range(0.32f, 0.66f), radius = tallest ? 0.36f * room : room * w.Dice.Range(0.17f, 0.27f);
                var out1 = new Vec3(MathF.Cos(way), 0f, MathF.Sin(way));
                Vec3 axis = (out1 * MathF.Sin(tilt) + Vec3.Up * MathF.Cos(tilt)).Normalized(), foot = w.Foot + out1 * (tallest ? 0f : 0.42f * room);
                foot.Y = w.Bed(foot.X, foot.Z);
                Vec3 side = Vec3.Cross(axis, new Vec3(0.3f, 0f, 1f)).Normalized(), other = Vec3.Cross(side, axis).Normalized();

                const int sides = 6;
                float spin = w.Dice.Range(0f, 1f), shoulder = w.Dice.Range(0.70f, 0.82f);
                var low = new Vec3[sides];
                var high = new Vec3[sides];
                Vec3 tip = w.Within(foot + axis * length + side * (0.3f * radius));
                for (int k = 0; k < sides; k++)
                {
                    float angle = spin + 6.2832f * k / sides;
                    Vec3 at = side * (MathF.Cos(angle) * radius) + other * (MathF.Sin(angle) * radius);
                    low[k] = w.Within(foot + at * 0.86f - axis * Sink);
                    high[k] = w.Within(foot + at + axis * (length * shoulder + radius * 0.35f * MathF.Cos(angle + 1f)));
                }
                for (int k = 0; k < sides; k++)
                {
                    int next = (k + 1) % sides;
                    Vec3 outward = low[k] + low[next] - (foot - axis * Sink) * 2f;
                    Shell(w, low[k], low[next], high[next], outward);
                    Shell(w, low[k], high[next], high[k], outward);
                    Shell(w, high[k], high[next], tip, outward + axis * 0.2f);
                    if (tallest || k % 2 == 0) Edge(w, low[k], high[k], low[k] - (foot - axis * Sink), tallest ? 0.09f : 0.07f);
                    Edge(w, high[k], tip, high[k] - (foot + axis * (length * shoulder)) + axis * (0.4f * radius), tallest ? 0.09f : 0.06f);
                }
                if (w.Deep != null && !w.Light) Spike(w.Deep, foot, foot + axis * (length * 0.62f), radius * 0.5f, side, other);
            }

            // One collar round them all
            var ring = new Vec3[9];
            for (int k = 0; k < ring.Length; k++)
            {
                float angle = 6.2832f * k / ring.Length, reach = room * w.Dice.Range(0.66f, 0.84f);
                ring[k] = w.Foot + new Vec3(reach * MathF.Cos(angle), 0f, reach * MathF.Sin(angle));
            }
            Collar(w, ring, 0.6f);
            Mound(w, ring);
        }

        private static void Arch(Work w)
        {
            const int sides = 6;
            float over = w.Ice.Height - 1.5f, middle = ClearIceLayout.ArchOpen + 1.0f;     // the opening's height, and from its middle to a leg's
            var rings = new Vec3[ArchTurn.Length][];
            for (int r = 0; r < rings.Length; r++)
            {
                float turn = ArchTurn[r] * MathF.PI / 180f, crown = MathF.Sin(turn), radius = (r == 0 || r == rings.Length - 1 ? 1.25f : 1.05f - 0.25f * crown);
                bool foot = r == 0 || r == rings.Length - 1;

                // Upright legs, then over: a flattened round
                float x = -MathF.Cos(turn), across = Math.Sign(x) * MathF.Pow(Math.Abs(x), 0.62f) * middle, y = MathF.Pow(crown, 0.72f) * (over + 0.7f);
                Vec3 at = w.Foot + new Vec3(across, y, 0f), outward = new Vec3(x * (0.4f + 0.6f * crown), crown * crown, 0f).Normalized();
                if (foot) outward = new Vec3(x, 0f, 0f);
                rings[r] = new Vec3[sides];
                for (int k = 0; k < sides; k++)
                {
                    float angle = 6.2832f * k / sides + 0.5f;
                    float reach = radius * w.Dice.Range(0.86f, 1.08f);
                    Vec3 p = at + outward * (reach * MathF.Cos(angle)) + new Vec3(0f, 0f, 1f) * (reach * 1.25f * MathF.Sin(angle));
                    p = w.Within(p);

                    // Never into the opening, nor under the crown's height
                    if (p.Y < w.Foot.Y + over * 0.6f && Math.Abs(p.X - w.Foot.X) < ClearIceLayout.ArchOpen) p.X = w.Foot.X + Math.Sign(across) * ClearIceLayout.ArchOpen;
                    if (foot) p.Y = w.Bed(p.X, p.Z) - Sink;
                    rings[r][k] = p;
                }
            }
            Loft(w, rings, false, 0.4f);
            Collar(w, rings[0], 0.5f);
            Collar(w, rings[rings.Length - 1], 0.5f);

            // A fringe under the crown, out of reach
            if (w.Pale == null) return;
            for (int k = 0; k < (w.Light ? 4 : 9); k++)
            {
                float t = (k + 0.5f) / (w.Light ? 4 : 9), x = (2f * t - 1f) * 3f, y = over - 0.15f - 0.14f * x * x + 0.75f;
                IcicleArt.Hang(w.Pale, w.Pale, w.Foot + new Vec3(x, y, w.Dice.Range(-0.5f, 0.5f)), w.Dice.Range(0.5f, 1.2f), 0.13f, w.Ice.Id % 9973 + k, true);
            }
        }

        #endregion

        #region Faces

        // An uneven ring of corners round a middle; at the foot they follow the bed, under it
        private static Vec3[] Round(Work w, Vec3 middle, float wide, float along, int sides, float turn, float rough, float bob, bool foot)
        {
            var ring = new Vec3[sides];
            for (int k = 0; k < sides; k++)
            {
                float angle = turn + 6.2832f * (k + w.Dice.Range(-0.16f, 0.16f)) / sides, reach = w.Dice.Range(1f - rough, 1f + 0.3f * rough);
                Vec3 p = w.Within(middle + new Vec3(wide * reach * MathF.Cos(angle), bob * w.Dice.Range(-1f, 1f), along * reach * MathF.Sin(angle)));
                if (foot) p.Y = w.Bed(p.X, p.Z) - Sink;
                ring[k] = p;
            }
            return ring;
        }

        // Shell, edges, heart and cracks between rings of as many corners each
        private static void Loft(Work w, Vec3[][] rings, bool closed, float heart)
        {
            int sides = rings[0].Length, last = rings.Length - 1;
            for (int r = 0; r < last; r++)
            {
                Vec3 below = Middle(rings[r]), above = Middle(rings[r + 1]);
                for (int k = 0; k < sides; k++)
                {
                    int next = (k + 1) % sides;
                    Vec3 outward = rings[r][k] + rings[r][next] + rings[r + 1][k] + rings[r + 1][next] - (below + above) * 2f;

                    // Across the shorter way of each four corners, so that no face folds in
                    if ((rings[r][k] - rings[r + 1][next]).Length <= (rings[r][next] - rings[r + 1][k]).Length)
                    {
                        Shell(w, rings[r][k], rings[r][next], rings[r + 1][next], outward);
                        Shell(w, rings[r][k], rings[r + 1][next], rings[r + 1][k], outward);
                    }
                    else
                    {
                        Shell(w, rings[r][k], rings[r][next], rings[r + 1][k], outward);
                        Shell(w, rings[r][next], rings[r + 1][next], rings[r + 1][k], outward);
                    }
                    if ((k + r) % 4 != 3) Edge(w, rings[r][k], rings[r + 1][k], rings[r][k] + rings[r + 1][k] - below - above, 0.09f);
                    if (r > 0 && (k + r) % 3 != 0) Edge(w, rings[r][k], rings[r][next], outward, 0.06f);
                }
            }
            if (closed)
            {
                Vec3 top = Middle(rings[last]);
                for (int k = 0; k < sides; k++)
                {
                    int next = (k + 1) % sides;
                    Shell(w, rings[last][k], rings[last][next], top, Vec3.Up);
                    Edge(w, rings[last][k], rings[last][next], rings[last][k] + rings[last][next] - top * 2f + Vec3.Up * 0.5f, 0.12f);
                }
            }
            if (w.Light || w.Deep == null) return;

            // The heart: four-sided, the shell's own shape drawn in
            for (int r = 0; r < last; r++)
            {
                Vec3 below = Middle(rings[r]), above = Middle(rings[r + 1]);
                if (closed && r == last - 1) above = Vec3.Lerp(below, above, 0.4f);
                for (int k = 0; k < 4; k++)
                {
                    int a = k * sides / 4, b = (k + 1) * sides / 4 % sides;
                    Vec3 one = below + (rings[r][a] - below) * heart, two = below + (rings[r][b] - below) * heart;
                    Vec3 three = above + (rings[r + 1][b] - above) * heart, four = above + (rings[r + 1][a] - above) * heart;
                    IcicleArt.Quad(w.Deep, one, two, three, four, one + two - below * 2f);
                }
            }
            if (rings.Length > 7) return;       // an arch has no room for them
            int at = rings.Length / 2;
            Vec3 inside = Middle(rings[at]);
            float reach = 0.75f * (rings[at][0] - inside).Length;
            Cracks(w, inside, reach, 0.22f * w.Ice.Height, 3);
        }

        private static Vec3 Middle(Vec3[] ring)
        {
            Vec3 sum = Vec3.Zero;
            for (int k = 0; k < ring.Length; k++) sum += ring[k];
            return sum * (1f / ring.Length);
        }

        private static void Shell(Work w, Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            if (w.Glass != null) IcicleArt.Face(w.Glass, a, b, c, outward);
            if (w.Solid == null) return;
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-3f) return;
            bool turned = Vec3.Dot(normal, outward) < 0f;
            w.Solid.Add(a);
            w.Solid.Add(turned ? c : b);
            w.Solid.Add(turned ? b : c);
        }

        // A pale strip along an edge, a finger outside the glass
        private static void Edge(Work w, Vec3 a, Vec3 b, Vec3 outward, float wide)
        {
            if (w.Pale == null || (b - a).Length < 0.05f) return;
            Vec3 along = (b - a).Normalized();
            outward = outward - along * Vec3.Dot(outward, along);
            if (outward.Length < 1e-3f) return;
            outward = outward.Normalized();
            Vec3 half = Vec3.Cross(along, outward) * (0.5f * wide), over = outward * 0.02f, thin = half * 0.35f;

            // Never of one width, or it would look drawn with a ruler
            IcicleArt.Quad(w.Pale, a + over - half, a + over + half, b + over + thin, b + over - thin, outward);
        }

        // Broken planes caught in the ice, seen from both sides
        private static void Cracks(Work w, Vec3 middle, float wide, float tall, int count)
        {
            if (w.Pale == null) return;
            for (int k = 0; k < count; k++)
            {
                float turn = w.Dice.Range(0f, 3.14f);
                var across = new Vec3(MathF.Cos(turn), 0f, MathF.Sin(turn));
                Vec3 at = middle + new Vec3(0f, w.Dice.Range(-0.9f, 0.9f) * tall, 0f);
                Vec3 a = at - across * (wide * w.Dice.Range(0.4f, 0.8f)) - Vec3.Up * (tall * w.Dice.Range(0f, 0.4f));
                Vec3 b = at + across * (wide * w.Dice.Range(0.3f, 0.8f)) - Vec3.Up * (tall * w.Dice.Range(-0.2f, 0.4f));
                Vec3 c = at + across * (wide * w.Dice.Range(-0.3f, 0.3f)) + Vec3.Up * (tall * w.Dice.Range(0.4f, 0.9f));
                Vec3 facing = Vec3.Cross(b - a, c - a);
                IcicleArt.Face(w.Pale, a, b, c, facing);
                IcicleArt.Face(w.Pale, a, b, c, facing * -1f);
            }
        }

        private static void Spike(ArtPart part, Vec3 foot, Vec3 tip, float radius, Vec3 side, Vec3 other)
        {
            for (int k = 0; k < 4; k++)
            {
                float one = 1.5708f * k, two = 1.5708f * (k + 1);
                Vec3 a = foot + side * (radius * MathF.Cos(one)) + other * (radius * MathF.Sin(one)), b = foot + side * (radius * MathF.Cos(two)) + other * (radius * MathF.Sin(two));
                IcicleArt.Face(part, a, b, tip, a + b - foot * 2f);
            }
        }

        // Frost heaped against the foot, all round an outline
        private static void Collar(Work w, Vec3[] outline, float reach)
        {
            if (w.Pale == null) return;
            Vec3 middle = Middle(outline);
            int n = outline.Length;
            var inner = new Vec3[n];
            var outer = new Vec3[n];
            for (int k = 0; k < n; k++)
            {
                Vec3 away = outline[k] - middle;
                away.Y = 0f;
                away = away.Normalized();
                Vec3 p = outline[k] - away * 0.12f, q = outline[k] + away * (reach * w.Dice.Range(0.7f, 1.15f));
                p.Y = w.Bed(p.X, p.Z) + w.Dice.Range(0.26f, 0.5f);
                q.Y = w.Bed(q.X, q.Z) - 0.03f;
                inner[k] = p;
                outer[k] = q;
            }
            for (int k = 0; k < n; k++)
            {
                int next = (k + 1) % n;
                IcicleArt.Quad(w.Pale, outer[k], outer[next], inner[next], inner[k], outline[k] + outline[next] - middle * 2f + Vec3.Up);
            }
        }

        // The heap the crystals stand in
        private static void Mound(Work w, Vec3[] outline)
        {
            if (w.Pale == null) return;
            Vec3 top = w.Foot + Vec3.Up * 0.75f;
            for (int k = 0; k < outline.Length; k++)
            {
                Vec3 a = outline[k], b = outline[(k + 1) % outline.Length];
                a.Y = w.Bed(a.X, a.Z) + 0.2f;
                b.Y = w.Bed(b.X, b.Z) + 0.2f;
                IcicleArt.Face(w.Pale, a, b, top, Vec3.Up);
            }
        }

        #endregion
    }
}
