using System;
using Shredsquatch.Core;

namespace Shredsquatch.Lake
{
    /// <summary>What somebody out skating is to the others.</summary>
    public enum SkaterRole
    {
        Teacher,
        Pupil,
        Star,
        Parent,
        Child,
        Learner
    }

    /// <summary>The rider (and the Sasquatch) as those on skates see them this step, on the same piece of ice.</summary>
    public struct SkateWorld
    {
        public float RiderX, RiderZ, RiderVX, RiderVZ;

        /// <summary>There is a rider riding: else nobody looks out for one.</summary>
        public bool Riding;
        public Difficulty Difficulty;

        /// <summary>The rider has a hurt skier in tow: everybody makes way.</summary>
        public bool Towing;

        /// <summary>The Sasquatch is near.</summary>
        public bool Beast;
        public float BeastX, BeastZ;
    }

    /// <summary>One of a group, and their place in it.</summary>
    public sealed class Skater
    {
        public readonly SkateBody Body = new SkateBody();
        public SkaterRole Role;

        /// <summary>Metres behind the first, and to the right of the way they go.</summary>
        public float Behind, Side;

        /// <summary>0..1 a hand held out to somebody on that side.</summary>
        public float HoldLeft, HoldRight;

        /// <summary>0..1 spinning on the spot, arms in.</summary>
        public float Spin;

        /// <summary>0..1 gliding on one skate, the other leg out behind.</summary>
        public float Glide;

        /// <summary>They saw the rider coming and swerved, only on the step they did.</summary>
        public bool JustDodged { get; internal set; }

        // How far they are from their place in the group, and how far they swerve
        internal float OffX, OffZ, DodgeX, DodgeZ, DodgeFor;

        // Knocked or bumped out of it, and not back yet
        internal bool Away;

        public bool IsSmall => Role == SkaterRole.Pupil || Role == SkaterRole.Child || Role == SkaterRole.Learner;
    }

    /// <summary>
    /// A few people going round their own way on the ice together (SkatersLayout). When one is knocked over the
    /// others stop, turn and wait, and once they are up and back in their place all go on. Engine-free, nothing
    /// allocated a step; metres on the area (from its middle across, from its top edge down).
    /// </summary>
    public sealed class SkaterGroup
    {
        /// <summary>How fast each kind goes (m/s): lesson, star, family, learner.</summary>
        private static readonly float[] Pace = { 2.3f, 4.6f, 2.9f, 0.95f };

        /// <summary>From one child in the row to the next, and from hand to hand (m).</summary>
        public const float RowGap = 1.55f, HandGap = 0.92f;

        /// <summary>The star's spin (s), and how fast it turns (rounds a second).</summary>
        public const float SpinSeconds = 3f, SpinRate = 1.5f;

        /// <summary>They swerve this far on Easy (and for a rider with a sled), grown-ups this far on Normal (m); on Hard nobody does.</summary>
        public const float DodgeEasy = 1.9f, DodgeNormal = 0.7f;
        public const float DodgeLead = 1.3f, DodgeHalf = 1.7f;

        private const float DodgePace = 2.6f, BackPace = 2.2f, DodgeHold = 1.2f;

        public SkaterGroupPlan Plan { get; private set; }
        public Skater[] Skaters { get; private set; }

        /// <summary>Everybody stands and waits for one who fell.</summary>
        public bool Waiting { get; private set; }

        private SkatePath _path;
        private float _s, _speed, _spinTime;
        private bool _spun;

        public SkaterGroup(in SkaterGroupPlan plan)
        {
            Plan = plan;
            _path = SkatersLayout.PathOf(plan.Kind);
            _s = plan.Start * _path.Length;
            _speed = Pace[(int)plan.Kind];
            _spun = _s >= _path.Length * 0.5f - 3f;
            Skaters = new Skater[plan.People];
            for (int i = 0; i < Skaters.Length; i++)
            {
                var skater = new Skater();
                switch (plan.Kind)
                {
                    case SkaterGroupKind.Lesson:
                        skater.Role = i == 0 ? SkaterRole.Teacher : SkaterRole.Pupil;
                        skater.Behind = i == 0 ? 0f : RowGap * i + 0.25f;
                        break;
                    case SkaterGroupKind.Star:
                        skater.Role = SkaterRole.Star;
                        break;
                    case SkaterGroupKind.Family:
                        // The child in the middle, or on the right of the only grown-up
                        skater.Role = i == 1 ? SkaterRole.Child : SkaterRole.Parent;
                        skater.Side = (i - 1) * HandGap;
                        break;
                    default:
                        skater.Role = SkaterRole.Learner;
                        break;
                }
                Skaters[i] = skater;
                PlaceOf(skater, out float x, out float z, out float yaw, out _);
                skater.Body.Place(x, z, yaw);
                skater.Body.Skated = i * 0.7f;
            }
        }

