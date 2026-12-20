using System;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The slots of the one track mesh. Every segment is two cross-sections of five points (ten
    /// vertices) with its own copy of both, so the index pattern never changes and a segment
    /// needs no neighbour: slots are handed out first in, first out, and once the ring is full
    /// the oldest mark (long behind the rider) is the one written over. Only the slots in use
    /// since the last Clear are drawn (the high-water mark), and only those claimed this frame
    /// are uploaded (one run of slots, or two when the ring wraps).
    /// </summary>
    public sealed class TrackRing
    {
        /// <summary>Two cross-sections of TrackProfile.Across points.</summary>
        public const int VerticesPerSegment = 2 * TrackProfile.Across;

        /// <summary>Four quads across, two triangles each.</summary>
        public const int IndicesPerSegment = (TrackProfile.Across - 1) * 6;

        private readonly float[] _expiry;
        private readonly TrackKind[] _kind;
        private int _next;
        private int _highWater;
        private int _dirtyStart;
        private int _dirtyCount;

        public TrackRing(int capacity)
        {
            if (capacity < 1 || capacity * VerticesPerSegment > 65536)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "A ring's vertices must fit 16-bit indices");
            }

            Capacity = capacity;
            _expiry = new float[capacity];
            _kind = new TrackKind[capacity];
        }

        public int Capacity { get; }

        /// <summary>Slots used since the last Clear: the ones drawn.</summary>
        public int HighWater => _highWater;

        /// <summary>Runs of slots claimed since ClearDirty (0, 1, or 2 when the ring wrapped).</summary>
        public int DirtyRuns
        {
            get
            {
                if (_dirtyCount == 0) return 0;
                if (_dirtyCount >= Capacity) return 1;
                return _dirtyStart + _dirtyCount <= Capacity ? 1 : 2;
            }
        }

        /// <summary>The next slot, first in first out: written over if it was in use. expiry is when the segment is gone.</summary>
        public int Claim(TrackKind kind, float expiry)
        {
            int slot = _next;
            _next = slot + 1 == Capacity ? 0 : slot + 1;
            if (_highWater < Capacity) _highWater++;

            if (_dirtyCount == 0) _dirtyStart = slot;
            if (_dirtyCount < Capacity) _dirtyCount++;

            _expiry[slot] = expiry;
            _kind[slot] = kind;
            return slot;
        }

        /// <summary>The index-th run of slots claimed since ClearDirty: its first slot and how many.</summary>
        public void DirtyRun(int index, out int start, out int count)
        {
            if (_dirtyCount >= Capacity)
            {
                start = 0;
                count = index == 0 ? Capacity : 0;
                return;
            }

            int end = _dirtyStart + _dirtyCount;
            if (end <= Capacity)
            {
                start = _dirtyStart;
                count = index == 0 ? _dirtyCount : 0;
                return;
            }

            if (index == 0)
            {
                start = _dirtyStart;
                count = Capacity - _dirtyStart;
            }
            else
            {
                start = 0;
                count = index == 1 ? end - Capacity : 0;
            }
        }

        /// <summary>The claimed slots have been uploaded.</summary>
        public void ClearDirty()
        {
            _dirtyCount = 0;
        }

        /// <summary>Everything gone: nothing drawn, the next claim takes slot 0.</summary>
        public void Clear()
        {
            _next = 0;
            _highWater = 0;
            _dirtyCount = 0;
        }

        public float ExpiryOf(int slot)
        {
            return _expiry[slot];
        }

        public TrackKind KindOf(int slot)
        {
            return _kind[slot];
        }

        /// <summary>Segments drawn and not yet gone at now (the same clock as the expiries).</summary>
        public int CountLive(float now)
        {
            int live = 0;
            for (int i = 0; i < _highWater; i++)
            {
                if (_expiry[i] > now) live++;
            }
            return live;
        }

        /// <summary>Segments of one kind drawn and not yet gone at now.</summary>
        public int CountLive(float now, TrackKind kind)
        {
            int live = 0;
            for (int i = 0; i < _highWater; i++)
            {
                if (_kind[i] == kind && _expiry[i] > now) live++;
            }
            return live;
        }

        /// <summary>
        /// The fixed index pattern for capacity segments. Section A (the start) is a slot's first
        /// five vertices and section B (the end) its last five, both left to right of travel;
        /// each quad between points j and j + 1 is wound (A_j, B_j, B_j+1), (B_j+1, A_j+1, A_j),
        /// as the terrain is, so it faces up.
        /// </summary>
        public static void FillIndices(ushort[] indices, int capacity)
        {
            const int across = TrackProfile.Across;
            int i = 0;
            for (int s = 0; s < capacity; s++)
            {
                int a = s * VerticesPerSegment;
                int b = a + across;
                for (int j = 0; j < across - 1; j++)
                {
                    indices[i++] = (ushort)(a + j);
                    indices[i++] = (ushort)(b + j);
                    indices[i++] = (ushort)(b + j + 1);

                    indices[i++] = (ushort)(b + j + 1);
                    indices[i++] = (ushort)(a + j + 1);
                    indices[i++] = (ushort)(a + j);
                }
            }
        }
    }
}
