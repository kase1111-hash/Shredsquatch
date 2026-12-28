using System;

namespace Shredsquatch.Npc
{
    /// <summary>What somebody is at, whatever their activity.</summary>
    public enum PersonStage
    {
        /// <summary>At their activity.</summary>
        Living,
        /// <summary>In the air, on the way to one side.</summary>
        Hopping,
        /// <summary>Standing aside until the rider has gone by.</summary>
        Aside,
        /// <summary>Head over heels: harmless, and over in a moment.</summary>
        Tumbling,
        /// <summary>Sat in the snow, laughing it off.</summary>
        Down,
        GettingUp,
        /// <summary>Walking back to where they were.</summary>
        Returning
    }

    /// <summary>The rider as somebody sees them this frame: where from them (m), how fast (m/s), and whether they are riding at all.</summary>
    public struct PersonWorld
    {
        public float RiderX, RiderY, RiderZ, RiderVX, RiderVZ;
        public bool Riding;

        /// <summary>No car comes near the crossing for as long as it takes.</summary>
        public bool RoadClear;
    }

    /// <summary>
    /// Somebody in the town or the lodge: strolls, crosses, sits or stands, hops out of the way of a rider,
    /// tumbles harmlessly when one touches them, sits a moment, gets up and goes back. It holds where they are
    /// (course metres), how they stand (for NpcPose) and what has just happened. No engine, no dice but its own,
    /// nothing allocated a step.
    /// </summary>
    public sealed class PersonMind
    {
        private PersonSpot _spot;
        private uint _rng;
        private float _timer;
        private bool _outward;          // on the way to WalkTo, not back
        private float _rest;
        private double _fromX, _fromZ;
        private float _hop, _carryX, _carryZ;
        private float _lastX, _lastY, _lastZ;
        private bool _hasLast;
        private float _heading;

        public PersonSpot Spot => _spot;
        public PersonStage Stage { get; private set; }

        /// <summary>Where they are on the course, and how far off their floor (a hop, a somersault).</summary>
        public double X { get; private set; }
        public double Z { get; private set; }
        public float Lift { get; private set; }

        /// <summary>Which way they face, radians from +Z toward +X.</summary>
        public float Yaw { get; private set; }

        /// <summary>How fast they go over the ground (m/s).</summary>
        public float VX { get; private set; }
        public float VZ { get; private set; }

        // For NpcPose
        public float Walk { get; private set; }
        public float Stride { get; private set; }
        public float Sit { get; private set; }
        public float Down { get; private set; }

        /// <summary>The somersault, degrees forward (0 to 360).</summary>
        public float Somersault { get; private set; }

        // Happened during the last Step
        public bool JustHopped { get; private set; }
        public bool JustTouched { get; private set; }
        public bool JustUp { get; private set; }

        /// <summary>At their own activity, sat, stood or walking: free to wave, cheer and talk.</summary>
        public bool AtEase => Stage == PersonStage.Living;

        private bool Walks => _spot.Activity == PersonActivity.Walk || _spot.Activity == PersonActivity.Cross;
        private bool Sits => _spot.Activity == PersonActivity.Sit || _spot.Activity == PersonActivity.Soak;

        /// <summary>Put at a spot, somewhere along their way if they walk.</summary>
        public void Place(in PersonSpot spot)
        {
            _spot = spot;
            _rng = unchecked((uint)spot.Key * 2654435761u) | 1u;
            for (int i = 0; i < 3; i++) Next01();

            Stage = PersonStage.Living;
            X = spot.X;
            Z = spot.Z;
            Yaw = _heading = spot.Yaw;
            Lift = Walk = Stride = Down = Somersault = VX = VZ = 0f;
            Sit = Sits ? 1f : 0f;
            _timer = _rest = 0f;
            _outward = true;
            _hasLast = false;
            JustHopped = JustTouched = JustUp = false;

            if (!Walks) return;
            _outward = Next01() < 0.5f;
            if (spot.Activity == PersonActivity.Walk)
            {
                float along = Next01();
                X += (spot.WalkToX - spot.X) * along;
                Z += (spot.WalkToZ - spot.Z) * along;
                Yaw = Along(out _);
            }
            else
            {
                // At one kerb or the other, looking over
                if (!_outward)
                {
                    X = spot.WalkToX;
                    Z = spot.WalkToZ;
                }
                Yaw = Along(out _);
                _rest = Next01() * 1.5f;
            }
        }

