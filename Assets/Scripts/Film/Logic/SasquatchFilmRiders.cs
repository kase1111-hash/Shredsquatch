using System;

namespace Shredsquatch.Film
{
    /// <summary>
    /// The two of them riding: the Sasquatch and its friend, down one line together, doing what the
    /// timetable says. Where they are, how fast and which way they lean come from here, in steps of one length
    /// whatever the frame rate; how high they are comes from the snow (SasquatchFilmFlight).
    ///
    /// The Sasquatch weaves down the line on a wave tied to the metres it goes; its friend rides the same
    /// wave beside it, or the opposite one when they braid. Crossing over only ever happens with one of them well
    /// ahead, so they never ride through each other. Engine-free, nothing allocated once it is made.
    /// </summary>
    public sealed class SasquatchFilmRiders
    {
        public const int Sasquatch = 0, Friend = 1;

        public const double StepSeconds = 1.0 / 120;

        /// <summary>m/s: riding along, and tucked right down.</summary>
        public const double CruiseSpeed = 13.5, RaceSpeed = 18;

        /// <summary>Metres between them side by side, and when their hands meet.</summary>
        public const double SideBySide = 3.8, HighFiveGap = 1.75;

        /// <summary>One must be this far ahead before their lines may cross (m).</summary>
        public const double CrossingLead = 3.4;

        /// <summary>Seconds of a snowball's flight.</summary>
        public const double BallSeconds = 0.6;

        /// <summary>Seconds into a throw that the ball leaves the hand.</summary>
        public const double ReleaseSeconds = 0.62;

        // Phases of a fall (s)
        private const double WobbleSeconds = 0.9, TumbleSeconds = 1.05, SitSeconds = 3.1, GetUpSeconds = 1.25;

        private const double Gravity = 9.81;
        private const double LeanRate = 9, MostLean = 44;

        private struct Body
        {
            public double Z, U, Speed, Heading, Lean;
        }

        private struct Trick
        {
            public double At, Air;              // seconds into the beat it takes off, and how long it means to be up
            public double Spin, Flip;           // degrees by the time it is down
            public SasquatchFilmGrab Grab;
        }

        private readonly SasquatchFilmScript _script;
        private readonly SasquatchFilmRider[] _shown = new SasquatchFilmRider[2];
        private readonly Body[] _now = new Body[2], _was = new Body[2];
        private readonly Trick[,] _tricks = new Trick[2, 4];
        private readonly int[] _trickCount = new int[2];
        private readonly double[] _push = new double[2];
        private readonly bool[] _pushed = new bool[8];

        private SasquatchFilmTurn _turn;
        private double _left;                   // of a step not taken yet (s)
        private double _phase;                  // of the wave, radians
        private double _beatTime = -1, _rest;   // -1: riding along until the rest is over
        private double _side = 1, _sideTarget = 1;
        private double _amp = 2.4, _wave = 48, _gap = SideBySide, _opposite;
        private SasquatchFilmEase _lead, _speed;
        private double _end;
        private int _fallen = -1;               // who is down
        private double _fallTime;

        public SasquatchFilmRiders(int seed)
        {
            _script = new SasquatchFilmScript(seed);
            Begin(_script.Next());
        }

        public SasquatchFilmBeat Beat => _beatTime >= 0 ? _turn.Beat : SasquatchFilmBeat.Cruise;

        /// <summary>Seconds into the beat, 0 while they ride along between two.</summary>
        public double BeatTime => Math.Max(0, _beatTime);

        /// <summary>Whose beat it is, where only one of them can have it.</summary>
        public int Whose => _turn.Buddys ? Friend : Sasquatch;

        /// <summary>The one that lies in the snow, or -1.</summary>
        public int Fallen => _fallen;

        /// <summary>What comes next does not fit on what is left of the reel: time for another.</summary>
        public bool WantsCut { get; private set; }

        /// <summary>True for the frame their hands meet.</summary>
        public bool Clapped { get; private set; }

        /// <summary>The snowball: on its way when 0 to 1, and how far along; below 0 there is none in the air.</summary>
        public double Ball { get; private set; } = -1;

        /// <summary>True for the frame it leaves the hand, and the one it bursts.</summary>
        public bool BallThrown { get; private set; }
        public bool BallBurst { get; private set; }

        /// <summary>One of them, as it is now.</summary>
        public SasquatchFilmRider Rider(int who) => _shown[who];

