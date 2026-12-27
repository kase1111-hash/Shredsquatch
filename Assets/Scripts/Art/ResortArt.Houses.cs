using System;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.ResortKit;

namespace Shredsquatch.Art
{
    // The apartment houses and the low houses with their shops
    public static partial class ResortArt
    {
        private enum Balcony { Boards, Bars, Glass, Icing }

        // What tells one kind of apartment house from another
        private struct Dress
        {
            public ResortInk Wall, Trim, Shutter, Edge, Rail, AwningA, AwningB;
            public ResortTile Boards;
            /// <summary>From this floor up the walls are of Boards; 99: nowhere.</summary>
            public int BoardsFrom;
            public int Floors;
            public float Rise;
            public Balcony Balconies;
            public ResortInk[] Low;
        }

        private static readonly Dress[] Dresses =
        {
            // Tall Timbers: cream below, dark boards above, green shutters, carved balconies
            new Dress
            {
                Wall = ResortInk.Cream, Trim = ResortInk.DarkBrown, Shutter = ResortInk.Green, Edge = ResortInk.DarkBrown, Rail = ResortInk.Honey, AwningA = ResortInk.Green, AwningB = ResortInk.White,
                Boards = ResortTile.Planks, BoardsFrom = 3, Floors = 7, Rise = 7.5f, Balconies = Balcony.Boards, Low = new[] { ResortInk.Peach, ResortInk.Mint, ResortInk.Butter }
            },
            // The Grand Nap: rose plaster, white bands, burgundy, gold and little towers
            new Dress
            {
                Wall = ResortInk.Pink, Trim = ResortInk.White, Shutter = ResortInk.Burgundy, Edge = ResortInk.Gold, Rail = ResortInk.Burgundy, AwningA = ResortInk.Burgundy, AwningB = ResortInk.Butter,
                Boards = ResortTile.Bricks, BoardsFrom = 99, Floors = 7, Rise = 8f, Balconies = Balcony.Bars, Low = new[] { ResortInk.Sky, ResortInk.Cream, ResortInk.Pink }
            },
            // Glass Half Full: floor to ceiling glass between honey boards
            new Dress
            {
                Wall = ResortInk.Charcoal, Trim = ResortInk.Honey, Shutter = ResortInk.Charcoal, Edge = ResortInk.Charcoal, Rail = ResortInk.Sky, AwningA = ResortInk.Teal, AwningB = ResortInk.White,
                Boards = ResortTile.PlanksHoney, BoardsFrom = 0, Floors = 8, Rise = 5.5f, Balconies = Balcony.Glass, Low = new[] { ResortInk.Teal, ResortInk.Orange, ResortInk.White }
            },
            // Gingerbed Lodge: good enough to eat, icing and all
            new Dress
            {
                Wall = ResortInk.Honey, Trim = ResortInk.White, Shutter = ResortInk.Mint, Edge = ResortInk.White, Rail = ResortInk.Red, AwningA = ResortInk.Red, AwningB = ResortInk.White,
                Boards = ResortTile.PlanksHoney, BoardsFrom = 99, Floors = 6, Rise = 8.5f, Balconies = Balcony.Icing, Low = new[] { ResortInk.Mint, ResortInk.Pink, ResortInk.Yellow }
            }
        };

        private const float Shop = 4.2f, Storey = 3f;
        private const float WingHalf = (float)(ResortLayout.HouseOuterD - ResortLayout.HouseD) * 0.5f, Pass = (float)ResortLayout.PassHalf;
        private const float WingWide = WingHalf - Pass, WingMid = (WingHalf + Pass) * 0.5f;
        private const float House = (float)ResortLayout.HouseLength, Step = House / ResortLayout.WingSteps, BarHalf = (float)ResortLayout.BarLength * 0.5f;

        /// <summary>The ceiling of the way through, over the snow in the middle of the house (m): PassHeight over the snow where the way goes in.</summary>
        // Worked out when asked: Slope is set in another file, and a field here can be filled in before it
        public static float PassCeiling => (float)ResortLayout.PassHeight + Slope * BarHalf + 0.35f;

        /// <summary>The top of the walls over the snow in the middle of the house (m), for a look.</summary>
        public static float EavesOf(int look) => Shop + (Dresses[look & 3].Floors - 1) * Storey;

        // What the walls show, a window at a time: the same for a look every time
        private static ResortTile Window(ref ArtRandom random, int look)
        {
            float roll = random.Next();
            if (look == 2) return roll < 0.36f ? ResortTile.GlassDark : roll < 0.62f ? ResortTile.GlassLit : roll < 0.85f ? ResortTile.GlassHalf : ResortTile.GlassGuests;
            if (roll < 0.2f) return ResortTile.Dark;
            if (roll < 0.32f) return ResortTile.Curtains;
            if (roll < 0.48f) return ResortTile.Lit;
            if (roll < 0.68f) return ResortTile.LitCurtains;
            var seldom = ResortTile.Cat + (int)((roll - 0.68f) / 0.3201f * 8f);
            return seldom;
        }

