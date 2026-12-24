using UnityEngine;
using Shredsquatch.Procedural;

namespace Shredsquatch.Sasquatch
{
    /// <summary>What a Sasquatch on a board does with its arms and body on top of the riding.</summary>
    public enum SasquatchBoardAct
    {
        None,
        Wave,       // one arm up, to and fro, at whatever it looks at
        Howl,       // both arms up, head back: joy, not anger
        FistPump,
        Throw,      // a snowball, overarm
        Laugh,      // doubled up, a hand on its belly
        Wiggle,     // hips one way, arms the other
        Beckon      // come on, come on
    }

    public enum SasquatchBoardGrab
    {
        None,
        Mute,       // the lead hand on the toe edge
        Tail,       // the rear hand on the tail, the front leg poked out
        Method      // the lead hand on the heel edge, the board pulled up behind
    }

    /// <summary>A fall, all of it on the board: over and over, sitting in the snow, and up again.</summary>
    public enum SasquatchBoardFall
    {
        None,
        Tumble,
        Sit,
        GetUp
    }

    /// <summary>What it is doing this frame. Points and directions are in model space (see SasquatchPose).</summary>
    public struct SasquatchBoardInput
    {
        public bool Grounded;
        public float SpeedMs;
        public float Lean;              // degrees, + = carving right
        public float Crouch;            // 0..1, winding up for a hop
        public bool Tucking;
        public bool Braking;
        public SasquatchBoardGrab Grab;
        public SasquatchBoardAct Act;
        public float ActTime;           // seconds since it began
        public Vector3 Look;            // zero: down the hill
        public Vector3 Reach;           // a point for one of its hands (a high five)...
        public float ReachWeight;       // ...0..1...
        public bool ReachRight;         // ...and which hand
        public float Wobble;            // 0..1: about to go
        public SasquatchBoardFall Fall;
        public float FallProgress;      // 0..1 through the fall's phase
        public float BehindEyes;        // 0..1: seen from its own eyes, its hands are held out where they show
    }

    /// <summary>
    /// The Sasquatch on a snowboard: side-on, left foot forward, on a board nearly as long as itself.
    /// Deep knees, its long arms out like wings, laid over into its turns with a hand in the snow, and
    /// everything it feels shown with the whole body. Eased channels turned into joints, with no scene
    /// access, so it can be unit tested; SasquatchAnimator.Hold applies the result.
    /// </summary>
    public sealed class SasquatchBoardPose
    {
        // Its board, in metres (SasquatchFilmArt.Board is made to these)
        public const float BoardHalfLength = 1.4f;
        public const float BoardHalfWidth = 0.3f;
        public const float BoardHalfThickness = 0.035f;

        public const float StanceHalfLength = 0.52f;
        private const float AnkleOverBoard = 0.13f;         // the foot is a box: its sole is this far under the ankle
        private const float Heelward = 0.1f;                // each ankle from the board's middle line, so that the foot is over the middle
        private const float Duck = 14f;                     // degrees each foot is turned out towards its end
        private const float LongestLeg = 1.42f;             // of 1.47, or a knee snaps straight

        private static readonly Vector3 EyesFromHead = new Vector3(0f, 0.06f, 0.38f);
        private const float ChestYaw = 52f, HipsYaw = 78f;  // from the way it goes round towards the toe edge
        private const float MaxNeck = 82f;
        private const float MaxLean = 46f;
        private const float BoardLean = 0.55f;              // the board stands on edge by this much of the lean on top of the lean itself
        private const float EdgeBite = 0.05f;
        private const float LowestHand = 0.14f;             // over the snow: half a hand
        private const float LongestStep = 0.1f;
        private const float TumblePivot = 0.95f;

        private struct Channels
        {
            public float PelvisUp, PelvisBack, PelvisAcross;    // from the board, in the hips' turn
            public float Hunch, ChestYaw, HipsYaw, ChestRoll;
            public float BoardYaw, BoardPitch, BoardRoll, BoardLift;
            public float NodPitch, NodRoll;
            public Vector3 HandLeft, HandRight;                 // from the shoulders, in the chest's turn
            public float FallYaw;

