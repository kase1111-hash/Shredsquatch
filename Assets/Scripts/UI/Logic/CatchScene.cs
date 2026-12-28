using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The moment between a catch (or a burial under the avalanche, which runs longer) and its results: nothing over the picture but the headline, until it has
    /// run its time or a press brings the results sooner. Real time, engine-free.
    /// </summary>
    public sealed class CatchScene
    {
        /// <summary>Seconds before the results come up by themselves.</summary>
        public const float Seconds = 2.5f;

        /// <summary>Presses do nothing for this long: the rider was still steering and jumping.</summary>
        public const float SkipAfter = 0.6f;

        /// <summary>More than this in one frame is a hitch or a hidden tab: it goes on from where it was.</summary>
        public const float MostStep = 0.25f;

        /// <summary>Seconds it has run.</summary>
        public float Age { get; private set; }

        /// <summary>It is on, and the results wait for it.</summary>
        public bool Running { get; private set; }

        /// <summary>How long this one runs by itself.</summary>
        public float Lasts { get; private set; } = Seconds;

        /// <summary>From when on a press ends this one.</summary>
        public float SkipFrom { get; private set; } = SkipAfter;

        public void Begin() => Begin(Seconds);

        public void Begin(float seconds, float skipFrom = SkipAfter)
        {
            Age = 0f;
            Lasts = seconds;
            SkipFrom = skipFrom;
            Running = true;
        }

        public void Stop() => Running = false;

        /// <summary>One frame of real time. pressed: a key, button or finger went down in it. True once, when the results are due.</summary>
        public bool Step(float dt, bool pressed)
        {
            if (!Running) return false;

            // By the clock as it stood when the press came
            bool skip = pressed && Age >= SkipFrom;
            if (dt > 0f) Age += Math.Min(dt, MostStep);
            if (!skip && Age < Lasts) return false;

            Running = false;
            return true;
        }
    }
}
