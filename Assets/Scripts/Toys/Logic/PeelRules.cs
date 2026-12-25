using System;

namespace Shredsquatch.Toys
{
    /// <summary>
    /// The peels lying on the snow (PeelDirector): how many there may be, who is on one, and how one comes and goes.
    /// Engine-free.
    /// </summary>
    public static class PeelRules
    {
        /// <summary>So many lie there at once; one more takes the oldest away.</summary>
        public const int Most = 3;

        /// <summary>Bodies made: those that lie there, and as many on their way out.</summary>
        public const int Bodies = 6;

        /// <summary>Somebody this near its middle has stepped on it (m), besides half of what they stand on.</summary>
        public const float Radius = 0.4f;

        /// <summary>Half of what goes over it (m): a board or skis, a boot or a paw, a big animal, the Sasquatch; a car adds its own half width.</summary>
        public const float RiderHalf = 0.35f, WalkerHalf = 0.2f, AnimalHalf = 0.4f, SasquatchHalf = 0.7f;

        /// <summary>Feet this far over or under it (m) are not on it: a jump clears it, and so does a deck over it.</summary>
        public const float Clears = 0.6f;

        /// <summary>Slower than this (m/s) nobody slips: who stands there stands there.</summary>
        public const float LeastSpeed = 0.5f;

        /// <summary>Not on the first instant: whoever it bounced off is not on it yet.</summary>
        public const float LiesAfter = 0.25f;

        /// <summary>
        /// And not under the rider until this many seconds after it landed. A light throw that misses comes down on their own
        /// way and is under the board at once; a full one is far enough out to be seen and steered round.
        /// </summary>
        public const float RiderAfter = 1.2f;

        /// <summary>Seconds it takes to pop up, to shrink away and to fly off.</summary>
        public const float PopSeconds = 0.18f, ShrinkSeconds = 0.35f, FlySeconds = 0.9f;

        /// <summary>Left this far behind the rider (m) it is taken away.</summary>
        public const float KeptBehind = 80f;

        /// <summary>A step longer than this in one frame (m) is not one that went over anything: they were put there.</summary>
        public const float Teleport = 12f;

        /// <summary>
        /// Did somebody going straight from (ax, ay, az) to (bx, by, bz), all seen from the peel, go over it? half: half of
        /// what they stand on. Their height counts where they came nearest.
        /// </summary>
        public static bool Crossed(float ax, float ay, float az, float bx, float by, float bz, float half)
        {
            float dx = bx - ax, dz = bz - az, step2 = dx * dx + dz * dz;
            if (float.IsNaN(step2)) return false;
            float t = 1f;
            if (step2 > 1e-8f && step2 <= Teleport * Teleport) t = Clamp01(-(ax * dx + az * dz) / step2);
            float x = ax + dx * t, z = az + dz * t, y = ay + (by - ay) * t;
            float reach = Radius + half;
            return x * x + z * z <= reach * reach && Math.Abs(y) <= Clears;
        }

        /// <summary>How big it is drawn, seconds after it landed: up in a blink, a little too big and back.</summary>
        public static float Pop(float seconds)
        {
            float t = Clamp01(seconds / PopSeconds) - 1f;
            return Math.Max(0.02f, 1f + 2.7f * t * t * t + 1.7f * t * t);
        }

        /// <summary>How big it is drawn, seconds after it was taken away.</summary>
        public static float Shrink(float seconds)
        {
            float left = 1f - Clamp01(seconds / ShrinkSeconds);
            return Math.Max(0.02f, left * left * (3f - 2f * left));
        }

        /// <summary>
        /// Kicked away from under somebody: how far along the way it goes and how high it is (m), how far it has turned
        /// over (degrees) and how big it still is, seconds after.
        /// </summary>
        public static void Fly(float seconds, out float along, out float up, out float over, out float size)
        {
            float t = Clamp01(seconds / FlySeconds);
            along = 3.2f * t;
            up = 4f * 1.5f * t * (1f - t);
            over = 900f * t;
            size = t < 0.7f ? 1f : Math.Max(0.02f, 1f - (t - 0.7f) / 0.3f);
        }

