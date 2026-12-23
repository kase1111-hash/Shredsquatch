using System;
using Shredsquatch.Npc;

namespace Shredsquatch.Lake
{
    /// <summary>
    /// From what somebody on skates is at (SkateBody, Skater, HockeyPlayer) to how they hold themselves
    /// (SkatePoseInput). Pure functions; whoever draws them eases the change from one to the next.
    /// </summary>
    public static class RinkPose
    {
        /// <summary>A skater of a group; size: their scale (RinkLooks), so small legs take small strides.</summary>
        public static SkatePoseInput Of(Skater s, float size, float time)
        {
            SkatePoseInput input = Body(s.Body, size, time);
            input.Hands = s.Role == SkaterRole.Learner ? SkateHands.Penguin : SkateHands.Free;
            input.Spin = s.Spin;
            input.Glide = s.Glide;
            input.HoldLeft = s.HoldLeft;
            input.HoldRight = s.HoldRight;
            // Hands meet at one height, whoever is the smaller
            input.HoldHeight = HoldHeight / size;

            // The children in the row have their arms out a little all the time, and so has the learner
            if (s.Role == SkaterRole.Pupil && s.Body.InControl) input.Wobble = Math.Max(input.Wobble, 0.35f + 0.25f * MathF.Sin(time * 0.9f + s.Behind * 2f));
            return input;
        }

        /// <summary>Where a grown-up's and a child's hands meet over the ice (m).</summary>
        public const float HoldHeight = 0.74f;

        /// <summary>A hockey player.</summary>
        public static SkatePoseInput Of(HockeyPlayer p, float size, float time)
        {
            SkatePoseInput input = Body(p.Body, size, time);
            input.Hands = p.Keeper ? SkateHands.Goalie : SkateHands.Stick;
            input.BladeSide = p.Keeper ? 0f : 0.16f * MathF.Sin(p.Body.Skated * 1.5f);
            if (p.Body.IsDown) return input;

            float t = p.ActTime;
            switch (p.Act)
            {
                case HockeyAct.Pass:
                    // Already on its way as it is told: only the follow through
                    input.Swing = t < 0.12f ? t / 0.12f * 0.55f : 0.55f * (1f - SkaterRules.Smooth((t - 0.2f) / 0.35f));
                    break;
                case HockeyAct.Shoot:
                    input.Swing = t < 0.2f ? -SkaterRules.Smooth(t / 0.16f)
                        : t < 0.32f ? -1f + 2f * (t - 0.2f) / 0.12f
                        : 1f - SkaterRules.Smooth((t - 0.4f) / 0.3f);
                    break;
                case HockeyAct.Save:
                    input.Lunge = p.Lunge * SkaterRules.Smooth(t / 0.12f) * SkaterRules.Smooth((0.9f - t) / 0.35f);
                    break;
                case HockeyAct.Cheer:
                    input.StickUp = SkaterRules.Smooth(t / 0.35f);
                    input.Go *= 0.6f;
                    break;
                case HockeyAct.Sigh:
                    input.LookYaw = 0.5f * MathF.Sin(t * 5f) * SkaterRules.Clamp01(2f - t);
                    break;
                case HockeyAct.Flee:
                    input.Gesture = NpcGesture.Flail;
                    input.GestureWeight = 1f;
                    input.StickUp = 1f;
                    break;
            }
            return input;
        }

        private static SkatePoseInput Body(SkateBody b, float size, float time)
        {
            return new SkatePoseInput
            {
                Stride = b.Skated / (NpcPose.SkateStride * size) * 2f * MathF.PI,
                Go = b.InControl ? SkaterRules.Clamp01((b.Speed - 0.3f) / 1.6f) : 0f,
                Lean = b.Lean,
                Down = b.Down,
                Wobble = b.Wobble,
                Time = time
            };
        }
    }
}
