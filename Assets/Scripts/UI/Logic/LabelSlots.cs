using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// A fixed number of label slots (the points popups, the speech bubbles): a free slot while
    /// there is one, otherwise the oldest label gives way to the new one. Nothing is allocated
    /// after construction, so handing out labels costs nothing per hit or shout.
    /// </summary>
    public sealed class LabelSlots
    {
        private readonly bool[] _live;
        private readonly int[] _order;      // when each slot was last handed out or refreshed
        private int _clock;

        public LabelSlots(int capacity)
        {
            capacity = Math.Max(1, capacity);
            _live = new bool[capacity];
            _order = new int[capacity];
        }

        public int Capacity => _live.Length;

        public int LiveCount { get; private set; }

        public bool IsLive(int slot)
        {
            return slot >= 0 && slot < _live.Length && _live[slot];
        }

        /// <summary>
        /// A slot for a new label: the first free one, or the oldest live one when all are taken
        /// (replaced is then true, and the caller reuses that label for the new one).
        /// </summary>
        public int Acquire(out bool replaced)
        {
            int slot = -1;
            for (int i = 0; i < _live.Length; i++)
            {
                if (!_live[i])
                {
                    slot = i;
                    break;
                }
            }

            replaced = slot < 0;
            if (replaced)
            {
                slot = Oldest();
            }
            else
            {
                _live[slot] = true;
                LiveCount++;
            }

            _order[slot] = Tick();
            return slot;
        }

        /// <summary>The live slot handed out (or refreshed) longest ago, or -1 when none is live.</summary>
        public int Oldest()
        {
            int oldest = -1;
            for (int i = 0; i < _live.Length; i++)
            {
                if (_live[i] && (oldest < 0 || _order[i] < _order[oldest])) oldest = i;
            }
            return oldest;
        }

        /// <summary>Count a live label as new again (a popup that a fresh hit added to), so it is not the next to go.</summary>
        public void Touch(int slot)
        {
            if (IsLive(slot)) _order[slot] = Tick();
        }

        public void Release(int slot)
        {
            if (!IsLive(slot)) return;
            _live[slot] = false;
            LiveCount--;
        }

        public void Clear()
        {
            Array.Clear(_live, 0, _live.Length);
            LiveCount = 0;
        }

        private int Tick()
        {
            // Billions of labels would be needed to get here; renumber rather than wrap
            if (_clock == int.MaxValue)
            {
                for (int i = 0; i < _order.Length; i++) _order[i] = 0;
                _clock = 0;
            }
            return ++_clock;
        }
    }
}
