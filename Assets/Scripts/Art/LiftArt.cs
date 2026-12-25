using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The lifts' models: towers stretched to their seat height, the sagging cables between them,
    /// the terminals, the gondola cabin and a light chair for phones. A tower is four surfaces
    /// (concrete, paint, steel, beacon), so a tower piece merged with its cables draws in four
    /// calls. The beacon and the terminal lamps are their own parts ("beacon", "lamp") so the lift
    /// director can swap in materials it lights at dusk. Nothing here is cross-shaped: the beacon
    /// is a ball.
    /// </summary>
    public static class LiftArt
    {
        /// <summary>The part the director lights at dusk on towers and terminals (blinking).</summary>
        public const string BeaconPart = "beacon";

        /// <summary>The terminals' lamps (steady from dusk).</summary>
        public const string LampPart = "lamp";

        /// <summary>The beacon ball's radius, and how far its top stands above the tower's seat.</summary>
        public const float BeaconRadius = 0.18f, BeaconTop = 0.63f;

        private static readonly ArtColor Concrete = new ArtColor(0.62f, 0.62f, 0.60f);
        private static readonly ArtColor TowerPaint = new ArtColor(0.24f, 0.33f, 0.36f);
        private static readonly ArtColor DarkSteel = new ArtColor(0.20f, 0.23f, 0.27f);
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor Beacon = new ArtColor(1.00f, 0.42f, 0.10f);
        private static readonly ArtColor Lamp = new ArtColor(1.00f, 0.86f, 0.62f);
        private static readonly ArtColor HutWood = new ArtColor(0.45f, 0.30f, 0.20f);
        private static readonly ArtColor Glass = new ArtColor(0.16f, 0.22f, 0.30f);

        // The four paints a line's terminals, cabins and chairs may wear (Look 0 to 3)
        private static readonly ArtColor[] Looks =
        {
            new ArtColor(0.78f, 0.20f, 0.14f),
            new ArtColor(0.16f, 0.36f, 0.70f),
            new ArtColor(0.18f, 0.52f, 0.34f),
            new ArtColor(0.92f, 0.66f, 0.14f)
        };

        /// <summary>The paint of look (0 to 3, wrapped).</summary>
        public static ArtColor LookColor(int look)
        {
            return Looks[((look % Looks.Length) + Looks.Length) % Looks.Length];
        }

        /// <summary>
        /// A lift tower into b, standing on y 0: a concrete footing, a tapered mast with rungs, a
        /// cross-arm and the wheels that carry the two cables at x = +-halfGauge, their tops at
        /// y = seat (the cable's height). Gondolas get a fatter mast and a 7 m arm. A beacon ball
        /// sits on the arm. The mast and rungs stretch with seat; the rest keeps its size.
        /// </summary>
        public static void AddTower(ModelBuilder b, float seat, float halfGauge, bool gondola)
        {
            float top = seat + 0.16f;       // the mast's top and the arm's centre
            float mastBase = gondola ? 0.4f : 0.3f;
            float mastTop = gondola ? 0.26f : 0.19f;
            float arm = gondola ? 7f : 5.6f;
            float footing = gondola ? 1.6f : 1.3f;

            b.Paint("concrete", Concrete).Texture(ArtTexture.Asphalt).TaperedBox(footing, footing, 0.5f, footing - 0.3f, footing - 0.3f);
            b.Paint("paint", TowerPaint, 0.4f, 0.3f)
                .Tube(new Vec3(0f, 0.5f, 0f), new Vec3(0f, top, 0f), mastBase, mastTop, 8, false, true);
            b.Push().Translate(0f, top, 0f).Box(arm, 0.26f, 0.3f).Pop();

            // Rungs up one side, every 0.6 m from 2.4 m to a metre under the arm
            b.Paint("steel", DarkSteel, 0.4f, 0.3f);
            int rungs = Math.Max(0, (int)MathF.Floor((top - 1f - 2.4f) / 0.6f + 1e-3f) + 1);
            for (int i = 0; i < rungs; i++)
            {
                b.Push().Translate(0f, 2.4f + i * 0.6f, -mastBase).Box(0.4f, 0.04f, 0.04f).Pop();
            }

            // The sheave trains: a carrier beam and three wheels under each cable
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * halfGauge;
                b.Push().Translate(x, seat - 0.12f, 0f).Box(0.12f, 0.3f, 1.5f).Pop();
                for (int w = -1; w <= 1; w++)
                {
                    b.Tube(new Vec3(x - 0.05f, seat - 0.24f, w * 0.55f), new Vec3(x + 0.05f, seat - 0.24f, w * 0.55f), 0.24f, 0.24f, 8);
                }
            }

            b.Paint(BeaconPart, Beacon, 0.6f).Soft(PropArt.RoundCrease).Push().Translate(0f, seat + BeaconTop - BeaconRadius, 0f).Ball(BeaconRadius, 1).Pop();
        }

        /// <summary>
        /// A cable into b at x: a steel tube of the given sides and radius along the parabola from
        /// (yA, zA) to (yB, zB) sagging sag metres at the middle, in segments straight pieces.
        /// </summary>
        public static void AddCable(ModelBuilder b, float x, float yA, float zA, float yB, float zB, float sag,
            int segments, int sides, float radius)
        {
            if (segments < 1) segments = 1;
            if (Math.Abs(zB - zA) < 1e-4f) return;

            b.Paint("steel", DarkSteel, 0.4f, 0.3f);
            Vec3 previous = new Vec3(x, yA, zA);
            for (int k = 1; k <= segments; k++)
            {
                float t = (float)k / segments;
                var next = new Vec3(x, yA + (yB - yA) * t - 4f * sag * t * (1f - t), zA + (zB - zA) * t);
                b.Tube(previous, next, radius, radius, sides, false, false);
                previous = next;
            }
        }

        /// <summary>The straight pieces a cable of this span is drawn in: one every 5 m, at least 8.</summary>
        public static int CableSegments(float span)
        {
            return Math.Max(8, (int)MathF.Round(Math.Abs(span) / 5f));
        }

        /// <summary>
        /// A terminal leg's radius at its foot, and how far under y 0 it starts: the snow at the downhill
        /// legs lies up to 0.4 m under the terminal's middle.
        /// </summary>
        public const float LegRadius = 0.16f, LegSink = 0.6f;

        /// <summary>A terminal's four legs stand at x = +-LegX and z = +-LegZ, drawn and solid alike (LiftDirector), and riders pass between them.</summary>
        public static float LegX(LiftKind kind) => (float)(kind == LiftKind.Gondola ? LiftLayout.GondolaGauge : LiftLayout.ChairGauge) - 0.4f;

        /// <summary>The legs' distance from the terminal's middle along the hill.</summary>
        public static float LegZ(LiftKind kind) => TerminalDepth(kind) * 0.5f - 0.4f;

        /// <summary>The wheel housing's size along the hill, and its height.</summary>
        public static float TerminalDepth(LiftKind kind) => kind == LiftKind.Gondola ? 4.4f : 3.6f;
        public static float TerminalHousing(LiftKind kind) => kind == LiftKind.Gondola ? 1.6f : 1.2f;

        /// <summary>
        /// A terminal standing on y 0, its bull wheel at y = seat between the cables (x = +-gauge):
        /// a wheel housing on four slim legs with room to ride between them, an operator hut beside it
        /// (-x), two lamps on the housing's uphill face (-z) and a beacon on its roof. Gondola terminals
        /// are wider and taller.
        /// </summary>
        public static ArtModel Terminal(LiftKind kind, float seat, int look)
        {
            bool gondola = kind == LiftKind.Gondola;
            float gauge = gondola ? (float)LiftLayout.GondolaGauge : (float)LiftLayout.ChairGauge;
            float width = 2f * gauge + 1.4f;
            float depth = TerminalDepth(kind);
            float housing = TerminalHousing(kind);
            var b = new ModelBuilder(gondola ? "GondolaTerminal" : "ChairTerminal");

            // Legs, from under the snow to under the housing
            b.Paint("steel", DarkSteel, 0.4f, 0.3f);
            float legTop = seat - housing * 0.5f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    float lx = sx * LegX(kind), lz = sz * LegZ(kind);
                    b.Tube(new Vec3(lx, -LegSink, lz), new Vec3(lx, legTop, lz), LegRadius, 0.12f, 6, false, true);
                }
            }

            // The bull wheel under the housing, flat, carrying both cables round
            b.Tube(new Vec3(0f, seat - 0.35f, 0f), new Vec3(0f, seat - 0.15f, 0f), gauge, gauge, 16);

            // The housing, in the line's paint, with snow on its roof
            b.Paint("paint", LookColor(look), 0.35f);
            b.Push().Translate(0f, seat + housing * 0.5f - 0.1f, 0f).Box(width, housing, depth).Pop();
            b.Paint("snow", Snow);
            b.Push().Translate(0f, seat + housing - 0.05f, 0f).Box(width - 0.2f, 0.1f, depth - 0.2f).Pop();

            // The operator's hut beside it, clear of the cables
            float hutX = -(gauge + 2.6f);
            b.Paint("hut", HutWood, 0.2f).Texture(ArtTexture.Wood);
            b.Push().Translate(hutX, 1.3f, 0f).Box(2.8f, 2.6f, 3f).Pop();
            b.Paint("snow", Snow);
            b.Push().Translate(hutX, 2.66f, 0f).Box(3.1f, 0.12f, 3.3f).Pop();
            b.Paint("steel", DarkSteel, 0.4f, 0.3f);
            b.Push().Translate(hutX, 1.5f, -1.51f).Box(1.6f, 0.9f, 0.04f).Pop();

            // Lamps on the housing's uphill face, and the beacon on its roof
            b.Paint(LampPart, Lamp, 0.5f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                b.Push().Translate(sx * (width * 0.5f - 0.3f), seat + housing - 0.3f, -depth * 0.5f - 0.1f).Box(0.3f, 0.2f, 0.2f).Pop();
            }
            b.Paint(BeaconPart, Beacon, 0.6f).Soft(PropArt.RoundCrease).Push().Translate(0f, seat + housing + BeaconRadius, 0f).Ball(BeaconRadius, 1).Pop();
            return b.Build();
        }

        /// <summary>A cabin's roof under its grip (m), and its size across and along: what is ridden (LiftDirector).</summary>
        public const float CabinRoof = -1.55f, CabinRoofWidth = 1.6f, CabinRoofLength = 1.8f;

        /// <summary>A gondola cabin hung from y 0 (the grip) to -3.45, its doors and windows facing +-z.</summary>
        public static ArtModel Cabin(int look)
        {
            var b = new ModelBuilder("GondolaCabin");

            b.Paint("steel", DarkSteel, 0.4f, 0.3f);
            b.Push().Translate(0f, -0.05f, 0f).Box(0.2f, 0.2f, 0.5f).Pop();
            b.Tube(new Vec3(0f, -0.1f, 0f), new Vec3(0f, -1.55f, 0f), 0.05f, 0.05f, 6, false, false);
            b.Push().Translate(0f, -1.6f, 0f).Box(1.2f, 0.1f, 1.2f).Pop();

            b.Paint("cabin", LookColor(look), 0.45f);
            b.Push().Translate(0f, -2.55f, 0f).Box(1.6f, 1.8f, 1.8f).Pop();

            b.Paint("window", Glass, 0.8f);
            b.Push().Translate(0f, -2.3f, 0f).Box(1.4f, 0.8f, 1.84f).Pop();
            b.Push().Translate(0f, -2.3f, 0f).Box(1.64f, 0.8f, 1.5f).Pop();
            return b.Build();
        }

        /// <summary>The chair in one part (the seat's red), hung from its grip at y 2 like ArtKind.ChairliftChair, for phones.</summary>
        public static ArtModel ChairLite()
        {
            var b = new ModelBuilder("ChairLite");
            b.Paint("seat", Looks[0], 0.3f);
            b.Push().Translate(0f, 2f, 0f).Box(0.12f, 0.16f, 0.3f).Pop();
            b.Tube(new Vec3(0f, 2f, 0f), new Vec3(0f, 0.75f, -0.22f), 0.04f, 0.04f, 4, false, false);
            b.Push().Translate(0f, 0.75f, -0.22f).Box(1.5f, 0.05f, 0.05f).Pop();
            b.Push().Translate(0f, 0f, 0.02f).Box(1.44f, 0.08f, 0.5f).Pop();
            b.Push().Translate(0f, 0.36f, -0.24f).RotateX(-8f).Box(1.44f, 0.5f, 0.06f).Pop();
            return b.Build();
        }
    }
}
