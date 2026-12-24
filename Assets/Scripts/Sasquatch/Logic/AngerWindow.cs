using System;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// How long the Sasquatch stays angry and what it does with it. Hit again it has the full time once more,
    /// never more than that and never faster than once angry. It roars as it loses its temper, and again only
    /// when the last roar is over: a throw a moment is no reason to stammer.
    /// </summary>
    public sealed class AngerWindow
    {
        /// <summary>Seconds of it from the last hit.</summary>
        public const float Seconds = 5f;

        /// <summary>How much faster it runs meanwhile.</summary>
        public const float Pace = 1.12f;

        /// <summary>The shortest time between two of its roars, seconds.</summary>
        public const float RoarEvery = 2.6f;

        private float _left;
        private float _sinceRoar = RoarEvery;

        public bool On => _left > 0f;

        /// <summary>Seconds still to go.</summary>
        public float Left => _left;

        /// <summary>It was hit. Says whether it roars about it.</summary>
        public bool Start()
        {
            _left = Seconds;
            if (_sinceRoar < RoarEvery) return false;
            _sinceRoar = 0f;
            return true;
        }

        public void Tick(float dt)
        {
            if (!(dt > 0f)) return;
            _left = MathF.Max(0f, _left - dt);
            if (_sinceRoar < RoarEvery) _sinceRoar += dt;
        }

        /// <summary>In a good mood again at once.</summary>
        public void Clear()
        {
            _left = 0f;
            _sinceRoar = RoarEvery;
        }

        /// <summary>
        /// Its pace with its temper: faster, but no faster than most, the pace it is held to where it is. A pace
        /// that is over most already is left as it was, so anger never slows it.
        /// </summary>
        public float Hurry(float pace, float most)
        {
            if (!On) return pace;
            return MathF.Min(pace * Pace, MathF.Max(pace, most));
        }
    }
}
