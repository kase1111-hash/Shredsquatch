using System;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// The balance of a grind. On a short rail or a box the rider sways, and two seconds without
    /// steering drops them. On a long line (GrindLineRules.IsLong) nothing drops them for not
    /// steering alone: they lean over slowly, a little faster each second, which the balance meter
    /// shows, and a short push the other way about every four seconds holds the whole line. The
    /// lean is the exact integral of its speed, so it comes out the same at any frame rate.
    /// Engine-free.
    /// </summary>
    public sealed class GrindBalance
    {
        /// <summary>Steering under this (of 1) is not steering.</summary>
        public const float SteerDeadZone = 0.1f;

        /// <summary>On a long line the lean grows this fast at first (of the fall, a second)...</summary>
        public const float LongLean = 0.05f;
        /// <summary>...and this much faster with each second left alone. From upright, about 6.7 s to a fall.</summary>
        public const float LongLeanGrowth = 0.03f;
        /// <summary>How fast steering moves the balance on a long line (a second, at full steer): a quarter of a second moves it a quarter of the way.</summary>
        public const float LongSensitivity = 1f;
        /// <summary>A lean under this is taken as upright: which way the rider goes over next is then the other way from last time.</summary>
        public const float Upright = 0.02f;
        /// <summary>The meter starts to redden at this much lean.</summary>
        public const float WarnFrom = 0.4f;

        private int _side = 1;

        /// <summary>-1 to 1: the rider falls at either end (times the fall's own limit).</summary>
        public float Value { get; private set; }

        /// <summary>Seconds since the rider last steered.</summary>
        public float Idle { get; private set; }

        /// <summary>On a long line.</summary>
        public bool Long { get; private set; }

        /// <summary>0 in balance, 1 at a fall for not steering.</summary>
        public float Risk(float idleLimit)
        {
            if (!Long) return Clamp01(Idle / idleLimit);
            return Clamp01((Math.Abs(Value) - WarnFrom) / (1f - WarnFrom));
        }

        /// <summary>A new grind: upright.</summary>
        public void Start(bool longLine)
        {
            Value = 0f;
            Idle = 0f;
            Long = longLine;
            _side = -_side;
        }

        /// <summary>
        /// One frame. steer is -1 to 1 and moves the balance the other way at sensitivity a second
        /// (LongSensitivity on a long line). sway and time set a short rail's sway, idleLimit how long
        /// one lets the rider go without steering, limit the balance they fall at. True when they fall.
        /// </summary>
        public bool Step(float steer, float dt, float sensitivity, float sway, float time, float idleLimit, float limit)
        {
            if (Math.Abs(steer) > SteerDeadZone)
            {
                Value -= steer * (Long ? LongSensitivity : sensitivity) * dt;
                Idle = 0f;
            }
            else if (Long)
            {
                // Over the way they already lean; from upright, the other way from last time
                if (Math.Abs(Value) > Upright) _side = Value > 0f ? 1 : -1;
                Value += _side * (LongLean * dt + LongLeanGrowth * (Idle * dt + 0.5f * dt * dt));
                Idle += dt;
            }
            else
            {
                Idle += dt;
                if (Idle > idleLimit) return true;

                // Back and forth, faster the longer they are left alone
                Value += (float)Math.Sin(time * (1f + Idle)) * sway * dt;
            }

            Value = Math.Max(-limit, Math.Min(limit, Value));
            return Math.Abs(Value) >= limit;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
