using System;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Easy's landings: a trick cannot end in a wreck, so over the last moments before the snow the
    /// rider is brought round onto the nearest upright and the nearest half turn, and rides away square.
    /// What counts is what they are brought round to, so a flip that was more than half way is a flip.
    /// Where they would have come down without help is kept, so a stomp is still earned. TrickController
    /// keeps one for each air. Engine-free.
    /// </summary>
    public struct LandingSettle
    {
        /// <summary>Seconds before the snow at which the help begins and the controls stop turning the rider.</summary>
        public const float Seconds = 0.35f;
        /// <summary>Upright this long before the board touches (s).</summary>
        public const float Early = 0.04f;
        /// <summary>Degrees a second it turns the rider at the most.</summary>
        public const float MaxRate = 1200f;

        /// <summary>The help has begun.</summary>
        public bool On;
        /// <summary>The air's flip as it will land, a whole number of turns, and its yaw, a whole number of half turns (or as it was, when the yaw is not judged).</summary>
        public float PitchTarget, YawTarget;
        /// <summary>The flip and the yaw the rider would have landed with alone, for the grade.</summary>
        public float PitchAlone, YawAlone;
        /// <summary>The part of YawAlone that was the rider's own spin: without a rodeo's, and without the help.</summary>
        public float OwnYaw;

        /// <summary>
        /// The help begins, timeLeft seconds from the snow: where the flip and the spin are heading decides
        /// what they are brought round to. rotation: the air's yaw so far; spin: degrees a second the stick
        /// turns the rider now; judgeYaw: false in a short hop, whose steering is left alone.
        /// </summary>
        public void Begin(in FlipState flip, float rotation, float spin, float flipRate, bool judgeYaw, float timeLeft)
        {
            float t = timeLeft > 0f ? timeLeft : 0f;
            float pitch = flip.Pitch, yaw = rotation;
            float turn = FlipRules.RateOf(in flip, flipRate, t) * t;
            bool turnsItself = flip.IsRodeo && (flip.Phase == FlipPhase.Driving || flip.Phase == FlipPhase.Finishing);
            if (flip.Phase == FlipPhase.Driving)
            {
                pitch += flip.Direction * turn;
                yaw += flip.IsRodeo ? flip.RodeoSide * FlipRules.RodeoYawShare * turn : spin * t;
            }
            else if (flip.Phase == FlipPhase.Finishing)
            {
                pitch = Toward(pitch, flip.PitchTarget, turn);
                yaw = flip.IsRodeo ? Toward(yaw, yaw + flip.YawLeft, flip.YawFinishShare * turn) : yaw + spin * t;
            }
            else
            {
                yaw += spin * t;
            }

            On = true;
            PitchAlone = pitch;
            YawAlone = yaw;
            OwnYaw = (turnsItself ? rotation : yaw) - flip.RodeoYaw;
            PitchTarget = SettledPitch(pitch);
            YawTarget = judgeYaw ? SettledYaw(yaw) : rotation;
        }

        /// <summary>The whole number of turns nearest a pitch: half a flip or more counts as one.</summary>
        public static float SettledPitch(float pitch) => Nearest(pitch, 360f);

        /// <summary>The whole number of half turns nearest a yaw: a quarter turn or more counts as one.</summary>
        public static float SettledYaw(float yaw) => Nearest(yaw, SpinRules.TierStep);

        /// <summary>
        /// The angle after one step of dt from now toward target, to be there Early before timeLeft runs
        /// out, never faster than MaxRate.
        /// </summary>
        public static float Step(float now, float target, float timeLeft, float dt)
        {
            if (!(dt > 0f)) return now;
            float left = target - now;
            float t = timeLeft - Early;
            float step = t > dt ? Math.Abs(left) * dt / t : Math.Abs(left);
            return Toward(now, target, Math.Min(step, MaxRate * dt));
        }

        /// <summary>
        /// Seconds until a board in the air has closed a gap (m) to the snow under it, coming down onto it.
        /// closing: m/s it nears the snow now, straight down (negative while it still climbs off it, as it
        /// does from no gap at all when it takes off).
        /// </summary>
        public static float TimeToSnow(float gap, float closing, float gravity)
        {
            if (!(gap > 0f) && !(closing < 0f)) return 0f;
            if (!(gravity > 0f)) return closing > 0f ? gap / closing : float.PositiveInfinity;
            return ((float)Math.Sqrt(Math.Max(0f, closing * closing + 2f * gravity * gap)) - closing) / gravity;
        }

        private static float Toward(float from, float to, float most)
        {
            float left = to - from;
            return Math.Abs(left) <= most ? to : from + Math.Sign(left) * most;
        }

        private static float Nearest(float angle, float step)
        {
            if (float.IsNaN(angle) || float.IsInfinity(angle)) return 0f;
            return Math.Sign(angle) * step * (float)Math.Floor(Math.Abs(angle) / step + 0.5f);
        }
    }
}
