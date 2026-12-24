using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The slab (CragStyle.Slab): one thick plate of pink granite that has slid down over a heap of sandy rubble and tipped up, so that its lower end is a
    /// kicker. Its last metres are swept bare: the lip.
    /// </summary>
    internal static class CragSlabArt
    {
        public const int SaltCragSlab = 395;

        // The plate, then the rubble it lies on, metres under the deck
        private static readonly double[] Beds = { 0.42, 1.75, 2.8, 4.2, 6.5, 12 }, BedsLight = { 0.42, 1.75, 4.2, 12 };

        public static void Add(CragFrame w, RockFaceArt.Built built)
        {
            CragDeck deck = CragDeck.For(in w.Crag, w.Ground);
            CragDeckArt.AddDeck(w, deck, built.Cap, Rock);
            CragDeckArt.Curtain(w, CragDeckArt.Round(w, deck, 0, SaltCragSlab, 2.7), w.Light ? BedsLight : Beds, (l, key) => Inset(w, l, key), l => l == 0 ? Rock : Dark);
            AddDrift(w, (a, u) => 0.45 * (deck.At(0, a, u) - GroundAt(w, a, u)) - 0.2);
            CragDeckArt.AddDeckSolid(w, deck, built.Solid);
        }

        private static double Inset(CragFrame w, int layer, int key)
        {
            if (layer == 0) return 0.18;
            return (layer % 2 == 1 ? 1.25 : 0.7) + 0.7 * U(w, 10 + layer, key, SaltCragSlab);
        }
    }
}
