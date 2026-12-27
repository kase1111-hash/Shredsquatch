using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The slab (CragStyle.Slab): one thick plate of pink granite that has slid down over a heap of sandy rubble and tipped up, so that its lower end is a
    /// kicker. Its last metres are swept bare: the lip. Half way down water has run over it and frozen: there the snow is gone from between its rims and a
    /// sheet of clear ice (verglas) lies on the stone, on which a board has no grip. It ends well before the takeoff.
    /// </summary>
    public static class CragSlabArt
    {
        public const int SaltCragSlab = 395;

        /// <summary>The ice begins and ends this far down from the rock's point (m).</summary>
        public const double IceFrom = 11, IceTo = 17;

        /// <summary>The part the ice is drawn in: a sheet to be seen through, this far (m) over the stone and hiding this much of it, or on light settings the stone itself, wet and shining.</summary>
        public const string IcePart = "Verglas";
        public const double IceOver = 0.08;
        public const float IceAlpha = 0.35f;
        public static readonly ArtColor IceColor = new ArtColor(0.62f, 0.86f, 1.00f), WetColor = new ArtColor(0.52f, 0.60f, 0.70f);

        // The plate, then the rubble it lies on, metres under the deck
        private static readonly double[] Beds = { 0.42, 1.75, 2.8, 4.2, 6.5, 12 }, BedsLight = { 0.42, 1.75, 4.2, 12 };

        internal static void Add(CragFrame w, RockFaceArt.Built built)
        {
            CragDeck deck = CragDeck.For(in w.Crag, w.Ground);
            var ice = new ArtPart { Name = IcePart, Color = w.Light ? WetColor : IceColor, Smoothness = w.Light ? 0.9f : 0.95f };
            CragDeckArt.AddDeck(w, deck, built.Cap, Rock, built.Ice, IceFrom, IceTo, w.Light ? ice : null);
            if (!w.Light) AddSheet(w, deck, ice);
            built.Model.Parts.Add(ice);
            CragDeckArt.Curtain(w, CragDeckArt.Round(w, deck, 0, SaltCragSlab, 2.7), w.Light ? BedsLight : Beds, (l, key) => Inset(w, l, key), l => l == 0 ? Rock : Dark);
            AddDrift(w, (a, u) => 0.45 * (deck.At(0, a, u) - GroundAt(w, a, u)) - 0.2);
            CragDeckArt.AddDeckSolid(w, deck, built.Solid);
        }

        // The sheet of ice: its edge wanders and is drawn down to the stone, which it never quite reaches the rims of
        private static void AddSheet(CragFrame w, CragDeck deck, ArtPart ice)
        {
            const int rows = 5, columns = 4;
            var last = new Vec3[columns + 1];
            var next = new Vec3[columns + 1];
            for (int r = 0; r <= rows; r++)
            {
                bool end = r == 0 || r == rows;
                double t = r == 0 ? 0 : r == rows ? 1 : (r - 0.6) / (rows - 1.2);
                for (int c = 0; c <= columns; c++)
                {
                    bool side = c == 0 || c == columns;
                    double u = CragParts.Lerp(IceFrom + 0.05, IceTo - 0.05, t);
                    if (end && !side) u += (r == 0 ? 0.5 : -0.5) * U(w, 40 + r, c, SaltCragSlab);
                    double left = deck.Left(u) + CragDeckArt.Rim, right = deck.Right(u) - CragDeckArt.Rim;
                    double a = c == 0 ? left : c == columns ? right : CragParts.Lerp(left, right, c == 1 ? 0.12 : c == 2 ? 0.5 : 0.88);
                    if (side) a += (c == 0 ? 1 : -1) * (0.03 + (end ? 0.6 : 0.35) * U(w, 50 + r, c, SaltCragSlab));
                    next[c] = At(w, a, deck.At(0, a, u) + (end || side ? 0.01 : IceOver), u);
                }
                for (int c = 0; r > 0 && c < columns; c++)
                {
                    Flat(ice, last[c], next[c], last[c + 1]);
                    Flat(ice, last[c + 1], next[c], next[c + 1]);
                }
                Vec3[] swap = last;
                last = next;
                next = swap;
            }
        }

        private static double Inset(CragFrame w, int layer, int key)
        {
            if (layer == 0) return 0.18;
            return (layer % 2 == 1 ? 1.25 : 0.7) + 0.7 * U(w, 10 + layer, key, SaltCragSlab);
        }
    }
}
