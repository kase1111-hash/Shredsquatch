using Shredsquatch.Terrain;

namespace Shredsquatch.Film
{
    /// <summary>
    /// The timetable: what the two of them do next, and next, for as long as anybody watches. Dealt from a
    /// deck with everything in it, shuffled anew each time through, so nothing is missed for long, nothing
    /// comes twice running and nobody can say what comes next. The falls have fixed places in it: about one a
    /// minute. The same seed always deals the same.
    /// </summary>
    public sealed class SasquatchFilmScript
    {
        public const int SaltDeal = 650, SaltWho = 651, SaltRest = 652, SaltRoll = 653;

        /// <summary>Entries in a deck, and the places of the two of them that are falls.</summary>
        public const int Deck = 15;
        public const int FirstFall = 4, SecondFall = 11;

        public const double ShortestRest = 1.4, LongestRest = 3.4;

        // How often it is the small one that falls
        private const double BuddyFalls = 0.22;

        private readonly int _seed;
        private readonly SasquatchFilmBeat[] _cards =
        {
            SasquatchFilmBeat.HighFive, SasquatchFilmBeat.Carve, SasquatchFilmBeat.Braid, SasquatchFilmBeat.Hops, SasquatchFilmBeat.Grabs,
            SasquatchFilmBeat.Spin, SasquatchFilmBeat.Flip, SasquatchFilmBeat.Race, SasquatchFilmBeat.Wave, SasquatchFilmBeat.Howl,
            SasquatchFilmBeat.FistPump, SasquatchFilmBeat.Wiggle, SasquatchFilmBeat.Snowball
        };

        public SasquatchFilmScript(int seed)
        {
            _seed = seed;
        }

        /// <summary>How many have been dealt.</summary>
        public int Dealt { get; private set; }

        public SasquatchFilmTurn Next()
        {
            int n = Dealt++, place = n % Deck;
            if (place == 0) Shuffle(n / Deck);

            bool falls = place == FirstFall || place == SecondFall;
            SasquatchFilmBeat beat = falls ? SasquatchFilmBeat.Tumble : _cards[place - (place > FirstFall ? 1 : 0) - (place > SecondFall ? 1 : 0)];
            return new SasquatchFilmTurn
            {
                Beat = beat,
                Buddys = Roll(n, SaltWho) < (falls ? BuddyFalls : 0.5),
                Rest = ShortestRest + (LongestRest - ShortestRest) * Roll(n, SaltRest),
                Roll = Roll(n, SaltRoll)
            };
        }

        private double Roll(int n, int salt) => TerrainFeatures.U01(_seed, n, 0, salt);

        private void Shuffle(int deck)
        {
            SasquatchFilmBeat last = _cards[_cards.Length - 1];
            for (int i = _cards.Length - 1; i > 0; i--)
            {
                int from = deck == 0 ? 1 : 0;      // the first thing anybody sees them do is the high five
                int j = from + (int)(TerrainFeatures.Hash(_seed, deck, i, SaltDeal) % (uint)(i + 1 - from));
                (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
            }

            // The end of one deck and the start of the next must not be the same
            if (deck > 0 && _cards[0] == last) (_cards[0], _cards[1]) = (_cards[1], _cards[0]);
        }
    }
}
