using System;
using Shredsquatch.Art;

namespace Shredsquatch.Npc
{
    /// <summary>A body language overlay on top of riding.</summary>
    public enum NpcGesture
    {
        None,
        FistShake,  // one arm up, fist shaking: you hit me
        Flail,      // both arms waving: the Sasquatch
        Cheer,      // both arms (and poles) up: nice trick
        Flinch,     // hands up to the face: just got hit
        Wave,       // one arm waving: hello down there
        Warm,       // both hands held out low ahead: at a fire
        Talk,       // one hand up in front, going with the words
        Throw,      // a snowball: arm back, over and through (NpcPoseInput.Throw says how far)
        Dig         // on foot: a shovel in both hands, in, up and over to one side (NpcPoseInput.Dig says how far)
    }

    /// <summary>What the rider is doing this frame, for the pose solver.</summary>
    public struct NpcPoseInput
    {
        public NpcStyle Style;

        /// <summary>Boarders: right foot forward (chest faces -X instead of +X).</summary>
        public bool Goofy;

        /// <summary>Lean into the turn, radians, positive toward +X.</summary>
        public float Lean;

        /// <summary>0 upright .. 1 deep crouch.</summary>
        public float Crouch;

        /// <summary>0..1 speed tuck: skiers fold their arms and poles in.</summary>
        public float Tuck;

        /// <summary>0..1 standing still (pulled up at the bottom).</summary>
        public float Stand;

        /// <summary>Seconds, for shakes, flails and waves.</summary>
        public float Time;

        /// <summary>0..1 pole plants: the pole reaches forward and taps the snow.</summary>
        public float PlantLeft;
        public float PlantRight;

        public NpcGesture Gesture;
        public float GestureWeight;

        /// <summary>The arm a one-armed gesture uses: -1 left, +1 right.</summary>
        public float GestureSide;

        /// <summary>The Throw gesture: 0 the ball held at the chest, ThrowBack the arm right back, ThrowOver it lets go, 1 the arm has come through (NpcPose.Throw.cs).</summary>
        public float Throw;

        /// <summary>The Dig gesture: how many shovelfuls, the whole ones counting for nothing (NpcPose.Dig.cs).</summary>
        public float Dig;

        /// <summary>A skier's poles hang from their wrists while they gesture, and do not go up with the hands (a snapshot has no room for them there).</summary>
        public bool PolesHang;

        /// <summary>Head turn from the travel direction, radians, positive toward +X.</summary>
        public float LookYaw;

        /// <summary>In a tube: how far round it is turned from its travel, radians, positive toward +X. The head still looks at LookYaw, as far as a neck goes.</summary>
        public float Spin;

        /// <summary>
        /// 0..1 down in the snow: a skier sat on the snow with the knees up and the boots flat,
        /// leaning back, hands on the knees (the business mogul once he has been mugged). 0 rides.
        /// Skiers and those on foot; the others ignore it.
        /// </summary>
        public float Down;

        /// <summary>
        /// 0..1 a skier who can hardly keep upright: arms and poles out to the sides and never still, the
        /// upper body swaying, the skis in a snowplow. Skiers only.
        /// </summary>
        public float Wobble;

        /// <summary>
        /// On foot: 0..1 walking (0 stands), and where in its walk the body is, radians: one full turn is two
        /// steps and NpcPose.WalkStride metres, so a walker adds 2 pi * metres / WalkStride and its feet do
        /// not slide.
        /// </summary>
        public float Walk;
        public float Stride;

        /// <summary>
        /// On foot: 0..1 sat on a bench whose seat is SeatHeight metres over the floor (0 means
        /// NpcPose.BenchHeight), with the floor at y = 0 and the seat right above the origin.
        /// </summary>
        public float Sit;
        public float SeatHeight;

        /// <summary>
        /// On foot: 0..1 flat on the back (someone hurt, on a rescue sled): the bed at y = 0 with the pelvis over
        /// the origin, the head toward -Z and the boots toward +Z (NpcPose.LieHead, LieFeet), face up, hands
        /// on the belly. Gestures reach up off the bed; LookYaw turns the head toward +X.
        /// </summary>
        public float Lie;
    }

    /// <summary>
    /// Procedural riding poses: legs reach the skis or the board through two-bone reaches,
    /// the body leans into turns with the upper body counter-leaning a little (angulation),
    /// skiers plant their poles, boarders ride sideways with their arms out for balance, a
    /// snowmobile's rider sits astride it with the hands on the bars, sledders sit low on theirs (Sleds), someone on foot stands,
    /// walks, sits or lies, and gestures blend over the arms. Output per bone in the rider's own space: the joint
    /// position, the bone's axis (its +Y) and its front (its +Z), square to each other.
    /// </summary>
    public sealed partial class NpcPose
    {
        /// <summary>A skier tucks from this speed, m/s, fully TuckRange faster (NpcRider eases the tuck in).</summary>
        public const float TuckFrom = 24f;
        public const float TuckRange = 6f;

        /// <summary>Sat in the snow (Down 1): the pelvis joint this high over the snow and this far back.</summary>
        public const float SitPelvisHeight = 0.13f;
        public const float SitPelvisBack = -0.10f;

        /// <summary>Sat in the snow: the ankles this far ahead and apart, the boots' soles flat on the snow.</summary>
        public const float SitFeetAhead = 0.45f;
        public const float SitFeetSpread = 0.15f;
        public const float SitAnkleHeight = NpcRig.AnkleHeight - NpcRig.DeckHeight;

        /// <summary>Sat in the snow the upper body leans back this far, radians.</summary>
        public const float SitPitch = -0.30f;

        // On foot

