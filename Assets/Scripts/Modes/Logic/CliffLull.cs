using System;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Storm Mode and the cliff section, engine-free: a gust would push a rider who has lined up a landing off the
    /// line, and in the air there is nothing to be done about it. So from well above a lip
    /// (CliffSectionLayout.NearLip) until the rider has landed below it no gust starts, and what blows
    /// already fades to LeastShare.
    /// </summary>
    public sealed class CliffLull
    {
        /// <summary>The share of a gust that still reaches the rider.</summary>
        public const float LeastShare = 0.2f;

        /// <summary>Seconds from all of the wind to LeastShare, and back.</summary>
        public const float EaseSeconds = 1f;

        /// <summary>True while no gust may start.</summary>
        public bool Held { get; private set; }

        /// <summary>How much of the wind reaches the rider: 1, or down to LeastShare at a lip.</summary>
        public float Share { get; private set; } = 1f;

        /// <summary>One frame: whether the rider is above or under a lip, and on the snow. Returns Share.</summary>
        public float Step(bool nearLip, bool grounded, float dt)
        {
            Held = nearLip || (Held && !grounded);
            if (dt > 0f)
            {
                float most = (1f - LeastShare) * dt / EaseSeconds;
                Share += Math.Max(-most, Math.Min(most, (Held ? LeastShare : 1f) - Share));
            }
            return Share;
        }

        public void Reset()
        {
            Held = false;
            Share = 1f;
        }
    }
}
