using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The ledge (CragStyle.Ledge): a long flat rock that the hill falls away from, snow on top to ride on, a band of orange lichen
    /// all round under the snow so that its edge is seen from above, and broken grey beds under that.
    /// </summary>
    internal static class CragLedgeArt
    {
        public const int SaltCragLedge = 394;

        // The lichen's band, then the beds, metres under the deck
        private static readonly double[] Beds = { 0.42, 1.15, 2.5, 3.9, 5.7, 8, 12, 18 }, BedsLight = { 0.42, 1.15, 3.9, 8, 18 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            CragDeck deck = CragDeck.For(in w.Crag, w.Ground);
            CragDeckArt.AddDeck(w, deck, built.Cap, Dark);
            CragDeckArt.Curtain(w, CragDeckArt.Round(w, deck, 0, SaltCragLedge, 3.6), w.Light ? BedsLight : Beds, (l, key) => Inset(w, l, key), l => l == 0 ? Dark : Rock);
            CragDeckArt.Arrows(w, deck, 0, 11, 4.5, 2, 2.6, Dark);
            AddDrift(w, (a, u) => 0.45 * (deck.At(0, a, u) - GroundAt(w, a, u)) - 0.2);
            CragDeckArt.AddDeckSolid(w, deck, built.Solid);
        }

        // Every other bed is eaten back, and each stone in a bed stands out as it likes
        private static double Inset(CragFrame w, int layer, int key)
        {
            if (layer == 0) return 0.20;
            return (layer % 2 == 1 ? 0.95 : 0.35) + 0.70 * U(w, 10 + layer, key, SaltCragLedge);
        }
    }
}
