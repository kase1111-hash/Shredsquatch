using Shredsquatch.Terrain;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// Remembers which stretches of the runs near the rider have a ride on them. To know it for one means walking down the whole of
    /// it, which is too much for every stretch at once in one frame: this looks at one a search (Begin) and says whether
    /// any were left over (Pending).
    /// </summary>
    public sealed class SleighFinder
    {
        // Two or three tracks across, and the segments a search reaches over: room for both, and a ring of it
        private const int Kept = 64;

        private struct Entry
        {
            public bool Known, Has;
            public int Seed, Track, Segment;
            public SleighRide Ride;
        }

        private readonly Entry[] _kept = new Entry[Kept];
        private int _next;
        private bool _looked;

        /// <summary>The last search left something for the next: its answer is not to be trusted yet.</summary>
        public bool Pending { get; private set; }

        /// <summary>A new search: it may look at one more stretch.</summary>
        public void Begin()
        {
            _looked = Pending = false;
        }

        /// <summary>Forget all of it: another slope.</summary>
        public void Clear()
        {
            for (int i = 0; i < _kept.Length; i++) _kept[i] = default;
            Begin();
        }

        internal bool TryRide(int seed, TerrainFeatureSettings s, int track, int segment, out SleighRide ride)
        {
            for (int i = 0; i < _kept.Length; i++)
            {
                ref Entry entry = ref _kept[i];
                if (!entry.Known || entry.Seed != seed || entry.Track != track || entry.Segment != segment) continue;
                ride = entry.Ride;
                return entry.Has;
            }

            ride = default;
            if (_looked)
            {
                Pending = true;
                return false;
            }
            _looked = true;
            bool has = SleighLayout.TryRide(seed, s, track, segment, out ride);
            _kept[_next] = new Entry { Known = true, Has = has, Seed = seed, Track = track, Segment = segment, Ride = ride };
            _next = (_next + 1) % Kept;
            return has;
        }
    }
}