            public static Channels Toward(in Channels a, in Channels b, float share, float hands)
            {
                return new Channels
                {
                    PelvisUp = Mathf.Lerp(a.PelvisUp, b.PelvisUp, share),
                    PelvisBack = Mathf.Lerp(a.PelvisBack, b.PelvisBack, share),
                    PelvisAcross = Mathf.Lerp(a.PelvisAcross, b.PelvisAcross, share),
                    Hunch = Mathf.Lerp(a.Hunch, b.Hunch, share),
                    ChestYaw = Mathf.Lerp(a.ChestYaw, b.ChestYaw, share),
                    HipsYaw = Mathf.Lerp(a.HipsYaw, b.HipsYaw, share),
                    ChestRoll = Mathf.Lerp(a.ChestRoll, b.ChestRoll, share),
                    BoardYaw = Mathf.Lerp(a.BoardYaw, b.BoardYaw, share),
                    BoardPitch = Mathf.Lerp(a.BoardPitch, b.BoardPitch, share),
                    BoardRoll = Mathf.Lerp(a.BoardRoll, b.BoardRoll, share),
                    BoardLift = Mathf.Lerp(a.BoardLift, b.BoardLift, share),
                    NodPitch = Mathf.Lerp(a.NodPitch, b.NodPitch, share),
                    NodRoll = Mathf.Lerp(a.NodRoll, b.NodRoll, share),
                    HandLeft = Vector3.Lerp(a.HandLeft, b.HandLeft, hands),
                    HandRight = Vector3.Lerp(a.HandRight, b.HandRight, hands),
                    FallYaw = Mathf.Lerp(a.FallYaw, b.FallYaw, share)
                };
            }
        }

        private Channels _now;
        private float _lean, _lookYaw, _lookPitch, _drag, _reach, _down, _grabShare, _shown;
        private SasquatchBoardGrab _grab;
        private bool _reachedRight;
        private Vector3 _reachAt;
        private DampedSpring _knees;
        private float _time;

        public SasquatchPose Pose { get; private set; }

        /// <summary>The board under it, in model space: its middle, the nose along +Z of its turn.</summary>
        public Vector3 BoardPosition { get; private set; }
        public Quaternion BoardRotation { get; private set; } = Quaternion.identity;

        /// <summary>Its hand that throws, and its eyes (for the camera behind them).</summary>
        public Vector3 ThrowingHand => Pose.HandRight;
        public Vector3 Eyes => Pose.Head + Pose.HeadRotation * EyesFromHead;

        public SasquatchBoardPose()
        {
            Reset();
        }

        /// <summary>Riding along with nothing going on.</summary>
        public void Reset()
        {
            var still = new SasquatchBoardInput { Grounded = true, SpeedMs = 12f };
            _time = 0f;
            _lean = _lookYaw = _lookPitch = _drag = _reach = _down = _grabShare = _shown = 0f;
            _grab = SasquatchBoardGrab.None;
            _reachedRight = false;
            _reachAt = new Vector3(1.4f, 1.6f, 0f);
            _knees.Reset();
            _now = Target(still);
            Build(still);
        }

        /// <summary>Down out of the air: the knees take it, more the longer it was up.</summary>
        public void Land(float airTime)
        {
            if (airTime > 0.1f) _knees.Velocity += Mathf.Clamp(1.4f + airTime * 2.4f, 1.4f, 4.5f);
        }

        public SasquatchPose Step(in SasquatchBoardInput input, float deltaTime)
        {
            float dt = Mathf.Clamp(deltaTime, 0f, LongestStep);
            _time += dt;

            bool down = input.Fall != SasquatchBoardFall.None;
            _lean = ProceduralAnimation.Damp(_lean, down || !input.Grounded ? 0f : Mathf.Clamp(input.Lean, -MaxLean, MaxLean), 9f, dt);
            _down = ProceduralAnimation.Damp(_down, down ? 1f : 0f, 8f, dt);
            _knees.Step(0f, 130f, 13f, dt);

            float body = input.Fall == SasquatchBoardFall.Tumble ? 11f : input.Grounded ? 7f : 10f;
            float hands = input.Act == SasquatchBoardAct.Throw || input.Act == SasquatchBoardAct.FistPump ? 22f : 10f;
            Channels target = Target(input);
            _now = Channels.Toward(_now, target, 1f - Mathf.Exp(-body * dt), 1f - Mathf.Exp(-hands * dt));

            // Deep in a turn the hand on the inside goes down to the snow
            bool free = input.Grounded && !down && input.Act == SasquatchBoardAct.None && input.ReachWeight <= 0f && !input.Tucking;
            _drag = ProceduralAnimation.Damp(_drag, free ? Mathf.Clamp01((Mathf.Abs(input.Lean) - 20f) / 14f) : 0f, 5f, dt);

            bool grabbing = !input.Grounded && !down && input.Grab != SasquatchBoardGrab.None;
            if (grabbing) _grab = input.Grab;
            _grabShare = ProceduralAnimation.Damp(_grabShare, grabbing ? 1f : 0f, 12f, dt);

            _reach = ProceduralAnimation.Damp(_reach, Mathf.Clamp01(input.ReachWeight), 14f, dt);
            if (input.ReachWeight > 0f)
            {
                _reachAt = input.Reach;
                _reachedRight = input.ReachRight;
            }

            // Nothing else to do with them, they are held where its own eyes see them
            _shown = ProceduralAnimation.Damp(_shown, free ? Mathf.Clamp01(input.BehindEyes) : 0f, 6f, dt);

            Look(input.Look, dt);
            Build(input);
            return Pose;
        }