        // One apartment house: origin on the snow in its middle, the boulevard on its -x side
        private static void Apartments(ResortKit k, int look, bool light)
        {
            look &= 3;
            Dress d = Dresses[look];
            var random = new ArtRandom(101 + look * 17);
            float walls = EavesOf(look);

            for (int i = 0; i < ResortLayout.WingSteps; i++)
            {
                float z0 = -House * 0.5f + i * Step, mid = z0 + Step * 0.5f, z1 = z0 + Step, floor = Ground(mid), top = floor + walls, foot = Ground(z1) - 0.7f;
                for (int wing = -1; wing <= 1; wing += 2)
                {
                    float outside = wing * WingHalf, court = wing * Pass;
                    var front = new Face(P(outside, 0f, mid), P(wing, 0f, 0f));
                    Wall(k, front, Step, foot, floor, top, d, look, light && wing > 0 ? 1 : 2, !light && wing < 0, light, ref random, 0f, 0f);
                    var inner = new Face(P(court, 0f, mid), P(-wing, 0f, 0f));
                    // The bar stands against the two middle steps: no window behind it
                    float sees = inner.R.Z > 0f ? 1f : -1f, from = 0f, to = 0f;
                    if (i == 1 || i == 2)
                    {
                        from = i == 1 ? -BarHalf - mid : z0 - mid;
                        to = i == 1 ? z1 - mid : BarHalf - mid;
                        if (sees < 0f) (from, to) = (-to, -from);
                    }
                    Wall(k, inner, Step, foot, floor, top, d, look, light ? 1 : 2, false, light, ref random, from, to);
                    Balconies(k, front, d, floor, light);

                    // The gable over the step's lower end, the roof of the next one against it; and the two ends of the wing
                    bool last = i == ResortLayout.WingSteps - 1;
                    var lower = new Face(P(wing * WingMid, 0f, z1), P(0f, 0f, 1f));
                    if (last) End(k, lower, foot, floor, top, d, look, light, ref random);
                    else k.Rect(lower, -WingWide * 0.5f, floor + walls - Slope * Step - 1f, WingWide * 0.5f, top, d.Wall);
                    Gable(k, lower, top, d, last && !light, light);
                    if (i == 0)
                    {
                        var upper = new Face(P(wing * WingMid, 0f, z0), P(0f, 0f, -1f));
                        End(k, upper, foot, floor, top, d, look, light, ref random);
                        Gable(k, upper, top, d, true, light);
                    }
                    Roof(k, wing * WingMid, top, z0, z1, d, i == 0, last, light);
                    if (!light && (wing < 0 || i == 1)) Dormer(k, wing, top, mid, d, look, ref random);
                    if (wing < 0) ShopFront(k, front, floor, d.AwningA, d.AwningB, Step, i, light, i % 2 == 0);
                    else if (i % 2 == 1) BackDoor(k, front, floor, d, light);
                }
            }
            Bar(k, d, look, walls, light, ref random);
            Trimmings(k, d, look, walls, light);
        }

        // One wall of one step: stone at its foot, then its floors with their windows; none from hideFrom to hideTo along it
        private static void Wall(ResortKit k, in Face f, float width, float foot, float floor, float top, in Dress d, int look, int windows, bool shutters, bool light, ref ArtRandom random, float hideFrom, float hideTo)
        {
            float half = width * 0.5f;
            Stones(k, f, half, foot, floor + Shop, light || !shutters ? 1 : 2);
            if (d.BoardsFrom > 1) k.Rect(f, -half, floor + Shop, half, top, d.Wall);
            // Boards, two floors to a picture
            int first = Math.Max(1, d.BoardsFrom);
            for (int s = first; s < d.Floors; s += 2)
            {
                float y = floor + Shop + (s - 1) * Storey;
                if (light) s = d.Floors;
                k.Picture(f, -half, y, half, light ? top : Math.Min(top, y + Storey * 2f), d.Boards, PropArt.DecalLift);
            }
            for (int s = 1; s < d.Floors; s++)
            {
                float y = floor + Shop + (s - 1) * Storey;
                for (int w = 0; w < windows; w++)
                {
                    ResortTile tile = Window(ref random, look);
                    float u = ((w + 0.5f) / windows - 0.5f) * width;
                    if (u + 1.9f > hideFrom && u - 1.9f < hideTo && hideTo > hideFrom) continue;
                    if (look == 2)
                    {
                        k.Picture(f, u - 1.95f, y + 0.3f, u + 1.95f, y + 2.75f, tile, 0.04f);
                        continue;
                    }
                    if (shutters) k.Rect(f, u - 1.85f, y + 0.72f, u + 1.85f, y + 2.42f, d.Shutter, 0.04f);
                    k.Picture(f, u - 1.5f, y + 0.72f, u + 1.5f, y + 2.42f, tile, 0.07f);
                }
            }
            if (!light) k.Rect(f, -half, floor + Shop - 0.18f, half, floor + Shop + 0.18f, d.Trim, 0.08f);
        }

