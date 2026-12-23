using System;
using Shredsquatch.Art;

namespace Shredsquatch.Npc
{
    /// <summary>What somebody carries on the ice.</summary>
    public enum SkateHands
    {
        /// <summary>Nothing.</summary>
        Free,
        /// <summary>A hockey stick, both hands on it.</summary>
        Stick,
        /// <summary>A goalie's: the stick in the right hand, the big mitt on the left.</summary>
        Goalie,
        /// <summary>A penguin on runners, held by the flippers.</summary>
        Penguin
    }

    /// <summary>What somebody on skates is doing this frame, for the pose solver.</summary>
    public struct SkatePoseInput
    {
        public SkateHands Hands;

        /// <summary>Where in their stride they are, radians (one full turn is a push with each leg, NpcPose.SkateStride metres), and 0..1 how much they stride.</summary>
        public float Stride, Go;

        /// <summary>Into the turn, radians, positive toward +X.</summary>
        public float Lean;

        /// <summary>0..1: sat on the ice; arms out and hardly upright; spinning, arms in; gliding on the left skate, the right leg out behind.</summary>
        public float Down, Wobble, Spin, Glide;

        /// <summary>0..1: that hand held out to somebody beside them, and how high theirs is (m, in this body's own size).</summary>
        public float HoldLeft, HoldRight, HoldHeight;

        /// <summary>The stick: 0 resting on the ice, toward -1 drawn back, toward +1 followed through; and how far its blade is to the right of its place (m).</summary>
        public float Swing, BladeSide;

        /// <summary>0..1 the stick up in the air.</summary>
        public float StickUp;

        /// <summary>A goalie's save: -1..1 how far to the left or right they are down on the ice for it.</summary>
        public float Lunge;

        public NpcGesture Gesture;
        public float GestureWeight, GestureSide;

        /// <summary>Head turn from the way they face, radians, positive toward +X.</summary>
        public float LookYaw;

        /// <summary>Seconds.</summary>
        public float Time;
    }

    /// <summary>
    /// On skates: the push and glide of skating, a spin, an arabesque, hand in hand, a hockey stick with its
    /// blade on the ice, a goalie in front of the net, and sat down on the ice with a bump.
    /// </summary>
    public sealed partial class NpcPose
    {
        /// <summary>Both legs pushing once carry them this far (m).</summary>
        public const float SkateStride = 3.4f;

        /// <summary>The ankle over the ice: the boot's sole on its blade.</summary>
        public const float SkateAnkleHeight = SitAnkleHeight + SkateBlade;
        public const float SkateBlade = 0.055f;

        /// <summary>A hockey stick from the end of its shaft to its blade's heel, and a goalie's shorter one (m).</summary>
        public const float StickLength = NpcRig.PoleLength, GoalieStickLength = 0.85f;

        /// <summary>A stick's blade rests this far ahead of the skates and to the right (m); HockeySim.BladeOf puts the puck there.</summary>
        public const float BladeAhead = 1.0f, BladeRight = 0.16f;

        /// <summary>The penguin stands this far ahead, its flippers this high (m).</summary>
        public const float PenguinAhead = 0.52f, PenguinGrip = 0.80f;

        private const float HandGap = 0.27f;

