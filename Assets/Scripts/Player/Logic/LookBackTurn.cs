using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The quick look back up the slope while its key is held (FirstPersonCamera): the view swings round to 180
    /// degrees and back to straight ahead when the key comes up. Whatever way the player had the look turned is
    /// taken over by the swing, so it always ends dead behind or dead ahead. Engine-free.
    /// </summary>
    public sealed class LookBackTurn
    {
        /// <summary>Seconds the view takes to swing round, and again to come back.</summary>
        public const float Seconds = 0.18f;

        private float _fromYaw;
        private float _toYaw;
        private float _fromPitch;
        private float _fromShare;
        private float _t = 1f;

        /// <summary>The key is held: the view is back there, or on its way.</summary>
        public bool Held { get; private set; }

        /// <summary>Degrees added to the player's own look, to the right (-180 to 180).</summary>
        public float Yaw { get; private set; }

        /// <summary>Degrees added to their look down.</summary>
        public float Pitch { get; private set; }

        /// <summary>
        /// How far the look back is on: 0 straight ahead, 1 dead behind. The swing's own share, not the yaw's: a look
        /// the player had turned already, taken over as the key goes down, does not move the lens at once.
        /// </summary>
        public float Share { get; private set; }

        /// <summary>
        /// One frame. ownYaw and ownPitch: the player's own look, which is put back to 0 when the key goes down or
        /// comes up, since the swing starts from it. backPitch: the pitch to look back with, which may change
        /// as it goes. cut: no swing, there at once.
        /// </summary>
        public void Step(bool held, ref float ownYaw, ref float ownPitch, float backPitch, bool cut, float dt)
        {
            if (held != Held)
            {
                Held = held;
                _fromYaw = Wrap(Yaw + ownYaw);
                _fromPitch = Pitch + ownPitch;
                _fromShare = Share;
                ownYaw = 0f;
                ownPitch = 0f;
                _t = 0f;

                // The near way round
                _toYaw = !held ? 0f : _fromYaw < 0f ? -180f : 180f;
            }

            if (_t >= 1f && !Held)
            {
                Yaw = 0f;
                Pitch = 0f;
                Share = 0f;
                return;
            }

            _t = cut ? 1f : Math.Min(1f, _t + Math.Max(0f, dt) / Seconds);
            float eased = _t * _t * (3f - 2f * _t);
            Yaw = _fromYaw + (_toYaw - _fromYaw) * eased;
            Pitch = _fromPitch + ((Held ? backPitch : 0f) - _fromPitch) * eased;
            Share = _fromShare + ((Held ? 1f : 0f) - _fromShare) * eased;
        }

        /// <summary>Straight ahead at once: a new run, a pause, the end.</summary>
        public void Clear()
        {
            Held = false;
            Yaw = 0f;
            Pitch = 0f;
            Share = 0f;
            _t = 1f;
        }

        private static float Wrap(float degrees)
        {
            if (float.IsNaN(degrees) || float.IsInfinity(degrees)) return 0f;
            float wrapped = degrees % 360f;
            return wrapped > 180f ? wrapped - 360f : wrapped < -180f ? wrapped + 360f : wrapped;
        }
    }
}
