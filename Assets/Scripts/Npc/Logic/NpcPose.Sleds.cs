using System;
using Shredsquatch.Art;

namespace Shredsquatch.Npc
{
    // The sledders, sat low on what is on their Board bone: a wooden sled, an inflatable tube that goes
    // round with whoever is in it, and a toboggan (its front passenger is part of it)
    public sealed partial class NpcPose
    {
        /// <summary>The pelvis joint over the snow in the hole of a tube, and how far the back lies back in it, radians.</summary>
        public const float TubePelvisHeight = 0.19f;
        public const float TubePitch = -0.46f;

        private void SolveSledder(in NpcPoseInput input)
        {
            float stand = NpcMath.Clamp01(input.Stand);
            float crouch = NpcMath.Clamp01(input.Crouch);
            float lean = NpcSteering.Clamp(input.Lean, -NpcSteering.MaxLean, NpcSteering.MaxLean) * (1f - stand);
            bool tube = input.Style == NpcStyle.Tube, toboggan = input.Style == NpcStyle.Toboggan;

            // The sled hardly tips, or its runners would go under; the snow shakes everyone a little
            float tip = lean * 0.05f, shake = 0.005f * (1f - stand) * MathF.Sin(input.Time * 23f);
            Vec3 up = NpcMath.RollZ(Up, tip), right = NpcMath.RollZ(Right, tip);
            Set(NpcBone.Board, new Vec3(0f, 0f, 0f), up, Fwd);

            // Where they sit, where the boots are and how far back those tip, how far the back leans, where the hands hold on
            float seatY, seatZ, footX, footY, footZ, toesUp, pitch, holdX, holdY, holdZ, kneesOut;
            if (tube)
            {
                seatY = TubePelvisHeight; seatZ = -0.13f;
                footX = 0.19f; footY = 0.43f; footZ = 0.62f; toesUp = 0.9f; kneesOut = 0.15f;
                pitch = TubePitch;
                holdX = NpcRig.TubeHandleX; holdY = NpcRig.TubeHandleY + 0.03f; holdZ = NpcRig.TubeHandleZ;
            }
            else if (toboggan)
            {
                // Legs either side of the child in front, leaning back against the rope
                seatY = NpcRig.TobogganDeck + BenchPelvis; seatZ = NpcRig.TobogganSeatZ;
                footX = 0.215f; footY = NpcRig.TobogganDeck + SitAnkleHeight; footZ = 0.12f; toesUp = 0.15f; kneesOut = 0.55f;
                pitch = NpcMath.Lerp(-0.16f, 0.10f, crouch);
                holdX = NpcRig.TobogganRopeX; holdY = NpcRig.TobogganRopeY; holdZ = NpcRig.TobogganRopeZ;
            }
            else
            {
                seatY = NpcRig.SledDeck + BenchPelvis; seatZ = NpcRig.SledDeckZ;
                footX = NpcRig.SledBarX; footY = NpcRig.SledBarY + 0.05f; footZ = NpcRig.SledBarZ - 0.10f; toesUp = 0.75f; kneesOut = 0.25f;
                pitch = NpcMath.Lerp(-0.14f, 0.26f, crouch);
                holdX = NpcRig.SledRopeX; holdY = NpcRig.SledRopeY; holdZ = NpcRig.SledRopeZ;
            }

            _pelvis = up * (seatY + shake) + right * (0.05f * lean) + Fwd * seatZ;
            Vec3 hipL = _pelvis - right * NpcRig.HipHalfWidth, hipR = _pelvis + right * NpcRig.HipHalfWidth;
            Vec3 ankleL = up * footY - right * footX + Fwd * footZ, ankleR = up * footY + right * footX + Fwd * footZ;
            NpcMath.TwoBone(hipL, ankleL, NpcRig.ThighLength, NpcRig.ShinLength, Up - right * kneesOut, out Vec3 kneeL, out Vec3 footL);
            NpcMath.TwoBone(hipR, ankleR, NpcRig.ThighLength, NpcRig.ShinLength, Up + right * kneesOut, out Vec3 kneeR, out Vec3 footR);

            pitch += GesturePitch(input) * 0.6f;
            float roll = tip + lean * 0.55f;
            SetTorso(NpcMath.RollZ(NpcMath.PitchX(Up, pitch), roll), NpcMath.RollZ(NpcMath.PitchX(Fwd, pitch), roll));

            // Gestures go up into the air, not back along a spine that lies back
            _raise = NpcMath.Normalize(_torsoAxis + Up * 0.6f, Up);
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Vec3 shoulder = Shoulder(side);
                Vec3 hand = up * holdY + right * (side * holdX) + Fwd * holdZ;
                Vec3 unused = hand;
                ApplyGesture(input, side, shoulder, ref hand, ref unused);
                SetArm(side, shoulder, hand, _torsoRight * side - _torsoFront * 0.3f - _torsoAxis * 0.6f);
            }

            SetLimb(NpcBone.ThighL, hipL, kneeL, Fwd);
            SetLimb(NpcBone.ThighR, hipR, kneeR, Fwd);
            SetLimb(NpcBone.ShinL, kneeL, footL, Up);
            SetLimb(NpcBone.ShinR, kneeR, footR, Up);
            Vec3 soleUp = NpcMath.RollZ(NpcMath.PitchX(Up, -toesUp), tip), toe = NpcMath.RollZ(NpcMath.PitchX(Fwd, -toesUp), tip);
            Set(NpcBone.FootL, footL, soleUp, NpcMath.Square(toe, soleUp, Fwd));
            Set(NpcBone.FootR, footR, soleUp, NpcMath.Square(toe, soleUp, Fwd));

            if (!tube)
            {
                SetHead(input, lean, -1.3f, 1.3f);
                return;
            }

            // The head looks where it is asked to while the rest goes round under it, as far as the neck lets it
            NpcPoseInput turned = input;
            turned.LookYaw = (float)Math.IEEERemainder(input.LookYaw - input.Spin, 2.0 * Math.PI);
            SetHead(turned, lean, -1.3f, 1.3f);
            if (input.Spin == 0f) return;
            for (int i = 0; i < NpcRig.BoneCount; i++)
            {
                Position[i] = NpcMath.YawY(Position[i], input.Spin);
                Axis[i] = NpcMath.YawY(Axis[i], input.Spin);
                Front[i] = NpcMath.YawY(Front[i], input.Spin);
            }
        }
    }
}