        /// <summary>Knocked over and not on their feet again yet.</summary>
        public bool IsDown => Stage == PersonStage.Tumbling || Stage == PersonStage.Down || Stage == PersonStage.GettingUp;

        public void Step(float dt, in PersonWorld world)
        {
            JustHopped = JustTouched = JustUp = false;
            if (!(dt > 0f)) return;

            double beforeX = X, beforeZ = Z;
            bool touched = Meet(world);
            _timer += dt;

            if (touched && Stage != PersonStage.Tumbling && Stage != PersonStage.Down && _spot.Activity != PersonActivity.Soak)
            {
                Fall(world);
            }
            else if ((Stage == PersonStage.Living || Stage == PersonStage.Returning) && _spot.Activity != PersonActivity.Soak && world.Riding
                && PersonRules.ComingMyWay(world.RiderX, world.RiderZ, world.RiderVX, world.RiderVZ, Sit > 0.5f ? PersonRules.SatHopLead : PersonRules.HopLead,
                    _spot.Story ? PersonRules.StoryHopFromSpeed : PersonRules.HopFromSpeed, out float miss)
                && world.RiderY < 6f)
            {
                Hop(miss, world);
            }

            switch (Stage)
            {
                case PersonStage.Hopping: Hopping(); break;
                case PersonStage.Aside: Asiding(world); break;
                case PersonStage.Tumbling: Tumbling(); break;
                case PersonStage.Down:
                    // Nobody sits about in the road
                    if (_timer >= (_spot.Activity == PersonActivity.Cross ? PersonRules.RoadDownSeconds : PersonRules.DownSeconds)) Enter(PersonStage.GettingUp);
                    break;
                case PersonStage.GettingUp: Rising(); break;
                case PersonStage.Returning: Returning(dt); break;
                default: Living(dt, world); break;
            }

            Ease(dt);
            VX = (float)((X - beforeX) / dt);
            VZ = (float)((Z - beforeZ) / dt);

            // Feet go with the ground they cover
            float covered = MathF.Sqrt(VX * VX + VZ * VZ) * dt;
            if (Stage == PersonStage.Living || Stage == PersonStage.Returning)
            {
                Stride = (Stride + 2f * MathF.PI * covered / (NpcPose.WalkStride * Size)) % (2f * MathF.PI);
            }
        }

        private float Size => PersonLooks.Get(_spot.Look).Size;

        // Did the rider come through since last time?
        private bool Meet(in PersonWorld world)
        {
            // One who has stopped among them is company, not a crash
            float speed2 = world.RiderVX * world.RiderVX + world.RiderVZ * world.RiderVZ;
            bool touched = _hasLast && world.Riding && speed2 > PersonRules.TouchFromSpeed * PersonRules.TouchFromSpeed && PersonRules.Touched(_lastX, _lastY, _lastZ, world.RiderX, world.RiderY, world.RiderZ);
            _lastX = world.RiderX;
            _lastY = world.RiderY;
            _lastZ = world.RiderZ;
            _hasLast = world.Riding;
            return touched;
        }

        private void Enter(PersonStage stage)
        {
            Stage = stage;
            _timer = 0f;
            _fromX = X;
            _fromZ = Z;
        }

        #region Out of the way, and not

        private void Hop(float miss, in PersonWorld world)
        {
            // From where they are, not from where they belong
            float off = (float)(X - PathX());
            _hop = PersonRules.HopAside(miss, _spot.RoomLeft + off, _spot.RoomRight - off);
            _heading = MathF.Atan2(world.RiderX, world.RiderZ);
            Enter(PersonStage.Hopping);
            JustHopped = true;
        }

