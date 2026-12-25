using System;
using Shredsquatch.Tricks;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The score panel's last row: what the last trick was worth. A trick takes the place of the one before it, a
    /// fall leaves it there, dimmed, and a hop without a trick changes nothing. The best of the run so far flashes
    /// gold and jumps a little, once there is one to beat.
    /// </summary>
    public sealed class LastTrickLine
    {
        public const float FlashSeconds = 1.2f;
        private const float PunchSeconds = 0.3f, PunchSize = 0.12f;

        private int _best;
        private float _age = FlashSeconds;

        /// <summary>The points, as paid; 0 before the first trick.</summary>
        public int Points { get; private set; }
        public bool Smooth { get; private set; }

        /// <summary>The rider has fallen since.</summary>
        public bool Dimmed { get; private set; }

        /// <summary>How gold it is, 1 fading to 0.</summary>
        public float Gold => _age < FlashSeconds ? Math.Min(1f, 2f * (1f - _age / FlashSeconds)) : 0f;

        public float Scale => _age < PunchSeconds ? 1f + PunchSize * MathF.Sin(MathF.PI * _age / PunchSeconds) : 1f;

        /// <summary>A run starts, or one that was cut off goes on: the best trick it already has.</summary>
        public void Reset(int best = 0)
        {
            _best = Math.Max(best, 0);
            _age = FlashSeconds;
            Points = 0;
            Smooth = Dimmed = false;
        }

        /// <summary>From TrickController.OnTrickScored. True when the row has something else to say.</summary>
        public bool On(in LastTrick trick)
        {
            if (trick.IsTrick)
            {
                if (trick.Points > _best)
                {
                    if (_best > 0) _age = 0f;
                    _best = trick.Points;
                }
                Points = trick.Points;
                Smooth = trick.Smooth;
                Dimmed = false;
                return true;
            }
            if (trick.Kind != LastTrickKind.Bail || Dimmed || Points == 0) return false;
            Dimmed = true;
            _age = FlashSeconds;
            return true;
        }

        /// <summary>Move the flash on. True while there is any, and on the update that ends it.</summary>
        public bool Update(float dt)
        {
            if (_age >= FlashSeconds) return false;
            _age += dt;
            return true;
        }

        /// <summary>
        /// "+3,094". A phone's row has no room for six figures: "+123K", "+1.2M" there, cut rather than rounded up.
        /// </summary>
        public static string Text(int points, bool narrow)
        {
            if (points <= 0) return HudLayout.NoTrick;
            if (!narrow || points < 100000) return "+" + UiText.Number(points);
            if (points < 1000000) return "+" + points / 1000 + "K";
            return "+" + points / 1000000 + "." + points / 100000 % 10 + "M";
        }
    }

    /// <summary>The score's small jump as points land.</summary>
    public sealed class ScorePulse
    {
        /// <summary>Fewer points than this trickle in without one.</summary>
        public const int LeastGain = 100;
        private const float Seconds = 0.24f, Size = 0.05f;

        private float _age = Seconds;

        public float Scale => _age < Seconds ? 1f + Size * MathF.Sin(MathF.PI * _age / Seconds) : 1f;

        public void Reset() => _age = Seconds;

        /// <summary>The score went from one to the other. One already jumping goes on as it is.</summary>
        public void On(int from, int to)
        {
            if (from >= 0 && to - from >= LeastGain && _age >= Seconds) _age = 0f;
        }

        /// <summary>True while it moves, and on the update that ends it.</summary>
        public bool Update(float dt)
        {
            if (_age >= Seconds) return false;
            _age += dt;
            return true;
        }
    }
}
