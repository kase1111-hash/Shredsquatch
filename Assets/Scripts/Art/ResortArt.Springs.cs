using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.ResortKit;

namespace Shredsquatch.Art
{
    // What a chunk has to itself: the shops' boards, the hot springs and all the small things
    public static partial class ResortArt
    {
        private const float PoolHalf = (float)HotSpringLayout.Width * 0.5f, PoolEnd = (float)HotSpringLayout.Length * 0.5f, PoolStep = (float)HotSpringLayout.StepLength;
        private const float PoolCorner = (float)HotSpringLayout.Corner, WaterLift = (float)HotSpringLayout.WaterLift;
        private const float BathHalf = (float)ResortLayout.BathWidth * 0.5f, BathLong = (float)(ResortLayout.BathRamp + ResortLayout.BathBody), BathLow = (float)ResortLayout.BathLow;
        private const float KickHalf = (float)ResortLayout.KickerWidth * 0.5f, KickLong = (float)ResortLayout.KickerLength, KickTall = (float)ResortLayout.KickerHeight, KickToe = 1.5f;

        /// <summary>
        /// All of a chunk's items but the blocks (BlockBuild) on their way, some a frame, in the space of a chunk whose middle is at course
        /// (originX, originZ); ground gives the snow's height there at a course x and z.
        /// </summary>
        public sealed class PropsBuild
        {
            // A step goes on to the next thing until it has made this many triangles
            private const int StepTriangles = 700;

            private readonly int _seed;
            private readonly List<ResortItem> _items;
            private readonly double _originX, _originZ;
            private readonly Func<double, double, float> _ground;
            private readonly bool _light;
            private int _next;

            public readonly ArtModel Model = new ArtModel { Name = "Resort/Props" };

            public PropsBuild(int seed, List<ResortItem> items, double originX, double originZ, Func<double, double, float> ground, bool light)
            {
                _seed = seed;
                _items = items;
                _originX = originX;
                _originZ = originZ;
                _ground = ground;
                _light = light;
            }

            public bool Done => _next >= _items.Count;

            public void Step()
            {
                for (int made = 0; made < StepTriangles && !Done;)
                {
                    ResortItem o = _items[_next++];
                    if (o.Kind == ResortItemKind.Street || o.Kind == ResortItemKind.Signal) continue;
                    var k = new ResortKit(Model.Name);
                    k.B.Push().Translate((float)(o.X - _originX), _ground(o.X, o.Z), (float)(o.Z - _originZ));
                    Draw(k, _seed, o, _light);
                    k.B.Pop();
                    ArtModel piece = k.Build();
                    made += piece.TriangleCount;
                    ResortSheet.Append(Model, piece);
                }
            }
        }

        /// <summary>All of them at once (PropsBuild).</summary>
        public static ArtModel BuildProps(int seed, List<ResortItem> items, double originX, double originZ, Func<double, double, float> ground, bool light)
        {
            var build = new PropsBuild(seed, items, originX, originZ, ground, light);
            while (!build.Done) build.Step();
            return build.Model;
        }

        private static void Draw(ResortKit k, int seed, in ResortItem o, bool light)
        {
            switch (o.Kind)
            {
                case ResortItemKind.Apartments: NameBoards(k, seed, o, ResortLayout.WingSteps, 2); break;
                case ResortItemKind.Chalet: NameBoards(k, seed, o, ResortLayout.ChaletShops, 1); break;
                case ResortItemKind.Pool: Pool(k, o, light); break;
                case ResortItemKind.BathHouse: BathHouse(k, light); break;
                case ResortItemKind.FirePit: FirePit(k, light); break;
                case ResortItemKind.Tree: Fir(k, o.Look, light); break;
                case ResortItemKind.Flags: Flags(k, o, light); break;
                case ResortItemKind.Gate: Gate(k, light); break;
                case ResortItemKind.Kicker: Kicker(k, light); break;
                case ResortItemKind.HandRail: HandRail(k, light); break;
            }
        }

        // The names of a house's shops on boards square to the street, to be read from up the hill (and from below it)
        private static void NameBoards(ResortKit k, int seed, in ResortItem house, int steps, int every)
        {
            float front = -house.Side * (float)house.Width * 0.5f, step = (float)house.Length / steps;
            for (int i = 0; i < steps; i += every)
            {
                float z = (float)-house.Length * 0.5f + (i + 0.5f) * step, x = front - house.Side * (BoardOut + BoardWide * 0.5f);
                ResortSheet.Piece name = ResortSheet.OfName(ResortWords.ShopOf(ResortLayout.ShopOf(seed, house, i)));
                for (int way = -1; way <= 1; way += 2)
                {
                    k.Picture(new Face(P(x, Ground(z) + BoardY, z + way * 0.06f), P(0f, 0f, way)), -BoardWide * 0.5f, 0f, BoardWide * 0.5f, BoardTall, name);
                }
            }
        }