        /// <summary>Each foot goes this far ahead of and behind the hips in a full walk, metres...</summary>
        private const float StepHalf = 0.26f;

        /// <summary>...so two steps (Stride going once round) cover this much ground.</summary>
        public const float WalkStride = 4f * StepHalf;

        /// <summary>Standing: the pelvis joint over the floor. Walking it rides a little lower.</summary>
        public const float FootPelvisHeight = 0.87f;
        private const float WalkPelvisHeight = 0.842f;
        private const float FootSpread = 0.105f;

        /// <summary>The seat of a bench when none is given, and the pelvis joint over it.</summary>
        public const float BenchHeight = 0.45f;
        public const float BenchPelvis = 0.13f;

        /// <summary>Lying: the pelvis joint over the bed, and how far the crown and the soles are from the pelvis.</summary>
        public const float LiePelvisHeight = 0.135f;
        public const float LieHead = 0.86f;
        public const float LieFeet = 0.89f;

        /// <summary>A wobbling skier's skis stand this much further apart, tips turned in by this (radians).</summary>
        public const float PlowSpread = 0.10f;
        public const float PlowTurn = 0.16f;

        public readonly Vec3[] Position = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Axis = new Vec3[NpcRig.BoneCount];
        public readonly Vec3[] Front = new Vec3[NpcRig.BoneCount];

        private static readonly Vec3 Up = NpcMath.Up;
        private static readonly Vec3 Fwd = NpcMath.Forward;
        private static readonly Vec3 Right = NpcMath.Right;

        // The torso frame of the current solve, shared by the arm helpers
        private Vec3 _pelvis;
        private Vec3 _torsoAxis;
        private Vec3 _torsoFront;
        private Vec3 _torsoRight;
        private Vec3 _shoulderBase;

        // The way gestures raise a hand: along the spine, but up off the bed for someone lying down
        private Vec3 _raise;

        public NpcPose()
        {
            for (int i = 0; i < NpcRig.BoneCount; i++)
            {
                Axis[i] = Up;
                Front[i] = Fwd;
            }
        }

        public void Solve(in NpcPoseInput input)
        {
            switch (input.Style)
            {
                case NpcStyle.Boarder: SolveBoarder(input); break;
                case NpcStyle.Snowmobile: SolveSnowmobile(input); break;
                case NpcStyle.OnFoot: SolveOnFoot(input); break;
                case NpcStyle.Sled:
                case NpcStyle.Tube:
                case NpcStyle.Toboggan: SolveSledder(input); break;
                default: SolveSkier(input); break;
            }
        }