        private void Hopping()
        {
            float t = PersonRules.Clamp01(_timer / PersonRules.HopSeconds);
            X = _fromX + _hop * PersonRules.Smooth(t);
            Lift = PersonRules.HopHeight * MathF.Sin(MathF.PI * t);
            if (t >= 1f)
            {
                Lift = 0f;
                Enter(PersonStage.Aside);
            }
        }

        private void Asiding(in PersonWorld world)
        {
            // Turns to watch them go by
            _heading = MathF.Atan2(world.RiderX, world.RiderZ);
            if (_timer < PersonRules.AsideSeconds) return;
            Enter(PersonStage.Returning);
        }

        private void Fall(in PersonWorld world)
        {
            float speed = MathF.Sqrt(world.RiderVX * world.RiderVX + world.RiderVZ * world.RiderVZ);
            float ux = speed > 0.5f ? world.RiderVX / speed : 0f, uz = speed > 0.5f ? world.RiderVZ / speed : 1f;

            // On the way the rider goes, a little off to their own side, never into a wall
            float off = (float)(X - PathX());
            float side = world.RiderX <= 0f ? 1f : -1f;
            _carryX = Math.Max(-Math.Max(0f, _spot.RoomLeft + off), Math.Min(Math.Max(0f, _spot.RoomRight - off), ux * PersonRules.TumbleCarry + side * 0.7f));
            _carryZ = _spot.Raised ? 0f : uz * PersonRules.TumbleCarry * 0.6f;
            Yaw = _heading = MathF.Atan2(ux, uz);
            Lift = 0f;
            Enter(PersonStage.Tumbling);
            JustTouched = true;
        }

        /// <summary>
        /// Their own feet go from under them as they walk (the rider had nothing to do with it): over they go on the way they
        /// were going, sit there a moment and get up as after any fall. False unless they are on their feet and walking.
        /// </summary>
        public bool Slip()
        {
            if (Stage != PersonStage.Living && Stage != PersonStage.Returning) return false;
            float speed = MathF.Sqrt(VX * VX + VZ * VZ);
            if (!(speed > 0.2f) || Sit > 0.5f) return false;

            float off = (float)(X - PathX());
            _carryX = Math.Max(-Math.Max(0f, _spot.RoomLeft + off), Math.Min(Math.Max(0f, _spot.RoomRight - off), VX / speed * PersonRules.SlipCarry));
            _carryZ = _spot.Raised ? 0f : VZ / speed * PersonRules.SlipCarry;
            Yaw = _heading = MathF.Atan2(VX, VZ);
            Lift = 0f;
            Enter(PersonStage.Tumbling);
            return true;
        }

        private void Tumbling()
        {
            float t = PersonRules.Clamp01(_timer / MogulRules.TumbleSeconds);
            X = _fromX + _carryX * PersonRules.Smooth(t);
            Z = _fromZ + _carryZ * PersonRules.Smooth(t);
            Lift = MogulRules.TumbleLift(_timer);
            Somersault = MogulRules.TumbleAngle(_timer);
            Down = Math.Max(Down, MogulRules.Curl(_timer));
            if (t < 1f) return;

            Lift = Somersault = 0f;
            Down = 1f;
            Enter(PersonStage.Down);
        }

        private void Rising()
        {
            float t = PersonRules.Clamp01(_timer / PersonRules.RiseSeconds);
            Down = 1f - PersonRules.Smooth(t);
            if (t < 1f) return;
            JustUp = true;
            Enter(PersonStage.Returning);
        }

        private void Returning(float dt)
        {
            double tx = PathX(), tz = PathZ();
            if (!Go(tx, tz, PersonRules.ReturnSpeed, dt)) return;
            if (!Walks) _heading = _spot.Yaw;
            Enter(PersonStage.Living);
        }

        // The nearest place on their way, or their spot
        private double PathX()
        {
            return Walks ? _spot.X + (_spot.WalkToX - _spot.X) * PathShare() : _spot.X;
        }

        private double PathZ()
        {
            return Walks ? _spot.Z + (_spot.WalkToZ - _spot.Z) * PathShare() : _spot.Z;
        }

