using Shredsquatch.Art;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The perch spots of every tree the Art kit builds (each pine, birch and snag variant),
    /// worked out once and kept, and the scratch space for seating a flock, so perching one
    /// costs no allocation. One per bird species; not shared between threads.
    /// </summary>
    public sealed class BirdCrowns
    {
        private static readonly ArtKind[] Kinds = { ArtKind.Pine, ArtKind.Birch, ArtKind.DeadTree };

        private readonly BirdPerchSpot[][] _crowns;
        private readonly BirdPerchSpot[][] _owlSeats;
        private readonly BirdPerchSpot[] _scratch = new BirdPerchSpot[BirdPerch.MaxCandidates];
        private readonly float[] _scores = new float[BirdPerch.MaxCandidates];
        private readonly bool[] _taken = new bool[BirdPerch.MaxCandidates];
        private int _warmed;

        public BirdCrowns()
        {
            int count = 0;
            for (int k = 0; k < Kinds.Length; k++) count += ArtLibrary.VariantCount(Kinds[k]);
            _crowns = new BirdPerchSpot[count][];
            _owlSeats = new BirdPerchSpot[count][];
        }

        /// <summary>Crowns there are to work out (one per kind and variant).</summary>
        public int CrownCount => _crowns.Length;

        /// <summary>Work out one more crown ahead of time, and with owls its seats for them. True once every crown is ready.</summary>
        public bool WarmOne(bool owls = false)
        {
            while (_warmed < _crowns.Length && _crowns[_warmed] != null) _warmed++;
            if (_warmed >= _crowns.Length) return true;

            Locate(_warmed, out ArtKind kind, out int variant);
            Crown(kind, variant);
            if (owls) PerchOwl(kind, variant, 0, 0f, 0f, out _);
            _warmed++;
            return _warmed >= _crowns.Length;
        }

        /// <summary>Forget every crown (they are worked out again when needed).</summary>
        public void Clear()
        {
            for (int i = 0; i < _crowns.Length; i++) _crowns[i] = null;
            for (int i = 0; i < _owlSeats.Length; i++) _owlSeats[i] = null;
            _warmed = 0;
        }

        /// <summary>Is kind a tree the Art kit builds (a crown with known perches)?</summary>
        public static bool IsTree(ArtKind kind)
        {
            return Index(kind, 0) >= 0;
        }

        /// <summary>
        /// Seat count birds on the Art kit's tree of kind and variant, favouring the side toward
        /// (towardX, towardZ) in the tree's own space. Writes their spots to output, in the tree
        /// model's own space; returns how many (0: not such a tree). The same seed seats them
        /// the same way.
        /// </summary>
        public int Perch(ArtKind kind, int variant, int count, int seed, float towardX, float towardZ,
            BirdPerchSpot[] output)
        {
            BirdPerchSpot[] crown = Crown(kind, variant);
            if (crown == null) return 0;
            return BirdPerch.Choose(crown, crown.Length, count, seed, towardX, towardZ, output, _scores, _taken);
        }

        /// <summary>
        /// Seat count birds on any other tree, taken as a cone height metres tall: spots are
        /// metres from the foot of the trunk, the world's way up.
        /// </summary>
        public int PerchCone(float height, int count, int seed, float towardX, float towardZ, BirdPerchSpot[] output)
        {
            int candidates = BirdPerch.ConeCandidates(height, _scratch);
            return BirdPerch.Choose(_scratch, candidates, count, seed, towardX, towardZ, output, _scores, _taken);
        }

        /// <summary>
        /// Seat count birds on one of the tree line's glade trees, height metres tall (light: as the Low
        /// quality level draws it): spots are metres from the foot of the trunk, the world's way up.
        /// </summary>
        public int PerchTall(float height, bool light, int count, int seed, float towardX, float towardZ, BirdPerchSpot[] output)
        {
            int candidates = BirdPerch.TallCandidates(height, light, _scratch);
            return BirdPerch.Choose(_scratch, candidates, count, seed, towardX, towardZ, output, _scores, _taken);
        }

        /// <summary>
        /// The best seat for an owl on the Art kit's tree of kind and variant, on the side toward
        /// (towardX, towardZ) in the tree's own space: where its feet are, in the tree model's own
        /// space, and the way out from the tree. False when the tree has none.
        /// </summary>
        public bool PerchOwl(ArtKind kind, int variant, int seed, float towardX, float towardZ, out BirdPerchSpot seat)
        {
            seat = default;
            int index = Index(kind, variant);
            if (index < 0) return false;
            if (_owlSeats[index] == null) _owlSeats[index] = OwlPerch.Seats(kind, variant, Crown(kind, variant));
            return OwlPerch.Choose(_owlSeats[index], seed, towardX, towardZ, out seat);
        }

        // A kind's crown, worked out on first use (null: not a kind the Art kit builds as a tree)
        private BirdPerchSpot[] Crown(ArtKind kind, int variant)
        {
            int index = Index(kind, variant);
            if (index < 0) return null;
            if (_crowns[index] != null) return _crowns[index];

            Locate(index, out kind, out variant);
            int count = BirdPerch.Candidates(kind, variant, 0f, _scratch);
            var crown = new BirdPerchSpot[count];
            for (int i = 0; i < count; i++) crown[i] = _scratch[i];
            _crowns[index] = crown;
            return crown;
        }

        private static int Index(ArtKind kind, int variant)
        {
            int start = 0;
            for (int k = 0; k < Kinds.Length; k++)
            {
                int variants = ArtLibrary.VariantCount(Kinds[k]);
                if (Kinds[k] == kind) return start + ((variant % variants) + variants) % variants;
                start += variants;
            }
            return -1;
        }

        private static void Locate(int index, out ArtKind kind, out int variant)
        {
            for (int k = 0; k < Kinds.Length; k++)
            {
                int variants = ArtLibrary.VariantCount(Kinds[k]);
                if (index < variants)
                {
                    kind = Kinds[k];
                    variant = index;
                    return;
                }
                index -= variants;
            }
            kind = ArtKind.Pine;
            variant = 0;
        }
    }
}
