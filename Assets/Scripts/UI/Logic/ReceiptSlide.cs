using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// A receipt longer than the screen, once it is printed: how far down it has been pulled so
    /// that its head shows again. While it prints it stands on the till with its first lines gone
    /// off the top. Printed out, it stays a moment and slides down to its head by itself; from then
    /// on, or at once, the player moves it. In canvas units; unscaled time, the same at any frame
    /// rate. Engine-free.
    /// </summary>
    public sealed class ReceiptSlide
    {
        /// <summary>The last lines and the thank-you are read for this long first.</summary>
        public const float RestSeconds = 1.1f;

        /// <summary>The slide back to the head takes this long, whatever the length.</summary>
        public const float SlideSeconds = 0.9f;

        /// <summary>Canvas units a second for a direction held on the keys or the stick.</summary>
        public const float HeldSpeed = 700f;

        /// <summary>Longer than this in one step is a hitch, not time to slide in.</summary>
        public const float MaxStep = 0.1f;

        private double _clock;
        private bool _own;      // the player has moved it: no sliding by itself any more

        /// <summary>How far down the slip is pulled: 0 stands on the till, Most shows its head.</summary>
        public float Down { get; private set; }

        /// <summary>The most it can be pulled down: what does not fit over the till.</summary>
        public float Most { get; private set; }

        /// <summary>A new receipt, standing on the till.</summary>
        public void Start()
        {
            _clock = 0.0;
            _own = false;
            Down = 0f;
            Most = 0f;
        }

        /// <summary>
        /// One frame. tooLong is how much of the slip does not fit; printed, whether all of it is
        /// out; held, the direction held (+1 toward the head, -1 toward the foot, 0 none); moved,
        /// canvas units a finger, the mouse or its wheel pulled it down in this frame (up is less
        /// than 0).
        /// </summary>
        public void Step(float dt, float tooLong, bool printed, float held, float moved)
        {
            // A screen turned while it is up changes how much fits; a slip at its head stays there
            float most = tooLong > 0f ? tooLong : 0f;
            bool atHead = Most > 0f && Down >= Most;
            Most = most;
            if (!printed)
            {
                Down = 0f;
                return;
            }

            float step = dt > 0f ? Math.Min(dt, MaxStep) : 0f;
            float pull = held * HeldSpeed * step + moved;
            if (pull != 0f && !float.IsNaN(pull))
            {
                _own = true;
                Down = Clamp(Down + pull);
                return;
            }
            if (_own)
            {
                Down = atHead ? Most : Clamp(Down);
                return;
            }

            _clock = Math.Min(_clock + step, RestSeconds + SlideSeconds);
            double share = Math.Max(0.0, (_clock - RestSeconds) / SlideSeconds);
            Down = (float)(Most * share * share * (3.0 - 2.0 * share));
        }

        private float Clamp(float down) => Math.Max(0f, Math.Min(Most, down));
    }
}
