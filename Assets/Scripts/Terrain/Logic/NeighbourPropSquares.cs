using System;
using System.Collections.Generic;
using Shredsquatch.Props;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The squares of ground that the props of the chunks round one chunk keep for themselves
    /// (PropLayout.ReserveRadius), for what a chunk builds up to its edges and over them: the
    /// tree runs' edge trees and the groomed runs' fence and light spans. The chunk's own props
    /// are in its reservations already. A neighbour's are planned here, lazily, one 64 m prop
    /// cell at a time and only for the cells within Reach of a point asked about, so a point
    /// away from the chunk's edges plans nothing.
    ///
    /// Props are a pure function of the seed and position (PropLayout), so these are the
    /// neighbour's own squares, but for one thing: the neighbour's park features, unknown here,
    /// can drop a sign or send a scattered prop on to its next spot. Planned without them, such
    /// a prop is kept clear of where it would have stood, and a spot it moved to is not seen.
    /// </summary>
    public sealed class NeighbourPropSquares
    {
        /// <summary>Further than any prop's square reaches from its centre (a decorated tree's 3.4 m).</summary>
        public const double Reach = 4;

        private struct Square
        {
            public double X, Z, R;
        }

        private readonly Func<double, double, double> _cover;
        private readonly List<PropPlan> _plans = new List<PropPlan>();
        private readonly List<long> _cells = new List<long>();
        private readonly List<Square> _squares = new List<Square>();

        private int _seed;
        private TerrainFeatureSettings _settings;
        private double _minX, _minZ, _maxX, _maxZ;
        private bool _begun;

        /// <summary>cover is how thickly the trees stand at a world point, as the chunks plan their props with.</summary>
        public NeighbourPropSquares(Func<double, double, double> cover)
        {
            _cover = cover;
        }

        /// <summary>Prop cells planned since Begin.</summary>
        public int PlannedCells => _cells.Count;

        /// <summary>
        /// Starts on the chunk that covers the world rectangle [minX, maxX) x [minZ, maxZ): its
        /// own props are left out (they are in its reservations).
        /// </summary>
        public void Begin(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ)
        {
            _seed = seed;
            _settings = s;
            _minX = minX;
            _minZ = minZ;
            _maxX = maxX;
            _maxZ = maxZ;
            _cells.Clear();
            _squares.Clear();
            _begun = true;
        }

        /// <summary>True if world point (x, z) is on the square of a prop that stands outside the chunk.</summary>
        public bool Contains(double x, double z)
        {
            if (!_begun || double.IsNaN(x) || double.IsNaN(z)) return false;

            int cx0 = (int)Math.Floor((x - Reach) / PropLayout.Cell);
            int cx1 = (int)Math.Floor((x + Reach) / PropLayout.Cell);
            int cz0 = (int)Math.Floor((z - Reach) / PropLayout.Cell);
            int cz1 = (int)Math.Floor((z + Reach) / PropLayout.Cell);
            for (int cz = cz0; cz <= cz1; cz++)
            {
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    PlanCell(cx, cz);
                }
            }

            for (int i = 0; i < _squares.Count; i++)
            {
                Square square = _squares[i];
                if (Math.Abs(x - square.X) <= square.R && Math.Abs(z - square.Z) <= square.R) return true;
            }
            return false;
        }

        // A cell lined up with the prop grid plans exactly as it does inside its own chunk
        private void PlanCell(int cx, int cz)
        {
            double left = cx * PropLayout.Cell;
            double top = cz * PropLayout.Cell;
            double right = left + PropLayout.Cell;
            double bottom = top + PropLayout.Cell;

            // The chunk's own ground: its props are its own
            if (left >= _minX && right <= _maxX && top >= _minZ && bottom <= _maxZ) return;

            long key = ((long)cx << 32) | (uint)cz;
            if (_cells.Contains(key)) return;
            _cells.Add(key);

            _plans.Clear();
            PropLayout.Plan(_seed, _settings, left, top, right, bottom, _cover, null, _plans);
            for (int i = 0; i < _plans.Count; i++)
            {
                PropPlan plan = _plans[i];
                if (plan.X >= _minX && plan.X < _maxX && plan.Z >= _minZ && plan.Z < _maxZ) continue;
                _squares.Add(new Square { X = plan.X, Z = plan.Z, R = PropLayout.ReserveRadius(plan) });
            }
            _plans.Clear();
        }
    }
}
