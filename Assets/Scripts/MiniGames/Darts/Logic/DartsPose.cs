using System;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.MiniGames
{
    /// <summary>What the regular is about: each 0 to 1, and all of them may be anywhere between.</summary>
    public struct DartsStance
    {
        /// <summary>Side on at the line with the dart by the cheek, and the arm on its way out from there.</summary>
        public float Ready, Out;
        public float Cheer, Wave, Walk;

        /// <summary>The head's turn from straight ahead (radians, + to the right).</summary>
        public float LookYaw;
    }

    /// <summary>
    /// The regular's bones: hands on the belt, walking to the line, a dart thrown from the elbow with the rest of the body
    /// still, both arms up, a wave. The same rig and bodies as everybody else on the mountain (NpcRig, NpcArt); the
    /// dart hangs on the right hand's pole bone, that bone's front being the way it points. Body space: +Y up, +Z the way
    /// the body faces, feet at the origin. Engine-free, no garbage.
    /// </summary>
    public sealed class DartsPose
    {
        public readonly Vec3[] Position = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Axis = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Front = new Vec3[NpcRig.BoneCount];

        /// <summary>At the line the body stands turned this far left of the board (radians): the right shoulder goes first.</summary>
        public const float SideOn = 1.05f;

        /// <summary>The way to the board, in the body's space while it stands so.</summary>
        public static readonly Vec3 ToBoard = new Vec3(MathF.Sin(SideOn), 0f, MathF.Cos(SideOn));

        private static readonly Vec3 Up = NpcMath.Up, Fwd = NpcMath.Forward, Right = NpcMath.Right;

        private Vec3 _axis, _front, _side;

        public void Solve(in DartsStance stance, float time)
        {
            float ready = NpcMath.Clamp01(stance.Ready), outward = NpcMath.Clamp01(stance.Out) * ready;
            float cheer = NpcMath.Clamp01(stance.Cheer) * (1f - ready), wave = NpcMath.Clamp01(stance.Wave) * (1f - ready), walk = NpcMath.Clamp01(stance.Walk) * (1f - ready);

            float breath = 0.006f * MathF.Sin(time * 1.9f), hop = cheer * 0.06f * MathF.Abs(MathF.Sin(time * 7f));
            float step = MathF.Sin(time * 8.5f), lift = walk * 0.02f * MathF.Abs(step);
            // The weight on the front foot at the line
            Vec3 pelvis = new Vec3(0f, 0.855f + breath + hop + lift, 0f) + ToBoard * (0.09f * ready + 0.02f * outward);

            float stride = 0.24f * walk * step;
            Vec3 footL = NpcMath.Lerp(new Vec3(-0.12f, 0.09f + hop + 0.10f * walk * MathF.Max(0f, MathF.Cos(time * 8.5f)), stride),
                ToBoard * -0.20f + new Vec3(-0.02f, 0.10f, 0f), ready);
            Vec3 footR = NpcMath.Lerp(new Vec3(0.12f, 0.09f + hop + 0.10f * walk * MathF.Max(0f, -MathF.Cos(time * 8.5f)), -stride),
                ToBoard * 0.20f + new Vec3(0f, 0.09f, 0f), ready);
            Vec3 hipL = pelvis - Right * NpcRig.HipHalfWidth, hipR = pelvis + Right * NpcRig.HipHalfWidth;
            Vec3 knees = Fwd + Up * 0.1f;
            NpcMath.TwoBone(hipL, footL, NpcRig.ThighLength, NpcRig.ShinLength, knees, out Vec3 kneeL, out Vec3 ankleL);
            NpcMath.TwoBone(hipR, footR, NpcRig.ThighLength, NpcRig.ShinLength, knees, out Vec3 kneeR, out Vec3 ankleR);
            Limb(NpcBone.ThighL, hipL, kneeL, Fwd);
            Limb(NpcBone.ThighR, hipR, kneeR, Fwd);
            Limb(NpcBone.ShinL, kneeL, ankleL, Fwd);
            Limb(NpcBone.ShinR, kneeR, ankleR, Fwd);
            Set(NpcBone.FootL, ankleL, Up, Fwd);
            // The front foot points at the board, nearly
            Set(NpcBone.FootR, ankleR, Up, NpcMath.YawY(Fwd, 0.7f * ready));
            Set(NpcBone.Board, Vec3.Zero, Up, Fwd);

            // Leaning in a little towards the board
            _axis = NpcMath.Normalize(NpcMath.PitchX(Up, 0.03f - 0.08f * cheer + 0.05f * walk) + ToBoard * ((0.10f + 0.03f * outward) * ready), Up);
            _front = NpcMath.Square(Fwd, _axis, Right);
            _side = Vec3.Cross(_axis, _front);
            Set(NpcBone.Torso, pelvis, _axis, _front);

            Vec3 shoulders = pelvis + _axis * NpcRig.ShoulderUp;
            Vec3 shoulderL = shoulders - _side * NpcRig.ShoulderHalfWidth, shoulderR = shoulders + _side * NpcRig.ShoulderHalfWidth;

            // The right hand: hangs, swings, waves, goes up; at the line it is by the cheek, and goes straight out from there
            Vec3 hang = shoulderR + new Vec3(0.09f, -0.49f, 0.08f + 0.16f * walk * step);
            Vec3 waving = shoulderR + new Vec3(0.17f + 0.10f * MathF.Sin(time * 9f), 0.45f, 0.08f);
            Vec3 raised = shoulderR + new Vec3(0.18f, 0.50f, 0.04f);
            float pump = (1f - outward) * 0.022f * MathF.Sin(time * 5.5f);
            Vec3 cocked = shoulderR + ToBoard * (0.13f + pump) + new Vec3(0f, 0.27f, 0f), thrown = shoulderR + ToBoard * 0.52f + new Vec3(0f, 0.15f, 0f);
            Vec3 handR = NpcMath.Lerp(NpcMath.Lerp(NpcMath.Lerp(hang, waving, wave), raised, cheer), NpcMath.Lerp(cocked, thrown, outward), ready);
            Arm(1f, shoulderR, handR, NpcMath.Lerp(_side * 0.6f - _front * 0.8f, ToBoard + Up * -0.25f, ready));

            // The left one: on the belt, or up with the other
            Vec3 belt = pelvis + new Vec3(-0.21f, 0.06f, 0.10f), swung = shoulderL + new Vec3(-0.09f, -0.49f, 0.08f - 0.16f * walk * step);
            Vec3 lifted = shoulderL + new Vec3(-0.18f, 0.50f, 0.04f);
            Arm(-1f, shoulderL, NpcMath.Lerp(NpcMath.Lerp(belt, swung, walk), lifted, cheer), _side * -0.9f - _front * 0.4f);

            Vec3 points = NpcMath.Normalize(NpcMath.Lerp(Fwd, ToBoard + Up * (0.10f - 0.2f * outward), ready), Fwd);
            Set(NpcBone.PoleR, Position[(int)NpcBone.PoleR], NpcMath.Square(Up, points, Right), points);
            Set(NpcBone.PoleL, Position[(int)NpcBone.PoleL], Up, Fwd);

            Vec3 neck = pelvis + _axis * NpcRig.SpineLength;
            Vec3 headUp = NpcMath.Normalize(NpcMath.Lerp(_axis, Up, 0.7f), Up);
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