        public void Solve(in SkatePoseInput input)
        {
            float down = NpcMath.Clamp01(input.Down), up = 1f - down;
            float goalie = input.Hands == SkateHands.Goalie ? up : 0f;
            float spin = NpcMath.Clamp01(input.Spin) * up, glide = NpcMath.Clamp01(input.Glide) * up * (1f - spin);
            float wobble = NpcMath.Clamp01(input.Wobble) * up;
            float go = NpcMath.Clamp01(input.Go) * up * (1f - spin) * (1f - glide) * (1f - goalie);
            float save = NpcSteering.Clamp(input.Lunge, -1f, 1f) * goalie, saved = MathF.Abs(save);
            float lean = NpcSteering.Clamp(input.Lean, -0.45f, 0.45f) * up;
            bool stick = input.Hands == SkateHands.Stick;
            float t = input.Time;

            // The skates: one pushes out and back while the other glides under the body
            Push(input.Stride, go, -1f, out Vec3 ankleL, out float yawL, out float loadL);
            Push(input.Stride + MathF.PI, go, 1f, out Vec3 ankleR, out float yawR, out float loadR);
            Vec3 toesL = Fwd, toesR = Fwd, soleL = Up, soleR = Up;

            float bend = stick ? 0.07f : input.Hands == SkateHands.Penguin ? 0.05f : 0f;
            float height = NpcMath.Lerp(0.885f, 0.80f, go) - bend * (1f - 0.5f * go);
            float pitch = NpcMath.Lerp(0.05f, stick ? 0.46f : 0.27f, go);
            if (stick) pitch = Math.Max(pitch, 0.36f);
            if (input.Hands == SkateHands.Penguin) pitch = 0.34f;
            _pelvis = new Vec3(0.055f * go * (loadR - loadL), height, -0.05f * go - 0.06f * bend / 0.07f);

            // The spin: tall on the left skate, the right foot drawn up to its knee
            _pelvis = NpcMath.Lerp(_pelvis, new Vec3(-0.02f, 0.92f, 0f), spin);
            ankleL = NpcMath.Lerp(ankleL, new Vec3(-0.03f, SkateAnkleHeight, 0f), spin);
            ankleR = NpcMath.Lerp(ankleR, new Vec3(0.03f, 0.50f, 0.13f), spin);
            pitch = NpcMath.Lerp(pitch, -0.03f, spin);

            // The arabesque: chest forward, the right leg long behind
            _pelvis = NpcMath.Lerp(_pelvis, new Vec3(-0.03f, 0.92f, -0.06f), glide);
            ankleL = NpcMath.Lerp(ankleL, new Vec3(-0.04f, SkateAnkleHeight, 0f), glide);
            ankleR = NpcMath.Lerp(ankleR, new Vec3(0.09f, 0.98f, -0.80f), glide);
            pitch = NpcMath.Lerp(pitch, 0.95f, glide);

            // Hardly upright: knees knocking, feet going apart
            float sway = MathF.Sin(t * 5.3f);
            ankleL += new Vec3(-0.09f, 0f, 0.10f * MathF.Sin(t * 7.1f)) * wobble;
            ankleR += new Vec3(0.09f, 0f, -0.10f * MathF.Sin(t * 7.1f)) * wobble;
            _pelvis += new Vec3(0.05f * sway, -0.09f, 0f) * wobble;
            pitch += 0.16f * wobble * MathF.Sin(t * 3.7f);

            // In goal: low and wide; for a save the leg on that side goes out along the ice
            if (goalie > 0f)
            {
                _pelvis = new Vec3(0.20f * save, 0.70f - 0.24f * saved, -0.10f);
                ankleL = new Vec3(-0.27f - 0.38f * Math.Max(0f, -save) + 0.05f * Math.Max(0f, save), SkateAnkleHeight, 0.02f);
                ankleR = new Vec3(0.27f + 0.38f * Math.Max(0f, save) - 0.05f * Math.Max(0f, -save), SkateAnkleHeight, 0.02f);
                yawL = -0.25f;
                yawR = 0.25f;
                pitch = 0.42f;
            }

            // Into the turn, all of them about their skates
            _pelvis = NpcMath.RollZ(_pelvis, lean);

            // Sat on the ice with the skates out ahead, toes up
            if (down > 0f)
            {
                _pelvis = NpcMath.Lerp(_pelvis, new Vec3(0f, SitPelvisHeight, SitPelvisBack), down);
                ankleL = NpcMath.Lerp(ankleL, new Vec3(-0.17f, SitAnkleHeight + 0.085f, 0.50f), down);
                ankleR = NpcMath.Lerp(ankleR, new Vec3(0.17f, SitAnkleHeight + 0.085f, 0.50f), down);
                pitch = NpcMath.Lerp(pitch, SitPitch + 0.12f, down);
                soleL = soleR = NpcMath.Normalize(NpcMath.Lerp(Up, Up * 0.72f - Fwd * 0.7f, down), Up);
                toesL = toesR = NpcMath.Lerp(Fwd, Fwd * 0.72f + Up * 0.7f, down);
            }

            Vec3 bodyRight = NpcMath.RollZ(Right, lean * 0.6f);
            Vec3 hipL = _pelvis - bodyRight * NpcRig.HipHalfWidth, hipR = _pelvis + bodyRight * NpcRig.HipHalfWidth;
            Vec3 kneeHint = NpcMath.Lerp(Fwd + Up * 0.1f, Up + Fwd * 0.3f, down);
            NpcMath.TwoBone(hipL, ankleL, NpcRig.ThighLength, NpcRig.ShinLength, kneeHint - Right * (0.35f * goalie), out Vec3 kneeL, out Vec3 footL);
            NpcMath.TwoBone(hipR, ankleR, NpcRig.ThighLength, NpcRig.ShinLength, kneeHint + Right * (0.35f * goalie + 0.9f * spin), out Vec3 kneeR, out Vec3 footR);

            var body = new NpcPoseInput { Gesture = input.Gesture, GestureWeight = input.GestureWeight, GestureSide = input.GestureSide, LookYaw = input.LookYaw, Time = t };
            pitch += GesturePitch(body);
            float roll = lean * 0.75f + 0.12f * wobble * MathF.Sin(t * 4.1f) + 0.25f * save;
            // The shoulders swing against the legs
            float twist = 0.20f * go * (loadL - loadR) * (stick ? 0.5f : 1f);
            SetTorso(NpcMath.RollZ(NpcMath.PitchX(Up, pitch), roll), NpcMath.YawY(NpcMath.RollZ(NpcMath.PitchX(Fwd, pitch), roll), twist));

            if (input.Hands == SkateHands.Stick) HockeyArms(input, body, down);
            else FreeArms(input, body, down, wobble, spin, glide, go, loadL, loadR, save);

            SetLimb(NpcBone.ThighL, hipL, kneeL, Fwd);
            SetLimb(NpcBone.ThighR, hipR, kneeR, Fwd);
            SetLimb(NpcBone.ShinL, kneeL, footL, Fwd);
            SetLimb(NpcBone.ShinR, kneeR, footR, Fwd);
            Skate(NpcBone.FootL, footL, soleL, toesL, yawL * up, lean, glide * 0f);
            Skate(NpcBone.FootR, footR, soleR, toesR, yawR * up, lean, Math.Max(glide * 1.35f, spin * 0.6f));

            // The penguin waits where it was let go of
            Set(NpcBone.Board, new Vec3(0f, 0f, PenguinAhead + 0.40f * down), Up, NpcMath.YawY(Fwd, 0.10f * MathF.Sin(input.Stride) * go));
            SetHead(body, lean, -1.3f, 1.3f);
        }