        private static void Stones(ResortKit k, in Face f, float half, float y0, float y1, int most)
        {
            int pieces = Math.Min(most, Math.Max(1, (int)(half * 2f / 7f + 0.5f)));
            for (int i = 0; i < pieces; i++)
            {
                float u0 = -half + i * half * 2f / pieces;
                k.Picture(f, u0, y0, u0 + half * 2f / pieces, y1, ResortTile.StoneWall);
            }
        }

        // The end of a wing, up or down the hill
        private static void End(ResortKit k, in Face f, float foot, float floor, float top, in Dress d, int look, bool light, ref ArtRandom random)
        {
            // Uphill the snow stands higher against it, downhill lower: the wall's foot does for both
            Wall(k, f, WingWide, foot, floor, top, d, look, f.N.Z < 0f ? 2 : 1, !light && f.N.Z < 0f, light, ref random, 0f, 0f);
            if (look == 1 && !light) k.Rect(f, -0.35f, floor + Shop, 0.35f, top, d.Trim, 0.05f);
        }

        // The triangle under the roof's end, with a round window that is always lit
        private static void Gable(ResortKit k, in Face f, float top, in Dress d, bool window, bool light)
        {
            float half = WingWide * 0.5f;
            k.Ink(d.Wall);
            k.B.Triangle(f.At(-half, top), f.At(0f, top + d.Rise), f.At(half, top), f.N);
            if (!window) return;
            Disc(k, f, 0f, top + d.Rise * 0.32f, 1.25f, d.Trim, 0.05f, 6);
            Disc(k, f, 0f, top + d.Rise * 0.32f, 0.95f, ResortInk.Lamp, 0.08f, light ? 6 : 8);
            if (light) return;
            k.Rect(f, -0.06f, top + d.Rise * 0.32f - 0.95f, 0.06f, top + d.Rise * 0.32f + 0.95f, d.Trim, 0.1f);
            k.Rect(f, -0.95f, top + d.Rise * 0.32f - 0.06f, 0.95f, top + d.Rise * 0.32f + 0.06f, d.Trim, 0.1f);
            // Boards along the slopes of the gable
            float eave = half + 0.9f, low = top - 0.9f * d.Rise / half;
            for (int side = -1; side <= 1; side += 2)
            {
                k.Ink(d.Edge);
                k.Quad(f.At(side * eave, low - 0.45f, 0.75f), f.At(side * eave, low + 0.2f, 0.75f), f.At(0f, top + d.Rise + 0.2f, 0.75f), f.At(0f, top + d.Rise - 0.45f, 0.75f), f.N);
            }
        }

        private static void Disc(ResortKit k, in Face f, float u, float v, float radius, ResortInk ink, float n, int corners)
        {
            k.Ink(ink);
            Vec3 At(in Face g, int i) => g.At(u + radius * MathF.Cos(i * 2f * MathF.PI / corners), v + radius * MathF.Sin(i * 2f * MathF.PI / corners), n);
            for (int i = 1; i + 1 < corners; i++) k.B.Triangle(At(f, 0), At(f, i), At(f, i + 1), f.N);
        }

        // Two steep slopes of snow over one step, their eaves and what is seen of them from below
        private static void Roof(ResortKit k, float x, float top, float z0, float z1, in Dress d, bool first, bool last, bool light)
        {
            const float Over = 0.9f, Thick = 0.42f;
            float half = WingWide * 0.5f, eave = half + Over, low = top - Over * d.Rise / half, ridge = top + d.Rise;
            // The ends of the wing stand out over the gables
            float a = first ? z0 - 0.9f : z0, b = last ? z1 + 0.9f : z1;
            for (int side = -1; side <= 1; side += 2)
            {
                float ex = x + side * eave;
                k.Ink(ResortInk.Snow);
                k.Quad(P(ex, low + Thick, a), P(x, ridge + Thick, a), P(x, ridge + Thick, b), P(ex, low + Thick, b), P(side * d.Rise, half, 0f));
                k.Ink(ResortInk.SnowShade);
                k.Quad(P(ex, low, a), P(ex, low + Thick, a), P(ex, low + Thick, b), P(ex, low, b), P(side, 0f, 0f));
                k.Ink(d.Edge);
                k.Quad(P(ex, low, a), P(ex, low, b), P(x + side * half, top, b), P(x + side * half, top, a), P(side * 0.2f, -1f, 0f));
                if (light) continue;
                k.Ink(ResortInk.SnowShade);
                k.Quad(P(ex, low, a), P(ex, low + Thick, a), P(x, ridge + Thick, a), P(x, ridge, a), P(0f, 0f, -1f));
                k.Quad(P(ex, low, b), P(ex, low + Thick, b), P(x, ridge + Thick, b), P(x, ridge, b), P(0f, 0f, 1f));
                if (d.Balconies != Balcony.Icing || side * x > 0f && x > 0f) continue;
                // Icing that has run over the edge
                const int drips = 5;
                k.Ink(ResortInk.White);
                for (int i = 0; i < drips; i++)
                {
                    float w = (b - a) / drips, z = a + (i + 0.5f) * w;
                    k.B.Triangle(P(ex + side * 0.02f, low + 0.1f, z - w * 0.5f), P(ex + side * 0.02f, low + 0.1f, z + w * 0.5f), P(ex + side * 0.02f, low - 0.7f - 0.3f * (i % 3), z), P(side, 0f, 0f));
                }
            }
        }

