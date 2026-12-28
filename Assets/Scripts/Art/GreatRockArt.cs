using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The great rocks (GreatRock), each as unlike the others in outline and in colour as can be: the Table's red and cream steps and the Bridge's golden bow here,
    /// the Narrows' striped walls in GreatRockNarrowsArt, the Prow's stone head in GreatRockProwArt, and the Spire, the Eye, the Organ and the Toadstool each in a file of
    /// its own, with GreatRockParts between them. Made of the crags' parts (CragParts, CragDeckArt, CragBowArt), and in two halves, so
    /// that they can be spread over frames: what is ridden on and against first (Body), then what is seen (Look).
    /// </summary>
    public static class GreatRockArt
    {
        public const int SaltGreatRockTable = 546, SaltGreatRockBridge = 547;

        /// <summary>What a great rock is drawn in besides the crags' three kinds of face: the Bridge's icicles, the Narrows' crystals, the Prow's eyes, the Spire's flag, the Eye's blue disc, the Organ's mouths, the Toadstool's windows.</summary>
        internal const int Extra = 3;

        /// <summary>The whole rock. As CragArt.Build: in a space whose origin stands at course (originX, originZ), on the drawn snow in that space. light: under half the faces, in two colours.</summary>
        public static RockFaceArt.Built Build(string name, in GreatRock rock, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            RockFaceArt.Built built = Body(name, in rock, originX, originZ, snow);
            Look(built, in rock, originX, originZ, snow, light);
            return built;
        }

        /// <summary>The first half: the cap to ride on and the solids. The model is still empty.</summary>
        public static RockFaceArt.Built Body(string name, in GreatRock rock, double originX, double originZ, Func<double, double, double> snow)
        {
            var built = new RockFaceArt.Built { Model = new ArtModel { Name = name } };
            if (!(rock.Shape.Length > 0) || snow == null) return built;

            CragFrame w = Frame(in rock, originX, originZ, snow, false);
            CragDeck deck = rock.DeckOn(snow);
            if (deck != null) CragDeckArt.AddDeck(w, deck, built.Cap, Rock);
            switch (rock.Kind)
            {
                case GreatRockKind.Table: CragDeckArt.AddDeckSolid(w, deck, built.Solid); break;
                case GreatRockKind.Bridge: CragBowArt.AddSolids(w, built, BridgeForm(in rock)); break;
                case GreatRockKind.Narrows: GreatRockNarrowsArt.AddSolids(w, built); break;
                case GreatRockKind.Spire: GreatRockSpireArt.AddSolids(w, built); break;
                case GreatRockKind.Eye: GreatRockEyeArt.AddSolids(w, built); break;
                case GreatRockKind.Organ: GreatRockOrganArt.AddSolids(w, built); break;
                case GreatRockKind.Toadstool: GreatRockToadstoolArt.AddSolids(w, built); break;
                default: GreatRockProwArt.AddSolids(w, built, in rock, deck); break;
            }
            return built;
        }

        /// <summary>The second half: fills the model of what Body gave.</summary>
        public static void Look(RockFaceArt.Built built, in GreatRock rock, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            if (built == null || !(rock.Shape.Length > 0) || snow == null) return;

            CragFrame w = Frame(in rock, originX, originZ, snow, light);
            Finishes(rock.Kind, out Finish stone, out Finish other, out Finish extra);
            AddParts(w, built.Model, in stone, in other, false);
            if (!light && rock.Kind != GreatRockKind.Table)
            {
                Array.Resize(ref w.Parts, Extra + 1);
                w.Parts[Extra] = AddPart(built.Model, in extra);
                if (rock.Kind == GreatRockKind.Narrows)
                {
                    // Near black, for the inside of the cuts
                    Array.Resize(ref w.Parts, GreatRockNarrowsArt.Gap + 1);
                    w.Parts[GreatRockNarrowsArt.Gap] = AddPart(built.Model, new Finish("GreatGap", 0.10f, 0.12f, 0.22f));
                }
            }

            switch (rock.Kind)
            {
                case GreatRockKind.Table: AddTable(w, rock.DeckOn(snow)); break;
                case GreatRockKind.Bridge: AddBridge(w, BridgeForm(in rock)); break;
                case GreatRockKind.Narrows: GreatRockNarrowsArt.AddLook(w); break;
                case GreatRockKind.Spire: GreatRockSpireArt.AddLook(w); break;
                case GreatRockKind.Eye: GreatRockEyeArt.AddLook(w); break;
                case GreatRockKind.Organ: GreatRockOrganArt.AddLook(w); break;
                case GreatRockKind.Toadstool: GreatRockToadstoolArt.AddLook(w); break;
                default: GreatRockProwArt.AddLook(w, in rock, rock.DeckOn(snow)); break;
            }
        }

        private static CragFrame Frame(in GreatRock rock, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            return new CragFrame { Crag = rock.Shape, Seed = rock.Shape.Id, OriginX = originX, OriginZ = originZ, Ground = snow, Light = light };
        }

        private static void Finishes(GreatRockKind kind, out Finish rock, out Finish other, out Finish extra)
        {
            switch (kind)
            {
                case GreatRockKind.Table:
                    rock = new Finish("GreatRed", 0.80f, 0.33f, 0.22f);
                    other = new Finish("GreatCream", 0.97f, 0.80f, 0.56f);
                    extra = default;
                    break;
                case GreatRockKind.Bridge:
                    rock = new Finish("GreatGold", 0.96f, 0.69f, 0.24f);
                    other = new Finish("GreatRust", 0.74f, 0.40f, 0.18f);
                    extra = new Finish("GreatIcicle", 0.62f, 0.88f, 1.00f) { Glow = new ArtColor(0.05f, 0.13f, 0.20f), Ice = true };
                    break;
                case GreatRockKind.Narrows:
                    rock = new Finish("GreatRose", 0.95f, 0.50f, 0.42f);
                    other = new Finish("GreatViolet", 0.50f, 0.32f, 0.66f);
                    extra = new Finish("GreatCrystal", 0.36f, 0.96f, 0.90f) { Glow = new ArtColor(0.10f, 0.62f, 0.58f), Ice = true };
                    break;
                case GreatRockKind.Spire:
                    rock = new Finish("GreatSoot", 0.27f, 0.20f, 0.24f);
                    other = new Finish("GreatEmber", 0.98f, 0.50f, 0.14f);
                    extra = new Finish("GreatFlag", 1.00f, 0.16f, 0.30f) { Glow = new ArtColor(0.28f, 0.02f, 0.05f), Ice = true };
                    break;
                case GreatRockKind.Eye:
                    rock = new Finish("GreatJade", 0.24f, 0.60f, 0.42f);
                    other = new Finish("GreatBottle", 0.07f, 0.24f, 0.26f);
                    extra = new Finish("GreatIris", 0.20f, 0.58f, 1.00f) { Glow = new ArtColor(0.06f, 0.30f, 0.66f), Ice = true };
                    break;
                case GreatRockKind.Organ:
                    rock = new Finish("GreatBasalt", 0.24f, 0.26f, 0.44f);
                    other = new Finish("GreatPewter", 0.48f, 0.53f, 0.76f);
                    extra = new Finish("GreatPipeGlow", 1.00f, 0.66f, 0.22f) { Glow = new ArtColor(0.90f, 0.42f, 0.06f), Ice = true };
                    break;
                case GreatRockKind.Toadstool:
                    rock = new Finish("GreatScarlet", 0.86f, 0.13f, 0.13f);
                    other = new Finish("GreatStalk", 0.95f, 0.85f, 0.68f);
                    extra = new Finish("GreatWindow", 1.00f, 0.80f, 0.34f) { Glow = new ArtColor(0.95f, 0.58f, 0.14f), Ice = true };
                    break;
                default:
                    rock = new Finish("GreatSlate", 0.31f, 0.36f, 0.46f);
                    other = new Finish("GreatQuartz", 0.86f, 0.80f, 0.94f);
                    extra = new Finish("GreatEye", 1.00f, 0.78f, 0.22f) { Glow = new ArtColor(0.80f, 0.46f, 0.06f), Ice = true };
                    break;
            }
        }

        #region The Table

        // Red beds between cream ones, metres under the uppermost deck and on down past all three steps
        private static readonly double[] Beds = { 0.42, 1.9, 2.9, 4.7, 5.5, 7.6, 8.8, 11.2, 12.2, 15, 16.4, 20, 28 }, BedsLight = { 0.42, 2.9, 5.5, 8.8, 12.2, 16.4, 28 };

        private static void AddTable(CragFrame w, CragDeck deck)
        {
            CragDeckArt.AddDeck(w, deck, null, Rock);
            for (int k = 0; k < deck.Flights.Count; k++)
            {
                CragDeckArt.Curtain(w, CragDeckArt.Round(w, deck, k, SaltGreatRockTable, 5.2), w.Light ? BedsLight : Beds,
                    (l, key) => (l % 2 == 1 ? 1.15 : 0.35) + 0.75 * U(w, 10 + l, key, SaltGreatRockTable), l => l % 2 == 1 ? Dark : Rock);
                CragDeckArt.Arrows(w, deck, k, deck.Flights[k].From + (k == 0 ? 11 : 14), 6, 2, 5, Rock);
            }
            int last = deck.Flights.Count - 1;
            AddDrift(w, (a, u) =>
            {
                int k = last;
                while (k > 0 && u < deck.Flights[k].From + 0.01) k--;
                return 0.45 * (deck.At(k, a, u) - GroundAt(w, a, u)) - 0.2;
            });
        }

        #endregion

        #region The Bridge

        private static readonly double[] LegUp = { -1, 0.20, 0.215, 0.46, 0.48, 0.74, 0.755, 1.0 }, LegThick = { 1, 0.99, 0.90, 0.90, 0.80, 0.82, 0.74, 0.78 }, LegLong = { 1, 0.94, 0.86, 0.78, 0.68, 0.62, 0.54, 0.50 };
        private static readonly double[] BowTurn = { 14, 28, 42, 58, 74, 90, 106, 122, 138, 152, 166 }, BowLong = { 0.46, 0.44, 0.38, 0.33, 0.29, 0.28, 0.29, 0.33, 0.38, 0.44, 0.46 };

        private static CragBowArt.Form BridgeForm(in GreatRock rock)
        {
            return new CragBowArt.Form
            {
                Salt = SaltGreatRockBridge, LegUp = LegUp, LegThick = LegThick, LegLong = LegLong, BowTurn = BowTurn, BowLong = BowLong,
                Spring = 0.40, Crown = 2.9, Haunch = 0.74, Square = 0.72, Sides = 14, LightSides = 8, SolidLong = 0.27, SolidTall = 13
            };
        }

        private static void AddBridge(CragFrame w, CragBowArt.Form form)
        {
            CragBowArt.AddLook(w, form);
            if (w.Light) return;

            Crag c = w.Crag;
            double foot = CragBowArt.Foot(w), middle = CragBowArt.Middle(in c), under = foot + c.Height - 2 * form.Crown;
            for (int k = 0; k < 15; k++)
            {
                double x = -8.4 + 1.2 * k + 0.6 * (U(w, 1, k, SaltGreatRockBridge) - 0.5), u = middle + 6 * (U(w, 2, k, SaltGreatRockBridge) - 0.5);
                double bend = 1.9 * Math.Pow(Math.Abs(x) / 9, 2);
                Icicle(w, x, under - bend + 1.0, u, 2.2 + 2.4 * U(w, 3, k, SaltGreatRockBridge), 0.30 + 0.16 * U(w, 4, k, SaltGreatRockBridge));
            }
            Angler(w, foot + c.Height, middle);
        }

        private static void Icicle(CragFrame w, double x, double y, double u, double tall, double thick)
        {
            Vec3 tip = At(w, x, y - tall, u);
            const int sides = 4;
            for (int k = 0; k < sides; k++)
            {
                double one = 2 * Math.PI * k / sides, two = 2 * Math.PI * (k + 1) / sides;
                Flat(w.Parts[Extra], At(w, x + thick * Math.Cos(one), y, u + thick * Math.Sin(one)), At(w, x + thick * Math.Cos(two), y, u + thick * Math.Sin(two)), tip);
            }
        }

        // On the crown sits a snowman with his legs over the edge, fishing: a rod up the hill, a line, and on it a golden fish twice as long as a rider, well over everybody's head
        private static void Angler(CragFrame w, double top, double middle)
        {
            double x = 2.4 * (U(w, 5, 0, SaltGreatRockBridge) < 0.5 ? -1 : 1), u = middle - 1.2, y = top - 0.35;
            Ball(w, x, y + 1.0, u, 1.35, Snow);
            Ball(w, x, y + 2.7, u, 1.0, Snow);
            Ball(w, x, y + 4.1, u, 0.75, Snow);
            Ball(w, x, y + 4.9, u, 0.55, Dark);         // a hat of rusty rock
            Spike(w, new Vec3(0f, 0f, -1f), x, y + 4.1, u - 0.6, 0.22, 1.1, Rock);         // the carrot
            Ball(w, x - 0.32, y + 4.35, u - 0.62, 0.13, Dark);
            Ball(w, x + 0.32, y + 4.35, u - 0.62, 0.13, Dark);

            double tipU = u - 9.5, tipY = y + 5.6, drop = tipY - Math.Max(GroundAt(w, x, tipU) + 17, tipY - 14);
            Bar(w, At(w, x + 0.9, y + 2.4, u - 0.4), At(w, x, tipY, tipU), 0.16, Dark);
            Bar(w, At(w, x, tipY, tipU), At(w, x, tipY - drop, tipU), 0.07, Dark);

            // The fish hangs by its mouth: a fat body and a tail
            double fish = tipY - drop;
            Vec3[] ring = Belt(w, x, fish - 1.3, tipU, 0.95, 0.45), low = Belt(w, x, fish - 2.7, tipU, 0.22, 0.16), tail = Belt(w, x, fish - 3.8, tipU, 0.95, 0.10);
            Vec3 mouth = At(w, x, fish, tipU);
            for (int k = 0; k < 4; k++) Flat(w.Parts[Rock], ring[k], mouth, ring[(k + 1) % 4]);
            Loft(w, low, ring, Rock, true);
            Loft(w, tail, low, Rock, true);
        }

        private static Vec3[] Belt(CragFrame w, double x, double y, double u, double wide, double deep)
        {
            return new[] { At(w, x + wide, y, u), At(w, x, y, u + deep), At(w, x - wide, y, u), At(w, x, y, u - deep) };
        }

        /// <summary>A low-faced ball round (x, y, u): 6 corners round, 3 up.</summary>
        internal static void Ball(CragFrame w, double x, double y, double u, double radius, int of)
        {
            const int sides = 6;
            Vec3[] last = null;
            for (int r = 0; r <= 2; r++)
            {
                double turn = (r - 1) * 0.9, wide = radius * Math.Cos(turn);
                var ring = new Vec3[sides];
                for (int k = 0; k < sides; k++) ring[k] = At(w, x + wide * Math.Cos(k * Math.PI / 3), y + radius * Math.Sin(turn), u + wide * Math.Sin(k * Math.PI / 3));
                if (last != null) Loft(w, last, ring, of, true);
                last = ring;
            }
            Vec3 top = At(w, x, y + radius, u);
            for (int k = 0; k < sides; k++) Flat(w.Parts[of], last[k], top, last[(k + 1) % sides]);
        }

        // A point of four sides from a square round (x, y, u), long metres the way it points, which is up the hill
        private static void Spike(CragFrame w, Vec3 way, double x, double y, double u, double thick, double lengthwise, int of)
        {
            Vec3 tip = At(w, x, y, u) + way * (float)lengthwise;
            var ring = new[] { At(w, x + thick, y, u), At(w, x, y - thick, u), At(w, x - thick, y, u), At(w, x, y + thick, u) };
            for (int k = 0; k < 4; k++) Flat(w.Parts[of], ring[k], ring[(k + 1) % 4], tip);
        }

        /// <summary>A thin bar of three sides from a to b.</summary>
        internal static void Bar(CragFrame w, Vec3 a, Vec3 b, double thick, int of)
        {
            Vec3 along = (b - a).Normalized(), side = Vec3.Cross(along, Math.Abs(along.Y) > 0.9f ? new Vec3(1f, 0f, 0f) : Vec3.Up).Normalized(), up = Vec3.Cross(side, along);
            var round = new Vec3[3];
            for (int k = 0; k < 3; k++) round[k] = side * (float)(thick * Math.Cos(k * 2.0944)) + up * (float)(thick * Math.Sin(k * 2.0944));
            for (int k = 0; k < 3; k++)
            {
                Vec3 one = round[k], two = round[(k + 1) % 3];
                Thin(w.Parts[of], a + one, b + one, a + two);
                Thin(w.Parts[of], a + two, b + one, b + two);
            }
        }

        // Flat leaves out faces as narrow as a line's
        private static void Thin(ArtPart part, Vec3 a, Vec3 b, Vec3 c)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a).Normalized();
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
            for (int k = 0; k < 3; k++) part.Normals.Add(normal);
        }

        #endregion
    }
}