        /// <summary>m/s straight up that one of them has just pushed off with, or 0. Asked once a frame, after Step.</summary>
        public double TakePush(int who)
        {
            double push = _push[who];
            _push[who] = 0;
            return push;
        }

        /// <summary>
        /// Put them at the top of another reel, already riding: whatever they were at they have finished. end
        /// is the last course z they may ride to.
        /// </summary>
        public void Place(double z, double end)
        {
            _end = end;
            WantsCut = false;
            if (_beatTime >= 0) Next();
            _rest = Math.Max(_rest, 1.6);
            _fallen = -1;
            Ball = -1;
            _side = _sideTarget;
            _opposite = 0;
            _gap = SideBySide;
            _amp = 2.4;
            _wave = 48;
            _lead = new SasquatchFilmEase(0.6);
            _speed = new SasquatchFilmEase(CruiseSpeed);
            for (int who = 0; who < 2; who++)
            {
                _push[who] = 0;
                _now[who] = new Body { Z = z + (who == Friend ? _lead.Value : 0), Speed = CruiseSpeed };
                _now[who].U = Across(who);
                _was[who] = _now[who];
            }
            Show(1);
        }

        /// <summary>The reel ends sooner than was thought.</summary>
        public void EndAt(double end) => _end = Math.Min(_end, end);

        /// <summary>Metres of the reel left ahead of whoever is ahead.</summary>
        public double Remaining => _end - Math.Max(_now[0].Z, _now[1].Z);

        public void Step(double dt)
        {
            Clapped = BallThrown = BallBurst = false;
            _left += Math.Max(0, dt);
            while (_left >= StepSeconds)
            {
                _left -= StepSeconds;
                _was[0] = _now[0];
                _was[1] = _now[1];
                One(StepSeconds);
            }
            Show(_left / StepSeconds);
        }

        #region The timetable

        private void Begin(in SasquatchFilmTurn turn)
        {
            _turn = turn;
            _beatTime = -1;
            _rest = turn.Rest;
        }

        private void Next()
        {
            _fallen = -1;
            Begin(_script.Next());
        }

        /// <summary>Seconds a beat takes.</summary>
        public static double SecondsOf(SasquatchFilmBeat beat)
        {
            switch (beat)
            {
                case SasquatchFilmBeat.Carve: return 9;
                case SasquatchFilmBeat.Braid: return 13;
                case SasquatchFilmBeat.HighFive: return 6.4;
                case SasquatchFilmBeat.Hops: return 6;
                case SasquatchFilmBeat.Grabs: return 6.4;
                case SasquatchFilmBeat.Spin: return 5;
                case SasquatchFilmBeat.Flip: return 5.8;
                case SasquatchFilmBeat.Race: return 6.5;
                case SasquatchFilmBeat.Wave: return 5.2;
                case SasquatchFilmBeat.Howl: return 4.6;
                case SasquatchFilmBeat.FistPump: return 3.6;
                case SasquatchFilmBeat.Wiggle: return 5.6;
                case SasquatchFilmBeat.Snowball: return 6.4;
                case SasquatchFilmBeat.Tumble: return WobbleSeconds + TumbleSeconds + SitSeconds + GetUpSeconds + 2.6;
                default: return 0;
            }
        }

        /// <summary>Metres it may take, with some to spare.</summary>
        public static double MetresOf(SasquatchFilmBeat beat)
        {
            switch (beat)
            {
                case SasquatchFilmBeat.Tumble: return 105;
                case SasquatchFilmBeat.Race: return 130;
                default: return SecondsOf(beat) * CruiseSpeed * 1.08;
            }
        }

        private void Clock(double dt)
        {
            if (_beatTime < 0)
            {
                _rest -= dt;

                // No room for it: it waits for the next reel
                if (Remaining < RoomNeeded()) WantsCut = true;
                if (_rest > 0 || WantsCut) return;

                // Hands meet on the Sasquatch's right, where it faces: the other one goes round there first
                if (NeedsFriendOnTheRight(_turn.Beat) && _side < 0.95)
                {
                    _sideTarget = 1;
                    return;
                }
                StartBeat();
                return;
            }

            _beatTime += dt;
            if (_beatTime < SecondsOf(_turn.Beat)) return;
            Next();
        }

        // What is left of the rest, going round to the other side if it has to, and the beat itself
        private double RoomNeeded()
        {
            double round = NeedsFriendOnTheRight(_turn.Beat) && _side < 0.95 ? 45 : 0;
            return MetresOf(_turn.Beat) + Math.Max(0, _rest) * CruiseSpeed * 1.05 + round;
        }

