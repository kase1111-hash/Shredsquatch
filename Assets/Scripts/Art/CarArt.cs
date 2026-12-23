using System;
using Shredsquatch.Modes;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Hollypine's vehicles: three generic car shapes (a hatch, a saloon, a van) in the town's six
    /// paints, and the snow plow with its blade and two amber beacons. No makes, no badges, no
    /// emblems. The origin is the body's centre on the ground and +Z is the way it drives. The
    /// parked cars in the town's chunk models are drawn with Add into the chunk's own builder;
    /// the moving ones are whole models (Build), with their lights on.
    /// </summary>
    public static class CarArt
    {
        public const int Shapes = 3;
        public const int Paints = 6;

        /// <summary>The headlights (white, glowing) and tail lights (red, glowing) of a moving vehicle.</summary>
        public const string GlowPart = "Glow";
        public const string TailGlowPart = "TailGlow";

        /// <summary>The plow's two amber beacons, flashed in turn (TownTraffic turns their renderers on and off).</summary>
        public const string BeaconAPart = "BeaconA";
        public const string BeaconBPart = "BeaconB";

        public static readonly ArtColor Glass = new ArtColor(0.215f, 0.295f, 0.385f);
        public static readonly ArtColor Metal = new ArtColor(0.155f, 0.165f, 0.185f);
        public static readonly ArtColor HeadLight = new ArtColor(1f, 0.965f, 0.85f);
        public static readonly ArtColor TailLight = new ArtColor(0.9f, 0.085f, 0.06f);
        public static readonly ArtColor PlowYellow = new ArtColor(0.955f, 0.705f, 0.085f);
        public static readonly ArtColor Blade = new ArtColor(0.455f, 0.47f, 0.505f);
        public static readonly ArtColor Beacon = new ArtColor(1f, 0.6f, 0.055f);

        /// <summary>Body length, width and roof height (m) of each shape: hatch, saloon, van.</summary>
        public static readonly float[] Length = { 4.0f, 4.4f, 5.0f };
        public static readonly float[] Width = { 1.75f, 1.8f, 2.0f };
        public static readonly float[] Roof = { 1.45f, 1.42f, 1.85f };

        /// <summary>The snow plow's load: its height and its width, and the body's ends along the plow (m; its blade is past them).</summary>
        public const float PlowLoad = 2.5f, PlowWidth = 2.4f, PlowRear = -2.9f, PlowFront = 2.45f;

        /// <summary>The height a shape's bonnet and boot are at (m).</summary>
        public static float Waist(int shape) => shape == 2 ? 1.05f : 0.95f;
        /// <summary>The cabin: its length at the waist and at the roof, and its middle along the car (m).</summary>
        public static float CabinLength(int shape) => shape == 2 ? Length[2] - 0.9f : Length[shape] * (shape == 0 ? 0.55f : 0.48f);
        public static float CabinTopLength(int shape) => CabinLength(shape) - (shape == 2 ? 0.3f : 0.7f);
        public static float CabinZ(int shape) => shape == 1 ? -0.15f : -0.35f;

        /// <summary>The shape a vehicle kind uses: vans are shape 2, cars 0 or 1 by look.</summary>
        public static int ShapeOf(VehicleKind kind, int look)
        {
            return kind == VehicleKind.Van ? 2 : Math.Abs(look) % 2;
        }

        /// <summary>A moving vehicle as a whole model, its lights on (shape 0-2, paint 0-5; the plow ignores both).</summary>
        public static ArtModel Build(VehicleKind kind, int shape, int paint)
        {
            var b = new ModelBuilder(kind == VehicleKind.Plow ? "Plow" : "Car_" + shape + "_" + paint);
            if (kind == VehicleKind.Plow) AddPlow(b);
            else Add(b, shape, paint, false, true, false);
            return b.Build();
        }

        /// <summary>
        /// A car or van into b at its current transform: the body in a town paint, the cabin and its
        /// glass, four wheels, bumpers and the lights. Light drops the glass (the cabin is all
        /// paint) and the bumpers, and draws each axle's wheels as one block. lit draws the glowing head and tail lights; snowCap puts a parked car's snow on
        /// its roof (GroundScatter's snow part).
        /// </summary>
        public static void Add(ModelBuilder b, int shape, int paint, bool light, bool lit, bool snowCap)
        {
            shape = Math.Max(0, Math.Min(Shapes - 1, shape));
            paint = Math.Max(0, Math.Min(Paints - 1, paint));
            float length = Length[shape], width = Width[shape], roof = Roof[shape];
            bool van = shape == 2;

            // A car is smooth, whatever the shop fronts in the same paint are built of
            b.Plain(true);

            // The lower body, from the axles up to the waist
            float waist = Waist(shape);
            TownArt.PaintOf(b, paint, light);
            b.Push().Translate(0f, (0.3f + waist) * 0.5f, 0f).Box(width, waist - 0.3f, length).Pop();

            // The cabin: set back on a car, the whole length on a van
            float cabinLength = CabinLength(shape), cabinTopLength = CabinTopLength(shape);
            float cabinZ = CabinZ(shape);
            float cabinTop = Math.Max(0.2f, roof - waist);
            if (!light) b.Paint("Glass", Glass, 0.8f);
            b.Push().Translate(0f, waist, cabinZ).TaperedBox(width - 0.08f, cabinLength, cabinTop, width - 0.3f, cabinTopLength).Pop();

            // The roof panel over the glass, in the paint
            TownArt.PaintOf(b, paint, light);
            b.Push().Translate(0f, roof - 0.04f, cabinZ).Box(width - 0.3f, 0.08f, cabinTopLength).Pop();

            // Wheels and bumpers, dark
            b.Paint("Metal", Metal, 0.3f);
            float axle = length * 0.5f - 0.75f;
            if (light)
            {
                // The Light look: one block an axle for its pair of wheels, no bumpers
                b.Push().Translate(0f, 0.33f, axle).Box(width - 0.02f, 0.62f, 0.66f).Pop();
                b.Push().Translate(0f, 0.33f, -axle).Box(width - 0.02f, 0.62f, 0.66f).Pop();
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = (i % 2 == 0 ? -1f : 1f) * (width * 0.5f - 0.15f);
                    float z = i < 2 ? axle : -axle;
                    b.Push().Translate(x, 0.33f, z).Box(0.28f, 0.62f, 0.66f).Pop();
                }
                b.Push().Translate(0f, 0.42f, length * 0.5f).Box(width + 0.04f, 0.22f, 0.12f).Pop();
                b.Push().Translate(0f, 0.42f, -length * 0.5f).Box(width + 0.04f, 0.22f, 0.12f).Pop();
            }

            if (lit)
            {
                b.Paint(GlowPart, HeadLight, HeadLight, 0.5f);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Push().Translate(s * (width * 0.5f - 0.3f), waist - 0.2f, length * 0.5f + 0.01f).Box(0.34f, 0.16f, 0.04f).Pop();
                }
                b.Paint(TailGlowPart, TailLight, TailLight, 0.5f);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Push().Translate(s * (width * 0.5f - 0.22f), waist - 0.2f, -length * 0.5f - 0.01f).Box(0.26f, 0.16f, 0.04f).Pop();
                }
            }

            if (snowCap)
            {
                b.Paint(GroundScatter.SnowPart, TownArt.Snow);
                b.Push().Translate(0f, roof, cabinZ).TaperedBox(width - 0.32f, cabinLength - (van ? 0.32f : 0.72f), 0.1f, width - 0.5f, cabinLength - 1.0f).Pop();
            }
            b.Plain(false);
        }

        /// <summary>
        /// The snow plow: a yellow cab and box body, a grey blade 3.5 m wide angled 30 degrees
        /// across its nose, black wheels, head and tail lights and the two beacons on the cab.
        /// </summary>
        public static void AddPlow(ModelBuilder b)
        {
            b.Paint("PlowYellow", PlowYellow, 0.3f);
            b.Push().Translate(0f, (0.3f + PlowLoad) * 0.5f, -0.9f).Box(PlowWidth, PlowLoad - 0.3f, 4.0f).Pop();   // the body, loaded high with grit
            b.Push().Translate(0f, 1.55f, 1.65f).Box(2.3f, 2.1f, 1.6f).Pop();       // the cab

            b.Paint("Glass", Glass, 0.8f);
            b.Push().Translate(0f, 2.05f, 2.46f).Box(1.9f, 0.7f, 0.04f).Pop();

            b.Paint("Metal", Metal, 0.3f);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -1.05f : 1.05f;
                float z = i < 2 ? 1.6f : -2.0f;
                b.Push().Translate(x, 0.45f, z).Box(0.4f, 0.9f, 0.9f).Pop();
            }

            // The blade: angled across the nose, its low edge on the snow
            b.Paint("Blade", Blade, 0.4f, 0.3f);
            b.Push().Translate(0f, 0.55f, 3.2f).RotateY(30f).Box(3.5f, 1.0f, 0.18f).Pop();

            b.Paint(GlowPart, HeadLight, HeadLight, 0.5f);
            for (int s = -1; s <= 1; s += 2) b.Push().Translate(s * 0.8f, 1.2f, 2.46f).Box(0.3f, 0.2f, 0.04f).Pop();
            b.Paint(TailGlowPart, TailLight, TailLight, 0.5f);
            for (int s = -1; s <= 1; s += 2) b.Push().Translate(s * 0.95f, 0.9f, -2.91f).Box(0.24f, 0.2f, 0.04f).Pop();

            b.Paint(BeaconAPart, Beacon, Beacon, 0.6f);
            b.Push().Translate(-0.75f, 2.72f, 1.65f).Box(0.26f, 0.24f, 0.26f).Pop();
            b.Paint(BeaconBPart, Beacon, Beacon, 0.6f);
            b.Push().Translate(0.75f, 2.72f, 1.65f).Box(0.26f, 0.24f, 0.26f).Pop();
        }
    }
}
