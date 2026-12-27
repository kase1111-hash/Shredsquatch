using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The small ramps built for jump gaps (JumpGapLip): a wedge of snow that curves up to its lip and runs out softly at its sides, with a lime
    /// band to jump from as on every ramp. What its face is made of and what stands beside it follows the place: striped posts in the light
    /// show, sawn ice on the lake, layers of wind-packed snow in the couloir, stacked logs in the trees and over the cliffs. Two thin poles with a pennant
    /// show from the lip where the far edge is, beside what there is to land on (JumpGapLandingArt). Drawn in the chunk's own frame over the snow as it lies; Solid is what the board rides on.
    /// Engine-free.
    /// </summary>
    public static class JumpGapArt
    {
        /// <summary>The lime sprayed on the deck to jump from (SprayPaint).</summary>
        public const string BandPart = "JumpGapBand";
        public const string SnowPart = GroundScatter.SnowPart;

        /// <summary>The deck lies this far over the ground on top of its curve (m), its foot this far under it, and its sides go this deep.</summary>
        public const float Over = 0.04f, FootUnder = 0.1f, Skirt = 0.6f;

        /// <summary>Rows of the deck along the ramp and columns across it; the lime covers the last rows, this far over them (m).</summary>
        public const int Rows = 8, Columns = 4, BandRows = 2;
        public const float BandLift = 0.035f;

        /// <summary>The face stands this far back at its foot (m), and the poles at the far edge this far outside the ramp's width, so high.</summary>
        public const float Undercut = 0.35f, PolesBeside = 1.6f, PoleHeight = 2.1f;

        /// <summary>And no nearer than this to the side of a landing (m).</summary>
        public const float PolesOff = 0.7f;

        internal static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1f), PackedColor = new ArtColor(0.80f, 0.87f, 0.96f), SeamColor = new ArtColor(0.62f, 0.74f, 0.89f);
        internal static readonly ArtColor IceColor = new ArtColor(0.60f, 0.83f, 0.96f), IceGlow = new ArtColor(0.03f, 0.08f, 0.12f), DeepColor = new ArtColor(0.30f, 0.60f, 0.86f);
        internal static readonly ArtColor BarkColor = new ArtColor(0.36f, 0.25f, 0.18f), CutColor = new ArtColor(0.80f, 0.63f, 0.42f), RingColor = new ArtColor(0.62f, 0.45f, 0.28f);
        internal static readonly ArtColor RedColor = new ArtColor(0.82f, 0.13f, 0.15f), WhiteColor = new ArtColor(0.97f, 0.97f, 0.97f), CaneGlow = new ArtColor(0.10f, 0.05f, 0.05f);
        internal static readonly ArtColor PoleColor = new ArtColor(0.27f, 0.30f, 0.36f), ClothColor = new ArtColor(0.12f, 0.30f, 0.62f), ClothGlow = new ArtColor(0.02f, 0.05f, 0.12f);

        // The ramp in the chunk's frame: a place t along it (0 foot, 1 lip) and w across its deck (-1 to 1). Its landing is drawn in the same one (JumpGapLandingArt)
        internal readonly struct Frame
        {
            private readonly JumpGapLip _lip;
            private readonly double _originX, _originZ;
            private readonly Func<double, double, float> _ground;

            public Frame(in JumpGapLip lip, double originX, double originZ, Func<double, double, float> ground)
            {
                _lip = lip;
                _originX = originX;
                _originZ = originZ;
                _ground = ground;
            }

            /// <summary>The point along metres past the lip and across metres to its right, up metres over the snow there.</summary>
            public Vec3 OnSnow(double along, double across, double up)
            {
                _lip.At(along, across, out double x, out double z);
                return new Vec3((float)(x - _originX), (float)(_ground(x, z) + up), (float)(z - _originZ));
            }

            /// <summary>The snow's height so far along and across.</summary>
            public float Snow(double along, double across)
            {
                _lip.At(along, across, out double x, out double z);
                return _ground(x, z);
            }

            /// <summary>The point so far along and across at a height.</summary>
            public Vec3 At(double along, double across, double height)
            {
                _lip.At(along, across, out double x, out double z);
                return new Vec3((float)(x - _originX), (float)height, (float)(z - _originZ));
            }

            public Vec3 Deck(double t, double w)
            {
                double up = t <= 0 ? -FootUnder : _lip.HeightAt(t) + Over;
                return OnSnow((t - 1) * _lip.Run, w * _lip.HalfWidth, up);
            }

            /// <summary>Where the snow at a side has run out into the ground beside the deck at t.</summary>
            public Vec3 Out(double t, int side) => OnSnow((t - 1) * _lip.Run, side * (_lip.HalfWidth + JumpGapLip.Flare * (0.25 + 0.75 * t)), -0.12);

            /// <summary>On the face under the lip: down 0 at the lip's edge to 1 under the snow.</summary>
            public Vec3 Face(double w, double down)
            {
                Vec3 top = Deck(1, w), foot = OnSnow(-Undercut, w * _lip.HalfWidth, -Skirt);
                return top + (foot - top) * (float)down;
            }
        }

        /// <summary>
        /// The ramp's solid: its deck, sides and face as one part, in the chunk's own frame (origin at
        /// course (originX, originZ)). ground gives the snow's height there at a course x and z.
        /// </summary>
        public static ArtPart Solid(in JumpGapLip lip, double originX, double originZ, Func<double, double, float> ground)
        {
            var b = new ModelBuilder("JumpGapSolid");
            b.Paint("Solid", SnowColor);
            var f = new Frame(in lip, originX, originZ, ground);
            Deck(b, in f);
            Sides(b, in f, in lip);
            Face(b, in f, in lip, 0, 1);
            return b.Build().Parts[0];
        }

        /// <summary>
        /// The middle of the lip on the deck's top, in the chunk's own frame, and how steeply the deck leaves it
        /// (degrees above level): what the takeoff zone is built from.
        /// </summary>
        public static Vec3 Lip(in JumpGapLip lip, double originX, double originZ, Func<double, double, float> ground, out float angle)
        {
            var f = new Frame(in lip, originX, originZ, ground);
            Vec3 top = f.Deck(1, 0), before = f.Deck(1 - 1.0 / Rows, 0);
            angle = (float)(Math.Atan2(top.Y - before.Y, lip.Run / Rows) * 180.0 / Math.PI);
            return top;
        }

        /// <summary>Adds the ramp as it is seen to b, in the chunk's own frame. The light one is plainer.</summary>
        public static void Add(ModelBuilder b, in JumpGapLip lip, double originX, double originZ, Func<double, double, float> ground, bool light)
        {
            var f = new Frame(in lip, originX, originZ, ground);
            float yaw = (float)(Math.Atan2(lip.DirX, lip.DirZ) * 180.0 / Math.PI);
            Snow(b);
            Deck(b, in f);
            Sides(b, in f, in lip);
            Band(b, in f);

            var random = new ArtRandom(6151 + (lip.Id & 0xffff));
            switch (lip.Look)
            {
                case JumpGapLook.Candy: Candy(b, in f, in lip, yaw, light); break;
                case JumpGapLook.SnowBank: SawnIce(b, in f, in lip, ref random, light); break;
                case JumpGapLook.Logs: Logs(b, in f, in lip, ref random, light); break;
                default: Drift(b, in f, in lip, ref random, light); break;
            }
            Poles(b, in f, in lip, yaw);
        }

        internal static void Snow(ModelBuilder b) => b.Paint(SnowPart, SnowColor, 0.3f);

        private static void Deck(ModelBuilder b, in Frame f)
        {
            for (int row = 0; row < Rows; row++)
            {
                double t0 = row / (double)Rows, t1 = (row + 1) / (double)Rows;
                for (int column = 0; column < Columns; column++)
                {
                    double w0 = -1 + 2.0 * column / Columns, w1 = -1 + 2.0 * (column + 1) / Columns;
                    Quad(b, f.Deck(t0, w0), f.Deck(t1, w0), f.Deck(t1, w1), f.Deck(t0, w1), Vec3.Up);
                }
            }
        }

        // The snow banked up against both sides
        private static void Sides(ModelBuilder b, in Frame f, in JumpGapLip lip)
        {
            var right = new Vec3((float)lip.DirZ, 0.8f, -(float)lip.DirX);
            var left = new Vec3(-(float)lip.DirZ, 0.8f, (float)lip.DirX);
            var ahead = new Vec3((float)lip.DirX, 0f, (float)lip.DirZ);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < Rows; row++)
                {
                    double t0 = row / (double)Rows, t1 = (row + 1) / (double)Rows;
                    Quad(b, f.Deck(t0, side), f.Deck(t1, side), f.Out(t1, side), f.Out(t0, side), side > 0 ? right : left);
                }

                // Its end, beside the face
                Vec3 lipEdge = f.Deck(1, side), foot = f.Face(side, 1), bank = f.Out(1, side);
                b.Triangle(lipEdge, bank, foot, ahead);
            }
        }

        // The face under the lip between two depths of it
        private static void Face(ModelBuilder b, in Frame f, in JumpGapLip lip, double from, double to)
        {
            var ahead = new Vec3((float)lip.DirX, 0f, (float)lip.DirZ);
            for (int column = 0; column < Columns; column++)
            {
                double w0 = -1 + 2.0 * column / Columns, w1 = -1 + 2.0 * (column + 1) / Columns;
                Quad(b, f.Face(w0, from), f.Face(w1, from), f.Face(w1, to), f.Face(w0, to), ahead);
            }
        }

        // The lime, sprayed on the snow from the lip back: its pieces bend where the deck's rows do
        private static void Band(ModelBuilder b, in Frame f)
        {
            SprayPaint.Paint(b, BandPart);
            var lift = new Vec3(0f, BandLift, 0f);
            const float whole = 1f + SprayPaint.Over;
            for (float back = 0f; back < whole - 1e-3f;)
            {
                float next = Math.Min(whole, (MathF.Floor(back * BandRows + 1e-3f) + 1f) / BandRows);
                double t0 = 1 - back * BandRows / (double)Rows, t1 = 1 - next * BandRows / (double)Rows;
                for (int column = 0; column < Columns; column++)
                {
                    float a = (float)column / Columns, c = (float)(column + 1) / Columns;
                    SprayBoards.Face(b, f.Deck(t0, 2 * a - 1) + lift, f.Deck(t0, 2 * c - 1) + lift, f.Deck(t1, 2 * c - 1) + lift, f.Deck(t1, 2 * a - 1) + lift, Vec3.Up,
                        SprayPaint.At(a, back), SprayPaint.At(c, back), SprayPaint.At(c, next), SprayPaint.At(a, next));
                }
                back = next;
            }
        }

        // ---------------------------------------------------------------- the light show: a present's ramp

        private static void Candy(ModelBuilder b, in Frame f, in JumpGapLip lip, float yaw, bool light)
        {
            Snow(b);
            Face(b, in f, in lip, 0, 1);

            // A striped bar along the lip's edge, and a striped post with a snow cap at either end of it
            const int bands = 9;
            for (int i = 0; i < bands; i++)
            {
                double w0 = -1.04 + 2.08 * i / bands, w1 = -1.04 + 2.08 * (i + 1) / bands;
                Cane(b, i);
                var down = new Vec3((float)lip.DirX * 0.05f, -0.12f, (float)lip.DirZ * 0.05f);
                b.Tube(f.Deck(1, w0) + down, f.Deck(1, w1) + down, 0.13f, 0.13f, light ? 5 : 8, i == 0, i == bands - 1);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 foot = f.OnSnow(0.18, side * (lip.HalfWidth + 0.3), -0.3);
                const int rings = 7;
                const float step = 0.36f;
                for (int i = 0; i < rings; i++)
                {
                    Cane(b, i + 1);
                    b.Tube(foot + new Vec3(0f, i * step, 0f), foot + new Vec3(0f, (i + 1) * step, 0f), 0.14f, 0.14f, light ? 5 : 8, false, i == rings - 1);
                }
                Snow(b);
                b.Push().Translate(foot.X, foot.Y + rings * step + 0.06f, foot.Z).Scale(1f, 0.75f, 1f).Ball(0.25f, 1).Pop();
            }
        }

        internal static void Cane(ModelBuilder b, int i)
        {
            if ((i & 1) == 0) b.Paint("JumpGapRed", RedColor, CaneGlow, 0.6f);
            else b.Paint("JumpGapWhite", WhiteColor, CaneGlow, 0.6f);
        }

        // ---------------------------------------------------------------- the lake: snow shovelled onto sawn ice

        private static void SawnIce(ModelBuilder b, in Frame f, in JumpGapLip lip, ref ArtRandom random, bool light)
        {
            Snow(b);
            Face(b, in f, in lip, 0, 0.3);
            Ice(b, !light);
            Face(b, in f, in lip, 0.3, 1);
            if (light) return;

            // Blocks of it, one beside the other under the lip, no two alike
            float yaw = (float)(Math.Atan2(lip.DirX, lip.DirZ) * 180.0 / Math.PI);
            const int blocks = 6;
            double wide = 2 * lip.HalfWidth / blocks;
            for (int i = 0; i < blocks; i++)
            {
                double across = -lip.HalfWidth + wide * (i + 0.5);
                float high = (float)lip.Rise * random.Range(0.52f, 0.68f);
                Vec3 at = f.OnSnow(-0.12 + random.Range(-0.05f, 0.05f), across, high * 0.5 - 0.1);
                b.Push().Translate(at.X, at.Y, at.Z).RotateY(yaw + random.Range(-4f, 4f));
                Ice(b, false);
                b.Box((float)wide * 0.93f, high + 0.2f, 0.42f);
                b.Pop();
            }

            // Two left lying beside it
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 at = f.OnSnow(-1.2 - random.Range(0f, 1.6f), side * (lip.HalfWidth + JumpGapLip.Flare + 0.5), 0.16);
                b.Push().Translate(at.X, at.Y, at.Z).RotateY(yaw + random.Range(20f, 70f));
                Ice(b, false);
                b.Box(0.8f, 0.42f, 0.55f);
                b.Pop();
            }
        }

        internal static void Ice(ModelBuilder b, bool deep) => b.Paint(deep ? "JumpGapDeep" : "JumpGapIce", deep ? DeepColor : IceColor, IceGlow, 0.7f);

        // ---------------------------------------------------------------- the couloir: a lip of wind

        // The face in the layers the storms laid down, and a rim of snow curling over it
        private static void Drift(ModelBuilder b, in Frame f, in JumpGapLip lip, ref ArtRandom random, bool light)
        {
            if (light)
            {
                Snow(b);
                Face(b, in f, in lip, 0, 1);
                return;
            }
            const int layers = 5;
            double from = 0;
            for (int i = 0; i < layers; i++)
            {
                double to = i == layers - 1 ? 1 : (i + 1.0) / layers + random.Range(-0.05f, 0.05f);
                if (i % 2 == 0) b.Paint("JumpGapPacked", PackedColor, 0.25f);
                else b.Paint("JumpGapSeam", SeamColor, 0.3f);
                Face(b, in f, in lip, from, to);
                from = to;
            }

            Snow(b);
            const int pieces = 7;
            for (int i = 0; i < pieces; i++)
            {
                double w = -1 + 2.0 * (i + 0.5) / pieces;
                Vec3 a = f.Deck(1, w - 1.15 / pieces), c = f.Deck(1, w + 1.15 / pieces);
                float fat = random.Range(0.12f, 0.2f);
                var over = new Vec3((float)lip.DirX * 0.06f, -fat - 0.01f, (float)lip.DirZ * 0.06f);
                b.Tube(a + over, c + over, fat, fat * 0.9f, 6, true, true);
            }
        }

        // ---------------------------------------------------------------- trees and cliffs: logs

        private static void Logs(ModelBuilder b, in Frame f, in JumpGapLip lip, ref ArtRandom random, bool light)
        {
            Snow(b);
            Face(b, in f, in lip, 0, 1);

            // Stacked under the lip, their sawn ends out at both sides
            const float thick = 0.17f;
            int logs = Math.Max(2, (int)Math.Floor((lip.Rise - 0.12) / (2 * thick)));
            var ahead = new Vec3((float)lip.DirX, 0f, (float)lip.DirZ);
            for (int i = 0; i < logs; i++)
            {
                double longer = 0.15 + random.Range(0f, 0.22f), up = thick * (2 * i + 0.8);
                Vec3 a = f.OnSnow(0.02, -lip.HalfWidth - longer, up), c = f.OnSnow(0.02, lip.HalfWidth + longer, up);
                b.Paint("JumpGapBark", BarkColor, 0.1f);
                float r = thick * random.Range(0.92f, 1.06f);
                b.Tube(a, c, r, r * 0.94f, light ? 5 : 7, false, false);
                Vec3 along = (c - a).Normalized();
                b.Paint("JumpGapCut", CutColor, 0.15f);
                b.Tube(a - along * 0.012f, a, r * 0.97f, r * 0.97f, light ? 5 : 7, true, false);
                b.Tube(c, c + along * 0.012f, r * 0.92f, r * 0.92f, light ? 5 : 7, false, true);
                if (light) continue;
                b.Paint("JumpGapRing", RingColor, 0.15f);
                b.Tube(a - along * 0.02f, a, r * 0.5f, r * 0.5f, 6, true, false);
                b.Tube(c, c + along * 0.02f, r * 0.46f, r * 0.46f, 6, false, true);
            }

            // Two stakes hold them
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 foot = f.OnSnow(0.02, side * lip.HalfWidth * 0.72, -0.3) + ahead * (thick + 0.07f);
                b.Paint("JumpGapBark", BarkColor, 0.1f);
                b.Tube(foot, foot + new Vec3(0f, (float)lip.Rise * 0.86f + 0.3f, 0f), 0.08f, 0.07f, light ? 4 : 6, false, false);
                b.Paint("JumpGapCut", CutColor, 0.15f);
                Vec3 top = foot + new Vec3(0f, (float)lip.Rise * 0.86f + 0.3f, 0f);
                b.Tube(top, top + new Vec3(0f, 0.012f, 0f), 0.07f, 0.07f, light ? 4 : 6, false, true);
            }
        }

        // ---------------------------------------------------------------- the far edge

        // Two thin poles, each with a pennant pointing outward, where the far edge is, or beside the near end of what there is to land on. Nothing
        // solid: a board goes through them
        private static void Poles(ModelBuilder b, in Frame f, in JumpGapLip lip, float yaw)
        {
            double along = lip.Landing.Exists ? lip.Landing.Near : lip.Gap, beside = Math.Max(lip.HalfWidth + PolesBeside, lip.Landing.Wide + PolesOff);
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 foot = f.OnSnow(along, side * beside, -0.3);
                b.Push().Translate(foot.X, foot.Y, foot.Z).RotateY(yaw);
                b.Paint("JumpGapPole", PoleColor, 0.3f);
                b.Tube(Vec3.Zero, new Vec3(0f, PoleHeight + 0.3f, 0f), 0.035f, 0.025f, 4, false, true);
                Cloth(b);
                float top = PoleHeight + 0.24f;
                Vec3 a = new Vec3(side * 0.03f, top, 0f), c = new Vec3(side * 0.03f, top - 0.42f, 0f), tip = new Vec3(side * 0.72f, top - 0.25f, 0.06f);
                b.Triangle(a, c, tip, new Vec3(0f, 0f, 1f));
                b.Triangle(a, c, tip, new Vec3(0f, 0f, -1f));
                b.Pop();
            }
        }

        internal static void Cloth(ModelBuilder b) => b.Paint("JumpGapCloth", ClothColor, ClothGlow, 0.1f);

        internal static void Quad(ModelBuilder b, Vec3 a, Vec3 c, Vec3 d, Vec3 e, Vec3 outward)
        {
            b.Triangle(a, c, d, outward);
            b.Triangle(a, d, e, outward);
        }
    }
}