        internal static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;     // NaN reads as 0
    }

    /// <summary>What becomes of one body of the pile.</summary>
    public enum PeelState
    {
        /// <summary>In the pool.</summary>
        None = 0,
        Lying = 1,
        /// <summary>One too many: it shrinks where it lies.</summary>
        Shrinking = 2,
        /// <summary>Somebody slipped on it: off it flies.</summary>
        Flying = 3
    }

    /// <summary>
    /// Which bodies lie on the snow and for how long: at most PeelRules.Most, the oldest making way for a new one.
    /// The bodies themselves are PeelDirector's. Engine-free.
    /// </summary>
    public sealed class PeelPile
    {
        private readonly PeelState[] _state = new PeelState[PeelRules.Bodies];
        private readonly float[] _age = new float[PeelRules.Bodies];
        private readonly int[] _order = new int[PeelRules.Bodies];
        private int _next;

        public PeelState StateOf(int body) => _state[body];

        /// <summary>Seconds in the state it is in.</summary>
        public float AgeOf(int body) => _age[body];

        /// <summary>It lies there and has done for a moment: somebody can step on it.</summary>
        public bool Ready(int body) => _state[body] == PeelState.Lying && _age[body] >= PeelRules.LiesAfter;

        /// <summary>How many lie on the snow.</summary>
        public int Lying => Count(PeelState.Lying);

        /// <summary>Nothing lies there or is on its way out.</summary>
        public bool Empty => Count(PeelState.None) == PeelRules.Bodies;

        private int Count(PeelState state)
        {
            int n = 0;
            for (int i = 0; i < _state.Length; i++) if (_state[i] == state) n++;
            return n;
        }

        /// <summary>One more: the body it gets. The oldest makes way when there are as many as there may be.</summary>
        public int Put()
        {
            if (Lying >= PeelRules.Most) Enter(Oldest(PeelState.Lying), PeelState.Shrinking);

            int body = Oldest(PeelState.None);
            // A volley: whichever has been on its way out the longest is gone at once
            if (body < 0) body = OldestLeaving();
            Enter(body, PeelState.Lying);
            _order[body] = _next++;
            return body;
        }

        /// <summary>Somebody slipped on it.</summary>
        public void Use(int body)
        {
            if (_state[body] == PeelState.Lying) Enter(body, PeelState.Flying);
        }

        /// <summary>Out of sight at once.</summary>
        public void Take(int body) => Enter(body, PeelState.None);

        public void Clear()
        {
            for (int i = 0; i < _state.Length; i++) Enter(i, PeelState.None);
        }

        /// <summary>Let dt seconds pass: those that have shrunk or flown away go back to the pool.</summary>
        public void Step(float dt)
        {
            if (!(dt > 0f)) return;
            for (int i = 0; i < _state.Length; i++)
            {
                _age[i] += dt;
                if (_state[i] == PeelState.Shrinking && _age[i] >= PeelRules.ShrinkSeconds) Enter(i, PeelState.None);
                else if (_state[i] == PeelState.Flying && _age[i] >= PeelRules.FlySeconds) Enter(i, PeelState.None);
            }
        }

        private void Enter(int body, PeelState state)
        {
            _state[body] = state;
            _age[body] = 0f;
        }

        // -1: none in that state
        private int Oldest(PeelState state)
        {
            int best = -1;
            for (int i = 0; i < _state.Length; i++)
            {
                if (_state[i] == state && (best < 0 || _order[i] < _order[best])) best = i;
            }
            return best;
        }

        private int OldestLeaving()
        {
            int best = -1;
            for (int i = 0; i < _state.Length; i++)
            {
                if (_state[i] != PeelState.Shrinking && _state[i] != PeelState.Flying) continue;
                if (best < 0 || _order[i] < _order[best]) best = i;
            }
            return best;
        }
    }
}