        private static bool NeedsFriendOnTheRight(SasquatchFilmBeat beat)
        {
            return beat == SasquatchFilmBeat.HighFive || beat == SasquatchFilmBeat.Snowball || beat == SasquatchFilmBeat.Tumble;
        }

        private void StartBeat()
        {
            _beatTime = 0;
            _trickCount[0] = _trickCount[1] = 0;
            for (int i = 0; i < _pushed.Length; i++) _pushed[i] = false;
            int first = Whose, other = 1 - first;
            switch (_turn.Beat)
            {
                case SasquatchFilmBeat.Hops:
                    // Leapfrog without the frog: up, down, up, down
                    Plan(first, 0.5, 0.85);
                    Plan(other, 1.25, 0.85);
                    Plan(first, 2.6, 0.95);
                    Plan(other, 3.35, 0.95);
                    break;
                case SasquatchFilmBeat.Grabs:
                    var one = (SasquatchFilmGrab)(1 + (int)(_turn.Roll * 2.999));
                    var two = (SasquatchFilmGrab)(1 + ((int)one % 3));
                    Plan(first, 0.6, 1.45, grab: one);
                    Plan(other, 0.75, 1.45, grab: one);
                    Plan(first, 3.5, 1.6, grab: two);
                    Plan(other, 3.5, 1.6, grab: two);
                    break;
                case SasquatchFilmBeat.Spin:
                    // Round towards each other: like a pair of cogs
                    double turn = _turn.Roll < 0.5 ? 360 : -360;
                    Plan(first, 0.8, 1.5, turn);
                    Plan(other, _turn.Roll < 0.25 || _turn.Roll > 0.75 ? 0.8 : 1.2, 1.5, -turn);
                    break;
                case SasquatchFilmBeat.Flip:
                    Plan(first, 0.8, 1.7, flip: 360);
                    break;
            }
        }

        private void Plan(int who, double at, double air, double spin = 0, double flip = 0, SasquatchFilmGrab grab = SasquatchFilmGrab.None)
        {
            _tricks[who, _trickCount[who]++] = new Trick { At = at, Air = air, Spin = spin, Flip = flip, Grab = grab };
        }

        #endregion

        #region Where they go

        private void One(double dt)
        {
            Clock(dt);
            double t = _beatTime;
            bool on = t >= 0;
            SasquatchFilmBeat beat = Beat;

            // How they ride: the wave, the room between them, who is ahead, how fast
            double amp = 2.4, wave = 48, gap = SideBySide, lead = 0.5, speed = CruiseSpeed, opposite = 0;
            switch (beat)
            {
                case SasquatchFilmBeat.Carve: amp = 3.4; wave = 57; gap = 3.6; lead = 0; break;
                case SasquatchFilmBeat.Braid:
                    // Apart again in time for whatever comes next
                    if (t < SecondsOf(beat) - 3.6)
                    {
                        amp = 3; wave = 54; gap = 0; opposite = 1;
                    }
                    lead = CrossingLead + 0.6;
                    break;
                case SasquatchFilmBeat.HighFive: amp = 0.35; wave = 60; lead = 0; gap = t < 3.7 ? HighFiveGap : SideBySide; break;
                case SasquatchFilmBeat.Hops:
                case SasquatchFilmBeat.Grabs:
                case SasquatchFilmBeat.Spin:
                case SasquatchFilmBeat.Flip: amp = 0.6; wave = 60; gap = 4.2; lead = 0.3; break;
                case SasquatchFilmBeat.Race:
                    amp = 0.4; wave = 70; gap = 3.4; speed = RaceSpeed;
                    // Neck and neck, one by a nose, the other by a nose
                    lead = 1.6 * Math.Sin(t * 1.5) * (_turn.Buddys ? 1 : -1);
                    break;
                case SasquatchFilmBeat.Wave: amp = 1; lead = 0; break;
                case SasquatchFilmBeat.Howl: amp = 0.8; lead = 0; break;
                case SasquatchFilmBeat.FistPump: amp = 1.4; lead = 0; break;
                case SasquatchFilmBeat.Wiggle: amp = 0.9; wave = 26; lead = 0.8; break;
                case SasquatchFilmBeat.Snowball:
                    amp = 0.7; gap = 4.2;
                    // The one that throws has the other in front of it
                    lead = _turn.Buddys ? -2 : 2.2;
                    break;
                case SasquatchFilmBeat.Tumble: amp = 0.3; gap = 4.4; lead = 0; break;
            }

            // Now and then they change sides on the way
            if (!on && !NeedsFriendOnTheRight(_turn.Beat) && _turn.Roll > 0.55) _sideTarget = _turn.Roll > 0.78 ? 1 : -1;
            bool changing = Math.Abs(_side - _sideTarget) > 0.02;
            bool crossed = _opposite > 0.06 || (_gap < 2.4 && opposite > 0) || (_gap < 2.4 && beat != SasquatchFilmBeat.HighFive && !Beside());
            if (changing || crossed || opposite > 0) lead = CrossingLead + 0.6;

            // It is always the friend that goes ahead for it
            bool clear = _now[Friend].Z - _now[Sasquatch].Z > CrossingLead;
            double pace = dt * Math.Min(1.4, _now[Sasquatch].Speed / CruiseSpeed);
            _amp = SasquatchFilmEase.Toward(_amp, amp, 1.1, pace);
            _wave = SasquatchFilmEase.Toward(_wave, wave, 0.8, pace);
            bool narrowing = gap < 2.4 && opposite > 0;
            if (!narrowing || clear) _gap = SasquatchFilmEase.Toward(_gap, gap, gap < 2.4 && opposite == 0 ? 2 : 1.5, pace);
            if (opposite <= _opposite || clear)
            {
                double left = opposite - _opposite;
                _opposite += Math.Sign(left) * Math.Min(Math.Abs(left), pace / 3.1);
            }
            if (changing && clear)
            {
                double left = _sideTarget - _side;
                _side += Math.Sign(left) * Math.Min(Math.Abs(left), pace / 1.3);
            }

            _speed.Step(speed, 1.6, dt);
            _lead.Step(lead, 2.1, dt);
            Drive(dt);

            _phase += 2 * Math.PI / _wave * _now[Sasquatch].Speed * dt;
            if (_phase > 2 * Math.PI) _phase -= 2 * Math.PI;
            for (int who = 0; who < 2; who++) Steer(who, dt);
            if (on) Events(t, dt);
        }