        // A little house on the roof with a lit window, over the street or over the springs
        private static void Dormer(ResortKit k, int wing, float top, float z, in Dress d, int look, ref ArtRandom random)
        {
            float half = WingWide * 0.5f, x = wing * (WingMid + half * 0.62f), y = top + d.Rise * 0.16f, back = wing * (WingMid + half * 0.05f);
            const float Wide = 1.5f, Tall = 2f, Peak = 1.3f;
            var f = new Face(P(x, y, z), P(wing, 0f, 0f));
            k.Rect(f, -Wide, -1.2f, Wide, Tall, d.Wall);
            k.Ink(d.Wall);
            k.B.Triangle(f.At(-Wide, Tall), f.At(0f, Tall + Peak), f.At(Wide, Tall), f.N);
            k.Picture(f, -1.3f, 0.35f, 1.3f, 1.8f, random.Next() < 0.5f ? ResortTile.LitCurtains : look == 2 ? ResortTile.GlassLit : ResortTile.Party, 0.04f);
            for (int side = -1; side <= 1; side += 2)
            {
                float zs = z + side * Wide, ze = z + side * (Wide + 0.4f);
                k.Ink(d.Wall);
                k.Quad(P(x, y - 1.2f, zs), P(x, y + Tall, zs), P(back, y + Tall, zs), P(back, y - 1.2f, zs), P(0f, 0f, side));
                k.Ink(ResortInk.Snow);
                k.Quad(P(x + wing * 0.4f, y + Tall - 0.1f, ze), P(x + wing * 0.4f, y + Tall + Peak + 0.35f, z), P(back, y + Tall + Peak + 0.35f, z), P(back, y + Tall - 0.1f, ze), P(0f, 1f, side * 0.8f));
            }
        }

        // Balconies along a front, on every other floor: a painted front, two sides and a floor
        private static void Balconies(ResortKit k, in Face f, in Dress d, float floor, bool light)
        {
            const float Deep = 1.35f, Half = 5.9f, Low = 0.2f, Tall = 1.2f;
            for (int s = 2; s < d.Floors; s += light ? 4 : 2)
            {
                float y = floor + Shop + (s - 1) * Storey;
                k.Ink(d.Trim);
                k.Quad(f.At(-Half, y - Low), f.At(Half, y - Low), f.At(Half, y - Low, Deep), f.At(-Half, y - Low, Deep), P(0f, -1f, 0f));
                if (d.Balconies == Balcony.Glass)
                {
                    k.Rect(f, -Half, y - Low, Half, y + 0.1f, d.Trim, Deep);
                    k.Rect(f, -Half, y + 0.1f, Half, y + Tall - 0.16f, d.Rail, Deep);
                    k.Rect(f, -Half, y + Tall - 0.16f, Half, y + Tall, ResortInk.Snow, Deep);
                }
                else
                {
                    k.Picture(f, -Half, y - Low, Half, y + Tall, d.Balconies == Balcony.Boards ? ResortTile.BalconyHearts : d.Balconies == Balcony.Bars ? ResortTile.BalconyBars : ResortTile.BalconyIcing, Deep);
                }
                k.Ink(d.Rail);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vec3 c = f.At(side * Half, y - Low), e = f.At(side * Half, y - Low, Deep), high = P(0f, Tall + Low, 0f);
                    k.Quad(c, c + high, e + high, e, f.R * side);
                }
            }
        }

        // A shop at the foot of a front: two windows full of things, a door between them, a striped awning over each,
        // and with a name a bracket for its board
        private static void ShopFront(ResortKit k, in Face f, float floor, ResortInk a, ResortInk b, float width, int number, bool light, bool named)
        {
            float half = Math.Min(3f, (width * 0.5f - 1.3f) * 0.5f), at = width * 0.25f + 0.25f;
            for (int side = -1; side <= 1; side += 2)
            {
                float u = side * at;
                ResortTile show = ResortTile.Cakes + ((number * 2 + (side > 0 ? 1 : 0)) % 6);
                k.Picture(f, u - half - 0.1f, floor + 1.05f, u + half + 0.1f, floor + 3.3f, show, 0.09f);
                Awning(k, f, u, half + 0.35f, floor + 3.95f, a, b, light ? 3 : 5);
            }
            Door(k, f, floor, a);
            if (light) return;
            if (!named) return;
            // The arm the shop's board hangs from (NameBoard)
            Vec3 arm = f.At(0f, floor + BoardY + BoardTall + 0.12f, 0f), end = f.At(0f, floor + BoardY + BoardTall + 0.12f, BoardOut + BoardWide + 0.1f);
            k.Ink(ResortInk.Charcoal);
            k.B.Tube(arm, end, 0.07f, 0.05f, 3, false, false);
        }

