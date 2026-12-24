using System;

namespace Shredsquatch.Props
{
    /// <summary>
    /// The shapes of the props' knock-about animations, as plain functions of time so they can
    /// be tested without the engine.
    /// </summary>
    public static class PropMotion
    {
        /// <summary>How long a knocked snowman takes to go over, seconds.</summary>
        public const float ToppleTime = 0.6f;

        /// <summary>After it lands it rocks back this far, over this long, and settles.</summary>
        public const float ReboundDegrees = 7f;
        public const float ReboundTime = 0.24f;

        /// <summary>How far the base skids along the snow as it goes over, metres.</summary>
        public const float Skid = 0.35f;

        /// <summary>
        /// The angle (degrees) a snowman has tipped t seconds after the hit, on its way to end:
        /// the push starts it moving, it gathers speed as it goes over, then it slumps into the
        /// snow and rocks back a little before it lies still.
        /// </summary>
        public static float Topple(float t, float end)
        {
            if (t <= 0f) return 0f;
            if (t < ToppleTime)
            {
                float u = t / ToppleTime;
                return end * (0.3f * u + 0.7f * u * u);
            }

            float k = (t - ToppleTime) / ReboundTime;
            if (k >= 1f) return end;
            return end - ReboundDegrees * MathF.Sin(MathF.PI * k) * (1f - k);
        }

        /// <summary>
        /// The angle (degrees) something that was tapped leans t seconds after the tap: away from it by up to most,
        /// back past upright, and two or three times more, each less, until it stands still after seconds.
        /// </summary>
        public static float Rock(float t, float seconds, float most)
        {
            if (t <= 0f || t >= seconds || seconds <= 0f) return 0f;
            float left = 1f - t / seconds;
            return most * left * left * MathF.Sin(MathF.PI * 6f * t / seconds);
        }

        /// <summary>How far the base has skidded t seconds after the hit (eases out to Skid).</summary>
        public static float SkidDistance(float t)
        {
            float u = t / (ToppleTime + ReboundTime);
            if (u <= 0f) return 0f;
            if (u >= 1f) return Skid;
            float v = 1f - u;
            return Skid * (1f - v * v * v);
        }

        /// <summary>
        /// The speed straight up after a bounce: what was coming down, reversed and cut by the
        /// restitution, or 0 once it is too slow to leave the snow again.
        /// </summary>
        public static float Bounce(float downSpeed, float restitution, float minimum)
        {
            float up = MathF.Abs(downSpeed) * restitution;
            return up < minimum ? 0f : up;
        }

        /// <summary>
        /// Which of a Christmas tree's twinkling strings is bright at time t (0 or 1): they take
        /// turns, every period seconds, starting from the tree's own phase.
        /// </summary>
        public static int TwinkleStep(float t, float period, float phase)
        {
            if (period <= 0f) return 0;
            double step = Math.Floor((t + phase) / period);
            return (int)(((long)step % 2 + 2) % 2);
        }
    }
}
