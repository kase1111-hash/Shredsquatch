using System;
using Shredsquatch.Player;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Storm Mode and the lodge, engine-free: no gust pushes a rider into a wall indoors. The wind's
    /// share eases to nothing within EaseSeconds of the door and back once the rider has been out for
    /// AfterSeconds.
    /// </summary>
    public sealed class WindShelter
    {
        public const float EaseSeconds = 0.5f;
        /// <summary>Seconds after the exit before gusts and boulders come again.</summary>
        public const float AfterSeconds = 3f;

        private readonly IndoorHold _hold = new IndoorHold(AfterSeconds);

        /// <summary>How much of the wind reaches the rider: 1 out on the mountain, 0 indoors.</summary>
        public float Share { get; private set; } = 1f;

        /// <summary>Indoors, or out for less than AfterSeconds: no gust is announced.</summary>
        public bool Sheltered => _hold.Held;

        /// <summary>One frame: returns Share.</summary>
        public float Step(bool indoors, float dt)
        {
            float target = _hold.Step(indoors, dt) ? 0f : 1f;
            if (dt > 0f)
            {
                float most = dt / EaseSeconds;
                float change = target - Share;
                Share += Math.Max(-most, Math.Min(most, change));
            }
            return Share;
        }

        public void Reset()
        {
            _hold.Reset();
            Share = 1f;
        }
    }
}