        // Side by side with the same turns: they may be close
        private bool Beside() => _opposite < 0.06 && Math.Abs(_side) > 0.95;

        private double Across(int who)
        {
            double sign = who == Friend ? 1 : -1;
            double at = _phase + (who == Friend ? Math.PI * SasquatchFilmEase.Smooth(0, 1, _opposite) : 0);
            return sign * 0.5 * _gap * Math.Sin(0.5 * Math.PI * _side) + _amp * Math.Sin(at);
        }

        private void Drive(double dt)
        {
            double cruise = _speed.Value;
            if (_fallen >= 0)
            {
                // One slides to a stop on its back; the other brakes a moment later, and waits further down
                int other = 1 - _fallen;
                double up = WobbleSeconds + TumbleSeconds + SitSeconds + GetUpSeconds;
                bool off = _fallTime >= up;
                Pull(_fallen, off || _fallTime < WobbleSeconds ? cruise : 0, off ? 5.5 : 9.5, dt);

                double behind = _now[other].Z - _now[_fallen].Z;
                bool go = off && behind < 10.5;
                Pull(other, go || _fallTime < WobbleSeconds + 0.55 ? Math.Min(cruise, off ? _now[_fallen].Speed + 2.5 : cruise) : 0, go ? 4.5 : 7, dt);
                return;
            }

            // The friend is held on the end of a long spring: in place, never on rails
            double want = _now[Sasquatch].Z + _lead.Value;
            double miss = want - _now[Friend].Z;
            Pull(Sasquatch, cruise, 6, dt);
            Pull(Friend, Math.Max(0, _now[Sasquatch].Speed + _lead.Speed + Math.Max(-3.4, Math.Min(3.4, 2 * miss))), 9, dt);
        }

        private void Pull(int who, double speed, double most, double dt)
        {
            double left = speed - _now[who].Speed;
            _now[who].Speed += Math.Sign(left) * Math.Min(Math.Abs(left), most * dt);
            _now[who].Z += _now[who].Speed * dt;
        }

        private void Steer(int who, double dt)
        {
            ref Body body = ref _now[who];
            double u = Across(who), aside = (u - body.U) / dt;
            body.U = u;

            // Stopped, the board stays as it stands
            double heading = body.Speed > 1.5 ? Math.Atan2(aside, body.Speed) * 180 / Math.PI : body.Heading;
            double turn = (heading - body.Heading) / dt;
            body.Heading = heading;
            double lean = Math.Atan(body.Speed * turn * Math.PI / 180 / Gravity) * 180 / Math.PI;
            body.Lean = SasquatchFilmEase.Toward(body.Lean, Math.Max(-MostLean, Math.Min(MostLean, lean)), LeanRate, dt);
        }

