using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// An ice ramp of the boulder field (BoulderRamp): the dead end of a creek frozen up into a wedge, its
    /// deck curving off the snow to a lip head high, layered blue ice down its sides and its face with
    /// icicles under the lip, broken ice heaped along its foot, a lime band to jump from, and
    /// lime flags on tall poles either side of the lip and wands along the run-up, so it is seen from
    /// where the creek parts. Drawn in the chunk's own frame over the snow as it lies; Solid is what the
    /// board rides on. Engine-free.
    /// </summary>
    public static class BoulderRampArt
    {
        public const string IcePart = "BoulderRampIce";
        public const string DeepPart = "BoulderRampDeep";
        /// <summary>The lime sprayed on the deck to jump from, over its ice (SprayPaint).</summary>
        public const string BandPart = "BoulderRampBand";
        /// <summary>The flags' cloth.</summary>
        public const string LimePart = "BoulderRampLime";
        public const string SnowPart = GroundScatter.SnowPart;

        /// <summary>The deck lies this far over the ground on top of its curve (m), and its foot this far under it.</summary>
        public const float Over = 0.04f, FootUnder = 0.1f;

        /// <summary>How deep the ramp's sides go into the ground (m).</summary>
        public const float Skirt = 0.7f;

        /// <summary>Rows of the deck along the ramp and columns across it.</summary>
        public const int Rows = 10, Columns = 3;

        /// <summary>The lime band covers the last rows of the deck, and lies this far over them (m).</summary>
        public const int BandRows = 2;
        public const float BandLift = 0.04f;

        /// <summary>The flags' poles by the lip (m).</summary>
        public const float FlagHeight = 5.6f;

        // The glacier's own ice (TerrainGenerator.IceMaterial), its deep blue (CrevasseArt), the takeoff
        // band's lime (SprayPaint.Lime) for the flags
        private static readonly ArtColor IceColor = new ArtColor(0.68f, 0.87f, 1.00f);
        private static readonly ArtColor IceGlow = new ArtColor(0.05f, 0.10f, 0.14f);
        private static readonly ArtColor DeepColor = new ArtColor(0.22f, 0.52f, 0.86f);
        private static readonly ArtColor DeepGlow = new ArtColor(0.02f, 0.07f, 0.14f);
        private static readonly ArtColor LimeColor = SprayPaint.Lime;
        private static readonly ArtColor LimeGlow = new ArtColor(0.25f, 0.40f, 0.07f);
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);

        // The ramp in the chunk's frame: a place t along it (0 foot, 1 lip) and w across it (-1 to 1)
        private readonly struct Frame
        {
            private readonly BoulderRamp _ramp;
            private readonly double _originX, _originZ;
            private readonly Func<double, double, float> _ground;

            public Frame(in BoulderRamp ramp, double originX, double originZ, Func<double, double, float> ground)
            {
                _ramp = ramp;
                _originX = originX;
                _originZ = originZ;
                _ground = ground;
            }

            /// <summary>Course x and z along metres down the ramp from its foot and across metres to its right.</summary>
            private void Course(double along, double across, out double x, out double z)
            {
                double dx = _ramp.DirX, dz = _ramp.DirZ;
                x = _ramp.FootX + dx * along + dz * across;
                z = _ramp.FootZ + dz * along - dx * across;
            }

            /// <summary>The point up metres over the snow there.</summary>
            public Vec3 OnSnow(double along, double across, double up)
            {
                Course(along, across, out double x, out double z);
                return new Vec3((float)(x - _originX), (float)(_ground(x, z) + up), (float)(z - _originZ));
            }

            public Vec3 Deck(double t, double w)
            {
                double up = t <= 0 ? -FootUnder : BoulderRamp.HeightAt(t) + Over;
                return OnSnow(t * _ramp.Length, w * _ramp.Width * 0.5, up);
            }
        }

        /// <summary>Chooses the glacier's own ice, which the ramps and the creeks' edges share.</summary>
        public static ModelBuilder PaintIce(ModelBuilder b) => b.Paint(IcePart, IceColor, IceGlow, 0.75f);

        /// <summary>Chooses the terrain's own snow.</summary>
        public static ModelBuilder PaintSnow(ModelBuilder b) => b.Paint(SnowPart, SnowColor, 0.3f);

        // The flags' lime, giving off enough of itself to be found at dusk
        private static ModelBuilder PaintLime(ModelBuilder b) => b.Paint(LimePart, LimeColor, LimeGlow, 0.2f);

        /// <summary>
        /// The ramp's solid: its deck, sides and face as one part, in the chunk's own frame (origin at
        /// course (originX, originZ)). ground gives the snow's height there at a course x and z.
        /// </summary>
        public static ArtPart Solid(in BoulderRamp ramp, double originX, double originZ, Func<double, double, float> ground)
        {
            var b = new ModelBuilder("BoulderRampSolid");
            b.Paint("Solid", IceColor);
            var f = new Frame(in ramp, originX, originZ, ground);
            Deck(b, in f);
            Walls(b, in f, in ramp, null, null);
            return b.Build().Parts[0];
        }

        /// <summary>
        /// The middle of the lip on the deck's top, in the chunk's own frame, and how steeply the deck leaves it
        /// (degrees above level): what the takeoff zone is built from.
        /// </summary>
        public static Vec3 Lip(in BoulderRamp ramp, double originX, double originZ, Func<double, double, float> ground, out float angle)
        {
            var f = new Frame(in ramp, originX, originZ, ground);
            Vec3 lip = f.Deck(1, 0), before = f.Deck(1 - 1.0 / Rows, 0);
            angle = (float)(Math.Atan2(lip.Y - before.Y, ramp.Length / Rows) * 180.0 / Math.PI);
            return lip;
        }

        /// <summary>Adds the ramp as it is seen to b, in the chunk's own frame. The light one has no icicles and no broken ice.</summary>
        public static void Add(ModelBuilder b, in BoulderRamp ramp, double originX, double originZ, Func<double, double, float> ground, bool light)
        {
            var f = new Frame(in ramp, originX, originZ, ground);
            Action ice = () => PaintIce(b);
            Action deep = () => b.Paint(DeepPart, DeepColor, DeepGlow, 0.7f);
            ice();
            Deck(b, in f);
            Band(b, in f);
            Walls(b, in f, in ramp, ice, deep);
            Flags(b, in f, in ramp);
            if (light) return;

            var random = new ArtRandom(8221 + ramp.Variant * 17);
            double half = ramp.Width * 0.5, length = ramp.Length;

            // Icicles under the lip
            ice();
            for (int i = 0; i < 9; i++)
            {
                double across = half * (-0.92 + 0.23 * i + random.Range(-0.06f, 0.06f));
                Vec3 top = f.OnSnow(length - 0.12, across, BoulderRamp.Rise - 0.22);
                float hang = random.Range(0.3f, 1.05f);
                b.Tube(top, top + new Vec3(0f, -hang, 0f), random.Range(0.06f, 0.12f), 0f, 4, false, false);
            }

            // Broken ice heaped against both sides, lower toward the foot, with snow on the bigger pieces
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    double t = 0.3 + 0.19 * i + random.Range(-0.05f, 0.05f);
                    float size = (float)(0.28 + 0.75 * t * t) * random.Range(0.8f, 1.15f);
                    Vec3 at = f.OnSnow(t * length, side * (half + 0.25 * size), 0.15 * size);
                    b.Push().Translate(at.X, at.Y, at.Z).RotateY(random.Range(0f, 360f)).RotateX(random.Range(-25f, 25f));
                    int dice = random.Range(0, 9999);
                    if (i % 2 == 0) ice(); else deep();
                    b.Scale(size, size * 0.9f, size * 1.2f).Ball(1f, 0, 0.22f, dice);
                    if (size > 0.5f)
                    {
                        PaintSnow(b);
                        b.Translate(0f, 0.5f, 0f).Scale(0.72f, 0.55f, 0.72f).Ball(1f, 0, 0.15f, dice + 1);
                    }
                    b.Pop();
                }
            }
        }

        // The deck, foot to lip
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

        // The lime, sprayed on the ice from the lip back: its pieces bend where the deck's rows do
        private static void Band(ModelBuilder b, in Frame f)
        {
            SprayPaint.Paint(b, BandPart);
            var lift = new Vec3(0f, BandLift, 0f);
            const float whole = 1f + SprayPaint.Over;
            for (float back = 0f; back < whole - 1e-3f;)
            {
                // To the next row's edge, or to where the specks end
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

        // Both sides and the face under the lip, in layers: the upper ice, the deeper blue under it
        private static void Walls(ModelBuilder b, in Frame f, in BoulderRamp ramp, Action upper, Action lower)
        {
            double length = ramp.Length, half = ramp.Width * 0.5;
            var ahead = new Vec3((float)ramp.DirX, 0f, (float)ramp.DirZ);
            var right = new Vec3((float)ramp.DirZ, 0f, -(float)ramp.DirX);
            for (int layer = 0; layer < 2; layer++)
            {
                if (layer == 0) upper?.Invoke(); else lower?.Invoke();
                for (int row = 0; row < Rows; row++)
                {
                    double t0 = row / (double)Rows, t1 = (row + 1) / (double)Rows;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec3 a0 = f.Deck(t0, side), a1 = f.Deck(t1, side);
                        Vec3 c0 = f.OnSnow(t0 * length, side * half, -Skirt), c1 = f.OnSnow(t1 * length, side * half, -Skirt);
                        Vec3 m0 = a0 + (c0 - a0) * Seam(row), m1 = a1 + (c1 - a1) * Seam(row + 1);
                        if (layer == 0) Quad(b, a0, a1, m1, m0, right * side);
                        else Quad(b, m0, m1, c1, c0, right * side);
                    }
                }

                for (int column = 0; column < Columns; column++)
                {
                    double w0 = -1 + 2.0 * column / Columns, w1 = -1 + 2.0 * (column + 1) / Columns;
                    Vec3 a0 = f.Deck(1, w0), a1 = f.Deck(1, w1);
                    Vec3 c0 = f.OnSnow(length - 0.6, w0 * half, -Skirt), c1 = f.OnSnow(length - 0.6, w1 * half, -Skirt);
                    float s0 = column == 0 ? Seam(Rows) : Seam(column + 31), s1 = column == Columns - 1 ? Seam(Rows) : Seam(column + 32);
                    Vec3 m0 = a0 + (c0 - a0) * s0, m1 = a1 + (c1 - a1) * s1;
                    if (layer == 0) Quad(b, a0, a1, m1, m0, ahead);
                    else Quad(b, m0, m1, c1, c0, ahead);
                }
            }

            // The undercut face leaves a sliver open at either corner of the lip: closed here
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 lip = f.Deck(1, side), back = f.OnSnow(length - 0.6, side * half, -Skirt), front = f.OnSnow(length, side * half, -Skirt);
                b.Triangle(lip, back, front, right * side);
            }
        }

        // Where the upper ice gives way to the blue, as a share of the way down: ragged
        private static float Seam(int k) => 0.36f + 0.09f * MathF.Sin(k * 2.4f);

        // Tall flags either side of the lip on poles in the deep ice's blue, and two pairs of wands up the run-up
        private static void Flags(ModelBuilder b, in Frame f, in BoulderRamp ramp)
        {
            double length = ramp.Length, half = ramp.Width * 0.5;
            float yaw = (float)(Math.Atan2(ramp.DirX, ramp.DirZ) * 180.0 / Math.PI);
            for (int side = -1; side <= 1; side += 2)
            {
                Flag(b, f.OnSnow(length - 0.5, side * (half + 0.55), -0.4), yaw, side, FlagHeight, 0.95f, 2.9f);
                Flag(b, f.OnSnow(-11, side * (half + 1.6), -0.4), yaw, side, 2.9f, 0.55f, 0.9f);
                Flag(b, f.OnSnow(-22, side * (half + 1.6), -0.4), yaw, side, 2.9f, 0.55f, 0.9f);
            }
        }

        // One pole with a banner on its outer side, square to the way it is ridden
        private static void Flag(ModelBuilder b, Vec3 foot, float yaw, int side, float height, float wide, float drop)
        {
            b.Push().Translate(foot.X, foot.Y, foot.Z).RotateY(yaw);
            b.Paint(DeepPart, DeepColor, DeepGlow, 0.7f);
            b.Tube(Vec3.Zero, new Vec3(0f, height + 0.4f, 0f), 0.07f, 0.05f, 4, false, true);
            PaintLime(b);
            b.Translate(side * (0.08f + wide * 0.5f), height + 0.3f - drop * 0.5f, 0f).Box(wide, drop, 0.05f);
            b.Pop();
        }

        private static void Quad(ModelBuilder b, Vec3 a, Vec3 c, Vec3 d, Vec3 e, Vec3 outward)
        {
            b.Triangle(a, c, d, outward);
            b.Triangle(a, d, e, outward);
        }
    }
}
