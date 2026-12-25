using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The overarm throw, the same on the board and on the snow bike: the right hand drawn back behind the ear
    /// for as long as a snowball is aimed or charged, whipped over the shoulder as it is let go, and on down
    /// across the body to the far hip before the arm goes back to whatever it was doing.
    /// </summary>
    /// <remarks>
    /// The ball leaves as the swing starts, not when the hand gets there (ProjectileThrower), so the whip is over
    /// in two or three frames: any slower and the ball would be seen to go without the hand. Points are in one of
    /// two spaces: body space (the torso's), or aim space, which is the chest turned to where the rider looks.
    /// </remarks>
    public static class ThrowSwing
    {
        /// <summary>The whole swing, in seconds: over before the next ball can be thrown (ThrowTuning.SnowballInterval).</summary>
        public const float Duration = 0.44f;

        /// <summary>Of the swing, how much is spent on the whip up to the release...</summary>
        public const float ReleaseShare = 0.1f;

        // ...and where the hand is down at the far hip and turns back
        private const float FollowShare = 0.45f;

        /// <summary>Where aim space has its origin, body space.</summary>
        public static readonly Vector3 AimChest = new Vector3(0f, RiderPoseSolver.ShoulderHeight, 0f);

        /// <summary>Aim space: let go ahead at eye height, in the arm's reach. The ball starts from here.</summary>
        public static readonly Vector3 Release = new Vector3(0.18f, 0.26f, 0.46f);

        private static readonly Vector3 Reach = new Vector3(0.05f, -0.06f, 0.56f);          // aim space: out after the ball
        private static readonly Vector3 Follow = new Vector3(-0.12f, -0.4f, 0.3f);          // aim space: down at the far hip
        private static readonly Vector3 Cocked = new Vector3(0.43f, 0.73f, -0.22f);         // body space: behind the ear, the elbow out
        private static readonly Vector3 InView = new Vector3(0.2f, 0.07f, 0.45f);           // aim space: low in the right of a first-person view
        private static readonly Vector3 OverShoulder = new Vector3(0.04f, 0.1f, 0f);        // the whip goes over the shoulder, not through it

        /// <summary>
        /// The hand ready to throw, body space. Behind the ear it would be out of a first-person view, and the
        /// ball with it, so there (inView 1) it is held up ahead instead.
        /// </summary>
        public static Vector3 Ready(Quaternion aim, float inView)
        {
            return Vector3.Lerp(Cocked, AimChest + aim * InView, inView);
        }

        /// <summary>
        /// The hand so many seconds into the swing, body space: from where it was as the throw began, back to
        /// where the arm is wanted next (both body space).
        /// </summary>
        public static Vector3 Hand(float seconds, Vector3 from, Quaternion aim, Vector3 next)
        {
            float t = seconds / Duration;
            Vector3 release = AimChest + aim * Release;
            if (t < ReleaseShare)
            {
                return Curve(from, Vector3.Lerp(from, release, 0.5f) + OverShoulder, release, t / ReleaseShare);
            }

            Vector3 follow = AimChest + aim * Follow;
            if (t < FollowShare)
            {
                float through = (t - ReleaseShare) / (FollowShare - ReleaseShare);
                return Curve(release, AimChest + aim * Reach, follow, through * (2f - through));     // slowing all the way
            }
            return Vector3.Lerp(follow, next, Mathf.SmoothStep(0f, 1f, (t - FollowShare) / (1f - FollowShare)));
        }

        /// <summary>
        /// How far the torso is through the throw: -1 leaning back with the arm drawn, 1 bent after the ball. For
        /// a hand that has thrown (seconds, below 0: it has not) and one that is held ready by a weight of 0..1.
        /// </summary>
        public static float Lean(float seconds, float ready)
        {
            if (seconds < 0f) return -ready;
            return seconds < Duration * 0.6f ? 1f : 0f;
        }

        /// <summary>How far the other hand, which pointed the way, is pulled in to the ribs: 0..1 over the swing.</summary>
        public static float Pull(float seconds)
        {
            float t = seconds / Duration;
            return Mathf.SmoothStep(0f, 1f, t / 0.3f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 0.5f));
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            return Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
        }
    }
}