        // Where one skate is, stride radians into its push (side -1 left, +1 right): it pushes out to the side and
        // back, comes in again just over the ice, and glides under the body. load: 0..1 the weight is on it.
        private static void Push(float stride, float go, float side, out Vec3 ankle, out float yaw, out float load)
        {
            const float turn = 2f * MathF.PI;
            float u = stride % turn;
            if (u < 0f) u += turn;
            u /= turn;

            float outward, back, lift = 0f;
            if (u < 0.36f)
            {
                // Pushing
                float k = u / 0.36f;
                k *= k * (3f - 2f * k);
                outward = k;
                back = k;
                load = 1f - k;
            }
            else if (u < 0.62f)
            {
                // Back in, a little off the ice
                float k = (u - 0.36f) / 0.26f, eased = k * k * (3f - 2f * k);
                outward = 1f - eased;
                back = 1f - eased * 1.35f;
                lift = MathF.Sin(k * MathF.PI);
                load = 0.4f * eased;
            }
            else
            {
                // Gliding on it
                float k = (u - 0.62f) / 0.38f;
                outward = 0f;
                back = -0.35f * (1f - k);
                load = Math.Min(1f, 0.4f + k);
            }
            ankle = new Vec3(side * (0.085f + 0.27f * outward * go), SkateAnkleHeight + 0.08f * lift * go, 0.02f - 0.30f * back * go);
            yaw = side * (0.06f + 0.45f * outward * go);
            load *= go;
        }

        private void Skate(NpcBone bone, Vec3 ankle, Vec3 sole, Vec3 toes, float yaw, float lean, float tip)
        {
            Vec3 axis = NpcMath.Normalize(NpcMath.RollZ(NpcMath.PitchX(sole, tip), lean), Up);
            Set(bone, ankle, axis, NpcMath.Square(NpcMath.YawY(NpcMath.PitchX(toes, tip), yaw), axis, Fwd));
        }

