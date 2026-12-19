namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The trees that have had their flock this run (BirdRules.TreeKey), so none gets a second
    /// one. Only the most recent Capacity are kept: the rider never comes back up to the trees
    /// it left behind that long ago.
    /// </summary>
    public sealed class BirdTreeRing
    {
        public const int DefaultCapacity = 64;

        private readonly long[] _keys;
        private int _count;
        private int _next;

        public BirdTreeRing(int capacity = DefaultCapacity)
        {
            _keys = new long[capacity > 0 ? capacity : 1];
        }

        public int Capacity => _keys.Length;

        /// <summary>Trees remembered now (at most Capacity).</summary>
        public int Count => _count;

        public bool Contains(long key)
        {
            for (int i = 0; i < _count; i++)
            {
                if (_keys[i] == key) return true;
            }
            return false;
        }

        /// <summary>Remember a tree (once: a tree already remembered is not added again). The oldest is forgotten when full.</summary>
        public void Add(long key)
        {
            if (Contains(key)) return;

            _keys[_next] = key;
            _next = (_next + 1) % _keys.Length;
            if (_count < _keys.Length) _count++;
        }

        public void Clear()
        {
            _count = 0;
            _next = 0;
        }
    }
}