        private static void Door(ResortKit k, in Face f, float floor, ResortInk ink)
        {
            k.Rect(f, -0.85f, floor - 1.2f, 0.85f, floor + 2.6f, ResortInk.White, 0.05f);
            k.Rect(f, -0.68f, floor, 0.68f, floor + 2.45f, ink, 0.08f);
            k.Rect(f, -0.42f, floor + 1.1f, 0.42f, floor + 2.15f, ResortInk.Lamp, 0.1f);
        }

        private static void Awning(ResortKit k, in Face f, float u, float half, float y, ResortInk a, ResortInk b, int stripes)
        {
            const float Out = 1.5f, Fall = 0.62f, Hem = 0.28f;
            float w = half * 2f / stripes;
            for (int i = 0; i < stripes; i++)
            {
                float u0 = u - half + i * w, u1 = u0 + w;
                k.Ink(i % 2 == 0 ? a : b);
                k.Quad(f.At(u0, y, 0.02f), f.At(u1, y, 0.02f), f.At(u1, y - Fall, Out), f.At(u0, y - Fall, Out), Vec3.Up);
                k.B.Triangle(f.At(u0, y - Fall, Out), f.At(u1, y - Fall, Out), f.At((u0 + u1) * 0.5f, y - Fall - Hem, Out), f.N);
            }
            k.Ink(ResortInk.DarkGrey);
            k.Quad(f.At(u - half, y - 0.02f, 0.02f), f.At(u + half, y - 0.02f, 0.02f), f.At(u + half, y - Fall - 0.02f, Out), f.At(u - half, y - Fall - 0.02f, Out), P(0f, -1f, 0f));
            for (int side = -1; side <= 1; side += 2) k.B.Triangle(f.At(u + side * half, y, 0.02f), f.At(u + side * half, y - Fall, 0.02f), f.At(u + side * half, y - Fall, Out), f.R * side);
        }

        // On the side of the springs: a glass door and a lamp
        private static void BackDoor(ResortKit k, in Face f, float floor, in Dress d, bool light)
        {
            Door(k, f, floor, d.Shutter);
            for (int side = -1; side <= 1; side += 2) k.Picture(f, side * 4.2f - 1.9f, floor + 1.2f, side * 4.2f + 1.9f, floor + 3.2f, side < 0 ? ResortTile.LitCurtains : ResortTile.Plant, 0.06f);
            if (!light) k.Lantern(f.At(1.3f, 0f, 0.28f).X, floor + 2.6f, f.At(1.3f, 0f, 0.28f).Z);
        }

