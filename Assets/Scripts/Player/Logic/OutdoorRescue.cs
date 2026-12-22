using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The watchdog for a rider held on the mountain, engine-free: the board shows speed, or pushes on
    /// something, and hardly any ground goes by. Whatever it is that holds them (a pocket in the rock along a
    /// cliff's lip, the end of a terrace), nothing the rider can press gets them off it, as the heading never
    /// turns back uphill, so they are put on open snow a little further down. Someone who stands still on
    /// purpose shows no speed or brakes, and is left alone. Also the spots tried, nearest first.
    /// </summary>
    public sealed class OutdoorRescue
    {
        /// <summary>Held: under Metres across the ground in Seconds...</summary>
        public const float Seconds = 3f, Metres = 1f;
        /// <summary>...while the board claims to have gone this far (m), or has pushed on something for PushedShare of the time.</summary>
        public const float ShownMetres = 4f, PushedShare = 0.7f;

        /// <summary>Held as well: to and fro in the same few metres for longer.</summary>
        public const float WideSeconds = 9f, WideMetres = 4f, WideShown = 18f;

        /// <summary>Held up again this soon after a rescue: the next one goes FurtherMetres at least.</summary>
        public const float AgainSeconds = 12f, FurtherMetres = 14f;

        /// <summary>A rider put down gets going at this speed (km/h).</summary>
        public const float SpeedKmh = 25f;

        // Rows down the mountain, each tried from the middle out
        private const float FirstRow = 3f, RowStep = 3f, AcrossStep = 2.5f;
        public const int Rows = 14;
        public const int PerRow = 11;
        public const int SpotCount = Rows * PerRow;

        private struct Watch
        {
            private float _x, _z, _time, _shown, _pushed;
            private bool _on;

            public void Clear() => _on = false;
            public void Shift(float dx, float dz) { _x += dx; _z += dz; }

            public bool Tick(float x, float z, float shown, bool pushing, float dt, float metres, float seconds, float shownMetres, float pushedShare)
            {
                float dx = x - _x, dz = z - _z;
                if (!_on || !(dx * dx + dz * dz < metres * metres))
                {
                    _on = true;
                    _x = x;
                    _z = z;
                    _time = _shown = _pushed = 0f;
                }
                _time += dt;
                _shown += shown * dt;
                if (pushing) _pushed += dt;
                return _time >= seconds && (_shown >= shownMetres || _pushed >= pushedShare * _time);
            }
        }

        private Watch _near, _wide;
        private PacingWatch _pacing;
        private float _sinceRescue = float.MaxValue;

        /// <summary>The last rescue was a moment ago: it did not help.</summary>
        public bool Again => _sinceRescue < AgainSeconds;

        /// <summary>
        /// One frame. watching: outdoors, on the ground, able to ride and not braking. x, z: where the rider is.
        /// speed: the board's own, m/s, whatever the body does. pushing: on something upright. True once the
        /// rider needs a hand, and every frame until they are moved or move.
        /// </summary>
        public bool Tick(bool watching, float x, float z, float speed, bool pushing, float dt)
        {
            if (!(dt > 0f)) return false;
            if (_sinceRescue < float.MaxValue) _sinceRescue += dt;
            if (!watching)
            {
                TryLater();
                return false;
            }

            float shown = speed > 0f ? speed : 0f;
            bool held = _near.Tick(x, z, shown, pushing, dt, Metres, Seconds, ShownMetres, PushedShare);
            bool round = _wide.Tick(x, z, shown, false, dt, WideMetres, WideSeconds, WideShown, 2f);
            bool pacing = _pacing.Tick(x, z, dt);   // wider pockets than that
            return held || round || pacing;
        }

        /// <summary>No spot would do just now: look again after a while, not every frame.</summary>
        public void TryLater()
        {
            _near.Clear();
            _wide.Clear();
            _pacing.Clear();
        }

        /// <summary>The rider was put further down.</summary>
        public void Rescued()
        {
            TryLater();
            _sinceRescue = 0f;
        }

        public void Reset()
        {
            TryLater();
            _sinceRescue = float.MaxValue;
        }

        /// <summary>The world moved: what is remembered of where the rider was moves with it.</summary>
        public void Shift(float dx, float dz)
        {
            _near.Shift(dx, dz);
            _wide.Shift(dx, dz);
            _pacing.Shift(dx, dz);
        }

        /// <summary>The offset (dx across, dz downhill, always ahead) of a spot, nearest row first.</summary>
        public static void Spot(int index, out float dx, out float dz)
        {
            int i = Math.Max(0, Math.Min(SpotCount - 1, index));
            int place = i % PerRow;
            dx = AcrossStep * ((place + 1) / 2) * (place % 2 == 1 ? 1f : -1f);
            dz = FirstRow + RowStep * (i / PerRow);
        }
    }
}