        private void Look(Vector3 look, float dt)
        {
            float yaw = 0f, pitch = 4f;
            if (look.sqrMagnitude > 1e-4f)
            {
                yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                pitch = -Mathf.Atan2(look.y, Mathf.Sqrt(look.x * look.x + look.z * look.z)) * Mathf.Rad2Deg;
            }

            // What the neck can do, from the chest: a look right behind it stays over the shoulder it came round
            float chest = _now.ChestYaw + _now.FallYaw;
            float turn = Mathf.DeltaAngle(chest, yaw);
            if (Mathf.Abs(turn) > 150f) turn = _lookYaw >= 0f ? Mathf.Abs(turn) : -Mathf.Abs(turn);
            _lookYaw = ProceduralAnimation.Damp(_lookYaw, Mathf.Clamp(turn, -MaxNeck, MaxNeck), 8f, dt);
            _lookPitch = ProceduralAnimation.Damp(_lookPitch, Mathf.Clamp(pitch, -40f, 40f), 8f, dt);
        }

        // Where everything is heading: riding first, then the air, the fall, and last what it does with its arms
        private Channels Target(in SasquatchBoardInput input)
        {
            float speed = Mathf.Clamp01(input.SpeedMs / 15f);
            float turn = Mathf.Clamp(input.Lean / MaxLean, -1f, 1f);
            float bob = Mathf.Sin(_time * 5.2f) * 0.015f * speed;
            float flap = Mathf.Sin(_time * 3.1f) * 0.07f;

            var c = new Channels
            {
                PelvisUp = 1.12f - 0.2f * Mathf.Abs(turn) + bob,
                PelvisBack = 0.2f + 0.1f * Mathf.Abs(turn),
                Hunch = 20f + 8f * speed,
                ChestYaw = ChestYaw - 10f * turn,
                HipsYaw = HipsYaw,
                ChestRoll = 6f * turn,
                BoardRoll = -turn * MaxLean * BoardLean,
                HandLeft = new Vector3(-1.02f, 0.02f + flap - 0.35f * turn, 0.42f),
                HandRight = new Vector3(1.05f, -0.05f - flap + 0.3f * turn, 0.05f)
            };

            if (input.BehindEyes > 0f) c.ChestYaw = Mathf.Lerp(c.ChestYaw, 26f - 10f * turn, input.BehindEyes);
            if (input.Tucking)
            {
                c.PelvisUp = 0.86f;
                c.PelvisBack = 0.42f;
                c.Hunch = 58f;
                c.ChestYaw = 30f;
                c.NodPitch = -30f;
                c.HandLeft = new Vector3(0.25f, -0.55f, 0.95f);
                c.HandRight = new Vector3(-0.3f, -0.6f, 0.9f);
            }
            if (input.Braking)
            {
                c.BoardYaw = 58f;
                c.BoardRoll = 20f;      // on the heels
                c.HipsYaw = HipsYaw + 26f;
                c.PelvisUp = 0.95f;
                c.PelvisBack = 0.42f;
                c.Hunch = 30f;
                c.HandLeft = new Vector3(-1f, 0.4f, 0.5f);
                c.HandRight = new Vector3(1f, 0.45f, 0.4f);
            }
            if (input.Crouch > 0f)
            {
                float down = Mathf.Clamp01(input.Crouch);
                c.PelvisUp = Mathf.Lerp(c.PelvisUp, 0.68f, down);
                c.PelvisBack = Mathf.Lerp(c.PelvisBack, 0.45f, down);
                c.Hunch = Mathf.Lerp(c.Hunch, 48f, down);
                c.HandLeft = Vector3.Lerp(c.HandLeft, new Vector3(-0.55f, -0.75f, -0.35f), down);
                c.HandRight = Vector3.Lerp(c.HandRight, new Vector3(0.55f, -0.75f, -0.35f), down);
            }

            if (!input.Grounded && input.Fall == SasquatchBoardFall.None) Air(input, ref c);
            if (input.Wobble > 0f) Wobble(input.Wobble, ref c);
            if (input.Fall != SasquatchBoardFall.None) Fall(input, ref c);
            if (input.Fall == SasquatchBoardFall.None || input.Fall == SasquatchBoardFall.Sit) Act(input, ref c);
            return c;
        }