        private void FreeArms(in SkatePoseInput input, in NpcPoseInput body, float down, float wobble, float spin, float glide, float go, float loadL, float loadR, float save)
        {
            float t = input.Time;
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Vec3 shoulder = Shoulder(side);

                // Swinging, each with the other side's leg
                float swing = side < 0f ? loadL - loadR : loadR - loadL;
                Vec3 hand = shoulder - _torsoAxis * (0.40f - 0.08f * go) + _torsoRight * (side * (0.17f + 0.05f * go)) + _torsoFront * (0.10f + 0.24f * swing);

                if (input.Hands == SkateHands.Penguin) hand = NpcMath.Lerp(hand, new Vec3(side * 0.20f, PenguinGrip, PenguinAhead - 0.05f), 1f - Math.Max(down, wobble));

                Vec3 outHand = shoulder + _torsoRight * (side * 0.50f) + Up * (0.05f + 0.14f * MathF.Sin(t * 6.3f + 1.7f * side));
                hand = NpcMath.Lerp(hand, outHand, wobble);
                hand = NpcMath.Lerp(hand, shoulder + Right * (side * 0.53f) + Up * 0.07f - Fwd * (0.05f * side), glide);

                // Arms folded in, and up over the head for the end of it
                float raise = 0.5f - 0.5f * MathF.Cos(MathF.PI * NpcMath.Clamp01(spin));
                Vec3 folded = _shoulderBase + _torsoFront * 0.21f - _torsoAxis * 0.10f - _torsoRight * (side * 0.05f);
                hand = NpcMath.Lerp(hand, folded, raise);

                float hold = NpcMath.Clamp01(side < 0f ? input.HoldLeft : input.HoldRight);
                float holdAt = input.HoldHeight > 0f ? input.HoldHeight : 0.80f;
                hand = NpcMath.Lerp(hand, new Vec3(side * 0.47f, holdAt, 0.04f), hold);

                Vec3 tip = hand - Up;
                if (input.Hands == SkateHands.Goalie)
                {
                    // The mitt up and open on the left, the stick's blade flat on the ice in front
                    float reach = Math.Max(0f, save * side);
                    hand = side < 0f
                        ? shoulder + Right * (-0.22f - 0.26f * reach) + Fwd * 0.30f - Up * (0.18f - 0.10f * reach)
                        : shoulder + Right * (0.12f + 0.22f * reach) + Fwd * 0.24f - Up * 0.34f;
                    tip = new Vec3(_pelvis.X * 1.6f - 0.06f, 0.02f, 0.62f);
                }

                // Down, propped on both hands; the big mitt lies higher
                hand = NpcMath.Lerp(hand, _pelvis + Right * (side * 0.33f) - Fwd * 0.16f + Up * (input.Hands == SkateHands.Goalie && side < 0f ? 0.05f : -0.04f), down);
                ApplyGesture(body, side, shoulder, ref hand, ref tip);
                Vec3 hint = _torsoRight * side - _torsoFront * NpcMath.Lerp(0.5f, 0.1f, glide) - _torsoAxis * 0.4f;
                SetArm(side, shoulder, hand, hint);
                if (input.Hands != SkateHands.Goalie || side < 0f) continue;

                Vec3 reached = Position[(int)NpcBone.PoleR];
                Vec3 away = NpcMath.Lerp(tip - reached, new Vec3(0.7f, -reached.Y * 0.8f, 0.5f), down);
                if (input.StickUp > 0f) away = NpcMath.Lerp(NpcMath.Normalize(away, Fwd), new Vec3(0.2f, 1f, 0.05f), NpcMath.Clamp01(input.StickUp));
                Set(NpcBone.PoleR, reached, StickAxis(reached, away, GoalieStickLength), Fwd);
                Vec3 axis = Axis[(int)NpcBone.PoleR];
                Set(NpcBone.PoleR, reached, axis, NpcMath.Square(Fwd, axis, Up));
            }
        }

