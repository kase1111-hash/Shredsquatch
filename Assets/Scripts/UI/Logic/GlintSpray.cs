using System;
using Shredsquatch.Player;

namespace Shredsquatch.UI
{
    /// <summary>One glint of a spray as it is at one moment.</summary>
    public struct SprayedGlint
    {
        public float X, Y;      // from where the spray began, canvas units, y upward
        public float Half;      // half its size
        public float Turn;      // radians
        public float Alpha;
        public int Colour;      // 0 gold, 1 silver, 2 pink
    }

    /// <summary>
    /// A handful of gold, silver and pink glints thrown up like confetti: they fly out fast, slow in the air,
    /// sink and twinkle out. All worked out from a glint's number and the time, so nothing is kept between frames.
    /// </summary>
    public static class GlintSpray
    {
        public const int Count = 56;
        public const float Seconds = 1.7f;

        private const float Drag = 3.2f;
        private const float Sink = 260f;            // canvas units a second, once the throw is spent
        private const float LastStart = 0.18f;      // they do not all leave in one frame

        /// <summary>Glint i of a spray that reaches about reach units across to either side, seconds after it began.</summary>
        public static SprayedGlint At(int i, float seconds, float reach)
        {
            var glint = new SprayedGlint { Colour = i % 3 };
            float start = LastStart * TrailLooks.Hash(i, 1, 0);
            float life = (Seconds - LastStart) * (0.55f + 0.45f * TrailLooks.Hash(i, 2, 0));
            float t = seconds - start;
            if (!(t > 0f) || t >= life) return glint;

            // Mostly up and out, the way confetti leaves its popper
            float angle = MathF.PI * (0.5f + 0.62f * (2f * TrailLooks.Hash(i, 3, 0) - 1f));
            float far = reach * (0.35f + 0.65f * TrailLooks.Hash(i, 4, 0));
            float gone = 1f - MathF.Exp(-Drag * t);
            float sunk = Sink * (t - gone / Drag);
            glint.X = MathF.Cos(angle) * far * gone + 14f * MathF.Sin(5f * t + i);
            glint.Y = MathF.Sin(angle) * far * 0.62f * gone - sunk;

            float share = t / life;
            float twinkle = 0.72f + 0.28f * MathF.Sin(t * (11f + 8f * TrailLooks.Hash(i, 5, 0)) + i);
            glint.Half = (13f + 17f * TrailLooks.Hash(i, 6, 0)) * twinkle;
            glint.Turn = 0.9f * MathF.Sin(1.7f * t + i);
            glint.Alpha = TrailLooks.Smooth(t / 0.08f) * TrailLooks.Smooth((1f - share) * 2.2f);
            return glint;
        }
    }
}