        private void Air(in SasquatchBoardInput input, ref Channels c)
        {
            // Up like a bird: knees under it, arms right out and going round
            c.PelvisUp = 0.92f;
            c.PelvisBack = 0.22f;
            c.Hunch = 14f;
            c.BoardPitch = -8f;
            c.BoardRoll = 0f;
            c.HandLeft = new Vector3(-1.1f + 0.1f * Mathf.Cos(_time * 11f), 0.55f + 0.3f * Mathf.Sin(_time * 11f), 0.2f);
            c.HandRight = new Vector3(1.1f - 0.1f * Mathf.Cos(_time * 11f), 0.55f - 0.3f * Mathf.Sin(_time * 11f), 0.2f);

            switch (input.Grab)
            {
                case SasquatchBoardGrab.Mute:
                    c.PelvisUp = 0.62f;
                    c.PelvisBack = 0.38f;
                    c.Hunch = 40f;
                    c.BoardRoll = -12f;
                    c.HandRight = new Vector3(0.75f, 1.15f, 0.1f);
                    break;
                case SasquatchBoardGrab.Tail:
                    c.PelvisUp = 0.62f;
                    c.PelvisBack = 0.3f;
                    c.PelvisAcross = 0.25f;     // over the back foot
                    c.Hunch = 34f;
                    c.BoardPitch = -24f;
                    c.HandLeft = new Vector3(-0.8f, 1.1f, 0.2f);
                    break;
                case SasquatchBoardGrab.Method:
                    c.PelvisUp = 0.78f;
                    c.PelvisBack = -0.12f;
                    c.Hunch = -6f;
                    c.BoardRoll = -34f;
                    c.BoardYaw = 24f;
                    c.HandRight = new Vector3(0.7f, 1.2f, 0.1f);
                    break;
            }
        }

        private void Wobble(float amount, ref Channels c)
        {
            float a = _time * 9.5f;
            c.ChestRoll += 24f * amount * Mathf.Sin(a);
            c.Hunch += 16f * amount * Mathf.Sin(a * 0.7f);
            c.BoardYaw += 13f * amount * Mathf.Sin(a * 0.9f + 1f);
            c.PelvisBack += 0.12f * amount * Mathf.Sin(a + 0.6f);
            Vector3 left = new Vector3(-1f, 0.5f + 0.85f * Mathf.Sin(a * 1.3f), 0.85f * Mathf.Cos(a * 1.3f));
            Vector3 right = new Vector3(1f, 0.5f + 0.85f * Mathf.Sin(a * 1.3f + 2.4f), 0.85f * Mathf.Cos(a * 1.3f + 2.4f));
            c.HandLeft = Vector3.Lerp(c.HandLeft, left, amount);
            c.HandRight = Vector3.Lerp(c.HandRight, right, amount);
        }