        #endregion

        #region What happens on the way

        private void Events(double t, double dt)
        {
            if (_turn.Beat == SasquatchFilmBeat.HighFive && t >= 3.1 && t - dt < 3.1) Clapped = true;

            for (int who = 0; who < 2; who++)
            {
                for (int i = 0; i < _trickCount[who]; i++)
                {
                    if (_pushed[who * 4 + i] || t < _tricks[who, i].At) continue;
                    _pushed[who * 4 + i] = true;
                    _push[who] = SasquatchFilmFlight.PushFor(_tricks[who, i].Air);
                }
            }

            if (_turn.Beat == SasquatchFilmBeat.Snowball)
            {
                double fly = (t - 1 - ReleaseSeconds) / BallSeconds, before = (t - dt - 1 - ReleaseSeconds) / BallSeconds;
                if (fly >= 0 && before < 0) BallThrown = true;
                if (fly >= 1 && before < 1) BallBurst = true;
                Ball = fly >= 0 && fly < 1 ? fly : -1;
            }

            if (_turn.Beat != SasquatchFilmBeat.Tumble) return;
            _fallen = Whose;
            _fallTime = t;
        }

        // What it looks like, share of a step on from the last one but one
        private void Show(double share)
        {
            for (int who = 0; who < 2; who++)
            {
                Body a = _was[who], b = _now[who];
                var shown = new SasquatchFilmRider
                {
                    Z = a.Z + (b.Z - a.Z) * share,
                    U = a.U + (b.U - a.U) * share,
                    Speed = a.Speed + (b.Speed - a.Speed) * share,
                    Heading = a.Heading + (b.Heading - a.Heading) * share,
                    Lean = a.Lean + (b.Lean - a.Lean) * share
                };
                if (_beatTime >= 0) Act(who, _beatTime, ref shown);
                _shown[who] = shown;
            }
        }

        private void Act(int who, double t, ref SasquatchFilmRider rider)
        {
            bool mine = who == Whose;
            bool sasquatch = who == Sasquatch;
            Tricks(who, t, ref rider);
            switch (_turn.Beat)
            {
                case SasquatchFilmBeat.HighFive:
                    rider.Look = t < 4 ? SasquatchFilmLook.Friend : SasquatchFilmLook.Ahead;
                    rider.Reach = SasquatchFilmEase.Smooth(2.2, 2.95, t) * (1 - SasquatchFilmEase.Smooth(3.25, 3.8, t));
                    Do(ref rider, SasquatchFilmAct.FistPump, t, 4.1, 6.1);
                    break;
                case SasquatchFilmBeat.Hops:
                case SasquatchFilmBeat.Grabs:
                    if (t > 1) rider.Look = SasquatchFilmLook.Friend;
                    break;
                case SasquatchFilmBeat.Spin:
                    Do(ref rider, SasquatchFilmAct.FistPump, t, 3.2, 4.7);
                    break;
                case SasquatchFilmBeat.Flip:
                    if (mine)
                    {
                        Do(ref rider, SasquatchFilmAct.FistPump, t, 3.3, 5.4);
                        break;
                    }
                    rider.Look = SasquatchFilmLook.Friend;
                    Do(ref rider, sasquatch ? SasquatchFilmAct.Howl : SasquatchFilmAct.FistPump, t, 1.9, 4.6);
                    break;
                case SasquatchFilmBeat.Race:
                    rider.Tucking = t > 0.3 && t < 5.4;
                    if (t > 2.6 && t < 3.6) rider.Look = SasquatchFilmLook.Friend;
                    if (!mine) break;
                    Do(ref rider, SasquatchFilmAct.FistPump, t, 5.5, 6.4);
                    break;
                case SasquatchFilmBeat.Wave:
                    rider.Look = SasquatchFilmLook.Camera;
                    Do(ref rider, SasquatchFilmAct.Wave, t, mine ? 0.3 : 1.3, mine ? 3.6 : 4.8);
                    break;
                case SasquatchFilmBeat.Howl:
                    // It begins, and the other cannot help joining in
                    rider.Look = SasquatchFilmLook.Sky;
                    Do(ref rider, SasquatchFilmAct.Howl, t, sasquatch ? 0.2 : 1.2, sasquatch ? 3.6 : 4.2);
                    break;
                case SasquatchFilmBeat.FistPump:
                    Do(ref rider, SasquatchFilmAct.FistPump, t, 0.2, 3.2);
                    break;
                case SasquatchFilmBeat.Wiggle:
                    if (!mine) rider.Look = SasquatchFilmLook.Friend;
                    Do(ref rider, SasquatchFilmAct.Wiggle, t, mine ? 0.2 : 1.6, 5.2);
                    break;
                case SasquatchFilmBeat.Snowball:
                    Snowball(mine, t, ref rider);
                    break;
                case SasquatchFilmBeat.Tumble:
                    Tumble(mine, t, ref rider);
                    break;
            }
        }

