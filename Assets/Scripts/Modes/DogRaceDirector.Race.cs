using System;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The race as it goes: everybody waits at the gate until the way down is known, three beats, and off; then the clock, the places and the laps,
    /// lap after lap until the rider ends it. The way is worked out in small pieces: many a frame while nothing moves, a few while it does.
    /// </summary>
    public partial class DogRaceDirector
    {
        // How long a frame may be spent on the way (ms): at the gate, where nothing else goes on; at the title or in a pause; and on the ride
        private const double GateMs = 24, StillMs = 10, RidingMs = 1.5;

        // The bodies are waited for no longer than this once the way is ready (s)
        private const float BodySeconds = 6f;

        // Off the start, and off again after a race that was cut off (km/h)
        private const float PushOffKmh = 12f, RideOnKmh = 35f;

        // The snow is built so far ahead (m)
        private const double SnowAhead = 640;

        // A rival is by when it is this much further down, or back, and in the first seconds they all change about (m, s)
        private const double ByNow = 3, Sorting = 6;

        private int _lane, _firstCycle;
        private KeptRace _kept;         // the race to go on with, until it does
        private bool _forced, _held;
        private float _waited;
        private readonly bool[] _isAhead = new bool[DogRaceRules.Rivals];

        #region Ahead of time

        private bool _ahead;

        /// <summary>A race may be picked soon (the title's mode, the camp): begin to work out the way, a little a frame. Costs nothing when it is ready.</summary>
        public void PrepareAhead()
        {
            if (_failed || IsOn) return;
            _ahead = true;
        }

        private void PrepareAhead(double ms)
        {
            PrepareTeam();
            if (!Work(RowZ, 0, ms)) return;
            // The rivals' bodies as well, one piece a frame
            if (MakeBodies()) _ahead = false;
        }

        // Some more of the way from courseZ on. True when it is known
        private bool Work(double courseZ, int lane, double ms)
        {
            double until = Time.realtimeSinceStartupAsDouble + ms / 1000;
            do
            {
                if (DogRaceLine.Prepare(_terrain.Seed, _terrain.Features, lane, courseZ)) return true;
            }
            while (Time.realtimeSinceStartupAsDouble < until);
            return false;
        }

        #endregion

        #region Begin and end

        private void BeginRace()
        {
            if (_rider == null || _physics == null || _terrain == null || !DogRaceLine.Runs(_terrain.Features, 0, RowZ)) return;
            _ahead = false;
            _lane = _firstCycle = 0;
            _kept = null;
            _waited = 0f;
            ReadyShare = 0f;
            CountLeft = DogRaceStart.CountSeconds;
            Place = 1;
            RiderZ = RowZ;
            _clock.Begin(0, RiderZ);
            for (int i = 0; i < _isAhead.Length; i++) _isAhead[i] = false;
            _forced = true;
            if (RideSwitcher.Local != null) RideSwitcher.Local.Force(RideKind.DogSled);
            PrepareTeam();
            BeginBodies();
            SetState(DogRaceState.GettingReady);
        }

        // A race that was cut off: the rider is back where they were, and everybody else is put there as soon as the way is known
        private void RideOn(KeptRace race)
        {
            _kept = race;
            _lane = Mathf.Clamp(race.Lane, -10000, 10000);
            _firstCycle = Math.Max(0, race.Cycle);
        }

        private void EndRace()
        {
            _kept = null;
            HideBodies();
            if (!_forced) return;
            _forced = false;
            if (RideSwitcher.Local != null) RideSwitcher.Local.Force(null);
        }

        private void KeepRace(KeptRace race)
        {
            race.On = false;
            if (_kept != null)
            {
                // Not gone on with yet: it is what it was
                Copy(_kept, race);
                return;
            }
            // One that is about to be gone on with, too: everybody is back where they were
            if (State != DogRaceState.Racing && !(State == DogRaceState.Counting && _clock.RaceSeconds > 0)) return;
            race.On = true;
            race.Lane = _lane;
            _clock.Keep(race);
            _rivals.Keep(race);
        }

        private static void Copy(KeptRace from, KeptRace to)
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(from), to);
        }

        #endregion

        private void Race(Vector3 rider, double z, float dt, float now)
        {
            RiderZ = z;
            switch (State)
            {
                case DogRaceState.GettingReady: GetReady(z); break;
                case DogRaceState.Counting: Count(dt); break;
                case DogRaceState.Racing: Run(rider, z, dt, now); break;
            }
            if (IsOn) ShowBodies(rider, z, dt, now);
        }

        #region At the gate

        // Nobody goes anywhere: said anew each frame, for whatever puts the rider down somewhere lets them go
        private void Hold()
        {
            if (_physics == null || (_crash != null && _crash.IsDown)) return;
            if (!_held) OwnTeamWaits(true);
            _held = true;
            _physics.MovementLocked = true;
            _physics.StopWipeoutSlide();
        }

        private void LetGo()
        {
            if (!_held) return;
            _held = false;
            OwnTeamWaits(false);
            if (_physics != null) _physics.MovementLocked = false;
        }

        private void GetReady(double z)
        {
            Hold();
            bool made = MakeBodies();

            // Gone on with, a race has rivals behind the rider or ahead
            double from = z;
            if (_kept?.RivalZ != null)
            {
                for (int i = 0; i < _kept.RivalZ.Length; i++)
                {
                    _kept.RivalZ[i] = DogRaceRivals.InReach(i, _kept.RivalZ[i], z);
                    from = Math.Min(from, _kept.RivalZ[i]);
                }
            }
            if (!(from > z - DogRaceRules.LapLength)) from = z;
            bool known = Work(from, _lane, GateMs) && (from == z || Work(z, _lane, GateMs));
            ReadyShare = Mathf.Max(ReadyShare, (float)DogRaceLine.ReadyShare(_terrain.Seed, _terrain.Features, _lane, z));
            if (!known) return;
            ReadyShare = 1f;

            _waited += Time.unscaledDeltaTime;
            if (_waited < BodySeconds && !(made && TeamIsReady())) return;
            LineUp(z);
        }

        // Everybody in the row, or back where they were
        private void LineUp(double z)
        {
            KeptRace kept = _kept;
            _kept = null;
            int seed = _terrain.Seed;
            Difficulty difficulty = _manager.CurrentDifficulty;
            bool on = kept != null && _clock.Restore(kept) && _rivals.Restore(seed, _terrain.Features, _lane, difficulty, kept);
            if (!on)
            {
                // What was written down makes no sense, or nothing was: from the start again
                if (kept != null || Math.Abs(z - RowZ) > 50)
                {
                    _lane = _firstCycle = 0;
                    DogRacePlace gate = DogRaceStart.At(seed, 0, 0);
                    if (CourseOriginShifter.Instance != null) CourseOriginShifter.Instance.MoveCourseTo(gate.RowZ, (float)gate.RiderX, true);
                    z = RiderZ = CourseOrigin.CourseZ(_rider.position.z);
                    // The way from there is worked out, and then they line up
                    if (!DogRaceLine.Prepare(seed, _terrain.Features, 0, z)) return;
                }
                _rivals.Begin(seed, _terrain.Features, _firstCycle, _lane, difficulty);
                _clock.Begin(_firstCycle, z);
            }
            else
            {
                for (int i = 0; i < _isAhead.Length; i++) _isAhead[i] = _rivals[i].Z > z;
                // The snow there was built before anybody knew the way through it
                if (DogRaceLine.MayKeepClear(z, SnowAhead))
                {
                    _terrain.RebuildForNewRun();
                    Physics.SyncTransforms();
                }
            }
            Place = DogRaceRules.Place(z, _rivals);
            MarkWay();
            CountLeft = DogRaceStart.CountSeconds;
            SetState(DogRaceState.Counting);
        }

        private void Count(float dt)
        {
            Hold();
            CountLeft = Mathf.Max(0f, CountLeft - dt);
            if (CountLeft > 0f) return;

            LetGo();
            if (_physics != null && (_crash == null || !_crash.IsDown)) _physics.SetSpeedAfterRecovery(_clock.RaceSeconds > 0 ? RideOnKmh : PushOffKmh, 0f);
            _rivals.Go();
            CheerTeam();
            SetState(DogRaceState.Racing);
        }

        #endregion

        #region Under way

        private void Run(Vector3 rider, double z, float dt, float now)
        {
            // The next lap, long before anybody is there
            double furthest = z;
            for (int i = 0; i < DogRaceRules.Rivals; i++) furthest = Math.Max(furthest, _rivals[i].Z);
            if (Work(z, _lane, RidingMs)) Work(furthest, _lane, RidingMs);

            _rivals.Step(dt, rider.x, z, _physics != null ? _physics.CurrentSpeedKmh : 0f);
            Place = DogRaceRules.Place(z, _rivals);
            GoneBy(rider, z, now);
            if (_clock.Step(dt, z, Place, out DogRaceNews news)) Tell(news);
        }

        private void Tell(in DogRaceNews news)
        {
            if (news.Moment == DogRaceMoment.Lap)
            {
                RunStats run = _manager.CurrentRun;
                run.AddCoins(news.Coins);
                run.DogLaps = _clock.Laps;
                run.DogPlace = news.Place;
                run.BestDogLap = _clock.BestLap;
                CheerTeam();
                DogRaceEvents.Raise(news);
                // A lap is not lost to a page that is closed
                _manager.KeepRun();
                return;
            }
            DogRaceEvents.Raise(news);
        }

        private void GoneBy(Vector3 rider, double z, float now)
        {
            for (int i = 0; i < DogRaceRules.Rivals; i++)
            {
                double ahead = _rivals[i].Z - z;
                bool was = _isAhead[i], nowAhead = was ? ahead > -ByNow : ahead > ByNow;
                if (nowAhead == was) continue;
                _isAhead[i] = nowAhead;
                if (_clock.RaceSeconds < Sorting) continue;
                DogRaceEvents.RaisePassed(i, !nowAhead);
                SayPassing(i, !nowAhead, now);
            }
        }

        #endregion

        #region The rider's own team

        // The rider's team is PlayerDogSled's: built ahead of the start, startled and cheered along from here
        partial void OwnTeamPrepare();
        partial void OwnTeamReady(ref bool ready);
        partial void OwnTeamWaits(bool atTheGate);
        partial void OwnTeamStartle();
        partial void OwnTeamCheer();

        private void PrepareTeam() => OwnTeamPrepare();

        private bool TeamIsReady()
        {
            bool ready = true;
            OwnTeamReady(ref ready);
            return ready;
        }

        private void CheerTeam() => OwnTeamCheer();

        #endregion
    }
}