        private void Fall(in SasquatchBoardInput input, ref Channels c)
        {
            // It ends up with the board across the hill in front of it, so the whole of it is turned to face down
            float yaw = -(HipsYaw + 6f);
            switch (input.Fall)
            {
                case SasquatchBoardFall.Tumble:
                    c = new Channels
                    {
                        PelvisUp = 0.9f, PelvisBack = 0.1f, Hunch = 38f, ChestYaw = HipsYaw, HipsYaw = HipsYaw,
                        BoardRoll = 14f * Mathf.Sin(_time * 13f), BoardYaw = 12f * Mathf.Sin(_time * 10f), NodPitch = 14f * Mathf.Sin(_time * 12f),
                        HandLeft = new Vector3(-0.95f, 0.8f + 0.4f * Mathf.Sin(_time * 14f), 0.4f),
                        HandRight = new Vector3(0.95f, 0.8f + 0.4f * Mathf.Sin(_time * 14f + 2f), 0.4f),
                        FallYaw = yaw * Mathf.Clamp01(input.FallProgress * 1.4f)
                    };
                    break;
                case SasquatchBoardFall.Sit:
                    // Legs out, the board up on its heel edge, leaning back on both hands
                    c = new Channels
                    {
                        PelvisUp = 0.14f, PelvisBack = 1.02f, Hunch = -16f, ChestYaw = HipsYaw, HipsYaw = HipsYaw,
                        BoardRoll = 48f, BoardLift = 0.12f,
                        HandLeft = new Vector3(-0.5f, -1.05f, -0.55f), HandRight = new Vector3(0.5f, -1.05f, -0.55f),
                        FallYaw = yaw
                    };
                    break;
                default:
                    // Rocks forward over the board and pushes itself up
                    float up = ProceduralAnimation.EaseInOutCubic(input.FallProgress);
                    c.PelvisUp = Mathf.Lerp(0.34f, 0.95f, up);
                    c.PelvisBack = Mathf.Lerp(0.8f, 0.3f, up);
                    c.Hunch = Mathf.Lerp(62f, 30f, up);
                    c.BoardRoll = Mathf.Lerp(24f, 0f, up);
                    c.HandLeft = Vector3.Lerp(new Vector3(-0.35f, -1.1f, 0.6f), new Vector3(-0.95f, 0.1f, 0.5f), up);
                    c.HandRight = Vector3.Lerp(new Vector3(0.35f, -1.1f, 0.6f), new Vector3(0.95f, 0.1f, 0.4f), up);
                    c.FallYaw = yaw * (1f - ProceduralAnimation.EaseInOutCubic(input.FallProgress * 1.6f - 0.6f));
                    break;
            }
        }

        private static void Act(in SasquatchBoardInput input, ref Channels c)
        {
            float t = input.ActTime;
            switch (input.Act)
            {
                case SasquatchBoardAct.Wave:
                    c.HandRight = new Vector3(0.5f + 0.5f * Mathf.Sin(t * 9f), 1.28f, 0.35f);
                    c.ChestRoll += 7f * Mathf.Sin(t * 9f - 0.6f);
                    c.NodRoll += 9f * Mathf.Sin(t * 4.5f);
                    break;
                case SasquatchBoardAct.Howl:
                    c.Hunch = -12f;
                    c.PelvisUp += 0.06f;
                    c.NodPitch = -34f;
                    c.HandLeft = new Vector3(-0.72f, 1.22f + 0.1f * Mathf.Sin(t * 16f), 0.15f);
                    c.HandRight = new Vector3(0.72f, 1.22f - 0.1f * Mathf.Sin(t * 16f), 0.15f);
                    break;
                case SasquatchBoardAct.FistPump:
                {
                    // Down to the hip, and up; twice
                    float beat = Mathf.Repeat(t, 0.72f) / 0.72f;
                    float punch = ProceduralAnimation.Envelope(beat, 0.3f, 0.6f, 1f);
                    c.HandRight = Vector3.Lerp(new Vector3(0.45f, -0.35f, 0.45f), new Vector3(0.22f, 1.42f, 0.25f), punch);
                    c.HandLeft = Vector3.Lerp(new Vector3(-0.6f, -0.2f, 0.5f), new Vector3(-0.5f, -0.75f, 0.2f), punch);
                    c.PelvisUp += 0.08f * punch - 0.12f * (1f - punch);
                    c.Hunch = Mathf.Lerp(32f, 6f, punch);
                    c.NodPitch = -16f * punch;
                    break;
                }
                case SasquatchBoardAct.Throw:
                {
                    float swing = Mathf.Clamp01((t - 0.55f) / 0.18f);
                    c.HandRight = t < 0.55f ? new Vector3(0.7f, 0.85f, -0.75f)
                        : Vector3.Lerp(new Vector3(0.7f, 0.95f, -0.6f), new Vector3(-0.15f, -0.2f, 1.2f), swing);
                    c.HandLeft = new Vector3(-0.35f, 0.3f, 1.05f);
                    c.ChestYaw += t < 0.55f ? 26f : -34f;
                    c.Hunch = t < 0.55f ? 4f : 34f;
                    break;
                }
                case SasquatchBoardAct.Laugh:
                {
                    // Heaves with it: back with the first of it, then doubled up
                    float heave = Mathf.Sin(t * 19f);
                    float back = Mathf.Sin(t * 2.3f);
                    c.Hunch += 10f - 20f * back + 3f * heave;
                    c.PelvisUp += 0.02f * heave;
                    c.NodPitch = -26f * Mathf.Max(0f, back) + 6f * heave;
                    c.NodRoll = 8f * Mathf.Sin(t * 1.7f);
                    c.HandLeft = new Vector3(0.42f, -0.72f + 0.04f * heave, 0.62f);
                    if (input.Fall == SasquatchBoardFall.None) c.HandRight = new Vector3(-0.35f, -0.86f, 0.62f);
                    // Sitting, the other hand beats the snow
                    else c.HandRight = new Vector3(0.75f, -0.75f + 0.45f * Mathf.Max(0f, Mathf.Sin(t * 11f)), 0.35f);
                    break;
                }
                case SasquatchBoardAct.Wiggle:
                {
                    float sway = Mathf.Sin(t * 7.5f);
                    c.PelvisAcross = 0.2f * sway;
                    c.ChestRoll += 15f * sway;
                    c.PelvisUp += 0.05f * Mathf.Cos(t * 15f) - 0.05f;
                    c.NodRoll = -14f * sway;
                    c.HandLeft = new Vector3(-0.55f, 0.35f + 0.5f * sway, 0.75f);
                    c.HandRight = new Vector3(0.55f, 0.35f - 0.5f * sway, 0.75f);
                    break;
                }
                case SasquatchBoardAct.Beckon:
                {
                    float sweep = 0.5f + 0.5f * Mathf.Sin(t * 8f);
                    c.HandRight = Vector3.Lerp(new Vector3(0.75f, 0.35f, 0.95f), new Vector3(0.1f, 0.75f, 0.55f), sweep);
                    c.ChestYaw += 8f * sweep;
                    break;
                }
            }
        }