        // Where somebody belongs just now, and which way they would face there
        private void PlaceOf(Skater skater, out float x, out float z, out float yaw, out float bend)
        {
            _path.At(_s - skater.Behind, out x, out z, out yaw, out bend);
            x += skater.Side * MathF.Cos(yaw);
            z -= skater.Side * MathF.Sin(yaw);
            if (Plan.Mirrored)
            {
                x = -x;
                yaw = -yaw;
                bend = -bend;
                // Mirrored, their right hand side is the other one: hands are mirrored with them
            }
            x += Plan.X;
            z += Plan.Z;
        }

        public void Step(float dt, in SkateWorld world)
        {
            if (dt <= 0f) return;

            // Does anybody still have to get up, or back to the others?
            Waiting = false;
            Skater fallen = null;
            for (int i = 0; i < Skaters.Length; i++)
            {
                Skater s = Skaters[i];
                if (s.Away && s.Body.InControl && s.OffX * s.OffX + s.OffZ * s.OffZ < 0.3f * 0.3f) s.Away = false;
                if (s.Away || !s.Body.InControl)
                {
                    Waiting = true;
                    if (fallen == null || s.Body.IsDown) fallen = s;
                }
            }

            float pace = Waiting ? 0f : Pace[(int)Plan.Kind] * (world.Beast ? 1.5f : 1f);
            float spin = StarSpin(dt, ref pace);
            _speed = SkaterRules.Toward(_speed, pace, dt * 3.5f);
            _s += _speed * dt;
            if (_s >= _path.Length)
            {
                _s -= _path.Length;
                _spun = false;
            }

            for (int i = 0; i < Skaters.Length; i++) Move(Skaters[i], fallen, spin, dt, world);
            for (int i = 0; i < Skaters.Length; i++) Hold(i, dt);
        }

        // Far enough before the crossing to stop on it
        private float SpinFrom => _path.Length * 0.5f - 3f;

        // The star stops where the two rings cross, once a lap, and spins: how much of a spin it is just now
        private float StarSpin(float dt, ref float pace)
        {
            if (Plan.Kind != SkaterGroupKind.Star || Waiting)
            {
                _spinTime = 0f;
                return 0f;
            }

            if (!_spun)
            {
                if (_s < SpinFrom) return 0f;
                pace = 0f;
                if (_speed > 0.4f) return 0f;
                _spinTime += dt;
                if (_spinTime >= SpinSeconds)
                {
                    _spun = true;
                    _spinTime = 0f;
                    return 0f;
                }
                return SkaterRules.Smooth(_spinTime / 0.5f) * SkaterRules.Smooth((SpinSeconds - _spinTime) / 0.6f);
            }
            return 0f;
        }

