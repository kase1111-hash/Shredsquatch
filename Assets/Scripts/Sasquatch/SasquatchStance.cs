using UnityEngine;

namespace Shredsquatch.Sasquatch
{
    /// <summary>What of the body is put somewhere by a pose, left and right each on its own.</summary>
    public enum SasquatchPart
    {
        Torso,
        Head,
        UpperArmLeft, ForearmLeft, HandLeft,
        UpperArmRight, ForearmRight, HandRight,
        ThighLeft, ShinLeft, FootLeft,
        ThighRight, ShinRight, FootRight
    }

    /// <summary>
    /// Where every piece of the body (SasquatchBodyArt) goes in a pose, and how it is turned: a limb with +Y down
    /// it and +Z where its joint points, a hand in line with its arm, a foot as it comes off the snow. Pure math
    /// with no scene access, like the poses themselves; it keeps its arrays, so a frame makes nothing.
    /// </summary>
    public sealed class SasquatchStance
    {
        public const int Count = (int)SasquatchPart.FootRight + 1;

        // How far a hanging hand turns in, so that the palm faces the thigh and the thumb goes ahead (degrees)
        private const float PalmIn = 100f;

        // A foot on its way: heel up behind it, toes up as it reaches out (degrees)
        private const float HeelUp = 62f, ToesUp = 18f;

        private readonly Vector3[] _at = new Vector3[Count];
        private readonly Quaternion[] _turn = new Quaternion[Count];

        public Vector3 At(SasquatchPart part) => _at[(int)part];
        public Quaternion Turn(SasquatchPart part) => _turn[(int)part];

        public void Place(in SasquatchPose pose)
        {
            Set(SasquatchPart.Torso, pose.Pelvis, pose.BodyRotation);
            Set(SasquatchPart.Head, pose.Head, pose.HeadRotation);

            Arm(SasquatchPart.UpperArmLeft, pose.ShoulderLeft, pose.ElbowLeft, pose.HandLeft, -1f, pose);
            Arm(SasquatchPart.UpperArmRight, pose.ShoulderRight, pose.ElbowRight, pose.HandRight, 1f, pose);

            Quaternion footLeft = pose.Turned ? pose.FootRotationLeft : Step(pose.FootLeft);
            Quaternion footRight = pose.Turned ? pose.FootRotationRight : Step(pose.FootRight);
            Leg(SasquatchPart.ThighLeft, pose.HipLeft, pose.KneeLeft, pose.FootLeft, footLeft, pose.Turned);
            Leg(SasquatchPart.ThighRight, pose.HipRight, pose.KneeRight, pose.FootRight, footRight, pose.Turned);
        }

        private void Arm(SasquatchPart upper, Vector3 shoulder, Vector3 elbow, Vector3 hand, float side, in SasquatchPose pose)
        {
            Vector3 hint = pose.BodyRotation * new Vector3(side * 0.6f, -0.2f, -1f);
            Set(upper, shoulder, Limb(shoulder, elbow, hand, true, hint));
            Set(upper + 1, elbow, Limb(shoulder, elbow, hand, false, hint));

            Quaternion turn = side < 0f ? pose.HandRotationLeft : pose.HandRotationRight;
            if (!pose.Turned)
            {
                turn = Along(hand - elbow, pose.BodyRotation);
                float hanging = Vector3.Dot((hand - elbow).normalized, pose.BodyRotation * Vector3.down);
                turn *= Quaternion.Euler(0f, -side * PalmIn * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.8f, hanging)), 0f);
            }
            Set(upper + 2, hand, turn);
        }

        private void Leg(SasquatchPart thigh, Vector3 hip, Vector3 knee, Vector3 ankle, Quaternion foot, bool turned)
        {
            Vector3 hint = turned ? foot * Vector3.forward : Vector3.forward;
            Set(thigh, hip, Limb(hip, knee, ankle, true, hint));
            Set(thigh + 1, knee, Limb(hip, knee, ankle, false, hint));
            Set(thigh + 2, ankle, foot);
        }

        private void Set(SasquatchPart part, Vector3 at, Quaternion turn)
        {
            _at[(int)part] = at;
            _turn[(int)part] = turn;
        }

        // +Y down the bone, +Z the way the joint points: which shows in how it is bent, and when it is nearly
        // straight goes over smoothly to where such a joint would point
        private static Quaternion Limb(Vector3 from, Vector3 joint, Vector3 to, bool upper, Vector3 hint)
        {
            Vector3 axis = (upper ? joint - from : to - joint).normalized;
            Vector3 bend = (joint - (from + to) * 0.5f) + hint.normalized * 0.12f;
            Vector3 side = bend - axis * Vector3.Dot(bend, axis);
            if (side.sqrMagnitude < 1e-6f)
            {
                side = Vector3.Cross(axis, Vector3.right);
                if (side.sqrMagnitude < 1e-6f) side = Vector3.forward;
            }
            return Quaternion.LookRotation(side, axis);
        }

        /// <summary>A hand in line with its arm, its claws curling on from the end of it: +Y back up the forearm, the palm toward the chest's front.</summary>
        public static Quaternion Along(Vector3 forearm, Quaternion chest)
        {
            Vector3 down = forearm.normalized;
            Vector3 ahead = chest * Vector3.forward;
            ahead -= down * Vector3.Dot(ahead, down);
            if (ahead.sqrMagnitude < 1e-4f) ahead = chest * Vector3.up - down * Vector3.Dot(chest * Vector3.up, down);
            return Quaternion.LookRotation(ahead, -down);
        }

        // Flat on the snow; off it the heel goes up first, and the toes as the leg swings through
        private static Quaternion Step(Vector3 ankle)
        {
            float off = Mathf.Clamp01((ankle.y - SasquatchGait.AnkleHeight) / 0.32f);
            if (off <= 0f) return Quaternion.identity;
            float pitch = Mathf.Lerp(HeelUp, -ToesUp, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.55f, 0.45f, ankle.z)));
            return Quaternion.Euler(pitch * off, 0f, 0f);
        }
    }
}