        private double PathShare()
        {
            double dx = _spot.WalkToX - _spot.X, dz = _spot.WalkToZ - _spot.Z, length2 = dx * dx + dz * dz;
            if (length2 < 1e-6) return 0;
            return Math.Max(0, Math.Min(1, ((X - _spot.X) * dx + (Z - _spot.Z) * dz) / length2));
        }

        #endregion

        #region At ease

        private void Living(float dt, in PersonWorld world)
        {
            if (!Walks) return;

            if (_rest > 0f)
            {
                _rest -= dt;
                if (_rest > 0f) return;
            }

            bool crossing = _spot.Activity == PersonActivity.Cross;
            double tx = _outward ? _spot.WalkToX : _spot.X, tz = _outward ? _spot.WalkToZ : _spot.Z;
            if (crossing && AtKerb() && !MayCross(world))
            {
                // Still a car or a rider: look again in a moment
                _heading = Along(out _);
                _rest = 0.3f;
                return;
            }

            if (!Go(tx, tz, crossing ? PersonRules.CrossSpeed : PersonRules.StrollSpeed, dt)) return;
            _outward = !_outward;
            _rest = PersonRules.RestLeast + (PersonRules.RestMost - PersonRules.RestLeast) * Next01();
            _heading = Along(out _);
        }

        // At the end they set out from
        private bool AtKerb()
        {
            double dx = X - (_outward ? _spot.X : _spot.WalkToX), dz = Z - (_outward ? _spot.Z : _spot.WalkToZ);
            return dx * dx + dz * dz < 0.09;
        }

        private static bool MayCross(in PersonWorld world)
        {
            if (!world.RoadClear) return false;
            return !world.Riding || world.RiderZ > 4f || world.RiderZ < -PersonRules.CrossRiderAhead;
        }

        // The way to the end they are bound for
        private float Along(out float length)
        {
            double tx = _outward ? _spot.WalkToX : _spot.X, tz = _outward ? _spot.WalkToZ : _spot.Z;
            double fx = _outward ? _spot.X : _spot.WalkToX, fz = _outward ? _spot.Z : _spot.WalkToZ;
            length = (float)Math.Sqrt((tx - fx) * (tx - fx) + (tz - fz) * (tz - fz));
            return length > 1e-3f ? (float)Math.Atan2(tx - fx, tz - fz) : _spot.Yaw;
        }

        // One step toward (tx, tz); true once there
        private bool Go(double tx, double tz, float speed, float dt)
        {
            double dx = tx - X, dz = tz - Z, far = Math.Sqrt(dx * dx + dz * dz);
            double step = speed * dt;
            if (far <= step)
            {
                X = tx;
                Z = tz;
                return true;
            }
            _heading = (float)Math.Atan2(dx, dz);
            X += dx / far * step;
            Z += dz / far * step;
            return false;
        }

        #endregion

        // Turning, sitting down and falling into step take a moment
        private void Ease(float dt)
        {
            float turn = PersonRules.Turn(Yaw, _heading);
            if (Stage != PersonStage.Tumbling && Stage != PersonStage.Down) Yaw += turn * (1f - MathF.Exp(-7f * dt));

            bool walking = Stage == PersonStage.Returning || (Stage == PersonStage.Living && Walks && _rest <= 0f);
            Walk = PersonRules.Toward(Walk, walking ? 1f : 0f, dt * 4f);

            bool sitting = Sits && Stage == PersonStage.Living;
            // Up in a flash, down with care; the tumble curls them up on its own
            Sit = Stage == PersonStage.Tumbling || Stage == PersonStage.Down ? 0f : PersonRules.Toward(Sit, sitting ? 1f : 0f, dt * (sitting ? 2f : 6f));
            if (Stage != PersonStage.Tumbling && Stage != PersonStage.Down && Stage != PersonStage.GettingUp) Down = PersonRules.Toward(Down, 0f, dt * 3f);
        }

        /// <summary>One of their own dice, 0 to 1: the same person rolls the same row of numbers.</summary>
        public float Next01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }
    }
}
