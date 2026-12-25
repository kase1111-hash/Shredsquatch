using System;

namespace Shredsquatch.Film
{
    /// <summary>
    /// A number on its way to another without a jolt at either end: a spring that never overshoots, stepped
    /// exactly, so the frame rate does not matter.
    /// </summary>
    public struct SasquatchFilmEase
    {
        public double Value, Speed;

        public SasquatchFilmEase(double value)
        {
            Value = value;
            Speed = 0;
        }

        /// <summary>Toward target for dt seconds, most of the way there in about 4 / rate.</summary>
        public void Step(double target, double rate, double dt)
        {
            double off = Value - target, push = Speed + rate * off, left = Math.Exp(-rate * dt);
            Value = target + (off + push * dt) * left;
            Speed = (Speed - rate * push * dt) * left;
        }

        /// <summary>The plain kind: a share of what is left each moment.</summary>
        public static double Toward(double value, double target, double rate, double dt) => target + (value - target) * Math.Exp(-rate * dt);

        /// <summary>0 to 1 as t goes from a to b, slow at both ends.</summary>
        public static double Smooth(double a, double b, double t)
        {
            double s = Math.Max(0, Math.Min(1, (t - a) / (b - a)));
            return s * s * (3 - 2 * s);
        }
    }
}