        // Both hands on the stick: the left at its end, the right down the shaft, the blade where it is wanted
        private void HockeyArms(in SkatePoseInput input, in NpcPoseInput body, float down)
        {
            float swing = NpcSteering.Clamp(input.Swing, -1f, 1f), back = Math.Max(0f, -swing), through = Math.Max(0f, swing);
            float stickUp = NpcMath.Clamp01(input.StickUp) * (1f - down);

            var blade = new Vec3(BladeRight + input.BladeSide, 0.03f, BladeAhead);
            blade = NpcMath.Lerp(blade, new Vec3(0.95f, 0.72f, -0.25f), back);
            blade = NpcMath.Lerp(blade, new Vec3(-0.55f, 0.55f, 1.00f), through);
            Vec3 wanted = _pelvis + Right * NpcMath.Lerp(-0.14f, 0.12f, back) + Fwd * 0.36f + Up * NpcMath.Lerp(0.22f, 0.30f, Math.Max(back, through));

            // The stick has the length it has: the end of it is where the blade lets it be
            Vec3 axis = NpcMath.Normalize(wanted - blade, Up);
            Vec3 grip = blade + axis * StickLength;

            // Up in the air in the right hand, the left up beside it
            Vec3 leftShoulder = Shoulder(-1f), rightShoulder = Shoulder(1f);
            Vec3 high = rightShoulder + Up * 0.47f + Right * 0.12f + Fwd * 0.05f;
            var highAxis = new Vec3(0.10f * MathF.Sin(input.Time * 9f), -1f, 0.12f);
            // Sat down with it across the knees
            Vec3 low = _pelvis + new Vec3(-0.30f, 0.20f, 0.34f);
            Vec3 lowAxis = NpcMath.Normalize(new Vec3(-1f, 0.05f, -0.1f), Right * -1f);

            axis = NpcMath.Normalize(NpcMath.Lerp(axis, lowAxis, down), Up);
            grip = NpcMath.Lerp(grip, low, down);
            Vec3 upAxis = NpcMath.Normalize(highAxis, Up * -1f);
            if (stickUp > 0f)
            {
                // Over by the side, never end over end through the body
                Vec3 half = NpcMath.Normalize(new Vec3(-0.9f, 0f, 0.25f), Right * -1f);
                axis = stickUp < 0.5f ? NpcMath.Lerp(axis, half, stickUp * 2f) : NpcMath.Lerp(half, upAxis, stickUp * 2f - 1f);
                axis = NpcMath.Normalize(axis, Up);
                grip = NpcMath.Lerp(grip, high + axis * HandGap, stickUp);
            }

            Vec3 leftHand = NpcMath.Lerp(grip - axis * 0.04f, leftShoulder + Up * 0.47f - Right * 0.16f, stickUp);
            Vec3 rightHand = grip - axis * HandGap;
            Vec3 unused = leftHand;
            // A gesture is made with the left hand: the right keeps the stick
            if (input.GestureWeight > 0f && stickUp <= 0f) ApplyGesture(new NpcPoseInput { Gesture = body.Gesture, GestureWeight = body.GestureWeight, GestureSide = -1f, Time = body.Time }, -1f, leftShoulder, ref leftHand, ref unused);

            SetArm(-1f, leftShoulder, leftHand, _torsoRight * -1f - _torsoAxis * 0.5f);
            SetArm(1f, rightShoulder, rightHand, _torsoRight - _torsoAxis * 0.6f - _torsoFront * 0.2f);
            Set(NpcBone.PoleR, grip, axis, NpcMath.Square(NpcMath.Lerp(Fwd, Right * -1f, 0.75f), axis, Up));
        }

        // Tip to grip for a stick this long held at grip that points along away: its end never goes under the ice
        private static Vec3 StickAxis(Vec3 grip, Vec3 away, float length)
        {
            Vec3 d = NpcMath.Normalize(away, new Vec3(0f, -1f, 0f));
            float lowest = -(grip.Y - 0.02f) / length;
            if (d.Y < lowest && lowest > -1f)
            {
                var flat = NpcMath.Normalize(new Vec3(d.X, 0f, d.Z), Fwd);
                d = flat * MathF.Sqrt(1f - lowest * lowest) + Up * lowest;
            }
            return d * -1f;
        }
    }
}
