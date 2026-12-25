using System;
using Shredsquatch.Art;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The hand that holds the dart: steady, but alive. Where it points is where the player leans it plus a slow
    /// wandering of its own. Holding the button steadies it, but no arm stays up for ever: after a while it begins to
    /// shake. The wandering is a function of the time alone, so it is the same at any frame rate. Engine-free.
    /// </summary>
    public struct DartsHand
    {
        /// <summary>The hand is steady after holding for this long, and shaking worst this long after it began to tire (s).</summary>
        public const float SettleSeconds = 0.45f, TireSeconds = 1.3f;

        /// <summary>An arm that has been up too long shakes more than one that never was held still.</summary>
        public const float TiredShake = 1.5f;

        /// <summary>A direction held all the way leans the dart this fast (m/s on the board).</summary>
        public const float LeanSpeed = 0.20f;

        /// <summary>...and it can be leant this far from the middle: on to the boards round the dartboard, not off them.</summary>
        public const float LeanMost = 0.30f;

        /// <summary>Every new dart comes up this far off the middle, at least and at most (m).</summary>
        public const float StartNear = 0.055f, StartFar = 0.105f;

        private float _phaseA, _phaseB, _phaseC, _phaseD, _time;

        /// <summary>Where the player leans it: metres from the board's middle.</summary>
        public float LeanX { get; private set; }
        public float LeanY { get; private set; }

        /// <summary>A new dart in it.</summary>
        public void Take(ref ArtRandom random)
        {
            float turn = random.Range(0f, 2f * MathF.PI), off = random.Range(StartNear, StartFar);
            LeanX = MathF.Cos(turn) * off;
            LeanY = MathF.Sin(turn) * off;
            _phaseA = random.Range(0f, 6.28f);
            _phaseB = random.Range(0f, 6.28f);
            _phaseC = random.Range(0f, 6.28f);
            _phaseD = random.Range(0f, 6.28f);
            _time = 0f;
        }

        /// <summary>Time goes by with this direction held, and the hand moved by this much (m).</summary>
        public void Step(float seconds, float x, float y, float movedX, float movedY)
        {
            _time += seconds;
            float length = MathF.Sqrt(x * x + y * y), scale = length > 1f ? LeanSpeed / length : LeanSpeed;
            LeanX = Math.Clamp(LeanX + x * scale * seconds + movedX, -LeanMost, LeanMost);
            LeanY = Math.Clamp(LeanY + y * scale * seconds + movedY, -LeanMost, LeanMost);
        }

        /// <summary>What is left of the wandering, 0 to TiredShake: held for this long.</summary>
        public static float Shake(in DartsLevel level, float held)
        {
            if (held <= 0f) return 1f;
            if (held < SettleSeconds) return 1f + (level.Steady - 1f) * Ease(held / SettleSeconds);
            float tired = held - SettleSeconds - level.SteadyFor;
            return tired <= 0f ? level.Steady : level.Steady + (TiredShake - level.Steady) * Ease(tired / TireSeconds);
        }

        /// <summary>Where it points now.</summary>
        public void Point(in DartsLevel level, float held, out float x, out float y)
        {
            float t = _time * level.Pace, reach = level.Wander * Shake(level, held);
            // A slow round one with a quicker one on it, and a tremble once it is tired
            x = 0.62f * MathF.Sin(1.7f * t + _phaseA) + 0.38f * MathF.Sin(3.9f * t + _phaseB);
            y = 0.62f * MathF.Sin(2.1f * t + _phaseC) + 0.38f * MathF.Sin(3.3f * t + _phaseD);
            float tired = held - SettleSeconds - level.SteadyFor;
            if (tired > 0f)
            {
                float tremble = 0.30f * Ease(tired / TireSeconds);
                x += tremble * MathF.Sin(23f * _time);
                y += tremble * MathF.Sin(29f * _time + 1f);
            }
            x = LeanX + reach * x;
            y = LeanY + reach * y;
        }

        internal static float Ease(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }
    }
}
