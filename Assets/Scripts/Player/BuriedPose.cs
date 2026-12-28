using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The arms of a rider who is stuck in the snow up to the waist (RiderAnimator.Bury): the right one waves, now and then
    /// it rests; the left hand lies on the snow. Over whatever pose the ride's solver has them in. Pure maths.
    /// </summary>
    public static class BuriedPose
    {
        /// <summary>A round of waving and resting, s, and how much of it is waving.</summary>
        public const float RoundSeconds = 4.6f, WavingShare = 0.62f;

        private const float WaveRate = 8.5f;    // radians a second

        /// <summary>How far the arm is up, 0 to 1, so long after the burial.</summary>
        public static float Raised(float seconds)
        {
            float t = seconds % RoundSeconds, waving = RoundSeconds * WavingShare;
            float up = Mathf.Min(Mathf.InverseLerp(0f, 0.35f, t), Mathf.InverseLerp(waving + 0.35f, waving, t));
            return up * up * (3f - 2f * up);
        }

        /// <summary>
        /// Put the arms there. facing: which way the chest is to the front, rig space and level; the arms go up along the
        /// rig's own up.
        /// </summary>
        public static void Apply(ref RiderPose pose, float seconds, Vector3 facing)
        {
            Vector3 right = Vector3.Cross(Vector3.up, facing).normalized;
            float raised = Raised(seconds), swing = Mathf.Sin(seconds * WaveRate);

            Vector3 rests = pose.ShoulderRight + right * 0.24f + facing * 0.26f - Vector3.up * 0.38f;
            Vector3 waves = pose.ShoulderRight + Vector3.up * 0.50f + right * (0.10f + 0.17f * swing) + facing * 0.08f;
            Vector3 hand = Vector3.Lerp(rests, waves, raised);

            // Up past the shoulder's outside, not through the head
            hand += right * (0.22f * Mathf.Sin(raised * Mathf.PI));
            Vector3 elbow = right * 0.9f - Vector3.up * Mathf.Lerp(0.7f, 0.25f, raised) + facing * 0.1f;
            pose.ElbowHintRight = elbow;
            pose.ElbowRight = ProceduralAnimation.SolveTwoBone(pose.ShoulderRight, hand, RiderPoseSolver.UpperArmLength,
                RiderPoseSolver.ForearmLength, elbow, out pose.HandRight);

            Vector3 lies = pose.ShoulderLeft - right * 0.26f + facing * 0.24f - Vector3.up * (0.38f + 0.02f * Mathf.Sin(seconds * 1.7f));
            elbow = right * -0.9f - Vector3.up * 0.5f - facing * 0.3f;
            pose.ElbowHintLeft = elbow;
            pose.ElbowLeft = ProceduralAnimation.SolveTwoBone(pose.ShoulderLeft, lies, RiderPoseSolver.UpperArmLength,
                RiderPoseSolver.ForearmLength, elbow, out pose.HandLeft);
            pose.RightHandFree = false;
        }
    }
}