        #region The hot springs

        // Half the water's width at z from its middle: the corners are cut
        private static float HalfAt(float z) => PoolHalf - Math.Max(0f, PoolCorner - (PoolEnd - Math.Abs(z)));

        private static float Level(int step) => Ground(-PoolEnd + step * PoolStep) + WaterLift;

        private static void Pool(ResortKit k, in ResortItem o, bool light)
        {
            var random = new ArtRandom(o.Street * 97 + o.Block * 13 + o.Index * 5 + o.Cycle * 31 + 7);
            for (int s = 0; s < HotSpringLayout.Steps; s++)
            {
                float z0 = -PoolEnd + s * PoolStep, z1 = z0 + PoolStep, y = Level(s);
                Water(k, ResortInk.Water, z0, z1, y, 0f);
                // Deeper in the middle
                k.Ink(ResortInk.WaterDeep);
                float h0 = HalfAt(z0 + 0.5f) - 1.3f, h1 = HalfAt(z1 - 0.45f) - 1.3f;
                k.Quad(P(-h0, y + 0.012f, z0 + 0.45f), P(h0, y + 0.012f, z0 + 0.45f), P(h1, y + 0.012f, z1 - 0.45f), P(-h1, y + 0.012f, z1 - 0.45f), Vec3.Up);

                // Over the edge into the next one, or into the stones: a fall of white water
                float next = s + 1 < HotSpringLayout.Steps ? Level(s + 1) : Ground(z1) - 0.2f, half = HalfAt(z1);
                k.Ink(ResortInk.Foam);
                k.Quad(P(-half, y, z1), P(half, y, z1), P(half, next, z1 + 0.12f), P(-half, next, z1 + 0.12f), P(0f, 0.2f, 1f));
                k.Quad(P(-half, y + 0.016f, z1 - 0.22f), P(half, y + 0.016f, z1 - 0.22f), P(half, y + 0.016f, z1), P(-half, y + 0.016f, z1), Vec3.Up);
                if (s + 1 < HotSpringLayout.Steps)
                {
                    k.Quad(P(-half, next + 0.016f, z1 + 0.1f), P(half, next + 0.016f, z1 + 0.1f), P(half, next + 0.016f, z1 + 0.42f), P(-half, next + 0.016f, z1 + 0.42f), Vec3.Up);
                }
            }

            // The stones round it, bigger down the hill, snow on them; a gap in the middle of the top and bottom
            int stones = light ? 10 : 17;
            for (int i = 0; i < stones; i++)
            {
                RimAt((i + 0.3f * random.Next()) / stones, out float x, out float z);
                if (Math.Abs(x) < 1.9f && Math.Abs(z) > PoolEnd - 0.5f) continue;
                float size = random.Range(light ? 1.6f : 1.3f, light ? 2.1f : 1.8f), tall = random.Range(0.5f, 0.85f), y = Ground(z);
                k.Ink(i % 3 == 0 ? ResortInk.StoneDark : i % 3 == 1 ? ResortInk.Stone : ResortInk.StoneLight);
                float turn = random.Range(0f, 90f);
                k.B.Push().Translate(x, y - 0.25f, z).RotateY(turn).Tube(Vec3.Zero, P(0f, tall + 0.1f, 0f), size * 0.62f, size * 0.42f, 4, false, false).Pop();
                k.Ink(ResortInk.Snow);
                k.B.Push().Translate(x, y + tall - 0.16f, z).RotateY(turn).Cone(size * 0.46f, 0f, 0.26f, 4, false).Pop();
            }

            // Lanterns on posts at its four corners: where the water is, by night
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= (light ? -1 : 1); end += 2)
                {
                    float x = side * (PoolHalf + 0.5f), z = end * (PoolEnd - 0.4f), y = Ground(z);
                    k.Ink(ResortInk.DarkBrown);
                    k.B.Tube(P(x, y - 0.2f, z), P(x, y + 1.4f, z), 0.1f, 0.1f, 3, false, false);
                    k.Lantern(x, y + 1.6f, z, 0.36f, ResortInk.Amber, false);
                }
            }

