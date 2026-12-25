using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A chunk's share of a ski jump (SkiJumpSite's items) as two merged models in chunk space: "SkiJumpSolids" (the start gate and
    /// its tower, the table with its rails, the metre boards, the flags, the judges' tower, the rope and the gantry of the board,
    /// which cast shadows) and "SkiJumpFlat" (what is dyed on the snow: the marks into the gate, the tracks, the lines on the
    /// hill). The table and its rails come from SkiJumpSite, as their colliders do. The lamps of the board are not in it: they are
    /// two sheets (Screen) with pictures of their own. The light look (Low quality and phones) has fewer braces, flags and sides. No engine.
    /// </summary>
    public static class SkiJumpArt
    {
        public const int MaxTriangles = 9000, LightMaxTriangles = 5200;

        /// <summary>Parts, and so draws, of a chunk's two models together at most.</summary>
        public const int MaxParts = 16;

        /// <summary>From how far off it is drawn (m): the tower and the board are what one steers by, on every device.</summary>
        public const float ShowDistance = 420f, LightShowDistance = 320f;

        public const string SolidsName = "SkiJumpSolids", FlatName = "SkiJumpFlat";

        /// <summary>What is dyed lies this far over the snow, which is drawn in 4 m facets (m).</summary>
        public const float DyeLift = 0.08f;

        /// <summary>The screen stands this far before the middle of its gantry (m).</summary>
        public const float ScreenOut = 0.62f;

        private static readonly ArtColor Red = new ArtColor(0.84f, 0.14f, 0.12f);
        private static readonly ArtColor Blue = new ArtColor(0.08f, 0.30f, 0.70f);
        private static readonly ArtColor White = new ArtColor(0.97f, 0.96f, 0.92f);
        private static readonly ArtColor Gold = new ArtColor(1.00f, 0.76f, 0.16f);
        private static readonly ArtColor Timber = new ArtColor(0.58f, 0.38f, 0.23f);
        private static readonly ArtColor Dark = new ArtColor(0.13f, 0.15f, 0.19f);
        private static readonly ArtColor Steel = new ArtColor(0.66f, 0.70f, 0.75f);
        private static readonly ArtColor Fir = new ArtColor(0.10f, 0.34f, 0.20f);
        private static readonly ArtColor Glass = new ArtColor(0.98f, 0.80f, 0.46f), GlassGlow = new ArtColor(0.42f, 0.27f, 0.10f);
        private static readonly ArtColor Track = new ArtColor(0.34f, 0.50f, 0.72f);
        private static readonly ArtColor Groomed = new ArtColor(0.74f, 0.85f, 0.97f);

        // The five judges' cards
        private static readonly string[] Marks = { "19", "20", "18", "20", "19" };

        /// <summary>Both models of a chunk's items. ground is the drawn snow's height in the chunk's space at a course place.</summary>
        public static void Build(IReadOnlyList<SkiJumpItem> items, double originX, double originZ, Func<double, double, float> ground, bool light,
            out ArtModel solids, out ArtModel flat)
        {
            var job = new Job(originX, originZ, ground, light);
            for (int i = 0; i < items.Count; i++) job.Draw(items[i]);
            solids = job.Solids.Build();
            flat = job.Flat.Build();
        }

        /// <summary>The height of the lowest edge of a board's screen in the chunk's space.</summary>
        public static float ScreenFoot(in SkiJumpItem board, Func<double, double, float> ground)
        {
            float left = ground(board.X - SkiJumpSite.MastAcross, board.Z), right = ground(board.X + SkiJumpSite.MastAcross, board.Z);
            return Math.Max(Math.Max(left, right), ground(board.X, board.Z)) + SkiJumpSite.ScreenClear;
        }

        private sealed class Job
        {
            public readonly ModelBuilder Solids = new ModelBuilder(SolidsName);
            public readonly ModelBuilder Flat = new ModelBuilder(FlatName);

            private readonly double _ox, _oz;
            private readonly Func<double, double, float> _ground;
            private readonly bool _light;
            private static readonly Vec3 Up = new Vec3(0f, 1f, 0f), Toward = new Vec3(0f, 0f, -1f);

            public Job(double ox, double oz, Func<double, double, float> ground, bool light)
            {
                _ox = ox;
                _oz = oz;
                _ground = ground;
                _light = light;
            }

            public void Draw(in SkiJumpItem item)
            {
                switch (item.Kind)
                {
                    case SkiJumpItemKind.Gate: DrawGate(item); break;
                    case SkiJumpItemKind.Tower: DrawTower(item); break;
                    case SkiJumpItemKind.InRun: DrawInRun(item); break;
                    case SkiJumpItemKind.Funnel: DrawFunnel(item); break;
                    case SkiJumpItemKind.Table: DrawTable(item); break;
                    case SkiJumpItemKind.Line: DrawLine(item); break;
                    case SkiJumpItemKind.MetreBoard: DrawMetreBoard(item); break;
                    case SkiJumpItemKind.Flag: DrawFlag(item); break;
                    case SkiJumpItemKind.Judges: DrawJudges(item); break;
                    case SkiJumpItemKind.Rope: DrawRope(item); break;
                    case SkiJumpItemKind.Board: DrawBoard(item); break;
                }
            }

            // ---- Paints ----------------------------------------------------------------------------

            private ModelBuilder PaintRed() => Solids.Paint("JumpRed", Red, 0.25f);
            private ModelBuilder PaintBlue() => Solids.Paint("JumpBlue", Blue, 0.25f);
            private ModelBuilder PaintWhite() => Solids.Paint("JumpWhite", White, 0.15f);
            private ModelBuilder PaintTimber() => Solids.Paint("JumpTimber", Timber, 0.1f).Texture(ArtTexture.Wood);
            private ModelBuilder PaintDark() => Solids.Paint("JumpDark", Dark, 0.3f, 0.2f);
            private ModelBuilder PaintSteel() => Solids.Paint("JumpSteel", Steel, 0.5f, 0.4f);
            private ModelBuilder PaintGold() => Solids.Paint("JumpGold", Gold, 0.2f);
            private ModelBuilder PaintFir() => Solids.Paint("JumpFir", Fir, 0.05f);
            private ModelBuilder PaintGlass() => Solids.Paint("JumpGlass", Glass, GlassGlow, 0.7f);
            private ModelBuilder PaintSnow() => Solids.Paint(PropArt.SnowPart, White, 0.1f);

            private static ModelBuilder Dye(ModelBuilder b, int colour)
            {
                switch (colour)
                {
                    case 0: return b.Paint("JumpDyeBlue", Blue, 0.1f);
                    case 1: return b.Paint("JumpDyeRed", Red, 0.1f);
                    case 2: return b.Paint("JumpDyeGreen", new ArtColor(0.06f, 0.56f, 0.28f), 0.1f);
                    case 3: return b.Paint("JumpTrack", Track, 0.3f);
                    default: return b.Paint("JumpGroomed", Groomed, 0.25f);
                }
            }

            // ---- Helpers ---------------------------------------------------------------------------

            private Vec3 At(double x, double z, float up) => new Vec3((float)(x - _ox), _ground(x, z) + up, (float)(z - _oz));

            private static void Quad(ModelBuilder b, Vec3 p0, Vec3 p1, Vec3 p2, Vec3 p3, Vec3 outward)
            {
                b.Triangle(p0, p1, p2, outward);
                b.Triangle(p0, p2, p3, outward);
            }

            private void Block(float x, float y, float z, float width, float height, float depth)
            {
                Solids.Push().Translate(x, y, z).Box(width, height, depth);
                Solids.Pop();
            }

            private void Beam(Vec3 a, Vec3 b, float radius) => Solids.Tube(a, b, radius, radius, 4, false, false);

            // A strip dyed on the snow down the hill, across metres from the jump's middle, in lengths that follow the snow
            private void Strip(int colour, double x0, double z0, double x1, double z1, double half, float lift)
            {
                Dye(Flat, colour);
                int n = Math.Max(1, (int)Math.Ceiling((z1 - z0) / 4 - 1e-6));
                for (int i = 0; i < n; i++)
                {
                    double a = (double)i / n, c = (double)(i + 1) / n;
                    double xa = x0 + (x1 - x0) * a, xc = x0 + (x1 - x0) * c, za = z0 + (z1 - z0) * a, zc = z0 + (z1 - z0) * c;
                    Quad(Flat, At(xa - half, za, lift), At(xc - half, zc, lift), At(xc + half, zc, lift), At(xa + half, za, lift), Up);
                }
            }

            // Words of the board's own letters on a plane that faces up the hill, their middle at (cx, cy)
            private void Words(string text, float cx, float cy, float z, float cell)
            {
                float x = cx - SkiJumpFont.Width(text) * cell * 0.5f, top = cy + SkiJumpFont.Height * cell * 0.5f;
                for (int i = 0; i < text.Length; i++)
                {
                    int width = SkiJumpFont.Width(text[i]);
                    for (int row = 0; row < SkiJumpFont.Height; row++)
                    {
                        for (int from = 0; from < width; from++)
                        {
                            if (!SkiJumpFont.IsLit(text[i], from, row)) continue;
                            int to = from + 1;
                            while (to < width && SkiJumpFont.IsLit(text[i], to, row)) to++;
                            float l = x + from * cell, r = x + to * cell, high = top - row * cell, low = high - cell;
                            Quad(Solids, new Vec3(l, low, z), new Vec3(r, low, z), new Vec3(r, high, z), new Vec3(l, high, z), Toward);
                            from = to;
                        }
                    }
                    x += (width + SkiJumpFont.Gap) * cell;
                }
            }

            // The pointed pad before a post, striped: SkiJumpSite's shape, as high as it looks solid
            private void Pad(double x, double z)
            {
                const float Half = SkiJumpSite.PadHalf, Reach = SkiJumpSite.PadReach, Back = SkiJumpSite.PadBack, High = SkiJumpSite.PadHigh;
                float y = _ground(x, z), px = (float)(x - _ox), pz = (float)(z - _oz);
                float rise = _ground(x, z - Reach) - y;
                for (int band = 0; band < 3; band++)
                {
                    float y0 = band == 0 ? -0.8f : High * (0.3f + 0.25f * band), y1 = band == 2 ? High : High * (0.55f + 0.25f * band);
                    if (band == 1) PaintWhite();
                    else PaintRed();
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec3 tip = new Vec3(px, y + rise, pz - Reach), foot = new Vec3(px + side * Half, y, pz - 0.2f), tail = new Vec3(px + side * Half, y, pz + Back);
                        Vec3 low = new Vec3(0f, y0, 0f), high = new Vec3(0f, y1, 0f);
                        Quad(Solids, tip + low, foot + low, foot + high, tip + high, new Vec3(side, 0f, -0.35f));
                        Quad(Solids, foot + low, tail + low, tail + high, foot + high, new Vec3(side, 0f, 0f));
                    }
                }
                PaintSnow();
                float lid = y + High;
                Solids.Triangle(new Vec3(px, lid + rise, pz - Reach), new Vec3(px - Half, lid, pz - 0.2f), new Vec3(px + Half, lid, pz - 0.2f), Up);
                Quad(Solids, new Vec3(px - Half, lid, pz - 0.2f), new Vec3(px + Half, lid, pz - 0.2f), new Vec3(px + Half, lid, pz + Back), new Vec3(px - Half, lid, pz + Back), Up);
            }

            // Snow that lies on something level: its foot at y
            private void Cap(float x, float y, float z, float width, float depth, float height)
            {
                PaintSnow();
                Solids.Push().Translate(x, y, z).TaperedBox(width, depth, height, width * 0.94f, depth * 0.62f);
                Solids.Pop();
            }

            // A pennant on a pole: a sheet seen from both sides, swallow-tailed
            private void Pennant(float x, float top, float z, float length, float height, int colour)
            {
                if (colour == 0) PaintRed();
                else if (colour == 1) PaintGold();
                else PaintBlue();
                Vec3 a = new Vec3(x, top, z), b = new Vec3(x, top - height, z);
                Vec3 c = new Vec3(x + length, top - height * 0.16f, z + 0.25f), d = new Vec3(x + length, top - height * 0.98f, z + 0.25f), notch = new Vec3(x + length * 0.72f, top - height * 0.56f, z + 0.18f);
                for (int side = -1; side <= 1; side += 2)
                {
                    var outward = new Vec3(0f, 0f, side);
                    Solids.Triangle(a, notch, b, outward);
                    Solids.Triangle(a, c, notch, outward);
                    Solids.Triangle(b, notch, d, outward);
                }
            }

            // ---- The head of the in-run ---------------------------------------------------------------

            private void DrawGate(in SkiJumpItem item)
            {
                const float Half = (float)SkiJumpSite.GateHalf;
                float cx = (float)(item.X - _ox), cz = (float)(item.Z - _oz);
                float level = _ground(item.X, item.Z), foot = level + SkiJumpSite.GateClear, top = foot + SkiJumpSite.GateBoard;
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = item.X + side * Half;
                    float y = _ground(x, item.Z), px = cx + side * Half;
                    Pad(x, item.Z);
                    PaintTimber();
                    Block(px, 0.5f * (y - 0.8f + top + 0.5f), cz + 0.3f, 0.62f, top + 0.5f - y + 0.8f, 0.62f);
                    Beam(new Vec3(px, foot - 2.2f, cz + 0.3f), new Vec3(px - side * 2.4f, foot + 0.2f, cz + 0.3f), 0.16f);
                    Cap(px, top + 0.5f, cz + 0.3f, 0.9f, 0.9f, 0.35f);
                    PaintSteel();
                    Beam(new Vec3(px, top + 0.4f, cz + 0.3f), new Vec3(px, top + 4.2f, cz + 0.3f), 0.06f);
                    Pennant(px, top + 4.1f, cz + 0.3f, side * 2.2f, 1.3f, side < 0 ? 0 : 1);
                }
                PaintTimber();
                Block(cx, foot - 0.12f, cz + 0.3f, 2f * Half + 0.6f, 0.36f, 0.5f);

                PaintWhite();
                Block(cx, 0.5f * (foot + top), cz + 0.12f, 2f * Half - 1.2f, SkiJumpSite.GateBoard, 0.2f);
                PaintBlue();
                Block(cx, 0.5f * (foot + top), cz, 2f * Half - 1.6f, SkiJumpSite.GateBoard - 0.4f, 0.16f);
                PaintWhite();
                const float Cell = 0.38f;
                Words(SkiJumpWords.Gate, cx, 0.5f * (foot + top), cz - 0.1f, Cell);
                // An arrowhead down the hill either side of the name
                PaintGold();
                for (int side = -1; side <= 1; side += 2)
                {
                    float ax = cx + side * (Half - 1.75f), ay = 0.5f * (foot + top);
                    for (int half = -1; half <= 1; half += 2)
                    {
                        Vec3 tip = new Vec3(ax, ay - 0.85f, cz - 0.1f), end = new Vec3(ax + half * 0.8f, ay + 0.25f, cz - 0.1f), thick = new Vec3(0f, 0.6f, 0f);
                        Quad(Solids, tip, end, end + thick, tip + thick, Toward);
                    }
                }
                Cap(cx, top, cz + 0.1f, 2f * Half - 1f, 0.7f, 0.4f);
            }

            private void DrawTower(in SkiJumpItem item)
            {
                float cx = (float)(item.X - _ox), cz = (float)(item.Z - _oz), y = _ground(item.X, item.Z);
                const float Half = (float)SkiJumpSite.TowerHalf, Floor = SkiJumpSite.TowerFloor, Room = SkiJumpSite.TowerRoom;
                float floor = y + Floor, roof = floor + Room, inward = -item.Side;

                // Four legs that lean together, braced
                PaintTimber();
                const float Narrow = 0.72f;
                for (int i = 0; i < 4; i++)
                {
                    float sx = (i & 1) == 0 ? -1f : 1f, sz = (i & 2) == 0 ? -1f : 1f;
                    double fx = item.X + sx * Half, fz = item.Z + sz * Half;
                    Solids.Tube(At(fx, fz, -0.8f), new Vec3(cx + sx * Half * Narrow, floor, cz + sz * Half * Narrow), 0.3f, 0.24f, 4, false, false);
                }
                int storeys = _light ? 3 : 4;
                for (int s = 0; s < storeys; s++)
                {
                    float a = (float)s / storeys, b = (float)(s + 1) / storeys;
                    float ya = y + 0.6f + (Floor - 0.6f) * a, yb = y + 0.6f + (Floor - 0.6f) * b;
                    float ha = Half * (1f + (Narrow - 1f) * a), hb = Half * (1f + (Narrow - 1f) * b);
                    for (int f = 0; f < 4; f++)
                    {
                        if (_light && f >= 2) break;
                        Vec3 a0 = Corner(f, ha, ya), a1 = Corner(f + 1, ha, ya), b0 = Corner(f, hb, yb), b1 = Corner(f + 1, hb, yb);
                        Beam(a0, b1, 0.1f);
                        Beam(a1, b0, 0.1f);
                        Beam(b0, b1, 0.12f);
                    }
                }

                // Outer and inner uphill, then inner and outer downhill: the first two faces are the ones the in-run sees
                Vec3 Corner(int k, float h, float at)
                {
                    k &= 3;
                    return new Vec3(cx + (k == 1 || k == 2 ? inward : -inward) * h, at, cz + (k < 2 ? -h : h));
                }

                // The room: a platform round it, boards in red and white, windows toward the hill, a snowy roof
                PaintTimber();
                Block(cx, floor, cz, 6.2f, 0.3f, 6.2f);
                Cap(cx, floor + 0.15f, cz, 6.1f, 6.1f, 0.12f);
                PaintWhite();
                for (int f = 0; f < 4; f++)
                {
                    float sx = f == 0 ? -1f : f == 1 ? 1f : 0f, sz = f == 2 ? -1f : f == 3 ? 1f : 0f;
                    bool alongX = f >= 2;
                    Block(cx + sx * 3.05f, floor + 1.15f, cz + sz * 3.05f, alongX ? 6.1f : 0.1f, 0.18f, alongX ? 0.1f : 6.1f);
                    Block(cx + sx * 3.05f, floor + 0.65f, cz + sz * 3.05f, alongX ? 6.1f : 0.08f, 0.14f, alongX ? 0.08f : 6.1f);
                }
                PaintRed();
                Block(cx, floor + 0.7f, cz, 4.4f, 1.4f, 4.4f);
                Block(cx, roof - 0.25f, cz, 4.4f, 0.5f, 4.4f);
                PaintGlass();
                Block(cx, floor + 2.1f, cz, 4.2f, 1.6f, 4.2f);
                PaintWhite();
                for (int i = 0; i < 4; i++) Block(cx + ((i & 1) == 0 ? -2.12f : 2.12f), floor + 2.1f, cz + ((i & 2) == 0 ? -2.12f : 2.12f), 0.24f, 1.6f, 0.24f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Block(cx + s * 0.7f, floor + 2.1f, cz - 2.13f, 0.12f, 1.6f, 0.1f);
                    Block(cx + s * 0.7f, floor + 2.1f, cz + 2.13f, 0.12f, 1.6f, 0.1f);
                }
                PaintTimber();
                Block(cx, roof + 0.1f, cz, 5.6f, 0.24f, 5.6f);
                PaintSnow();
                Solids.Push().Translate(cx, roof + 0.2f, cz).TaperedBox(5.7f, 5.7f, 1.7f, 0.7f, 0.7f);
                Solids.Pop();
                PaintSteel();
                Beam(new Vec3(cx, roof + 1.7f, cz), new Vec3(cx, roof + 6.2f, cz), 0.08f);
                Pennant(cx, roof + 6.1f, cz, 3.2f, 1.9f, 0);

                if (_light) return;
                const int Flights = 4;
                // A stair up the side away from the in-run
                PaintTimber();
                float outX = cx + item.Side * (Half + 0.55f);
                for (int s = 0; s < Flights; s++)
                {
                    float a = y + Floor * s / Flights, b = y + Floor * (s + 1) / Flights, za = (s & 1) == 0 ? -2.2f : 2.2f;
                    Vec3 from = new Vec3(outX, a, cz + za), to = new Vec3(outX, b, cz - za);
                    for (int rail = -1; rail <= 1; rail += 2)
                    {
                        var side = new Vec3(rail * 0.4f, 0f, 0f);
                        Beam(from + side, to + side, 0.09f);
                        Beam(from + side + Up, to + side + Up, 0.05f);
                    }
                    for (int step = 1; step < 9; step++)
                    {
                        Vec3 p = from + (to - from) * (step / 9f);
                        Block(p.X, p.Y, p.Z, 0.8f, 0.07f, 0.3f);
                    }
                    Block(to.X, to.Y, to.Z - Math.Sign(za) * 0.5f, 1.0f, 0.1f, 1.0f);
                }
            }

            private void DrawFunnel(in SkiJumpItem item)
            {
                // Toward the gate, as steep as the row of them runs
                double lean = -item.Side * (22 - SkiJumpSite.RailAcross) / SkiJumpLayout.FunnelLength;
                double half = 0.5 * item.Length;
                Strip(0, item.X - lean * half, item.Z - half, item.X + lean * half, item.Z + half, 0.5, DyeLift);
            }

            private void DrawInRun(in SkiJumpItem item)
            {
                double z0 = item.Z, z1 = item.Z + item.Length, x = item.X;
                Strip(4, x, z0, x, z1, 1.5, DyeLift - 0.02f);
                for (int side = -1; side <= 1; side += 2)
                {
                    double track = x + side * SkiJumpSite.TrackAcross;
                    Strip(3, track, z0, track, z1, SkiJumpSite.TrackHalf, DyeLift + 0.02f);

                    // Lines and twigs down to where the rails begin
                    double rails = item.Place.LipZ - SkiJumpSite.RailLength - 1, edge = x + side * SkiJumpSite.RailAcross;
                    if (z0 >= rails) continue;
                    Strip(0, edge, z0, edge, Math.Min(z1, rails), 0.2, DyeLift);
                    int twigs = _light ? 1 : 2;
                    for (int i = 0; i < twigs; i++) Twig(edge + side * 0.45, z0 + item.Length * (i + 0.5) / twigs, item.Number * 2 + i);
                }
            }

            // A fir's tip stuck in the snow
            private void Twig(double x, double z, int number)
            {
                Vec3 at = At(x, z, -0.1f);
                PaintFir();
                float lean = (number % 3 - 1) * 0.12f;
                Solids.Tube(at, at + new Vec3(lean, 1.05f, 0f), 0.34f, 0.1f, _light ? 4 : 5, false, false);
                Solids.Tube(at + new Vec3(lean * 0.8f, 0.8f, 0f), at + new Vec3(lean * 1.5f, 1.55f, 0f), 0.26f, 0f, _light ? 4 : 5, false, false);
            }

            // ---- The table -------------------------------------------------------------------------------

            private void DrawTable(in SkiJumpItem item)
            {
                SkiJumpPlace place = item.Place;
                Vec3[][] deck = SkiJumpSite.Deck(in place, _ox, _oz, _ground);
                const int Across = SkiJumpSite.DeckAcross;
                int last = deck.Length - 1;

                PaintSnow();
                for (int k = 0; k < last; k++)
                {
                    for (int i = 0; i < Across; i++) Quad(Solids, deck[k][i], deck[k][i + 1], deck[k + 1][i + 1], deck[k + 1][i], Up);
                }

                // The groomed middle and the tracks go on over it to the edge
                for (int k = 0; k < last; k++)
                {
                    DeckStrip(4, deck[k][Across / 2], deck[k + 1][Across / 2], 0f, 1.5f, 0.025f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        DeckStrip(3, deck[k][Across / 2], deck[k + 1][Across / 2], side * (float)SkiJumpSite.TrackAcross, (float)SkiJumpSite.TrackHalf, 0.045f);
                    }
                }

                // Its sides and its front down to the snow: boards, with beams before them
                for (int side = -1; side <= 1; side += 2)
                {
                    int edge = side < 0 ? 0 : Across;
                    PaintTimber();
                    for (int k = 1; k < last; k++)
                    {
                        Vec3 a = deck[k][edge], b = deck[k + 1][edge];
                        a.X += side * 0.42f;
                        b.X += side * 0.42f;
                        Quad(Solids, a, b, Foot(b), Foot(a), new Vec3(side, 0f, 0f));
                        // What the board rests on, between the snow of the deck and the rail
                        Quad(Solids, deck[k][edge], deck[k + 1][edge], b, a, Up);
                    }
                }
                Vec3 left = deck[last][0], right = deck[last][Across];
                left.X -= 0.42f;
                right.X += 0.42f;
                PaintTimber();
                Quad(Solids, left, right, Foot(right), Foot(left), new Vec3(0f, 0f, 1f));
                // The edge itself: a red beam with snow over it, seen from the hill as the end of the world
                PaintRed();
                Block(0.5f * (left.X + right.X), left.Y - 0.22f, left.Z + 0.06f, right.X - left.X, 0.3f, 0.16f);
                PaintDark();
                for (int i = 0; i <= Across; i++)
                {
                    float x = left.X + (right.X - left.X) * i / Across;
                    Vec3 low = Foot(new Vec3(x, 0f, left.Z));
                    Block(x, 0.5f * (low.Y + left.Y - 0.3f), left.Z + 0.1f, 0.26f, left.Y - 0.3f - low.Y, 0.2f);
                }

                for (int side = -1; side <= 1; side += 2) DrawRail(in place, side);
            }

            private Vec3 Foot(Vec3 v) => new Vec3(v.X, _ground(v.X + _ox, v.Z + _oz) - 0.6f, v.Z);

            private void DeckStrip(int colour, Vec3 a, Vec3 b, float x, float half, float lift)
            {
                Dye(Flat, colour);
                Quad(Flat, a + new Vec3(x - half, lift, 0f), b + new Vec3(x - half, lift, 0f), b + new Vec3(x + half, lift, 0f), a + new Vec3(x + half, lift, 0f), Up);
            }

            // A rail: posts, a white board and a red one, along the ridge of what is solid
            private void DrawRail(in SkiJumpPlace place, int side)
            {
                Vec3[][] cuts = SkiJumpSite.RailCuts(in place, side, _ox, _oz, _ground);
                for (int i = 1; i + 1 < cuts.Length; i++)
                {
                    Vec3 a = cuts[i][1], b = cuts[i + 1][1];
                    PaintRed();
                    Plank(a, b, -0.36f, 0f);
                    PaintWhite();
                    Plank(a, b, -0.78f, -0.42f);
                }
                PaintDark();
                for (int i = 1; i < cuts.Length; i++)
                {
                    Vec3 top = cuts[i][1];
                    float foot = top.Y - SkiJumpSite.RailHigh - 0.4f;
                    Block(top.X, 0.5f * (foot + top.Y - 0.05f), top.Z, 0.16f, top.Y - 0.05f - foot, 0.16f);
                }
            }

            private void Plank(Vec3 a, Vec3 b, float low, float high)
            {
                const float Thick = 0.09f;
                Vec3 l = new Vec3(0f, low, 0f), h = new Vec3(0f, high, 0f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var off = new Vec3(s * Thick, 0f, 0f);
                    Quad(Solids, a + l + off, b + l + off, b + h + off, a + h + off, new Vec3(s, 0f, 0f));
                }
                var o = new Vec3(Thick, 0f, 0f);
                Quad(Solids, a + h - o, b + h - o, b + h + o, a + h + o, Up);
            }

            // ---- The hill ----------------------------------------------------------------------------------

            private void DrawLine(in SkiJumpItem item)
            {
                bool k = item.Number == (int)SkiJumpLayout.KPoint;
                int colour = k ? 1 : item.Number > (int)SkiJumpLayout.KPoint && item.Number <= (int)SkiJumpLayout.HillSize ? 2 : 0;
                double deep = k ? 0.75 : 0.3;
                Dye(Flat, colour);
                int n = (int)(SkiJumpSite.LineHalf * 2 / 2);
                for (int i = 0; i < n; i++)
                {
                    double x0 = item.X - SkiJumpSite.LineHalf + 2 * i, x1 = x0 + 2;
                    Quad(Flat, At(x0, item.Z - deep, DyeLift), At(x1, item.Z - deep, DyeLift), At(x1, item.Z + deep, DyeLift), At(x0, item.Z + deep, DyeLift), Up);
                }
                if (!k) return;
                // Short strokes down the hill at both ends of the red line
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = item.X + side * (SkiJumpSite.LineHalf - 0.4);
                    Strip(1, x, item.Z - 5, x, item.Z + 5, 0.4, DyeLift);
                }
            }

            private void DrawMetreBoard(in SkiJumpItem item)
            {
                bool k = item.Number == (int)SkiJumpLayout.KPoint;
                Vec3 at = At(item.X, item.Z, 0f);
                float cell = k ? 0.2f : 0.15f, high = 9f * cell, foot = at.Y + 1.0f;
                string text = item.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
                float wide = (SkiJumpFont.Width(text) + 4) * cell;
                PaintTimber();
                for (int s = -1; s <= 1; s += 2) Block(at.X + s * wide * 0.36f, at.Y + 0.5f * (high + 0.2f), at.Z + 0.12f, 0.14f, high + 2.2f, 0.14f);
                if (k) PaintRed();
                else PaintBlue();
                Block(at.X, foot + 0.5f * high, at.Z, wide, high, 0.12f);
                PaintWhite();
                Words(text, at.X, foot + 0.5f * high, at.Z - 0.09f, cell);
                if (k)
                {
                    PaintRed();
                    Block(at.X, foot + high + 1.05f, at.Z, 1.9f, 1.9f, 0.12f);
                    PaintWhite();
                    Words("K", at.X, foot + high + 1.05f, at.Z - 0.09f, 0.2f);
                }
                Cap(at.X, foot + high + (k ? 2f : 0f), at.Z, k ? 1.9f : wide, 0.3f, 0.16f);
            }

            private void DrawFlag(in SkiJumpItem item)
            {
                if (_light && (item.Number & 1) != 0) return;
                Vec3 at = At(item.X, item.Z, 0f);
                PaintWhite();
                Solids.Tube(at - new Vec3(0f, 0.5f, 0f), at + new Vec3(0f, SkiJumpSite.FlagHigh, 0f), 0.09f, 0.06f, 4, false, true);
                Pennant(at.X, at.Y + SkiJumpSite.FlagHigh - 0.1f, at.Z, 2.5f, 1.5f, (_light ? item.Number / 2 : item.Number) % 3);
            }

            private void DrawJudges(in SkiJumpItem item)
            {
                const float HalfX = (float)SkiJumpSite.JudgesHalfX, HalfZ = (float)SkiJumpSite.JudgesHalfZ, Storey = SkiJumpSite.JudgesStorey;
                float cx = (float)(item.X - _ox), cz = (float)(item.Z - _oz), y = _ground(item.X, item.Z);
                float inward = -item.Side, face = cx + inward * HalfX;

                // A trunk of timber, with a stripe
                float low = _ground(item.X, item.Z + HalfZ) - 1f, floor = y + SkiJumpSite.JudgesFloor;
                PaintTimber();
                Block(cx - inward * 0.3f, 0.5f * (low + floor), cz, 2f * HalfX - 1f, floor - low, 2f * HalfZ - 1.2f);
                PaintRed();
                Block(cx - inward * 0.3f, floor - 1.2f, cz, 2f * HalfX - 0.9f, 0.5f, 2f * HalfZ - 1.1f);

                // Five boxes in a stair down the hill, a judge's window and card in each
                const int Boxes = 5;
                const float Deep = 2f * HalfZ / Boxes, Fall = 0.62f;
                for (int i = 0; i < Boxes; i++)
                {
                    float z = cz - HalfZ + Deep * (i + 0.5f), foot = floor + Fall * (Boxes - 1 - i) - 0.4f, top = foot + Storey;
                    if ((i & 1) == 0) PaintWhite();
                    else PaintBlue();
                    Block(cx, 0.5f * (floor - 0.4f + top), z, 2f * HalfX, top - floor + 0.4f, Deep);
                    PaintGlass();
                    Block(face, foot + 2.2f, z, 0.1f, 1.25f, Deep - 0.5f);
                    if ((i & 1) == 0) PaintBlue();
                    else PaintWhite();
                    Block(face + inward * 0.12f, foot + 1.42f, z, 0.4f, 0.12f, Deep - 0.3f);
                    Cap(cx, top, z, 2f * HalfX + 0.5f, Deep, 0.4f);

                    // The card faces up the hill, where the rider comes from
                    PaintGold();
                    float sx = face + inward * 0.85f;
                    Block(sx, foot + 1.95f, z - 0.3f, 1.35f, 1.1f, 0.08f);
                    PaintDark();
                    Words(Marks[i], sx, foot + 1.95f, z - 0.36f, 0.105f);
                }
                if (_light) return;
                PaintSteel();
                float above = floor + Fall * 4f + Storey;
                Beam(new Vec3(cx, above, cz - HalfZ + 1f), new Vec3(cx, above + 4f, cz - HalfZ + 1f), 0.07f);
                Pennant(cx, above + 3.9f, cz - HalfZ + 1f, 2.6f, 1.5f, 1);
            }

            private void DrawRope(in SkiJumpItem item)
            {
                Vec3 a = At(item.X, item.Z, 0f), b = At(item.X, item.Z + item.Length, 0f);
                PaintTimber();
                Solids.Tube(a - new Vec3(0f, 0.4f, 0f), a + new Vec3(0f, 1.15f, 0f), 0.09f, 0.07f, 4, false, true);
                // The rope hangs, and little flags hang on it
                const float High = 1.0f;
                Vec3 middle = (a + b) * 0.5f;
                PaintWhite();
                Vec3 from = a + Up * High, to = b + Up * High, low = middle + Up * (High - 0.22f);
                Solids.Tube(from, low, 0.03f, 0.03f, 3, false, false);
                Solids.Tube(low, to, 0.03f, 0.03f, 3, false, false);
                if (_light) return;
                for (int i = 1; i < 6; i++)
                {
                    if (i % 3 == 0) PaintGold();
                    else if (i % 3 == 1) PaintRed();
                    else PaintBlue();
                    float t = i / 6f;
                    Vec3 p = t < 0.5f ? from + (low - from) * (t * 2f) : low + (to - low) * (t * 2f - 1f);
                    for (int s = -1; s <= 1; s += 2) Solids.Triangle(p + new Vec3(0f, 0f, -0.22f), p + new Vec3(0f, 0f, 0.22f), p - new Vec3(0f, 0.42f, 0f), new Vec3(s, 0f, 0f));
                }
            }

            // ---- The board -----------------------------------------------------------------------------------

            private void DrawBoard(in SkiJumpItem item)
            {
                float cx = (float)(item.X - _ox), cz = (float)(item.Z - _oz), foot = ScreenFoot(in item, _ground);
                const float Half = (float)SkiJumpSite.MastAcross, Wide = SkiJumpSite.ScreenHalf, High = SkiJumpSite.ScreenHigh;
                float top = foot + High;
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = item.X + side * Half;
                    float y = _ground(x, item.Z), px = cx + side * Half;
                    Pad(x, item.Z);
                    PaintSteel();
                    for (int leg = 0; leg < 2; leg++) Block(px, 0.5f * (y - 0.8f + top + 0.6f), cz + 0.15f + leg * 1.5f, 0.42f, top + 0.6f - y + 0.8f, 0.42f);
                    int bays = _light ? 5 : 8;
                    for (int i = 0; i < bays; i++)
                    {
                        float a = y + (top - y) * i / bays, b = y + (top - y) * (i + 1) / bays;
                        bool turned = (i & 1) != 0;
                        Beam(new Vec3(px, a, cz + (turned ? 1.65f : 0.15f)), new Vec3(px, b, cz + (turned ? 0.15f : 1.65f)), 0.09f);
                    }
                    PaintRed();
                    Block(px, top + 0.75f, cz + 0.9f, 0.9f, 0.3f, 2.2f);
                    Cap(px, top + 0.9f, cz + 0.9f, 1f, 2.3f, 0.3f);
                    PaintSteel();
                    Beam(new Vec3(px, top + 0.8f, cz + 0.9f), new Vec3(px, top + 4.6f, cz + 0.9f), 0.07f);
                    Pennant(px, top + 4.5f, cz + 0.9f, side * 2.6f, 1.5f, side < 0 ? 0 : 2);
                }

                // The two girders the board hangs on
                PaintSteel();
                for (int i = 0; i < 2; i++)
                {
                    float y = i == 0 ? foot + 1.2f : top - 1.2f;
                    Block(cx, y, cz + 0.9f, 2f * Half, 0.4f, 0.4f);
                }

                // The box of the board: dark, in a red frame, snow along the top
                PaintDark();
                Block(cx, 0.5f * (foot + top), cz, 2f * Wide + 0.9f, High + 0.9f, 1.1f);
                PaintRed();
                const float Out = -0.6f;
                Block(cx, top + 0.42f, cz + Out, 2f * Wide + 1.3f, 0.45f, 0.24f);
                Block(cx, foot - 0.42f, cz + Out, 2f * Wide + 1.3f, 0.45f, 0.24f);
                for (int side = -1; side <= 1; side += 2) Block(cx + side * (Wide + 0.42f), 0.5f * (foot + top), cz + Out, 0.45f, High + 0.5f, 0.24f);
                Cap(cx, top + 0.6f, cz - 0.05f, 2f * Wide + 1.4f, 1.4f, 0.5f);

                if (_light) return;
                // A walk under it for whoever mends the lamps
                PaintTimber();
                Block(cx, foot - 0.95f, cz + 0.2f, 2f * Half, 0.14f, 1.3f);
                PaintSteel();
                Beam(new Vec3(cx - Half, foot - 0.1f, cz + 0.95f), new Vec3(cx + Half, foot - 0.1f, cz + 0.95f), 0.04f);
            }
        }
    }
}
