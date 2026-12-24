using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>One crag being built: where it stands, the snow under it and the parts it is drawn in.</summary>
    internal class CragFrame
    {
        public Crag Crag;
        public int Seed;
        public double OriginX, OriginZ;
        public Func<double, double, double> Ground;
        public bool Light;

        /// <summary>By CragParts.Rock, Dark and Snow.</summary>
        public ArtPart[] Parts;

        /// <summary>The same model, for leg k of a pair with dice of its own.</summary>
        public CragFrame Leg(int k)
        {
            return new CragFrame { Crag = Crag.Leg(k), Seed = Seed + 7919 * k, OriginX = OriginX, OriginZ = OriginZ, Ground = Ground, Light = Light, Parts = Parts };
        }
    }

    /// <summary>
    /// What the styles of crag share: a crag's own space (a metres across from its middle, u metres down from its
    /// point), rings of rock lofted one over the other, the drift round the foot and the solid to ride into.
    /// </summary>
    internal static class CragParts
    {
        /// <summary>The kinds of face, and their places in CragFrame.Parts.</summary>
        public const int Rock = 0, Dark = 1, Snow = 2;

        /// <summary>The rock reaches this far under the snow (m).</summary>
        public const double Sink = 1.2;

        /// <summary>The hoodoos' rock, in place of the dark one.</summary>
        public const string WarmPart = "CragWarm";

        /// <summary>What a kind of face is drawn in. Ice has a glow of its own, as the crevasses' walls do, and no grain.</summary>
        public struct Finish
        {
            public string Name;
            public ArtColor Color, Glow;
            public bool Ice;

            public Finish(string name, float r, float g, float b)
            {
                Name = name;
                Color = new ArtColor(r, g, b);
                Glow = ArtColor.Black;
                Ice = false;
            }
        }

        private const double Foot = 2;              // the solid reaches this far under the snow
        private const float Snowy = 0.60f;          // a face of a ring that looks up more than this has snow on it
        private static readonly ArtColor RockColor = new RockFaceSpec().Rock;
        private static readonly Finish Grey = new Finish(RockFaceArt.RockPart, RockColor.R, RockColor.G, RockColor.B);
        private static readonly Finish Shade = new Finish(RockFaceArt.DarkPart, 0.7f * RockColor.R, 0.7f * RockColor.G, 0.7f * RockColor.B);

        /// <summary>The two kinds of rock that a style is of. Every style has a mix of its own, so that two crags in a row are told apart from far off.</summary>
        public static void Finishes(CragStyle style, out Finish rock, out Finish other)
        {
            rock = Grey;
            other = Shade;
            switch (style)
            {
                case CragStyle.Hoodoos: other = new Finish(WarmPart, 0.66f, 0.52f, 0.43f); break;
                case CragStyle.Ledge: other = new Finish("CragLichen", 0.90f, 0.55f, 0.16f); break;
                case CragStyle.Slab:
                    rock = new Finish("CragPink", 0.80f, 0.53f, 0.50f);
                    other = new Finish("CragSand", 0.93f, 0.77f, 0.55f);
                    break;
                case CragStyle.Tunnel:
                    rock = new Finish("CragBlue", 0.40f, 0.45f, 0.60f);
                    other = new Finish("CragEmber", 0.86f, 0.47f, 0.24f);
                    break;
                case CragStyle.Pipes:
                    rock = new Finish("CragBasalt", 0.27f, 0.29f, 0.40f);
                    other = new Finish("CragBasaltPale", 0.47f, 0.50f, 0.66f);
                    break;
                case CragStyle.Tors:
                    rock = new Finish("CragTan", 0.80f, 0.64f, 0.47f);
                    other = new Finish("CragRose", 0.72f, 0.46f, 0.42f);
                    break;
                case CragStyle.Serac:
                    rock = new Finish("CragIce", 0.42f, 0.76f, 0.97f) { Glow = new ArtColor(0.03f, 0.09f, 0.15f), Ice = true };
                    other = new Finish("CragIceDeep", 0.14f, 0.40f, 0.76f) { Glow = new ArtColor(0.01f, 0.05f, 0.12f), Ice = true };
                    break;
            }
        }

        /// <summary>The model's three parts: the style's two kinds of rock and the terrain's snow. On light settings all the rock goes into one.</summary>
        public static void AddParts(CragFrame w, ArtModel model)
        {
            Finishes(w.Crag.Style, out Finish rock, out Finish other);
            AddParts(w, model, in rock, in other, w.Crag.Style == CragStyle.Hoodoos);
        }

        /// <summary>lead: on light settings the rock is all of the second kind, not the first.</summary>
        public static void AddParts(CragFrame w, ArtModel model, in Finish rock, in Finish other, bool lead)
        {
            ArtPart one = AddPart(model, in rock), two = AddPart(model, in other), snow = new ArtPart { Name = GroundScatter.SnowPart, Color = new ArtColor(0.95f, 0.97f, 1.00f), Smoothness = 0.3f };
            model.Parts.Add(snow);
            if (w.Light && lead) one = two;
            else if (w.Light) two = one;
            w.Parts = new[] { one, two, snow };
        }

        public static ArtPart AddPart(ArtModel model, in Finish finish)
        {
            var part = new ArtPart { Name = finish.Name, Color = finish.Color, Emission = finish.Glow, Smoothness = finish.Ice ? 0.55f : 0.1f, Texture = finish.Ice ? ArtTexture.None : ArtTexture.Rock };
            model.Parts.Add(part);
            return part;
        }

        public static double U(CragFrame w, int a, int b, int salt) => TerrainFeatures.U01(w.Seed, a, b, salt);

        public static double Lerp(double a, double b, double t) => a + (b - a) * t;

        // The snow's height, a metres across from the crag's middle and u metres down from its point
        public static double GroundAt(CragFrame w, double a, double u) => w.Ground(w.Crag.X + a, w.Crag.Z + u);

        public static Vec3 At(CragFrame w, double a, double y, double u)
        {
            return new Vec3((float)(w.Crag.X - w.OriginX + a), (float)y, (float)(w.Crag.Z - w.OriginZ + u));
        }

        // The rock's own half width at the snow, inside the solid
        public static double Room(CragFrame w, double u) => Math.Max(0.15, w.Crag.HalfWidthAt(u) - CragArt.Inside);

        #region Rock

        // A corner where its crack has carried it, drawn in to where the outline is by then
        public static Vec3 Leant(CragFrame w, int side, double across, double y, double u)
        {
            u = Math.Max(0.5, Math.Min(w.Crag.Length - 0.3, u));
            double room = Math.Max(0.05, w.Crag.HalfWidthAt(u) - 0.1);
            return At(w, side * Math.Max(-room, Math.Min(across, room)), y, u);
        }

        // Corners in order round the face as seen from outside on the +x side; the other side's are the mirror of them
        public static void Face(ArtPart part, Vec3 a, Vec3 b, Vec3 c, int side)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 0.02f) return;
            if (side < 0)
            {
                Vec3 swap = b;
                b = c;
                c = swap;
                normal = normal * -1f;
            }
            normal = normal.Normalized();
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
            for (int k = 0; k < 3; k++) part.Normals.Add(normal);
        }

        /// <summary>A place in the crag's own space, drawn in to inside the outline: the nose is left to the drift.</summary>
        public static Vec3 Inside(CragFrame w, double across, double y, double u)
        {
            u = Math.Max(CragArt.NoseSnow, Math.Min(w.Crag.Length - 0.6, u));
            double room = Room(w, u);
            return At(w, Math.Max(-room, Math.Min(across, room)), y, u);
        }

        /// <summary>The face a, b, c in part, its normal b - a cross c - a; nothing where the three lie in a line.</summary>
        public static void Flat(ArtPart part, Vec3 a, Vec3 b, Vec3 c)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 0.02f) return;
            normal = normal.Normalized();
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
            for (int k = 0; k < 3; k++) part.Normals.Add(normal);
        }

        /// <summary>
        /// A ring of sides corners round (across, u) at height y, going round from +x by way of +z: wide across and long down the hill to
        /// each side, its corners in or out by up to rough of that. turn: radians it is turned by. The same key gives the same corners.
        /// </summary>
        public static Vec3[] Ring(CragFrame w, int key, int salt, double across, double y, double u, double wide, double along, int sides, double rough, double turn)
        {
            var ring = new Vec3[sides];
            for (int k = 0; k < sides; k++)
            {
                double angle = turn + 2 * Math.PI * (k + 0.5 * rough * (U(w, key, k + 50, salt) - 0.5)) / sides;
                double out1 = 1 + rough * (2 * U(w, key, k, salt) - 1);
                ring[k] = Inside(w, across + wide * out1 * Math.Cos(angle), y, u + along * out1 * Math.Sin(angle));
            }
            return ring;
        }

        /// <summary>
        /// The faces between two rings of corners, the second above the first, each going round from +x by way of +z. of: which
        /// rock (Rock, Dark). Those that look up get snow, unless bare.
        /// </summary>
        public static void Loft(CragFrame w, Vec3[] lower, Vec3[] upper, int of, bool bare = false)
        {
            int n = lower.Length;
            for (int k = 0; k < n; k++)
            {
                int next = (k + 1) % n;
                Lay(w, lower[k], upper[k], lower[next], of, bare);
                Lay(w, lower[next], upper[k], upper[next], of, bare);
            }
        }

        /// <summary>Closes the topmost ring with a fan to a point over its middle, lift metres higher.</summary>
        public static void Close(CragFrame w, Vec3[] ring, double lift, int of)
        {
            Vec3 middle = Vec3.Zero;
            for (int k = 0; k < ring.Length; k++) middle += ring[k] * (1f / ring.Length);
            middle += new Vec3(0f, (float)lift, 0f);
            for (int k = 0; k < ring.Length; k++) Lay(w, ring[k], middle, ring[(k + 1) % ring.Length], of, false);
        }

        /// <summary>
        /// A low bank as long as the crag, for its rocks to stand in, so that no gap between them looks open: ring over ring, each so
        /// many metres high and so wide (a share of the crag there), lower at both ends. All of snow, or of rock with snow on it.
        /// </summary>
        public static void Plinth(CragFrame w, int salt, double[] high, double[] wide, bool snow)
        {
            double from = CragArt.NoseSnow, to = w.Crag.Length - 0.8, middle = 0.5 * (from + to), half = 0.5 * (to - from);
            int sides = w.Light ? 8 : 14;
            Vec3[] last = null;
            for (int r = -1; r < high.Length; r++)
            {
                if (w.Light && r == 0) continue;
                double share = r < 0 ? 1 : wide[r];
                var ring = new Vec3[sides];
                for (int k = 0; k < sides; k++)
                {
                    double angle = 2 * Math.PI * k / sides, cos = Math.Round(Math.Cos(angle), 6), u = middle + half * (0.5 + 0.5 * share) * Math.Sin(angle);
                    double across = Room(w, u) * share * Math.Sign(cos) * Math.Pow(Math.Abs(cos), 0.35) * (0.86 + 0.14 * U(w, 1, k, salt));
                    double down = Math.Min(1, Math.Min((u - from) / 5, (to - u) / 3) + 0.25);
                    ring[k] = Inside(w, across, GroundAt(w, across, u) + (r < 0 ? -Sink : high[r] * down * (0.85 + 0.3 * U(w, 2, k, salt))), u);
                }
                if (last != null) Loft(w, last, ring, snow ? Snow : r == 0 ? Rock : Dark);
                last = ring;
            }
            Close(w, last, 0.3, snow ? Snow : Rock);
        }

        /// <summary>The face a, b, c of a kind of rock, or of snow where it looks up, unless bare.</summary>
        public static void Lay(CragFrame w, Vec3 a, Vec3 b, Vec3 c, int of, bool bare)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            bool snow = !bare && normal.Y > Snowy * normal.Length;
            Flat(w.Parts[snow ? Snow : of], a, b, c);
        }

        #endregion

        #region Snow

        /// <summary>
        /// Adds the snow blown against the foot: an apron from the outline up onto the rock, and the whole of the point above it. most: the deepest it
        /// may lie so many metres across and down, or null; against a rock that is ridden it stays under the deck.
        /// </summary>
        public static void AddDrift(CragFrame w, Func<double, double, double> most = null)
        {
            double length = w.Crag.Length, step = w.Light ? 6.5 : 3.6;
            int rows = Math.Max(6, (int)Math.Ceiling(length / step));
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 lastIn = default, lastOut = default, lastInUp = default, lastOutUp = default;
                for (int r = 0; r <= rows; r++)
                {
                    double u = length * r / rows;
                    u = r == 0 ? 0 : r == rows ? length : u + (U(w, 9, r, CragArt.SaltCragSnow) - 0.5) * step * 0.4;
                    double half = w.Crag.HalfWidthAt(u), inner = Math.Max(0, half - 1.9);

                    // Deepest at the point, where it buries the first rock's foot
                    double lee = Math.Min(1, u / 5) * Math.Min(1, (length - u) / 4);
                    double deep = lee * (0.55 + 0.75 * U(w, side * 7, r, CragArt.SaltCragSnow) + 0.8 * Math.Max(0, 1 - Math.Abs(u - 6) / 6));
                    if (most != null) deep = Math.Max(0, Math.Min(deep, most(side * half, u)));
                    Vec3 into = At(w, side * inner, GroundAt(w, side * inner, u) + deep, u);
                    Vec3 edge = At(w, side * half, GroundAt(w, side * half, u) - 0.04, u);

                    double fall = (into.Y - edge.Y) / Math.Max(0.5, half - inner);
                    double down = GroundAt(w, 0, u + 1) - GroundAt(w, 0, u - 1);
                    var up = new Vec3((float)(side * fall), 1f, (float)(-down * 0.5)).Normalized();
                    var flat = new Vec3((float)(side * fall * 0.35), 1f, (float)(-down * 0.5)).Normalized();
                    if (r > 0)
                    {
                        Smooth(w.Parts[Snow], lastIn, lastOut, edge, lastInUp, lastOutUp, flat);
                        Smooth(w.Parts[Snow], lastIn, edge, into, lastInUp, flat, up);
                    }
                    lastIn = into;
                    lastOut = edge;
                    lastInUp = up;
                    lastOutUp = flat;
                }
            }
        }

        private static void Smooth(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 na, Vec3 nb, Vec3 nc)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-3f) return;
            bool flip = normal.Y < 0f;
            normal = normal.Normalized() * (flip ? -1f : 1f);
            part.Vertices.Add(a);
            part.Vertices.Add(flip ? c : b);
            part.Vertices.Add(flip ? b : c);
            part.Normals.Add(Near(na, normal));
            part.Normals.Add(Near(flip ? nc : nb, normal));
            part.Normals.Add(Near(flip ? nb : nc, normal));
        }

        // A smooth normal, or the face's own where the drift folds too sharply for one
        private static Vec3 Near(Vec3 smooth, Vec3 face) => Vec3.Dot(smooth, face) > 0.3f ? smooth : face;

        #endregion

        #region The solid

        // The point is a keel, not a post: its back climbs out of the snow at 27 degrees and its sides grow with it, so a
        // rider who meets it dead centre runs up the drift and slides off to one side instead of hitting an edge head on
        private const double Keel = 0.50, KeelSide = 0.30;

        /// <summary>
        /// Adds the skin of the frame's crag to solid: upright round the outline, then in to a closed roof. tall: how high the roof
        /// would stand over the snow so many metres down; it climbs from the point no faster than a rider can run up, since a
        /// steeper roof would be a face square across the way of one who met the point dead centre. ridge: where the roof's
        /// line runs, as a share of the half width to one side.
        /// </summary>
        public static void AddSolid(CragFrame w, List<Vec3> solid, Func<double, double> tall, double ridge)
        {
            double length = w.Crag.Length;
            int rows = (int)Math.Ceiling(length / 4);
            var points = new Vec3[rows + 1, 2, 4];
            for (int r = 0; r <= rows; r++)
            {
                double u = length * r / rows, half = w.Crag.HalfWidthAt(u);
                double keel = Keel * Math.Min(u, 2 * (length - u)), high = Math.Max(Math.Min(keel, 1.5), Math.Min(tall(u), keel));
                double wall = Math.Min(high, Math.Min(CragArt.Upright, KeelSide * Math.Min(u, 2 * (length - u)) + 0.35 * Math.Max(0, Math.Min(u, 2 * (length - u)) - 4)));
                double middle = GroundAt(w, 0, u), crest = ridge * half;
                double swell = 0.72 + 0.10 * Math.Max(0, Math.Min(1, (Math.Min(u, 2 * (length - u)) - 8) / 20));
                double top = Math.Max(middle + high, wall + Math.Max(GroundAt(w, -half, u), GroundAt(w, half, u)));
                for (int e = 0; e < 2; e++)
                {
                    int side = e == 0 ? -1 : 1;
                    double ground = GroundAt(w, side * half, u);
                    points[r, e, 0] = At(w, side * half, Math.Min(ground, middle) - Foot, u);
                    points[r, e, 1] = At(w, side * half, ground + wall, u);
                    points[r, e, 2] = At(w, Lerp(side * half, crest, 0.72), Lerp(ground + wall, top, swell), u);
                    points[r, e, 3] = At(w, crest, top, u);
                }
            }

            for (int e = 0; e < 2; e++)
            {
                int side = e == 0 ? -1 : 1;
                for (int r = 0; r < rows; r++)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        SolidFace(solid, points[r, e, k], points[r, e, k + 1], points[r + 1, e, k + 1], side);
                        SolidFace(solid, points[r, e, k], points[r + 1, e, k + 1], points[r + 1, e, k], side);
                    }
                }
            }
        }

        private static void SolidFace(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, int side)
        {
            if (Vec3.Cross(b - a, c - a).Length < 1e-4f) return;
            solid.Add(a);
            solid.Add(side > 0 ? b : c);
            solid.Add(side > 0 ? c : b);
        }

        #endregion
    }
}