            // A deck along the side away from the middle of the court, with towels
            int out_ = o.X - ResortLayout.StreetX(o.Street) - ResortLayout.SpringD > 0 ? 1 : -1;
            float d0 = out_ * (PoolHalf + 0.95f), d1 = out_ * (PoolHalf + 2.25f);
            var deck = new Face(P((d0 + d1) * 0.5f, Ground(-4.4f) + 0.16f, -4.4f), P(1f, 0f, 0f), P(0f, Ground(8.8f), 8.8f));
            k.Picture(deck, -0.65f, 0f, 0.65f, 1f, ResortTile.DeckBoards);
            k.Ink(ResortInk.DarkBrown);
            k.Quad(P(d0, Ground(-4.4f) - 0.1f, -4.4f), P(d0, Ground(-4.4f) + 0.16f, -4.4f), P(d0, Ground(4.4f) + 0.16f, 4.4f), P(d0, Ground(4.4f) - 0.1f, 4.4f), P(-out_, 0f, 0f));
            ResortInk[] towels = { ResortInk.Red, ResortInk.Yellow, ResortInk.Pink, ResortInk.Sky };
            for (int i = 0; i < (light ? 1 : 2); i++)
            {
                float z = -2.6f + i * 3.4f, x = (d0 + d1) * 0.5f;
                k.Ink(towels[(i + o.Look) & 3]);
                k.Quad(P(x - 0.35f, Ground(z) + 0.19f, z), P(x + 0.35f, Ground(z) + 0.19f, z), P(x + 0.35f, Ground(z + 1.5f) + 0.19f, z + 1.5f), P(x - 0.35f, Ground(z + 1.5f) + 0.19f, z + 1.5f), Vec3.Up);
            }

            // What floats about in it
            Duck(k, random.Range(-2f, 2f), Level(1), -PoolEnd + PoolStep * 1.5f, random.Range(0f, 360f), 0.24f);
            if (o.Look == 3) Duck(k, 1.1f, Level(2) - 0.06f, -PoolEnd + PoolStep * 2.5f, 200f, 0.85f);
            
