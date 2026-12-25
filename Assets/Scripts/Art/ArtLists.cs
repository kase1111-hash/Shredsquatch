using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Lists used over and over by the models that are built only to be made into a mesh and thrown away:
    /// a chunk's ground cover, trees and plants. Each would otherwise grow its own from nothing, and in a
    /// browser all the garbage of one frame adds up, because it is cleared only when the frame is over.
    /// Holds a few lists of up to MaxKept entries together; what is given back past that is let go.
    /// Main thread only, as the building of chunks is.
    /// </summary>
    public static class ArtLists<T>
    {
        public const int MaxLists = 16;

        /// <summary>The entries all the lists waiting here may have room for (3 MB of Vec3).</summary>
        public const int MaxKept = 1 << 18;

        private static readonly List<List<T>> _free = new List<List<T>>(MaxLists);
        private static int _kept;

        /// <summary>How many lists wait here, and how many entries they have room for.</summary>
        public static int Count => _free.Count;
        public static int Kept => _kept;

        /// <summary>An empty list, the roomiest there is.</summary>
        public static List<T> Take()
        {
            int best = -1;
            for (int i = 0; i < _free.Count; i++)
            {
                if (best < 0 || _free[i].Capacity > _free[best].Capacity) best = i;
            }
            if (best < 0) return new List<T>();

            List<T> list = _free[best];
            _free[best] = _free[_free.Count - 1];
            _free.RemoveAt(_free.Count - 1);
            _kept -= list.Capacity;
            return list;
        }

        /// <summary>Give a list back. Whoever does must not touch it again.</summary>
        public static void Give(List<T> list)
        {
            if (list == null || list.Capacity == 0 || _free.Count >= MaxLists || _kept + list.Capacity > MaxKept) return;

            list.Clear();
            _free.Add(list);
            _kept += list.Capacity;
        }

        public static void Clear()
        {
            _free.Clear();
            _kept = 0;
        }
    }
}