        private static void Do(ref SasquatchFilmRider rider, SasquatchFilmAct act, double t, double from, double to)
        {
            if (t < from || t >= to) return;
            rider.Act = act;
            rider.ActTime = t - from;
        }

        private void Tricks(int who, double t, ref SasquatchFilmRider rider)
        {
            for (int i = 0; i < _trickCount[who]; i++)
            {
                Trick trick = _tricks[who, i];
                double since = t - trick.At;
                if (since < 0)
                {
                    rider.Crouch = Math.Max(rider.Crouch, SasquatchFilmEase.Smooth(-0.55, -0.05, since));
                    continue;
                }

                // Round before it is down, whatever the snow does under it
                double done = SasquatchFilmEase.Smooth(0.04, 0.84, since / trick.Air);
                if (done < 1)
                {
                    rider.Spin += trick.Spin * done;
                    rider.Flip += trick.Flip * done;
                }
                if (since > 0.12 * trick.Air && since < 0.78 * trick.Air) rider.Grab = trick.Grab;
            }
        }

        private static void Snowball(bool mine, double t, ref SasquatchFilmRider rider)
        {
            const double hit = 1 + ReleaseSeconds + BallSeconds;
            if (mine)
            {
                rider.Look = SasquatchFilmLook.Friend;
                Do(ref rider, SasquatchFilmAct.Throw, t, 1, 2);
                Do(ref rider, SasquatchFilmAct.Laugh, t, hit + 0.1, 5.9);
                return;
            }

            // Never saw it coming; and then has to laugh as well
            if (t > hit) rider.Look = SasquatchFilmLook.Friend;
            rider.Wobble = SasquatchFilmEase.Smooth(hit, hit + 0.12, t) * (1 - SasquatchFilmEase.Smooth(hit + 0.7, hit + 1.3, t));
            Do(ref rider, SasquatchFilmAct.Laugh, t, hit + 1.4, 5.9);
        }

        private static void Tumble(bool mine, double t, ref SasquatchFilmRider rider)
        {
            const double tumble = WobbleSeconds, sit = tumble + TumbleSeconds, up = sit + SitSeconds, off = up + GetUpSeconds;
            if (!mine)
            {
                // Sees it, brakes, looks back and laughs; and then: come on
                if (t < tumble + 0.2) return;
                rider.Look = SasquatchFilmLook.Friend;
                rider.Braking = t > tumble + 0.55 && rider.Speed > 0.4 && t < off;
                Do(ref rider, SasquatchFilmAct.Laugh, t, sit, up + 0.2);
                Do(ref rider, SasquatchFilmAct.Beckon, t, up + 0.2, off + 0.6);
                return;
            }

            rider.Wobble = SasquatchFilmEase.Smooth(0, 0.6, t) * (1 - SasquatchFilmEase.Smooth(tumble, tumble + 0.1, t));
            if (t < tumble || t >= off) return;
            rider.Lean = 0;
            if (t < sit)
            {
                rider.Fall = SasquatchFilmFall.Tumble;
                rider.FallProgress = (t - tumble) / TumbleSeconds;
            }
            else if (t < up)
            {
                rider.Fall = SasquatchFilmFall.Sit;
                rider.FallProgress = (t - sit) / SitSeconds;
                rider.Look = t > sit + 0.7 ? SasquatchFilmLook.Friend : SasquatchFilmLook.Ahead;
                Do(ref rider, SasquatchFilmAct.Laugh, t, sit + 1, up);
            }
            else
            {
                rider.Fall = SasquatchFilmFall.GetUp;
                rider.FallProgress = (t - up) / GetUpSeconds;
            }
        }

        #endregion
    }
}