            if (o.Look == 1) Ring(k, -1.2f, Level(2) + 0.1f, -PoolEnd + PoolStep * 2.45f, light);
            if (o.Look == 2)
            {
                // A tray with cocoa on it, adrift
                float y = Level(2) + 0.05f, z = -PoolEnd + PoolStep * 2.4f;
                k.Block(ResortInk.Honey, 0.6f, y - 0.05f, z - 0.35f, 1.6f, y + 0.06f, z + 0.35f);
                k.Block(ResortInk.Red, 0.8f, y + 0.06f, z - 0.12f, 0.98f, y + 0.3f, z + 0.08f);
                k.Block(ResortInk.White, 1.2f, y + 0.06f, z - 0.05f, 1.38f, y + 0.3f, z + 0.15f);
            }
        }

        // One step's water: its corners cut where the pool's are
        private static void Water(ResortKit k, ResortInk ink, float z0, float z1, float y, float inset)
        {
            k.Ink(ink);
            float bend = z0 < -PoolEnd + PoolCorner ? -PoolEnd + PoolCorner : z1 > PoolEnd - PoolCorner ? PoolEnd - PoolCorner : z1;
            for (float a = z0; a < z1 - 0.01f;)
            {
                float b = a < bend - 0.01f ? Math.Min(bend, z1) : z1, h0 = HalfAt(a) - inset, h1 = HalfAt(b) - inset;
                k.Quad(P(-h0, y, a), P(h0, y, a), P(h1, y, b), P(-h1, y, b), Vec3.Up);
                a = b;
            }
        }

        // A place t of the way round the middle of the ring of stones
        private static void RimAt(float t, out float x, out float z)
        {
            const float Out = (float)HotSpringLayout.Rim * 0.5f + 0.05f, Straight = (PoolHalf - PoolCorner) * 2f, Down = (PoolEnd - PoolCorner) * 2f, Cut = PoolCorner * 1.41421f;
            float at = t * 2f * (Straight + Down + 2f * Cut);
            float side = 1f;
            if (at >= Straight + Down + 2f * Cut)
            {
                at -= Straight + Down + 2f * Cut;
                side = -1f;
            }
            // From the top left along the top, down the cut, down the side, in along the lower cut
            if (at < Straight)
            {
                x = -Straight * 0.5f + at;
                z = -PoolEnd - Out;
            }
            else if (at < Straight + Cut)
            {
                float u = (at - Straight) / Cut;
                x = Straight * 0.5f + u * PoolCorner + Out * 0.7f;
                z = -PoolEnd + u * PoolCorner - Out * 0.7f;
            }
            else if (at < Straight + Cut + Down)
            {
                x = PoolHalf + Out;
                z = -PoolEnd + PoolCorner + at - Straight - Cut;
            }
            else
            {
                float u = (at - Straight - Cut - Down) / Cut;
                x = PoolHalf - u * PoolCorner + Out * 0.7f;
                z = PoolEnd - PoolCorner + u * PoolCorner + Out * 0.7f;
            }
            x *= side;
            z *= side;
        }

        // A rubber duck, size its body's radius
        private static void Duck(ResortKit k, float x, float y, float z, float turn, float size)
        {
            k.B.Push().Translate(x, y, z).RotateY(turn).Scale(size);
            k.Ink(ResortInk.Yellow);
            bool small = size < 0.3f;
            if (small)
            {
                k.B.Push().Scale(1f, 1f, 1.3f).Cone(0.95f, 0.7f, 0.95f, 5, false).Pop();
                k.B.Push().Translate(0f, 0.85f, 0.62f).TaperedBox(0.75f, 0.75f, 1.15f, 0.95f, 0.95f).Pop();
            }
            else
            {
                k.B.Push().Translate(0f, 0.35f, 0f).Scale(0.95f, 0.75f, 1.25f).Ball(1f, 0).Pop();
                k.B.Push().Translate(0f, 1.45f, 0.62f).Ball(0.62f, 0).Pop();
            }
            k.B.Tube(P(0f, 0.6f, -0.85f), P(0f, 1.15f, -1.55f), 0.5f, 0f, 3, false, false);
            k.Ink(ResortInk.Orange);
            k.B.Push().Translate(0f, 1.32f, 1.25f).Scale(1f, 0.45f, 1f).Tube(P(0f, 0f, -0.2f), P(0f, 0f, 0.4f), 0.4f, 0.16f, 4, false, true).Pop();
            k.Ink(ResortInk.Charcoal);
            for (int side = -1; side <= 1 && !small; side += 2) k.B.Push().Translate(side * 0.42f, 1.62f, 1.02f).Box(0.16f, 0.2f, 0.12f).Pop();
            k.B.Pop();
        }

        // A swimming ring in two colours
        private static void Ring(ResortKit k, float x, float y, float z, bool light)
        {
            int pieces = light ? 6 : 8;
            for (int i = 0; i < pieces; i++)
            {
                float a = i * 2f * MathF.PI / pieces, b = (i + 1) * 2f * MathF.PI / pieces;
                k.Ink(i % 2 == 0 ? ResortInk.Pink : ResortInk.White);
                k.B.Tube(P(x + 0.55f * MathF.Cos(a), y, z + 0.55f * MathF.Sin(a)), P(x + 0.55f * MathF.Cos(b), y, z + 0.55f * MathF.Sin(b)), 0.2f, 0.2f, 4, false, false);
            }
        }

        #endregion

        #region The changing rooms and the kicker

        /// <summary>
        /// What is ridden of the changing rooms, as three corners at a time in its own space (its origin on the snow in its
        /// middle, +Z down the hill): the snow bank with its sloping sides, and the level roof.
        /// </summary>
        public static void BathDeck(List<Vec3> output)
        {
            float z0 = -BathLong * 0.5f, lip = z0 + (float)ResortLayout.BathRamp, end = BathLong * 0.5f, top = Ground(lip) + BathLow, toe = 1.6f;
            Vec3 a = P(-BathHalf - 0.4f, Ground(z0) - 0.1f, z0), b = P(BathHalf + 0.4f, Ground(z0) - 0.1f, z0), c = P(BathHalf, top, lip), d = P(-BathHalf, top, lip);
            Corners(output, a, b, c, d);
            Corners(output, d, c, P(BathHalf, top, end), P(-BathHalf, top, end));
            // The bank's sides run out on to the snow
            Vec3 e = P(BathHalf + toe, Ground(lip) - 0.15f, lip), f = P(-BathHalf - toe, Ground(lip) - 0.15f, lip);
            output.Add(b);
            output.Add(e);
            output.Add(c);
            output.Add(a);
            output.Add(f);
            output.Add(d);
        }

        /// <summary>The changing rooms' roof over the snow in their middle (m).</summary>
        public static float BathRoofY => Ground(-BathLong * 0.5f + (float)ResortLayout.BathRamp) + BathLow;

        /// <summary>The same of a kicker.</summary>
        public static void KickerDeck(List<Vec3> output)
        {
            float z0 = -KickLong * 0.5f, z1 = KickLong * 0.5f;
            // Steeper toward the lip
            float bend = z0 + KickLong * 0.5f, y1 = Ground(bend) + KickTall * 0.34f, y2 = Ground(z1) + KickTall;
            Corners(output, P(-KickHalf, Ground(z0) - 0.06f, z0), P(KickHalf, Ground(z0) - 0.06f, z0), P(KickHalf, y1, bend), P(-KickHalf, y1, bend));
            Corners(output, P(-KickHalf, y1, bend), P(KickHalf, y1, bend), P(KickHalf, y2, z1), P(-KickHalf, y2, z1));
            // Its sides run out on to the snow: nothing to run into for whoever comes across it
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 a = P(side * KickHalf, Ground(z0) - 0.06f, z0), b = P(side * KickHalf, y1, bend), c = P(side * KickHalf, y2, z1), toe = P(side * (KickHalf + KickToe), Ground(z1) - 0.1f, z1);
                output.Add(a);
                output.Add(b);
                output.Add(toe);
                output.Add(b);
                output.Add(c);
                output.Add(toe);
            }
        }

        /// <summary>How steeply a kicker's lip rises, degrees over level.</summary>
        public static float KickerAngle => MathF.Atan2(KickTall * 0.66f - Slope * KickLong * 0.5f, KickLong * 0.5f) * 180f / MathF.PI;

        private static void Corners(List<Vec3> output, Vec3 a, Vec3 b, Vec3 c, Vec3 d)
        {
            output.Add(a);
            output.Add(b);
            output.Add(c);
            output.Add(a);
            output.Add(c);
            output.Add(d);
        }

        private static readonly List<Vec3> _deck = new List<Vec3>();

        private static void Deck(ResortKit k, Action<List<Vec3>> deck)
        {
            _deck.Clear();
            deck(_deck);
            k.Ink(ResortInk.Snow);
            for (int i = 0; i + 2 < _deck.Count; i += 3) k.B.Triangle(_deck[i], _deck[i + 1], _deck[i + 2], Vec3.Up);
        }

        private static void BathHouse(ResortKit k, bool light)
        {
            float lip = -BathLong * 0.5f + (float)ResortLayout.BathRamp, end = BathLong * 0.5f, top = Ground(lip) + BathLow, foot = Ground(end) - 0.5f;
            Deck(k, BathDeck);
            for (int side = -1; side <= 1; side += 2)
            {
                var f = new Face(P(side * (BathHalf - 0.3f), 0f, (lip + end) * 0.5f), P(side, 0f, 0f));
                float half = (end - lip) * 0.5f;
                k.Picture(f, -half, foot, 0f, top - 0.3f, ResortTile.Planks);
                k.Picture(f, 0f, foot, half, top - 0.3f, ResortTile.Planks);
                // The edge of the snow on the roof, and bulbs along it to steer by
                var edge = new Face(P(side * BathHalf, 0f, (lip + end) * 0.5f), P(side, 0f, 0f));
                k.Rect(edge, -half, top - 0.42f, half, top, ResortInk.SnowShade);
                k.Ink(ResortInk.DarkBrown);
                k.Quad(P(side * BathHalf, top - 0.42f, lip), P(side * BathHalf, top - 0.42f, end), P(side * (BathHalf - 0.3f), top - 0.42f, end), P(side * (BathHalf - 0.3f), top - 0.42f, lip), P(0f, -1f, 0f));
                int bulbs = light ? 4 : 9;
                for (int i = 0; i < bulbs; i++)
                {
                    k.Ink(i % 2 == 0 ? ResortInk.Amber : ResortInk.BulbRed);
                    k.B.Push().Translate(side * (BathHalf + 0.04f), top - 0.5f, lip + 0.5f + i * (end - lip - 1f) / (bulbs - 1)).Box(0.18f, 0.24f, 0.18f).Pop();
                }
                float u = side * 4.6f;
                k.Picture(f, u - 1.5f, top - 2.1f, u + 1.5f, top - 0.8f, ResortTile.DuckWindow, 0.05f);
                Flag(k, side * (BathHalf + 0.6f), Ground(-BathLong * 0.5f) + 0.2f, -BathLong * 0.5f, 2.6f, ResortInk.Orange);
            }
            // The end over the water: two doors and a lamp, and the edge everybody goes off
            var down = new Face(P(0f, 0f, end - 0.3f), P(0f, 0f, 1f));
            k.Picture(down, -BathHalf + 0.3f, foot, 0f, top - 0.4f, ResortTile.Planks);
            k.Picture(down, 0f, foot, BathHalf - 0.3f, top - 0.4f, ResortTile.Planks);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Rect(down, side * 1.9f - 0.6f, Ground(end), side * 1.9f + 0.6f, Ground(end) + 2.2f, side < 0 ? ResortInk.Teal : ResortInk.Orange, 0.05f);
                Disc(k, down, side * 1.9f, Ground(end) + 1.5f, 0.28f, ResortInk.Lamp, 0.08f, 8);
            }
            k.Lantern(0f, Ground(end) + 2.3f, end - 0.1f, 0.36f);
            var over = new Face(P(0f, 0f, end), P(0f, 0f, 1f));
            k.Rect(over, -BathHalf, top - 0.42f, BathHalf, top, ResortInk.SnowShade);
            // The takeoff's stripe, as a kicker's
            for (int i = 0; i < 8; i++)
            {
                k.Ink(i % 2 == 0 ? ResortInk.Orange : ResortInk.White);
                k.Quad(P(-BathHalf + i, top + 0.03f, end - 0.45f), P(-BathHalf + i + 1f, top + 0.03f, end - 0.45f), P(-BathHalf + i + 1f, top + 0.03f, end), P(-BathHalf + i, top + 0.03f, end), Vec3.Up);
            }
        }

        private static void Kicker(ResortKit k, bool light)
        {
            float z0 = -KickLong * 0.5f, z1 = KickLong * 0.5f, top = Ground(z1) + KickTall;
            Deck(k, KickerDeck);
            // Little evergreens down both edges, and boards across the end it is packed behind
            int firs = light ? 2 : 4;
            for (int side = -1; side <= 1; side += 2)
            {
                k.Ink(ResortInk.Green);
                for (int i = 0; i < firs; i++)
                {
                    float z = z0 + 1.2f + i * (KickLong - 1.6f) / (firs - 1), up = (z - z0) / KickLong;
                    k.B.Push().Translate(side * (KickHalf + 0.25f), Ground(z) + KickTall * up * up * 0.8f - 0.05f, z).Cone(0.3f, 0f, 0.85f, 5, false).Pop();
                }
            }
            k.Ink(ResortInk.Deck);
            k.Quad(P(-KickHalf - KickToe, Ground(z1) - 0.1f, z1), P(-KickHalf, top - 0.06f, z1), P(KickHalf, top - 0.06f, z1), P(KickHalf + KickToe, Ground(z1) - 0.1f, z1), P(0f, 0f, 1f));
            for (int i = 0; i < 6; i++)
            {
                float w = KickHalf / 3f, x = -KickHalf + i * w;
                k.Ink(i % 2 == 0 ? ResortInk.Orange : ResortInk.White);
                k.Quad(P(x, top - 0.08f, z1 - 0.4f), P(x + w, top - 0.08f, z1 - 0.4f), P(x + w, top + 0.03f, z1), P(x, top + 0.03f, z1), Vec3.Up);
            }
        }

        private static void HandRail(ResortKit k, bool light)
        {
            float half = (float)ResortLayout.RailLength * 0.5f, high = (float)RailLineLooks.Height(RailLineLook.Handrail);
            k.Ink(ResortInk.Orange);
            k.B.Tube(P(0f, Ground(-half) + high, -half), P(0f, Ground(half) + high, half), 0.09f, 0.09f, 4);
            k.Ink(ResortInk.Charcoal);
            k.B.Tube(P(0f, Ground(-half) + high * 0.5f, -half), P(0f, Ground(half) + high * 0.5f, half), 0.05f, 0.05f, 3, false, false);
            for (int i = 0; i <= 4; i++)
            {
                float z = -half + 0.2f + i * (half * 2f - 0.4f) / 4f;
                k.B.Tube(P(0f, Ground(z) - 0.3f, z), P(0f, Ground(z) + high, z), 0.08f, 0.08f, 3, false, false);
            }
        }

        #endregion

        #region Fires, trees, flags, the gate

        private static void FirePit(ResortKit k, bool light)
        {
            const int sides = 6;
            float radius = (float)ResortLayout.FirePitSize * 0.5f;
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2f * MathF.PI / sides, x = MathF.Cos(a) * (radius - 0.18f), z = MathF.Sin(a) * (radius - 0.18f);
                k.Ink(i % 3 == 0 ? ResortInk.StoneLight : i % 3 == 1 ? ResortInk.Stone : ResortInk.StoneDark);
                k.B.Push().Translate(x, Ground(z) - 0.2f, z).RotateY(-a * 180f / MathF.PI).TaperedBox(0.42f, 0.95f, 0.72f, 0.34f, 0.8f).Pop();
            }
            k.Ink(ResortInk.Ember);
            k.B.Push().Translate(0f, 0.22f, 0f).Cone(radius - 0.3f, 0.2f, 0.16f, 6, false).Pop();
            k.Ink(ResortInk.Brown);
            for (int i = 0; i < (light ? 1 : 2); i++) k.B.Push().Translate(0f, 0.42f, 0f).RotateY(i * 80f + 15f).RotateX(24f).Box(0.14f, 0.14f, 1.15f).Pop();
            (float X, float Z, float R, float H, ResortInk Ink)[] flames = { (0f, 0f, 0.36f, 1.25f, ResortInk.Flame), (0.22f, 0.12f, 0.22f, 0.8f, ResortInk.Ember), (-0.2f, 0.16f, 0.22f, 0.95f, ResortInk.Amber), (0.02f, -0.24f, 0.2f, 0.7f, ResortInk.Lamp) };
            foreach (var f in flames)
            {
                k.Ink(f.Ink);
                k.B.Push().Translate(f.X, 0.35f, f.Z).Cone(f.R, 0f, f.H, 5, false).Pop();
            }
        }

        private static void Fir(ResortKit k, int look, bool light)
        {
            float tall = look == 0 ? 9f : 6.4f;
            int tiers = light ? 3 : 4, sides = light ? 5 : 6;
            k.Ink(ResortInk.DarkBrown);
            k.B.Tube(P(0f, -0.4f, 0f), P(0f, tall * 0.22f, 0f), 0.26f, 0.22f, 5, false, false);
            ResortInk[] bulbs = { ResortInk.Amber, ResortInk.BulbRed, ResortInk.BulbBlue, ResortInk.BulbGreen };
            for (int t = 0; t < tiers; t++)
            {
                float y = tall * (0.16f + (light ? 0.26f : 0.2f) * t), r = tall * (0.27f - (light ? 0.07f : 0.052f) * t), h = tall * (light ? 0.4f : 0.32f);
                k.Ink(t % 2 == 0 ? ResortInk.Pine : ResortInk.Green);
                k.B.Push().Translate(0f, y, 0f).RotateY(t * 19f).Cone(r, 0f, h, sides, false).Pop();
                k.Ink(ResortInk.Snow);
                k.B.Push().Translate(0f, y + h * 0.5f, 0f).RotateY(t * 19f).Cone(r * 0.53f, 0f, h * 0.53f, sides, false).Pop();
                int count = light ? 2 : 4;
                for (int i = 0; i < count; i++)
                {
                    float a = (i + t * 0.37f) * 2f * MathF.PI / count;
                    k.Ink(bulbs[(i + t) & 3]);
                    k.B.Push().Translate(MathF.Cos(a) * r * 0.9f, y + h * 0.08f, MathF.Sin(a) * r * 0.9f).Tube(P(0f, -0.17f, 0f), P(0f, 0.16f, 0f), 0.2f, 0f, 4, false, false).Pop();
                }
            }
            k.Ink(ResortInk.Lamp);
            k.B.Push().Translate(0f, tall * 1.08f, 0f).Box(0.4f, 0.55f, 0.4f).Pop();
        }

        private static void Flags(ResortKit k, in ResortItem o, bool light)
        {
            ResortInk[] inks = { ResortInk.Teal, ResortInk.Orange, ResortInk.Pink, ResortInk.Yellow, ResortInk.Purple, ResortInk.Sky };
            for (int p = 0; p < ResortLayout.FlagPoles; p++)
            {
                float x = (p - (ResortLayout.FlagPoles - 1) * 0.5f) * (float)o.Width / (ResortLayout.FlagPoles - 1), tall = 8f + (p == 1 ? 1f : 0f);
                k.Ink(ResortInk.White);
                k.B.Tube(P(x, -0.4f, 0f), P(x, tall, 0f), 0.11f, 0.07f, light ? 4 : 6, false, false);
                k.Ink(ResortInk.Gold);
                k.B.Push().Translate(x, tall + 0.1f, 0f).Ball(0.2f, 0).Pop();
                // A tall banner down the pole, cut to a swallowtail
                ResortInk ink = inks[(p + o.Look * 2) % inks.Length];
                var f = new Face(P(x + 0.95f, 0f, 0.05f), P(0f, 0f, -1f));
                for (int way = -1; way <= 1; way += 2)
                {
                    k.Ink(ink);
                    var n = P(0f, 0f, way);
                    k.Quad(f.At(-0.85f, tall - 4.2f), f.At(-0.85f, tall - 0.3f), f.At(0.85f, tall - 0.3f, 0.25f), f.At(0.85f, tall - 4.2f, 0.25f), n);
                    k.B.Triangle(f.At(-0.85f, tall - 4.2f), f.At(0f, tall - 4.2f, 0.12f), f.At(-0.85f, tall - 5.1f), n);
                    k.B.Triangle(f.At(0.85f, tall - 4.2f, 0.25f), f.At(0f, tall - 4.2f, 0.12f), f.At(0.85f, tall - 5.1f, 0.25f), n);
                }
                // An H on it, for the houses
                k.Rect(f, -0.5f, tall - 3f, -0.25f, tall - 1.4f, ResortInk.White, 0.2f);
                k.Rect(f, 0.25f, tall - 3f, 0.5f, tall - 1.4f, ResortInk.White, 0.27f);
                k.Rect(f, -0.25f, tall - 2.32f, 0.25f, tall - 2.07f, ResortInk.White, 0.24f);
            }
        }

        // Two stone posts with fires in their heads, a beam over the street with the resort's greeting, and two ducks on it
        private static void Gate(ResortKit k, bool light)
        {
            float post = (float)ResortLayout.GateD;
            const float Tall = 7.6f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * post;
                for (int way = 0; way < 4; way++)
                {
                    Vec3 n = way == 0 ? P(0f, 0f, -1f) : way == 1 ? P(0f, 0f, 1f) : way == 2 ? P(-1f, 0f, 0f) : P(1f, 0f, 0f);
                    k.Picture(new Face(P(x, 0f, 0f) + n * 0.5f, n), -0.5f, -0.5f, 0.5f, Tall * 0.5f, ResortTile.StoneWall);
                    k.Picture(new Face(P(x, 0f, 0f) + n * 0.5f, n), -0.5f, Tall * 0.5f, 0.5f, Tall, ResortTile.StoneWall);
                }
                k.Lantern(x, 4.4f, -0.85f, 0.55f, ResortInk.Amber);
                k.Ink(ResortInk.Snow);
                k.B.Push().Translate(x, Tall + 0.95f, 0f).TaperedBox(1.5f, 1.5f, 0.35f, 1.1f, 1.1f).Pop();
                Duck(k, side * (post - 1.4f), Tall + 0.85f, 0f, 180f - side * 25f, 0.42f);
            }
            k.Block(ResortInk.DarkBrown, -post - 1f, Tall, -0.45f, post + 1f, Tall + 0.95f, 0.45f, true);
            for (int way = -1; way <= 1; way += 2)
            {
                k.Picture(new Face(P(0f, Tall - 1.35f, way * 0.55f), P(0f, 0f, way)), -3.6f, 0f, 3.6f, 3.3f, ResortTile.Banner);
            }
            k.Block(ResortInk.Snow, -3.7f, Tall + 1.95f, -0.6f, 3.7f, Tall + 2.2f, 0.6f);
            if (light) return;
            ResortInk[] bulbs = { ResortInk.BulbRed, ResortInk.Amber, ResortInk.BulbGreen, ResortInk.BulbBlue };
            Bulbs(k, P(-post, Tall, -0.5f), P(-3.6f, Tall, -0.5f), 0.5f, 6, bulbs, 0);
            Bulbs(k, P(3.6f, Tall, -0.5f), P(post, Tall, -0.5f), 0.5f, 6, bulbs, 2);
        }

        #endregion

        #region The folding signs

        /// <summary>How tall a folding sign stands (m), and how far its feet are apart.</summary>
        public const float SignTall = 1.25f, SignFeet = 0.62f;

        /// <summary>
        /// One folding sign with message sign (ResortWords.SignOf): origin on the snow between its feet, its message
        /// toward -Z, up the hill, and on its back as well.
        /// </summary>
        public static ArtModel BuildSign(int sign)
        {
            var k = new ResortKit("Resort/Sign" + sign);
            const float Half = (float)ResortLayout.SignHalf, Foot = SignFeet * 0.5f;
            ResortSheet.Piece words = ResortSheet.OfSign(sign);
            for (int way = -1; way <= 1; way += 2)
            {
                // Each board leans on the other at the top
                Vec3 up = P(0f, SignTall, -way * (Foot - 0.05f)).Normalized();
                var f = new Face(P(0f, 0f, way * Foot), P(-way, 0f, 0f), up);
                float tall = SignTall / up.Y;
                k.Picture(f, -Half + 0.04f, 0.2f, Half - 0.04f, tall - 0.04f, words, 0.035f);
                k.Rect(f, -Half, 0.14f, Half, tall, ResortInk.Honey, 0.02f);
                k.Rect(f, -Half, 0f, -Half + 0.09f, tall, ResortInk.Brown, 0.03f);
                k.Rect(f, Half - 0.09f, 0f, Half, tall, ResortInk.Brown, 0.03f);
                k.Ink(ResortInk.DarkBrown);
                k.Quad(f.At(-Half, 0f, 0f), f.At(-Half, tall, 0f), f.At(Half, tall, 0f), f.At(Half, 0f, 0f), f.N * -1f);
            }
            k.Block(ResortInk.Snow, -Half - 0.02f, SignTall - 0.02f, -0.09f, Half + 0.02f, SignTall + 0.06f, 0.09f, true);
            return k.Build();
        }

        #endregion
    }
}
