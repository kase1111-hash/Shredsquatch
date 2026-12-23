using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The snow bike: a bicycle's frame on two skis, one behind the other, with a long soft seat, a
    /// sprung back end, pegs to put the feet on in the air, and handlebars that turn the front ski. A
    /// round name plate with a snowflake hangs on the bars and a bell sits on the left of them. The
    /// rider has a little ski of his own under each boot.
    /// </summary>
    /// <remarks>
    /// Bike space: metres, the origin on the snow under the middle of the frame, +Z ahead. Three models,
    /// as three things move: the frame with the rear ski, the front end (its own origin on the steering
    /// axis, HeadY up and HeadZ ahead, which leans back SteerRake degrees), and a foot ski (the Foot
    /// socket's space, under the boot's sole). The parts wear GearLook's materials.
    /// </remarks>
    public static class SnowBikeArt
    {
        /// <summary>The parts by name.</summary>
        public const string FramePart = "BikeFrame", SkiPart = "BikeSkis", SeatPart = "BikeSeat", MetalPart = "BikeMetal";

        /// <summary>The steering axis goes through here, leaning back this many degrees from upright.</summary>
        public const float HeadY = 0.95f, HeadZ = 0.36f, SteerRake = 20f;

        /// <summary>The middle of each grip, bike space with the bars straight.</summary>
        public const float GripX = 0.30f, GripY = 1.06f, GripZ = 0.42f;

        /// <summary>The top of the seat, and the middle of it.</summary>
        public const float SeatY = 0.62f, SeatZ = -0.22f, SeatLength = 0.42f;

        /// <summary>Where the ankles are with the feet on the pegs.</summary>
        public const float PegX = 0.21f, PegAnkleY = 0.30f, PegAnkleZ = 0.06f;

        /// <summary>The two skis: the middle of each, and its length and width.</summary>
        public const float FrontSkiZ = 0.55f, FrontSkiLength = 0.85f, RearSkiZ = -0.45f, RearSkiLength = 1f, SkiWidth = 0.11f;

        /// <summary>The ends of the whole bike on the snow, and the tip and the tail that touch it last.</summary>
        public const float TipZ = FrontSkiZ + FrontSkiLength * 0.5f, TailZ = RearSkiZ - RearSkiLength * 0.5f;

        /// <summary>A foot ski's length and width, and how high the ankle is over the snow standing on it.</summary>
        public const float FootSkiLength = 0.42f, FootSkiWidth = 0.09f, FootSkiAnkle = -BootArt.SoleY + SkiThick;

        /// <summary>The name plate's middle, bike space with the bars straight.</summary>
        public const float PlateY = 1.115f, PlateZ = 0.505f;

        private const float SkiThick = 0.016f;
        private const float TubeRadius = 0.022f;
        private const float Crease = 50f;

        // The front end is drawn about the point the bars turn on
        private static Vec3 Front(float x, float y, float z) => new Vec3(x, y - HeadY, z - HeadZ);

        private static ModelBuilder PaintFrame(ModelBuilder b) => b.Paint(FramePart, new ArtColor(0.89f, 0.28f, 0.24f), 0.55f).Soft(Crease);
        private static ModelBuilder PaintSki(ModelBuilder b) => b.Paint(SkiPart, new ArtColor(0.95f, 0.76f, 0.19f), 0.45f).Soft(Crease);
        private static ModelBuilder PaintSeat(ModelBuilder b) => b.Paint(SeatPart, new ArtColor(0.14f, 0.15f, 0.18f), 0.3f).Soft(Crease);
        private static ModelBuilder PaintMetal(ModelBuilder b) => b.Paint(MetalPart, new ArtColor(0.62f, 0.65f, 0.7f), 0.55f, 0.4f).Soft(Crease);

        #region The frame

        /// <summary>The frame, the seat, the spring and the rear ski.</summary>
        public static ArtModel BuildFrame()
        {
            var b = new ModelBuilder("BikeFrame");
            var cluster = new Vec3(0f, 0.475f, -0.19f);     // under the seat
            var bracket = new Vec3(0f, 0.27f, -0.04f);      // where the pegs are
            var pivot = new Vec3(0f, 0.25f, -0.14f);        // the back end swings on this
            var foot = new Vec3(0f, 0.125f, -0.47f);        // on the rear ski

            PaintFrame(b);
            b.Tube(AlongHead(-0.17f), AlongHead(-0.36f), 0.034f, 0.034f, 8);                     // the head tube
            b.Tube(AlongHead(-0.215f), cluster, TubeRadius, TubeRadius, 6, false, false);        // the top tube
            b.Tube(AlongHead(-0.32f), bracket, 0.03f, 0.027f, 6, false, true);                   // the down tube
            b.Tube(bracket, new Vec3(0f, 0.53f, -0.215f), TubeRadius, TubeRadius, 6, false, false);  // the seat tube
            b.Tube(bracket, pivot + new Vec3(0f, 0f, -0.03f), 0.026f, 0.03f, 6);
            for (int side = -1; side <= 1; side += 2)
            {
                // The back end, a fork lying down
                var x = new Vec3(side * 0.042f, 0f, 0f);
                b.Tube(pivot + x, foot + x, 0.017f, 0.015f, 5, true, true);
                b.Tube(foot + x, new Vec3(side * 0.03f, 0.40f, -0.30f), 0.012f, 0.012f, 4, false, true);
            }
            b.Push().Translate(0f, 0.40f, -0.30f).Box(0.085f, 0.03f, 0.03f).Pop();

            // The spring from the back end to the frame, and what the rider stands and sits on
            PaintMetal(b);
            Spring(b, new Vec3(0f, 0.385f, -0.285f), new Vec3(0f, 0.33f, -0.10f));
            b.Tube(new Vec3(-0.27f, PegAnkleY + BootArt.SoleY - 0.012f, 0.085f), new Vec3(0.27f, PegAnkleY + BootArt.SoleY - 0.012f, 0.085f), 0.012f, 0.012f, 5);
            b.Tube(bracket, new Vec3(0f, PegAnkleY + BootArt.SoleY - 0.012f, 0.085f), 0.015f, 0.013f, 5, false, false);
            b.Push().Translate(0f, 0.085f, foot.Z).Box(0.07f, 0.075f, 0.13f).Pop();              // the rear ski's mount

            PaintSeat(b);
            Seat(b);

            PaintSki(b);
            Ski(b, RearSkiZ - RearSkiLength * 0.5f, RearSkiLength, SkiWidth, 0.075f, 0.022f);
            return b.Build();
        }

        // Four coils on a rod
        private static void Spring(ModelBuilder b, Vec3 from, Vec3 to)
        {
            b.Tube(from, to, 0.008f, 0.008f, 4, false, false);
            const int Coils = 4;
            for (int i = 0; i < Coils; i++)
            {
                Vec3 a = Vec3.Lerp(from, to, (i + 0.22f) / Coils), c = Vec3.Lerp(from, to, (i + 0.78f) / Coils);
                b.Tube(a, c, 0.024f, 0.024f, 6);
            }
        }

        // A long soft saddle: narrow at the nose, wide and turned up a little at the back
        private static void Seat(ModelBuilder b)
        {
            float back = SeatZ - SeatLength * 0.5f;
            float[] at = { 0f, 0.05f, 0.35f, 0.75f, 0.95f, 1f };
            float[] half = { 0.055f, 0.078f, 0.080f, 0.058f, 0.044f, 0.030f };
            float[] top = { 0.625f, 0.638f, SeatY, SeatY, 0.612f, 0.598f };
            var rows = new Vec3[at.Length][];
            for (int i = 0; i < at.Length; i++)
            {
                float z = back + SeatLength * at[i], h = half[i], y = top[i];
                rows[i] = new[]
                {
                    new Vec3(-h * 0.7f, 0.545f, z), new Vec3(-h, y - 0.030f, z), new Vec3(-h * 0.62f, y, z),
                    new Vec3(h * 0.62f, y, z), new Vec3(h, y - 0.030f, z), new Vec3(h * 0.7f, 0.545f, z)
                };
            }
            ArtSheet.Skin(b, rows, true);
            Cap(b, rows[0], false);
            Cap(b, rows[at.Length - 1], true);
        }

        #endregion

        #region The front end

        /// <summary>Everything the bars turn: bars, grips, bell, name plate, fork and the front ski.</summary>
        public static ArtModel BuildFront()
        {
            var b = new ModelBuilder("BikeFront");
            Vec3 clamp = Front(0f, 1.045f, 0.395f);

            PaintFrame(b);
            Vec3 crown = Local(AlongHead(-0.385f));
            b.Push().Translate(crown.X, crown.Y, crown.Z).RotateX(-SteerRake).Box(0.15f, 0.045f, 0.055f).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                var top = crown + new Vec3(side * 0.058f, 0f, 0f);
                b.Tube(top, Front(side * 0.058f, 0.12f, 0.585f), 0.019f, 0.015f, 5);
            }

            PaintMetal(b);
            b.Tube(Local(AlongHead(-0.17f)), Local(AlongHead(0.03f)), 0.02f, 0.02f, 6, false, true);     // the stem
            b.Tube(Local(AlongHead(0.02f)), clamp, 0.018f, 0.018f, 5, false, true);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(clamp, Front(side * 0.15f, GripY, GripZ + 0.012f), 0.013f, 0.013f, 5, false, false);
                b.Tube(Front(side * 0.15f, GripY, GripZ + 0.012f), Front(side * 0.235f, GripY, GripZ + 0.005f), 0.013f, 0.013f, 5, false, false);
            }
            b.Push().Translate(0f, 0.085f - HeadY, 0.585f - HeadZ).Box(0.15f, 0.075f, 0.10f).Pop();      // the front ski's mount
            Vec3 bell = Front(-0.135f, GripY + 0.012f, GripZ + 0.012f);
            b.Tube(bell, bell + new Vec3(0f, 0.018f, 0f), 0.032f, 0.029f, 8, true, false);
            b.Tube(bell + new Vec3(0f, 0.018f, 0f), bell + new Vec3(0f, 0.036f, 0f), 0.029f, 0.010f, 8, false, true);

            PaintSeat(b);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(Front(side * 0.235f, GripY, GripZ + 0.005f), Front(side * 0.375f, GripY, GripZ - 0.008f), 0.019f, 0.021f, 6);
            }

            PaintSki(b);
            b.Push().Translate(0f, -HeadY, -HeadZ);
            Ski(b, FrontSkiZ - FrontSkiLength * 0.5f, FrontSkiLength, SkiWidth, 0.10f, 0.012f);
            b.Pop();

            Plate(b, clamp);
            return b.Build();
        }

        // A round plate on the bars, a snowflake on both faces: the rider looks at the back of it
        private static void Plate(ModelBuilder b, Vec3 clamp)
        {
            Vec3 at = Front(0f, PlateY, PlateZ);
            PaintMetal(b).Tube(clamp, at + new Vec3(0f, -0.03f, -0.012f), 0.008f, 0.008f, 4, false, false);
            PaintFrame(b);
            b.Push().Translate(at.X, at.Y, at.Z).RotateX(18f);
            b.Tube(new Vec3(0f, 0f, -0.007f), new Vec3(0f, 0f, 0.007f), 0.074f, 0.074f, 14);
            PaintSki(b);
            for (int i = 0; i < 3; i++)
            {
                b.Push().RotateZ(60f * i).Box(0.013f, 0.112f, 0.022f).Pop();
            }
            b.Pop();
        }

        #endregion

        #region Skis

        /// <summary>One of the two little skis under the boots: under the sole, along the foot.</summary>
        public static ArtModel BuildFootSki()
        {
            var b = new ModelBuilder("FootSki");
            PaintSki(b);
            b.Push().Translate(0f, -FootSkiAnkle, 0f);
            Ski(b, RiderBodyArt.BootCentre - FootSkiLength * 0.5f - 0.005f, FootSkiLength, FootSkiWidth, 0.045f, 0.010f);
            b.Pop();
            return b.Build();
        }

        // A ski lying on y = 0 from its tail at z: straight sides drawn in a little at the middle, the
        // tip rounded and turned up, the tail turned up less
        private static void Ski(ModelBuilder b, float z, float length, float width, float tip, float tail)
        {
            float[] at = { 0f, 0.05f, 0.5f, 0.76f, 0.88f, 0.96f, 1f };
            float[] wide = { 0.72f, 0.96f, 0.86f, 1f, 0.92f, 0.62f, 0.26f };
            float[] lift = { tail, tail * 0.35f, 0f, 0f, tip * 0.30f, tip * 0.74f, tip };
            var rows = new Vec3[at.Length][];
            for (int i = 0; i < at.Length; i++)
            {
                float h = width * 0.5f * wide[i], y = lift[i], along = z + length * at[i];
                float thick = i == at.Length - 1 ? SkiThick * 0.6f : SkiThick;
                rows[i] = new[]
                {
                    new Vec3(-h, y, along), new Vec3(-h * 0.86f, y + thick, along),
                    new Vec3(h * 0.86f, y + thick, along), new Vec3(h, y, along)
                };
            }
            ArtSheet.Skin(b, rows, true);
            Cap(b, rows[0], false);
            Cap(b, rows[at.Length - 1], true);
        }

        // Closes the end of a skin whose rows go round from the lower left over the top
        private static void Cap(ModelBuilder b, Vec3[] ring, bool front)
        {
            for (int i = 1; i + 1 < ring.Length; i++) b.Triangle(ring[0], ring[i], ring[i + 1], new Vec3(0f, 0f, front ? 1f : -1f));
        }

        #endregion

        // A point on the steering axis, this far up it from where the bars turn (bike space)
        private static Vec3 AlongHead(float up)
        {
            float rake = SteerRake * MathF.PI / 180f;
            return new Vec3(0f, HeadY + up * MathF.Cos(rake), HeadZ - up * MathF.Sin(rake));
        }

        private static Vec3 Local(Vec3 p) => new Vec3(p.X, p.Y - HeadY, p.Z - HeadZ);
    }
}
