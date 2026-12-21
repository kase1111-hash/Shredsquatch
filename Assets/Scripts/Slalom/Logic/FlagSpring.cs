using System;

namespace Shredsquatch.Slalom
{
    /// <summary>
    /// A slalom pole's lean after a brush: a damped spring, theta'' = -K theta - C theta', stepped
    /// semi-implicitly (dt clamped to 0.05 s) so it settles alike at any frame rate. A hit kicks it
    /// to HitSpeed rad/s; the lean never passes MaxLean.
    /// </summary>
    public sealed class FlagSpring
    {
        /// <summary>Stiffness (1/s^2), damping (1/s), a hit's lean speed (rad/s) and the most lean (rad).</summary>
        public const double K = 60, C = 6, HitSpeed = 6, MaxLean = 1.1;

        // At rest within these
        private const double RestLean = 0.03, RestSpeed = 0.2, MaxStep = 0.05;

        /// <summary>The lean, radians.</summary>
        public double Lean { get; private set; }

        /// <summary>The lean's rate, radians a second.</summary>
        public double LeanSpeed { get; private set; }

        /// <summary>Upright and still.</summary>
        public bool IsAtRest => Math.Abs(Lean) < RestLean && Math.Abs(LeanSpeed) < RestSpeed;

        /// <summary>A brush: the pole starts leaning away at HitSpeed.</summary>
        public void Hit()
        {
            LeanSpeed = HitSpeed;
        }

        /// <summary>Upright and still at once.</summary>
        public void Reset()
        {
            Lean = 0;
            LeanSpeed = 0;
        }

        /// <summary>Move the spring on by dt seconds.</summary>
        public void Step(double dt)
        {
            if (!(dt > 0)) return;
            if (dt > MaxStep) dt = MaxStep;

            LeanSpeed += (-K * Lean - C * LeanSpeed) * dt;
            Lean += LeanSpeed * dt;
            if (Lean > MaxLean)
            {
                Lean = MaxLean;
                if (LeanSpeed > 0) LeanSpeed = 0;
            }
            else if (Lean < -MaxLean)
            {
                Lean = -MaxLean;
                if (LeanSpeed < 0) LeanSpeed = 0;
            }
        }
    }
}