        private void Build(in SasquatchBoardInput input)
        {
            var pose = new SasquatchPose { Turned = true };
            Quaternion lean = Quaternion.Euler(0f, 0f, -_lean) * Quaternion.Euler(0f, _now.FallYaw, 0f);

            // The board stands on its edge in a turn: what is under the snow is lifted out but for the bite
            Quaternion board = lean * Quaternion.Euler(0f, _now.BoardYaw, 0f) * Quaternion.Euler(_now.BoardPitch, 0f, 0f) * Quaternion.Euler(0f, 0f, _now.BoardRoll);
            float edge = BoardHalfWidth * Mathf.Abs((board * Vector3.right).y);
            float nose = BoardHalfLength * Mathf.Abs((board * Vector3.forward).y);
            float rest = BoardHalfThickness * Mathf.Abs((board * Vector3.up).y) + Mathf.Max(0f, edge + nose - EdgeBite);
            Vector3 middle = new Vector3(0f, rest + _now.BoardLift, 0f);

            // Knees give on landing, and never so far that it sits on its board
            float squat = Mathf.Clamp(_knees.Value, -0.1f, 0.4f) * (1f - _down);
            Quaternion hips = lean * Quaternion.Euler(0f, _now.HipsYaw, 0f);
            pose.Pelvis = middle + hips * new Vector3(_now.PelvisAcross, 0f, -_now.PelvisBack - 0.4f * squat)
                + lean * new Vector3(0f, Mathf.Max(0.12f, _now.PelvisUp + AnkleOverBoard - squat), 0f);

            Quaternion chest = lean * Quaternion.Euler(0f, _now.ChestYaw, 0f) * Quaternion.Euler(_now.Hunch + 30f * squat, 0f, 0f) * Quaternion.Euler(0f, 0f, -_now.ChestRoll);
            Vector3 footLeft = Ankle(middle, board, 1f), footRight = Ankle(middle, board, -1f);

            // The legs are only so long: hips too far off the board come back to it
            Vector3 hipLeft = hips * new Vector3(-SasquatchGait.HipHalfWidth, -0.05f, 0f), hipRight = hips * new Vector3(SasquatchGait.HipHalfWidth, -0.05f, 0f);
            for (int i = 0; i < 3; i++)
            {
                pose.Pelvis -= TooFar(pose.Pelvis + hipLeft, footLeft);
                pose.Pelvis -= TooFar(pose.Pelvis + hipRight, footRight);
            }

            pose.BodyRotation = chest;
            pose.Chest = pose.Pelvis + chest * new Vector3(0f, SasquatchGait.SpineLength, 0f);
            pose.Head = pose.Pelvis + chest * new Vector3(0f, SasquatchGait.SpineLength + 0.35f, 0.2f);

            // The head stays level with the hill whatever the back does, but for a share of the lean
            pose.HeadRotation = Quaternion.Euler(0f, 0f, -0.45f * _lean) * Quaternion.Euler(0f, _now.FallYaw + _now.ChestYaw + _lookYaw, 0f)
                * Quaternion.Euler(_lookPitch + _now.NodPitch, 0f, 0f) * Quaternion.Euler(0f, 0f, _now.NodRoll);

            pose.HipLeft = pose.Pelvis + hipLeft;
            pose.HipRight = pose.Pelvis + hipRight;
            pose.KneeLeft = ProceduralAnimation.SolveTwoBone(pose.HipLeft, footLeft, SasquatchGait.ThighLength, SasquatchGait.ShinLength,
                hips * new Vector3(-0.5f, 0.25f, 1f), out pose.FootLeft);
            pose.KneeRight = ProceduralAnimation.SolveTwoBone(pose.HipRight, footRight, SasquatchGait.ThighLength, SasquatchGait.ShinLength,
                hips * new Vector3(0.5f, 0.25f, 1f), out pose.FootRight);
            pose.FootRotationLeft = board * Quaternion.Euler(0f, 90f - Duck, 0f);
            pose.FootRotationRight = board * Quaternion.Euler(0f, 90f + Duck, 0f);

            pose.ShoulderLeft = pose.Pelvis + chest * new Vector3(-SasquatchGait.ShoulderHalfWidth, SasquatchGait.SpineLength - 0.08f, 0f);
            pose.ShoulderRight = pose.Pelvis + chest * new Vector3(SasquatchGait.ShoulderHalfWidth, SasquatchGait.SpineLength - 0.08f, 0f);
            Vector3 left = pose.ShoulderLeft + chest * _now.HandLeft, right = pose.ShoulderRight + chest * _now.HandRight;

            if (_shown > 0.001f)
            {
                Vector3 eyes = pose.Head + pose.HeadRotation * EyesFromHead;
                float sway = 0.05f * Mathf.Sin(_time * 2.6f);
                left = Vector3.Lerp(left, eyes + lean * new Vector3(-0.72f, -0.6f + sway, 0.95f), _shown);
                right = Vector3.Lerp(right, eyes + lean * new Vector3(0.72f, -0.62f - sway, 0.85f), _shown);
            }

            // The inside hand in the snow: the rear one on its toes, the lead one on its heels
            if (_lean > 0f) right = Vector3.Lerp(right, Flat(pose.ShoulderRight + new Vector3(0.75f, 0f, -0.25f)), _drag);
            else left = Vector3.Lerp(left, Flat(pose.ShoulderLeft + new Vector3(-0.8f, 0f, -0.15f)), _drag);

            if (_grabShare > 0.001f)
            {
                Vector3 at = middle + board * GrabPoint(_grab);
                if (_grab == SasquatchBoardGrab.Tail) right = Vector3.Lerp(right, at, _grabShare);
                else left = Vector3.Lerp(left, at, _grabShare);
            }
            if (_reach > 0.001f)
            {
                if (_reachedRight) right = Vector3.Lerp(right, _reachAt, _reach);
                else left = Vector3.Lerp(left, _reachAt, _reach);
            }

            if (input.Grounded && input.Fall != SasquatchBoardFall.Tumble)
            {
                left.y = Mathf.Max(left.y, LowestHand);
                right.y = Mathf.Max(right.y, LowestHand);
            }
            pose.ElbowLeft = ProceduralAnimation.SolveTwoBone(pose.ShoulderLeft, left, SasquatchGait.UpperArmLength, SasquatchGait.ForearmLength,
                chest * new Vector3(-0.7f, -0.5f, -0.8f), out pose.HandLeft);
            pose.ElbowRight = ProceduralAnimation.SolveTwoBone(pose.ShoulderRight, right, SasquatchGait.UpperArmLength, SasquatchGait.ForearmLength,
                chest * new Vector3(0.7f, -0.5f, -0.8f), out pose.HandRight);
            pose.HandRotationLeft = Along(pose.HandLeft - pose.ElbowLeft, chest);
            pose.HandRotationRight = Along(pose.HandRight - pose.ElbowRight, chest);

            BoardPosition = middle;
            BoardRotation = board;
            if (input.Fall == SasquatchBoardFall.Tumble) RollOver(ref pose, input.FallProgress);
            Pose = pose;
        }

