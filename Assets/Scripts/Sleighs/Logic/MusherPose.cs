using System;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Sleighs
{
    /// <summary>What a musher is doing this frame.</summary>
    public struct MusherMotion
    {
        /// <summary>Leaning into a bend (radians, + to the right), and how far the sled's front is up (radians): they stand upright all the same.</summary>
        public float Lean, Climb;

        /// <summary>0..1: kicking along with one foot.</summary>
        public float Push;

        /// <summary>0..1: a boot on the brake between the runners, and the weight back.</summary>
        public float Brake;

        /// <summary>0..1: low, with the knees bent.</summary>
        public float Crouch;

        public float LookYaw, Time;

        /// <summary>Wave, Cheer or Flinch, with one arm: the other hand never leaves the handlebar.</summary>
        public NpcGesture Gesture;
        public float GestureWeight, GestureSide;
    }

    /// <summary>
    /// How a musher stands: the boots on the ends of the runners and the hands on the handlebar (DogTeamRig), knees and elbows bent and
    /// the weight in the bends, a foot off to kick along, an arm up to wave. The bones are a person's (NpcBone); the space is the sled's,
    /// from the boards under the boots, at the musher's own size. No engine, and nothing allocated a frame.
    /// </summary>
    public sealed class MusherPose
    {
        public readonly Vec3[] Position = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Axis = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Front = new Vec3[NpcRig.BoneCount];

        private const float KickSeconds = 0.95f, HandInset = 0.03f;

        /// <summary>From the sled's middle to where the pose is measured from.</summary>
        public static readonly Vec3 Stand = new Vec3(0f, DogTeamRig.BoardY, DogTeamRig.BoardZ);

        public Vec3 Hand(int side) => Position[(int)(side < 0 ? NpcBone.ForearmL : NpcBone.ForearmR)] + Axis[(int)(side < 0 ? NpcBone.ForearmL : NpcBone.ForearmR)] * NpcRig.ForearmLength;
        public Vec3 Ankle(int side) => Position[(int)(side < 0 ? NpcBone.FootL : NpcBone.FootR)];

        /// <summary>size: the musher's own (PersonLooks.Look.Size), so that the hands still reach the bar and the boots their boards.</summary>
        public void Solve(in MusherMotion m, float size)
        {
            float own = 1f / size, brake = NpcMath.Clamp01(m.Brake), push = NpcMath.Clamp01(m.Push) * (1f - brake), crouch = NpcMath.Clamp01(m.Crouch);
            float sway = 0.012f * MathF.Sin(1.9f * m.Time) + 0.008f * MathF.Sin(3.1f * m.Time + 1f);

            // One foot, then after four kicks the other
            float round = m.Time / KickSeconds, t = round - MathF.Floor(round), kicks = ((int)MathF.Floor(round / 4f) & 1) == 0 ? 1f : -1f;
            Kick(t, out float kickY, out float kickZ, out float tip);

            float height = NpcMath.Lerp(0.795f, 0.58f, crouch) - 0.05f * push * MathF.Max(0f, -kickZ) * 2f - 0.04f * brake;
            var hips = new Vec3(0.12f * m.Lean + sway - 0.05f * push * kicks, height, NpcMath.Lerp(-0.07f, -0.2f, Math.Max(crouch, brake)));
            float pitch = NpcMath.Lerp(0.22f, 0.62f, crouch) - 0.12f * brake + 0.1f * push + 0.6f * m.Climb, lean = 0.55f * m.Lean;
            Vec3 axis = NpcMath.RollZ(NpcMath.PitchX(NpcMath.Up, pitch), lean), front = NpcMath.RollZ(NpcMath.PitchX(NpcMath.Forward, pitch), lean);
            Vec3 right = Vec3.Cross(axis, front);
            Set(NpcBone.Torso, hips, axis, front);

            float look = Math.Max(-1.5f, Math.Min(1.5f, m.LookYaw));
            Set(NpcBone.Head, hips + axis * NpcRig.SpineLength, NpcMath.RollZ(NpcMath.PitchX(NpcMath.Up, 0.25f * pitch), 0.4f * lean),
                NpcMath.RollZ(NpcMath.YawY(NpcMath.PitchX(NpcMath.Forward, 0.25f * pitch * (1f - 0.5f * MathF.Abs(look))), look), 0.4f * lean));
            Square(NpcBone.Head);

            for (int s = -1; s <= 1; s += 2)
            {
                bool left = s < 0;
                // The legs
                var ankle = new Vec3(s * DogTeamRig.RunnerHalf * own, NpcPose.SitAnkleHeight, s * 0.03f);
                float foot = 0f;
                if (s == (int)kicks && push > 0f)
                {
                    var down = new Vec3(s * 0.16f * own, NpcPose.SitAnkleHeight + kickY - DogTeamRig.BoardY * own * (kickY > 0.03f ? 0.6f : 1f), kickZ);
                    ankle = NpcMath.Lerp(ankle, down, push);
                    foot = tip * push;
                }
                if (!left && brake > 0f) ankle = NpcMath.Lerp(ankle, new Vec3(0.02f, NpcPose.SitAnkleHeight + 0.02f, -0.02f), brake);
                Vec3 hip = hips + right * (s * NpcRig.HipHalfWidth), knees = NpcMath.Forward + NpcMath.Right * (s * 0.25f + 0.4f * m.Lean);
                NpcMath.TwoBone(hip, ankle, NpcRig.ThighLength, NpcRig.ShinLength, knees, out Vec3 knee, out Vec3 end);
                Limb(left ? NpcBone.ThighL : NpcBone.ThighR, hip, knee, NpcMath.Forward);
                Limb(left ? NpcBone.ShinL : NpcBone.ShinR, knee, end, NpcMath.Forward);
                Set(left ? NpcBone.FootL : NpcBone.FootR, end, NpcMath.PitchX(NpcMath.Up, foot), NpcMath.YawY(NpcMath.PitchX(NpcMath.Forward, foot), s * 0.12f));
                Square(left ? NpcBone.FootL : NpcBone.FootR);

                // The arms
                Vec3 shoulder = hips + axis * NpcRig.ShoulderUp + right * (s * NpcRig.ShoulderHalfWidth);
                var hand = new Vec3(s * (DogTeamRig.GripX + HandInset) * own, (DogTeamRig.GripY - DogTeamRig.BoardY + 0.02f) * own, (DogTeamRig.GripZ - DogTeamRig.BoardZ) * own);
                Vec3 elbows = right * (0.8f * s) - NpcMath.Up * 0.6f - front * 0.3f;
                float up = s == (m.GestureSide < 0f ? -1 : 1) ? NpcMath.Clamp01(m.GestureWeight) : 0f;
                if (up > 0f && m.Gesture != NpcGesture.None) hand = NpcMath.Lerp(hand, Gesture(m, shoulder, s), up * up * (3f - 2f * up));
                NpcMath.TwoBone(shoulder, hand, NpcRig.UpperArmLength, NpcRig.ForearmLength, elbows, out Vec3 elbow, out Vec3 reached);
                Limb(left ? NpcBone.UpperArmL : NpcBone.UpperArmR, shoulder, elbow, front);
                Limb(left ? NpcBone.ForearmL : NpcBone.ForearmR, elbow, reached, front);
                Set(left ? NpcBone.PoleL : NpcBone.PoleR, reached, NpcMath.Up, NpcMath.Forward);
            }
            Set(NpcBone.Board, Vec3.Zero, NpcMath.Up, NpcMath.Forward);
        }

        private static Vec3 Gesture(in MusherMotion m, Vec3 shoulder, int side)
        {
            switch (m.Gesture)
            {
                case NpcGesture.Flinch: return shoulder + new Vec3(-0.12f * side, 0.2f, 0.26f);
                // A fist that goes up and down with the shouting
                case NpcGesture.Cheer: return shoulder + new Vec3(0.12f * side, 0.42f + 0.09f * MathF.Sin(13f * m.Time), 0.1f);
                default: return shoulder + new Vec3((0.2f + 0.13f * MathF.Sin(9f * m.Time)) * side, 0.42f, 0.08f);
            }
        }

        // Off the board, down on the snow beside it, back along it and up again: how high over the board, how far along, and the toes' tip
        private static void Kick(float t, out float y, out float z, out float tip)
        {
            if (t < 0.25f)
            {
                float u = t / 0.25f;
                z = 0.12f * u;
                y = 0.1f * MathF.Sin(MathF.PI * u);
                tip = 0f;
            }
            else if (t < 0.6f)
            {
                float u = (t - 0.25f) / 0.35f;
                z = 0.12f - 0.56f * u;
                y = 0f;
                tip = 0.5f * u;
            }
            else
            {
                float u = (t - 0.6f) / 0.4f, ease = u * u * (3f - 2f * u);
                z = -0.44f * (1f - ease);
                y = 0.17f * MathF.Sin(MathF.PI * u);
                tip = 0.5f * (1f - ease);
            }
        }

        private void Limb(NpcBone bone, Vec3 from, Vec3 to, Vec3 front)
        {
            Vec3 axis = NpcMath.Normalize(to - from, new Vec3(0f, -1f, 0f));
            Set(bone, from, axis, NpcMath.Square(front, axis, NpcMath.Up));
        }

        private void Square(NpcBone bone) => Front[(int)bone] = NpcMath.Square(Front[(int)bone], Axis[(int)bone], NpcMath.Forward);

        private void Set(NpcBone bone, Vec3 at, Vec3 axis, Vec3 front)
        {
            Position[(int)bone] = at;
            Axis[(int)bone] = axis;
            Front[(int)bone] = front;
        }
    }
}
