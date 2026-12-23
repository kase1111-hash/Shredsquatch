using System;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>
    /// The Keeper of the ice's bones: standing with one hand on an upright broom, down in a curler's lunge with
    /// the other hand on a stone, and up again to cheer or wave. The same rig and the same bodies as everybody
    /// else on the mountain (NpcRig, NpcArt), with a pose of its own; the broom hangs on the left hand's pole
    /// bone. Body space: +Y up, +Z the way the Keeper faces, feet at the origin. Engine-free, no garbage.
    /// </summary>
    public sealed class CurlingKeeperPose
    {
        public readonly Vec3[] Position = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Axis = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Front = new Vec3[NpcRig.BoneCount];

        /// <summary>From the hand on the broom to its head on the ice, standing.</summary>
        public const float BroomBelow = 1.02f;

        /// <summary>The hand on the stone in the lunge: in body space, before the body's own size.</summary>
        public static readonly Vec3 StoneHand = new Vec3(0.10f, 0.32f, CurlingStage.StoneAhead + 0.02f);

        private static readonly Vec3 Up = NpcMath.Up, Fwd = NpcMath.Forward, Right = NpcMath.Right;

        private Vec3 _pelvis, _axis, _front, _side;

        public void Solve(float lunge, float cheer, float wave, float lookYaw, float time)
        {
            lunge = NpcMath.Clamp01(lunge);
            cheer = NpcMath.Clamp01(cheer) * (1f - lunge);
            wave = NpcMath.Clamp01(wave) * (1f - lunge);

            float breath = 0.006f * MathF.Sin(time * 1.9f);
            float hop = cheer * 0.07f * MathF.Abs(MathF.Sin(time * 7f));
            _pelvis = NpcMath.Lerp(new Vec3(0f, 0.86f + breath + hop, 0f), new Vec3(-0.02f, 0.36f, -0.10f), lunge);

            // The front foot flat under the chest, the back leg stretched out behind on its toes
            var ankleL = NpcMath.Lerp(new Vec3(-0.11f, 0.09f + hop, 0.02f), new Vec3(-0.12f, 0.09f, 0.20f), lunge);
            var ankleR = NpcMath.Lerp(new Vec3(0.11f, 0.09f + hop, -0.02f), new Vec3(0.13f, 0.11f, -0.80f), lunge);
            Vec3 hipL = _pelvis - Right * NpcRig.HipHalfWidth, hipR = _pelvis + Right * NpcRig.HipHalfWidth;
            NpcMath.TwoBone(hipL, ankleL, NpcRig.ThighLength, NpcRig.ShinLength, Fwd + Up * (0.1f + lunge), out Vec3 kneeL, out Vec3 footL);
            NpcMath.TwoBone(hipR, ankleR, NpcRig.ThighLength, NpcRig.ShinLength, NpcMath.Lerp(Fwd, Up * -1f, lunge), out Vec3 kneeR, out Vec3 footR);
            Limb(NpcBone.ThighL, hipL, kneeL, Fwd);
            Limb(NpcBone.ThighR, hipR, kneeR, Fwd);
            Limb(NpcBone.ShinL, kneeL, footL, Fwd);
            Limb(NpcBone.ShinR, kneeR, footR, Fwd);
            Boot(NpcBone.FootL, footL, 0f);
            Boot(NpcBone.FootR, footR, 1.05f * lunge);
            Set(NpcBone.Board, Vec3.Zero, Up, Fwd);

            float pitch = NpcMath.Lerp(0.04f - 0.10f * cheer, 0.98f, lunge);
            _axis = NpcMath.PitchX(Up, pitch);
            _front = NpcMath.PitchX(Fwd, pitch);
            _side = Vec3.Cross(_axis, _front);
            Set(NpcBone.Torso, _pelvis, _axis, _front);

            Vec3 shoulders = _pelvis + _axis * NpcRig.ShoulderUp;
            Vec3 shoulderL = shoulders - _side * NpcRig.ShoulderHalfWidth, shoulderR = shoulders + _side * NpcRig.ShoulderHalfWidth;

            // The right hand hangs, waves, goes up, or is on the stone
            Vec3 hang = shoulderR + new Vec3(0.09f, -0.50f, 0.07f);
            Vec3 waving = shoulderR + new Vec3(0.16f + 0.10f * MathF.Sin(time * 9f), 0.46f, 0.08f);
            Vec3 raised = shoulderR + new Vec3(0.20f, 0.50f, 0.04f);
            Vec3 handR = NpcMath.Lerp(NpcMath.Lerp(NpcMath.Lerp(hang, waving, wave), raised, cheer), StoneHand, lunge);
            Arm(1f, shoulderR, handR);

            // The left one holds the broom: upright on the ice, over the head, or out to the side to lean on
            var stood = new Vec3(-0.40f, BroomBelow, 0.16f);
            Vec3 lifted = shoulderL + new Vec3(-0.16f, 0.50f, 0.04f);
            var leant = new Vec3(-0.50f, 0.34f, 0.24f);
            Vec3 handL = Arm(-1f, shoulderL, NpcMath.Lerp(NpcMath.Lerp(stood, lifted, cheer), leant, lunge));
            Vec3 broomUp = NpcMath.Lerp(Up, NpcMath.RollZ(Up, 1.2f + 0.25f * MathF.Sin(time * 7f)), cheer);

            // In the lunge it lies out beside them, its head on the ice behind
            Vec3 leantUp = NpcMath.Normalize(new Vec3(0.25f, 0.30f, 0.93f), Up);
            broomUp = NpcMath.Normalize(NpcMath.Lerp(broomUp, leantUp, lunge), Up);
            Set(NpcBone.PoleL, handL, broomUp, NpcMath.Square(Fwd, broomUp, Right));
            Set(NpcBone.PoleR, Position[(int)NpcBone.PoleR], Up, Fwd);

            Vec3 neck = _pelvis + _axis * NpcRig.SpineLength;
            Vec3 headUp = NpcMath.Normalize(NpcMath.Lerp(NpcMath.Lerp(_axis, Up, 0.6f), Up, lunge * 0.5f), Up);
            Vec3 look = NpcMath.YawY(Fwd, Math.Clamp(lookYaw, -1.2f, 1.2f));
            Set(NpcBone.Head, neck, headUp, NpcMath.Square(look, headUp, _front));
        }

        private Vec3 Arm(float side, Vec3 shoulder, Vec3 hand)
        {
            Vec3 elbowHint = _side * (side * 0.6f) - _front * 0.8f;
            NpcMath.TwoBone(shoulder, hand, NpcRig.UpperArmLength, NpcRig.ForearmLength, elbowHint, out Vec3 elbow, out Vec3 reached);
            bool left = side < 0f;
            Limb(left ? NpcBone.UpperArmL : NpcBone.UpperArmR, shoulder, elbow, _front);
            Limb(left ? NpcBone.ForearmL : NpcBone.ForearmR, elbow, reached, _front);
            Position[(int)(left ? NpcBone.PoleL : NpcBone.PoleR)] = reached;
            return reached;
        }

        // A boot flat on the ice, or up on its toes (tip, radians)
        private void Boot(NpcBone bone, Vec3 ankle, float tip)
        {
            Set(bone, ankle, NpcMath.PitchX(Up, tip), NpcMath.PitchX(Fwd, tip));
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
