using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>What happened to a rabbit during one step of its brain (several may happen at once).</summary>
    [Flags]
    public enum RabbitSignal
    {
        None = 0,
        Alerted = 1,    // it sat up (once per rabbit)
        Dashed = 2,     // off it goes, in front of the rider
        Bolted = 4,     // it turned off to one side
        Dived = 8,      // nose first into the snow: its last hop has begun
        Left = 16       // gone: put it away
    }

    /// <summary>
    /// What a rabbit can tell of the world this step. Places are from the rider to the rabbit,
    /// in metres across the snow along the world's x (east) and z (down the slope), so a move of
    /// the world's origin changes nothing here.
    /// </summary>
    public struct RabbitSenses
    {
        /// <summary>From the rider to the rabbit.</summary>
        public float OffsetX;
        public float OffsetZ;

        /// <summary>The rider's velocity across the snow now, not smoothed: a rabbit that lags is run over.</summary>
        public float RiderX;
        public float RiderZ;

        /// <summary>The rider is down, or the run is over: nobody to run in front of.</summary>
        public bool RiderDown;

        /// <summary>The rider is on a rail: no rabbit starts now (one already running carries on beside it).</summary>
        public bool RiderHeld;

        /// <summary>Seconds the rider has been in the air (0 on the snow).</summary>
        public float RiderAir;

        /// <summary>Metres to the Sasquatch (MaxValue while it is not out).</summary>
        public float SasquatchDistance;

        /// <summary>Something solid is close ahead the way it runs; to the left or the right of the rider's line there is no room.</summary>
        public bool Blocked;
        public bool LeftBlocked;
        public bool RightBlocked;

        /// <summary>The open snow ends just ahead.</summary>
        public bool SnowEnds;

        /// <summary>Nobody could see it vanish now.</summary>
        public bool Unseen;

        /// <summary>The side the last of its group shot off to: -1 left, 1 right, 0 none yet.</summary>
        public int TakenSide;
    }

    /// <summary>
    /// One rabbit's mind and its running, as plain numbers in the rider's frame: how far ahead of
    /// the board it is, and how far to one side of the rider's line (+ right). It sits until the
    /// board is near, sits up, dashes out in front, holds a few metres' lead whatever the rider's
    /// speed while it swings from side to side, then turns hard aside and dives into the snow.
    /// Its velocity (VelocityX, VelocityZ) is its own: the owner moves it by that and puts it on
    /// the snow. Everything it rolls comes from its seed.
    /// </summary>
    public sealed class RabbitBrain
    {
        private uint _random = 1u;
        private float _delay;
        private float _groupDelay;
        private float _followGap;
        private float _leadSeconds;

        private float _lineX;
        private float _lineZ = 1f;
        private bool _hasLine;

        private bool _going;
        private float _goIn;
        private float _ledFor;
        private float _stoppedFor;
        private int _laneSide = 1;
        private int _zig = 1;
        private float _zigLeft;
        private int _dodgeSide;
        private float _dodgeLeft;
        private float _runStraight;

        /// <summary>What it is doing (Gone until Start).</summary>
        public RabbitState State { get; private set; } = RabbitState.Gone;

        /// <summary>Seconds since it started doing it.</summary>
        public float StateTime { get; private set; }

        /// <summary>Its velocity across the snow, m/s.</summary>
        public float VelocityX { get; private set; }
        public float VelocityZ { get; private set; }

        public float Speed => MathF.Sqrt(VelocityX * VelocityX + VelocityZ * VelocityZ);

        /// <summary>How far ahead of the rider it is along the rider's line, and how far to its right.</summary>
        public float Ahead { get; private set; }
        public float Aside { get; private set; }

        /// <summary>The side it shot off to: -1 left, 1 right, 0 not yet.</summary>
        public int BoltSide { get; private set; }

        /// <summary>How long it means to run ahead, seconds.</summary>
        public float LeadSeconds => _leadSeconds;

        /// <summary>How far through its dive it is, 0..1.</summary>
        public float Dive => State == RabbitState.Diving ? Math.Clamp(StateTime / RabbitRules.DiveSeconds, 0f, 1f) : 0f;

        /// <summary>
        /// Out on the snow, sitting. index is its place in its group (0 runs first), delay how
        /// long after the group's cue it goes and groupDelay the longest of those (they all hear
        /// the board early enough for the last to get away), leadSeconds how long it runs ahead.
        /// </summary>
        public void Start(uint seed, int index = 0, float delay = 0f, float groupDelay = 0f, float leadSeconds = 3.4f)
        {
            _random = seed != 0u ? seed : 1u;
            _delay = Math.Max(0f, delay);
            _groupDelay = Math.Max(_delay, groupDelay);
            _followGap = Math.Max(0, index) * RabbitRules.FollowGap;
            _leadSeconds = Math.Max(0f, leadSeconds);

            _lineX = 0f;
            _lineZ = 1f;
            _hasLine = false;
            _going = false;
            _goIn = 0f;
            _ledFor = 0f;
            _stoppedFor = 0f;
            _laneSide = 1;
            _zig = Next() < 0.5f ? -1 : 1;
            _zigLeft = 0f;
            _dodgeSide = 0;
            _dodgeLeft = 0f;
            _runStraight = 0f;
            VelocityX = 0f;
            VelocityZ = 0f;
            Ahead = 0f;
            Aside = 0f;
            BoltSide = 0;
            Enter(RabbitState.Sitting);
        }

        /// <summary>Off the slope: nothing more happens until the next Start.</summary>
        public void Leave()
        {
            VelocityX = 0f;
            VelocityZ = 0f;
            Enter(RabbitState.Gone);
        }

        /// <summary>One frame: read the rider, decide, and change its velocity. dt in seconds.</summary>
        public RabbitSignal Step(float dt, in RabbitSenses senses)
        {
            if (State == RabbitState.Gone || !(dt > 0f)) return RabbitSignal.None;
            StateTime += dt;

            float speed = MathF.Sqrt(senses.RiderX * senses.RiderX + senses.RiderZ * senses.RiderZ);
            if (!(speed < 1000f)) speed = 0f;
            FollowLine(dt, senses, speed);

            switch (State)
            {
                case RabbitState.Sitting:
                case RabbitState.Alert:
                    return Wait(dt, senses, speed);
                case RabbitState.Leading:
                    return Lead(dt, senses, speed);
                case RabbitState.Bolting:
                    return Run(dt, senses, speed);
                default:
                    return Plunge(dt);
            }
        }

        /// <summary>
        /// Scared off now (a throw, the rider too close, a script): it shoots aside from wherever
        /// it is. None when it is already going or gone.
        /// </summary>
        public RabbitSignal Bolt(int takenSide = 0)
        {
            if (State >= RabbitState.Bolting) return RabbitSignal.None;

            BoltSide = PickSide(new RabbitSenses { TakenSide = takenSide });
            Enter(RabbitState.Bolting);
            return RabbitSignal.Bolted;
        }

        /// <summary>Whether the hop starting now is a binky (rolled).</summary>
        public bool RollBinky()
        {
            return State == RabbitState.Leading && Next() < RabbitRules.BinkyChance;
        }

        #region What it does

        private RabbitSignal Wait(float dt, in RabbitSenses senses, float speed)
        {
            if (senses.SasquatchDistance <= RabbitRules.SasquatchRange) return BoltNow(senses);
            if (senses.RiderDown) return RabbitSignal.None;

            float distance = MathF.Sqrt(senses.OffsetX * senses.OffsetX + senses.OffsetZ * senses.OffsetZ);
            bool creeping = speed < RabbitRules.CreepSpeed;
            float goAt = RabbitRules.Trigger(speed) + speed * _groupDelay;
            float alertAt = Math.Max(RabbitRules.AlertAt(speed), goAt + 0.35f * speed);
            bool near = creeping
                ? distance <= RabbitRules.AlertAt(speed)
                : Ahead > 0f && Ahead <= alertAt && MathF.Abs(Aside) <= 1.5f * RabbitRules.SideReach;

            RabbitSignal signal = RabbitSignal.None;
            if (State == RabbitState.Sitting && near)
            {
                Enter(RabbitState.Alert);
                signal |= RabbitSignal.Alerted;
            }

            // Right on top of it: no time to think, off to the side
            if (distance <= (creeping ? RabbitRules.CreepRange : RabbitRules.TooClose)) return signal | BoltNow(senses);

            if (_going)
            {
                _goIn -= dt;
                if (_goIn > 0f) return signal;

                Enter(RabbitState.Leading);
                _laneSide = Aside >= 0f ? 1 : -1;
                _zigLeft = Range(RabbitRules.ZigMin, RabbitRules.ZigMax);
                return signal | RabbitSignal.Dashed;
            }

            // Only from in front: level with the rider there is nothing to run ahead of
            float reach = Math.Min(RabbitRules.SideReach, 1.2f * Ahead + 6f);
            if (!creeping && !senses.RiderHeld && Ahead > RabbitRules.TooClose && Ahead <= goAt && MathF.Abs(Aside) <= reach)
            {
                _going = true;
                _goIn = RabbitRules.ReactSeconds + _delay;
            }
            return signal;
        }

        // In front of the rider: hold the gap, swing from side to side, and be off when it is time
        private RabbitSignal Lead(float dt, in RabbitSenses senses, float speed)
        {
            float want = RabbitRules.Gap(speed) + _followGap;
            if (Ahead < want + 6f && MathF.Abs(Aside) < 6f) _ledFor += dt;
            _stoppedFor = speed < RabbitRules.CreepSpeed ? _stoppedFor + dt : 0f;
            if (_dodgeLeft > 0f) _dodgeLeft -= dt;

            if (_ledFor >= _leadSeconds || StateTime >= RabbitRules.LeadMost || senses.RiderDown || senses.SnowEnds
                || Ahead < RabbitRules.TooClose || Ahead > 110f
                || _stoppedFor >= RabbitRules.StoppedSeconds || senses.RiderAir > RabbitRules.AirSeconds
                || senses.SasquatchDistance <= RabbitRules.SasquatchRange
                || (_ledFor > 0f && TurnedAway(senses, speed)))
            {
                return BoltNow(senses);
            }

            if (senses.Blocked && !Dodge(senses)) return BoltNow(senses);

            _zigLeft -= dt;
            if (_zigLeft <= 0f)
            {
                _zig = -_zig;
                _zigLeft = Range(RabbitRules.ZigMin, RabbitRules.ZigMax);
            }

            float lane = _dodgeLeft > 0f
                ? Aside + _dodgeSide * RabbitRules.DodgeWidth
                : _laneSide * RabbitRules.Lane + _zig * RabbitRules.ZigZag;

            // Waiting for the rider to come up it still bounds along, a third of the rider's pace at least
            float along = Math.Max(speed + 2.6f * (want - Ahead), 0.3f * speed);
            float across = Math.Clamp(3f * (lane - Aside), -14f, 14f);
            float top = Math.Min(RabbitRules.TopSpeed, Math.Max(12f, speed + 10f));
            Push(dt, along, across, top, _dodgeLeft > 0f ? RabbitRules.BoltAccel : RabbitRules.LeadAccel);
            return RabbitSignal.None;
        }

        // Off to the side. It draws ahead of the board until it is well clear of the rider's line:
        // falling back at once would bring it under a rider who carves the same way
        private RabbitSignal Run(float dt, in RabbitSenses senses, float speed)
        {
            if (StateTime >= RabbitRules.BoltUnseenSeconds && senses.Unseen) return LeaveNow();

            float distance = MathF.Sqrt(senses.OffsetX * senses.OffsetX + senses.OffsetZ * senses.OffsetZ);
            bool far = StateTime >= RabbitRules.BoltUnseenSeconds && distance > RabbitRules.BoltFar;

            // Something solid in its way: along it a moment, and down a hole when that does not help
            if (_runStraight > 0f) _runStraight -= dt;
            bool stuck = false;
            if (senses.Blocked)
            {
                if (_runStraight <= 0f && StateTime < 0.6f) _runStraight = 0.25f;
                else if (StateTime >= 0.5f) stuck = true;
            }
            if (far || stuck || StateTime >= RabbitRules.BoltSeconds)
            {
                Enter(RabbitState.Diving);
                return RabbitSignal.Dived;
            }

            bool clear = Aside * BoltSide >= RabbitRules.ClearAside;
            float along = clear ? 0.95f * speed : speed + 3f;
            float across = BoltSide * Math.Max(15f, 0.55f * speed);
            if (_runStraight > 0f)
            {
                along = speed + 3f;
                across *= 0.1f;
            }
            Push(dt, along, across, RabbitRules.TopSpeed + 4f, RabbitRules.BoltAccel);
            return RabbitSignal.None;
        }

        private RabbitSignal Plunge(float dt)
        {
            if (StateTime >= RabbitRules.DiveSeconds) return LeaveNow();

            // Down to a last short hop, the way it was going
            float speed = Speed;
            float slower = Math.Max(Math.Min(speed, RabbitRules.DiveSpeed), speed - 130f * dt);
            float keep = speed > 1e-3f ? slower / speed : 0f;
            VelocityX *= keep;
            VelocityZ *= keep;
            return RabbitSignal.None;
        }

        #endregion

        // The rider's line: the way it has been going for the last third of a second or so
        private void FollowLine(float dt, in RabbitSenses senses, float speed)
        {
            if (speed > 1f)
            {
                float x = senses.RiderX / speed;
                float z = senses.RiderZ / speed;
                if (!_hasLine)
                {
                    _lineX = x;
                    _lineZ = z;
                    _hasLine = true;
                }
                else
                {
                    float k = 1f - MathF.Exp(-dt / RabbitRules.LineSeconds);
                    float nx = _lineX + (x - _lineX) * k;
                    float nz = _lineZ + (z - _lineZ) * k;
                    float length = MathF.Sqrt(nx * nx + nz * nz);
                    if (length > 0.05f)
                    {
                        _lineX = nx / length;
                        _lineZ = nz / length;
                    }
                    else
                    {
                        _lineX = x;
                        _lineZ = z;
                    }
                }
            }

            Ahead = senses.OffsetX * _lineX + senses.OffsetZ * _lineZ;
            Aside = senses.OffsetX * _lineZ - senses.OffsetZ * _lineX;
        }

        // Round whatever is ahead: the side with room, the other one after a second thing. False: no way round
        private bool Dodge(in RabbitSenses senses)
        {
            if (senses.LeftBlocked && senses.RightBlocked) return false;

            bool again = _dodgeLeft > 0f;
            int side = senses.LeftBlocked ? 1 : senses.RightBlocked ? -1 : again ? _dodgeSide : Aside > 0f ? -1 : 1;
            if (again && side != _dodgeSide) return false;

            _dodgeSide = side;
            _dodgeLeft = RabbitRules.DodgeSeconds;
            _laneSide = side;
            return true;
        }

        private bool TurnedAway(in RabbitSenses senses, float speed)
        {
            if (speed < RabbitRules.CreepSpeed) return false;
            float distance = MathF.Sqrt(senses.OffsetX * senses.OffsetX + senses.OffsetZ * senses.OffsetZ);
            float toward = (senses.OffsetX * senses.RiderX + senses.OffsetZ * senses.RiderZ) / (speed * Math.Max(distance, 0.1f));
            return toward < MathF.Cos(RabbitRules.TurnedAwayDegrees * MathF.PI / 180f);
        }

        private RabbitSignal BoltNow(in RabbitSenses senses)
        {
            BoltSide = PickSide(senses);
            Enter(RabbitState.Bolting);
            return RabbitSignal.Bolted;
        }

        private RabbitSignal LeaveNow()
        {
            Leave();
            return RabbitSignal.Left;
        }

        // Where it is already aside, on out that way; near the rider's line, the side the rider
        // is turning away from; a second rabbit takes the other side from the first; and never
        // the side with no room while the other has some
        private int PickSide(in RabbitSenses senses)
        {
            int side = Aside >= 0f ? 1 : -1;
            if (MathF.Abs(Aside) < RabbitRules.NearLine)
            {
                // Which way the board points now, against the smoothed line: + turning right
                float turning = senses.RiderX * _lineZ - senses.RiderZ * _lineX;
                if (MathF.Abs(turning) > 0.5f) side = turning > 0f ? -1 : 1;
            }
            if (senses.TakenSide != 0 && MathF.Abs(Aside) < RabbitRules.ClearAside) side = -senses.TakenSide;
            if (senses.LeftBlocked != senses.RightBlocked) side = senses.LeftBlocked ? 1 : -1;
            return side;
        }

        // Its velocity toward along the rider's line and across it, no faster than top, changing by accel at most
        private void Push(float dt, float along, float across, float top, float accel)
        {
            float x = _lineX * along + _lineZ * across;
            float z = _lineZ * along - _lineX * across;
            float want = MathF.Sqrt(x * x + z * z);
            if (want > top)
            {
                x *= top / want;
                z *= top / want;
            }

            float dx = x - VelocityX;
            float dz = z - VelocityZ;
            float change = MathF.Sqrt(dx * dx + dz * dz);
            float step = accel * dt;
            if (change > step)
            {
                dx *= step / change;
                dz *= step / change;
            }
            VelocityX += dx;
            VelocityZ += dz;
        }

        private void Enter(RabbitState state)
        {
            State = state;
            StateTime = 0f;
        }

        private float Range(float from, float to)
        {
            return from + (to - from) * Next();
        }

        // xorshift32: the same seed, the same rabbit
        private float Next()
        {
            uint x = _random;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _random = x;
            return (x >> 8) * (1f / 16777216f);
        }
    }
}