        // The bar of the H: floors of rooms over the way through, a lit frame round its mouth, lamps in its ceiling
        private static void Bar(ResortKit k, in Dress d, int look, float walls, bool light, ref ArtRandom random)
        {
            float ceiling = PassCeiling, top = walls + 0.6f;
            for (int way = -1; way <= 1; way += 2)
            {
                var f = new Face(P(0f, 0f, way * BarHalf), P(0f, 0f, way));
                k.Rect(f, -Pass, ceiling, Pass, top, d.Wall);
                if (d.BoardsFrom < 99) k.Picture(f, -Pass, ceiling + 1.9f, Pass, (ceiling + top) * 0.5f + 1f, d.Boards, PropArt.DecalLift);
                if (d.BoardsFrom < 99) k.Picture(f, -Pass, (ceiling + top) * 0.5f + 1f, Pass, top, d.Boards, PropArt.DecalLift);
                for (float y = ceiling + 1.9f; y + Storey <= top + 0.1f; y += Storey)
                {
                    for (int w = -1; w <= 1; w += 2)
                    {
                        ResortTile tile = Window(ref random, look);
                        if (look != 2 && !light && way < 0) k.Rect(f, w * 2.4f - 1.85f, y + 0.72f, w * 2.4f + 1.85f, y + 2.42f, d.Shutter, 0.04f);
                        k.Picture(f, w * 2.4f - (look == 2 ? 2f : 1.5f), y + (look == 2 ? 0.3f : 0.72f), w * 2.4f + (look == 2 ? 2f : 1.5f), y + (look == 2 ? 2.75f : 2.42f), tile, 0.07f);
                    }
                }
                // The name of the house, and a frame of light round the way through: it is seen from the block above
                k.Rect(f, -4.4f, ceiling + 0.42f, 4.4f, ceiling + 1.72f, d.Edge, 0.1f);
                k.Picture(f, -4.2f, ceiling + 0.55f, 4.2f, ceiling + 1.6f, ResortSheet.OfName(ResortSheet.HouseName(look)), 0.14f);
                k.Rect(f, -Pass, ceiling - 0.02f, Pass, ceiling + 0.3f, ResortInk.Amber, 0.12f);
                float ground = Ground(way * BarHalf);
                for (int side = -1; side <= 1; side += 2) k.Rect(f, side * Pass - 0.16f, ground - 0.3f, side * Pass + 0.16f, ceiling, ResortInk.Amber, 0.12f);

                // Its roof, a slope up and a slope down the hill
                k.Ink(ResortInk.Snow);
                k.Quad(P(-Pass - 1f, top, way * (BarHalf + 0.8f)), P(Pass + 1f, top, way * (BarHalf + 0.8f)), P(Pass + 1f, top + 5f, 0f), P(-Pass - 1f, top + 5f, 0f), P(0f, 1f, way * 0.6f));
                k.Rect(new Face(P(0f, 0f, way * (BarHalf + 0.8f)), P(0f, 0f, way)), -Pass - 0.2f, top - 0.4f, Pass + 0.2f, top, d.Edge);
            }

            // Inside: stone walls with lanterns, boards over them and a ceiling with lamps let into it
            float g1 = Ground(BarHalf);
            for (int side = -1; side <= 1; side += 2)
            {
                var f = new Face(P(side * (Pass - 0.03f), 0f, 0f), P(-side, 0f, 0f));
                k.Picture(f, -BarHalf, g1 - 0.4f, 0f, ceiling * 0.42f, ResortTile.StoneWall);
                k.Picture(f, 0f, g1 - 0.4f, BarHalf, ceiling * 0.42f, ResortTile.StoneWall);
                k.Rect(f, -BarHalf, ceiling * 0.42f, BarHalf, ceiling, ResortInk.LampLit);
                // A line of light where the boards begin, to steer by at night
                k.Rect(f, -BarHalf, ceiling * 0.42f - 0.1f, BarHalf, ceiling * 0.42f + 0.1f, ResortInk.Amber, 0.03f);
                int lamps = light ? 1 : 2;
                for (int i = 0; i < lamps; i++)
                {
                    float z = lamps == 1 ? 0f : -3.6f + i * 7.2f;
                    k.Lantern(side * (Pass - 0.1f), Ground(z) + 3.6f, z, 0.42f, ResortInk.Amber);
                }
            }
            k.Ink(ResortInk.LampLit);
            Vec3 c0 = P(-Pass, ceiling, -BarHalf), c1 = P(Pass, ceiling, -BarHalf), c2 = P(Pass, ceiling, BarHalf), c3 = P(-Pass, ceiling, BarHalf);
            k.Quad(c0, c1, c2, c3, P(0f, -1f, 0f));
            for (int i = 0; i < 3; i++)
            {
                float z = -4.6f + i * 4.6f;
                k.Ink(ResortInk.DarkBrown);
                k.Quad(P(-Pass, ceiling - 0.06f, z - 1.9f), P(Pass, ceiling - 0.06f, z - 1.9f), P(Pass, ceiling - 0.06f, z - 1.5f), P(-Pass, ceiling - 0.06f, z - 1.5f), P(0f, -1f, 0f));
                k.Ink(ResortInk.Lamp);
                for (int x = -1; x <= 1; x++) k.Quad(P(x * 3f - 0.7f, ceiling - 0.05f, z - 0.35f), P(x * 3f + 0.7f, ceiling - 0.05f, z - 0.35f), P(x * 3f + 0.7f, ceiling - 0.05f, z + 0.35f), P(x * 3f - 0.7f, ceiling - 0.05f, z + 0.35f), P(0f, -1f, 0f));
            }
        }

