namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The rider's list of kinds: what has been seen, how long each unseen kind has been in sight,
    /// and which new one is to be announced next, one at a time. Engine-free: WildlifeSpotting says
    /// what is in sight and keeps the list.
    /// </summary>
    public sealed class SpottingBook
    {
        private readonly float[] _held = new float[SpottingRules.KindCount];
        private readonly bool[] _sighted = new bool[SpottingRules.KindCount];
        private int _waiting;
        private float _rest;

        /// <summary>The kinds seen, a bit each (1 &lt;&lt; AnimalKind), announced or not.</summary>
        public int Seen { get; private set; }

        public int Count => SpottingRules.Count(Seen);

        /// <summary>Every kind has been seen and announced: there is nothing left to look out for.</summary>
        public bool IsFull => Seen == SpottingRules.All && _waiting == 0;

        /// <summary>Start over from what the save holds. Nothing of it is announced.</summary>
        public void Open(int seen)
        {
            Seen = seen & SpottingRules.All;
            _waiting = 0;
            _rest = 0f;
            for (int i = 0; i < SpottingRules.KindCount; i++)
            {
                _held[i] = 0f;
                _sighted[i] = false;
            }
        }

        public bool Has(AnimalKind kind)
        {
            return (Seen & Bit(kind)) != 0;
        }

        /// <summary>Is it worth looking for this kind in this look? Not once it is on the list, nor twice in one look.</summary>
        public bool Wants(AnimalKind kind)
        {
            int bit = Bit(kind);
            return bit != 0 && (Seen & bit) == 0 && !_sighted[(int)kind];
        }

        /// <summary>One of this kind is in plain sight in this look.</summary>
        public void Sight(AnimalKind kind)
        {
            if (Bit(kind) != 0) _sighted[(int)kind] = true;
        }

        /// <summary>The look is over; the last one was seconds ago. A kind out of sight starts from nothing again.</summary>
        public void EndLook(float seconds)
        {
            for (int i = 0; i < SpottingRules.KindCount; i++)
            {
                if (!_sighted[i])
                {
                    _held[i] = 0f;
                    continue;
                }
                _sighted[i] = false;

                // The first look only starts the clock
                _held[i] = _held[i] > 0f ? _held[i] + seconds : 1e-4f;
                if (_held[i] >= SpottingRules.HoldSeconds) Add((AnimalKind)i);
            }
        }

        /// <summary>Onto the list, to be announced in its turn. False when it was there already.</summary>
        public bool Add(AnimalKind kind)
        {
            int bit = Bit(kind);
            if (bit == 0 || (Seen & bit) != 0) return false;
            Seen |= bit;
            _waiting |= bit;
            return true;
        }

        /// <summary>Time goes by: a new kind to announce now, and the how-manyth it is; one at a time with a pause between.</summary>
        public bool TryAnnounce(float dt, out AnimalKind kind, out int count)
        {
            kind = AnimalKind.Bird;
            count = 0;
            if (_rest > 0f) _rest -= dt;
            if (_waiting == 0 || _rest > 0f) return false;

            for (int i = 0; i < SpottingRules.KindCount; i++)
            {
                if ((_waiting & (1 << i)) == 0) continue;
                _waiting &= ~(1 << i);
                _rest = SpottingRules.LineSeconds;
                kind = (AnimalKind)i;
                count = SpottingRules.Count(Seen & ~_waiting);
                return true;
            }
            return false;
        }

        private static int Bit(AnimalKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < SpottingRules.KindCount ? 1 << index : 0;
        }
    }
}
