using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The watchdog for a rider held up in a building, engine-free: less than Metres across the floor in
    /// Seconds without braking, on the snow or not, or pacing to and fro and getting no further down
    /// (PacingWatch), and they are put on open floor ahead. The heading
    /// never turns back uphill, so a corner closed on its downhill side would hold them for good.
    /// Also the spots ahead that are tried, nearest first.
    /// </summary>
    public sealed class IndoorRescue
    {
        public const float Seconds = 4f;
        public const float Metres = 1f;

        /// <summary>Held up again this soon after a rescue: the next one goes further.</summary>
        public const float AgainSeconds = 12f;

        // Spots ahead: rows down the mountain, each tried from the middle out
        private const float RowStep = 4f;
        private static readonly float[] Across = { 0f, 3f, -3f, 6f, -6f, 9f, -9f };
        public const int Rows = 20;
        public const int PerRow = 7;
        public const int SpotCount = Rows * PerRow;

        private float _still;
        private float _fromX, _fromZ;
        private PacingWatch _pacing;
        private float _sinceRescue = float.MaxValue;

        /// <summary>The last rescue was a moment ago: it did not help.</summary>
        public bool Again => _sinceRescue < AgainSeconds;

        /// <summary>One frame. watching: in a building, able to ride and not braking. True once when the rider needs a hand.</summary>
        public bool Tick(bool watching, float x, float z, float dt)
        {
            if (dt > 0f && _sinceRescue < float.MaxValue) _sinceRescue += dt;
            if (!watching)
            {
                Clear();
                return false;
            }

            float dx = x - _fromX, dz = z - _fromZ;
            if (_still <= 0f || !(dx * dx + dz * dz < Metres * Metres))
            {
                _fromX = x;
                _fromZ = z;
                _still = 0f;
            }
            if (dt > 0f) _still += dt;
            bool pacing = _pacing.Tick(x, z, dt);
            if (_still < Seconds && !pacing) return false;
            Clear();
            return true;
        }

        private void Clear()
        {
            _still = 0f;
            _pacing.Clear();
        }

        /// <summary>The rider was put ahead.</summary>
        public void Rescued()
        {
            Clear();
            _sinceRescue = 0f;
        }

        public void Reset()
        {
            Clear();
            _sinceRescue = float.MaxValue;
        }

        /// <summary>The offset (dx across, dz downhill, always ahead) of a spot, nearest row first.</summary>
        public static void Spot(int index, out float dx, out float dz)
        {
            int i = Math.Max(0, Math.Min(SpotCount - 1, index));
            dx = Across[i % PerRow];
            dz = RowStep * (1 + i / PerRow);
        }
    }
}
