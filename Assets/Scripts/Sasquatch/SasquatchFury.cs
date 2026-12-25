using UnityEngine;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// How the Sasquatch burns with anger (SasquatchAI.IsAngry): it steps quicker, shakes with it, bares its
    /// teeth, its coat flushes red and its eyes blaze. All of it by an amount from 0 (calm) to 1, which comes on
    /// in a moment and takes longer to go. Pure math with no scene access, so it can be unit tested.
    /// </summary>
    public static class SasquatchFury
    {
        /// <summary>How fast the anger comes and goes (ProceduralAnimation.Damp's rates).</summary>
        public const float RiseRate = 7f, FadeRate = 1.8f;

        // Its gait's clock runs this much faster, and its eyes glow this many times more, at the full amount
        private const float Haste = 0.3f;
        private const float Blaze = 1f;

        // The shake: too fast to be a dance, in degrees
        private const float ShakePitch = 2.6f, ShakeRoll = 3f, ShakeHead = 6f;
        private const float BaredTeeth = 0.35f;

        /// <summary>The gait's time for a frame's.</summary>
        public static float Hurried(float dt, float amount) => dt * (1f + Haste * amount);

        /// <summary>
        /// Lay the shake over a pose: all above the hips goes together, so no bone changes its length, and the head
        /// shakes harder on top of it. The legs and the feet are left where they are.
        /// </summary>
        public static SasquatchPose Shaken(SasquatchPose pose, float amount, float time)
        {
            Quaternion shake = Quaternion.Euler(ShakePitch * amount * Mathf.Sin(time * 27f), 0f, ShakeRoll * amount * Mathf.Sin(time * 34f));
            Vector3 pelvis = pose.Pelvis;
            pose.BodyRotation = shake * pose.BodyRotation;
            pose.Chest = pelvis + shake * (pose.Chest - pelvis);
            pose.Head = pelvis + shake * (pose.Head - pelvis);
            pose.ShoulderLeft = pelvis + shake * (pose.ShoulderLeft - pelvis);
            pose.ElbowLeft = pelvis + shake * (pose.ElbowLeft - pelvis);
            pose.HandLeft = pelvis + shake * (pose.HandLeft - pelvis);
            pose.ShoulderRight = pelvis + shake * (pose.ShoulderRight - pelvis);
            pose.ElbowRight = pelvis + shake * (pose.ElbowRight - pelvis);
            pose.HandRight = pelvis + shake * (pose.HandRight - pelvis);

            pose.HeadRotation = shake * pose.HeadRotation * Quaternion.Euler(0f, ShakeHead * amount * Mathf.Sin(time * 41f), 0f);
            pose.Jaw = Mathf.Max(pose.Jaw, BaredTeeth * amount * (1f + 0.3f * Mathf.Sin(time * 19f)));
            return pose;
        }

        /// <summary>
        /// What the coat's picture is multiplied by, in linear light: white when calm. A light coat (SasquatchCoat.Lightness)
        /// has to lose more of its green and blue than a brown one to look red.
        /// </summary>
        public static Color Tint(float amount, float lightness)
        {
            return new Color(1f, 1f - (0.60f + 0.24f * lightness) * amount, 1f - (0.80f + 0.12f * lightness) * amount, 1f);
        }

        /// <summary>The red the coat gives off, in linear light: it throbs, and shows a brown coat's anger at night.</summary>
        public static Color Flush(float amount, float lightness, float time)
        {
            float strength = amount * (1f - 0.7f * lightness) * (0.88f + 0.12f * Mathf.Sin(time * 9f));
            return new Color(0.8f * strength, 0.09f * strength, 0.03f * strength, 0f);
        }

        /// <summary>How many times brighter the eyes are.</summary>
        public static float EyeGlow(float amount) => 1f + Blaze * amount;
    }
}
