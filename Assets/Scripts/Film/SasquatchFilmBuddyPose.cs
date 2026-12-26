using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Film
{
    /// <summary>What the rider beside the Sasquatch feels, over what it rides (RiderPose).</summary>
    public struct SasquatchFilmBuddyInput
    {
        public SasquatchFilmAct Act;
        public float ActTime;           // seconds since it began
        public Vector3 Look;            // a direction in rig space; zero: where the ride looks
        public Vector3 Reach;           // a point in rig space for the leading hand (a high five)...
        public float ReachWeight;       // ...0..1
        public bool Sitting;            // in the snow after a fall
    }

    /// <summary>
    /// The rider's own pose has everything a run needs, and none of what two friends do: wave, howl, pump a
    /// fist, hold up a hand to be clapped, laugh till it hurts, sit in the snow and wait. This lays all of
    /// that over the pose RiderPoseSolver made: arms, head and, for the sitting, the whole body. Everything
    /// is eased, and there is no scene access, so it can be unit tested.
    /// </summary>
    public sealed class SasquatchFilmBuddyPose
    {
        private const float ArmLength = RiderPoseSolver.UpperArmLength + RiderPoseSolver.ForearmLength;
        private const float MaxNeck = 80f;
        private const float LongestStep = 0.1f;

        // Sitting: the seat on the snow, the board across in front on its heel edge
        private const float SeatHeight = 0.17f, SeatBack = 0.36f;
        private const float SitHop = 0.7f;
        private const float SitLean = -16f;         // degrees the back is let down
        private const float BoardTilt = 48f;        // degrees its base is turned to the valley
        private static readonly Vector3 SitBoard = new Vector3(0f, 0.16f, 0.3f);

        private Vector3 _left, _right;              // the hands from their shoulders, in the chest's turn, in arm's lengths
        private float _leftShare, _rightShare;
        private float _look, _yaw, _pitch;
        private float _nod, _shake;
        private float _reach;
        private Vector3 _reachAt;
        private float _sit;
        private float _time;

        public void Reset()
        {
            _left = _right = new Vector3(0f, -0.8f, 0.3f);
            _leftShare = _rightShare = _look = _yaw = _pitch = _nod = _shake = _reach = _sit = _time = 0f;
        }

        public SasquatchFilmBuddyPose() => Reset();

        /// <summary>0..1: how far it has sat down.</summary>
        public float Sat => _sit;

        public void Apply(ref RiderPose pose, in SasquatchFilmBuddyInput input, float deltaTime)
        {
            float dt = Mathf.Clamp(deltaTime, 0f, LongestStep);
            _time += dt;

            _sit = ProceduralAnimation.Damp(_sit, input.Sitting ? 1f : 0f, input.Sitting ? 9f : 5f, dt);
            if (_sit > 0.002f) Sit(ref pose, Mathf.SmoothStep(0f, 1f, _sit));

            Gesture(input, dt);
            Look(ref pose, input.Look, dt);

            // The hand that leads is the one that is clapped
            bool rightLeads = pose.AnkleRight.z > pose.AnkleLeft.z;
            _reach = ProceduralAnimation.Damp(_reach, Mathf.Clamp01(input.ReachWeight), 14f, dt);
            if (input.ReachWeight > 0f) _reachAt = input.Reach;

            Quaternion chest = pose.UpperBody;
            Vector3 held = pose.HandLeft;
            if (pose.HatWeight > 0f)
            {
                // The head has turned since the hand was put on the hat
                float yaw = Mathf.DeltaAngle(Yaw(chest * Vector3.forward), Yaw(pose.HeadRotation * Vector3.forward));
                held = Vector3.Lerp(held, RiderPoseSolver.HatBrim(pose, yaw), pose.HatWeight);
            }
            Vector3 left = Vector3.Lerp(held, pose.ShoulderLeft + chest * (_left * ArmLength), _leftShare);
            Vector3 right = Vector3.Lerp(pose.HandRight, pose.ShoulderRight + chest * (_right * ArmLength), _rightShare);
            if (rightLeads) right = Vector3.Lerp(right, _reachAt, _reach);
            else left = Vector3.Lerp(left, _reachAt, _reach);

            if (_rightShare > Idle || (rightLeads && _reach > Idle) || _sit > Idle) pose.RightHandFree = false;

            // An arm nothing moves stays exactly where the ride has it
            if (_leftShare > 0.001f || (!rightLeads && _reach > 0.001f) || pose.HatWeight > 0f)
            {
                pose.ElbowHintLeft = chest * RiderPoseSolver.ElbowHint(Quaternion.Inverse(chest) * (left - pose.Pelvis), -1f);
                pose.ElbowLeft = ProceduralAnimation.SolveTwoBone(pose.ShoulderLeft, left, RiderPoseSolver.UpperArmLength,
                    RiderPoseSolver.ForearmLength, pose.ElbowHintLeft, out pose.HandLeft);
            }
            if (_rightShare > 0.001f || (rightLeads && _reach > 0.001f))
            {
                pose.ElbowHintRight = chest * RiderPoseSolver.ElbowHint(Quaternion.Inverse(chest) * (right - pose.Pelvis), 1f);
                pose.ElbowRight = ProceduralAnimation.SolveTwoBone(pose.ShoulderRight, right, RiderPoseSolver.UpperArmLength,
                    RiderPoseSolver.ForearmLength, pose.ElbowHintRight, out pose.HandRight);
            }
        }

        // Too little to be seen of a hand's way to somewhere else
        private const float Idle = 0.05f;

        // Where the arms and the head are heading for what it does
        private void Gesture(in SasquatchFilmBuddyInput input, float dt)
        {
            float t = input.ActTime;
            float leftShare = 0f, rightShare = 0f, nod = 0f, shake = 0f, rate = 13f;
            Vector3 left = _left, right = _right;
            switch (input.Act)
            {
                case SasquatchFilmAct.Wave:
                    rightShare = 1f;
                    right = new Vector3(0.3f + 0.42f * Mathf.Sin(t * 9f), 0.86f, 0.12f);
                    break;
                case SasquatchFilmAct.Howl:
                    // Both arms out to the sky, the head right back
                    leftShare = rightShare = 1f;
                    float open = 0.06f * Mathf.Sin(t * 13f);
                    left = new Vector3(-0.72f, 0.56f + open, 0.12f);
                    right = new Vector3(0.72f, 0.56f - open, 0.12f);
                    nod = -38f;
                    break;
                case SasquatchFilmAct.FistPump:
                    rightShare = 1f;
                    float up = 0.5f - 0.5f * Mathf.Cos(t * 12.5f);
                    right = Vector3.Lerp(new Vector3(0.36f, -0.05f, 0.42f), new Vector3(0.12f, 0.97f, 0.12f), up);
                    nod = -8f * up;
                    rate = 26f;
                    break;
                case SasquatchFilmAct.Laugh:
                    // Holds its belly, and shakes
                    leftShare = rightShare = 1f;
                    float giggle = Mathf.Sin(t * 24f);
                    left = new Vector3(0.18f, -0.62f + 0.05f * giggle, 0.36f);
                    right = new Vector3(-0.12f, -0.7f - 0.05f * giggle, 0.4f);
                    nod = -20f + 14f * Mathf.Sin(t * 2.7f);
                    shake = 3.5f * giggle;
                    rate = 20f;
                    break;
                case SasquatchFilmAct.Wiggle:
                    leftShare = rightShare = 1f;
                    float swing = Mathf.Sin(t * 7f);
                    left = new Vector3(-0.62f, 0.15f + 0.55f * swing, 0.3f);
                    right = new Vector3(0.62f, 0.15f - 0.55f * swing, 0.3f);
                    nod = 7f * Mathf.Cos(t * 14f);
                    break;
                case SasquatchFilmAct.Beckon:
                    // Come on, come on
                    rightShare = 1f;
                    float scoop = 0.5f - 0.5f * Mathf.Cos(t * 8f);
                    right = Vector3.Lerp(new Vector3(0.45f, 0.35f, 0.74f), new Vector3(0.05f, 0.45f, 0.3f), scoop);
                    rate = 20f;
                    break;
            }

            // An arm that comes up from the ride goes to where it is wanted, not to where it was last wanted
            if (_leftShare < 0.02f) _left = left;
            if (_rightShare < 0.02f) _right = right;
            _left = ProceduralAnimation.Damp(_left, left, rate, dt);
            _right = ProceduralAnimation.Damp(_right, right, rate, dt);
            _leftShare = ProceduralAnimation.Damp(_leftShare, leftShare, 9f, dt);
            _rightShare = ProceduralAnimation.Damp(_rightShare, rightShare, 9f, dt);
            _nod = ProceduralAnimation.Damp(_nod, nod, 9f, dt);
            _shake = ProceduralAnimation.Damp(_shake, shake, 30f, dt);
        }

        private void Look(ref RiderPose pose, Vector3 look, float dt)
        {
            bool looks = look.sqrMagnitude > 1e-4f;
            _look = ProceduralAnimation.Damp(_look, looks ? 1f : 0f, 7f, dt);
            Quaternion chest = pose.UpperBody;
            float facing = Yaw(chest * Vector3.forward);
            if (looks)
            {
                float turn = Mathf.DeltaAngle(facing, Yaw(look));

                // Right behind it, the look stays over the shoulder that it came round
                if (Mathf.Abs(turn) > 150f) turn = _yaw >= 0f ? Mathf.Abs(turn) : -Mathf.Abs(turn);
                float pitch = -Mathf.Atan2(look.y, Mathf.Sqrt(look.x * look.x + look.z * look.z)) * Mathf.Rad2Deg;
                _yaw = ProceduralAnimation.Damp(_yaw, Mathf.Clamp(turn, -MaxNeck, MaxNeck), 8f, dt);
                _pitch = ProceduralAnimation.Damp(_pitch, Mathf.Clamp(pitch, -45f, 40f), 8f, dt);
            }
            Quaternion head = Quaternion.Slerp(pose.HeadRotation, Quaternion.Euler(_pitch, facing + _yaw, 0f), _look);
            pose.HeadRotation = head * Quaternion.Euler(_nod, 0f, _shake);
        }

        private static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        /// <summary>
        /// In the snow on its seat, facing down the hill, leaning on its hands behind it, the board standing
        /// across in front on its heel edge: share of the way there from the pose it has.
        /// </summary>
        private void Sit(ref RiderPose pose, float share)
        {
            RiderPose sat = pose;

            // From lying on its front to its seat with a little hop: the board has to come round under it
            sat.RigPosition = Vector3.up * (SitHop * 4f * share * (1f - share));
            sat.RigRotation = Quaternion.identity;

            float tilt = BoardTilt * Mathf.Deg2Rad;
            Vector3 up = new Vector3(0f, Mathf.Cos(tilt), -Mathf.Sin(tilt)), toes = new Vector3(0f, Mathf.Sin(tilt), Mathf.Cos(tilt));

            // The left foot is the one by the nose, whichever way it rides
            sat.BoardPosition = SitBoard;
            sat.BoardRotation = Quaternion.LookRotation(Vector3.left, up);
            sat.FootLeft = sat.FootRight = Quaternion.LookRotation(toes, up);
            Vector3 sole = SitBoard + up * RiderPoseSolver.AnkleHeight - toes * RiderPoseSolver.BindingHeelward;

            Vector3 pelvis = new Vector3(0f, SeatHeight, -SeatBack);
            Quaternion upper = Quaternion.Euler(SitLean + 2.5f * Mathf.Sin(_time * 1.7f), 0f, 0f);
            sat.Pelvis = pelvis;
            sat.UpperBody = upper;
            sat.Hips = Quaternion.identity;
            Quaternion back = Quaternion.Inverse(pose.UpperBody);
            sat.Neck = pelvis + upper * (back * (pose.Neck - pose.Pelvis));
            sat.Head = pelvis + upper * (back * (pose.Head - pose.Pelvis));
            sat.HeadRotation = Quaternion.Euler(4f, 0f, 0f);

            sat.HipLeft = pelvis + new Vector3(-RiderPoseSolver.HipHalfWidth, 0f, 0f);
            sat.HipRight = pelvis + new Vector3(RiderPoseSolver.HipHalfWidth, 0f, 0f);
            sat.KneeHintLeft = new Vector3(-0.25f, 1f, 0.1f);
            sat.KneeHintRight = new Vector3(0.25f, 1f, 0.1f);
            sat.KneeLeft = ProceduralAnimation.SolveTwoBone(sat.HipLeft, sole + Vector3.left * RiderPoseSolver.StanceHalfLength,
                RiderPoseSolver.ThighLength, RiderPoseSolver.ShinLength, sat.KneeHintLeft, out sat.AnkleLeft);
            sat.KneeRight = ProceduralAnimation.SolveTwoBone(sat.HipRight, sole + Vector3.right * RiderPoseSolver.StanceHalfLength,
                RiderPoseSolver.ThighLength, RiderPoseSolver.ShinLength, sat.KneeHintRight, out sat.AnkleRight);

            sat.ShoulderLeft = pelvis + upper * new Vector3(-RiderPoseSolver.ShoulderHalfWidth, RiderPoseSolver.ShoulderHeight, 0f);
            sat.ShoulderRight = pelvis + upper * new Vector3(RiderPoseSolver.ShoulderHalfWidth, RiderPoseSolver.ShoulderHeight, 0f);
            sat.ElbowLeft = ProceduralAnimation.SolveTwoBone(sat.ShoulderLeft, new Vector3(-0.4f, 0.05f, -SeatBack - 0.34f),
                RiderPoseSolver.UpperArmLength, RiderPoseSolver.ForearmLength, new Vector3(-0.5f, 0.2f, -1f), out sat.HandLeft);
            sat.ElbowRight = ProceduralAnimation.SolveTwoBone(sat.ShoulderRight, new Vector3(0.4f, 0.05f, -SeatBack - 0.34f),
                RiderPoseSolver.UpperArmLength, RiderPoseSolver.ForearmLength, new Vector3(0.5f, 0.2f, -1f), out sat.HandRight);

            Blend(ref pose, sat, share);
        }

        private static void Blend(ref RiderPose pose, in RiderPose to, float share)
        {
            pose.RigPosition = Vector3.Lerp(pose.RigPosition, to.RigPosition, share);
            pose.RigRotation = Quaternion.Slerp(pose.RigRotation, to.RigRotation, share);
            pose.BoardPosition = Vector3.Lerp(pose.BoardPosition, to.BoardPosition, share);
            pose.BoardRotation = Quaternion.Slerp(pose.BoardRotation, to.BoardRotation, share);
            pose.Pelvis = Vector3.Lerp(pose.Pelvis, to.Pelvis, share);
            pose.Neck = Vector3.Lerp(pose.Neck, to.Neck, share);
            pose.Head = Vector3.Lerp(pose.Head, to.Head, share);
            pose.HipLeft = Vector3.Lerp(pose.HipLeft, to.HipLeft, share);
            pose.HipRight = Vector3.Lerp(pose.HipRight, to.HipRight, share);
            pose.KneeLeft = Vector3.Lerp(pose.KneeLeft, to.KneeLeft, share);
            pose.KneeRight = Vector3.Lerp(pose.KneeRight, to.KneeRight, share);
            pose.AnkleLeft = Vector3.Lerp(pose.AnkleLeft, to.AnkleLeft, share);
            pose.AnkleRight = Vector3.Lerp(pose.AnkleRight, to.AnkleRight, share);
            pose.ShoulderLeft = Vector3.Lerp(pose.ShoulderLeft, to.ShoulderLeft, share);
            pose.ShoulderRight = Vector3.Lerp(pose.ShoulderRight, to.ShoulderRight, share);
            pose.ElbowLeft = Vector3.Lerp(pose.ElbowLeft, to.ElbowLeft, share);
            pose.ElbowRight = Vector3.Lerp(pose.ElbowRight, to.ElbowRight, share);
            pose.HandLeft = Vector3.Lerp(pose.HandLeft, to.HandLeft, share);
            pose.HandRight = Vector3.Lerp(pose.HandRight, to.HandRight, share);
            pose.UpperBody = Quaternion.Slerp(pose.UpperBody, to.UpperBody, share);
            pose.Hips = Quaternion.Slerp(pose.Hips, to.Hips, share);
            pose.HeadRotation = Quaternion.Slerp(pose.HeadRotation, to.HeadRotation, share);
            pose.FootLeft = Quaternion.Slerp(pose.FootLeft, to.FootLeft, share);
            pose.FootRight = Quaternion.Slerp(pose.FootRight, to.FootRight, share);
            pose.KneeHintLeft = Vector3.Lerp(pose.KneeHintLeft, to.KneeHintLeft, share);
            pose.KneeHintRight = Vector3.Lerp(pose.KneeHintRight, to.KneeHintRight, share);
            pose.ElbowHintLeft = Vector3.Lerp(pose.ElbowHintLeft, to.ElbowHintLeft, share);
            pose.ElbowHintRight = Vector3.Lerp(pose.ElbowHintRight, to.ElbowHintRight, share);
        }
    }
}
