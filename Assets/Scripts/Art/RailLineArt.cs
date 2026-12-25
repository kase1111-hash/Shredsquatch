using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A long rail's model (RailLineSpec, RailLinePlan), the whole line in one go, or a 250 m one in two
    /// halves so that no frame has all of it to do, and in the parent's frame: the look's own art under the riding line, a packed-snow ramp up to its uphill end and an
    /// orange wand either side of the ramp's foot. Each look is drawn to be known from 60 m away by its
    /// outline and its colour: trunks with root plates and boughs, posts and rails, orange slats, a
    /// rope hung with pennants, a blue fin. The art's top is the riding line itself and nothing in the
    /// rider's way stands above it. Engine-free.
    /// </summary>
    public static class RailLineArt
    {
        /// <summary>The most triangles one model has: an ordinary line, or half a 250 m one.</summary>
        public const int MaxTriangles = 4000;

        /// <summary>A line longer than this (m) is drawn in two halves.</summary>
        public const double HalvesFrom = 150;

        // What every look shares
        private const float Footing = 0.6f;         // how far posts go down into the snow
        private const float RampTop = 0.75f;        // the ramp's half width at the top
        private const float RampOverlap = 1.2f;     // the rail starts this far inside the ramp
        private const float WandHeight = 2.6f, WandAcross = 1.6f;
        private const float GateAlong = 1f;

        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor Orange = new ArtColor(1.00f, 0.42f, 0.06f);
        private static readonly ArtColor Bark = new ArtColor(0.33f, 0.21f, 0.13f);
        private static readonly ArtColor CutWood = new ArtColor(0.84f, 0.66f, 0.42f);
        private static readonly ArtColor Needles = new ArtColor(0.10f, 0.29f, 0.17f);
        private static readonly ArtColor FenceWood = new ArtColor(0.50f, 0.34f, 0.20f);
        private static readonly ArtColor PostWood = new ArtColor(0.27f, 0.19f, 0.13f);
        private static readonly ArtColor RopeColor = new ArtColor(0.86f, 0.62f, 0.22f);
        private static readonly ArtColor Red = new ArtColor(0.86f, 0.12f, 0.12f);
        private static readonly ArtColor Blue = new ArtColor(0.10f, 0.34f, 0.80f);
        private static readonly ArtColor IcePale = new ArtColor(0.62f, 0.86f, 0.97f);
        private static readonly ArtColor IceDeep = new ArtColor(0.20f, 0.56f, 0.84f);
        private static readonly ArtColor Steel = new ArtColor(0.46f, 0.50f, 0.56f);
        private static readonly ArtColor DarkSteel = new ArtColor(0.16f, 0.18f, 0.22f);
        private static readonly ArtColor Stone = new ArtColor(0.42f, 0.41f, 0.40f);
        private static readonly ArtColor MineSteel = new ArtColor(0.20f, 0.20f, 0.23f);
        private static readonly ArtColor MineWorn = new ArtColor(0.78f, 0.80f, 0.84f);
        private static readonly ArtColor MineWood = new ArtColor(0.36f, 0.24f, 0.15f);
        private static readonly ArtColor Shingle = new ArtColor(0.30f, 0.17f, 0.13f);

        /// <summary>How many models a line is drawn as.</summary>
        public static int Parts(RailLinePlan plan) => plan.Length > HalvesFrom ? 2 : 1;

        /// <summary>The model of a line, in the frame the spec's Ground and origin are in. The same build every time.</summary>
        public static ArtModel Build(in RailLineSpec spec, RailLinePlan plan) => Build(spec, plan, 0, 1);

        /// <summary>The model of one part of a line cut in so many, the uphill one first: they meet at a knot.</summary>
        public static ArtModel Build(in RailLineSpec spec, RailLinePlan plan, int part, int parts)
        {
            int stretches = plan.Count - 1;
            var line = new Line(spec, plan, stretches * part / parts, stretches * (part + 1) / parts);
            switch (spec.Look)
            {
                case RailLineLook.FallenTrees: Trees(line); break;
                case RailLineLook.SplitRailFence: Fence(line); break;
                case RailLineLook.SnowFence: SnowFence(line); break;
                case RailLineLook.RopeLine: Rope(line); break;
                case RailLineLook.IceFin: Fin(line); break;
                case RailLineLook.SteelCable: Cable(line); break;
                case RailLineLook.Pipe: Pipe(line); break;
                case RailLineLook.Handrail: Handrail(line); break;
                case RailLineLook.RoofRidge: Ridge(line); break;
                case RailLineLook.MineRail: Mine(line); break;
                default: Logs(line); break;
            }
            if (plan.RampKnot > 0 && part == 0) Ramp(line);
            if (spec.Gate && part == 0) Gate(line);
            return line.B.Build();
        }

        #region Looks

        // Spruces end to end: a thick bark trunk each, its root plate at the uphill end, its boughs
        // sticking out either side of the thin end
        private static void Trees(Line l)
        {
            int trees = Math.Max(1, (int)Math.Round(l.Length / 19.0));
            float each = l.Length / trees;
            int sides = l.Light ? 6 : 8;
            var random = new ArtRandom(l.Variant + 101);
            for (int i = 0; i < trees; i++)
            {
                float a = i * each, b = (i + 1) * each;
                float butt = random.Range(0.46f, 0.56f), tip = random.Range(0.20f, 0.26f);
                l.B.Paint("RailLineBark", Bark).Texture(ArtTexture.Bark);
                l.Run(a + 0.15f, b - 0.25f, (p, q, s, t) =>
                {
                    float r0 = butt + (tip - butt) * (s - a) / each, r1 = butt + (tip - butt) * (t - a) / each;
                    l.B.Tube(new Vec3(p.X, p.Y - r0, p.Z), new Vec3(q.X, q.Y - r1, q.Z), r0, r1, sides, false, true);
                });

                // The root plate: a flat disc of earth and roots, no higher than the line
                l.B.Push();
                l.Place(a + 0.25f, 0f, -0.62f);
                l.B.Push().Scale(1.45f, 0.6f, 1f);
                l.B.Paint("RailLineRoots", PostWood).Texture(ArtTexture.Bark).Tube(new Vec3(0f, 0f, -0.22f), new Vec3(0f, 0f, 0.2f), 0.85f, 1f, 9, true, true, 14f);
                l.B.Pop();
                for (int k = 0; k < 6; k++)
                {
                    float side = k < 3 ? -1f : 1f;
                    float up = -0.4f + 0.75f * (k % 3);
                    l.B.Tube(new Vec3(side * 1.05f, up * 0.35f, 0f), new Vec3(side * random.Range(1.7f, 2.1f), up, random.Range(-0.5f, 0.1f)), 0.16f, 0.03f, 4);
                }
                l.B.Pop();
                Cut(l, b - 0.25f, tip);

                // Stubs of broken branches, then the boughs
                float from = a + each * 0.28f;
                for (float s = from; s < a + each * 0.55f; s += 1.7f)
                {
                    float side = random.Next() < 0.5f ? -1f : 1f;
                    l.B.Push();
                    l.Place(s, 0f, -0.4f);
                    l.B.Paint("RailLineBark", Bark).Texture(ArtTexture.Bark).Tube(new Vec3(side * 0.3f, 0f, 0f), new Vec3(side * random.Range(0.75f, 1.05f), 0.1f, 0.35f), 0.08f, 0.03f, 4);
                    l.B.Pop();
                }
                float step = l.Light ? 1.7f : 1.15f;
                for (float s = a + each * 0.55f; s < b - 0.6f; s += step)
                {
                    float reach = 2.1f * (1f - 0.55f * (s - a) / each) * random.Range(0.9f, 1.15f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        l.B.Push();
                        l.Place(s, 0f, -0.42f);
                        l.B.Paint("RailLineNeedles", Needles).Tube(new Vec3(side * 0.12f, -0.05f, 0f),
                            new Vec3(side * reach, random.Range(-0.1f, 0.3f) + 0.25f * reach, 0.9f), 0.45f, 0.04f, 4);
                        l.B.Pop();
                    }
                }
            }
        }

        // A split-rail fence: a square post every 2.7 m or so, a round rail along their tops (the
        // line) and another half way down
        private static void Fence(Line l)
        {
            int sides = l.Light ? 4 : 6;
            l.B.Paint("RailLineFenceRail", FenceWood).Texture(ArtTexture.Wood);
            l.Run(0f, l.Length, (p, q, s, t) =>
            {
                Bar(l, p, q, 0f, 0.12f, sides);
                Bar(l, p, q, -0.45f, 0.1f, sides);
            });
            Posts(l, l.Light ? 4.0f : 2.7f, 0.25f, "RailLineFencePost", PostWood, 0.04f, ArtTexture.Wood);
        }

        // A tall snow fence: dark steel posts and wide orange slats with gaps between, down to the
        // snow, under a steel top rail (the line)
        private static void SnowFence(Line l)
        {
            const float Slat = 0.2f, Pitch = 0.32f;
            l.B.Paint("RailLineTopRail", DarkSteel, 0.4f, 0.3f);
            l.Run(0f, l.Length, (p, q, s, t) => Bar(l, p, q, 0f, 0.06f, 5));
            l.B.Paint("RailLineSlat", Orange, Orange.Scaled(0.12f));
            l.Run(0f, l.Length, (p, q, s, t) =>
            {
                float deep = Math.Max(l.OverSnow(s), l.OverSnow(t));
                int slats = Math.Min(8, Math.Max(3, (int)(deep / Pitch)));
                for (int i = 0; i < slats; i++) Plank(l, p, q, -0.2f - i * Pitch, 0.04f, Slat);
            });
            Posts(l, 4f, 0.13f, "RailLineSteelPost", DarkSteel, 0.05f);
        }

        // A thick rope on orange-topped posts, hung with red, yellow and blue pennants
        private static void Rope(Line l)
        {
            l.B.Paint("RailLineRope", RopeColor);
            l.Run(0f, l.Length, (p, q, s, t) => Bar(l, p, q, 0f, 0.09f, l.Light ? 4 : 6));
            Posts(l, 4f, 0.13f, "RailLineSteelPost", DarkSteel, 0.05f);
            for (float s = 2f; s < l.Length; s += 4f)
            {
                l.B.Push();
                l.Place(Math.Min(s, l.Length - 0.1f), 0f, -0.2f);
                l.B.Paint("RailLineOrange", Orange, Orange.Scaled(0.12f)).Box(0.2f, 0.24f, 0.2f);
                l.B.Pop();
            }

            int n = 0;
            for (float s = 0.7f; s < l.Length - 0.7f; s += l.Light ? 1.6f : 1.05f, n++)
            {
                switch (n % 3)
                {
                    case 0: l.B.Paint("RailLineRed", Red, Red.Scaled(0.1f)); break;
                    case 1: l.B.Paint("RailLineOrange", Orange, Orange.Scaled(0.12f)); break;
                    default: l.B.Paint("RailLineBlue", Blue, Blue.Scaled(0.1f)); break;
                }
                l.B.Push();
                l.Place(s, 0f, -0.1f);
                var a = new Vec3(0f, 0f, -0.24f);
                var b = new Vec3(0f, 0f, 0.24f);
                var c = new Vec3(0f, -0.55f, 0f);
                l.B.Triangle(a, b, c, new Vec3(1f, 0f, 0f));
                l.B.Triangle(a, b, c, new Vec3(-1f, 0f, 0f));
                l.B.Pop();
            }
        }

        // A jagged fin of ice: a narrow riding edge on pale faces over deep blue ones, with shards
        // breaking out along its foot
        private static void Fin(Line l)
        {
            var random = new ArtRandom(l.Variant + 303);
            float step = l.Light ? 2f : 1.25f;
            int stations = Math.Max(2, (int)Math.Ceiling(l.Length / step)) + 1;
            var ring = new Vec3[stations][];
            for (int i = 0; i < stations; i++)
            {
                float s = l.Length * i / (stations - 1);
                float deep = l.OverSnow(s) + 0.35f;
                bool end = i == 0 || i == stations - 1;
                float across = end ? 0.5f : 1f;
                ring[i] = new[]
                {
                    l.At(s, -random.Range(0.75f, 1.25f) * across, -deep),
                    l.At(s, -random.Range(0.2f, 0.5f) * across, -deep * random.Range(0.3f, 0.5f)),
                    l.At(s, -0.09f, 0f),
                    l.At(s, 0.09f, 0f),
                    l.At(s, random.Range(0.2f, 0.5f) * across, -deep * random.Range(0.3f, 0.5f)),
                    l.At(s, random.Range(0.75f, 1.25f) * across, -deep)
                };
            }
            for (int i = 0; i + 1 < stations; i++)
            {
                for (int k = 0; k < 5; k++)
                {
                    bool foot = k == 0 || k == 4;
                    l.B.Paint(foot ? "RailLineIceDeep" : "RailLineIce", foot ? IceDeep : IcePale, (foot ? IceDeep : IcePale).Scaled(0.12f), 0.75f);
                    Vec3 middle = (ring[i][0] + ring[i][5]) * 0.5f;
                    Vec3 outward = k == 2 ? Vec3.Up : (ring[i][k] + ring[i][k + 1]) * 0.5f - middle;
                    l.B.Triangle(ring[i][k], ring[i][k + 1], ring[i + 1][k + 1], outward);
                    l.B.Triangle(ring[i][k], ring[i + 1][k + 1], ring[i + 1][k], outward);
                }
            }
            Close(l, ring[0], -1f);
            Close(l, ring[stations - 1], 1f);

            l.B.Paint("RailLineIceDeep", IceDeep, IceDeep.Scaled(0.12f), 0.75f);
            for (float s = 3f; s < l.Length - 2f; s += l.Light ? 9f : 5f)
            {
                float side = random.Next() < 0.5f ? -1f : 1f;
                float down = -l.OverSnow(s) - 0.3f;
                Vec3 foot = l.At(s, side * random.Range(0.9f, 1.2f), down);
                Vec3 tip = l.At(s + random.Range(-0.4f, 0.6f), side * random.Range(1.4f, 1.9f), down * random.Range(0.1f, 0.35f));
                l.B.Tube(foot, tip, 0.34f, 0.02f, 4);
            }
        }

        // A steel cable on A-frame trestles with yellow heads, an orange marker ball between each two
        private static void Cable(Line l)
        {
            l.B.Paint("RailLineCable", Steel, 0.5f, 0.5f);
            l.Run(0f, l.Length, (p, q, s, t) => Bar(l, p, q, 0f, 0.09f, l.Light ? 4 : 6));
            int frames = Math.Max(2, (int)Math.Round(l.Length / 8f) + 1);
            for (int i = 0; i < frames; i++)
            {
                float s = l.Length * i / (frames - 1);
                float down = -l.OverSnow(s) - Footing;
                Vec3 head = l.At(s, 0f, -0.12f);
                l.B.Paint("RailLineSteelPost", DarkSteel, 0.4f, 0.3f);
                l.B.Tube(l.At(s, -0.75f, down), head, 0.07f, 0.06f, 5);
                l.B.Tube(l.At(s, 0.75f, down), head, 0.07f, 0.06f, 5);
                l.B.Push();
                l.Place(s, 0f, -0.2f);
                l.B.Paint("RailLineOrange", Orange, Orange.Scaled(0.12f)).Soft(PropArt.RoundCrease).Box(0.26f, 0.24f, 0.4f);
                l.B.Pop();
                if (i == 0) continue;
                l.B.Push();
                l.Place(l.Length * (i - 0.5f) / (frames - 1), 0f, -0.24f);
                l.B.Ball(0.2f, 0);
                l.B.Pop();
            }
        }

        // A fat steel pipe with orange bands, on square legs
        private static void Pipe(Line l)
        {
            const float Radius = 0.3f;
            int sides = l.Light ? 8 : 10;
            l.Run(0f, l.Length, (p, q, s, t) =>
            {
                l.B.Paint("RailLinePipe", Steel, 0.55f, 0.4f);
                Bar(l, p, q, 0f, Radius, sides);
            });
            float gap = l.Length / Math.Max(1, (int)Math.Round(l.Length / 12f));
            for (float s = 0f; s < l.Length + 0.1f; s += gap)
            {
                float a = Math.Max(0f, Math.Min(l.Length - 0.7f, s - 0.35f));
                l.B.Paint("RailLineOrange", Orange, Orange.Scaled(0.12f), 0.4f);
                l.Run(a, a + 0.7f, (p, q, u, v) => Bar(l, p, q, 0.004f, Radius + 0.004f, sides));
            }
            Posts(l, 6f, 0.24f, "RailLineSteelPost", DarkSteel, 0.3f);
        }

        // A handrail: a bright top bar, a second one under it, and a dark post every 2 m
        private static void Handrail(Line l)
        {
            l.B.Paint("RailLineHandBar", new ArtColor(0.80f, 0.62f, 0.26f), 0.6f, 0.5f);
            l.Run(0f, l.Length, (p, q, s, t) =>
            {
                Bar(l, p, q, 0f, 0.06f, l.Light ? 5 : 6);
                Bar(l, p, q, -0.45f, 0.035f, 4);
            });
            Posts(l, l.Light ? 3f : 2f, 0.08f, "RailLineSteelPost", DarkSteel, 0.05f);
        }

        // The ridge of a long low roof: a red ridge cap on two dark slopes, snow along their eaves
        private static void Ridge(Line l)
        {
            const float Cap = 0.2f, Eave = 1.7f, Drop = 0.62f;
            l.Run(0f, l.Length, (p, q, s, t) =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var outward = new Vec3(l.RightAt(s).X * side, 1.5f, l.RightAt(s).Z * side);
                    l.B.Paint("RailLineRidgeCap", Red, 0.4f);
                    Strip(l, s, t, 0f, 0f, side * Cap, -0.05f, outward);
                    l.B.Paint("RailLineShingle", Shingle).Texture(ArtTexture.Shingle);
                    Strip(l, s, t, side * Cap, -0.05f, side * Eave, -Drop, outward);
                    Strip(l, s, t, side * Eave, -Drop, side * Eave, -Drop - 0.22f, new Vec3(outward.X, 0f, outward.Z));
                    l.B.Paint(GroundScatter.SnowPart, Snow);
                    Strip(l, s, t, side * Eave * 0.62f, -0.33f, side * (Eave + 0.05f), -Drop + 0.06f, outward);
                }
            });
            l.B.Paint("RailLineShingle", Shingle).Texture(ArtTexture.Shingle);
            for (int end = 0; end < 2; end++)
            {
                float s = end * l.Length;
                Vec3 forward = l.ForwardAt(s) * (end == 0 ? -1f : 1f);
                l.B.Triangle(l.At(s, 0f, 0f), l.At(s, -Eave, -Drop), l.At(s, Eave, -Drop), forward);
            }
        }

        // A mine's rail: a dark steel head worn bright on top, on a heavy timber beam on short posts
        private static void Mine(Line l)
        {
            l.B.Paint("RailLineMineSteel", MineSteel, 0.55f, 0.3f);
            l.Run(0f, l.Length, (p, q, s, t) =>
            {
                Plank(l, p, q, -0.035f, 0.075f, 0.07f);
                if (!l.Light) Plank(l, p, q, -0.125f, 0.15f, 0.03f);
            });
            l.B.Paint("RailLineMineWorn", MineWorn, new ArtColor(0.30f, 0.24f, 0.17f), 0.7f, 0.3f);
            l.Run(0f, l.Length, (p, q, s, t) => Strip(l, s, t, -0.03f, 0.012f, 0.03f, 0.012f, Vec3.Up));
            l.B.Paint("RailLineMineBeam", MineWood).Texture(ArtTexture.Wood);
            l.Run(0f, l.Length, (p, q, s, t) => Plank(l, p, q, l.Light ? -0.19f : -0.24f, 0.24f, l.Light ? 0.24f : 0.2f));
            Posts(l, l.Light ? 8f : 2.7f, 0.2f, "RailLineMineBeam", MineWood, 0.3f, ArtTexture.Wood);
        }

        // Stout logs end to end, each joint laid on a boulder that bulges out either side of it
        private static void Logs(Line l)
        {
            int logs = Math.Max(1, (int)Math.Round(l.Length / 11.0));
            float each = l.Length / logs;
            int sides = l.Light ? 6 : 8;
            var random = new ArtRandom(l.Variant + 909);
            for (int i = 0; i < logs; i++)
            {
                float a = i * each, b = (i + 1) * each;
                float r = random.Range(0.36f, 0.44f);
                l.B.Paint("RailLineBark", Bark).Texture(ArtTexture.Bark);
                l.Run(a + 0.08f, b - 0.08f, (p, q, s, t) => Bar(l, p, q, 0f, r, sides));
                Cut(l, a + 0.08f, r, -1f);
                Cut(l, b - 0.08f, r);
            }
            for (int i = 0; i <= logs; i++)
            {
                float s = Math.Min(l.Length - 0.2f, Math.Max(0.2f, i * each));
                float deep = l.OverSnow(s) + 0.5f, high = Math.Max(0.8f, (deep - 0.2f) * 0.5f + 0.2f);
                l.B.Push();
                l.Place(s, random.Range(-0.15f, 0.15f), -0.16f - high);
                l.B.RotateY(random.Range(0f, 360f)).Scale(random.Range(1.5f, 1.9f), high, random.Range(1.3f, 1.7f));
                l.B.Paint("RailLineBoulder", Stone).Texture(ArtTexture.Rock).Ball(1f, 1, 0.09f, l.Variant + i);
                l.B.Pop();
            }
        }

        #endregion

        #region Pieces

        // The ride-on ramp: packed snow under the line from its foot to where the rail begins, and
        // an orange wand with a pennant either side of the foot, tall enough to be seen from far up the slope
        private static void Ramp(Line l)
        {
            int steps = l.Plan.RampKnot * (l.Light ? 2 : 4);
            float end = l.RampEnd;
            l.B.Paint(GroundScatter.SnowPart, Snow);
            for (int i = 0; i < steps; i++)
            {
                float s = end * i / steps, t = end * (i + 1) / steps;
                float ds = l.WholeOverSnow(s) + 0.25f, dt = l.WholeOverSnow(t) + 0.25f;
                Vec3 a0 = l.WholeAt(s, -RampTop, 0f), a1 = l.WholeAt(s, RampTop, 0f), b0 = l.WholeAt(t, -RampTop, 0f), b1 = l.WholeAt(t, RampTop, 0f);
                Vec3 c0 = l.WholeAt(s, -RampTop - ds * 1.3f, -ds), c1 = l.WholeAt(s, RampTop + ds * 1.3f, -ds);
                Vec3 d0 = l.WholeAt(t, -RampTop - dt * 1.3f, -dt), d1 = l.WholeAt(t, RampTop + dt * 1.3f, -dt);
                Flat(l, a0, a1, b1, b0, Vec3.Up);
                Vec3 right = a1 - a0;
                Flat(l, a0, b0, d0, c0, new Vec3(-right.X, right.Length, -right.Z));
                Flat(l, a1, b1, d1, c1, new Vec3(right.X, right.Length, right.Z));
                if (i == steps - 1) Flat(l, b0, b1, d1, d0, l.WholeForwardAt(t));
            }

            // A mine's two rails lie too near each other for a wand between them, and its portal is mark enough
            if (l.Look == RailLineLook.MineRail) return;

            for (int side = -1; side <= 1; side += 2)
            {
                float deep = l.WholeOverSnow(0.4f);
                Vec3 foot = l.WholeAt(0.4f, side * WandAcross, -deep - 0.3f), top = l.WholeAt(0.4f, side * WandAcross, WandHeight - deep);
                l.B.Paint("RailLineOrange", Orange, Orange.Scaled(0.12f)).Tube(foot, top, 0.06f, 0.05f, 5);

                // A pennant streaming outward, seen from up the slope and from below
                Vec3 across = (top - l.WholeAt(0.4f, 0f, WandHeight - deep)).Normalized();
                Vec3 low = top + new Vec3(0f, -0.62f, 0f), tip = top + across * 0.95f + new Vec3(0f, -0.31f, 0f), f = l.WholeForwardAt(0f);
                l.B.Triangle(top, low, tip, f);
                l.B.Triangle(top, low, tip, f * -1f);
            }
        }

        // The sign over the ramp's foot (RailGateArt)
        private static void Gate(Line l)
        {
            Vec3 on = l.WholeAt(GateAlong, 0f, 0f), f = l.WholeForwardAt(GateAlong);
            float snow = on.Y - l.WholeOverSnow(GateAlong);
            l.B.Push().Translate(on.X, snow, on.Z).RotateY((float)(Math.Atan2(f.X, f.Z) * 180.0 / Math.PI));
            RailGateArt.Add(l.B, (x, z) =>
            {
                Vec3 at = l.WholeAt(GateAlong + z, x, 0f);
                return l.SnowAt(at.X, at.Z, snow) - snow;
            }, l.Light);
            l.B.Pop();
        }

        // Upright square posts under the line, one at each end and about spacing apart between, their
        // tops under it by down
        private static void Posts(Line l, float spacing, float width, string part, ArtColor color, float down, ArtTexture texture = ArtTexture.None)
        {
            int count = Math.Max(1, (int)Math.Round(l.Length / spacing));
            l.B.Paint(part, color).Texture(texture);
            for (int i = 0; i <= count; i++)
            {
                float s = Math.Min(l.Length - width, Math.Max(width, l.Length * i / count));
                float height = l.OverSnow(s) + Footing - down;
                if (height < 0.05f) continue;
                Vec3 top = l.At(s, 0f, -down);
                Vec3 forward = l.ForwardAt(s);
                l.B.Push().Translate(top.X, top.Y - height * 0.5f, top.Z).RotateY((float)(Math.Atan2(forward.X, forward.Z) * 180.0 / Math.PI))
                    .Box(width, height, width).Pop();
            }
        }

        // A round bar whose top runs up over the stretch p to q
        private static void Bar(Line l, Vec3 p, Vec3 q, float up, float radius, int sides)
        {
            // A tube on a slope tops out a little over its middle plus its radius
            Vec3 d = q - p;
            float flat = (float)Math.Sqrt(d.X * d.X + d.Z * d.Z);
            float lift = flat > 1e-4f ? radius * d.Length / flat : radius;
            var o = new Vec3(0f, up - lift, 0f);
            l.B.Tube(p + o, q + o, radius, radius, sides);
        }

        // A board on edge along the stretch p to q, its middle up over it
        private static void Plank(Line l, Vec3 p, Vec3 q, float up, float thick, float high)
        {
            Vec3 d = q - p, m = (p + q) * 0.5f;
            float flat = (float)Math.Sqrt(d.X * d.X + d.Z * d.Z);
            l.B.Push().Translate(m.X, m.Y + up, m.Z).RotateY((float)(Math.Atan2(d.X, d.Z) * 180.0 / Math.PI))
                .RotateX((float)(Math.Atan2(-d.Y, flat) * 180.0 / Math.PI)).Box(thick, high, d.Length).Pop();
        }

        // The pale sawn face of a log's end at s
        private static void Cut(Line l, float s, float radius, float facing = 1f)
        {
            Vec3 c = l.At(s, 0f, -radius), f = l.ForwardAt(s) * (0.03f * facing);
            l.B.Paint("RailLineCutWood", CutWood).Tube(c, c + f, radius * 0.92f, radius * 0.92f, 7, false, true);
        }

        private static void Strip(Line l, float s, float t, float x0, float y0, float x1, float y1, Vec3 outward)
        {
            Flat(l, l.At(s, x0, y0), l.At(s, x1, y1), l.At(t, x1, y1), l.At(t, x0, y0), outward);
        }

        private static void Flat(Line l, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            l.B.Triangle(a, b, c, outward);
            l.B.Triangle(a, c, d, outward);
        }

        // The end face of the ice fin
        private static void Close(Line l, Vec3[] ring, float facing)
        {
            l.B.Paint("RailLineIce", IcePale, IcePale.Scaled(0.12f), 0.75f);
            Vec3 across = ring[5] - ring[0];
            var forward = new Vec3(-across.Z * facing, 0f, across.X * facing);
            for (int k = 1; k + 1 < ring.Length; k++) l.B.Triangle(ring[0], ring[k], ring[k + 1], forward);
        }

        #endregion

        /// <summary>
        /// The line as the looks draw it: metres along the part past the ramp (0 at the rail's first
        /// post, Length at its end), sideways and up from the riding line, in the parent's frame.
        /// </summary>
        private sealed class Line
        {
            public readonly ModelBuilder B;
            public readonly RailLinePlan Plan;
            public readonly bool Light;
            public readonly RailLineLook Look;
            public readonly int Variant;
            /// <summary>Metres along in plan from the ramp's foot to its top, and of the rail past Start.</summary>
            public readonly float RampEnd, Length;

            private readonly float _start;
            private readonly Vec3[] _knots;
            private readonly float[] _along;
            private readonly RailLineSpec _spec;

            // The knots from first to last are this part's
            private readonly int _first;

            public Line(in RailLineSpec spec, RailLinePlan plan, int first, int last)
            {
                _spec = spec;
                Plan = plan;
                Light = spec.Light;
                Look = spec.Look;
                Variant = spec.Variant + first;
                _first = first;
                B = new ModelBuilder("RailLine" + spec.Look);
                int count = last - first + 1;
                _knots = new Vec3[count];
                _along = new float[count];
                for (int i = 0; i < count; i++)
                {
                    int k = first + i;
                    _knots[i] = new Vec3((float)(plan.X[k] - spec.OriginX), (float)plan.Y[k], (float)(plan.Z[k] - spec.OriginZ));
                    if (i == 0) continue;
                    Vec3 d = _knots[i] - _knots[i - 1];
                    _along[i] = _along[i - 1] + (float)Math.Sqrt(d.X * d.X + d.Z * d.Z);
                }
                RampEnd = first == 0 ? _along[plan.RampKnot] : 0f;
                _start = Math.Max(0f, RampEnd - RampOverlap);
                Length = _along[count - 1] - _start;
            }

            /// <summary>Calls draw for each straight stretch of the rail from s to t: its two ends, and where they are.</summary>
            public void Run(float s, float t, Action<Vec3, Vec3, float, float> draw)
            {
                float a = s;
                while (a < t - 1e-3f)
                {
                    int i = Stretch(a + _start + 1e-3f);
                    float b = Math.Min(t, _along[i + 1] - _start);
                    if (b <= a + 1e-3f) b = t;
                    draw(At(a, 0f, 0f), At(b, 0f, 0f), a, b);
                    a = b;
                }
            }

            /// <summary>The point x to the right of the line and y over it at s.</summary>
            public Vec3 At(float s, float x, float y) => WholeAt(s + _start, x, y);

            /// <summary>How far the line is over the snow at s (m).</summary>
            public float OverSnow(float s) => WholeOverSnow(s + _start);

            /// <summary>The line's heading at s, level.</summary>
            public Vec3 ForwardAt(float s) => WholeForwardAt(s + _start);

            /// <summary>The right of the line at s, level.</summary>
            public Vec3 RightAt(float s)
            {
                Vec3 f = ForwardAt(s);
                return new Vec3(f.Z, 0f, -f.X);
            }

            /// <summary>Moves the builder's frame to x right of the line and y over it at s, turned along it and tilted with it.</summary>
            public void Place(float s, float x, float y)
            {
                int i = Stretch(s + _start);
                Vec3 d = _knots[i + 1] - _knots[i], p = At(s, x, y);
                double flat = Math.Sqrt(d.X * d.X + d.Z * d.Z);
                B.Translate(p.X, p.Y, p.Z).RotateY((float)(Math.Atan2(d.X, d.Z) * 180.0 / Math.PI))
                    .RotateX((float)(Math.Atan2(-d.Y, flat) * 180.0 / Math.PI));
            }

            // The same, measured from the ramp's foot

            public Vec3 WholeAt(float along, float x, float y)
            {
                int i = Stretch(along);
                float t = (along - _along[i]) / Math.Max(1e-4f, _along[i + 1] - _along[i]);
                Vec3 p = _knots[i] + (_knots[i + 1] - _knots[i]) * t, f = WholeForwardAt(along);
                return new Vec3(p.X + f.Z * x, p.Y + y, p.Z - f.X * x);
            }

            public Vec3 WholeForwardAt(float along)
            {
                int i = Stretch(along);
                Vec3 d = _knots[i + 1] - _knots[i];
                return new Vec3(d.X, 0f, d.Z).Normalized();
            }

            public float WholeOverSnow(float along)
            {
                Vec3 p = WholeAt(along, 0f, 0f);
                if (_spec.Ground != null) return Math.Max(0f, p.Y - (float)_spec.Ground(p.X + _spec.OriginX, p.Z + _spec.OriginZ));

                int i = Stretch(along);
                return Math.Max(0f, (float)(Plan.Y[_first + i] - Plan.Snow[_first + i]));
            }

            /// <summary>The snow's height at a place of the parent's frame, or otherwise where the spec knows none.</summary>
            public float SnowAt(float x, float z, float otherwise)
            {
                return _spec.Ground != null ? (float)_spec.Ground(x + _spec.OriginX, z + _spec.OriginZ) : otherwise;
            }

            private int Stretch(float along)
            {
                int i = 0;
                while (i < _along.Length - 2 && along >= _along[i + 1]) i++;
                return i;
            }
        }
    }
}
