using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A trick park chunk's look (TrickParkLayout's items) as two merged models in chunk space:
    /// "TrickParkSolids" (the arch, the gates, the kickers, the boxes and rails, the wallrides and the
    /// spine, the snow cat, the stumps, the fences, lamps and flags, which cast shadows) and "TrickParkFlat" (what is painted on
    /// the snow and the decks: lip stripes, lime takeoff bands and the dyed lines of the landings, which
    /// do not). One renderer to each part, so a whole chunk is at most sixteen draws. Everything ridden
    /// comes from TrickParkShapes, as its colliders do. Each of the three lines has its colour: orange
    /// jumps, blue rails, pink half pipe. The Light look (Low quality and phones) has rounder things
    /// drawn with fewer sides and no fence backs. The barrels a rider knocks about are no part of it: each is an
    /// object of its own (Barrel). No engine.
    /// </summary>
    public static class TrickParkArt
    {
        public const int MaxTriangles = 20000;
        public const int LightMaxTriangles = 12000;
        public const int MaxParts = 16;

        public const float ShowDistance = 420f;
        public const float LightShowDistance = 300f;

        public const string SolidsName = "TrickParkSolids";
        public const string FlatName = "TrickParkFlat";

        /// <summary>The lime takeoff bands' part, sprayed on (SprayPaint).</summary>
        public const string BandPart = "ParkBand";
        /// <summary>Everything in the three lines' colours and in white, sprayed or plain: one part out of one sheet (SprayBoards).</summary>
        public const string PaintPart = "ParkPaint";

        /// <summary>Painted things lie this far over the snow or the deck they are on (m).</summary>
        public const float PaintLift = 0.05f;
        /// <summary>The dyed lines lie this far over the snow, which is drawn in 4 m facets (m).</summary>
        public const float DyeLift = 0.08f;
        /// <summary>The lime on a bank lies this far off its timber (m).</summary>
        private const float BankLift = 0.03f;
        /// <summary>The lime's breadth down the half pipe's wall from its lip (m).</summary>
        private const double PipeBand = 1.5;

        // ---- The arch, the gates and the fences (m over their snow) --------------------------------

        public const float ArchPost = 9.6f, ArchBeam = 9.0f, ArchBoard = 4.0f, ArchCell = 0.56f, ArchTower = 1.0f;
        public const float GatePost = 7.6f, GateBoard = 1.9f, GateCell = 0.27f;
        /// <summary>The fences' boards, and the banner over them up to the top.</summary>
        public const float FenceBoards = 1.5f, FenceTop = 3.4f;
        public const float LampHeight = 9.0f;
        public const float FlagHeight = 3.8f;

        // ---- The palette (every colour the park's own) --------------------------------------------

        public static readonly ArtColor[] LineColours =
        {
            new ArtColor(1.00f, 0.43f, 0.06f),      // the jumps: orange
            new ArtColor(0.10f, 0.42f, 0.90f),      // the rails: blue
            new ArtColor(0.93f, 0.16f, 0.52f)       // the half pipe: pink
        };
        public static readonly ArtColor Shaped = new ArtColor(0.80f, 0.88f, 0.98f);
        public static readonly ArtColor White = SprayBoards.Board;
        public static readonly ArtColor Dark = new ArtColor(0.17f, 0.19f, 0.23f);
        public static readonly ArtColor Steel = new ArtColor(0.72f, 0.76f, 0.81f);
        public static readonly ArtColor Timber = new ArtColor(0.62f, 0.43f, 0.27f);
        public static readonly ArtColor Ink = new ArtColor(0.09f, 0.12f, 0.26f);
        public static readonly ArtColor Lamp = new ArtColor(1f, 0.92f, 0.72f);
        public static readonly ArtColor LampGlow = new ArtColor(1f, 0.83f, 0.52f);
        public static readonly ArtColor Bark = new ArtColor(0.27f, 0.18f, 0.12f);
        public static readonly ArtColor Cut = new ArtColor(0.90f, 0.72f, 0.46f);

        /// <summary>The words on the gates, by line.</summary>
        public static readonly string[] GateWords = { "JUMPS", "RAILS", "PIPE" };
        public const string ArchWord = "TRICK PARK";
        /// <summary>On the boards over the fences, for whoever thinks of jumping one.</summary>
        public const string StumpWord = "STUMPS";

        /// <summary>
        /// One chunk's build, a few items at a time (Step), for the terrain generator to spread over
        /// frames. ground gives the snow's height (chunk-local) at a course x and z, past the chunk's
        /// edges too; originX and originZ are the chunk's centre.
        /// </summary>
        public sealed class ChunkBuild
        {
            /// <summary>Items drawn a step.</summary>
            public const int ItemsPerStep = 24;

            private readonly IReadOnlyList<TrickParkItem> _items;
            private readonly Job _job;
            private int _next;

            /// <summary>True once Solids and Flat are ready.</summary>
            public bool Done { get; private set; }
            public ArtModel Solids { get; private set; }
            public ArtModel Flat { get; private set; }

            public ChunkBuild(IReadOnlyList<TrickParkItem> items, double originX, double originZ, Func<double, double, float> ground, bool light)
            {
                _items = items;
                _job = new Job(originX, originZ, ground, light);
            }

            /// <summary>Draws the next few items; nothing once Done.</summary>
            public void Step()
            {
                if (Done) return;
                int end = Math.Min(_items.Count, _next + ItemsPerStep);
                for (; _next < end; _next++) _job.Draw(_items[_next]);
                if (_next < _items.Count) return;

                Solids = _job.Solids.Build();
                Flat = _job.Flat.Build();
                Done = true;
            }
        }

        /// <summary>Both of a chunk's models at once (the tests' and the previews' way in).</summary>
        public static void Build(IReadOnlyList<TrickParkItem> items, double originX, double originZ, Func<double, double, float> ground,
            bool light, out ArtModel solids, out ArtModel flat)
        {
            var build = new ChunkBuild(items, originX, originZ, ground, light);
            while (!build.Done) build.Step();
            solids = build.Solids;
            flat = build.Flat;
        }

        // Draws items into the two models
        private sealed class Job
        {
            public readonly ModelBuilder Solids = new ModelBuilder(SolidsName);
            public readonly ModelBuilder Flat = new ModelBuilder(FlatName);

            private readonly double _ox, _oz;
            private readonly Func<double, double, float> _ground;
            private readonly bool _light;
            private readonly List<Vec3> _tris = new List<Vec3>(256);
            private readonly double[] _padX = new double[2], _padZ = new double[2];
            private static readonly Vec3 Up = new Vec3(0f, 1f, 0f);

            public Job(double ox, double oz, Func<double, double, float> ground, bool light)
            {
                _ox = ox;
                _oz = oz;
                _ground = ground;
                _light = light;
            }

            public void Draw(in TrickParkItem item)
            {
                Solids.Grain(0f, 0f, 1f);       // the park's boards run the way it is ridden
                DrawPads(item);
                switch (item.Kind)
                {
                    case TrickParkItemKind.Arch: DrawArch(item); break;
                    case TrickParkItemKind.Gate: DrawGate(item); break;
                    case TrickParkItemKind.Kicker: DrawKicker(item); break;
                    case TrickParkItemKind.Box:
                    case TrickParkItemKind.SnowCat: DrawBox(item); break;
                    case TrickParkItemKind.Stump: DrawStump(item); break;
                    case TrickParkItemKind.Rail: DrawRail(item); break;
                    case TrickParkItemKind.Wallride: DrawWallride(item); break;
                    case TrickParkItemKind.Spine: DrawSpine(item); break;
                    case TrickParkItemKind.PipeLip: DrawPipeLip(item); break;
                    case TrickParkItemKind.Fence: DrawFence(item); break;
                    case TrickParkItemKind.Arrows: DrawArrows(item); break;
                    case TrickParkItemKind.Lamp: DrawLamp(item); break;
                    case TrickParkItemKind.Flag: DrawFlag(item); break;
                    case TrickParkItemKind.Dash:
                        Dye(item.Line, item.X, item.Z - item.Length * 0.5, item.X, item.Z + item.Length * 0.5, 0.45);
                        break;
                }
            }

            // ---- Colours ---------------------------------------------------------------------

            private static ModelBuilder PaintLine(ModelBuilder b, TrickParkLine line)
            {
                return SprayBoards.Paint(b, PaintPart, SprayKind.Park).Spot(SprayBoards.Plain((int)line));
            }

            private ModelBuilder PaintWhite() => SprayBoards.Paint(Solids, PaintPart, SprayKind.Park);
            private ModelBuilder PaintDark() => Solids.Paint("ParkDark", Dark, 0.3f, 0.3f);
            private ModelBuilder PaintSteel() => Solids.Paint("ParkSteel", Steel, 0.65f, 0.7f);
            private ModelBuilder PaintTimber() => Solids.Paint("ParkTimber", Timber, 0.1f).Texture(ArtTexture.Wood);
            private ModelBuilder PaintInk() => Solids.Paint("ParkInk", Ink, 0.25f);
            private ModelBuilder PaintShaped() => Solids.Paint("ParkShaped", Shaped, 0.2f);

            // ---- Helpers ---------------------------------------------------------------------

            private Vec3 At(double x, double z, float up)
            {
                return new Vec3((float)(x - _ox), _ground(x, z) + up, (float)(z - _oz));
            }

            private static void Quad(ModelBuilder b, Vec3 p0, Vec3 p1, Vec3 p2, Vec3 p3, Vec3 outward)
            {
                b.Triangle(p0, p1, p2, outward);
                b.Triangle(p0, p2, p3, outward);
            }

            // A flat strip seen from both sides
            private static void Sheet(ModelBuilder b, Vec3 p0, Vec3 p1, Vec3 p2, Vec3 p3, Vec3 outward)
            {
                Quad(b, p0, p1, p2, p3, outward);
                Quad(b, p0, p1, p2, p3, outward * -1f);
            }

            private void AddSolid(ModelBuilder b)
            {
                for (int i = 0; i + 2 < _tris.Count; i += 3)
                {
                    b.Triangle(_tris[i], _tris[i + 1], _tris[i + 2], Vec3.Cross(_tris[i + 1] - _tris[i], _tris[i + 2] - _tris[i]));
                }
                _tris.Clear();
            }

            // A line dyed on the snow from (x0, z0) to (x1, z1), laid in short lengths that follow it
            private void Dye(TrickParkLine line, double x0, double z0, double x1, double z1, double breadth)
            {
                PaintLine(Flat, line);
                double dx = x1 - x0, dz = z1 - z0, length = Math.Sqrt(dx * dx + dz * dz);
                int n = Math.Max(1, (int)Math.Ceiling(length / 4 - 1e-6));
                double sx = dz / length * breadth * 0.5, sz = -dx / length * breadth * 0.5;
                for (int i = 0; i < n; i++)
                {
                    double a = (double)i / n, c = (double)(i + 1) / n;
                    double xa = x0 + dx * a, za = z0 + dz * a, xc = x0 + dx * c, zc = z0 + dz * c;
                    Quad(Flat, At(xa - sx, za - sz, DyeLift), At(xc - sx, zc - sz, DyeLift), At(xc + sx, zc + sz, DyeLift), At(xa + sx, za + sz, DyeLift), Up);
                }
            }

            private void DrawPads(in TrickParkItem item)
            {
                int n = TrickParkShapes.Pads(item, _padX, _padZ);
                for (int i = 0; i < n; i++) Pad(item.Line, _padX[i], _padZ[i]);
            }

            // The bow-shaped pad in front of a post at (x, z): two faces to a point uphill, a lid and a white stripe
            private void Pad(TrickParkLine line, double x, double z)
            {
                float y = _ground(x, z);
                float px = (float)(x - _ox), pz = (float)(z - _oz);
                float half = (float)TrickParkShapes.PadHalf, reach = (float)TrickParkShapes.PadReach, tall = (float)TrickParkShapes.PadHeight;
                float slope = (float)CourseMap.TrickParkGrade;

                const float back = (float)TrickParkShapes.PadBack;
                var tip = new Vec3(px, y, pz - reach);
                for (int side = -1; side <= 1; side += 2)
                {
                    var foot = new Vec3(px + side * half, y, pz);
                    var tail = new Vec3(px + side * half, y, pz + back);
                    var outward = new Vec3(side, 0f, -0.27f);
                    for (int k = 0; k < 3; k++)
                    {
                        float y0 = k == 0 ? -0.6f : k == 1 ? tall * 0.55f : tall * 0.75f;
                        float y1 = k == 0 ? tall * 0.55f : k == 1 ? tall * 0.75f : tall;
                        if (k == 1) PaintWhite();
                        else PaintLine(Solids, line);
                        // The pad stands level with its post's snow at its foot and with the higher snow at its point
                        float rise = reach * slope;
                        Quad(Solids, tip + new Vec3(0f, y0 + rise, 0f), foot + new Vec3(0f, y0, 0f), foot + new Vec3(0f, y1, 0f), tip + new Vec3(0f, y1 + rise, 0f), outward);
                        Quad(Solids, foot + new Vec3(0f, y0, 0f), tail + new Vec3(0f, y0, 0f), tail + new Vec3(0f, y1, 0f), foot + new Vec3(0f, y1, 0f), new Vec3(side, 0f, 0f));
                    }
                }
                PaintLine(Solids, line);
                Solids.Triangle(tip + new Vec3(0f, tall + reach * slope, 0f), new Vec3(px - half, y + tall, pz), new Vec3(px + half, y + tall, pz), Up);
                Quad(Solids, new Vec3(px - half, y + tall, pz), new Vec3(px + half, y + tall, pz), new Vec3(px + half, y + tall, pz + back), new Vec3(px - half, y + tall, pz + back), Up);
                Quad(Solids, new Vec3(px - half, y - 0.6f, pz + back), new Vec3(px + half, y - 0.6f, pz + back), new Vec3(px + half, y + tall, pz + back), new Vec3(px - half, y + tall, pz + back),
                    new Vec3(0f, 0f, 1f));
            }

            // A board square to the slope with words on its uphill face, its bottom edge on level y
            private void Board(float cx, float y, float z, float width, float height, float depth)
            {
                Solids.Push().Translate(cx, y + height * 0.5f, z).Box(width, height, depth);
                Solids.Pop();
            }

            private void Words(string text, float cx, float cy, float z, float cell)
            {
                PaintWhite();
                Solids.Push().Translate(cx, cy, z);
                PropArt.BlockText(Solids, text.Replace('N', ' '), cell, 0f);

                // The block font's N is an arch: at this size it gets its diagonal
                float x0 = -PropArt.TextWidth(text, cell) * 0.5f;
                var toward = new Vec3(0f, 0f, -1f);
                for (int i = 0; i < text.Length; i++)
                {
                    if (text[i] != 'N') continue;
                    float l = x0 + i * cell * 4f, r = l + cell * 3f, low = -2.5f * cell, high = 2.5f * cell;
                    float stem = cell * 0.9f;
                    Quad(Solids, new Vec3(l, low, 0f), new Vec3(l + stem, low, 0f), new Vec3(l + stem, high, 0f), new Vec3(l, high, 0f), toward);
                    Quad(Solids, new Vec3(r - stem, low, 0f), new Vec3(r, low, 0f), new Vec3(r, high, 0f), new Vec3(r - stem, high, 0f), toward);
                    Quad(Solids, new Vec3(l + stem, high, 0f), new Vec3(r - stem, low + 1.7f * cell, 0f), new Vec3(r - stem, low, 0f), new Vec3(l + stem, high - 1.7f * cell, 0f), toward);
                }
                Solids.Pop();
            }

            // One arrowhead on a plane square to the slope, pointing toward dir (+1 or -1) in x
            private void Chevron(float cx, float cy, float z, float size, float thick, int dir)
            {
                var toward = new Vec3(0f, 0f, -1f);
                for (int half = -1; half <= 1; half += 2)
                {
                    var tip = new Vec3(cx + dir * size * 0.5f, cy, z);
                    var end = new Vec3(cx - dir * size * 0.5f, cy + half * size, z);
                    var along = new Vec3(-dir * thick, 0f, 0f);
                    Quad(Solids, tip, end, end + along, tip + along, toward);
                }
            }

            // ---- The arch and the gates --------------------------------------------------------

            private void DrawArch(in TrickParkItem item)
            {
                float cx = (float)(item.X - _ox), cz = (float)(item.Z - _oz);
                float half = (float)(item.Half + TrickParkShapes.PostOut);
                float left = _ground(item.X - half, item.Z), right = _ground(item.X + half, item.Z);
                float level = Math.Max(left, right);

                for (int side = -1; side <= 1; side += 2)
                {
                    float foot = side < 0 ? left : right, x = cx + side * half;
                    Tower(x, foot - 0.5f, level + ArchPost + 1.6f, cz + 0.9f);
                }

                // The beam: two chords, struts between them
                float low = level + ArchBeam, high = low + 1.6f;
                PaintSteel();
                float z = cz + 0.9f;
                Solids.Tube(new Vec3(cx - half, low, z), new Vec3(cx + half, low, z), 0.14f, 0.14f, _light ? 4 : 6);
                Solids.Tube(new Vec3(cx - half, high, z), new Vec3(cx + half, high, z), 0.14f, 0.14f, _light ? 4 : 6);
                int bays = _light ? 10 : 16;
                for (int i = 0; i < bays; i++)
                {
                    float x0 = cx - half + 2f * half * i / bays, x1 = cx - half + 2f * half * (i + 1) / bays;
                    bool up = (i & 1) == 0;
                    Solids.Tube(new Vec3(x0, up ? low : high, z), new Vec3(x1, up ? high : low, z), 0.07f, 0.07f, 3, false, false);
                }

                // The name, in the middle of the beam
                float width = PropArt.TextWidth(TrickParkLayout.ParkName, ArchCell) + 2.6f;
                float bottom = level + ArchBeam - 0.9f;
                PaintLine(Solids, TrickParkLine.Jumps);
                Board(cx, bottom - 0.18f, cz + 0.35f, width + 0.5f, ArchBoard + 0.5f, 0.3f);
                PaintInk();
                Board(cx, bottom + 0.07f, cz + 0.12f, width, ArchBoard, 0.24f);
                Words(TrickParkLayout.ParkName, cx, bottom + ArchBoard * 0.5f + 0.07f, cz - 0.04f, ArchCell);

                // What it is, on a smaller board hung under it, in the three lines' colours
                const float cell = 0.24f;
                float small = PropArt.TextWidth(ArchWord, cell) + 1.4f;
                PaintLine(Solids, TrickParkLine.Pipe);
                Board(cx, bottom - 1.75f, cz + 0.2f, small, 1.6f, 0.24f);
                Words(ArchWord, cx, bottom - 0.95f, cz + 0.04f, cell);

                // Banners between the name and the towers
                for (int side = -1; side <= 1; side += 2)
                {
                    float from = cx + side * (width * 0.5f + 0.5f), to = cx + side * (half - 0.8f);
                    PaintLine(Solids, side < 0 ? TrickParkLine.Rails : TrickParkLine.Pipe);
                    Sheet(Solids, new Vec3(from, low + 0.1f, z - 0.2f), new Vec3(to, low + 0.1f, z - 0.2f), new Vec3(to, high - 0.1f, z - 0.2f), new Vec3(from, high - 0.1f, z - 0.2f), new Vec3(0f, 0f, -1f));
                    PaintWhite();
                    float mid = (from + to) * 0.5f;
                    for (int k = -1; k <= 1; k++) Chevron(mid + k * 1.6f, (low + high) * 0.5f, z - 0.26f, 0.55f, 0.4f, -side);
                }

                Antlers(cx, bottom + ArchBoard + 0.2f, cz + 0.3f);
            }

            // A square lattice mast from y0 to y1
            private void Tower(float x, float y0, float y1, float z)
            {
                PaintSteel();
                float h = ArchTower * 0.5f;
                for (int i = 0; i < 4; i++)
                {
                    float px = x + ((i & 1) == 0 ? -h : h), pz = z + ((i & 2) == 0 ? -h : h);
                    Solids.Tube(new Vec3(px, y0, pz), new Vec3(px, y1, pz), 0.09f, 0.09f, 4);
                }
                int bays = _light ? 4 : 7;
                for (int i = 0; i < bays; i++)
                {
                    float a = y0 + (y1 - y0) * i / bays, b = y0 + (y1 - y0) * (i + 1) / bays;
                    float s = (i & 1) == 0 ? 1f : -1f;
                    Solids.Tube(new Vec3(x - h * s, a, z - h), new Vec3(x + h * s, b, z - h), 0.05f, 0.05f, 3, false, false);
                    if (_light) continue;
                    Solids.Tube(new Vec3(x - h * s, a, z + h), new Vec3(x + h * s, b, z + h), 0.05f, 0.05f, 3, false, false);
                    Solids.Tube(new Vec3(x - h, a, z - h * s), new Vec3(x - h, b, z + h * s), 0.05f, 0.05f, 3, false, false);
                    Solids.Tube(new Vec3(x + h, a, z - h * s), new Vec3(x + h, b, z + h * s), 0.05f, 0.05f, 3, false, false);
                }
            }

            // A pair of antlers on the board, one knocked askew
            private void Antlers(float cx, float y, float z)
            {
                PaintWhite();
                for (int side = -1; side <= 1; side += 2)
                {
                    Solids.Push().Translate(cx + side * 1.1f, y - 0.3f, z).RotateZ(side > 0 ? -24f : 0f);
                    int sides = _light ? 5 : 7;
                    var p = new[]
                    {
                        new Vec3(0f, 0f, 0f), new Vec3(side * 1.5f, 1.0f, 0f), new Vec3(side * 3.1f, 1.9f, 0f),
                        new Vec3(side * 4.3f, 3.4f, 0f), new Vec3(side * 4.5f, 5.0f, 0f)
                    };
                    var r = new[] { 0.42f, 0.34f, 0.29f, 0.22f, 0.05f };
                    for (int i = 0; i + 1 < p.Length; i++) Solids.Tube(p[i], p[i + 1], r[i], r[i + 1], sides);
                    Solids.Tube(p[1], new Vec3(side * 1.2f, 2.9f, 0f), 0.27f, 0.04f, sides);
                    Solids.Tube(p[2], new Vec3(side * 2.8f, 4.3f, 0f), 0.25f, 0.04f, sides);
                    Solids.Tube(p[3], new Vec3(side * 5.9f, 4.1f, 0f), 0.2f, 0.04f, sides);
                    Solids.Pop();
                }
            }

            private void DrawGate(in TrickParkItem item)
            {
                float cx = (float)(item.X - _ox), cz = (float)(item.Z - _oz);
                float half = (float)(item.Half + TrickParkShapes.PostOut);
                float left = _ground(item.X - half, item.Z), right = _ground(item.X + half, item.Z);
                float level = Math.Max(left, right);

                for (int side = -1; side <= 1; side += 2)
                {
                    float foot = side < 0 ? left : right, x = cx + side * half;
                    PaintDark();
                    Solids.Tube(new Vec3(x, foot - 0.5f, cz + 0.3f), new Vec3(x, level + GatePost, cz + 0.3f), 0.2f, 0.2f, _light ? 5 : 8);
                }

                float bottom = level + GatePost - GateBoard;
                PaintLine(Solids, item.Line);
                Board(cx, bottom, cz, 2f * half + 0.9f, GateBoard, 0.26f);
                string word = GateWords[(int)item.Line];
                Words(word, cx, bottom + GateBoard * 0.5f, cz - 0.17f, GateCell);
                float reach = PropArt.TextWidth(word, GateCell) * 0.5f + 1.5f;
                for (int side = -1; side <= 1; side += 2)
                {
                    // Arrows down at the line the gate stands over
                    for (int k = 0; k < 2; k++)
                    {
                        float ax = cx + side * (reach + k * 1.7f), ay = bottom + 0.45f, az = cz - 0.17f;
                        for (int h = -1; h <= 1; h += 2)
                        {
                            Quad(Solids, new Vec3(ax, ay, az), new Vec3(ax + h * 0.55f, ay + 0.6f, az), new Vec3(ax + h * 0.55f, ay + 1.0f, az), new Vec3(ax, ay + 0.4f, az),
                                new Vec3(0f, 0f, -1f));
                        }
                    }
                }
            }

            // ---- The jumps ---------------------------------------------------------------------

            private void DrawKicker(in TrickParkItem item)
            {
                TrickParkShapes.Cut[] cuts = TrickParkShapes.Kicker(item, _ox, _oz, _ground);
                _tris.Clear();
                TrickParkShapes.KickerSolid(cuts, _tris);
                PaintShaped();
                AddSolid(Solids);

                // On the deck: a stripe along the lip, the lime band before it, and a line down each edge
                int last = cuts.Length - 1;
                float slope = (float)(TrickParkShapes.DeckLength(item.Size) / TrickParkShapes.DeckPieces);
                float stripe = TakeoffStripe, band = BandLength(item.Size);
                PaintLine(Flat, item.Line);
                DeckStrip(cuts, last, stripe / slope, 0f, 0f, 1f);
                for (int i = 1; i <= last; i++)
                {
                    float until = i == last ? stripe / slope : 0f;
                    DeckStrip(cuts, i, 1f, until, 0f, 0.05f);
                    DeckStrip(cuts, i, 1f, until, 0.95f, 1f);
                }
                SprayPaint.Paint(Flat, BandPart);
                float dust = stripe + band * (1f + SprayPaint.Over);
                for (int i = last; i >= 1 && (last - i) * slope < dust; i--)
                {
                    // The part of the band and its overspray that lies on this piece of the deck
                    float near = Math.Max(stripe, (last - i) * slope), far = Math.Min(dust, (last - i + 1) * slope);
                    DeckCorners(cuts, i, far / slope - (last - i), near / slope - (last - i), 0.05f, 0.95f, out Vec3 a, out Vec3 b, out Vec3 c, out Vec3 d);
                    float v0 = (far - stripe) / band, v1 = (near - stripe) / band;
                    SprayBoards.Face(Flat, a, b, c, d, Up, SprayPaint.At(0f, v0), SprayPaint.At(0f, v1), SprayPaint.At(1f, v1), SprayPaint.At(1f, v0));
                }

                // A bold face under the lip, for whoever looks back at it: its paint ran
                TrickParkShapes.Cut lip = cuts[last];
                PaintLine(Solids, item.Line);
                var down = new Vec3(0f, -0.5f, 0.04f);
                var out_ = new Vec3(0f, 0f, 0.04f);
                float wide = (lip.Right - lip.Left).Length;
                int c0 = (int)item.Line;
                SprayBoards.Face(Solids, lip.Left + out_, lip.Right + out_, lip.Right + down, lip.Left + down, new Vec3(0f, 0f, 1f),
                    SprayBoards.Drip(c0, 0f, 0f), SprayBoards.Drip(c0, wide, 0f), SprayBoards.Drip(c0, wide, 0.5f), SprayBoards.Drip(c0, 0f, 0.5f));

                if (item.Yaw != 0) return;

                // The landing's dye: the knuckle right across, and its two sides down to the slope
                double knuckle = item.Z + TrickParkLayout.TableLength(item.Size), end = knuckle + TrickParkLayout.LandingLength(item.Size);
                double side = TrickParkLayout.LandingCore - 2;
                Dye(TrickParkLine.Rails, item.X - side, knuckle, item.X + side, knuckle, 0.55);
                Dye(TrickParkLine.Rails, item.X - side, knuckle, item.X - side, end, 0.35);
                Dye(TrickParkLine.Rails, item.X + side, knuckle, item.X + side, end, 0.35);
            }

            // A strip of a kicker's deck between cuts i - 1 and i: from and to are shares back from cut i,
            // left and right shares across
            private void DeckStrip(TrickParkShapes.Cut[] cuts, int i, float from, float to, float left, float right)
            {
                DeckCorners(cuts, i, from, to, left, right, out Vec3 p0, out Vec3 p1, out Vec3 p2, out Vec3 p3);
                Quad(Flat, p0, p1, p2, p3, Up);
            }

            private static void DeckCorners(TrickParkShapes.Cut[] cuts, int i, float from, float to, float left, float right,
                out Vec3 p0, out Vec3 p1, out Vec3 p2, out Vec3 p3)
            {
                TrickParkShapes.Cut a = cuts[i - 1], b = cuts[i];
                Vec3 l0 = b.Left + (a.Left - b.Left) * from, r0 = b.Right + (a.Right - b.Right) * from;
                Vec3 l1 = b.Left + (a.Left - b.Left) * to, r1 = b.Right + (a.Right - b.Right) * to;
                var lift = new Vec3(0f, PaintLift, 0f);
                p0 = l0 + (r0 - l0) * left + lift;
                p1 = l1 + (r1 - l1) * left + lift;
                p2 = l1 + (r1 - l1) * right + lift;
                p3 = l0 + (r0 - l0) * right + lift;
            }

            // ---- Boxes and rails ---------------------------------------------------------------

            private void DrawBox(in TrickParkItem item)
            {
                TrickParkShapes.BoxSeat(item, _ox, _oz, _ground, out Vec3 at, out float pitch);
                Solids.Push().Translate(at.X, at.Y, at.Z).RotateX(pitch);
                bool cat = item.Kind == TrickParkItemKind.SnowCat;
                float half = (float)TrickParkShapes.BoxHalf(item.Size);
                float a = (float)(TrickParkShapes.BoxWingAngle * Math.PI / 180), cos = MathF.Cos(a), sin = MathF.Sin(a);
                int pieces = TrickParkShapes.BoxPieces(item.Size), colour = (int)item.Line;
                for (int i = 0; i < pieces; i++)
                {
                    TrickParkShapes.BoxPiece(item.Size, i, out float z0, out float y0, out float z1, out float y1);
                    bool deck = i > 0 && !(i == pieces - 1 && y1 < 0f);

                    // The deck: white between two crisp edges of the line's colour, dusted by the can along them; the
                    // ways up and down sprayed from edge to edge
                    const float edge = 0.16f;
                    PaintLine(Solids, item.Line);
                    Quad(Solids, new Vec3(-half, y0, z0), new Vec3(-half, y1, z1), new Vec3(-half + edge, y1, z1), new Vec3(-half + edge, y0, z0), Up);
                    Quad(Solids, new Vec3(half - edge, y0, z0), new Vec3(half - edge, y1, z1), new Vec3(half, y1, z1), new Vec3(half, y0, z0), Up);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * (half - edge), mid = deck ? 0f : -x;
                        SprayBoards.Strip strip = deck ? SprayBoards.Strip.Dust : SprayBoards.Strip.Coat;
                        SprayBoards.Face(Solids, new Vec3(x, y0, z0), new Vec3(x, y1, z1), new Vec3(mid, y1, z1), new Vec3(mid, y0, z0), Up,
                            SprayBoards.At(strip, colour, z0, 1f), SprayBoards.At(strip, colour, z1, 1f), SprayBoards.At(strip, colour, z1, 0f), SprayBoards.At(strip, colour, z0, 0f));
                        if (!deck) break;
                    }

                    if (cat && i == TrickParkShapes.CatBody)
                    {
                        CatSides(half, y0, z0, z1);
                        continue;
                    }

                    // The sides: a lip of colour that ran a little, then the wing of snow
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var outward = new Vec3(side, 0.3f, 0f);
                        const float skirt = 0.22f;
                        PaintLine(Solids, item.Line);
                        SprayBoards.Face(Solids, new Vec3(side * half, y0, z0), new Vec3(side * half, y1, z1), new Vec3(side * half, y1 - skirt, z1), new Vec3(side * half, y0 - skirt, z0), outward,
                            SprayBoards.Drip(colour, z0, 0f), SprayBoards.Drip(colour, z1, 0f), SprayBoards.Drip(colour, z1, skirt), SprayBoards.Drip(colour, z0, skirt));
                        PaintShaped();
                        float w0 = Math.Max(0.1f, (y0 - skirt + 0.35f) / sin * cos), w1 = Math.Max(0.1f, (y1 - skirt + 0.35f) / sin * cos);
                        Quad(Solids, new Vec3(side * half, y0 - skirt, z0), new Vec3(side * half, y1 - skirt, z1), new Vec3(side * (half + w1), -0.35f, z1), new Vec3(side * (half + w0), -0.35f, z0), outward);
                        if (i == pieces - 1 && y1 > 0f)
                        {
                            Solids.Triangle(new Vec3(side * half, y1 - skirt, z1), new Vec3(side * half, -0.35f, z1), new Vec3(side * (half + w1), -0.35f, z1), new Vec3(0f, 0f, 1f));
                        }
                    }
                    if (i == pieces - 1 && y1 > 0f)
                    {
                        PaintLine(Solids, item.Line);
                        SprayBoards.Face(Solids, new Vec3(-half, y1, z1), new Vec3(half, y1, z1), new Vec3(half, -0.35f, z1), new Vec3(-half, -0.35f, z1), new Vec3(0f, 0f, 1f),
                            SprayBoards.Drip(colour, 0f, 0f), SprayBoards.Drip(colour, 2f * half, 0f), SprayBoards.Drip(colour, 2f * half, y1 + 0.35f), SprayBoards.Drip(colour, 0f, y1 + 0.35f));
                    }
                }
                Solids.Pop();
            }

            // The snow cat itself, between its ramps in the box's own frame: a track along each side, a band of
            // colour, the cab's windows in the front half and the bed's boards behind, under the deck's edge
            private void CatSides(float half, float top, float z0, float z1)
            {
                float cab = z0 + (z1 - z0) * 0.55f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var outward = new Vec3(side, 0f, 0f);
                    float x = side * half, track = x + side * 0.08f;

                    PaintLine(Solids, TrickParkLine.Jumps);
                    Side(x, 0.72f, top, z0, z1, outward);
                    PaintInk();
                    Side(x + side * 0.02f, 1.02f, 1.44f, z0 + 0.2f, cab, outward);
                    PaintWhite();
                    Side(x + side * 0.03f, 0.98f, 1.48f, z0 + (cab - z0) * 0.55f, z0 + (cab - z0) * 0.55f + 0.14f, outward);
                    if (!_light)
                    {
                        for (int k = 0; k < 3; k++) Side(x + side * 0.02f, 0.98f + 0.17f * k, 1.06f + 0.17f * k, cab + 0.3f, z1 - 0.2f, outward);
                    }

                    // The track: dark, with its wheels, as far down as the snow
                    PaintDark();
                    Side(track, -0.4f, 0.76f, z0 + 0.05f, z1 - 0.05f, outward);
                    Quad(Solids, new Vec3(x, 0.76f, z0 + 0.05f), new Vec3(track, 0.76f, z0 + 0.05f), new Vec3(track, 0.76f, z1 - 0.05f), new Vec3(x, 0.76f, z1 - 0.05f), Up);
                    PaintSteel();
                    for (int k = 0; k < 4; k++)
                    {
                        float z = z0 + 0.85f + (z1 - z0 - 1.7f) * k / 3f;
                        Solids.Tube(new Vec3(track - side * 0.05f, 0.34f, z), new Vec3(track + side * 0.03f, 0.34f, z), 0.3f, 0.3f, _light ? 6 : 9, false, true);
                    }
                }

                // Its exhaust, on the left behind the cab, out of the way of the deck
                PaintSteel();
                Solids.Tube(new Vec3(-half - 0.14f, 0.7f, cab + 0.3f), new Vec3(-half - 0.14f, top + 0.75f, cab + 0.3f), 0.08f, 0.08f, _light ? 4 : 6);
            }

            private void Side(float x, float y0, float y1, float z0, float z1, Vec3 outward)
            {
                Quad(Solids, new Vec3(x, y0, z0), new Vec3(x, y0, z1), new Vec3(x, y1, z1), new Vec3(x, y1, z0), outward);
            }

            private void DrawRail(in TrickParkItem item)
            {
                Vec3[] line = TrickParkShapes.Rail(item, _ox, _oz, _ground);
                const float gap = 0.17f, radius = 0.085f;
                int sides = _light ? 4 : 6;
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    // The way up in the line's colour, the rest bare steel: two tubes side by side
                    if (i == 0) PaintLine(Solids, item.Line);
                    else PaintSteel();
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var off = new Vec3(side * gap, -radius, 0f);
                        Solids.Tube(line[i] + off, line[i + 1] + off, radius, radius, sides, i == 0, i == line.Length - 2);
                    }
                }

                // Legs down into the snow every few metres, each with a cross plate under the tubes
                double length = item.Length;
                int legs = (int)Math.Round((length - 3) / 4.5);
                int at = 0;
                for (int k = 0; k <= legs; k++)
                {
                    float z = line[0].Z + (float)(2.5 + (length - 3) * k / legs);
                    while (at + 2 < line.Length && z > line[at + 1].Z) at++;
                    float t = (z - line[at].Z) / (line[at + 1].Z - line[at].Z);
                    float y = line[at].Y + (line[at + 1].Y - line[at].Y) * t - 2f * radius;
                    float snow = _ground(item.X, z + _oz) - 0.3f;
                    PaintDark();
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Solids.Tube(new Vec3(line[0].X + side * gap, y, z), new Vec3(line[0].X + side * 0.42f, snow, z), 0.055f, 0.055f, 4, false, false);
                    }
                    PaintLine(Solids, item.Line);
                    Solids.Push().Translate(line[0].X, y - 0.02f, z).Box(0.5f, 0.07f, 0.3f);
                    Solids.Pop();
                }
            }

            // ---- The banks ---------------------------------------------------------------------

            // A bank's face: timber, a run of boards sprayed in the line's colour and white ones by turns, timber
            // again, then the lime band on it and the stripe along its top. Side by side and never one over
            // another: the face twists, and two sheets laid close over it would show through each other. Only the
            // lime lies on the timber, so that has a board of exactly the lime's corners under it
            private void BankFace(Vec3[][] bank, TrickParkLine line)
            {
                const float bandFrom = 0.62f, bandTo = 0.9f, dust = bandFrom - (bandTo - bandFrom) * SprayPaint.Over;
                int boards = bank.Length - 1, pieces = Math.Max(1, boards / 2);
                for (int i = 0; i < boards; i++)
                {
                    Vec3[] a = bank[i], b = bank[i + 1];
                    PaintTimber();
                    Quad(Solids, a[0], b[0], b[1], a[1], Up);
                    PaintWhite();
                    if ((i & 1) == 0)
                    {
                        BankCorners(a, b, 0f, 0.36f, out Vec3 c0, out Vec3 c1, out Vec3 c2, out Vec3 c3);
                        int colour = (int)line;
                        SprayBoards.Face(Solids, c0, c1, c2, c3, Up, SprayBoards.At(SprayBoards.Strip.Coat, colour, c0.Z, 0f), SprayBoards.At(SprayBoards.Strip.Coat, colour, c1.Z, 0f),
                            SprayBoards.At(SprayBoards.Strip.Coat, colour, c2.Z, 1f), SprayBoards.At(SprayBoards.Strip.Coat, colour, c3.Z, 1f));
                    }
                    else
                    {
                        BankBoard(Solids, a, b, 0f, 0.36f);
                    }
                    PaintTimber();
                    BankBoard(Solids, a, b, 0.36f, dust);
                    BankBoard(Solids, a, b, dust, bandTo);

                    // The lime runs along the bank, two boards to a piece of the picture
                    int piece = Math.Min(pieces - 1, i / 2), of = piece == pieces - 1 ? boards - 2 * piece : 2;
                    SprayPaint.Along(piece, pieces, out float from, out float to);
                    float u0 = from + (to - from) * (i - 2 * piece) / of, u1 = from + (to - from) * (i - 2 * piece + 1) / of;
                    const float back = 1f + SprayPaint.Over;
                    SprayPaint.Paint(Flat, BandPart);
                    BankCorners(a, b, dust, bandTo, out Vec3 l0, out Vec3 l1, out Vec3 l2, out Vec3 l3);
                    Vec3 lift = Vec3.Cross(l1 - l0, l3 - l0).Normalized();
                    lift *= lift.Y < 0f ? -BankLift : BankLift;
                    SprayBoards.Face(Flat, l0 + lift, l1 + lift, l2 + lift, l3 + lift, Up,
                        SprayPaint.At(u0, back), SprayPaint.At(u1, back), SprayPaint.At(u1, 0f), SprayPaint.At(u0, 0f));
                    PaintLine(Flat, line);
                    BankBoard(Flat, a, b, 0.9f, 1f);
                }
            }

            // The strip of a bank's upper face between two shares of it, from its bend (0) to its top (1)
            private static void BankBoard(ModelBuilder model, Vec3[] a, Vec3[] b, float from, float to)
            {
                BankCorners(a, b, from, to, out Vec3 a0, out Vec3 b0, out Vec3 b1, out Vec3 a1);
                Quad(model, a0, b0, b1, a1, Up);
            }

            private static void BankCorners(Vec3[] a, Vec3[] b, float from, float to, out Vec3 a0, out Vec3 b0, out Vec3 b1, out Vec3 a1)
            {
                a0 = Vec3.Lerp(a[1], a[2], from);
                a1 = Vec3.Lerp(a[1], a[2], to);
                b0 = Vec3.Lerp(b[1], b[2], from);
                b1 = Vec3.Lerp(b[1], b[2], to);
            }

            private void DrawWallride(in TrickParkItem item)
            {
                Vec3[][] bank = TrickParkShapes.Bank(item, item.Side, _ox, _oz, _ground);
                BankFace(bank, item.Line);

                _tris.Clear();
                TrickParkShapes.BankBack(item, bank, _ox, _oz, _ground, _tris);
                PaintTimber();
                AddSolid(Solids);

                // Posts and braces behind it
                PaintDark();
                for (int i = 2; i < bank.Length; i += 3)
                {
                    Vec3 top = bank[i][2];
                    float foot = _ground(top.X + _ox + item.Side * 0.9, top.Z + _oz) - 0.3f;
                    Solids.Tube(new Vec3(top.X + item.Side * 0.12f, top.Y - 0.05f, top.Z), new Vec3(top.X + item.Side * 0.95f, foot, top.Z), 0.09f, 0.09f, 4);
                }
            }

            private void DrawSpine(in TrickParkItem item)
            {
                BankFace(TrickParkShapes.Bank(item, 1, _ox, _oz, _ground), item.Line);
                BankFace(TrickParkShapes.Bank(item, -1, _ox, _oz, _ground), item.Line);
            }

            // ---- The half pipe -----------------------------------------------------------------

            private void DrawPipeLip(in TrickParkItem item)
            {
                // Along the lip's own vertices: a line of the pipe's colour on the edge, lime on the last of the wall
                double outward = item.Side;
                const double step = 4;
                int n = (int)Math.Round(item.Length / step);
                double z0 = item.Z - item.Length * 0.5;
                for (int i = 0; i < n; i++)
                {
                    double a = z0 + i * step, b = a + step;
                    PaintLine(Flat, item.Line);
                    Quad(Flat, At(item.X, a, DyeLift), At(item.X, b, DyeLift), At(item.X + outward * 0.7, b, DyeLift), At(item.X + outward * 0.7, a, DyeLift), Up);
                    SprayPaint.Paint(Flat, BandPart);
                    SprayPaint.Along(i, n, out float from, out float to);
                    const float back = 1f + SprayPaint.Over;
                    double foot = item.X - outward * PipeBand * back;
                    SprayBoards.Face(Flat, At(foot, a, DyeLift), At(foot, b, DyeLift), At(item.X, b, DyeLift), At(item.X, a, DyeLift), Up,
                        SprayPaint.At(from, back), SprayPaint.At(to, back), SprayPaint.At(to, 0f), SprayPaint.At(from, 0f));
                }
            }

            // ---- Behind the fences ---------------------------------------------------------------

            // Dark bark on white snow, to be seen from far up the hill: a stump has a pale cut top with snow on its
            // uphill side, a snag two broken points and a band of the orange that marks what is in the way
            private void DrawStump(in TrickParkItem item)
            {
                Vec3 at = At(item.X, item.Z, 0f);
                float radius = (float)item.Half, tall = (float)item.Height;
                int sides = _light ? 5 : 7;
                bool snag = item.Size == 1;
                float turn = (float)item.Yaw;

                Solids.Push().Translate(at.X, at.Y, at.Z).RotateY(turn);
                Solids.Paint("ParkBark", Bark, 0.05f).Texture(ArtTexture.Bark);
                Solids.Grain(0f, 1f, 0f);
                float knee = snag ? 0.7f : 0.3f, trunk = snag ? radius * 0.86f : radius * 0.96f;
                Solids.Tube(new Vec3(0f, -0.5f, 0f), new Vec3(0f, knee, 0f), radius * 1.35f, trunk, sides, false, false);
                if (snag)
                {
                    float neck = tall * 0.78f, thin = radius * 0.6f;
                    Solids.Tube(new Vec3(0f, knee, 0f), new Vec3(0f, neck, 0f), trunk, thin, sides, false, false);
                    // Broken off, not sawn: a tall splinter and a short one, and the stub of a branch
                    Solids.Tube(new Vec3(thin * 0.3f, neck - 0.1f, 0f), new Vec3(thin * 0.55f, tall, 0f), thin * 0.62f, 0.02f, 4, false, false);
                    Solids.Tube(new Vec3(-thin * 0.35f, neck - 0.1f, 0f), new Vec3(-thin * 0.6f, neck + (tall - neck) * 0.55f, 0f), thin * 0.6f, 0.02f, 4, false, false);
                    Solids.Tube(new Vec3(0f, tall * 0.55f, 0f), new Vec3(radius + 0.5f, tall * 0.55f + 0.45f, 0f), 0.1f, 0.05f, 3, false, true);
                    Solids.GrainAsDrawn();
                    Solids.Paint("ParkCut", Cut, 0.1f);
                    Solids.Tube(new Vec3(0f, neck - 0.02f, 0f), new Vec3(0f, neck, 0f), thin, thin * 0.98f, sides, false, true);
                    PaintLine(Solids, TrickParkLine.Jumps);
                    float low = 1.35f, high = 1.75f, along = (tall * 0.78f - knee);
                    Solids.Tube(new Vec3(0f, low, 0f), new Vec3(0f, high, 0f), trunk + (thin - trunk) * (low - knee) / along + 0.03f,
                        trunk + (thin - trunk) * (high - knee) / along + 0.03f, sides, false, false);
                }
                else
                {
                    float rim = radius * 0.94f;
                    Solids.Tube(new Vec3(0f, knee, 0f), new Vec3(0f, tall, 0f), trunk, rim, sides, false, true);
                    Solids.GrainAsDrawn();
                    Solids.Paint("ParkCut", Cut, 0.1f);
                    Solids.Tube(new Vec3(0f, tall, 0f), new Vec3(0f, tall + 0.03f, 0f), rim * 0.86f, rim * 0.84f, sides, false, true);
                    PaintWhite();
                    Solids.Tube(new Vec3(-rim * 0.32f, tall, 0f), new Vec3(-rim * 0.32f, tall + 0.16f, 0f), rim * 0.6f, rim * 0.34f, sides, false, true);
                }
                Solids.Pop();
            }

            // ---- Round the edge ----------------------------------------------------------------

            private void DrawFence(in TrickParkItem item)
            {
                double half = item.Length * 0.5;
                double x0 = item.X + item.Side * TrickParkLayout.FenceSlope * half, x1 = item.X - item.Side * TrickParkLayout.FenceSlope * half;
                Vec3 a = At(x0, item.Z - half, 0f), b = At(x1, item.Z + half, 0f);
                var inward = new Vec3(-item.Side, 0f, -(float)TrickParkLayout.FenceSlope);
                var outward = inward * -1f;

                // Two boards, then the banner
                PaintTimber();
                for (int k = 0; k < 2; k++)
                {
                    float y0 = k == 0 ? -0.4f : 0.8f, y1 = k == 0 ? 0.68f : FenceBoards;
                    var l0 = new Vec3(0f, y0, 0f);
                    var l1 = new Vec3(0f, y1, 0f);
                    Quad(Solids, a + l0, b + l0, b + l1, a + l1, inward);
                    if (!_light) Quad(Solids, a + l0, b + l0, b + l1, a + l1, outward);
                }
                PaintLine(Solids, item.Line);
                var c0 = new Vec3(0f, FenceBoards + 0.12f, 0f);
                var c1 = new Vec3(0f, FenceTop - 0.12f, 0f);
                Quad(Solids, a + c0, b + c0, b + c1, a + c1, inward);
                if (!_light) Quad(Solids, a + c0, b + c0, b + c1, a + c1, outward);

                // An arrowhead on the banner that points down to the lodge
                PaintWhite();
                Vec3 along = (b - a) * 0.125f, up = new Vec3(0f, 0.62f, 0f), stand = inward * 0.05f;
                Vec3 mid = a + (b - a) * 0.5f + new Vec3(0f, (FenceBoards + FenceTop) * 0.5f, 0f) + stand;
                for (int h = -1; h <= 1; h += 2)
                {
                    Vec3 tip = mid + along * 0.6f, end = mid - along * 0.4f + up * h, thick = along * -0.55f;
                    Quad(Solids, tip, end, end + thick, tip + thick, inward);
                }

                // A post behind each end of the panel's upper half and its middle, capped white
                for (int k = 0; k < 2; k++)
                {
                    Vec3 p = (k == 0 ? a : a + (b - a) * 0.5f) + outward * 0.12f;
                    PaintDark();
                    Post(p + new Vec3(0f, -0.4f, 0f), FenceTop + 0.4f, 0.16f);
                }
            }

            // A square post without a foot: four sides and a top
            private void Post(Vec3 foot, float height, float width)
            {
                float h = width * 0.5f;
                Vec3 p00 = foot + new Vec3(-h, 0f, -h), p10 = foot + new Vec3(h, 0f, -h), p11 = foot + new Vec3(h, 0f, h), p01 = foot + new Vec3(-h, 0f, h);
                var up = new Vec3(0f, height, 0f);
                Quad(Solids, p00, p10, p10 + up, p00 + up, new Vec3(0f, 0f, -1f));
                Quad(Solids, p00, p01, p01 + up, p00 + up, new Vec3(-1f, 0f, 0f));
                Quad(Solids, p10, p11, p11 + up, p10 + up, new Vec3(1f, 0f, 0f));
                if (!_light) Quad(Solids, p01, p11, p11 + up, p01 + up, new Vec3(0f, 0f, 1f));
                Quad(Solids, p00 + up, p10 + up, p11 + up, p01 + up, Up);
            }

            private void DrawArrows(in TrickParkItem item)
            {
                Vec3 at = At(item.X, item.Z, 0f);
                const float width = 11f, height = 2.8f, foot = 3.6f;
                PaintDark();
                for (int side = -1; side <= 1; side += 2)
                {
                    Solids.Tube(at + new Vec3(side * 1.1f, -0.5f, 0.3f), at + new Vec3(side * 1.1f, foot + height, 0.3f), 0.17f, 0.17f, _light ? 5 : 7);
                }
                PaintLine(Solids, TrickParkLine.Jumps);
                Board(at.X, at.Y + foot, at.Z + 0.1f, width, height, 0.24f);
                PaintInk();
                Board(at.X, at.Y + foot + 0.2f, at.Z - 0.06f, width - 0.4f, height - 0.4f, 0.14f);
                PaintWhite();
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = 0; k < 3; k++) Chevron(at.X + side * (1.3f + 1.45f * k), at.Y + foot + height * 0.5f, at.Z - 0.18f, 0.95f, 0.6f, side);
                }
            }

            private void DrawLamp(in TrickParkItem item)
            {
                Vec3 at = At(item.X, item.Z, 0f);
                float inward = -item.Side;
                PaintDark();
                Solids.Tube(at + new Vec3(0f, -0.5f, 0f), at + new Vec3(0f, LampHeight, 0f), 0.16f, 0.1f, _light ? 4 : 6);
                Solids.Tube(at + new Vec3(0f, LampHeight - 0.1f, 0f), at + new Vec3(inward * 2.4f, LampHeight + 0.35f, 0f), 0.07f, 0.07f, 4);
                Solids.Push().Translate(at.X + inward * 2.6f, at.Y + LampHeight + 0.35f, at.Z).Box(1.5f, 0.24f, 0.8f);
                Solids.Pop();
                Solids.Paint("ParkLamp", Lamp, LampGlow, 0.2f);
                Solids.Push().Translate(at.X + inward * 2.6f, at.Y + LampHeight + 0.14f, at.Z).Box(1.3f, 0.2f, 0.66f);
                Solids.Pop();
                if (item.Size != 1) return;

                // What is behind the fence, on a board over its top that whoever comes down reads from afar
                const float cell = 0.19f, height = 1.5f;
                float cx = at.X - inward * 1.4f, foot = at.Y + FenceTop + 0.45f;
                float width = PropArt.TextWidth(StumpWord, cell) + 0.8f;
                PaintLine(Solids, TrickParkLine.Jumps);
                Board(cx, foot, at.Z - 0.2f, width, height, 0.14f);
                Words(StumpWord, cx, foot + height * 0.5f, at.Z - 0.3f, cell);
            }

            // A feather flag: a pole bent over at the top and a tall sail flying down the slope
            private void DrawFlag(in TrickParkItem item)
            {
                Vec3 at = At(item.X, item.Z, 0f);
                PaintWhite();
                Solids.Tube(at + new Vec3(0f, -0.3f, 0f), at + new Vec3(0f, FlagHeight, 0f), 0.05f, 0.03f, 3, false, false);

                double turn = 0.95 + 0.35 * TerrainFeatures.U01(0, (int)Math.Floor(item.X), (int)Math.Floor(item.Z), TrickParkLayout.SaltFlag);
                var fly = new Vec3((float)Math.Sin(turn) * item.Side, 0f, (float)Math.Cos(turn));
                var outward = new Vec3(fly.Z, 0f, -fly.X);
                PaintLine(Solids, item.Line);
                float[] y = { 0.9f, 1.8f, 3.0f, FlagHeight + 0.1f };
                float[] w = { 0.55f, 0.85f, 0.8f, 0.2f };
                for (int i = 0; i + 1 < y.Length; i++)
                {
                    if (i == 1) PaintWhite();
                    else PaintLine(Solids, item.Line);
                    Vec3 p0 = at + new Vec3(0f, y[i], 0f), p1 = at + new Vec3(0f, y[i + 1], 0f);
                    Sheet(Solids, p0, p0 + fly * w[i], p1 + fly * w[i + 1], p1, outward);
                }
            }
        }

        /// <summary>The padded barrel a rider taps in the air, standing on y = 0: orange with a white band, dark ends.</summary>
        public static ArtModel Barrel()
        {
            float r = (float)TrickParkShapes.BonkRadius, h = (float)TrickParkShapes.BonkHeight;
            const int sides = 10;
            var b = new ModelBuilder("ParkBarrel");
            for (int k = 0; k < 3; k++)
            {
                bool band = k == 1;
                if (band) b.Paint("ParkWhite", White, 0.15f);
                else b.Paint("ParkOrange", LineColours[0], 0.2f);
                float y0 = k == 0 ? -0.1f : k == 1 ? h * 0.42f : h * 0.66f, y1 = k == 0 ? h * 0.42f : k == 1 ? h * 0.66f : h;
                // A little round in the belly
                float r0 = k == 0 ? r * 0.88f : r, r1 = k == 2 ? r * 0.88f : r;
                b.Tube(new Vec3(0f, y0, 0f), new Vec3(0f, y1, 0f), r0, r1, sides, k == 0, k == 2);
            }
            b.Paint("ParkWhite", White, 0.15f);
            b.Tube(new Vec3(0f, h, 0f), new Vec3(0f, h + 0.02f, 0f), r * 0.6f, r * 0.55f, sides, false, true);
            return b.Build();
        }

        /// <summary>The stripe along a kicker's lip, down its deck (m).</summary>
        public const float TakeoffStripe = 0.35f;

        /// <summary>The lime band's length before a kicker's stripe (m), as the mountain's own kickers have it.</summary>
        public static float BandLength(int size) => Player.TakeoffRules.BandLength((float)TrickParkShapes.DeckLength(size));
    }
}