        private void SolveSkier(in NpcPoseInput input)
        {
            float down = NpcMath.Clamp01(input.Down);
            float stand = NpcMath.Clamp01(input.Stand);
            float lean = NpcSteering.Clamp(input.Lean, -NpcSteering.MaxLean, NpcSteering.MaxLean) * (1f - stand) * (1f - down);
            float crouch = NpcMath.Lerp(NpcMath.Clamp01(input.Crouch), 0.1f, stand);
            float tuck = NpcMath.Clamp01(input.Tuck) * (1f - stand) * (1f - down);
            float edge = lean * 0.8f;
            float wobble = NpcMath.Clamp01(input.Wobble) * (1f - down);
            float t = input.Time;

            // Skis flat on the snow under the hips, the inside ski a little ahead
            float lead = 0.06f * MathF.Abs(lean) / NpcSteering.MaxLean;
            float inside = lean >= 0f ? 1f : -1f;
            float spread = NpcRig.SkiSpread + PlowSpread * wobble;
            Vec3 ankleL = new Vec3(-spread, NpcRig.AnkleHeight, inside < 0f ? lead : -lead);
            Vec3 ankleR = new Vec3(spread, NpcRig.AnkleHeight, inside > 0f ? lead : -lead);

            // The hips swing inside the turn: the whole body tilts about the skis
            Vec3 bodyUp = NpcMath.RollZ(Up, lean);
            Vec3 bodyRight = NpcMath.RollZ(Right, lean);
            Vec3 back = Fwd * (-0.08f * crouch - 0.04f * tuck);
            float hipHeight = NpcMath.Lerp(0.83f, 0.60f, crouch) - 0.08f * tuck;

            // Hard over on its edges the outside leg would come up short of its ski: ride lower
            hipHeight = Math.Min(hipHeight, HighestHips(bodyUp, back - bodyRight * NpcRig.HipHalfWidth, ankleL));
            hipHeight = Math.Min(hipHeight, HighestHips(bodyUp, back + bodyRight * NpcRig.HipHalfWidth, ankleR));
            _pelvis = bodyUp * hipHeight + back;

            // Down in the snow: sat back on the snow, boots flat ahead, knees up
            if (down > 0f)
            {
                _pelvis = NpcMath.Lerp(_pelvis, new Vec3(0f, SitPelvisHeight, SitPelvisBack), down);
                ankleL = NpcMath.Lerp(ankleL, new Vec3(-SitFeetSpread, SitAnkleHeight, SitFeetAhead), down);
                ankleR = NpcMath.Lerp(ankleR, new Vec3(SitFeetSpread, SitAnkleHeight, SitFeetAhead), down);
            }

            Vec3 hipL = _pelvis - bodyRight * NpcRig.HipHalfWidth;
            Vec3 hipR = _pelvis + bodyRight * NpcRig.HipHalfWidth;
            Vec3 kneeHint = NpcMath.Normalize(NpcMath.Lerp(Fwd + bodyRight * (lean * 0.5f) + Up * 0.1f, Up + Fwd * 0.3f, down), Fwd);
            NpcMath.TwoBone(hipL, ankleL, NpcRig.ThighLength, NpcRig.ShinLength, kneeHint, out Vec3 kneeL, out Vec3 footL);
            NpcMath.TwoBone(hipR, ankleR, NpcRig.ThighLength, NpcRig.ShinLength, kneeHint, out Vec3 kneeR, out Vec3 footR);

            // The upper body leans less than the legs and pitches forward as the rider crouches
            float pitch = NpcMath.Lerp(NpcMath.Lerp(0.2f, 0.62f, crouch) + 0.35f * tuck, SitPitch, down) + GesturePitch(input);
            float roll = lean * 0.5f;
            if (wobble > 0f)
            {
                pitch += 0.09f * wobble * MathF.Sin(t * 2.3f);
                roll += 0.13f * wobble * MathF.Sin(t * 3.1f);
            }
            Vec3 axis = NpcMath.RollZ(NpcMath.PitchX(Up, pitch), roll);
            Vec3 front = NpcMath.RollZ(NpcMath.PitchX(Fwd, pitch), roll);
            SetTorso(axis, front);

            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                float plant = side < 0f ? NpcMath.Clamp01(input.PlantLeft) : NpcMath.Clamp01(input.PlantRight);
                Vec3 shoulder = Shoulder(side);

                // Riding: hands forward and wide at the waist, poles trailing
                Vec3 hand = _shoulderBase + _torsoRight * (side * 0.30f) + _torsoFront * 0.30f - _torsoAxis * 0.30f;
                hand += Up * (-side * lean * 0.12f);
                Vec3 tip = new Vec3(hand.X + side * 0.10f, 0.02f, hand.Z - 0.75f);

                // Tuck: hands together in front, poles tucked back under the arms
                Vec3 tuckHand = _shoulderBase + _torsoRight * (side * 0.12f) + _torsoFront * 0.42f - _torsoAxis * 0.16f;
                hand = NpcMath.Lerp(hand, tuckHand, tuck);
                tip = NpcMath.Lerp(tip, hand + new Vec3(side * 0.08f, 0.12f, -1.0f), tuck);

                // Pole plant: reach forward and up, and tap the snow ahead of the hand, on its side
                hand += _torsoFront * (0.14f * plant) + Up * (0.08f * plant);
                tip = NpcMath.Lerp(tip, new Vec3(hand.X + side * 0.12f, 0f, hand.Z + 0.45f), plant);

                // Standing: hands by the hips, poles planted beside the boots
                Vec3 standHand = _pelvis + _torsoRight * (side * 0.27f) + _torsoFront * 0.12f + Up * 0.05f;
                hand = NpcMath.Lerp(hand, standHand, stand);
                tip = NpcMath.Lerp(tip, new Vec3(side * 0.42f, 0f, 0.05f), stand);

                // Hardly upright: arms out to the sides and never still, poles sticking out behind them
                if (wobble > 0f)
                {
                    Vec3 outHand = shoulder + _torsoRight * (side * 0.44f) + _torsoFront * (0.10f + 0.07f * MathF.Cos(t * 4.3f + side))
                        + Up * (0.04f + 0.13f * MathF.Sin(t * 5.1f + 1.4f * side));
                    hand = NpcMath.Lerp(hand, outHand, wobble);
                    tip = NpcMath.Lerp(tip, outHand + new Vec3(side * 0.28f, -0.35f, -0.90f), wobble);
                }

                // Sat in the snow: hands on the knees, poles lying out to the sides
                Vec3 sitHand = _pelvis + Right * (side * 0.24f) + Fwd * 0.30f + Up * 0.24f;
                hand = NpcMath.Lerp(hand, sitHand, down);
                tip = NpcMath.Lerp(tip, new Vec3(side * 0.75f, 0f, sitHand.Z + 0.75f), down);

                Vec3 lowTip = tip;
                ApplyGesture(input, side, shoulder, ref hand, ref tip);

                Vec3 elbowHint = _torsoRight * side - _torsoFront * 0.35f - _torsoAxis * 0.5f;
                NpcMath.TwoBone(shoulder, hand, NpcRig.UpperArmLength, NpcRig.ForearmLength, elbowHint,
                    out Vec3 elbow, out Vec3 reached);

                bool left = side < 0f;
                SetLimb(left ? NpcBone.UpperArmL : NpcBone.UpperArmR, shoulder, elbow, _torsoFront);
                SetLimb(left ? NpcBone.ForearmL : NpcBone.ForearmR, elbow, reached, _torsoFront);

                if (input.PolesHang)
                {
                    Vec3 hanging = reached + new Vec3(side * 0.22f, -1f, -0.12f);
                    tip = NpcMath.Lerp(lowTip, hanging, NpcMath.Clamp01(input.GestureWeight));
                }
                Vec3 poleAxis = PoleAxis(reached, tip);
                Set(left ? NpcBone.PoleL : NpcBone.PoleR, reached, poleAxis, NpcMath.Square(_torsoFront, poleAxis, Fwd));
            }

            SetLimb(NpcBone.ThighL, hipL, kneeL, Fwd);
            SetLimb(NpcBone.ThighR, hipR, kneeR, Fwd);
            SetLimb(NpcBone.ShinL, kneeL, footL, Fwd);
            SetLimb(NpcBone.ShinR, kneeR, footR, Fwd);

            Vec3 skiUp = NpcMath.RollZ(Up, edge * (1f - down));
            Set(NpcBone.FootL, footL, skiUp, NpcMath.Square(NpcMath.YawY(Fwd, PlowTurn * wobble), skiUp, Fwd));
            Set(NpcBone.FootR, footR, skiUp, NpcMath.Square(NpcMath.YawY(Fwd, -PlowTurn * wobble), skiUp, Fwd));
            Set(NpcBone.Board, new Vec3(0f, 0f, 0f), Up, Fwd);

