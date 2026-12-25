using System;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.MiniGames
{
    /// <summary>What she is about: each 0 to 1, and all of them may be anywhere between.</summary>
    public struct ShuffleStance
    {
        /// <summary>Bent over the table with a hand on the puck.</summary>
        public float Ready;

        /// <summary>That hand, from -1 (drawn back) to 1 (it has pushed).</summary>
        public float Reach;
        public float Cheer, Wave, Walk;

        /// <summary>The head's turn from straight ahead (radians, + to the right).</summary>
        public float LookYaw;
    }

    /// <summary>
    /// Granny's bones at the shuffleboard: hands folded, a quick walk round the table's end, bent over it to push, both
    /// arms up, a wave. The same rig and bodies as everybody else on the mountain (NpcRig, NpcArt). Body space: +Y up, +Z the
    /// way the body faces, feet at the origin. Engine-free, no garbage.
    /// </summary>
    public sealed class ShufflePose
    {
        public readonly Vec3[] Position = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Axis = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Front = new Vec3[NpcRig.BoneCount];

        /// <summary>How far she leans over the table (radians).</summary>
        public const float Bent = 0.72f;

        private static readonly Vec3 Up = NpcMath.Up, Fwd = NpcMath.Forward, Right = NpcMath.Right;

        private Vec3 _axis, _front, _side;

        /// <summary>puck: where the middle of the puck's top is, in the body's own space.</summary>
        public void Solve(in ShuffleStance stance, Vec3 puck, float time)
        {
            float ready = NpcMath.Clamp01(stance.Ready), reach = Math.Clamp(stance.Reach, -1f, 1f) * ready;
            float cheer = NpcMath.Clamp01(stance.Cheer) * (1f - ready), wave = NpcMath.Clamp01(stance.Wave) * (1f - ready), walk = NpcMath.Clamp01(stance.Walk) * (1f - ready);

            float breath = 0.006f * MathF.Sin(time * 1.9f), hop = cheer * 0.05f * MathF.Abs(MathF.Sin(time * 7f));
            // Small quick steps
            float step = MathF.Sin(time * 11f), lift = walk * 0.02f * MathF.Abs(step), stride = 0.19f * walk * step;
            Vec3 pelvis = new Vec3(0f, 0.855f + breath + hop + lift - 0.02f * ready, -0.05f * ready + 0.04f * reach);

            float up = MathF.Cos(time * 11f);
            Vec3 footL = new Vec3(-0.12f, 0.09f + hop + 0.08f * walk * MathF.Max(0f, up), stride - 0.02f * ready);
            // One foot back, and it comes up a little as she pushes
            Vec3 footR = new Vec3(0.12f, 0.09f + hop + 0.08f * walk * MathF.Max(0f, -up) + 0.07f * MathF.Max(0f, reach), -stride - 0.20f * ready);
            Vec3 hipL = pelvis - Right * NpcRig.HipHalfWidth, hipR = pelvis + Right * NpcRig.HipHalfWidth;
            Vec3 knees = Fwd + Up * 0.1f;
            NpcMath.TwoBone(hipL, footL, NpcRig.ThighLength, NpcRig.ShinLength, knees, out Vec3 kneeL, out Vec3 ankleL);
            NpcMath.TwoBone(hipR, footR, NpcRig.ThighLength, NpcRig.ShinLength, knees, out Vec3 kneeR, out Vec3 ankleR);
            Limb(NpcBone.ThighL, hipL, kneeL, Fwd);
            Limb(NpcBone.ThighR, hipR, kneeR, Fwd);
            Limb(NpcBone.ShinL, kneeL, ankleL, Fwd);
            Limb(NpcBone.ShinR, kneeR, ankleR, Fwd);
            Set(NpcBone.FootL, ankleL, Up, Fwd);
            Set(NpcBone.FootR, ankleR, Up, Fwd);
            Set(NpcBone.Board, Vec3.Zero, Up, Fwd);

            float lean = 0.05f - 0.12f * cheer + 0.06f * walk + (Bent + 0.10f * reach) * ready;
            _axis = NpcMath.Normalize(NpcMath.PitchX(Up, lean), Up);
            _front = NpcMath.Square(Fwd, _axis, Right);
            _side = Vec3.Cross(_axis, _front);
            Set(NpcBone.Torso, pelvis, _axis, _front);

            Vec3 shoulders = pelvis + _axis * NpcRig.ShoulderUp;
            Vec3 shoulderL = shoulders - _side * NpcRig.ShoulderHalfWidth, shoulderR = shoulders + _side * NpcRig.ShoulderHalfWidth;

            // Hands folded before her; the right one waves, pushes or goes up
            Vec3 folded = pelvis + new Vec3(0f, 0.12f, 0.24f);
            Vec3 waving = shoulderR + new Vec3(0.27f + 0.09f * MathF.Sin(time * 9f), 0.40f, 0.10f), raised = shoulderR + new Vec3(0.18f, 0.50f, 0.04f);
            Vec3 handR = NpcMath.Lerp(NpcMath.Lerp(folded + new Vec3(0.045f, 0f, 0f), waving, wave), raised, cheer);
            handR = NpcMath.Lerp(handR, puck + new Vec3(0.01f, 0.05f, -0.05f), ready);
            Arm(1f, shoulderR, handR, NpcMath.Lerp(_side * 0.8f - _front * 0.6f, _side * 0.7f + Up * 0.5f, ready));

            // The left one leans on the table's edge
            Vec3 lifted = shoulderL + new Vec3(-0.18f, 0.50f, 0.04f), edge = new Vec3(-0.30f, puck.Y - 0.01f, puck.Z - 0.36f);
            Vec3 handL = NpcMath.Lerp(NpcMath.Lerp(folded - new Vec3(0.045f, 0f, 0f), lifted, cheer), edge, ready);
            Arm(-1f, shoulderL, handL, _side * -0.9f - _front * 0.4f);

            Set(NpcBone.PoleR, Position[(int)NpcBone.PoleR], Up, Fwd);
            Set(NpcBone.PoleL, Position[(int)NpcBone.PoleL], Up, Fwd);

            // Bent over, she looks up along the table all the same
            Vec3 neck = pelvis + _axis * NpcRig.SpineLength;
            Vec3 headUp = NpcMath.Normalize(NpcMath.Lerp(_axis, Up, 0.75f), Up);
            Vec3 look = NpcMath.YawY(Fwd, Math.Clamp(stance.LookYaw, -1.2f, 1.2f));
            Set(NpcBone.Head, neck, headUp, NpcMath.Square(look, headUp, _front));
        }

        private void Arm(float side, Vec3 shoulder, Vec3 hand, Vec3 elbowHint)
        {
            NpcMath.TwoBone(shoulder, hand, NpcRig.UpperArmLength, NpcRig.ForearmLength, elbowHint, out Vec3 elbow, out Vec3 reached);
            bool left = side < 0f;
            Limb(left ? NpcBone.UpperArmL : NpcBone.UpperArmR, shoulder, elbow, _front);
            Limb(left ? NpcBone.ForearmL : NpcBone.ForearmR, elbow, reached, _front);
            Position[(int)(left ? NpcBone.PoleL : NpcBone.PoleR)] = reached;
        }

        private void Limb(NpcBone bone, Vec3 from, Vec3 to, Vec3 frontHint)
        {
            Vec3 axis = NpcMath.Normalize(to - from, new Vec3(0f, -1f, 0f));
            Set(bone, from, axis, NpcMath.Square(frontHint, axis, Up));
        }

        private void Set(NpcBone bone, Vec3 position, Vec3 axis, Vec3 front)
        {
            Position[(int)bone] = position;
            Axis[(int)bone] = axis;
            Front[(int)bone] = front;
        }
    }
}
