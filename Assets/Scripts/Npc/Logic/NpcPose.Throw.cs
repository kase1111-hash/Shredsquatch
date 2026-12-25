using Shredsquatch.Art;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// A snowball thrown (NpcGesture.Throw), as far through as NpcPoseInput.Throw says: the ball held at the chest, the arm
    /// right back behind the head with the other pointing at who is to have it, then over and through, the body
    /// turning and bending with it.
    /// </summary>
    public sealed partial class NpcPose
    {
        /// <summary>How far through the arm is right back, and where it is when it lets go.</summary>
        public const float ThrowBack = 0.6f, ThrowOver = 0.74f;

        private const float ThrowDown = 0.87f;

        // At the four moments, and at the end: up from the shoulder, ahead of it, and out to its side (m); bent forward and turned (radians)
        private static readonly float[] ThrowUp = { -0.17f, 0.24f, 0.45f, 0.04f, -0.42f }, ThrowAhead = { 0.27f, -0.30f, 0.12f, 0.44f, 0.27f };
        private static readonly float[] ThrowOut = { -0.03f, 0.20f, 0.12f, 0.00f, -0.16f }, ThrowBends = { 0f, -0.24f, 0.08f, 0.40f, 0.34f };
        private static readonly float[] ThrowTurns = { 0.10f, 0.75f, 0.10f, -0.50f, -0.60f };

        // The other arm: at the chest, held out at them, and swung back
        private static readonly float[] OtherUp = { -0.17f, 0.10f, -0.10f, -0.36f, -0.42f }, OtherAhead = { 0.27f, 0.46f, 0.30f, -0.10f, -0.16f };
        private static readonly float[] OtherOut = { -0.03f, 0.02f, 0.14f, 0.22f, 0.20f };

        private static float ThrowAt(float[] at, float through)
        {
            through = NpcMath.Clamp01(through);
            int i = through < ThrowBack ? 0 : through < ThrowOver ? 1 : through < ThrowDown ? 2 : 3;
            float from = i == 0 ? 0f : i == 1 ? ThrowBack : i == 2 ? ThrowOver : ThrowDown, to = i == 0 ? ThrowBack : i == 1 ? ThrowOver : i == 2 ? ThrowDown : 1f;
            float t = (through - from) / (to - from);
            // Slowly back, then all at once
            if (i == 0) t = t * t * (3f - 2f * t);
            return NpcMath.Lerp(at[i], at[i + 1], t);
        }

        private static float ThrowPitch(in NpcPoseInput input) => ThrowAt(ThrowBends, input.Throw);

        private static float ThrowTwist(in NpcPoseInput input)
        {
            if (input.Gesture != NpcGesture.Throw) return 0f;
            return (input.GestureSide < 0f ? -1f : 1f) * ThrowAt(ThrowTurns, input.Throw) * NpcMath.Clamp01(input.GestureWeight);
        }

        private Vec3 ThrowHand(in NpcPoseInput input, float side, Vec3 shoulder)
        {
            bool throws = side * input.GestureSide > 0f;
            float up = ThrowAt(throws ? ThrowUp : OtherUp, input.Throw), ahead = ThrowAt(throws ? ThrowAhead : OtherAhead, input.Throw);
            float outward = ThrowAt(throws ? ThrowOut : OtherOut, input.Throw);
            return shoulder + _raise * up + _torsoFront * ahead + _torsoRight * (side * outward);
        }
    }
}
