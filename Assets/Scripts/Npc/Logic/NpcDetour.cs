using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// One rider's way round a crag, a canyon, a mine shaft or an A-frame cabin, on open snow. A crag comes to a point uphill, so the choice of side
    /// is made once, well above it, and kept until the rider is past: judged again every frame, a rider
    /// swinging across the point would change its mind and run into it. Course space, plain state,
    /// no engine.
    /// </summary>
    public sealed class NpcDetour
    {
        /// <summary>How far down its line a rider looks for a crag, metres.</summary>
        public const double Look = 60;

        private double _x, _z;

        /// <summary>The rider is on its way round one.</summary>
        public bool Active { get; private set; }

        /// <summary>Course x it is heading for while Active: the rider's own line moves there.</summary>
        public float X => (float)_x;

        public void Clear()
        {
            Active = false;
        }

        /// <summary>
        /// Look down the hill from course (x, z) for a crag in the way: straight below (it goes round on the
        /// side it is on), on the rider's own line (homeX), or where the turn it is in (heading, radians
        /// off the fall line) takes it. Call a few times a
        /// second; a detour under way is kept until its place is reached.
        /// </summary>
        public void Update(int seed, TerrainFeatureSettings features, double x, double z, float heading, float lookAhead, double homeX)
        {
            if (Active && z < _z - 1) return;

            // Straight below, it goes round on the side it is on
            Active = TryWayRound(seed, features, x, z, x, z + Look, out _x, out _z);
            if (Active) return;

            // Straight below is free, but the turn it is in would swing it into one: it rides straight on past
            double reach = 1.5 * lookAhead;
            if (TryWayRound(seed, features, x, z, x + Math.Tan(heading) * reach, z + reach, out _, out _z))
            {
                _x = x;
                Active = true;
                return;
            }

            Active = TryWayRound(seed, features, x, z, homeX, z + Look, out _x, out _z);
        }

        // A crag first, then a canyon or a mine shaft, then an A-frame cabin
        private static bool TryWayRound(int seed, TerrainFeatureSettings features, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            return CragLayout.TryWayRound(seed, features, fromX, fromZ, toX, toZ, out x, out z)
                || BigRideLayout.TryWayRound(seed, features, fromX, fromZ, toX, toZ, true, out x, out z)
                || AFrameLayout.TryWayRound(seed, features, fromX, fromZ, toX, toZ, out x, out z);
        }

        /// <summary>The heading for the place the detour goes by, from course (x, z).</summary>
        public float Heading(double x, double z)
        {
            return NpcSteering.HeadingTo((float)(x - _x), 0f, (float)Math.Max(6, _z - z));
        }
    }
}
