using System;
using Shredsquatch.Art;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// Digging in the snow with a shovel in both hands (NpcGesture.Dig), as far through a shovelful as NpcPoseInput.Dig
    /// says: the blade over the snow, pushed in low ahead, lifted, and the snow thrown over to GestureSide. The hand on that
    /// side holds the shaft and the other the grip; the shovel itself goes from one hand to the other (DigShaft).
    /// </summary>
    public sealed partial class NpcPose
    {
        /// <summary>How far through a shovelful the blade is in the snow, is lifted, and lets the snow go.</summary>
        public const float DigIn = 0.26f, DigUp = 0.50f, DigThrows = 0.66f;

        /// <summary>Between the hands on the shovel (m).</summary>
        public const float DigHold = 0.40f;

        // At the four moments (ready, in, up, thrown): the grip's height over the floor, how far ahead of the hips and how far
        // toward the side the snow goes (m), and the way down the shaft from it (any length)
        private static readonly float[] GripY = { 1.02f, 0.86f, 0.90f, 0.96f }, GripZ = { 0.30f, 0.40f, 0.26f, 0.20f }, GripX = { -0.12f, -0.08f, -0.16f, -0.16f };
        private static readonly float[] ShaftY = { -0.62f, -0.66f, -0.20f, 0.04f }, ShaftZ = { 0.78f, 0.75f, 0.94f, 0.60f }, ShaftX = { 0.05f, 0.03f, 0.16f, 0.78f };
        private static readonly float[] DigBends = { 0.42f, 0.78f, 0.40f, 0.20f }, DigTurns = { 0f, -0.05f, 0.12f, 0.60f };

        private static float DigAt(float[] at, float through)
        {
            through -= MathF.Floor(through);
            int i = through < DigIn ? 0 : through < DigUp ? 1 : through < DigThrows ? 2 : 3;
            float from = i == 0 ? 0f : i == 1 ? DigIn : i == 2 ? DigUp : DigThrows, to = i == 0 ? DigIn : i == 1 ? DigUp : i == 2 ? DigThrows : 1f;
            float t = (through - from) / (to - from);
            t = t * t * (3f - 2f * t);
            return NpcMath.Lerp(at[i], at[(i + 1) % 4], t);
        }

        /// <summary>Whether there is snow on the blade: from when it comes up until it is thrown.</summary>
        public static bool DigLoaded(float through)
        {
            through -= MathF.Floor(through);
            return through >= DigIn && through < DigThrows;
        }

        private static float DigPitch(in NpcPoseInput input) => DigAt(DigBends, input.Dig);

        private static float DigTwist(in NpcPoseInput input)
        {
            if (input.Gesture != NpcGesture.Dig) return 0f;
            return DigSide(input) * DigAt(DigTurns, input.Dig) * NpcMath.Clamp01(input.GestureWeight);
        }

        private static float DigSide(in NpcPoseInput input) => input.GestureSide < 0f ? -1f : 1f;

        /// <summary>The shovel in the rider's own space: its grip, and the way from it down the shaft to the blade.</summary>
        public static void DigShaft(in NpcPoseInput input, out Vec3 grip, out Vec3 down)
        {
            float side = DigSide(input), through = input.Dig;
            grip = new Vec3(side * DigAt(GripX, through), DigAt(GripY, through), DigAt(GripZ, through));
            down = NpcMath.Normalize(new Vec3(side * DigAt(ShaftX, through), DigAt(ShaftY, through), DigAt(ShaftZ, through)), Fwd);
        }

        private static Vec3 DigHand(in NpcPoseInput input, float side)
        {
            DigShaft(input, out Vec3 grip, out Vec3 down);
            return side * DigSide(input) > 0f ? grip + down * DigHold : grip;
        }
    }
}