        // What each of them has to itself: chimneys, towers with flags, a glass top, sugar canes
        private static void Trimmings(ResortKit k, in Dress d, int look, float walls, bool light)
        {
            for (int wing = -1; wing <= 1; wing += 2)
            {
                float z = wing * 8f, y = Ground(z) + walls + d.Rise * 0.4f, x = wing * (WingMid - 2.4f);
                k.Ink(look == 2 ? ResortInk.Charcoal : look == 3 ? ResortInk.Red : ResortInk.Stone);
                k.B.Push().Translate(x, y + 2.2f, z).Sleeve(1.5f, 6f, 1.5f).Pop();
                k.Ink(ResortInk.Snow);
                k.B.Push().Translate(x, y + 5.2f, z).Cone(1.3f, 0f, 0.5f, 4, false).Pop();
            }
            float top = Ground(-House * 0.5f + Step * 0.5f) + walls, up = -House * 0.5f;
            if (look == 1)
            {
                // A round tower on each uphill corner, hung on the wall well over the pavement
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * WingHalf;
                    k.Ink(ResortInk.Burgundy);
                    k.B.Tube(P(x, top - 14f, up), P(x, top - 11.5f, up), 0.2f, 2f, light ? 6 : 8, false, false);
                    k.Ink(ResortInk.Cream);
                    k.B.Tube(P(x, top - 11.5f, up), P(x, top + 1.6f, up), 2f, 2f, light ? 6 : 8, false, false);
                    k.Ink(ResortInk.Gold);
                    k.B.Tube(P(x, top + 1.5f, up), P(x, top + 2f, up), 2.35f, 2.35f, light ? 6 : 8, true, false);
                    k.Ink(ResortInk.Snow);
                    k.B.Tube(P(x, top + 2f, up), P(x, top + 8.4f, up), 2.4f, 0f, light ? 6 : 8, false, false);
                    if (light) continue;
                    k.Ink(ResortInk.Lamp);
                    for (int s = 0; s < 3; s++)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            float a = (i == 0 ? 180f : side > 0 ? 112f : 248f) * MathF.PI / 180f, y = top - 10f + s * 3.6f;
                            Vec3 n = P(MathF.Sin(a), 0f, MathF.Cos(a));
                            k.Rect(new Face(P(x, 0f, up) + n * 1.93f, n), -0.45f, y, 0.45f, y + 1.9f, ResortInk.Lamp, 0.04f);
                        }
                    }
                    Flag(k, x, top + 8.2f, up, 2.6f, side > 0 ? ResortInk.Yellow : ResortInk.Sky);
                }
            }
            else if (look == 3 && !light)
            {
                // Sugar canes up the uphill corners, and sweets along the gable
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 12; i++)
                    {
                        k.Ink(i % 2 == 0 ? ResortInk.Red : ResortInk.White);
                        float y = Ground(up) - 0.4f + i * (top - Ground(up)) / 12f;
                        k.B.Push().Translate(side * (WingHalf - 0.2f), y + (top - Ground(up)) / 24f, up).Sleeve(0.9f, (top - Ground(up)) / 12f, 0.9f).Pop();
                    }
                    ResortInk[] sweets = { ResortInk.Red, ResortInk.Yellow, ResortInk.Mint, ResortInk.Purple, ResortInk.Orange };
                    var f = new Face(P(side * WingMid, 0f, up), P(0f, 0f, -1f));
                    for (int i = 0; i < 5; i++) Disc(k, f, -4.2f + i * 2.1f, top + 0.1f, 0.42f, sweets[i], 0.1f, 6);
                }
            }
            else if (look == 0 && !light)
            {
                // A carved deer over the way through... or as near as somebody with a saw got to one
                float y = walls + 2.4f;
                k.Ink(ResortInk.Honey);
                var f = new Face(P(0f, 0f, -BarHalf - 0.9f), P(0f, 0f, -1f));
                Disc(k, f, 0f, y - 0.6f, 1.1f, ResortInk.Brown, 0f, 8);
                Disc(k, f, 0f, y - 1.2f, 0.45f, ResortInk.Red, 0.04f, 8);
                for (int side = -1; side <= 1; side += 2)
                {
                    Disc(k, f, side * 0.4f, y - 0.45f, 0.17f, ResortInk.White, 0.04f, 6);
                    k.Rect(f, Math.Min(side * 0.5f, side * 0.72f), y + 0.3f, Math.Max(side * 0.5f, side * 0.72f), y + 2f, ResortInk.DarkBrown);
                    k.Rect(f, Math.Min(side * 0.5f, side * 1.7f), y + 1f, Math.Max(side * 0.5f, side * 1.7f), y + 1.25f, ResortInk.DarkBrown);
                    k.Rect(f, Math.Min(side * 1.48f, side * 1.7f), y + 1f, Math.Max(side * 1.48f, side * 1.7f), y + 1.9f, ResortInk.DarkBrown);
                }
            }
            else if (look == 2 && !light)
            {
                // A pool on the roof would be silly. A flag for it is not
                Flag(k, WingMid, Ground(up) + walls + d.Rise, up + 3f, 3.2f, ResortInk.Orange);
                Flag(k, -WingMid, Ground(up) + walls + d.Rise, up + 3f, 3.2f, ResortInk.Teal);
            }
        }

        // A pole with a flag that blows down the hill
        private static void Flag(ResortKit k, float x, float y, float z, float tall, ResortInk ink)
        {
            k.Ink(ResortInk.White);
            k.B.Tube(P(x, y - 0.4f, z), P(x, y + tall, z), 0.07f, 0.05f, 4, false, true);
            k.Ink(ink);
            Vec3 a = P(x, y + tall - 0.1f, z), b = P(x, y + tall - 1.2f, z), c = P(x + 0.95f, y + tall - 0.35f, z + 0.55f), d = P(x + 0.95f, y + tall - 1.35f, z + 0.55f), e = P(x + 1.9f, y + tall - 0.2f, z + 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Quad(a, c, d, b, P(-0.5f * side, 0f, side));
                k.B.Triangle(c, e, d, P(0.3f * side, 0f, side));
            }
        }

        /// <summary>A shop's board over the pavement: how far out from the front it hangs, its size and its height over the shop's floor (m).</summary>
        public const float BoardOut = 0.5f, BoardWide = 5.4f, BoardTall = 0.72f, BoardY = 4.7f;

        #region The low houses

        private const float LowHalf = (float)(ResortLayout.ChaletOuterD - ResortLayout.HouseD) * 0.5f, LowStep = (float)ResortLayout.ChaletLength / ResortLayout.ChaletShops;

        // Three low houses in a row, a step down between them: their gables to the street, each in a colour of its own
        private static void Chalets(ResortKit k, int look, bool light)
        {
            look &= 3;
            Dress d = Dresses[look];
            var random = new ArtRandom(900 + look * 13);
            for (int i = 0; i < ResortLayout.ChaletShops; i++)
            {
                float z0 = -(float)ResortLayout.ChaletLength * 0.5f + i * LowStep, z1 = z0 + LowStep, mid = (z0 + z1) * 0.5f, floor = Ground(mid), top = floor + 7f, foot = Ground(z1) - 0.7f;
                float half = LowStep * 0.5f, rise = 5.4f;
                ResortInk wall = d.Low[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    // The front on the street and the back on the lane
                    var f = new Face(P(side * LowHalf, 0f, mid), P(side, 0f, 0f));
                    Stones(k, f, half, foot, floor + 0.9f, 1);
                    k.Rect(f, -half, floor + 0.9f, half, top, wall);
                    k.Ink(wall);
                    k.B.Triangle(f.At(-half, top), f.At(0f, top + rise), f.At(half, top), f.N);
                    for (int w = -1; w <= 1; w += 2) k.Picture(f, w * 3.1f - 1.5f, floor + 4.75f, w * 3.1f + 1.5f, floor + 6.45f, Window(ref random, 0), 0.05f);
                    k.Picture(f, -1.4f, top + 0.7f, 1.4f, top + 2.3f, side < 0 ? ResortTile.Cat + (i + look) % 8 : ResortTile.Lit, 0.05f);
                    if (side < 0) ShopFront(k, f, floor, light ? d.AwningA : Dresses[(look + i) & 3].AwningA, ResortInk.White, LowStep, i + 3 + look, light, true);
                    else Door(k, f, floor, ResortInk.Brown);
                    // Boards along the gable
                    k.Ink(ResortInk.White);
                    float eave = half - 0.05f;
                    for (int s = -1; s <= 1 && side < 0; s += 2)
                    {
                        k.Quad(f.At(s * eave, top - 0.2f, 0.7f), f.At(s * eave, top + 0.35f, 0.7f), f.At(0f, top + rise + 0.35f, 0.7f), f.At(0f, top + rise - 0.2f, 0.7f), f.N);
                    }
                    // Seen from up and down the street
                    var end = new Face(P(0f, 0f, side < 0 ? z0 : z1), P(0f, 0f, side));
                    if (side > 0 || i == 0) k.Rect(end, -LowHalf, foot, LowHalf, top, wall);
                    if (side < 0 && i == 0) k.Picture(end, -2.6f, floor + 4.6f, 2.6f, floor + 6.6f, ResortTile.LitCurtains, 0.05f);
                }
                k.Ink(ResortInk.Snow);
                const float Out = 0.95f, Thick = 0.4f;
                float x0 = -LowHalf - Out, x1 = LowHalf + Out;
                k.Quad(P(x0, top + Thick, z0), P(x1, top + Thick, z0), P(x1, top + rise + Thick, mid), P(x0, top + rise + Thick, mid), P(0f, 1f, -0.9f));
                k.Quad(P(x0, top + Thick, z1), P(x1, top + Thick, z1), P(x1, top + rise + Thick, mid), P(x0, top + rise + Thick, mid), P(0f, 1f, 0.9f));
                k.Ink(ResortInk.SnowShade);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side < 0 ? x0 : x1;
                    k.Quad(P(x, top, z0), P(x, top + Thick, z0), P(x, top + rise + Thick, mid), P(x, top + rise, mid), P(side, 0f, 0f));
                    k.Quad(P(x, top, z1), P(x, top + Thick, z1), P(x, top + rise + Thick, mid), P(x, top + rise, mid), P(side, 0f, 0f));
                }
                k.Quad(P(x0, top, z0), P(x0, top + Thick, z0), P(x1, top + Thick, z0), P(x1, top, z0), P(0f, 0f, -1f));
                if (light) continue;
                k.Ink(ResortInk.Brown);
                k.B.Push().Translate(2.6f, top + rise * 0.7f, mid - 2.4f).Sleeve(1.1f, 4.2f, 1.1f).Pop();
                k.Ink(ResortInk.Snow);
                k.B.Push().Translate(2.6f, top + rise * 0.7f + 2.1f, mid - 2.4f).Cone(0.95f, 0f, 0.4f, 4, false, false, 45f).Pop();
            }
        }

        #endregion
    }
}
