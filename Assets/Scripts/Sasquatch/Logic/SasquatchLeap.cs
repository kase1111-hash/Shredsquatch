using System;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The Sasquatch's feet at a cliff. Over the snow it keeps them on the snow; where the snow drops
    /// away under its next step it runs on off the edge and falls, and where it stands up like a wall in
    /// front it leaps up it. Only its height is worked out here: it closes on the rider at its own pace
    /// all the while. Plain state, one per Sasquatch. It remembers no height, only speeds, so the world
    /// may be moved under it between two frames.
    /// </summary>
    public sealed class SasquatchLeap
    {
        /// <summary>m/s^2: it falls as a rider does.</summary>
        public const float Gravity = 20f;

        /// <summary>m: snow this far under its feet, or over them, is a cliff and not a slope.</summary>
        public const float Step = 2f;

        /// <summary>m/s: it climbs a wall no faster than this.</summary>
        public const float UpSpeed = 12f;

        /// <summary>
        /// Rise per metre (over and under) past which the snow at its feet is a cliff's face. The snow's
        /// grid draws a cliff over 4 m, so at a small step a frame its feet would run down it.
        /// </summary>
        public const float FaceSlope = 0.95f;

        /// <summary>m ahead (one cell of the snow's grid) that the snow is looked at, to tell a cliff from a short steep bit.</summary>
        public const float Look = 4f;

        /// <summary>m from the snow, over or under: no cliff on the mountain is as high, so further off than this it is lost, not leaping.</summary>
        public const float Most = 40f;

        /// <summary>
        /// Change of slope within one step that is an edge, where the snow ahead lies past it by more than
        /// Step. The step that first crosses the edge is only partly on the face, so its slope alone may
        /// look like a hill's.
        /// </summary>
        public const float EdgeBreak = 0.35f;

        // Snow heaped over a tunnel is looked for from this far over its feet when the rider is up there: it leaps up on to it. Whose feet are
        // further than OnAHeap over the mountain's own snow is on it, or over it (m)
        private const float MoundUp = 20f, MoundStep = 2.5f, OnAHeap = 0.3f;

        /// <summary>
        /// m: the heap under its next step is looked for from this much higher up than its feet are now, or on a steep flank that step would seem to lead into the tunnel.
        /// </summary>
        public const float Climb = 1.5f;

        /// <summary>
        /// From how far over its feet the snow heaped over a tunnel beside it or under it is looked for (m), NaN when not at all: a rider up on it (or over it, in a
        /// jump) is followed up there, and whoever is on it already stays on it down to its foot. After a rider in the tunnel it runs on the mountain's own snow, in
        /// at the mouth. over, riderOver: how far its feet and the rider's are over that snow. For one who is not in the tunnel itself.
        /// </summary>
        public static float MoundReach(float over, float riderOver, bool riderUnder)
        {
            if (over > Step) return MoundStep;
            if (!riderUnder && riderOver > OnAHeap) return MoundUp;
            return over > OnAHeap ? MoundStep : float.NaN;
        }

        private float _up;          // m/s while in the air
        private float _ran;         // m/s its height last changed by while it ran, for the throws' lead
        private float _ranBefore;   // and in the step before, in case the last one had begun down a face
        private float _slope;       // rise per metre of its last step on the snow
        private bool _onSlope;      // _slope is known

        /// <summary>True from the moment its feet leave the snow until they are back on it.</summary>
        public bool InAir { get; private set; }

        /// <summary>True while it climbs a wall.</summary>
        public bool Rising { get; private set; }

        /// <summary>m/s: how fast its height was changing when it last ran on the snow. Throws lead it by this, not by a fall.</summary>
        public float GroundRate => _ran;

        /// <summary>The height of the snow StuckWatch is to judge it by: its own while it leaps, for it is off the snow by right.</summary>
        public float WatchedSnow(float y, float snow)
        {
            return InAir && Math.Abs(y - snow) <= Most ? y : snow;
        }

        /// <summary>On its feet again (a spawn, a put-back, a new run).</summary>
        public void Reset()
        {
            _up = 0f;
            _ran = 0f;
            _ranBefore = 0f;
            _onSlope = false;
            InAir = false;
            Rising = false;
        }

        /// <summary>
        /// Its height after this frame. y: its feet now; here, next, ahead: the snow under it now, under its
        /// next step and Look metres on; step: metres it goes this frame.
        /// </summary>
        public float Tick(float dt, float y, float here, float next, float ahead, float step)
        {
            if (!(dt > 0f) || float.IsNaN(next)) return y;
            if (float.IsNaN(y)) return next;

            if (!InAir)
            {
                // Where its own slope would have the snow, one look ahead: the cliff is what differs from it
                float expected = _onSlope ? y + _slope * Look : y;
                float slope = step > 0.001f ? (next - here) / step : 0f;
                bool off = y - next > Step
                    || (expected - ahead > Step && (slope < -FaceSlope || (_onSlope && _slope - slope > EdgeBreak)));
                bool wall = next - y > Step
                    || (ahead - expected > Step && (slope > FaceSlope || (_onSlope && slope - _slope > EdgeBreak)));
                if (!off && !wall)
                {
                    _ranBefore = _onSlope ? _ran : (next - y) / dt;
                    _ran = (next - y) / dt;
                    _onSlope = step > 0.001f;
                    _slope = slope;
                    return next;
                }

                // It keeps the gentler of its last two steps: the last may have begun down the face
                if (Math.Abs(_ranBefore) < Math.Abs(_ran)) _ran = _ranBefore;
                InAir = true;
                Rising = wall;
                _up = Math.Min(0f, _ran);
            }

            if (Rising)
            {
                float climbed = y + UpSpeed * dt;
                if (climbed < next) return climbed;
                Land();
                return next;
            }

            // The snow may rise to meet it, or stand up like a wall under it as it comes down
            _up -= Gravity * dt;
            float fallen = y + _up * dt;
            if (fallen > next) return fallen;
            if (next - y > Step)
            {
                Rising = true;
                return y + UpSpeed * dt;
            }
            Land();
            return next;
        }

        // The next step on the snow says how it runs from here
        private void Land()
        {
            _onSlope = false;
            InAir = false;
            Rising = false;
            _up = 0f;
        }
    }
}
