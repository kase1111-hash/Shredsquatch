using System;
using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A chunk's share of the Alpine Lodge (LodgePlan) as one merged model in the chunk's space: warm
    /// timber and stone under snow, glowing windows, a strip of shops each with its own awning, sign and window,
    /// and the trees on the crest beside it. Every piece belongs to the chunk its middle stands on.
    /// One renderer per part, so a chunk costs under two dozen draws; the Light look (Low quality and phones)
    /// folds some colours together, leaves small things out and works to a smaller budget.
    /// ChunkBuild makes it a piece at a time, so no frame has to build it all. What stands or is ridden
    /// comes first; the rest is added in order while there are triangles left. No engine.
    /// </summary>
    public static class LodgeHallArt
    {
        public const string ModelName = "MainLodge";
        public const int MaxTriangles = 28000, LightMaxTriangles = 18000;
        /// <summary>The most parts (draws) a chunk's model may have.</summary>
        public const int MaxParts = 22, LightMaxParts = 15;
        /// <summary>
        /// How far off it is drawn (m). Two lodges stand 512 m apart and reach 80 m to a side, so at this distance
        /// nobody inside one is ever shown the next.
        /// </summary>
        public const float ShowDistance = 340f, LightShowDistance = 240f;
        /// <summary>The trees on the crest between two lodges are drawn a little further, and for the light look as far as a lodge needs hiding.</summary>
        public const float CrestShowDistance = 380f, LightCrestShowDistance = 280f;

        /// <summary>Over the doors.</summary>
        public const string LodgeWords = "ALPINE LODGE";

        /// <summary>The size of a dot of the name over the doors, and half the board it is written on (m).</summary>
        public const float LodgeWordsCell = 0.34f;
        public const double LodgeWordsHalf = 9.1;
        /// <summary>Over the coffee bar.</summary>
        public const string CoffeeWord = "COFFEE";
        public const string ExitWords = "TO THE SLOPES";
        public static readonly string[] MenuLines = { "MENU", CoffeeWord + " " + CoffeeRules.Price, "HOT AND BIG" };

        /// <summary>Over the snow bike shop, on its mat, and what a bike costs there (BikeShopRules).</summary>
        public const string BikeWords = "SNOW BIKES";
        public const string BikeMatWord = "BIKES";
        public static readonly string BikePriceWords = BikeShopRules.Price.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " COINS";

        /// <summary>The bar's sign: a letter's cell (m); the letters stand five of them tall.</summary>
        public const float CoffeeCell = 0.36f;

        // ---- The palette ------------------------------------------------------------------------
        private struct Paint
        {
            public string Name;
            public ArtColor Color, Emission;
            public float Smooth;
            /// <summary>The paint that stands in for it in the light look (itself when it has its own there).</summary>
            public Tone Light;
            public ArtTexture Texture;
        }

        private enum Tone
        {
            Snow, Log, Plank, Stone, StoneDark, Cream, Window, Lamp, Roof, Red, Teal, Mustard, Plum, Green, Fire, Metal, Evergreen, ShopLight
        }

        private static Paint P(string name, float r, float g, float b, Tone light, float smooth = 0.12f, float er = 0f, float eg = 0f, float eb = 0f)
        {
            return new Paint { Name = name, Color = new ArtColor(r, g, b), Emission = new ArtColor(er, eg, eb), Smooth = smooth, Light = light };
        }

        private static Paint P(string name, float r, float g, float b, Tone light, ArtTexture texture)
        {
            Paint paint = P(name, r, g, b, light);
            paint.Texture = texture;
            return paint;
        }

        private static readonly Paint[] Paints =
        {
            P(GroundScatter.SnowPart, 0.95f, 0.97f, 1.00f, Tone.Snow, 0.3f),
            P("LodgeLog", 0.36f, 0.215f, 0.125f, Tone.Log, ArtTexture.Wood),
            P("LodgePlank", 0.625f, 0.405f, 0.225f, Tone.Plank, ArtTexture.Wood),
            P("LodgeStone", 0.545f, 0.515f, 0.485f, Tone.Stone, ArtTexture.Rock),
            P("LodgeStoneDark", 0.345f, 0.325f, 0.315f, Tone.Metal),
            P("LodgeCream", 0.965f, 0.925f, 0.835f, Tone.Cream),
            P("LodgeWindow", 1.00f, 0.80f, 0.45f, Tone.Window, 0.4f, 1.00f, 0.62f, 0.26f),
            P("LodgeLamp", 1.00f, 0.90f, 0.66f, Tone.Lamp, 0.2f, 1.00f, 0.76f, 0.42f),
            P("LodgeRoof", 0.185f, 0.255f, 0.265f, Tone.Metal),
            P("LodgeRed", 0.755f, 0.125f, 0.115f, Tone.Red),
            P("LodgeTeal", 0.055f, 0.455f, 0.475f, Tone.Teal),
            P("LodgeMustard", 0.905f, 0.605f, 0.105f, Tone.Mustard),
            P("LodgePlum", 0.445f, 0.155f, 0.415f, Tone.Red),
            P("LodgeGreen", 0.105f, 0.405f, 0.225f, Tone.Evergreen),
            P("LodgeFire", 1.00f, 0.46f, 0.10f, Tone.Lamp, 0f, 1.00f, 0.38f, 0.07f),
            P("LodgeMetal", 0.155f, 0.165f, 0.185f, Tone.Metal, 0.45f),
            P("LodgeEvergreen", 0.075f, 0.265f, 0.155f, Tone.Evergreen),
            P("LodgeShopLight", 0.93f, 0.71f, 0.43f, Tone.Window, 0.1f, 0.46f, 0.29f, 0.12f)
        };

        private static readonly Tone[] Awning = { Tone.Red, Tone.Teal, Tone.Mustard, Tone.Plum, Tone.Green };

        /// <summary>The parts whose light goes down by day and up at night with the town's (TownBuilder.RegisterGlow).</summary>
        public static bool GlowsWithTheTown(string part) => part == Paints[(int)Tone.Window].Name;

        // Faces of a box
        private const int Up = 1, Down = 2, Left = 4, Right = 8, Top = 16, Under = 32;
        private const int Sides = Up | Down | Left | Right;

        /// <summary>
        /// A chunk's model under way. Step until Done, then take Model. baseY is the height, in the
        /// chunk's frame, of the lodge's own zero (LodgeFloor.Height); ground the snow's height at a course x and z.
        /// </summary>
        public sealed class ChunkBuild
        {
            private readonly LodgePlan _p;
            private readonly List<LodgeLayout.CrestTree> _crest;
            private readonly double _ox, _oz, _baseY;
            private readonly Func<double, double, float> _ground;
            private readonly bool _light;
            private readonly double _v0, _v1;
            private readonly ModelBuilder _b = new ModelBuilder(ModelName);
            private readonly ArtModel _model;
            private readonly List<Action> _must = new List<Action>(), _may = new List<Action>();
            private int _next;
            private int _budget;

            /// <summary>Things left out for want of triangles.</summary>
            public int LeftOut { get; private set; }

            public ArtModel Model => _model;
            public bool Done => _next >= _must.Count + _may.Count;

            /// <summary>plan may be null (a chunk with only the crest's trees), and crest may be null.</summary>
            public ChunkBuild(LodgePlan plan, List<LodgeLayout.CrestTree> crest, double originX, double originZ, double baseY,
                Func<double, double, float> ground, bool light, double chunkSize = 256)
            {
                _p = plan;
                _crest = crest;
                _ox = originX;
                _oz = originZ;
                _baseY = baseY;
                _ground = ground;
                _light = light;
                _budget = light ? LightMaxTriangles : MaxTriangles;
                _model = _b.Build();
                if (plan != null)
                {
                    _v0 = originZ - chunkSize * 0.5 - plan.StartZ;
                    _v1 = _v0 + chunkSize;
                    Plan();
                }
                if (crest != null)
                {
                    for (int i = 0; i < crest.Count; i += 32)
                    {
                        int from = i;
                        _must.Add(() => CrestTrees(from, Math.Min(from + 32, _crest.Count)));
                    }
                }
            }

            /// <summary>Builds the next piece.</summary>
            public void Step()
            {
                if (_next < _must.Count) _must[_next]();
                else if (_next < _must.Count + _may.Count)
                {
                    // Room for the largest of the extras, or it is left out
                    if (_model.TriangleCount + 300 <= _budget) _may[_next - _must.Count]();
                    else LeftOut++;
                }
                _next++;
            }

            private bool Mine(double v0, double v1)
            {
                double v = (v0 + v1) * 0.5;
                return v >= _v0 && v < _v1;
            }

            private void Must(double v0, double v1, Action build)
            {
                if (Mine(v0, v1)) _must.Add(build);
            }

            private void May(double v0, double v1, Action build)
            {
                if (Mine(v0, v1)) _may.Add(build);
            }

            private void Plan()
            {
                LodgePlan p = _p;
                foreach (LodgeCovering c in p.Coverings) { LodgeCovering at = c; Covering(at); }
                foreach (LodgeSteps s in p.Steps) { LodgeSteps at = s; Must(at.V0, at.V1, () => Steps(at)); }
                foreach (LodgeSolid s in p.Solids) { LodgeSolid at = s; Must(at.V0, at.V1, () => Solid(at)); }
                foreach (LodgeFence f in p.Fences) FencePieces(f);
                foreach (LodgeLine l in p.Lines) { LodgeLine at = l; Must(at.V0, at.V1, () => Line(at)); }
                Must(100, 104, Facade);
                Must(100, LodgePlan.LobbyEnd, GreatRoof);
                Must(103, LodgePlan.LobbyEnd, LobbyWalls);
                Must(105, 122, Hearth);
                Must(LodgePlan.BarV0 - 8, LodgePlan.BarV1, CoffeeBar);
                Must(LodgePlan.BarV0 - 1, LodgePlan.BarV0 + 1, CoffeeSign);
                for (int i = 0; i < 3; i++) { int at = i; Must(LodgePlan.BikeShopV0, LodgePlan.BikeShopV1, () => BikeWindow(at)); }
                Must(LodgePlan.BikeShopV0, LodgePlan.BikeShopV1, BikeShopSign);
                Must(LodgePlan.ExitV, LodgePlan.ExitV + 2, ExitGate);
                foreach (LodgeCabin c in p.CabinFronts) { LodgeCabin at = c; Must(at.V0, at.V1, () => Cabin(at)); }
                foreach (LodgeShop s in p.Shops) { LodgeShop at = s; Must(ShopV0(at), ShopV1(at), () => Shop(at)); }

                // What a rider can run into is never left out: the trees with trunks, the lamp posts and the tub
                foreach (LodgeTree t in p.Trees) { LodgeTree at = t; if (at.Solid) Must(at.V, at.V, () => PlanTree(at)); }
                foreach (LodgeProp q in p.Props) { LodgeProp at = q; if (InTheWay(at)) Must(at.V, at.V, () => Prop(at)); }

                // Extras, the ones seen by most riders first
                for (int i = 0; i < (_light ? 2 : 4); i++) { double v = 114.5 + i * (_light ? 18 : 9); May(v, v, () => Chandelier(v)); }
                foreach (LodgeTree t in p.Trees) { LodgeTree at = t; if (!at.Solid) May(at.V, at.V, () => PlanTree(at)); }
                Garlands();
                foreach (LodgeSolid s in p.Solids) { LodgeSolid at = s; if (at.Kind == LodgeSolidKind.Planter) May(at.V0, at.V1, () => Shrubs(at)); }
                foreach (LodgeProp q in p.Props) { LodgeProp at = q; if (!InTheWay(at)) May(at.V, at.V, () => Prop(at)); }
                // Each shop has its hanging sign already
                if (_light) return;
                foreach (LodgeShop s in p.Shops) { LodgeShop at = s; if (at.Out != 0) May(at.From, at.To, () => WallSign(at)); }
            }

            // A LodgeSolidKind.Post stands where these do
            private static bool InTheWay(in LodgeProp q) => q.Kind == LodgePropKind.LampPost || q.Kind == LodgePropKind.HotTub;

            private static double ShopV0(in LodgeShop s) => s.Out == 0 ? s.Face - 2 : s.From;
            private static double ShopV1(in LodgeShop s) => s.Out == 0 ? s.Face + 2 : s.To;

            #region Brushes

            private static double F(double v) => LodgeFloor.Height(v);
            private float X(double x) => (float)(_p.CentreX + x - _ox);
            private float Y(double y) => (float)(_baseY + y);
            private float Z(double v) => (float)(_p.StartZ + v - _oz);
            private Vec3 At(double x, double y, double v) => new Vec3(X(x), Y(y), Z(v));

            private void Use(Tone tone)
            {
                Paint paint = Paints[(int)tone];
                if (_light) paint = Paints[(int)paint.Light];
                _b.Paint(paint.Name, paint.Color, paint.Emission, paint.Smooth).Texture(paint.Texture);
            }

            // Boards run the long way of what is drawn next
            private void Boards(double x, double y, double v)
            {
                x = Math.Abs(x);
                y = Math.Abs(y);
                v = Math.Abs(v);
                if (y > x && y > v) _b.Grain(0f, 1f, 0f);
                else if (x > v) _b.Grain(1f, 0f, 0f);
                else _b.Grain(0f, 0f, 1f);
            }

            private void Quad(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
            {
                _b.Triangle(a, b, c, outward);
                _b.Triangle(a, c, d, outward);
            }

            // A box whose top and foot may fall downhill: heights at v0 and at v1
            private void Box(double x0, double x1, double v0, double v1, double foot0, double foot1, double top0, double top1, int faces)
            {
                if (x1 < x0) { double t = x0; x0 = x1; x1 = t; }
                Vec3 a = At(x0, foot0, v0), b = At(x1, foot0, v0), c = At(x1, foot1, v1), d = At(x0, foot1, v1);
                Vec3 e = At(x0, top0, v0), f = At(x1, top0, v0), g = At(x1, top1, v1), h = At(x0, top1, v1);
                Boards(x1 - x0, top0 - foot0, v1 - v0);
                if ((faces & Up) != 0) Quad(a, b, f, e, new Vec3(0, 0, -1));
                if ((faces & Down) != 0) Quad(d, c, g, h, new Vec3(0, 0, 1));
                if ((faces & Left) != 0) Quad(a, d, h, e, new Vec3(-1, 0, 0));
                if ((faces & Right) != 0) Quad(b, c, g, f, new Vec3(1, 0, 0));
                if ((faces & Top) != 0) Quad(e, f, g, h, new Vec3(0, 1, 0));
                if ((faces & Under) != 0) Quad(a, b, c, d, new Vec3(0, -1, 0));
                _b.GrainAsDrawn();
            }

            private void Box(double x0, double x1, double v0, double v1, double foot, double top, int faces = Sides | Top)
            {
                Box(x0, x1, v0, v1, foot, foot, top, top, faces);
            }

            // On a wall that faces along x: d is how far it stands out from the wall
            private void Out(double face, int way, double d0, double d1, double v0, double v1, double foot, double top, bool under = false, bool back = false)
            {
                int faces = Up | Top | (way > 0 ? Right : Left) | (under ? Under : 0) | (back ? Down : 0);
                Box(face + way * d0, face + way * d1, v0, v1, foot, top, faces);
            }

            // A flat panel on such a wall
            private void Panel(double face, int way, double d, double v0, double v1, double foot0, double foot1, double top0, double top1)
            {
                double x = face + way * d;
                Quad(At(x, foot0, v0), At(x, foot1, v1), At(x, top1, v1), At(x, top0, v0), new Vec3(way, 0, 0));
            }

            private void Panel(double face, int way, double d, double v0, double v1, double foot, double top)
            {
                Panel(face, way, d, v0, v1, foot, foot, top, top);
            }

            // A panel that faces up the hill
            private void Facing(double v, double x0, double x1, double foot, double top)
            {
                Quad(At(x0, foot, v), At(x1, foot, v), At(x1, top, v), At(x0, top, v), new Vec3(0, 0, -1));
            }

            // Something flat on the floor, cut at the rows where the floor turns
            private void Flat(double x0, double x1, double v0, double v1, double lift)
            {
                Boards(x1 - x0, 0, v1 - v0);
                double at = v0;
                while (at < v1 - 1e-6)
                {
                    double to = v1;
                    foreach (LodgeFloor.Bank bank in LodgeFloor.Banks)
                    {
                        if (bank.V0 > at + 1e-6 && bank.V0 < to) to = bank.V0;
                        if (bank.V1 > at + 1e-6 && bank.V1 < to) to = bank.V1;
                    }
                    Quad(At(x0, F(at) + lift, at), At(x1, F(at) + lift, at), At(x1, F(to) + lift, to), At(x0, F(to) + lift, to), new Vec3(0, 1, 0));
                    at = to;
                }
                _b.GrainAsDrawn();
            }

            // Words on a wall that faces along x, or up the hill (way 0)
            private void Words(string text, float cell, double x, double y, double v, int way)
            {
                _b.Push().Translate(X(x), Y(y), Z(v));
                if (way != 0) _b.RotateY(way > 0 ? -90f : 90f);
                PropArt.BlockText(_b, text, cell, 0f);
                _b.Pop();
            }

            // Words lying on something that slopes: angle is how far it falls downhill (degrees)
            private void WordsLying(string text, float cell, double x, double y, double v, double angle)
            {
                _b.Push().Translate(X(x), Y(y), Z(v)).RotateX((float)(90 + angle));
                PropArt.BlockText(_b, text, cell, 0f);
                _b.Pop();
            }

            // A signboard facing up the hill, with a frame and letters
            private void Board(string text, float cell, double x, double y, double v, Tone board, Tone letters, double pad = 0.35)
            {
                double half = PropArt.TextWidth(text, cell) * 0.5 + pad, tall = cell * 2.5 + pad * 0.7;
                Use(Tone.Cream);
                Box(x - half - 0.12, x + half + 0.12, v, v + 0.16, y - tall - 0.12, y + tall + 0.12, Sides | Top | Under);
                Use(board);
                Facing(v - 0.06, x - half, x + half, y - tall, y + tall);
                Use(letters);
                Words(text, cell, x, y, v - 0.12, 0);
            }

            private void Tube(Vec3 a, Vec3 b, float r, int sides) => _b.Tube(a, b, r, r, _light ? Math.Min(sides, 4) : sides, false, false);

            private void Bulb(Vec3 at, float r)
            {
                // Eight faces are enough for a light
                Vec3 up = new Vec3(at.X, at.Y + r, at.Z), low = new Vec3(at.X, at.Y - r, at.Z);
                for (int i = 0; i < 4; i++)
                {
                    float c0 = i == 0 ? 1 : i == 2 ? -1 : 0, s0 = i == 1 ? 1 : i == 3 ? -1 : 0;
                    var p = new Vec3(at.X + c0 * r, at.Y, at.Z + s0 * r);
                    var q = new Vec3(at.X - s0 * r, at.Y, at.Z + c0 * r);
                    Vec3 away = p + q - at * 2f;
                    _b.Triangle(p, q, up, away + new Vec3(0, r, 0));
                    _b.Triangle(p, q, low, away - new Vec3(0, r, 0));
                }
            }

            #endregion

            #region Floors

            private void Covering(LodgeCovering c)
            {
                // By 12 m lengths, each to the chunk it stands on
                for (double v = c.V0; v < c.V1 - 0.01; v += 12)
                {
                    double a = v, b = Math.Min(v + 12, c.V1);
                    if (c.V1 - b < 1) b = c.V1;
                    bool first = v == c.V0, last = b == c.V1;
                    Must(a, b, () => Cover(c, a, b, first, last));
                    if (last) break;
                }
            }

            private void Cover(LodgeCovering c, double a, double b, bool first, bool last)
            {
                switch (c.Kind)
                {
                    case LodgeFloorKind.Planks:
                        Use(Tone.Plank);
                        Flat(c.X0, c.X1, a, b, 0.05);
                        Use(Tone.Log);
                        double wide = _light ? 3.4 : 1.7;
                        for (double x = c.X0 + wide; x < c.X1 - 0.3; x += wide) Flat(x - 0.05, x + 0.05, a, b, 0.075);
                        break;
                    case LodgeFloorKind.Boardwalk:
                        Use(Tone.Plank);
                        Flat(c.X0, c.X1, a, b, 0.06);
                        Use(Tone.Log);
                        double edge = Math.Abs(c.X0) < Math.Abs(c.X1) ? c.X0 : c.X1;
                        Flat(edge - 0.14, edge + 0.14, a, b, 0.1);
                        if (_light) break;
                        for (double v = Math.Ceiling(a / 2) * 2; v < b; v += 2) Flat(c.X0, c.X1, v - 0.04, v + 0.04, 0.085);
                        break;
                    case LodgeFloorKind.Paving:
                        Use(Tone.Stone);
                        Flat(c.X0, c.X1, a, b, 0.05);
                        Use(Tone.StoneDark);
                        for (double x = c.X0; x <= c.X1 + 0.01; x += 2.25) Flat(x - 0.06, x + 0.06, a, b, 0.075);
                        for (double v = Math.Ceiling(a / 2) * 2; v < b; v += 2) Flat(c.X0, c.X1, v - 0.06, v + 0.06, 0.08);
                        break;
                    case LodgeFloorKind.Tiles:
                        Use(Tone.Cream);
                        Flat(c.X0, c.X1, a, b, 0.05);
                        Use(Tone.Teal);
                        double size = (c.X1 - c.X0) / 4;
                        for (int row = (int)Math.Round((a - c.V0) / size); c.V0 + row * size < b - 0.01; row++)
                        {
                            double v = c.V0 + row * size;
                            for (int i = row & 1; i < 4; i += 2) Flat(c.X0 + i * size, c.X0 + (i + 1) * size, v, Math.Min(v + size, c.V1), 0.075);
                        }
                        break;
                    case LodgeFloorKind.Rug:
                    case LodgeFloorKind.Mat:
                        bool bikes = c.Kind == LodgeFloorKind.Mat && (c.X0 + c.X1) * _p.Side < 0;
                        Use(Tone.Cream);
                        Flat(c.X0, c.X1, a, b, 0.1);
                        Use(bikes ? Tone.Teal : Tone.Red);
                        Flat(c.X0 + 0.35, c.X1 - 0.35, first ? a + 0.35 : a, last ? b - 0.35 : b, 0.125);
                        Use(Tone.Mustard);
                        if (c.Kind == LodgeFloorKind.Rug)
                        {
                            for (double v = a + 2; v < b - 1; v += 3.2) Diamond((c.X0 + c.X1) * 0.5, v, 1.4, 0.15);
                        }
                        else
                        {
                            // The word on the mat reads as the rider comes to it
                            Use(Tone.Cream);
                            double mid = a + (b - a) * 0.5;
                            WordsLying(bikes ? BikeMatWord : CoffeeWord, bikes ? 0.13f : 0.19f, (c.X0 + c.X1) * 0.5, F(mid) + 0.16, mid, Fall(mid));
                        }
                        break;
                    case LodgeFloorKind.OldRug:
                        // Plain and trodden thin: brown cloth, a dark band at each end and a few threads of it left in the middle, a fringe with gaps
                        Use(Tone.Log);
                        Flat(c.X0 + 0.05, c.X1 - 0.05, a + 0.15, b - 0.15, 0.055);
                        Use(Tone.StoneDark);
                        Flat(c.X0 + 0.05, c.X1 - 0.05, a + 0.4, a + 0.62, 0.07);
                        Flat(c.X0 + 0.05, c.X1 - 0.05, b - 0.62, b - 0.4, 0.07);
                        if (_light) break;
                        for (int i = 0; i < 9; i++)
                        {
                            // Worn away where people stand, longest at the edges
                            double v = a + 0.85 + i * (b - a - 1.7) / 8, reach = 0.28 + 0.06 * Math.Abs(i - 4) + 0.05 * (i * 5 % 3);
                            Flat(c.X0 + 0.05, c.X0 + 0.05 + reach, v - 0.025, v + 0.025, 0.068);
                            Flat(c.X1 - 0.05 - reach, c.X1 - 0.05, v - 0.025, v + 0.025, 0.068);
                        }
                        Use(Tone.Cream);
                        for (int i = 0; i < 28; i++)
                        {
                            bool top = i < 14;
                            if ((i % 14 * 5 + (top ? 0 : 3)) % 11 == 0) continue;
                            double x = c.X0 + 0.1 + (i % 14 + 0.5) * (c.X1 - c.X0 - 0.2) / 14, far = 0.08 + 0.04 * (i * 7 % 3);
                            if (top) Flat(x - 0.025, x + 0.025, a + 0.15 - far, a + 0.2, 0.066);
                            else Flat(x - 0.025, x + 0.025, b - 0.2, b - 0.15 + far, 0.066);
                        }
                        break;
                }
            }

            private static double Fall(double v) => Math.Atan((F(v - 0.5) - F(v + 0.5))) * 180 / Math.PI;

            private void Diamond(double x, double v, double r, double lift)
            {
                Quad(At(x - r, F(v) + lift, v), At(x, F(v - r) + lift, v - r), At(x + r, F(v) + lift, v), At(x, F(v + r) + lift, v + r), new Vec3(0, 1, 0));
            }

            // A flight of steps laid on its bank: the treads a little flatter than the snow, a dark riser at each edge
            private void Steps(LodgeSteps s)
            {
                double drop = F(s.V0) - F(s.V1), run = s.V1 - s.V0;
                int n = Math.Max(4, (int)Math.Round(drop / (_light ? 0.36 : 0.26)));
                for (int i = 0; i < n; i++)
                {
                    double a = s.V0 + run * i / n, edge = s.V0 + run * (i + 0.72) / n, b = s.V0 + run * (i + 1) / n;
                    Use(Tone.Stone);
                    Quad(At(s.X0, F(a) + 0.04, a), At(s.X1, F(a) + 0.04, a), At(s.X1, F(edge) + 0.12, edge), At(s.X0, F(edge) + 0.12, edge), new Vec3(0, 1, 0));
                    Use(Tone.StoneDark);
                    Quad(At(s.X0, F(edge) + 0.12, edge), At(s.X1, F(edge) + 0.12, edge), At(s.X1, F(b) + 0.04, b), At(s.X0, F(b) + 0.04, b), new Vec3(0, 1, 0.4f));
                }
            }

            #endregion

            #region Solids

            private void Solid(LodgeSolid s)
            {
                double f0 = F(s.V0) - 0.5, f1 = F(s.V1) - 0.5;
                int outer = s.MidX > 0 ? Right : Left, inner = s.MidX > 0 ? Left : Right;
                switch (s.Kind)
                {
                    case LodgeSolidKind.FrontRooms:
                        if (s.V1 - s.V0 > 3) SideWall(s, outer);
                        break;

                    case LodgeSolidKind.Shops:
                        // The snow's top is what is ridden
                        SnowRoof(s, 0);
                        SideWall(s, outer);
                        break;

                    case LodgeSolidKind.ShopSide:
                        SnowRoof(s);
                        if (Math.Abs(s.MidX) > (LodgePlan.HallHalf + LodgePlan.BlockOuter) * 0.5) SideWall(s, outer);
                        Shelves(s);
                        Use(Tone.Log);
                        Box(s.X0, s.X1, s.V1 - 0.3, s.V1, f1, s.Top1, Down);
                        break;

                    case LodgeSolidKind.Canopy:
                        Canopy(s);
                        break;

                    case LodgeSolidKind.RoofLine:
                    case LodgeSolidKind.GapFloor:
                    case LodgeSolidKind.GapBank:
                        RoofDeck(s);
                        if (Math.Abs(s.MidX) < LodgePlan.LaneOuter) SideWall(s, outer);
                        else
                        {
                            Use(Tone.Plank);
                            Box(s.X0, s.X1, s.V0, s.V1, f0, f1, s.Top0 - 0.02, s.Top1 - 0.02, outer);
                        }
                        break;

                    case LodgeSolidKind.RampUp:
                    case LodgeSolidKind.RampDown:
                        Ramp(s);
                        break;

                    case LodgeSolidKind.Cabins:
                        Use(Tone.Plank);
                        Box(s.X0, s.X1, s.V0, s.V1, f1, s.Top0, outer | (s.V0 < 105 ? Up : 0) | Down);
                        break;

                    case LodgeSolidKind.Porch:
                        Use(Tone.Plank);
                        Box(s.X0, s.X1, s.V0, s.V1, s.Top0, s.Top1, s.Top0, s.Top1, Top);
                        Use(Tone.Log);
                        Box(s.X0, s.X1, s.V0, s.V1, f0, f1, s.Top0, s.Top1, inner | Up | Down);
                        break;

                    case LodgeSolidKind.CourtRooms:
                        CourtRooms(s, inner);
                        break;

                    case LodgeSolidKind.Bed:
                        // The walls round it are fences; this is the snow in it
                        Use(Tone.Snow);
                        Box(s.X0 - 0.3, s.X1 + 0.3, s.V0, s.V1, s.Top1 - 0.6, s.Top1, Top | Up);
                        if (s.Top0 - F(s.V0) < 3) break;
                        // Behind the yard's walls it is as high as they are: boarded up on its other side
                        Use(Tone.Plank);
                        Box(s.X0, s.X1, s.V0, s.V1, f0, s.Top1 - 0.3, outer | Up);
                        break;

                    case LodgeSolidKind.FrontDesk:
                        Use(Tone.Log);
                        Box(s.X0 + 0.08, s.X1 - 0.08, s.V0 + 0.08, s.V1 - 0.08, f0, f1, s.Top0, s.Top1, Sides);
                        Use(Tone.Cream);
                        for (double v = s.V0 + 0.6; v < s.V1 - 1; v += 1.8)
                        {
                            double panel = inner == Right ? s.X1 : s.X0;
                            Panel(panel, inner == Right ? 1 : -1, 0.0, v, v + 1.2, F(v) + 0.2, F(v) + 0.8);
                        }
                        Use(Tone.Plank);
                        Box(s.X0 - 0.12, s.X1 + 0.12, s.V0 - 0.1, s.V1 + 0.1, s.Top0 - 0.1, s.Top1 - 0.1, s.Top0 + 0.02, s.Top1 + 0.02, Sides | Top);
                        break;

                    case LodgeSolidKind.Planter:
                        Use(Tone.Stone);
                        Box(s.X0, s.X1, s.V0, s.V1, f0, f1, s.Top0 - 0.1, s.Top1 - 0.1, Sides);
                        Use(Tone.Cream);
                        double rim = inner == Left ? s.X0 : s.X1, way = inner == Left ? 1 : -1;
                        Box(rim - way * 0.05, rim + way * 0.5, s.V0 - 0.05, s.V1 + 0.05, s.Top0 - 0.12, s.Top1 - 0.12, s.Top0 + 0.03, s.Top1 + 0.03, Sides | Top);
                        Use(Tone.Snow);
                        Box(s.X0, s.X1, s.V0, s.V1, s.Top0, s.Top1, s.Top0 - 0.05, s.Top1 - 0.05, Top);
                        break;

                    case LodgeSolidKind.Ledge:
                        Use(Tone.Stone);
                        Box(s.X0 + 0.06, s.X1 - 0.06, s.V0 + 0.06, s.V1 - 0.06, f0, f1, s.Top0 - 0.1, s.Top1 - 0.1, Sides);
                        Use(Tone.Cream);
                        Box(s.X0, s.X1, s.V0, s.V1, s.Top0 - 0.14, s.Top1 - 0.14, s.Top0 + 0.03, s.Top1 + 0.03, Sides | Top);
                        break;

                    case LodgeSolidKind.Bench:
                        Bench(s);
                        break;

                    case LodgeSolidKind.Pad:
                    case LodgeSolidKind.PadWedge:
                        Use(Tone.Plank);
                        Box(s.X0, s.X1, s.V0, s.V1, s.Top0, s.Top1, s.Top0, s.Top1, Top);
                        Use(Tone.Mustard);
                        Box(s.X0, s.X0 + 0.16, s.V0, s.V1, s.Top0, s.Top1, s.Top0 + 0.03, s.Top1 + 0.03, Top | Right);
                        Box(s.X1 - 0.16, s.X1, s.V0, s.V1, s.Top0, s.Top1, s.Top0 + 0.03, s.Top1 + 0.03, Top | Left);
                        Use(Tone.Log);
                        Box(s.X0, s.X1, s.V0, s.V1, f0, f1, s.Top0, s.Top1, Left | Right | (s.Kind == LodgeSolidKind.Pad ? Down : 0));
                        break;

                    case LodgeSolidKind.Kicker:
                        Use(Tone.Snow);
                        Box(s.X0, s.X1, s.V0, s.V1, f0, f1, s.Top0, s.Top1, Top | Left | Right);
                        Use(Tone.Log);
                        Box(s.X0, s.X1, s.V0, s.V1, f1, s.Top1 - 0.04, Down);
                        break;

                    case LodgeSolidKind.FirePit:
                        FirePit(s);
                        break;

                    case LodgeSolidKind.Trunk:
                    case LodgeSolidKind.Post:
                    case LodgeSolidKind.Chimney:
                    case LodgeSolidKind.CoffeeBar:
                    case LodgeSolidKind.GameTable:
                        break;      // drawn with what stands on it
                }
            }

            // Snow on a flat roof, its white edge standing over the wall
            private void SnowRoof(LodgeSolid s, double over = 0.28)
            {
                Use(Tone.Snow);
                Box(s.X0 - 0.2, s.X1 + 0.2, s.V0, s.V1, s.Top0 + over - 0.3, s.Top1 + over - 0.3, s.Top0 + over, s.Top1 + over, Top | Left | Right | Up);
            }

            // The deck of a roof line: packed snow between two timber edges
            private void RoofDeck(LodgeSolid s)
            {
                Use(Tone.Snow);
                Box(s.X0, s.X1, s.V0, s.V1, s.Top0, s.Top1, s.Top0, s.Top1, Top);
                Use(Tone.Log);
                for (int side = 0; side < 2; side++)
                {
                    double x = side == 0 ? s.X0 : s.X1 - 0.3;
                    Box(x - 0.08, x + 0.38, s.V0, s.V1, s.Top0 - 0.35, s.Top1 - 0.35, s.Top0 + 0.07, s.Top1 + 0.07, Left | Right | Top);
                }
                if (s.Kind == LodgeSolidKind.GapBank)
                {
                    Use(Tone.Mustard);
                    Box(s.X0 + 0.4, s.X1 - 0.4, s.V1 - 0.5, s.V1, s.Top1 + 0.03, s.Top1 + 0.03, s.Top1 + 0.03, s.Top1 + 0.03, Top);
                }
                else if (s.Kind == LodgeSolidKind.GapFloor)
                {
                    // The edge the gap opens at, and the wall down from it
                    Use(Tone.Mustard);
                    double deck = s.Top0 + LodgePlan.GapDepth;
                    Box(s.X0 + 0.4, s.X1 - 0.4, s.V0 - 0.5, s.V0, deck + 0.05, deck + 0.05, deck + 0.05, deck + 0.05, Top);
                    Use(Tone.Log);
                    Box(s.X0, s.X1, s.V0 - 0.1, s.V0, s.Top0 - 0.1, deck, Down);
                }
            }

            private void Ramp(LodgeSolid s)
            {
                bool up = s.Kind == LodgeSolidKind.RampUp;
                double f0 = F(s.V0) - 0.5, f1 = F(s.V1) - 0.5;
                Use(Tone.Snow);
                Box(s.X0, s.X1, s.V0, s.V1, s.Top0, s.Top1, s.Top0 + 0.02, s.Top1 + 0.02, Top);
                Use(Tone.Stone);
                Box(s.X0, s.X1, s.V0, s.V1, f0, f1, s.Top0 - 0.1, s.Top1 - 0.1, Left | Right);
                Use(Tone.Log);
                for (int side = 0; side < 2; side++)
                {
                    double x = side == 0 ? s.X0 : s.X1 - 0.3;
                    Box(x - 0.08, x + 0.38, s.V0, s.V1, s.Top0 - 0.3, s.Top1 - 0.3, s.Top0 + 0.1, s.Top1 + 0.1, Left | Right | Top | Up);
                }
                if (!up) return;

                // What it is, painted on it where the rider coming down the hill reads it
                double rise = s.Top1 - s.Top0, run = s.V1 - s.V0, angle = Math.Atan(rise / run) * 180 / Math.PI;
                Use(Tone.Red);
                double mid = s.V0 + run * 0.42;
                WordsLying("ROOF", 0.34f, s.MidX, s.TopAt(mid) + 0.09, mid, -angle);
                for (int i = 0; i < 2; i++)
                {
                    double v = s.V0 + run * (0.68 + 0.13 * i);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Quad(At(s.MidX, s.TopAt(v + 1.1) + 0.09, v + 1.1), At(s.MidX, s.TopAt(v + 0.6) + 0.09, v + 0.6),
                            At(s.MidX + side * 1.9, s.TopAt(v - 0.5) + 0.09, v - 0.5), At(s.MidX + side * 1.9, s.TopAt(v) + 0.09, v), new Vec3(0, 1, 0));
                    }
                }
            }

            // The back of the rooms, on the lanes: planks on a stone foot between log posts, with lit windows
            private void SideWall(LodgeSolid s, int side)
            {
                int way = side == Right ? 1 : -1;
                double face = way > 0 ? s.X1 : s.X0;
                double f0 = F(s.V0) - 0.5, f1 = F(s.V1) - 0.5;
                Use(Tone.Plank);
                Panel(face, way, 0, s.V0, s.V1, f0, f1, s.Top0, s.Top1);
                Use(Tone.Stone);
                Panel(face, way, 0.12, s.V0, s.V1, f0, f1, f0 + 1.35, f1 + 1.35);
                double length = s.V1 - s.V0;
                if (length < 4) return;

                int bays = Math.Max(1, (int)Math.Round(length / 7.5));
                double bay = length / bays;
                for (int i = 0; i < bays; i++)
                {
                    double v = s.V0 + (i + 0.5) * bay, sill = F(v) + 1.6, top = Math.Min(sill + 1.5, s.TopAt(v + 1.2) - 0.5);
                    Use(Tone.Log);
                    double post = s.V0 + i * bay;
                    Out(face, way, 0, 0.22, post, post + 0.4, F(post + 0.4) - 0.5, s.TopAt(post + 0.4) - 0.05);
                    if (top < sill + 0.7) continue;
                    if (s.Kind == LodgeSolidKind.FrontRooms) TallWindow(face, way, v, sill, sill + 3.8);
                    else WindowOn(face, way, v, sill, top, 1.1);
                }
            }

            private void WindowOn(double face, int way, double v, double sill, double top, double half)
            {
                Use(Tone.Cream);
                Out(face, way, 0, 0.14, v - half - 0.16, v + half + 0.16, sill - 0.16, top + 0.16);
                Use(Tone.Window);
                Panel(face, way, 0.22, v - half, v + half, sill, top);
                Use(Tone.Cream);
                Panel(face, way, 0.27, v - 0.06, v + 0.06, sill, top);
                Panel(face, way, 0.27, v - half, v + half, (sill + top) * 0.5 - 0.05, (sill + top) * 0.5 + 0.05);
            }

            private void TallWindow(double face, int way, double v, double sill, double top)
            {
                WindowOn(face, way, v, sill, top, 1.2);
                Use(Tone.Log);
                Out(face, way, 0, 0.3, v - 1.6, v + 1.6, top + 0.16, top + 0.45);
            }

            // Snow over a room, planks under it and the beams that carry it
            private void Canopy(LodgeSolid s)
            {
                bool bar = s.V0 == LodgePlan.BarV0;
                Use(Tone.Snow);
                Box(s.X0 - 0.2, s.X1 + 0.2, s.V0 - 0.3, s.V1 + 0.2, s.Top0 - 0.3, s.Top1 - 0.3, s.Top0 + 0.1, s.Top1 + 0.1, Top | Sides);
                Use(bar ? Tone.Teal : Tone.Log);
                Box(s.X0, s.X1, s.V0, s.V1, s.Under0, s.Under1, s.Top0 - 0.3, s.Top1 - 0.3, Sides);
                Use(Tone.Plank);
                Box(s.X0, s.X1, s.V0, s.V1, s.Under0, s.Under1, s.Under0, s.Under1, Under);
                double every = _light ? 8 : 4;
                for (double v = s.V0 + every * 0.5; v < s.V1; v += every)
                {
                    double y = s.UnderAt(v);
                    Use(Tone.Log);
                    Box(s.X0, s.X1, v - 0.14, v + 0.14, y - 0.28, y + 0.02, Up | Under);
                    if (bar) continue;
                    Use(Tone.Lamp);
                    Bulb(At(s.MidX - 2.4, y - 0.45, v), 0.17f);
                    Bulb(At(s.MidX + 2.4, y - 0.45, v), 0.17f);
                }
            }

            // The side of a shop to ride through: lit shelves full of things
            private void Shelves(LodgeSolid s)
            {
                bool right = Math.Abs(s.MidX) > (LodgePlan.HallHalf + LodgePlan.BlockOuter) * 0.5 == s.MidX > 0;
                int way = right ? -1 : 1;       // the side the room is on
                double face = way > 0 ? s.X1 : s.X0;
                double f0 = F(s.V0) - 0.3, f1 = F(s.V1) - 0.3;
                Use(Tone.ShopLight);
                Panel(face, way, 0, s.V0, s.V1, f0, f1, s.Top0 - LodgePlan.CanopyDepth, s.Top1 - LodgePlan.CanopyDepth);
                Use(Tone.Log);
                Box(s.X0, s.X1, s.V0 - 0.1, s.V0 + 0.3, f0, s.Top0 + 0.02, Up | (way > 0 ? Right : Left));

                int bays = Math.Max(1, (int)Math.Round((s.V1 - s.V0) / 6.0));
                double bay = (s.V1 - s.V0) / bays;
                for (int i = 0; i < bays; i++)
                {
                    double a = s.V0 + i * bay + 0.3, b = a + bay - 0.6;
                    Goods(face, way, a, b, F(a) + 0.5, F(b) + 3.3, 0.02, 0.42, i + (right ? 3 : 0), i + (right ? 2 : 0));
                }
            }

            private void CourtRooms(LodgeSolid s, int side)
            {
                int way = side == Right ? 1 : -1;
                double face = way > 0 ? s.X1 : s.X0;
                double f0 = F(s.V0) - 0.5, f1 = F(s.V1) - 0.5;
                SnowRoof(s);
                Use(Tone.Plank);
                Box(s.X0, s.X1, s.V0, s.V1, f0, f1, s.Top0, s.Top1, side | Up);
                Use(Tone.Stone);
                Panel(face, way, 0.12, s.V0, s.V1, f0, f1, f0 + 1.3, f1 + 1.3);
                Use(Tone.Log);
                Box(s.X0, s.X1, s.V1 - 0.1, s.V1, f1, s.Top1, Down);
                Out(face, way, 0, 0.25, s.V0, s.V0 + 0.45, f1, s.Top0);
                if (s.V0 == LodgePlan.BikeShopV0 && s.MidX * _p.Side < 0) return;      // its front is BikeWindow and BikeShopSign
                double length = s.V1 - s.V0;
                int bays = Math.Max(1, (int)Math.Round(length / 5.0));
                double bay = length / bays;
                bool tall = s.Top0 - F(s.V0) > 4;
                for (int i = 0; i < bays; i++)
                {
                    double v = s.V0 + (i + 0.5) * bay;
                    if (tall) TallWindow(face, way, v, F(v) + 1.2, F(v) + 3.7);
                    else WindowOn(face, way, v, F(v) + 1.2, F(v) + 2.5, 1.2);
                }
            }

            private void Bench(LodgeSolid s)
            {
                Use(Tone.Plank);
                Box(s.X0, s.X1, s.V0, s.V1, s.Top0 - 0.1, s.Top1 - 0.1, s.Top0 + 0.03, s.Top1 + 0.03, Sides | Top);
                Use(Tone.Metal);
                for (double v = s.V0 + 0.6; v < s.V1; v += 2.4) Box(s.X0 + 0.08, s.X1 - 0.08, v, v + 0.16, F(v) - 0.2, s.TopAt(v) - 0.08, Up | Left | Right);
            }

            private void FirePit(LodgeSolid s)
            {
                float r = (float)(s.X1 - s.X0) * 0.5f;
                Vec3 foot = At(s.MidX, F(s.V1) - 0.3, s.MidV), rim = At(s.MidX, s.Top0, s.MidV);
                Use(Tone.Stone);
                _b.Tube(foot, rim, r * 1.08f, r * 1.02f, 10, false, false);
                Use(Tone.StoneDark);
                _b.Tube(new Vec3(rim.X, rim.Y - 0.02f, rim.Z), rim, r * 1.12f, r * 1.12f, 10, false, true);
                Use(Tone.Log);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 1.05f;
                    var d = new Vec3(MathF.Cos(a) * r * 0.7f, 0, MathF.Sin(a) * r * 0.7f);
                    _b.Tube(rim - d + new Vec3(0, 0.12f, 0), rim + d + new Vec3(0, 0.3f, 0), 0.11f, 0.11f, 5);
                }
                Flames(new Vec3(rim.X, rim.Y + 0.1f, rim.Z), 0.6f, 1.7f);
            }

            private void Flames(Vec3 at, float r, float height)
            {
                Use(Tone.Fire);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.257f, h = height * (i == 0 ? 1f : 0.5f + 0.13f * i);
                    var foot = new Vec3(at.X + MathF.Cos(a) * r * (i == 0 ? 0 : 0.7f), at.Y, at.Z + MathF.Sin(a) * r * (i == 0 ? 0 : 0.7f));
                    _b.Tube(foot, foot + new Vec3(0.08f * i - 0.16f, h, 0), r * 0.55f, 0f, 5, false, false, 30f);
                }
                Use(Tone.Lamp);
                _b.Tube(at, at + new Vec3(0, height * 0.6f, 0), r * 0.45f, 0f, 5, false, false);
            }

            #endregion

            #region Walls across the snow

            private void FencePieces(LodgeFence f)
            {
                double length = Math.Sqrt((f.Bx - f.Ax) * (f.Bx - f.Ax) + (f.Bv - f.Av) * (f.Bv - f.Av));
                int n = Math.Max(1, (int)Math.Round(length / 8));
                for (int i = 0; i < n; i++)
                {
                    double a = (double)i / n, b = (double)(i + 1) / n;
                    double v0 = f.Av + (f.Bv - f.Av) * a, v1 = f.Av + (f.Bv - f.Av) * b;
                    int at = i;
                    Must(v0, v1, () => FencePiece(f, f.Ax + (f.Bx - f.Ax) * a, v0, f.Ax + (f.Bx - f.Ax) * b, v1, at, n));
                }
            }

            private void FencePiece(LodgeFence f, double x0, double v0, double x1, double v1, int piece, int pieces)
            {
                // Square to the wall, toward its right hand
                double dx = x1 - x0, dv = v1 - v0, length = Math.Sqrt(dx * dx + dv * dv);
                double nx = dv / length * f.Thickness * 0.5, nv = -dx / length * f.Thickness * 0.5;
                double f0 = F(v0), f1 = F(v1);
                var right = new Vec3((float)nx, 0, (float)nv);

                void Both(double foot, double top, double grow)
                {
                    double gx = nx * grow, gv = nv * grow;
                    Quad(At(x0 + gx, f0 + foot, v0 + gv), At(x1 + gx, f1 + foot, v1 + gv), At(x1 + gx, f1 + top, v1 + gv), At(x0 + gx, f0 + top, v0 + gv), right);
                    Quad(At(x0 - gx, f0 + foot, v0 - gv), At(x1 - gx, f1 + foot, v1 - gv), At(x1 - gx, f1 + top, v1 - gv), At(x0 - gx, f0 + top, v0 - gv), right * -1f);
                }

                void Cap(double foot, double top, double grow, Tone tone)
                {
                    Use(tone);
                    Both(foot, top, grow);
                    double gx = nx * grow, gv = nv * grow;
                    Quad(At(x0 + gx, f0 + top, v0 + gv), At(x1 + gx, f1 + top, v1 + gv), At(x1 - gx, f1 + top, v1 - gv), At(x0 - gx, f0 + top, v0 - gv), Vec3.Up);
                    if (piece == 0) Quad(At(x0 + gx, f0 + foot, v0 + gv), At(x0 - gx, f0 + foot, v0 - gv), At(x0 - gx, f0 + top, v0 - gv), At(x0 + gx, f0 + top, v0 + gv), new Vec3(0, 0, -1));
                }

                if (!f.Building)
                {
                    Use(Tone.Stone);
                    Both(-0.5, f.Height - 0.1, 1);
                    if (piece == 0) Box(x0 - f.Thickness * 0.5, x0 + f.Thickness * 0.5, v0 - 0.2, v0 + 0.2, f0 - 0.5, f0 + f.Height, Up | Left | Right);
                    Cap(f.Height - 0.12, f.Height + 0.14, 1.25, Tone.Snow);
                    return;
                }

                // The wall down to the coffee court: planks on stone, a lit window to a length, and which way to go
                Use(Tone.Plank);
                Both(-0.5, f.Height, 1);
                Use(Tone.Stone);
                Both(-0.5, 1.0, 1.25);
                Cap(f.Height - 0.05, f.Height + 0.3, 1.5, Tone.Snow);
                double inward = x0 > 0 ? -1 : 1;     // the side the riders are on
                double grow = f.Thickness * 0.5 + 0.12, ix = dv / length * inward * grow, iv = -dx / length * inward * grow;
                var toward = new Vec3((float)ix, 0, (float)iv);
                Vec3 On(double t, double y, double off) => At(x0 + dx * t + ix * off, f0 + (f1 - f0) * t + y, v0 + dv * t + iv * off);

                if (piece == pieces / 2 || piece == pieces - 3)
                {
                    Use(Tone.Log);
                    Quad(On(0.04, 1.35, 1), On(0.96, 1.35, 1), On(0.96, 3.2, 1), On(0.04, 3.2, 1), toward);
                    Use(Tone.Lamp);
                    _b.Push().Translate(On(0.5, 2.3, 1.18).X, On(0.5, 2.3, 1.18).Y, On(0.5, 2.3, 1.18).Z);
                    _b.RotateY((float)(Math.Atan2(-toward.X, -toward.Z) * 180 / Math.PI));
                    PropArt.BlockText(_b, CoffeeWord, 0.24f, 0f);
                    _b.Pop();
                    return;
                }
                Use(Tone.Cream);
                Quad(On(0.26, 1.3, 1), On(0.74, 1.3, 1), On(0.74, 3.3, 1), On(0.26, 3.3, 1), toward);
                Use(Tone.Window);
                Quad(On(0.29, 1.45, 1.2), On(0.71, 1.45, 1.2), On(0.71, 3.15, 1.2), On(0.29, 3.15, 1.2), toward);
                Use(Tone.Cream);
                Quad(On(0.49, 1.45, 1.35), On(0.51, 1.45, 1.35), On(0.51, 3.15, 1.35), On(0.49, 3.15, 1.35), toward);
            }

            #endregion

            #region Rails

            private void Line(LodgeLine l)
            {
                if (l.Kind != RailType.PipeRail && l.Kind != RailType.CabinRidge) return;     // ledges and benches are solids

                double x = l.X0;
                if (l.Kind == RailType.CabinRidge)
                {
                    Use(Tone.Log);
                    double y0 = l.Y[0], y1 = l.Y[l.Y.Length - 1];
                    Box(x - 0.16, x + 0.16, l.V0, l.V1, y0 - 0.32, y1 - 0.32, y0 - 0.03, y1 - 0.03, Sides);
                    Use(Tone.Mustard);
                    Box(x - 0.2, x + 0.2, l.V0, l.V1, y0 - 0.05, y1 - 0.05, y0, y1, Sides | Top);
                    Use(Tone.Log);
                    for (double v = l.V0 + 0.4; v < l.V1; v += 4)
                    {
                        double y = y0 + (y1 - y0) * (v - l.V0) / (l.V1 - l.V0);
                        Box(x - 0.1, x + 0.1, v - 0.1, v + 0.1, y - LodgePlan.RidgeHeight - 0.1, y - 0.3, Up | Left | Right);
                    }
                    return;
                }

                Use(Tone.Metal);
                for (int i = 1; i < l.V.Length; i++)
                {
                    Tube(At(x, l.Y[i - 1] - 0.06, l.V[i - 1]), At(x, l.Y[i] - 0.06, l.V[i]), 0.06f, 6);
                    int posts = Math.Max(1, (int)((l.V[i] - l.V[i - 1]) / 2.6));
                    for (int k = 0; k <= posts; k++)
                    {
                        if (k == posts && i < l.V.Length - 1) continue;
                        double t = (double)k / posts, v = l.V[i - 1] + (l.V[i] - l.V[i - 1]) * t, y = l.Y[i - 1] + (l.Y[i] - l.Y[i - 1]) * t;
                        Tube(At(x, F(v) - 0.2, v), At(x, y - 0.06, v), 0.045f, 4);
                    }
                }
            }

            #endregion

            #region The front and the lobby

            private const double Half = 27, RoofV0 = 100, Slope = (LodgePlan.LobbyRidge - LodgePlan.LobbyEaves) / LodgePlan.BlockOuter;
            private static double RoofY(double x) => F(LodgePlan.DoorsV) + LodgePlan.LobbyRidge - Math.Abs(x) * Slope;

            // The gable end over the doors: stone, logs, a great window under the rafters and the lodge's name
            private void Facade()
            {
                const double v = LodgePlan.DoorsV;
                double floor = F(v), door = floor + 4.9;
                for (int side = -1; side <= 1; side += 2)
                {
                    double a = side * LodgePlan.DoorHalf, b = side * LodgePlan.BlockOuter;
                    Use(Tone.Stone);
                    Box(a, b, v - 0.35, v, floor - 0.6, floor + 2.6, Up | Top | Left | Right);
                    Use(Tone.Plank);
                    Facing(v, a, b, floor + 2.5, floor + 7.6);
                    // The rooms' windows
                    for (int i = 0; i < 3; i++)
                    {
                        double x = side * (12.2 + i * 4.8);
                        Use(Tone.Cream);
                        Box(x - 1.65, x + 1.65, v - 0.2, v, floor + 3.0, floor + 6.4, Sides | Top | Under);
                        Use(Tone.Window);
                        Facing(v - 0.3, x - 1.45, x + 1.45, floor + 3.2, floor + 6.2);
                        Use(Tone.Cream);
                        Facing(v - 0.36, x - 0.07, x + 0.07, floor + 3.2, floor + 6.2);
                        Facing(v - 0.36, x - 1.45, x + 1.45, floor + 5.1, floor + 5.24);
                    }
                    // A log post at the door and one at the corner, lanterns on the first
                    Use(Tone.Log);
                    Box(a - side * 0.1, a + side * 1.1, v - 0.9, v, floor - 0.6, floor + 5.2, Sides | Top);
                    Box(b - side * 0.9, b + side * 0.2, v - 0.7, v, floor - 0.6, floor + 7.8, Sides | Top);
                    Use(Tone.Lamp);
                    Box(a + side * 0.2, a + side * 0.8, v - 1.35, v - 0.9, floor + 2.8, floor + 3.6, Sides | Under);
                    // The jamb's inner side
                    Use(Tone.Log);
                    Panel(a, -side, 0, v, v + 2, floor - 0.6, door);
                }

                // The beam over the doors with the name on it
                Use(Tone.Log);
                Box(-LodgePlan.BlockOuter - 0.6, LodgePlan.BlockOuter + 0.6, v - 0.75, v, floor + 7.45, floor + 8.1, Up | Top | Under | Left | Right);
                Box(-LodgePlan.DoorHalf - 1.1, LodgePlan.DoorHalf + 1.1, v - 1.0, v + 0.4, floor + 4.7, floor + 7.5, Sides | Under);
                Use(Tone.Cream);
                Box(-9.3, 9.3, v - 1.12, v - 1.0, floor + 4.95, floor + 7.35, Up | Top);
                Use(Tone.Roof);
                Facing(v - 1.18, -LodgeWordsHalf, LodgeWordsHalf, floor + 5.1, floor + 7.2);
                Use(Tone.Lamp);
                Words(LodgeWords, LodgeWordsCell, 0, floor + 6.15, v - 1.26, 0);

                // The gable: glass between its timbers up to the rafters
                Use(Tone.Plank);
                Tri(At(-LodgePlan.BlockOuter, floor + 8.0, v), At(LodgePlan.BlockOuter, floor + 8.0, v), At(0, RoofY(0), v), new Vec3(0, 0, -1));
                const int panes = 8;
                for (int i = 0; i < panes; i++)
                {
                    double x0 = -18 + i * 36.0 / panes + 0.35, x1 = -18 + (i + 1) * 36.0 / panes - 0.35;
                    double low = floor + 8.7, t0 = RoofY(x0) - 1.7, t1 = RoofY(x1) - 1.7;
                    Use(Tone.Window);
                    Quad(At(x0, low, v - 0.12), At(x1, low, v - 0.12), At(x1, Math.Max(low, t1), v - 0.12), At(x0, Math.Max(low, t0), v - 0.12), new Vec3(0, 0, -1));
                    if (_light) continue;
                    Use(Tone.Cream);
                    double cross = low + 2.4;
                    if (Math.Min(t0, t1) > cross) Facing(v - 0.2, x0, x1, cross, cross + 0.14);
                }
                Use(Tone.Log);
                for (int i = 0; i <= panes; i++)
                {
                    double x = -18 + i * 36.0 / panes;
                    Box(x - 0.24, x + 0.24, v - 0.5, v, floor + 8.0, RoofY(x) - 0.9, Up | Left | Right);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    // Rafters along the rake, with a pale board over them
                    Rake(side, v - 0.7, 0.55, 1.35, Tone.Log);
                    Rake(side, RoofV0 - 0.02, 0.0, 0.6, Tone.Cream);
                }
                // A snowflake of light at the top, where the rafters meet
                Use(Tone.Lamp);
                Vec3 flake = At(0, RoofY(0) - 2.9, v - 0.85);
                for (int i = 0; i < 3; i++)
                {
                    float a = MathF.PI * i / 3f + MathF.PI * 0.5f;
                    var arm = new Vec3(MathF.Cos(a) * 1.25f, MathF.Sin(a) * 1.25f, 0);
                    Tube(flake - arm, flake + arm, 0.09f, 4);
                    for (int end = -1; end <= 1; end += 2) Bulb(flake + arm * (float)end, 0.17f);
                }
            }

            private void Tri(Vec3 a, Vec3 b, Vec3 c, Vec3 outward) => _b.Triangle(a, b, c, outward);

            private void Rake(int side, double v, double from, double to, Tone tone)
            {
                Use(tone);
                double x = side * Half;
                Quad(At(0, RoofY(0) - from, v), At(x, RoofY(x) - from, v), At(x, RoofY(x) - to, v), At(0, RoofY(0) - to, v), new Vec3(0, 0, -1));
                Quad(At(0, RoofY(0) - to, v), At(x, RoofY(x) - to, v), At(x, RoofY(x) - to, v + 0.6), At(0, RoofY(0) - to, v + 0.6), new Vec3(0, -1, 0));
            }

            private void GreatRoof()
            {
                const double v1 = LodgePlan.LobbyEnd + 1.5;
                double floor = F(LodgePlan.DoorsV);
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = side * Half, y = RoofY(x);
                    var over = new Vec3(side * (float)Slope, 1, 0);
                    Use(Tone.Snow);
                    Quad(At(0, RoofY(0) + 0.5, RoofV0), At(x, y + 0.5, RoofV0), At(x, y + 0.5, v1), At(0, RoofY(0) + 0.5, v1), over);
                    Quad(At(0, RoofY(0) + 0.5, RoofV0), At(x, y + 0.5, RoofV0), At(x, y, RoofV0), At(0, RoofY(0), RoofV0), new Vec3(0, 0, -1));
                    Quad(At(0, RoofY(0) + 0.5, v1), At(x, y + 0.5, v1), At(x, y, v1), At(0, RoofY(0), v1), new Vec3(0, 0, 1));
                    Panel(x, side, 0, RoofV0, v1, y, y + 0.5);
                    // Under the eaves and over the lobby
                    Use(Tone.Plank);
                    Quad(At(0, RoofY(0), RoofV0), At(x, y, RoofV0), At(x, y, v1), At(0, RoofY(0), v1), over * -1f);
                    Use(Tone.Roof);
                    Panel(x, side, 0.02, RoofV0, v1, y - 0.35, y);
                    Use(Tone.Log);
                    for (double v = 106; v < LodgePlan.LobbyEnd; v += 9)
                    {
                        double inner = side * LodgePlan.HallHalf;
                        Quad(At(0, RoofY(0) - 0.7, v), At(inner, RoofY(inner) - 0.7, v), At(inner, RoofY(inner), v), At(0, RoofY(0), v), new Vec3(0, 0, -1));
                        Quad(At(0, RoofY(0) - 0.7, v), At(inner, RoofY(inner) - 0.7, v), At(inner, RoofY(inner) - 0.7, v + 0.4), At(0, RoofY(0) - 0.7, v + 0.4), new Vec3(0, -1, 0));
                        if (side < 0) continue;
                        // The tie across
                        double tie = floor + 11.2;
                        Box(-LodgePlan.HallHalf, LodgePlan.HallHalf, v, v + 0.4, tie, tie + 0.55, Up | Under);
                        Box(-0.25, 0.25, v, v + 0.4, tie + 0.5, RoofY(0) - 0.6, Up | Left | Right);
                    }
                }

                // The far gable, glass over the way through to the shops
                const double end = LodgePlan.LobbyEnd;
                double low = F(end) + 5.6, beam = low + 1.9;
                Use(Tone.Log);
                Box(-LodgePlan.HallHalf, LodgePlan.HallHalf, end - 0.4, end + 0.4, low, beam, Sides | Under);
                Use(Tone.Window);
                double w = LodgePlan.HallHalf;
                Quad(At(-w, beam, end), At(0, beam, end), At(0, RoofY(0) - 0.6, end), At(-w, RoofY(w) - 0.6, end), new Vec3(0, 0, -1));
                Quad(At(w, beam, end), At(0, beam, end), At(0, RoofY(0) - 0.6, end), At(w, RoofY(w) - 0.6, end), new Vec3(0, 0, -1));
                Use(Tone.Plank);
                for (int side = -1; side <= 1; side += 2)
                {
                    double b = side * LodgePlan.BlockOuter;
                    Quad(At(0, low, end + 0.5), At(b, F(end) + 4, end + 0.5), At(b, RoofY(b), end + 0.5), At(0, RoofY(0), end + 0.5), new Vec3(0, 0, 1));
                }
                Use(Tone.Log);
                for (int i = -3; i <= 3; i++) Box(i * 3.5 - 0.15, i * 3.5 + 0.15, end - 0.2, end, beam, RoofY(i * 3.5) - 0.3, Up | Left | Right);
                Board("SHOPS", 0.24f, 0, low + 0.95, end - 0.6, Tone.Teal, Tone.Lamp, 0.3);

                // The chimney stack over the hearth
                double cx = _p.Side * 13.0;
                Use(Tone.Stone);
                Box(cx - 1.7, cx + 1.7, 110, 116, floor + 9, floor + 21.5, Sides);
                Use(Tone.StoneDark);
                Box(cx - 1.95, cx + 1.95, 109.8, 116.2, floor + 21, floor + 21.7, Sides | Under);
                Use(Tone.Snow);
                Box(cx - 1.95, cx + 1.95, 109.8, 116.2, floor + 21.7, floor + 22.05, Sides | Top);
            }

            // Two storeys of rooms looking on to the lobby, a gallery along them
            private void LobbyWalls()
            {
                const double v0 = LodgePlan.DoorsV + 2, v1 = LodgePlan.LobbyEnd;
                double high = F(LodgePlan.DoorsV), gallery = high + 4.9;
                for (int side = -1; side <= 1; side += 2)
                {
                    double face = side * LodgePlan.HallHalf;
                    int way = -side;
                    Use(Tone.Plank);
                    Panel(face, way, 0, v0, v1, F(v1) - 0.5, gallery);
                    Panel(face, way, 0, v0, v1, gallery + 3.2, RoofY(face));
                    Use(Tone.Cream);
                    Panel(face, way, 0, v0, v1, gallery, gallery + 3.2);
                    Use(Tone.Stone);
                    for (int i = 0; i < 2; i++)
                    {
                        double a = i == 0 ? v0 : 128, b = i == 0 ? 124 : v1;
                        Panel(face, way, 0.1, a, b, F(a) - 0.3, F(b) - 0.3, F(a) + 1.1, F(b) + 1.1);
                    }
                    Panel(face, way, 0.1, 124, 128, F(124) - 0.3, F(128) - 0.3, F(124) + 1.1, F(128) + 1.1);

                    // The gallery and its rail
                    Use(Tone.Log);
                    Out(face, way, 0, 1.3, v0, v1, gallery - 0.35, gallery, true);
                    Out(face, way, 1.15, 1.3, v0, v1, gallery + 0.95, gallery + 1.1, true);
                    Use(Tone.Cream);
                    double gap = _light ? 2.4 : 1.2;
                    for (double v = v0 + 0.6; v < v1; v += gap) Panel(face, way, 1.24, v - 0.06, v + 0.06, gallery, gallery + 0.95);
                    for (double v = v0 + 4; v < v1 - 2; v += 8)
                    {
                        Use(Tone.Log);
                        Out(face, way, 0, 0.5, v + 3.4, v + 4.0, F(v + 4) - 0.4, gallery - 0.3);
                        Use(Tone.Lamp);
                        Out(face, way, 0.5, 0.74, v + 3.55, v + 3.85, F(v + 4) + 2.9, F(v + 4) + 3.5, true, true);
                        // Doors along the gallery, windows below
                        Use(Tone.Red);
                        Panel(face, way, 0.08, v - 0.6, v + 0.6, gallery, gallery + 2.3);
                        Use(Tone.Window);
                        Panel(face, way, 0.08, v + 1.4, v + 3.0, gallery + 0.9, gallery + 2.3);
                        if (v < 122) continue;       // the hearth, and the desk
                        WindowOn(face, way, v, F(v) + 1.7, F(v) + 3.5, 1.2);
                    }
                }

                // Behind the desk: a rack of keys, and what it is
                int left = -_p.Side;
                double wall = left * LodgePlan.HallHalf;
                Use(Tone.Log);
                Out(wall, -left, 0, 0.2, 110.5, 118.5, F(114) + 1.3, F(114) + 3.3, true);
                Use(Tone.Mustard);
                for (int row = 0; row < 3; row++)
                {
                    for (int i = 0; i < 10; i++) Panel(wall, -left, 0.26, 111 + i * 0.72, 111.22 + i * 0.72, F(114) + 1.55 + row * 0.6, F(114) + 1.9 + row * 0.6);
                }
                Board("FRONT DESK", 0.13f, left * 7.6, F(108) + 3.6, 108.5, Tone.Red, Tone.Lamp, 0.2);
                Use(Tone.Metal);
                Tube(At(left * 9.4, F(108) + 4.2, 108.6), At(left * 9.4, gallery - 0.3, 108.6), 0.03f, 4);
                Tube(At(left * 5.8, F(108) + 4.2, 108.6), At(left * 5.8, RoofY(5.8), 108.6), 0.03f, 4);
            }

            // The great hearth on the lobby's other wall
            private void Hearth()
            {
                int side = _p.Side;
                double face = side * LodgePlan.DoorHalf, floor = F(117);
                int way = -side;
                Use(Tone.Stone);
                Panel(face, way, 0, 109, 111, floor - 0.4, floor + 15);
                Panel(face, way, 0, 115, 117, floor - 0.4, floor + 15);
                Panel(face, way, 0, 111, 115, floor + 2.5, floor + 15);
                Box(Math.Min(face, side * LodgePlan.HallHalf), Math.Max(face, side * LodgePlan.HallHalf), 109, 117, floor - 0.4, floor + 15, Up | Down);
                Use(Tone.StoneDark);
                Panel(face, way, -0.9, 111, 115, floor - 0.2, floor + 2.5);
                Box(Math.Min(face, face + side * 0.9), Math.Max(face, face + side * 0.9), 111, 115, floor - 0.2, floor + 0.35, Top);
                for (int i = 0; i < 7; i++) Panel(face, way, 0.06, 109.3 + (i * 37 % 60) * 0.1, 110.3 + (i * 37 % 60) * 0.1, floor + 3.6 + i * 1.2, floor + 4.1 + i * 1.2);
                Use(Tone.Log);
                Out(face, way, 0, 0.55, 109.4, 116.6, floor + 2.6, floor + 3.05, true);
                for (int i = 0; i < 3; i++)
                {
                    Vec3 at = At(face + side * (0.3 + 0.2 * i), floor + 0.5 + 0.12 * (i % 2), 111.8);
                    _b.Tube(at, new Vec3(at.X, at.Y, at.Z + 2.4f), 0.14f, 0.14f, 5);
                }
                // It stays in its niche: whoever toasts something sits right before it (ToastSet puts moving flames in front)
                Vec3 fire = At(face + side * 0.62, floor + 0.4, 113);
                Flames(fire, 0.52f, 1.5f);
                Flames(new Vec3(fire.X, fire.Y, fire.Z + 0.95f), 0.40f, 1.0f);
                Flames(new Vec3(fire.X, fire.Y, fire.Z - 0.95f), 0.40f, 1.1f);
                // Skis crossed over it
                for (int i = -1; i <= 1; i += 2)
                {
                    Use(i < 0 ? Tone.Red : Tone.Teal);
                    double x = face + way * (0.12 + 0.05 * i);
                    Quad(At(x, floor + 3.7, 113 - i * 1.5 - 0.12), At(x, floor + 3.7, 113 - i * 1.5 + 0.12), At(x, floor + 7.3, 113 + i * 1.5 + 0.12), At(x, floor + 7.3, 113 + i * 1.5 - 0.12), new Vec3(way, 0, 0));
                }
            }

            private void Chandelier(double v)
            {
                double y = F(LodgePlan.DoorsV) + 8.6;
                const int n = 8;
                Vec3 centre = At(0, y, v);
                Use(Tone.Log);
                for (int i = 0; i < n; i++)
                {
                    float a = MathF.PI * 2 * i / n, b = MathF.PI * 2 * (i + 1) / n;
                    Tube(centre + new Vec3(MathF.Cos(a) * 1.9f, 0, MathF.Sin(a) * 1.9f), centre + new Vec3(MathF.Cos(b) * 1.9f, 0, MathF.Sin(b) * 1.9f), 0.11f, 4);
                }
                Use(Tone.Metal);
                Tube(centre, new Vec3(centre.X, Y(RoofY(0)), centre.Z), 0.05f, 4);
                for (int i = 0; i < n; i += 2)
                {
                    float a = MathF.PI * 2 * i / n;
                    Tube(centre + new Vec3(MathF.Cos(a) * 1.9f, 0, MathF.Sin(a) * 1.9f), centre + new Vec3(0, 1.6f, 0), 0.035f, 3);
                }
                Use(Tone.Lamp);
                for (int i = 0; i < n; i++)
                {
                    float a = MathF.PI * 2 * i / n;
                    Bulb(centre + new Vec3(MathF.Cos(a) * 1.9f, 0.32f, MathF.Sin(a) * 1.9f), 0.24f);
                }
            }

            #endregion

            #region Shops

            private void Shop(LodgeShop s)
            {
                if (s.Out == 0) ShopDoorway(s);
                else ShopFront(s);
            }

            // A front's own top: its parapet, or the roof line it stands under
            private double FrontTop(in LodgeShop s, double v)
            {
                double deck = _p.DeckAt(s.Face - s.Out * 0.5, v);
                return double.IsNaN(deck) ? s.Top0 : deck;
            }

            private static readonly Tone[] FrontWalls = { Tone.Plank, Tone.Cream, Tone.Log, Tone.Stone };

            private void ShopFront(LodgeShop s)
            {
                double face = s.Face, a = s.From, b = s.To;
                int way = s.Out;
                Tone colour = Awning[s.Colour], wall = FrontWalls[(s.Name * 3 + s.Colour) % 4];
                double length = b - a, head = 3.15;

                // Bays along the front: a window, the door, a window
                double door = a + length * (s.Name % 2 == 0 ? 0.5 : 0.62);
                double[] cuts = { a, a + 0.7, door - 1.35, door - 0.8, door + 0.8, door + 1.35, b - 0.7, b };

                Use(wall);
                WallOver(s, a, b, head);
                for (int i = 0; i < 7; i += 2) Panel(face, way, 0, cuts[i], cuts[i + 1], F(cuts[i]) - 0.4, F(cuts[i + 1]) - 0.4, F(a) + head, F(a) + head);

                for (int i = 1; i <= 5; i += 4)
                {
                    double w0 = cuts[i], w1 = cuts[i + 1], sill = F(w0) + 0.6;
                    // The knee wall, then the lit window set into the front
                    Use(Tone.Stone);
                    Panel(face, way, 0, w0, w1, F(w0) - 0.4, F(w1) - 0.4, sill, sill);
                    Use(Tone.ShopLight);
                    Panel(face, way, -0.55, w0, w1, sill, F(a) + head);
                    Use(Tone.Cream);
                    Box(face - way * 0.55, face + way * 0.1, w0, w1, sill - 0.12, sill, Top | (way > 0 ? Right : Left));
                    Box(face - way * 0.55, face, w1 - 0.01, w1, sill, F(a) + head, Up);
                    Goods(face, way, w0 + 0.15, w1 - 0.15, sill, F(a) + head - 0.35, -0.5, -0.08, s.Goods, s.Colour + i);
                    Use(Tone.Cream);
                    int bars = Math.Max(1, (int)Math.Round((w1 - w0) / 1.7));
                    for (int k = 1; k < bars; k++)
                    {
                        double v = w0 + (w1 - w0) * k / bars;
                        Panel(face, way, 0.03, v - 0.05, v + 0.05, sill, F(a) + head);
                    }
                }

                // The door
                double d0 = cuts[3], d1 = cuts[4], step = F(d1) - 0.1, lintel = F(a) + 2.75;
                Use(colour);
                Panel(face, way, -0.12, d0, d1, step, lintel);
                Use(wall);
                Panel(face, way, 0, d0, d1, lintel, F(a) + head);
                Use(Tone.Window);
                Panel(face, way, -0.05, d0 + 0.3, d1 - 0.3, step + 1.1, lintel - 0.3);
                Use(Tone.Mustard);
                Out(face, way, -0.1, 0.03, d1 - 0.25, d1 - 0.15, step + 0.95, step + 1.15);

                // Its posts, and the cornice under the snow
                Use(Tone.Log);
                Out(face, way, 0, 0.24, a, a + 0.32, F(a + 0.32) - 0.4, Math.Min(FrontTop(s, a + 0.2), FrontTop(s, a + 0.32)) + 0.1);
                Awnings(s, F(a) + head + 0.05, colour);
                if (!double.IsNaN(_p.DeckAt(face - way * 0.5, (a + b) * 0.5))) return;
                Use(Tone.Cream);
                Out(face, way, 0, 0.2, a + 0.32, b, s.Top0 - 0.3, s.Top0 + 0.02, true);
            }

            // The wall over the windows, up to the parapet or the roof line's own fall
            private void WallOver(in LodgeShop s, double a, double b, double head)
            {
                double foot = F(a) + head, at = a;
                while (at < b - 1e-6)
                {
                    double to = b, shift = 0;
                    foreach (LodgeSolid roof in _p.Solids)
                    {
                        if (!roof.Ride || s.Face < roof.X0 - 0.1 || s.Face > roof.X1 + 0.1) continue;
                        if (roof.V0 > at + 1e-6 && roof.V0 < to) to = roof.V0;
                        if (roof.V1 > at + 1e-6 && roof.V1 < to) to = roof.V1;
                    }
                    double t0 = FrontTop(s, at + 0.01) + shift, t1 = FrontTop(s, to - 0.01) + shift;
                    if (t0 > foot || t1 > foot) Panel(s.Face, s.Out, 0, at, to, Math.Min(foot, t0), Math.Min(foot, t1), t0, t1);
                    at = to;
                }
            }

            // Stripes of cloth from the wall down to an edge with a frill
            private void Awnings(in LodgeShop s, double y, Tone colour)
            {
                double a = s.From + 0.5, b = s.To - 0.3;
                int n = _light ? 5 : 11;
                double step = (b - a) / n, reach = 1.75, low = y - 0.72;
                double x0 = s.Face, x1 = s.Face + s.Out * reach;
                var over = new Vec3(s.Out * 0.72f, 1.75f, 0);
                for (int i = 0; i < n; i++)
                {
                    double v0 = a + i * step, v1 = v0 + step;
                    Use(i % 2 == 0 ? colour : Tone.Cream);
                    Quad(At(x0, y, v0), At(x0, y, v1), At(x1, low, v1), At(x1, low, v0), over);
                    Panel(x1, s.Out, 0, v0, v1, low - 0.26, low);
                }
                Use(colour);
                Quad(At(x0, y - 0.02, a), At(x0, y - 0.02, b), At(x1, low - 0.02, b), At(x1, low - 0.02, a), over * -1f);
                Tri(At(x0, y, a), At(x1, low, a), At(x0, low - 0.1, a), new Vec3(0, 0, -1));
                Quad(At(x0, low - 0.1, a), At(x1, low, a), At(x1, low - 0.26, a), At(x0, low - 0.26, a), new Vec3(0, 0, -1));

                // The sign that hangs out over the walk, square to the hill, two words one over the other
                double v = s.From + 0.45, top = Math.Min(FrontTop(s, v), FrontTop(s, v + 0.3)) - F(s.From);
                if (top < 4.2) return;      // over a roof gap
                string[] words = LodgePlan.Names[s.Name].Split(' ');
                float cell = 0.115f;
                double width = 0;
                foreach (string word in words) width = Math.Max(width, PropArt.TextWidth(word, cell));
                double half = width * 0.5 + 0.22, tall = words.Length > 1 ? 0.8 : 0.48, centre = s.Face + s.Out * (half + 0.5), sy = F(s.From) + 4.55;
                Use(Tone.Metal);
                Box(s.Face, s.Face + s.Out * (2 * half + 0.6), v - 0.03, v + 0.06, sy + tall + 0.06, sy + tall + 0.14, Up | Under | Top);
                Use(Tone.Cream);
                Box(centre - half - 0.07, centre + half + 0.07, v - 0.02, v + 0.1, sy - tall - 0.07, sy + tall + 0.07, Sides | Top | Under);
                Use(colour);
                Facing(v - 0.07, centre - half, centre + half, sy - tall, sy + tall);
                Use(Tone.Lamp);
                for (int i = 0; i < words.Length; i++) Words(words[i], cell, centre, sy + (words.Length > 1 ? 0.36 - 0.72 * i : 0), v - 0.12, 0);
            }

            // The shop's name along its own wall
            private void WallSign(LodgeShop s)
            {
                string name = LodgePlan.Names[s.Name];
                float cell = 0.15f;
                double mid = (s.From + s.To) * 0.5 + 0.6, half = PropArt.TextWidth(name, cell) * 0.5 + 0.3;
                double top = Math.Min(FrontTop(s, mid - half), FrontTop(s, mid + half)) - F(s.From);
                if (top < 4.3) return;
                double y = F(s.From) + Math.Min(4.15, top - 0.6);
                Use(Tone.Log);
                Out(s.Face, s.Out, 0, 0.14, mid - half, mid + half, y - 0.52, y + 0.52, true);
                Use(Tone.Lamp);
                Words(name, cell, s.Face + s.Out * 0.2, y, mid, s.Out);
            }

            // Things on show: d0 to d1 is how deep they stand from the wall's face
            private void Goods(double face, int way, double a, double b, double foot, double top, double d0, double d1, int kind, int colour)
            {
                int n = Math.Max(2, (int)((b - a) / (_light ? 1.6 : 0.95)));
                double each = (b - a) / n;
                kind = ((kind % LodgePlan.GoodsKinds) + LodgePlan.GoodsKinds) % LodgePlan.GoodsKinds;
                double mid = (d0 + d1) * 0.5;
                if (kind == 0 || kind == 3)
                {
                    // Skis in pairs, or boards on end
                    for (int i = 0; i < n; i++)
                    {
                        double v = a + (i + 0.5) * each, h = (top - foot) * (0.8 + 0.18 * ((i * 7) % 3) * 0.5);
                        Use(Awning[(colour + i) % Awning.Length]);
                        if (kind == 0)
                        {
                            Out(face, way, mid - 0.05, mid + 0.05, v - 0.16, v - 0.03, foot, foot + h);
                            Out(face, way, mid - 0.05, mid + 0.05, v + 0.03, v + 0.16, foot, foot + h);
                        }
                        else
                        {
                            Out(face, way, mid - 0.05, mid + 0.05, v - 0.2, v + 0.2, foot + 0.1, foot + h * 0.85);
                            Use(Tone.Cream);
                            Panel(face, way, mid + 0.08, v - 0.2, v + 0.2, foot + h * 0.4, foot + h * 0.52);
                        }
                    }
                    return;
                }

                int shelves = _light ? 2 : 3;
                for (int row = 0; row < shelves; row++)
                {
                    double y = foot + (top - foot) * row / shelves, room = (top - foot) / shelves;
                    if (row > 0)
                    {
                        Use(Tone.Log);
                        Out(face, way, d0, d1, a, b, y - 0.07, y, true);
                    }
                    for (int i = 0; i < n; i++)
                    {
                        if ((i * 5 + row * 3 + colour) % 7 == 0) continue;      // a gap on the shelf
                        double v = a + (i + 0.5) * each, w = each * 0.32;
                        Tone tone = Awning[(colour + i * 2 + row) % Awning.Length];
                        Use(tone);
                        switch (kind)
                        {
                            case 1:     // boots: a foot and a shaft
                                Out(face, way, d0 + 0.05, d1 - 0.02, v - w * 0.55, v + w * 0.55, y, y + room * 0.24);
                                Out(face, way, d0 + 0.05, mid, v - w * 0.55, v + w * 0.55, y + room * 0.24, y + room * 0.68);
                                break;
                            case 2:     // hats with a bobble
                                Vec3 at = At(face + way * mid, y, v);
                                _b.Tube(at, at + new Vec3(0, (float)(room * 0.5), 0), (float)w, (float)w * 0.35f, 5, false, false);
                                Use(Tone.Cream);
                                Bulb(at + new Vec3(0, (float)(room * 0.55), 0), (float)w * 0.4f);
                                break;
                            case 4:     // jars with a pale lid
                                Out(face, way, d0 + 0.08, d1 - 0.05, v - w * 0.7, v + w * 0.7, y, y + room * 0.55);
                                Use(Tone.Cream);
                                Out(face, way, d0 + 0.06, d1 - 0.03, v - w * 0.75, v + w * 0.75, y + room * 0.55, y + room * 0.66);
                                break;
                            default:    // parcels with a ribbon
                                Out(face, way, d0 + 0.05, d1 - 0.03, v - w, v + w, y, y + room * (0.4 + 0.12 * (i % 3)));
                                Use(Tone.Cream);
                                Panel(face, way, d1 - 0.01, v - w * 0.18, v + w * 0.18, y, y + room * (0.4 + 0.12 * (i % 3)));
                                break;
                        }
                    }
                }
            }

            // The way in at the uphill end of a shop to ride through
            private void ShopDoorway(LodgeShop s)
            {
                double v = s.Face, mid = (s.From + s.To) * 0.5, half = (s.To - s.From) * 0.5, floor = F(v), y = floor + LodgePlan.RoomCeiling;
                Tone colour = Awning[s.Colour];
                int n = _light ? 6 : 10;
                double step = 2 * half / n, reach = 1.7;
                var over = new Vec3(0, 1.7f, -0.6f);
                for (int i = 0; i < n; i++)
                {
                    double x0 = s.From + i * step, x1 = x0 + step;
                    Use(i % 2 == 0 ? colour : Tone.Cream);
                    Quad(At(x0, y + 0.55, v), At(x1, y + 0.55, v), At(x1, y - 0.05, v - reach), At(x0, y - 0.05, v - reach), over);
                    Facing(v - reach, x0, x1, y - 0.33, y - 0.05);
                }
                Use(colour);
                Quad(At(s.From, y + 0.53, v), At(s.To, y + 0.53, v), At(s.To, y - 0.07, v - reach), At(s.From, y - 0.07, v - reach), over * -1f);
                string name = LodgePlan.Names[s.Name];
                float cell = Math.Min(0.24f, 9f / (name.Length * 4 - 1));
                Board(name, cell, mid, floor + LodgePlan.RoomCeiling + 1.95, v - 0.1, colour, Tone.Lamp, 0.28);
                // Pots either side of the way in
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = mid + side * (half + 1);
                    Use(Tone.Red);
                    _b.Push().Translate(X(x), Y(F(v - 0.8) - 0.1), Z(v - 0.8));
                    _b.Cone(0.34f, 0.45f, 0.7f, 6, false);
                    _b.Pop();
                    Conifer(At(x, F(v - 0.8) + 0.5, v - 0.8), 2.0f, 0.55f, 2, 6);
                }
            }

            #endregion

            #region Guest rooms

            private void Cabin(LodgeCabin c)
            {
                double face = c.Face, a = c.V0, b = c.V1, floor = F(a);
                int way = c.Out;
                double length = b - a;

                // Logs one over the other
                int courses = _light ? 4 : 7;
                double ground = 3.3;
                for (int i = 0; i < courses; i++)
                {
                    double y0 = i == 0 ? F(b) - 0.5 : floor + ground * i / courses, y1 = floor + ground * (i + 1) / courses;
                    Use(i % 2 == 0 ? Tone.Log : Tone.Plank);
                    if (c.Upstairs) Panel(face, way, i % 2 == 0 ? 0.07 : 0.0, a, b, y0 - (i % 2) * 0.08, y1 + (i % 2) * 0.08);
                    else
                    {
                        // Under a roof line the wall goes no higher than the deck
                        CabinWall(c, y0 - (i % 2) * 0.08, y1 + (i % 2) * 0.08, i % 2 == 0 ? 0.07 : 0.0);
                    }
                }
                if (!c.Upstairs)
                {
                    Use(Tone.Plank);
                    CabinWall(c, floor + ground, floor + 9, 0);
                }

                // The door with its number, a lamp by it, a window either side
                double door = a + length * 0.42;
                Use(Tone.Cream);
                Out(face, way, 0, 0.16, door - 0.75, door + 0.75, F(b) - 0.2, floor + 2.55);
                Use(Awning[c.Number % Awning.Length]);
                Panel(face, way, 0.22, door - 0.6, door + 0.6, F(b) - 0.2, floor + 2.4);
                Use(Tone.Lamp);
                Words(c.Number.ToString(), 0.085f, face + way * 0.29, floor + 1.95, door, way);
                Out(face, way, 0, 0.3, door + 0.95, door + 1.2, floor + 1.9, floor + 2.35, true);
                WindowOn(face, way, a + length * 0.16, floor + 0.95, floor + 2.35, 1.0);
                WindowOn(face, way, a + length * 0.76, floor + 0.95, floor + 2.35, 1.4);

                if (!c.Upstairs) return;

                // Upstairs: a pale wall, glass doors and a balcony on posts over the porch
                double deck = floor + 3.3, eaves = c.Top0;
                Use(Tone.Cream);
                Panel(face, way, 0, a, b, deck, eaves);
                Use(Tone.Log);
                Out(face, way, 0, 1.3, a + 0.8, b - 0.8, deck - 0.12, deck + 0.12, true, true);
                Out(face, way, 1.18, 1.32, a + 0.8, b - 0.8, deck + 0.95, deck + 1.08, true, true);
                for (int i = 0; i < 2; i++)
                {
                    double v = i == 0 ? a + 0.8 : b - 1.0;
                    Out(face, way, 1.12, 1.32, v, v + 0.2, F(b) - 0.3, eaves + 0.3, false, true);
                }
                Use(Tone.Red);
                double slat = _light ? 1.6 : 0.7;
                for (double v = a + 1.2; v < b - 1.1; v += slat) Panel(face, way, 1.25, v - 0.13, v + 0.13, deck + 0.12, deck + 0.95);
                Use(Tone.Window);
                for (int i = 0; i < 2; i++)
                {
                    double v = a + length * (0.3 + 0.4 * i);
                    Panel(face, way, 0.08, v - 1.3, v + 1.3, deck + 0.12, deck + 2.4);
                    Use(Tone.Log);
                    Panel(face, way, 0.14, v - 0.06, v + 0.06, deck + 0.12, deck + 2.4);
                    Panel(face, way, 0.14, v - 1.45, v + 1.45, deck + 2.4, deck + 2.6);
                    Use(Tone.Window);
                }

                // A gable to the lane under a snowy roof
                double mid = (a + b) * 0.5, ridge = eaves + 3.4, back = face - way * 12, front = face + way * 1.6;
                Use(Tone.Plank);
                Tri(At(face, eaves, a), At(face, eaves, b), At(face, ridge, mid), new Vec3(way, 0, 0));
                Use(Tone.Window);
                Panel(face, way, 0.08, mid - 0.7, mid + 0.7, eaves + 0.5, eaves + 1.7);
                for (int side = -1; side <= 1; side += 2)
                {
                    double v = mid + side * (length * 0.5 + 0.35), low = eaves - 0.15;
                    var up = new Vec3(0, 1, side * 0.42f);
                    Use(Tone.Snow);
                    Quad(At(front, ridge + 0.35, mid), At(back, ridge + 0.35, mid), At(back, low + 0.35, v), At(front, low + 0.35, v), up);
                    Quad(At(front, ridge + 0.35, mid), At(front, low + 0.35, v), At(front, low + 0.05, v), At(front, ridge + 0.05, mid), new Vec3(way, 0, 0));
                    Use(Tone.Log);
                    Quad(At(front, ridge + 0.05, mid), At(front, low + 0.05, v), At(front, low - 0.3, v), At(front, ridge - 0.3, mid), new Vec3(way, 0, 0));
                    Quad(At(front, ridge, mid), At(face, ridge, mid), At(face, low, v), At(front, low, v), up * -1f);
                }
            }

            // A strip of the wall under a roof line, cut off at the deck
            private void CabinWall(in LodgeCabin c, double y0, double y1, double d)
            {
                double at = c.V0;
                while (at < c.V1 - 1e-6)
                {
                    double to = c.V1;
                    foreach (LodgeSolid roof in _p.Solids)
                    {
                        if (!roof.Ride || c.Face < roof.X0 - 0.1 || c.Face > roof.X1 + 0.1) continue;
                        if (roof.V0 > at + 1e-6 && roof.V0 < to) to = roof.V0;
                        if (roof.V1 > at + 1e-6 && roof.V1 < to) to = roof.V1;
                    }
                    double t0 = _p.DeckAt(c.Face - c.Out * 0.5, at + 0.01), t1 = _p.DeckAt(c.Face - c.Out * 0.5, to - 0.01);
                    if (double.IsNaN(t0)) t0 = c.Top0;
                    if (double.IsNaN(t1)) t1 = c.Top0;
                    if (t0 > y0 || t1 > y0) Panel(c.Face, c.Out, d, at, to, Math.Min(y0, t0), Math.Min(y0, t1), Math.Min(y1, t0), Math.Min(y1, t1));
                    at = to;
                }
            }

            #endregion

            #region The coffee bar

            private void CoffeeBar()
            {
                const double v0 = LodgePlan.BarV0, v1 = LodgePlan.BarV1;
                int side = _p.Side, way = -side;
                double face = side * LodgePlan.CourtHalf, back = face + side * 4.2;

                // The room behind the counter, lit
                Use(Tone.ShopLight);
                Panel(back, way, 0, v0, v1, F(v0) - 0.3, F(v1) - 0.3, F(v0) + 3.8, F(v1) + 3.8);
                Use(Tone.Plank);
                Box(face, back, v0, v1, F(v0) + 0.02, F(v1) + 0.02, F(v0) + 0.02, F(v1) + 0.02, Top);
                Box(face, back, v0, v1, F(v0) + 3.8, F(v1) + 3.8, F(v0) + 3.8, F(v1) + 3.8, Under);
                Use(Tone.Log);
                Box(face, back, v1 - 0.4, v1, F(v1) - 0.3, F(v1) + 3.8, Up | (way > 0 ? Right : Left));
                Box(face, side * (LodgePlan.CourtHalf + 8), v0, v0 + 0.4, F(v0) - 0.3, F(v0) + 4.8, Up | Down | Left | Right);
                Use(Tone.Snow);
                Box(side * (LodgePlan.CourtHalf - 0.2), side * (LodgePlan.CourtHalf + 8.2), v0, v1, F(v0) + 4.6, F(v1) + 4.6, F(v0) + 4.95, F(v1) + 4.95, Top | Sides);
                Use(Tone.Teal);
                Panel(face, way, 0.02, v0, v1, F(v0) + 3.3, F(v1) + 3.3, F(v0) + 3.85, F(v1) + 3.85);

                // The counter: panels in the bar's colour, a thick plank on top, stools of light along its foot
                double c0 = LodgePlan.MatV0 - 1, c1 = LodgePlan.MatV1 + 1;
                Use(Tone.Teal);
                Box(face, face + side * 0.9, c0, c1, F(c0) - 0.3, F(c1) - 0.3, F(c0) + 1.05, F(c1) + 1.05, Sides);
                Use(Tone.Cream);
                for (double v = c0 + 0.6; v < c1 - 1; v += 2) Panel(face, way, 0.04, v, v + 1.4, F(v) + 0.25, F(v + 1.4) + 0.25, F(v) + 0.85, F(v + 1.4) + 0.85);
                Use(Tone.Plank);
                Box(face - side * 0.22, face + side * 1.0, c0 - 0.15, c1 + 0.15, F(c0) + 1.02, F(c1) + 1.02, F(c0) + 1.16, F(c1) + 1.16, Sides | Top | Under);

                // Cups along it, a glass case of buns, the machine
                for (int i = 0; i < 9; i++) Cup(At(face + side * 0.35, F(c0 + 3 + i * 2.3) + 1.16, c0 + 3 + i * 2.3), 0.16f, 0.3f, i % 3 == 0);
                double m = LodgePlan.MatV0 + 8;
                Use(Tone.Metal);
                Box(face + side * 0.35, face + side * 0.95, m, m + 2.4, F(m + 2.4) + 1.1, F(m) + 2.1, Sides | Top);
                Use(Tone.Cream);
                Out(face + side * 0.35, way, 0, 0.06, m + 0.15, m + 2.25, F(m) + 1.75, F(m) + 1.95);
                Use(Tone.Red);
                for (int i = 0; i < 3; i++) Out(face + side * 0.35, way, 0, 0.2, m + 0.3 + i * 0.75, m + 0.5 + i * 0.75, F(m) + 1.45, F(m) + 1.6);
                Use(Tone.Mustard);
                for (int i = 0; i < 5; i++) Bulb(At(face + side * 0.5, F(c1) + 1.55, c1 - 3.6 + i * 0.6), 0.2f);

                // Shelves of mugs and bags behind
                Goods(back, way, v0 + 1.5, m - 2.5, F(m) + 1.4, F(m) + 3.3, 0.05, 0.5, 4, 1);
                Goods(back, way, m + 6, v1 - 1.5, F(v1) + 1.4, F(v1) + 3.3, 0.05, 0.5, 5, 3);

                // The menu, on the wall and hung over the counter toward the rider coming in
                Use(Tone.Metal);
                Out(back, way, 0, 0.12, m - 1.8, m + 5.2, F(m) + 1.55, F(m) + 3.5);
                Use(Tone.Lamp);
                for (int i = 0; i < MenuLines.Length; i++) Words(MenuLines[i], i == 0 ? 0.1f : 0.115f, back + way * 0.2, F(m) + 3.1 - i * 0.62, m + 1.7, way);
                double hung = v0 + 3.2, my = F(hung) + 3.0;
                double width = PropArt.TextWidth(MenuLines[1], 0.115f) * 0.5 + 0.25;
                Use(Tone.Metal);
                Box(side * 8 - width, side * 8 + width, hung, hung + 0.1, my - 0.62, my + 0.62, Sides | Top | Under);
                Use(Tone.Lamp);
                Words(MenuLines[0], 0.1f, side * 8, my + 0.3, hung - 0.07, 0);
                Words(MenuLines[1], 0.115f, side * 8, my - 0.28, hung - 0.07, 0);

                // Lamps over the counter
                for (double v = c0 + 2; v < c1; v += 4)
                {
                    double y = F(v) + 2.75;
                    Use(Tone.Red);
                    _b.Tube(At(face - side * 0.2, y, v), At(face - side * 0.2, y + 0.35, v), 0.38f, 0.08f, 6, false, false);
                    Use(Tone.Lamp);
                    Bulb(At(face - side * 0.2, y - 0.02, v), 0.17f);
                    Use(Tone.Metal);
                    Tube(At(face - side * 0.2, y + 0.3, v), At(face - side * 0.2, F(v) + 3.8, v), 0.025f, 3);
                }
                Barista(At(face + side * 1.7, F(m - 3) + 0.02, m - 3), way);
            }

            private void Cup(Vec3 foot, float r, float height, bool red)
            {
                Use(red ? Tone.Red : Tone.Cream);
                _b.Tube(foot, foot + new Vec3(0, height, 0), r * 0.72f, r, 6, false, false);
                Use(Tone.Log);
                _b.Plain(true).Tube(foot + new Vec3(0, height * 0.9f, 0), foot + new Vec3(0, height * 0.92f, 0), r * 0.95f, r * 0.95f, 6, false, true).Plain(false);
            }

            // Whoever makes the coffee: an apron, a bobble hat and a wave
            private void Barista(Vec3 foot, int way)
            {
                _b.Push().Translate(foot.X, foot.Y, foot.Z).RotateY(way > 0 ? -90f : 90f);      // facing the counter: its front is -z
                Use(Tone.Metal);
                _b.Push().Translate(0, 0.45f, 0).Box(0.36f, 0.9f, 0.24f).Pop();
                Use(Tone.Cream);
                _b.Push().Translate(0, 1.2f, 0).Box(0.52f, 0.66f, 0.3f).Pop();
                Use(Tone.Red);
                _b.Push().Translate(0, 1.0f, -0.17f).Box(0.4f, 0.75f, 0.05f).Pop();
                Use(Tone.Cream);
                _b.Push().Translate(-0.34f, 1.2f, 0).RotateZ(-8f).Box(0.14f, 0.6f, 0.16f).Pop();
                _b.Push().Translate(0.4f, 1.62f, 0).RotateZ(-22f).Box(0.14f, 0.62f, 0.16f).Pop();
                Use(Tone.Plank);
                _b.Plain(true).Push().Translate(0, 1.72f, 0).Ball(0.2f, 1).Pop().Plain(false);
                Use(Tone.Metal);
                for (int i = -1; i <= 1; i += 2) _b.Push().Translate(i * 0.075f, 1.75f, -0.19f).Box(0.045f, 0.06f, 0.03f).Pop();
                Use(Tone.Red);
                _b.Push().Translate(0, 1.8f, 0).Cone(0.215f, 0.12f, 0.22f, 7, false).Pop();
                Use(Tone.Cream);
                Vec3 bobble = new Vec3(0, 2.08f, 0);
                Bulb(bobble, 0.08f);
                _b.Pop();
            }

            // Over the bar's roof: the word, tall enough to read from up the hill, and a steaming cup
            private void CoffeeSign()
            {
                const double v = LodgePlan.BarV0;
                int side = _p.Side;
                double foot = F(v) + LodgePlan.RoomCeiling + LodgePlan.CanopyDepth, centre = side * 8.4, y = foot + 1.75;
                Board(CoffeeWord, CoffeeCell, centre, y, v - 0.2, Tone.Teal, Tone.Lamp, 0.5);
                double half = PropArt.TextWidth(CoffeeWord, CoffeeCell) * 0.5;
                Use(Tone.Metal);
                for (int i = -1; i <= 1; i += 2) Box(centre + i * half * 0.8 - 0.1, centre + i * half * 0.8 + 0.1, v, v + 0.2, foot, foot + 0.7, Up | Left | Right);
                Use(Tone.Lamp);
                double w = half + 0.62, h = CoffeeCell * 2.5 + 0.47;
                for (int i = 0; i <= 12; i++)
                {
                    double x = centre - w + 2 * w * i / 12;
                    Bulb(At(x, y + h, v - 0.3), 0.13f);
                    Bulb(At(x, y - h, v - 0.3), 0.13f);
                }

                // The cup stands on the roof behind the board
                Vec3 at = At(side * 12.4, foot + 2.2, v + 2.4);
                Use(Tone.Cream);
                _b.Tube(at, at + new Vec3(0, 2.5f, 0), 1.1f, 1.55f, 10, true, false);
                _b.Tube(at + new Vec3(0, -0.25f, 0), at, 1.9f, 2.1f, 10, true, true);
                for (int i = 0; i < 5; i++)
                {
                    float a = -1.2f + i * 0.6f, b = a + 0.6f;
                    Vec3 p(float t) => at + new Vec3(side * (1.35f + 0.85f * MathF.Cos(t)), 1.3f + 0.8f * MathF.Sin(t), 0);
                    _b.Tube(p(a), p(b), 0.16f, 0.16f, 5, false, false);
                }
                Use(Tone.Log);
                _b.Plain(true).Tube(at + new Vec3(0, 2.3f, 0), at + new Vec3(0, 2.32f, 0), 1.45f, 1.45f, 10, false, true).Plain(false);
                Use(Tone.Red);
                _b.Tube(at + new Vec3(0, 0.9f, 0), at + new Vec3(0, 1.4f, 0), 1.29f, 1.38f, 10, false, false);
                Use(Tone.Snow);
                for (int i = -1; i <= 1; i++)
                {
                    Vec3 s0 = at + new Vec3(i * 0.7f, 2.5f, 0);
                    for (int k = 0; k < 3; k++)
                    {
                        Vec3 s1 = s0 + new Vec3(k % 2 == 0 ? 0.3f : -0.3f, 0.7f, 0);
                        _b.Tube(s0, s1, 0.17f - 0.04f * k, 0.13f - 0.04f * k, 5, false, k == 2);
                        s0 = s1;
                    }
                }
            }

            #endregion

            #region The snow bike shop

            private static readonly Tone[] BikeTones = { Tone.Red, Tone.Teal, Tone.Mustard };

            // A show window with a snow bike in it, side on, under a striped awning
            private void BikeWindow(int i)
            {
                int side = -_p.Side, way = -side;
                double face = side * LodgePlan.CourtHalf, bay = (LodgePlan.BikeShopV1 - LodgePlan.BikeShopV0 - 0.6) / 3;
                double a = LodgePlan.BikeShopV0 + 0.6 + i * bay + 0.35, b = a + bay - 0.7, mid = (a + b) * 0.5;
                double sill = F(a) + 0.45, top = F(b) + 3.05;
                Use(Tone.ShopLight);
                Panel(face, way, 0.14, a, b, sill, top);
                Use(Tone.Cream);
                Box(face, face + way * 0.75, a - 0.1, b + 0.1, F(b) - 0.2, sill, Up | Down | Top | (way > 0 ? Right : Left));
                Out(face, way, 0, 0.7, a - 0.15, a, sill, top + 0.15);
                Box(face, face + way * 0.7, b, b + 0.15, sill, top + 0.15, Sides | Top);
                Out(face, way, 0, 0.7, a - 0.15, b + 0.15, top, top + 0.18, true);
                Use(BikeTones[(i + 1) % 3]);
                Panel(face, way, 0.76, a + 0.1, b - 0.1, sill - 0.38, sill - 0.12);
                Bike(At(face + way * 0.42, sill, mid), 1.7f, BikeTones[i]);

                // The awning
                double y = top + 1.0, low = top + 0.35, reach = 1.5;
                int n = _light ? 4 : 8;
                double step = (b - a + 0.5) / n;
                var over = new Vec3(way * 0.65f, 1.5f, 0);
                for (int k = 0; k < n; k++)
                {
                    double v0 = a - 0.25 + k * step, v1 = v0 + step;
                    Use(k % 2 == 0 ? BikeTones[i] : Tone.Cream);
                    Quad(At(face, y, v0), At(face, y, v1), At(face + way * reach, low, v1), At(face + way * reach, low, v0), over);
                    Panel(face, way, reach, v0, v1, low - 0.24, low);
                }
                Use(BikeTones[i]);
                double e = a - 0.25, f = b + 0.25;
                Quad(At(face, y - 0.02, e), At(face, y - 0.02, f), At(face + way * reach, low - 0.02, f), At(face + way * reach, low - 0.02, e), over * -1f);
                Tri(At(face, y, e), At(face + way * reach, low, e), At(face, low - 0.1, e), new Vec3(0, 0, -1));
                Quad(At(face, low - 0.1, e), At(face + way * reach, low, e), At(face + way * reach, low - 0.24, e), At(face, low - 0.24, e), new Vec3(0, 0, -1));
            }

            // A little snow bike along the hill, its nose down it: two skis, a frame, a seat and bars
            private void Bike(Vec3 foot, float size, Tone tone, float roll = 0f)
            {
                _b.Push().Translate(foot.X, foot.Y, foot.Z).RotateZ(roll).Scale(size, size, size);
                Use(Tone.Mustard);
                for (int i = 0; i < 2; i++)
                {
                    float z = i == 0 ? -0.42f : 0.5f, half = i == 0 ? 0.42f : 0.34f;
                    _b.Push().Translate(0, 0.03f, z).Box(0.11f, 0.05f, half * 2f).Pop();
                    _b.Push().Translate(0, 0.075f, z + half + 0.08f).RotateX(-32f).Box(0.11f, 0.045f, 0.2f).Pop();
                }
                Use(tone);
                var crank = new Vec3(0, 0.3f, -0.05f);
                var seat = new Vec3(0, 0.72f, -0.24f);
                var head = new Vec3(0, 0.78f, 0.36f);
                float r = 0.036f;
                Tube(crank, seat, r, 5);
                Tube(crank, head, r, 5);
                Tube(new Vec3(0, 0.66f, -0.2f), head, r, 5);
                Tube(crank, new Vec3(0, 0.06f, -0.5f), r, 5);
                Tube(new Vec3(0, 0.66f, -0.2f), new Vec3(0, 0.06f, -0.5f), r, 5);
                Use(Tone.Metal);
                Tube(new Vec3(0, 0.06f, 0.52f), new Vec3(0, 1.02f, 0.27f), r, 5);
                Tube(new Vec3(-0.27f, 1.02f, 0.25f), new Vec3(0.27f, 1.02f, 0.25f), 0.03f, 4);
                _b.Push().Translate(0, 0.76f, -0.25f).Box(0.15f, 0.09f, 0.36f).Pop();
                _b.Pop();
            }

            // On the roof, over the ones up the hill of it: the words, the price, and a bike as big as a sled
            private void BikeShopSign()
            {
                const double v = LodgePlan.BikeShopV0;
                int side = -_p.Side;
                double roof = F(v) + LodgePlan.ShopTop + 0.7, centre = side * 12.6, y = F(555) + LodgePlan.ShopTop + 0.7 + 3.2;
                double half = PropArt.TextWidth(BikeWords, 0.24f) * 0.5 + 0.5, tall = 1.5;
                Use(Tone.Metal);
                for (int i = -1; i <= 1; i += 2) Box(centre + i * half * 0.8 - 0.1, centre + i * half * 0.8 + 0.1, v + 0.4, v + 0.6, roof - 0.3, y - tall, Up | Left | Right);
                Use(Tone.Cream);
                Box(centre - half - 0.14, centre + half + 0.14, v + 0.3, v + 0.5, y - tall - 0.14, y + tall + 0.14, Sides | Top | Under);
                Use(Tone.Red);
                Facing(v + 0.24, centre - half, centre + half, y - tall, y + tall);
                Use(Tone.Lamp);
                Words(BikeWords, 0.24f, centre, y + 0.55, v + 0.18, 0);
                Words(BikePriceWords, 0.15f, centre, y - 0.8, v + 0.18, 0);
                for (int i = 0; i <= (_light ? 5 : 10); i++)
                {
                    double x = centre - half + 2 * half * i / (_light ? 5 : 10);
                    Bulb(At(x, y + tall + 0.14, v + 0.24), 0.12f);
                    if (!_light) Bulb(At(x, y - tall - 0.14, v + 0.24), 0.12f);
                }
                _b.Push().Translate(X(side * 14.2), Y(y + tall), Z(v + 0.4)).RotateY(side * 62f);
                Bike(new Vec3(0, 0, 0), 2.6f, Tone.Teal);
                _b.Pop();
            }

            #endregion

            #region The way out

            private void ExitGate()
            {
                const double v = LodgePlan.ExitV;
                double floor = F(v);
                Use(Tone.Log);
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = side * (LodgePlan.CourtHalf + 0.15);
                    Box(x - 0.45, x + 0.45, v, v + 0.9, floor - 0.5, floor + 8.6, Sides | Top);
                    Quad(At(side * 9.9, floor + 4.9, v + 0.45), At(side * 9.9, floor + 5.7, v + 0.45), At(side * 7.6, floor + 7.4, v + 0.45), At(side * 6.8, floor + 7.4, v + 0.45), new Vec3(0, 0, -1));
                }
                Box(-10.9, 10.9, v + 0.05, v + 0.85, floor + 7.3, floor + 7.95, Sides | Top | Under);
                Use(Tone.Snow);
                Box(-11, 11, v - 0.05, v + 0.95, floor + 7.95, floor + 8.25, Sides | Top);
                Board(ExitWords, 0.2f, 0, floor + 6.35, v + 0.1, Tone.Green, Tone.Lamp, 0.35);
            }

            #endregion

            #region Trees and small things

            // An evergreen in tiers, each green below and snowy above
            private void Conifer(Vec3 foot, float height, float radius, int tiers, int sides)
            {
                float low = 0;
                for (int i = 0; i < tiers; i++)
                {
                    float top = i == tiers - 1 ? height : height * (0.2f + 0.8f * (i + 1.35f) / tiers);
                    float next = height * (i + 1f) / tiers * 0.86f, r = radius * (1f - low / height) * 1.08f, cap = low + (top - low) * 0.42f;
                    float mid = r * 0.6f;
                    Use(Tone.Evergreen);
                    _b.Tube(foot + new Vec3(0, low, 0), foot + new Vec3(0, cap, 0), r, mid, sides, false, false, 20f * i);
                    Use(Tone.Snow);
                    _b.Tube(foot + new Vec3(0, cap, 0), foot + new Vec3(0, top, 0), mid, 0f, sides, false, false, 0f);
                    low = next;
                }
            }

            private void PlanTree(LodgeTree t)
            {
                double y = _ground != null && t.Lift == 0 ? _ground(_p.CentreX + t.X, _p.StartZ + t.V) - _baseY : F(t.V) + t.Lift;
                Vec3 foot = At(t.X, y - 0.15, t.V);
                Use(Tone.Log);
                _b.Tube(foot, foot + new Vec3(0, (float)t.Height * 0.12f, 0), 0.3f, 0.24f, 4, false, false);
                Conifer(foot + new Vec3(0, (float)t.Height * 0.06f, 0), (float)t.Height * 0.94f, (float)(t.Height * LodgeLayout.CrownRadius), _light || Math.Abs(t.X) > LodgePlan.HalfWidth ? 2 : 3, 6);
            }

            // The crest's trees: seen from far off and close together, so two green tiers and a white tip
            private void CrestTrees(int from, int to)
            {
                int sides = _light ? 5 : 6;
                for (int i = from; i < to; i++)
                {
                    LodgeLayout.CrestTree t = _crest[i];
                    float h = (float)t.Height;
                    var foot = new Vec3((float)(t.X - _ox), _ground(t.X, t.Z) - 0.1f, (float)(t.Z - _oz));
                    float R(double share) => (float)LodgeLayout.Crown(t.Height, share * t.Height);
                    float turn = t.Variant * 17f;
                    _b.Push().Translate(foot.X, foot.Y, foot.Z).RotateY(turn);
                    Use(Tone.Evergreen);
                    if (_light)
                    {
                        _b.Tube(new Vec3(0, h * 0.015f, 0), new Vec3(0, h * 0.72f, 0), R(0.0151) * 1.1f, R(0.72) * 0.95f, sides, false, false);
                        Use(Tone.Snow);
                        _b.Tube(new Vec3(0, h * 0.70f, 0), new Vec3(0, h, 0), R(0.70) * 1.15f, 0f, sides, false, false);
                        _b.Pop();
                        continue;
                    }
                    _b.Tube(new Vec3(0, h * 0.015f, 0), new Vec3(0, h * 0.42f, 0), R(0.0151) * 1.1f, R(0.42) * 0.86f, sides, false, false);
                    _b.Tube(new Vec3(0, h * 0.40f, 0), new Vec3(0, h * 0.72f, 0), R(0.40) * 1.2f, R(0.72) * 0.9f, sides, false, false);
                    Use(Tone.Snow);
                    _b.Tube(new Vec3(0, h * 0.70f, 0), new Vec3(0, h, 0), R(0.70) * 1.15f, 0f, sides, false, false);
                    _b.Pop();
                }
            }

            private void Shrubs(LodgeSolid s)
            {
                double x = s.MidX + Math.Sign(s.MidX) * 0.28;
                for (double v = s.V0 + 0.9; v < s.V1 - 0.5; v += _light ? 2.8 : 2.1)
                {
                    float r = 0.38f + 0.1f * (float)(((int)(v * 10)) % 3) * 0.5f;
                    Conifer(At(x, s.TopAt(v) - 0.08, v), 1.15f + r, r, 1, 5);
                }
            }

            // Strings of lights from side to side over the open halls and the first courtyard's fire, and none before the coffee bar's sign
            private void Garlands()
            {
                for (double v = 158; v < LodgePlan.LowerHallEnd - 4; v += 17)
                {
                    if (v > 288 && v < 356) continue;
                    double at = v;
                    May(at, at, () => Garland(-LodgePlan.HallHalf, LodgePlan.HallHalf, at, F(at) + 6.4, 1.1, 8));
                }
                for (int i = 0; i < 2; i++)
                {
                    double at = 318 + i * 11;
                    May(at, at, () => Garland(-13, 13, at, F(319) + 3.7, 0.6, 9));
                }
            }

            private void Garland(double x0, double x1, double v, double y, double sag, int n)
            {
                Vec3 last = At(x0, y, v);
                for (int i = 1; i <= n; i++)
                {
                    double t = (double)i / n;
                    Vec3 to = At(x0 + (x1 - x0) * t, y - sag * 4 * t * (1 - t), v);
                    Use(Tone.Metal);
                    Tube(last, to, 0.022f, 3);
                    if (i < n)
                    {
                        Use(i % 3 == 0 ? Tone.Red : Tone.Lamp);
                        if (i % 3 == 0) Use(Tone.Fire);
                        Bulb(to + new Vec3(0, -0.16f, 0), 0.16f);
                    }
                    last = to;
                }
                // The poles it hangs from stand on the walls
                Use(Tone.Metal);
                for (int side = 0; side < 2; side++)
                {
                    double x = side == 0 ? x0 : x1;
                    Tube(At(x, y - 2.2, v), At(x, y + 0.1, v), 0.05f, 4);
                }
            }

            private void Prop(LodgeProp q)
            {
                double y = F(q.V) + q.Lift;
                switch (q.Kind)
                {
                    case LodgePropKind.LampPost:
                        Use(Tone.Metal);
                        _b.Tube(At(q.X, y - 0.3, q.V), At(q.X, y + 3.2, q.V), 0.11f, 0.07f, 6, false, false);
                        Box(q.X - 0.32, q.X + 0.32, q.V - 0.32, q.V + 0.32, y + 3.85, y + 3.95, Sides | Under);
                        Use(Tone.Lamp);
                        Box(q.X - 0.24, q.X + 0.24, q.V - 0.24, q.V + 0.24, y + 3.2, y + 3.85, Sides | Under);
                        Use(Tone.Snow);
                        Box(q.X - 0.34, q.X + 0.34, q.V - 0.34, q.V + 0.34, y + 3.95, y + 4.1, Sides | Top);
                        break;

                    case LodgePropKind.Flag:
                        Use(Tone.Metal);
                        _b.Tube(At(q.X, y - 0.3, q.V), At(q.X, y + 7, q.V), 0.09f, 0.05f, 5, false, false);
                        Use(Awning[q.Variant % Awning.Length]);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Quad(At(q.X, y + 6.9, q.V), At(q.X + 1.1, y + 6.8, q.V - 0.25), At(q.X + 1.1, y + 5.6, q.V - 0.25), At(q.X, y + 5.7, q.V), new Vec3(0, 0, side));
                            Quad(At(q.X + 1.1, y + 6.8, q.V - 0.25), At(q.X + 2.3, y + 6.7, q.V + 0.1), At(q.X + 2.3, y + 5.5, q.V + 0.1), At(q.X + 1.1, y + 5.6, q.V - 0.25), new Vec3(0, 0, side));
                        }
                        break;

                    case LodgePropKind.SkiRack:
                        Use(Tone.Log);
                        Box(q.X - 0.1, q.X + 0.1, q.V - 2.2, q.V + 2.2, y + 0.95, y + 1.1, Sides | Top | Under);
                        for (int i = -1; i <= 1; i += 2) Box(q.X - 0.1, q.X + 0.1, q.V + i * 2.1 - 0.08, q.V + i * 2.1 + 0.08, y - 0.3, y + 1, Sides);
                        for (int i = 0; i < 6; i++)
                        {
                            Use(Awning[i % Awning.Length]);
                            double v = q.V - 1.8 + i * 0.7, x = q.X + q.Out * 0.2;
                            Box(x - 0.05, x + 0.05, v - 0.14, v - 0.02, y - 0.1, y + 1.9, Sides | Top);
                            Box(x - 0.05, x + 0.05, v + 0.02, v + 0.14, y - 0.1, y + 1.9, Sides | Top);
                        }
                        break;

                    case LodgePropKind.HotTub:
                        Vec3 at = At(q.X, y - 0.3, q.V);
                        Use(Tone.Plank);
                        _b.Tube(at, at + new Vec3(0, 1.3f, 0), 1.45f, 1.45f, 10, false, false);
                        Use(Tone.Log);
                        _b.Tube(at + new Vec3(0, 1.25f, 0), at + new Vec3(0, 1.36f, 0), 1.55f, 1.55f, 10, false, true);
                        Use(Tone.Teal);
                        _b.Tube(at + new Vec3(0, 1.36f, 0), at + new Vec3(0, 1.39f, 0), 1.3f, 1.3f, 10, false, true);
                        Use(Tone.Snow);
                        for (int i = 0; i < 4; i++) _b.Push().Translate(at.X + 0.6f * MathF.Cos(i * 1.9f), at.Y + 1.7f + 0.35f * i, at.Z + 0.6f * MathF.Sin(i * 1.9f)).Ball(0.3f - 0.04f * i, 0).Pop();
                        break;

                    case LodgePropKind.Firewood:
                        for (int row = 0; row < 3; row++)
                        {
                            for (int i = 0; i < 5 - row; i++)
                            {
                                Vec3 a = At(q.X + q.Out * 0.05, y + 0.1 + row * 0.33, q.V + (i + row * 0.5) * 0.38), b = At(q.X + q.Out * 0.9, y + 0.1 + row * 0.33, q.V + (i + row * 0.5) * 0.38);
                                Use(Tone.Log);
                                _b.Tube(a, b, 0.19f, 0.19f, 5, false, false);
                                Use(Tone.Plank);
                                _b.Tube(b, b + new Vec3(q.Out * 0.01f, 0, 0), 0.19f, 0.19f, 5, false, true);
                            }
                        }
                        break;
                }
            }

            #endregion
        }
    }
}