        private void Move(Skater s, Skater fallen, float spin, float dt, in SkateWorld world)
        {
            SkateBody body = s.Body;
            s.JustDodged = false;
            PlaceOf(s, out float x, out float z, out float yaw, out float bend);
            s.Glide = SkaterRules.Toward(s.Glide, body.InControl && s.Role == SkaterRole.Star && spin <= 0f && _spun && _speed > 3f ? 1f : 0f, dt * 2f);
            s.Spin = body.InControl ? spin : 0f;

            if (body.StepFall(dt))
            {
                s.Away = true;
                s.OffX = body.X - x;
                s.OffZ = body.Z - z;
                s.DodgeX = s.DodgeZ = s.DodgeFor = 0f;
                return;
            }

            Dodge(s, x, z, dt, world);
            float gx = s.DodgeX - s.OffX, gz = s.DodgeZ - s.OffZ, gap = MathF.Sqrt(gx * gx + gz * gz);
            if (gap > 1e-4f)
            {
                float step = Math.Min(gap, (s.DodgeFor > 0f ? DodgePace : BackPace * SkaterRules.Clamp01(0.25f + gap)) * dt) / gap;
                s.OffX += gx * step;
                s.OffZ += gz * step;
            }

            float nx = x + s.OffX, nz = z + s.OffZ;
            body.VX = (nx - body.X) / dt;
            body.VZ = (nz - body.Z) / dt;
            body.X = nx;
            body.Z = nz;
            float speed = Math.Min(8f, body.Speed);
            body.Skated += speed * dt;

            if (spin > 0f)
            {
                body.Yaw = SkaterRules.Wrap(body.Yaw + spin * SpinRate * 2f * MathF.PI * dt * (Plan.Mirrored ? -1f : 1f));
                body.Lean = 0f;
                return;
            }

            float want = yaw;
            if (Waiting && fallen != null && fallen != s && speed < 0.6f) want = MathF.Atan2(fallen.Body.X - body.X, fallen.Body.Z - body.Z);
            else if (speed > 0.7f) want = MathF.Atan2(body.VX, body.VZ);
            body.Yaw = SkaterRules.TurnToward(body.Yaw, want, 5f * dt);
            float lean = SkaterRules.Clamp(MathF.Atan(speed * speed * bend / 9.81f), -0.42f, 0.42f);
            body.Lean = SkaterRules.Toward(body.Lean, lean, dt * 2.5f);
        }

        private static void Dodge(Skater s, float x, float z, float dt, in SkateWorld world)
        {
            s.DodgeFor = Math.Max(0f, s.DodgeFor - dt);
            if (s.DodgeFor <= 0f) s.DodgeX = s.DodgeZ = 0f;

            float most = DodgeOf(s, world);
            if (most <= 0f || s.DodgeFor > 0f || !world.Riding) return;
            float px = x + s.OffX, pz = z + s.OffZ;
            if (!SkaterRules.ComingMyWay(world.RiderX - px, world.RiderZ - pz, world.RiderVX, world.RiderVZ, DodgeHalf, DodgeLead, out float miss)) return;

            float speed = MathF.Sqrt(world.RiderVX * world.RiderVX + world.RiderVZ * world.RiderVZ);
            float away = miss >= 0f ? most : -most;
            s.DodgeX = world.RiderVZ / speed * away;
            s.DodgeZ = -world.RiderVX / speed * away;
            s.DodgeFor = DodgeLead + DodgeHold;
            s.JustDodged = true;
        }

        /// <summary>How far somebody swerves for a rider coming at them (m): unless it is Easy or a sled is behind, the grown-ups only, and not the star in the middle of a figure.</summary>
        public static float DodgeOf(Skater s, in SkateWorld world)
        {
            if (world.Towing || world.Difficulty == Difficulty.Easy) return DodgeEasy;
            if (Difficulties.IsHardOrMore(world.Difficulty) || s.IsSmall || s.Role == SkaterRole.Star) return 0f;
            return DodgeNormal;
        }

        // Hand in hand, as long as both are in their places
        private void Hold(int i, float dt)
        {
            if (Plan.Kind != SkaterGroupKind.Family) return;
            Skater s = Skaters[i];
            bool left = i > 0 && Together(s, Skaters[i - 1]), right = i + 1 < Skaters.Length && Together(s, Skaters[i + 1]);
            if (Plan.Mirrored) (left, right) = (right, left);
            s.HoldLeft = SkaterRules.Toward(s.HoldLeft, left ? 1f : 0f, dt * 4f);
            s.HoldRight = SkaterRules.Toward(s.HoldRight, right ? 1f : 0f, dt * 4f);
        }

        private bool Together(Skater a, Skater b)
        {
            if (Waiting || !a.Body.InControl || !b.Body.InControl) return false;
            float dx = a.Body.X - b.Body.X, dz = a.Body.Z - b.Body.Z;
            return dx * dx + dz * dz < 1.15f * 1.15f;
        }
    }
}
