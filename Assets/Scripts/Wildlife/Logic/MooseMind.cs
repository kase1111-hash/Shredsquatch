using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>What a moose is doing.</summary>
    public enum MooseState
    {
        Browsing,   // head down in the snow
        Watching,   // head up, following the rider with its eyes
        Warning,    // ears back, snorting and stamping: turn away now
        Charging,   // coming, once and not far
        Leaving,    // running off: it never comes back
        Gone
    }

    /// <summary>What it has to tell after a step (at most one thing).</summary>
    public enum MooseNews
    {
        None,
        Warned,     // a warning begins
        Charged,    // here it comes
        Missed,     // the charge is over and nobody was hit
        GaveUp      // the charge is over because there was nobody left to run at (they fell by themselves)
    }

    /// <summary>What a moose knows of the rider this frame, across the snow.</summary>
    public struct MooseSense
    {
        /// <summary>From the moose to the rider, and the rider's velocity (m, m/s).</summary>
        public float DX, DZ, VX, VZ;

        /// <summary>It may lose its temper now: the rider is on their board and free to steer, and nothing worse is after them.</summary>
        public bool May;

        /// <summary>The rider is down.</summary>
        public bool Down;
    }

    /// <summary>
    /// One moose's temper. It browses, lifts its head and watches the rider come; one whose line leads too near is
    /// warned (MooseLevel.WarnSeconds of snorting and stamping), and whoever has not turned away by then, or stands
    /// too close, is run at: once, over MooseLevel.ChargeLength metres and no further. Whatever comes of it, it then
    /// runs off for good. A rider who turns away in time is only watched. Nothing comes without a whole warning
    /// first. Engine-free.
    /// </summary>
    public sealed class MooseMind
    {
        private float _warned;      // seconds into this warning
        private float _clear;       // seconds the rider's line has led past well wide
        private float _quiet;       // seconds since it was last told that it warns
        private float _charging;    // seconds into the charge
        private bool _letBe;        // this rider was warned and turned away: it only minds what really comes too close now

        public MooseState State { get; private set; } = MooseState.Browsing;

        /// <summary>How far through its warning it is, 0..1 (1: the next wrong move and it comes).</summary>
        public float Temper { get; private set; }

        /// <summary>Metres it has run in its charge.</summary>
        public float Run { get; private set; }

        public void Reset()
        {
            State = MooseState.Browsing;
            Temper = 0f;
            Run = 0f;
            _warned = 0f;
            _clear = 0f;
            _quiet = float.MaxValue;
            _charging = 0f;
            _letBe = false;
        }

        /// <summary>One step of dt seconds. ran: metres it moved since the last one (only counted while it charges).</summary>
        public MooseNews Sense(float dt, in MooseSense s, MooseLevel level, float ran)
        {
            if (State == MooseState.Leaving || State == MooseState.Gone) return MooseNews.None;
            if (_quiet < 1000f) _quiet += dt;

            float distance = MathF.Sqrt(s.DX * s.DX + s.DZ * s.DZ), speed = MathF.Sqrt(s.VX * s.VX + s.VZ * s.VZ);
            if (!(distance < 1e6f) || !(speed < 1e4f)) return MooseNews.None;
            float pass = MooseRules.Passing(s.DX, s.DZ, s.VX, s.VZ, out float seconds);

            switch (State)
            {
                case MooseState.Charging:
                    return Charge(dt, s, level, ran, distance, speed, seconds);
                case MooseState.Warning:
                    return Warn(dt, s, level, distance, speed, pass, seconds);
                default:
                    return Watch(dt, s, level, distance, speed, pass, seconds);
            }
        }

        /// <summary>
        /// Hit by a throw, one that landed close by, somebody bumped into, a tree run into, a slip: it has had enough and
        /// goes. False when it was going already.
        /// </summary>
        public bool Leave()
        {
            if (State == MooseState.Leaving || State == MooseState.Gone) return false;
            State = MooseState.Leaving;
            Temper = 0f;
            return true;
        }

        public void Go()
        {
            State = MooseState.Gone;
            Temper = 0f;
        }

        private MooseNews Watch(float dt, in MooseSense s, MooseLevel level, float distance, float speed, float pass, float seconds)
        {
            Temper = 0f;
            if (State == MooseState.Browsing)
            {
                if (distance > MooseRules.WatchRange && distance > MooseRules.WarnRange(level, speed)) return MooseNews.None;
                State = MooseState.Watching;
            }

            if (s.May && Bothers(level, distance, speed, pass, seconds))
            {
                State = MooseState.Warning;
                _warned = 0f;
                _clear = 0f;
                if (_quiet < 2f) return MooseNews.None;     // it only just snorted at them
                _quiet = 0f;
                return MooseNews.Warned;
            }

            if (distance > MooseRules.CalmRange && seconds <= 0f && speed > MooseRules.Standing) State = MooseState.Browsing;
            return MooseNews.None;
        }

        // Near enough for its speed, and either on a line that leads past close or close already
        private bool Bothers(MooseLevel level, float distance, float speed, float pass, float seconds)
        {
            if (distance <= level.TooClose * MooseRules.TurnedAway && (seconds > 0f || speed < MooseRules.Standing)) return true;
            return seconds > 0f && pass <= (_letBe ? level.TooClose : MooseRules.WarnPass) && distance <= MooseRules.WarnRange(level, speed);
        }

        private MooseNews Warn(float dt, in MooseSense s, MooseLevel level, float distance, float speed, float pass, float seconds)
        {
            _warned += dt;
            Temper = Math.Min(1f, _warned / level.WarnSeconds);

            // Turned away, gone by, or suddenly nobody to be cross with
            bool standing = speed < MooseRules.Standing;
            bool away = !s.May || (standing ? distance > level.TooClose * MooseRules.TurnedAway * 1.2f
                : seconds <= 0f || pass > level.TooClose * MooseRules.TurnedAway);
            _clear = away ? _clear + dt : 0f;
            if (!s.May || (_clear >= MooseRules.TurnedAwaySeconds && (Temper >= 1f || seconds <= 0f || pass > MooseRules.WarnPass)))
            {
                State = MooseState.Watching;
                Temper = 0f;
                _letBe = true;
                return MooseNews.None;
            }

            if (Temper < 1f || away) return MooseNews.None;

            bool coming = seconds > 0f && pass <= level.TooClose
                && distance <= speed * level.LaunchSeconds + 0.5f * level.ChargeLength;
            if (!coming && distance > level.TooClose) return MooseNews.None;

            State = MooseState.Charging;
            _charging = 0f;
            Run = 0f;
            return MooseNews.Charged;
        }

        private MooseNews Charge(float dt, in MooseSense s, MooseLevel level, float ran, float distance, float speed, float seconds)
        {
            _charging += dt;
            Run += Math.Max(0f, ran);
            if (s.Down)
            {
                Leave();
                return MooseNews.GaveUp;
            }

            // Out of breath, or the rider is by
            bool by = speed > MooseRules.Standing && seconds <= 0f && distance > MooseRules.MissedBy && _charging > 0.25f;
            if (Run < level.ChargeLength && _charging < MooseRules.ChargeMost && !by) return MooseNews.None;
            Leave();
            return MooseNews.Missed;
        }
    }
}