        private static Vector3 Ankle(Vector3 middle, Quaternion board, float end)
        {
            Quaternion foot = board * Quaternion.Euler(0f, 90f - Duck * end, 0f);
            return middle + board * new Vector3(0f, BoardHalfThickness + AnkleOverBoard, StanceHalfLength * end) + foot * new Vector3(0f, 0f, -Heelward);
        }

        private static Vector3 TooFar(Vector3 hip, Vector3 ankle)
        {
            Vector3 leg = hip - ankle;
            float length = leg.magnitude;
            return length > LongestLeg ? leg * (1f - LongestLeg / length) : Vector3.zero;
        }

        private static Vector3 Flat(Vector3 at) => new Vector3(at.x, LowestHand, at.z);

        private static Vector3 GrabPoint(SasquatchBoardGrab grab)
        {
            switch (grab)
            {
                case SasquatchBoardGrab.Tail: return new Vector3(0f, 0.08f, -BoardHalfLength + 0.12f);
                case SasquatchBoardGrab.Method: return new Vector3(-BoardHalfWidth, 0.04f, 0.12f);
                default: return new Vector3(BoardHalfWidth, 0.04f, 0.1f);
            }
        }

        /// <summary>A hand in line with its arm: its claws curl on from the end of it. The back of it keeps to the chest's side.</summary>
        private static Quaternion Along(Vector3 forearm, Quaternion chest)
        {
            Vector3 down = forearm.normalized;
            Vector3 ahead = chest * Vector3.forward;
            ahead -= down * Vector3.Dot(ahead, down);
            if (ahead.sqrMagnitude < 1e-4f) ahead = chest * Vector3.up - down * Vector3.Dot(chest * Vector3.up, down);
            return Quaternion.LookRotation(ahead, -down);
        }