            SetHead(input, lean, -1.3f, 1.3f);
        }

        private void SolveBoarder(in NpcPoseInput input)
        {
            float stand = NpcMath.Clamp01(input.Stand);
            float lean = NpcSteering.Clamp(input.Lean, -NpcSteering.MaxLean, NpcSteering.MaxLean) * (1f - stand);
            float crouch = NpcMath.Lerp(NpcMath.Clamp01(input.Crouch), 0.12f, stand);
            float edge = lean * 0.75f;

            // Regular riders lead with the left foot (toward +Z) and face +X; goofy the other way
            float chestSign = input.Goofy ? -1f : 1f;
            Vec3 chest = new Vec3(chestSign, 0f, 0f);
            Vec3 boardUp = NpcMath.RollZ(Up, edge);

            Vec3 ankleNose = NpcMath.RollZ(new Vec3(0f, NpcRig.AnkleHeight, NpcRig.StanceHalf), edge);
            Vec3 ankleTail = NpcMath.RollZ(new Vec3(0f, NpcRig.AnkleHeight, -NpcRig.StanceHalf), edge);

            float hipHeight = NpcMath.Lerp(0.80f, 0.58f, crouch);
            _pelvis = NpcMath.RollZ(Up, lean) * hipHeight + chest * (-0.05f * crouch);
            Vec3 hipNose = _pelvis + Fwd * 0.11f;
            Vec3 hipTail = _pelvis - Fwd * 0.11f;

            // Knees bend toward the toes, both turned a touch toward the nose
            Vec3 noseKneeHint = NpcMath.Normalize(chest + Up * 0.1f + Fwd * 0.2f, chest);
            Vec3 tailKneeHint = NpcMath.Normalize(chest + Up * 0.1f + Fwd * 0.35f, chest);
            NpcMath.TwoBone(hipNose, ankleNose, NpcRig.ThighLength, NpcRig.ShinLength, noseKneeHint, out Vec3 kneeNose, out Vec3 footNose);
            NpcMath.TwoBone(hipTail, ankleTail, NpcRig.ThighLength, NpcRig.ShinLength, tailKneeHint, out Vec3 kneeTail, out Vec3 footTail);

            // Shoulders turned open toward the nose, pitched over the toes, leaning with the turn
            Vec3 open = NpcMath.Normalize(chest + Fwd * 0.55f, chest);
            float pitch = NpcMath.Lerp(0.12f, 0.45f, crouch) + GesturePitch(input);
            Vec3 axis = NpcMath.Normalize(Up * MathF.Cos(pitch) + open * MathF.Sin(pitch), Up);
            axis = NpcMath.RollZ(axis, lean * 0.45f);
            SetTorso(axis, NpcMath.Square(open, axis, chest));

            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Vec3 shoulder = Shoulder(side);

                // Which end of the board this arm is on: the arm toward the nose reaches over it
                bool noseArm = Vec3.Dot(shoulder - _shoulderBase, Fwd) > 0f;
                float along = noseArm ? 1f : -1f;
                Vec3 hand = noseArm
                    ? shoulder + Fwd * 0.30f - Up * 0.24f + chest * 0.10f
                    : shoulder - Fwd * 0.26f - Up * 0.28f + chest * 0.08f;
                hand += Up * (lean * chestSign * 0.15f * along) - Up * (0.05f * crouch);

                Vec3 standHand = shoulder - _torsoAxis * 0.5f + _torsoFront * 0.06f + _torsoRight * (side * 0.05f);
                hand = NpcMath.Lerp(hand, standHand, stand);

                Vec3 tip = hand - Up;
                ApplyGesture(input, side, shoulder, ref hand, ref tip);

                Vec3 elbowHint = Fwd * (0.5f * along) - Up * 0.6f - chest * 0.3f + _torsoRight * (side * 0.4f);
                NpcMath.TwoBone(shoulder, hand, NpcRig.UpperArmLength, NpcRig.ForearmLength, elbowHint,
                    out Vec3 elbow, out Vec3 reached);

                bool left = side < 0f;
                SetLimb(left ? NpcBone.UpperArmL : NpcBone.UpperArmR, shoulder, elbow, _torsoFront);
                SetLimb(left ? NpcBone.ForearmL : NpcBone.ForearmR, elbow, reached, _torsoFront);

                // Boarders carry no poles; keep the bones tidy at the hands
                Set(left ? NpcBone.PoleL : NpcBone.PoleR, reached, Up, Fwd);
            }

            bool leftLeads = !input.Goofy;
            SetLimb(NpcBone.ThighL, leftLeads ? hipNose : hipTail, leftLeads ? kneeNose : kneeTail, chest);
            SetLimb(NpcBone.ThighR, leftLeads ? hipTail : hipNose, leftLeads ? kneeTail : kneeNose, chest);
            SetLimb(NpcBone.ShinL, leftLeads ? kneeNose : kneeTail, leftLeads ? footNose : footTail, chest);
            SetLimb(NpcBone.ShinR, leftLeads ? kneeTail : kneeNose, leftLeads ? footTail : footNose, chest);

            Vec3 toes = NpcMath.Square(chest, boardUp, chest);
            Set(NpcBone.FootL, leftLeads ? footNose : footTail, boardUp, toes);
            Set(NpcBone.FootR, leftLeads ? footTail : footNose, boardUp, toes);
            Set(NpcBone.Board, new Vec3(0f, 0f, 0f), boardUp, NpcMath.Square(Fwd, boardUp, Fwd));

