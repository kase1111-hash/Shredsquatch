using System;

namespace Shredsquatch.Lake
{
    /// <summary>What somebody on skates is at.</summary>
    public enum SkateStage
    {
        Skating,
        /// <summary>Nudged: spun round once, arms out, still up.</summary>
        Bumped,
        /// <summary>Knocked over: sliding along on the seat, turning.</summary>
        Sliding,
        /// <summary>Sat on the ice, seeing the funny side.</summary>
        Down,
        GettingUp
    }

    /// <summary>
    /// Somebody on skates, a skater or a hockey player: where they are on their piece of ice, how they go, and
    /// what a bump or a knock does to them. A bump spins them round on their feet; a knock slides them off on
    /// the seat, they sit a moment, and get up again. Engine-free: metres, seconds and radians (yaw from +Z
    /// toward +X), on their own set's flat ice (SkatersLayout, HockeySim).
    /// </summary>
    public sealed class SkateBody
    {
        /// <summary>A knock carries them off at no more than this (m/s), and the ice slows them by this (m/s2).</summary>
        public const float SlideMost = 6f, SlideLeast = 2.2f, SlideFriction = 4.2f;

        public const float DownSeconds = 1.9f, RiseSeconds = 0.75f, BumpSeconds = 1.1f;

        // How fast they turn as they slide, at first (rad/s)
        private const float SlideTurn = 7f;

        public float X, Z, VX, VZ;

        /// <summary>The way they face.</summary>
        public float Yaw;

        /// <summary>Metres gone on their skates, for the stride.</summary>
        public float Skated;

        /// <summary>Into the turn, radians, positive toward their right.</summary>
        public float Lean;

        /// <summary>0 on their feet .. 1 sat on the ice.</summary>
        public float Down;

        /// <summary>0..1: arms out, hardly upright.</summary>
        public float Wobble;

        public SkateStage Stage { get; private set; }
        public float StageTime { get; private set; }

        /// <summary>Only on the step it happened.</summary>
        public bool JustUp { get; private set; }

        private float _turn;

        /// <summary>They go where they like: not spinning, sliding, sat down or getting up.</summary>
        public bool InControl => Stage == SkateStage.Skating;

        /// <summary>Not on their feet.</summary>
        public bool IsDown => Stage != SkateStage.Skating && Stage != SkateStage.Bumped;

        public float Speed => MathF.Sqrt(VX * VX + VZ * VZ);

        public void Place(float x, float z, float yaw)
        {
            X = x;
            Z = z;
            Yaw = yaw;
            VX = VZ = Lean = Down = Wobble = Skated = StageTime = _turn = 0f;
            Stage = SkateStage.Skating;
            JustUp = false;
        }

        /// <summary>Knocked over, off at (vx, vz) m/s, kept between SlideLeast and SlideMost.</summary>
        public void Knock(float vx, float vz)
        {
            float speed = MathF.Sqrt(vx * vx + vz * vz);
            if (speed < 1e-3f)
            {
                vx = 0f;
                vz = speed = 1f;
            }
            float kept = Math.Min(SlideMost, Math.Max(SlideLeast, speed)) / speed;
            VX = vx * kept;
            VZ = vz * kept;
            _turn = (VX * MathF.Cos(Yaw) - VZ * MathF.Sin(Yaw)) >= 0f ? SlideTurn : -SlideTurn;
            Enter(SkateStage.Sliding);
        }

        /// <summary>Nudged toward (ax, az): spun round once that way, and off their line a little. Nothing to one who is down.</summary>
        public void Bump(float ax, float az)
        {
            if (Stage != SkateStage.Skating) return;
            float length = MathF.Sqrt(ax * ax + az * az);
            if (length > 1e-3f)
            {
                VX += ax / length * 1.6f;
                VZ += az / length * 1.6f;
            }
            _turn = ax * MathF.Cos(Yaw) - az * MathF.Sin(Yaw) >= 0f ? 1f : -1f;
            Enter(SkateStage.Bumped);
        }

        /// <summary>
        /// One step of a bump or a fall: moves them, turns them, gets them up. False when they are in control:
        /// then whoever leads them moves them.
        /// </summary>
        public bool StepFall(float dt)
        {
            JustUp = false;
            if (Stage == SkateStage.Skating)
            {
                Down = SkaterRules.Toward(Down, 0f, dt / 0.3f);
                Wobble = SkaterRules.Toward(Wobble, 0f, dt / 0.6f);
                return false;
            }

            StageTime += dt;
            switch (Stage)
            {
                case SkateStage.Bumped:
                {
                    // Once round, fast and then slower
                    float before = SkaterRules.Smooth((StageTime - dt) / BumpSeconds), after = SkaterRules.Smooth(StageTime / BumpSeconds);
                    Yaw = SkaterRules.Wrap(Yaw + _turn * 2f * MathF.PI * (after - before));
                    Wobble = 1f;
                    Brake(1.5f, dt);
                    if (StageTime >= BumpSeconds) Enter(SkateStage.Skating);
                    break;
                }

                case SkateStage.Sliding:
                {
                    Down = SkaterRules.Toward(Down, 1f, dt / 0.22f);
                    float speed = Brake(SlideFriction, dt);
                    Yaw = SkaterRules.Wrap(Yaw + _turn * Math.Min(1f, speed / 3f) * dt);
                    if (speed <= 0.05f) Enter(SkateStage.Down);
                    break;
                }

                case SkateStage.Down:
                    Down = 1f;
                    VX = VZ = 0f;
                    if (StageTime >= DownSeconds) Enter(SkateStage.GettingUp);
                    break;

                case SkateStage.GettingUp:
                    Down = 1f - SkaterRules.Smooth(StageTime / RiseSeconds);
                    Wobble = 1f - Down;
                    if (StageTime >= RiseSeconds)
                    {
                        Down = 0f;
                        JustUp = true;
                        Enter(SkateStage.Skating);
                    }
                    break;
            }
            Lean = SkaterRules.Toward(Lean, 0f, dt * 4f);
            X += VX * dt;
            Z += VZ * dt;
            return true;
        }

        private float Brake(float friction, float dt)
        {
            float speed = Speed, left = Math.Max(0f, speed - friction * dt), k = speed > 1e-4f ? left / speed : 0f;
            VX *= k;
            VZ *= k;
            return left;
        }

        private void Enter(SkateStage stage)
        {
            Stage = stage;
            StageTime = 0f;
        }
    }
}