        /// <summary>
        /// Head over heels down the hill, once round, with a bounce in it. Nothing goes under the snow: the
        /// whole of it rides up over whatever is lowest.
        /// </summary>
        private void RollOver(ref SasquatchPose pose, float progress)
        {
            float p = Mathf.Clamp01(progress);
            // Off at once, and slower as it comes to rest
            Quaternion turn = Quaternion.Euler(360f * (p + 0.25f * Mathf.Sin(Mathf.PI * p) * (1f - p)), 0f, 0f);
            Vector3 pivot = new Vector3(0f, TumblePivot, 0f);
            Vector3 up = new Vector3(0f, 0.45f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * p)) * (1f - 0.6f * p), 0f);
            Move(ref pose, turn, pivot, up);

            Vector3 end = BoardRotation * new Vector3(0f, 0f, BoardHalfLength);
            float under = Mathf.Max(0.33f - pose.Head.y, Mathf.Max(0.42f - pose.Chest.y, 0.42f - pose.Pelvis.y));
            under = Mathf.Max(under, Mathf.Max(0.13f - pose.HandLeft.y, 0.13f - pose.HandRight.y));
            under = Mathf.Max(under, Mathf.Max(0.16f - pose.KneeLeft.y, 0.16f - pose.KneeRight.y));
            under = Mathf.Max(under, BoardHalfThickness - BoardPosition.y + Mathf.Abs(end.y) - EdgeBite);
            if (under > 0f) Move(ref pose, Quaternion.identity, pivot, new Vector3(0f, under, 0f));
        }

        private void Move(ref SasquatchPose pose, Quaternion turn, Vector3 pivot, Vector3 by)
        {
            Vector3 At(Vector3 p) => pivot + turn * (p - pivot) + by;
            pose.Pelvis = At(pose.Pelvis);
            pose.Chest = At(pose.Chest);
            pose.Head = At(pose.Head);
            pose.HipLeft = At(pose.HipLeft);
            pose.KneeLeft = At(pose.KneeLeft);
            pose.FootLeft = At(pose.FootLeft);
            pose.HipRight = At(pose.HipRight);
            pose.KneeRight = At(pose.KneeRight);
            pose.FootRight = At(pose.FootRight);
            pose.ShoulderLeft = At(pose.ShoulderLeft);
            pose.ElbowLeft = At(pose.ElbowLeft);
            pose.HandLeft = At(pose.HandLeft);
            pose.ShoulderRight = At(pose.ShoulderRight);
            pose.ElbowRight = At(pose.ElbowRight);
            pose.HandRight = At(pose.HandRight);
            pose.BodyRotation = turn * pose.BodyRotation;
            pose.HeadRotation = turn * pose.HeadRotation;
            pose.HandRotationLeft = turn * pose.HandRotationLeft;
            pose.HandRotationRight = turn * pose.HandRotationRight;
            pose.FootRotationLeft = turn * pose.FootRotationLeft;
            pose.FootRotationRight = turn * pose.FootRotationRight;
            BoardPosition = At(BoardPosition);
            BoardRotation = turn * BoardRotation;
        }
    }
}