            // A boarder looks down the hill over the leading shoulder, never back over the other
            float minYaw = input.Goofy ? -1.5f : -0.3f;
            float maxYaw = input.Goofy ? 0.3f : 1.5f;
            SetHead(input, lean, minYaw, maxYaw);
        }

        // Astride the machine: it tips a little into the turn and the rider a lot, boots on the running
        // boards, a hand on each grip unless a gesture takes it off
        private void SolveSnowmobile(in NpcPoseInput input)
        {
            float stand = NpcMath.Clamp01(input.Stand);
            float lean = NpcSteering.Clamp(input.Lean, -NpcSteering.MaxLean, NpcSteering.MaxLean) * (1f - stand);
            float crouch = NpcMath.Clamp01(input.Crouch);
            float tip = lean * 0.10f;

            Vec3 up = NpcMath.RollZ(Up, tip);
            Vec3 right = NpcMath.RollZ(Right, tip);
            Set(NpcBone.Board, new Vec3(0f, 0f, 0f), up, Fwd);

            // A nudge toward the inside of the turn; the engine shakes everyone a little
            float shake = 0.004f * MathF.Sin(input.Time * 47f);
            _pelvis = up * (NpcRig.SledSeatHeight + BenchPelvis + shake) + right * (0.07f * lean) + Fwd * NpcRig.SledSeatZ;
            Vec3 hipL = _pelvis - right * NpcRig.HipHalfWidth;
            Vec3 hipR = _pelvis + right * NpcRig.HipHalfWidth;
            Vec3 ankleL = up * (NpcRig.SledBoardHeight + SitAnkleHeight) - right * NpcRig.SledBoardX + Fwd * NpcRig.SledBoardZ;
            Vec3 ankleR = up * (NpcRig.SledBoardHeight + SitAnkleHeight) + right * NpcRig.SledBoardX + Fwd * NpcRig.SledBoardZ;
            NpcMath.TwoBone(hipL, ankleL, NpcRig.ThighLength, NpcRig.ShinLength, Fwd - right * 0.55f + Up * 0.3f, out Vec3 kneeL, out Vec3 footL);
            NpcMath.TwoBone(hipR, ankleR, NpcRig.ThighLength, NpcRig.ShinLength, Fwd + right * 0.55f + Up * 0.3f, out Vec3 kneeR, out Vec3 footR);

            float pitch = NpcMath.Lerp(0.14f, 0.34f, crouch) * (1f - 0.5f * stand) + GesturePitch(input);
            SetTorso(NpcMath.RollZ(NpcMath.PitchX(Up, pitch), tip + lean * 0.45f), NpcMath.RollZ(NpcMath.PitchX(Fwd, pitch), tip + lean * 0.45f));

            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Vec3 shoulder = Shoulder(side);
                Vec3 hand = up * NpcRig.SledGripY + right * (side * NpcRig.SledGripX) + Fwd * NpcRig.SledGripZ;
                Vec3 unused = hand;
                ApplyGesture(input, side, shoulder, ref hand, ref unused);
                SetArm(side, shoulder, hand, _torsoRight * side - _torsoFront * 0.2f - _torsoAxis * 0.7f);
            }

            SetLimb(NpcBone.ThighL, hipL, kneeL, Fwd);
            SetLimb(NpcBone.ThighR, hipR, kneeR, Fwd);
            SetLimb(NpcBone.ShinL, kneeL, footL, Fwd);
            SetLimb(NpcBone.ShinR, kneeR, footR, Fwd);
            Set(NpcBone.FootL, footL, up, Fwd);
            Set(NpcBone.FootR, footR, up, Fwd);

            // The flag bends back in the wind of going and whips about; the beacon turns twice a second
            float wind = 1f - stand;
            Vec3 flagUp = NpcMath.RollZ(NpcMath.PitchX(up, -0.22f * wind - 0.05f * MathF.Sin(input.Time * 6.1f)), 0.06f * MathF.Sin(input.Time * 7.7f));
            Vec3 flagFoot = up * NpcRig.SledMastY + right * NpcRig.SledFlagX + Fwd * NpcRig.SledMastZ;
            Set(NpcBone.PoleL, flagFoot, flagUp, NpcMath.Square(NpcMath.YawY(Fwd, 0.35f * MathF.Sin(input.Time * 8.3f)), flagUp, Fwd));
            Vec3 beaconFoot = up * NpcRig.SledMastY + right * NpcRig.SledBeaconX + Fwd * NpcRig.SledMastZ;
            float turn = input.Time * 4f * MathF.PI % (2f * MathF.PI);
            Set(NpcBone.PoleR, beaconFoot, up, NpcMath.Square(NpcMath.YawY(Fwd, turn), up, Fwd));

            SetHead(input, lean, -1.3f, 1.3f);
        }

        // In boots: standing or walking, sat on a bench, sat in the snow or flat on the back; each blends
        // over the one before
        private void SolveOnFoot(in NpcPoseInput input)
        {
            float lie = NpcMath.Clamp01(input.Lie);
            float down = NpcMath.Clamp01(input.Down);
            float sit = NpcMath.Clamp01(input.Sit);
            float walk = NpcMath.Clamp01(input.Walk) * (1f - sit) * (1f - down) * (1f - lie);
            float seat = (input.SeatHeight > 0f ? input.SeatHeight : BenchHeight) + BenchPelvis;

            // The walk: each foot on the floor half the time, going back under the body, then swung forward
            FootStep(input.Stride, walk, out float zL, out float liftL, out float tipL);
            FootStep(input.Stride + MathF.PI, walk, out float zR, out float liftR, out float tipR);
            Vec3 ankleL = new Vec3(-FootSpread, SitAnkleHeight + liftL, zL);
            Vec3 ankleR = new Vec3(FootSpread, SitAnkleHeight + liftR, zR);

            // Highest over the standing foot, lowest with the feet apart
            float bob = 0.5f - 0.5f * MathF.Cos(2f * input.Stride);
            float height = NpcMath.Lerp(FootPelvisHeight, WalkPelvisHeight + 0.02f * bob, walk) - 0.22f * NpcMath.Clamp01(input.Crouch);
            _pelvis = new Vec3(-0.012f * walk * MathF.Sin(input.Stride), height, 0f);
            Vec3 kneeHint = Fwd + Up * 0.1f;
            float pitch = 0.03f + 0.05f * walk + 0.35f * NpcMath.Clamp01(input.Crouch);

            // On the bench: the seat over the origin, the boots flat on the floor ahead
            _pelvis = NpcMath.Lerp(_pelvis, new Vec3(0f, seat, 0f), sit);
            ankleL = NpcMath.Lerp(ankleL, new Vec3(-0.12f, SitAnkleHeight, 0.44f), sit);
            ankleR = NpcMath.Lerp(ankleR, new Vec3(0.12f, SitAnkleHeight, 0.44f), sit);
            kneeHint = NpcMath.Lerp(kneeHint, Up + Fwd * 0.6f, sit);
            pitch = NpcMath.Lerp(pitch, 0.02f, sit);

            // Sat in the snow, as the mugged mogul
            _pelvis = NpcMath.Lerp(_pelvis, new Vec3(0f, SitPelvisHeight, SitPelvisBack), down);
            ankleL = NpcMath.Lerp(ankleL, new Vec3(-SitFeetSpread, SitAnkleHeight, SitFeetAhead), down);
            ankleR = NpcMath.Lerp(ankleR, new Vec3(SitFeetSpread, SitAnkleHeight, SitFeetAhead), down);
            kneeHint = NpcMath.Lerp(kneeHint, Up + Fwd * 0.3f, down);
            pitch = NpcMath.Lerp(pitch, SitPitch, down);
            tipL *= 1f - Math.Max(sit, down);
            tipR *= 1f - Math.Max(sit, down);

            // On the back: heels on the bed, one knee a little up
            _pelvis = NpcMath.Lerp(_pelvis, new Vec3(0f, LiePelvisHeight, 0f), lie);
            ankleL = NpcMath.Lerp(ankleL, new Vec3(-0.12f, 0.115f, 0.785f), lie);
            ankleR = NpcMath.Lerp(ankleR, new Vec3(0.14f, 0.115f, 0.70f), lie);
            kneeHint = NpcMath.Lerp(kneeHint, Up, lie);
            pitch = NpcMath.Lerp(pitch + GesturePitch(input) * (1f - 0.5f * Math.Max(sit, down)), -0.5f * MathF.PI, lie);

            Vec3 hipL = _pelvis - Right * NpcRig.HipHalfWidth;
            Vec3 hipR = _pelvis + Right * NpcRig.HipHalfWidth;
            NpcMath.TwoBone(hipL, ankleL, NpcRig.ThighLength, NpcRig.ShinLength, kneeHint, out Vec3 kneeL, out Vec3 footL);
            NpcMath.TwoBone(hipR, ankleR, NpcRig.ThighLength, NpcRig.ShinLength, kneeHint, out Vec3 kneeR, out Vec3 footR);

            // The shoulders turn against the hips as the legs swing
            float twist = -0.35f * (zR - zL) / (2f * StepHalf) * 0.4f + ThrowTwist(input) + DigTwist(input);
            SetTorso(NpcMath.PitchX(Up, pitch), NpcMath.YawY(NpcMath.PitchX(Fwd, pitch), twist * (1f - lie)));
            _raise = NpcMath.Normalize(NpcMath.Lerp(_torsoAxis, _torsoFront + _torsoAxis * 0.25f, lie), Up);

            for (int s = -1; s <= 1; s += 2)
            {
                float side = s;
                Vec3 shoulder = Shoulder(side);

                // Arms hang, swinging with the other side's leg
                float swing = (side < 0f ? zR : zL) / StepHalf;
                Vec3 hand = shoulder - _torsoAxis * (0.52f - 0.05f * MathF.Abs(swing)) + _torsoRight * (side * 0.09f)
                    + _torsoFront * (0.05f + 0.20f * swing);

                hand = NpcMath.Lerp(hand, _pelvis + Right * (side * 0.13f) + Fwd * 0.27f + Up * 0.16f, sit);
                hand = NpcMath.Lerp(hand, _pelvis + Right * (side * 0.24f) + Fwd * 0.30f + Up * 0.24f, down);
                hand = NpcMath.Lerp(hand, _pelvis + Right * (side * 0.09f) + Fwd * -0.13f + Up * 0.19f, lie);

                Vec3 unused = hand;
                ApplyGesture(input, side, shoulder, ref hand, ref unused);
                Vec3 elbowHint = _torsoRight * (side * NpcMath.Lerp(0.5f, 1f, Math.Max(lie, down))) - _torsoFront * (1f - lie) - _torsoAxis * (0.3f * lie);
                SetArm(side, shoulder, hand, elbowHint);
            }

            Vec3 limbFront = NpcMath.Lerp(Fwd, Up, lie);
            SetLimb(NpcBone.ThighL, hipL, kneeL, limbFront);
            SetLimb(NpcBone.ThighR, hipR, kneeR, limbFront);
            SetLimb(NpcBone.ShinL, kneeL, footL, limbFront);
            SetLimb(NpcBone.ShinR, kneeR, footR, limbFront);
            SetBoot(NpcBone.FootL, footL, tipL, -1f, lie);
            SetBoot(NpcBone.FootR, footR, tipR, 1f, lie);
            Set(NpcBone.Board, new Vec3(0f, 0f, 0f), Up, Fwd);

            if (lie < 1f) SetHead(input, 0f, -1.4f, 1.4f);
            if (lie > 0f) SetLyingHead(input, lie);
        }

        // Where one foot is, stride radians into its walk: z from the hips, off the floor, and heel up (radians)
        private static void FootStep(float stride, float walk, out float z, out float lift, out float tip)
        {
            const float turn = 2f * MathF.PI;
            float u = stride % turn;
            if (u < 0f) u += turn;
            u /= MathF.PI;

            lift = tip = 0f;
            if (u < 1f)
            {
                z = StepHalf * (1f - 2f * u) * walk;
                return;
            }

            u -= 1f;
            z = StepHalf * (2f * u * u * (3f - 2f * u) - 1f) * walk;
            float arc = MathF.Sin(u * MathF.PI) * walk;
            lift = 0.11f * arc;
            tip = 0.45f * arc * (1f - u);
        }

        // A boot flat on the floor (tip: heel up), or heel down with the toes up and a little out on someone lying
        private void SetBoot(NpcBone bone, Vec3 ankle, float tip, float side, float lie)
        {
            Vec3 up = NpcMath.Lerp(NpcMath.PitchX(Up, tip), Fwd * -1f, lie);
            Vec3 toe = NpcMath.Lerp(NpcMath.PitchX(Fwd, tip), Up + Right * (side * 0.3f), lie);
            up = NpcMath.Normalize(up, Up);
            Set(bone, ankle, up, NpcMath.Square(toe, up, Fwd));
        }

        // Face up, the back of the head on the bed; LookYaw rolls it to one side
        private void SetLyingHead(in NpcPoseInput input, float lie)
        {
            int head = (int)NpcBone.Head;
            Vec3 neck = _pelvis + _torsoAxis * NpcRig.SpineLength;
            float yaw = NpcSteering.Clamp(input.LookYaw, -1.2f, 1.2f);
            Vec3 up = NpcMath.Normalize(Fwd * -1f + Up * 0.2f, Fwd * -1f);
            Vec3 look = Up * MathF.Cos(yaw) + Right * MathF.Sin(yaw);
            if (lie < 1f)
            {
                up = NpcMath.Normalize(NpcMath.Lerp(Axis[head], up, lie), Up);
                look = NpcMath.Lerp(Front[head], look, lie);
            }
            Set(NpcBone.Head, neck, up, NpcMath.Square(look, up, _torsoFront));
        }

        // One arm from its shoulder to a hand, and the empty pole bone at the hand
        private void SetArm(float side, Vec3 shoulder, Vec3 hand, Vec3 elbowHint)
        {
            NpcMath.TwoBone(shoulder, hand, NpcRig.UpperArmLength, NpcRig.ForearmLength, elbowHint, out Vec3 elbow, out Vec3 reached);
            bool left = side < 0f;
            SetLimb(left ? NpcBone.UpperArmL : NpcBone.UpperArmR, shoulder, elbow, _torsoFront);
            SetLimb(left ? NpcBone.ForearmL : NpcBone.ForearmR, elbow, reached, _torsoFront);
            Set(left ? NpcBone.PoleL : NpcBone.PoleR, reached, Up, Fwd);
        }

        private void SetTorso(Vec3 axis, Vec3 front)
        {
            _torsoAxis = NpcMath.Normalize(axis, Up);
            _torsoFront = NpcMath.Square(front, _torsoAxis, Fwd);
            _torsoRight = Vec3.Cross(_torsoAxis, _torsoFront);
            _raise = _torsoAxis;
            _shoulderBase = _pelvis + _torsoAxis * NpcRig.ShoulderUp;
            Set(NpcBone.Torso, _pelvis, _torsoAxis, _torsoFront);
        }

        private Vec3 Shoulder(float side)
        {
            return _shoulderBase + _torsoRight * (side * NpcRig.ShoulderHalfWidth);
        }

        private void SetHead(in NpcPoseInput input, float lean, float minYaw, float maxYaw)
        {
            Vec3 neck = _pelvis + _torsoAxis * NpcRig.SpineLength;
            Vec3 headUp = NpcMath.Normalize(NpcMath.Lerp(_torsoAxis, NpcMath.RollZ(Up, lean * 0.3f), 0.6f), Up);
            float yaw = NpcSteering.Clamp(input.LookYaw, minYaw, maxYaw);
            Vec3 look = NpcMath.YawY(Fwd, yaw);
            Set(NpcBone.Head, neck, headUp, NpcMath.Square(look, headUp, _torsoFront));
        }

        // Gestures lean the upper body: back from a hit, upright to cheer or flail
        private static float GesturePitch(in NpcPoseInput input)
        {
            float weight = NpcMath.Clamp01(input.GestureWeight);
            switch (input.Gesture)
            {
                case NpcGesture.Flinch: return -0.35f * weight;
                case NpcGesture.Cheer: return -0.15f * weight;
                case NpcGesture.Flail: return -0.1f * weight;
                case NpcGesture.Throw: return ThrowPitch(input) * weight;
                case NpcGesture.Dig: return DigPitch(input) * weight;
                default: return 0f;
            }
        }

        /// <summary>Blend a gesture over one arm's hand (and its pole's tip).</summary>
        private void ApplyGesture(in NpcPoseInput input, float side, Vec3 shoulder, ref Vec3 hand, ref Vec3 tip)
        {
            float weight = NpcMath.Clamp01(input.GestureWeight);
            if (weight <= 0f || input.Gesture == NpcGesture.None) return;

            float t = input.Time;
            bool oneArm = input.Gesture == NpcGesture.FistShake || input.Gesture == NpcGesture.Wave || input.Gesture == NpcGesture.Talk;
            if (oneArm && side * input.GestureSide <= 0f) return;

            Vec3 targetHand;
            Vec3 targetTip;
            switch (input.Gesture)
            {
                case NpcGesture.FistShake:
                    targetHand = shoulder + _raise * (0.36f + 0.05f * MathF.Sin(t * 22f))
                        + _torsoFront * 0.12f + _torsoRight * (side * 0.06f);
                    targetTip = targetHand + Up * 0.55f - Fwd * 0.85f;
                    break;
                case NpcGesture.Flail:
                    targetHand = shoulder + _raise * (0.38f + 0.08f * MathF.Sin(t * 14f + side))
                        + _torsoRight * (side * (0.22f + 0.08f * MathF.Sin(t * 11f + 2f * side)))
                        + _torsoFront * (0.1f * MathF.Cos(t * 13f + side));
                    targetTip = targetHand + Up * 0.7f + _torsoRight * (side * 0.5f);
                    break;
                case NpcGesture.Cheer:
                    targetHand = shoulder + _raise * 0.5f + _torsoRight * (side * 0.2f) + _torsoFront * 0.06f;
                    targetTip = targetHand + Up * 1.0f + _torsoRight * (side * 0.35f);
                    break;
                case NpcGesture.Flinch:
                    targetHand = shoulder + _raise * 0.18f + _torsoFront * 0.28f - _torsoRight * (side * 0.04f);
                    targetTip = targetHand + _torsoFront * 0.9f + Up * 0.2f;
                    break;
                case NpcGesture.Warm:
                    targetHand = shoulder - _raise * (0.16f + 0.02f * MathF.Sin(t * 5f + side)) + _torsoFront * 0.40f
                        - _torsoRight * (side * (0.05f + 0.02f * MathF.Sin(t * 4f)));
                    targetTip = targetHand + _torsoFront * 0.9f;
                    break;
                case NpcGesture.Talk:
                    targetHand = shoulder - _raise * (0.15f + 0.05f * MathF.Sin(t * 6.3f)) + _torsoFront * 0.29f
                        + _torsoRight * (side * (0.09f + 0.06f * MathF.Sin(t * 4.1f)));
                    targetTip = targetHand + _torsoFront * 0.9f + Up * 0.3f;
                    break;
                case NpcGesture.Throw:
                    targetHand = ThrowHand(input, side, shoulder);
                    targetTip = targetHand + Up * 0.9f;
                    break;
                case NpcGesture.Dig:
                    targetHand = DigHand(input, side);
                    targetTip = targetHand + Up * 0.9f;
                    break;
                default:
                    targetHand = shoulder + _raise * 0.46f
                        + _torsoRight * (side * (0.16f + 0.09f * MathF.Sin(t * 9f))) + _torsoFront * 0.05f;
                    targetTip = targetHand + Up * 0.9f + _torsoRight * (side * 0.3f);
                    break;
            }

            hand = NpcMath.Lerp(hand, targetHand, weight);
            tip = NpcMath.Lerp(tip, targetTip, weight);
        }

        /// <summary>
        /// The highest a hip (at height along bodyUp, plus offset) may ride with its leg still
        /// reaching the ankle: the larger root of |bodyUp * h + offset - ankle| = leg length.
        /// </summary>
        private static float HighestHips(Vec3 bodyUp, Vec3 offset, Vec3 ankle)
        {
            float reach = NpcRig.ThighLength + NpcRig.ShinLength - 0.01f;
            Vec3 c = offset - ankle;
            float b = Vec3.Dot(bodyUp, c);
            float disc = b * b - Vec3.Dot(c, c) + reach * reach;
            return disc > 0f ? -b + MathF.Sqrt(disc) : 0f;
        }

        /// <summary>
        /// A pole's axis (tip to grip) aimed from the grip at tipTarget. The pole is rigid, so
        /// when the target is nearer than its length the tip would go through the snow: then it
        /// keeps its heading over the snow and tilts until the tip just touches the surface.
        /// </summary>
        private static Vec3 PoleAxis(Vec3 grip, Vec3 tipTarget)
        {
            Vec3 down = NpcMath.Normalize(tipTarget - grip, new Vec3(0f, -1f, 0f));
            float length = NpcRig.PoleLength;
            if (grip.Y > 0f && grip.Y < length && grip.Y + down.Y * length < 0f)
            {
                float dy = -grip.Y / length;
                var flat = new Vec3(down.X, 0f, down.Z);
                float flatLength = flat.Length;
                Vec3 heading = flatLength > 1e-4f ? flat * (1f / flatLength) : Fwd * -1f;
                down = heading * MathF.Sqrt(1f - dy * dy) + Up * dy;
            }
            return down * -1f;
        }

        private void SetLimb(NpcBone bone, Vec3 from, Vec3 to, Vec3 frontHint)
        {
            Vec3 axis = NpcMath.Normalize(to - from, new Vec3(0f, -1f, 0f));
            Set(bone, from, axis, NpcMath.Square(frontHint, axis, Up));
        }

        private void Set(NpcBone bone, Vec3 position, Vec3 axis, Vec3 front)
        {
            int i = (int)bone;
            Position[i] = position;
            Axis[i] = axis;
            Front[i] = front;
        }
    }
}
