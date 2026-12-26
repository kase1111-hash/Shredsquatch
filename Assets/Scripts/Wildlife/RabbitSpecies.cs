using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Modes;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Little grey rabbits, one to three at a time, that dash out in front of the rider, run
    /// ahead for a few seconds and shoot off to the side: something to look at when the rider
    /// should be looking at the trees.
    ///
    /// Meetings come by distance down the slope (RabbitSchedule): the first at 650-900 m, then
    /// one every 600-1000 m. The rabbits are placed 110-170 m ahead, too far off to be seen
    /// coming, close to the rider's line on open snow (groomed runs too) with a clear run-out
    /// below. None is placed while something else has the rider's eye: a fall, a bear chase, the
    /// Sasquatch close behind, elk or a fox by the spot. A rabbit is a pooled RabbitActor.
    /// </summary>
    public sealed class RabbitSpecies : WildlifeSpecies
    {
        /// <summary>Room for the rabbits of a meeting and one more placed by a script.</summary>
        private const int PoolSize = RabbitRules.MaxAlive + 1;

        // Scripted groups roll their own dice, well away from the run's meetings
        private const int ScriptedSerial = 100000;

        private readonly RabbitActor[] _rabbits = new RabbitActor[PoolSize];
        private readonly RabbitGroup[] _groups = { new RabbitGroup(), new RabbitGroup() };
        private readonly RabbitSchedule _schedule = new RabbitSchedule();
        private readonly Vector3[] _spots = new Vector3[RabbitRules.MaxAlive];
        private bool _scheduled;
        private int _order;
        private int _scripted;
        private int _group;
        private int _warmStep;

        private float _sinceMeeting = RabbitRules.RestSeconds;
        private float _ridingFor;

        internal RabbitSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Rabbits";

        public override int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _rabbits.Length; i++)
                {
                    if (_rabbits[i] != null && _rabbits[i].IsActive) count++;
                }
                return count;
            }
        }

        /// <summary>
        /// For scripted use and tests: count rabbits (1 to 3) sitting together at at (their height
        /// is taken from the snow there when that is loaded), facing facingYaw degrees about +Y
        /// from +Z, until the rider comes. Works whether or not natural spawning is on; when all
        /// are out the oldest make way. Returns the one that runs first; never null.
        /// </summary>
        public RabbitActor SpawnRabbits(Vector3 at, int count, float facingYaw)
        {
            count = Mathf.Clamp(count, 1, RabbitRules.MaxAlive);
            int serial = ScriptedSerial + ++_scripted;
            _spots[0] = OnSnow(at);
            for (int i = 1; i < count; i++)
            {
                RabbitSchedule.Offset(Director.Seed, serial, i, out float dx, out float dz);
                _spots[i] = OnSnow(_spots[i - 1] + new Vector3(dx, 0f, dz));
            }
            return PlaceGroup(serial, count, facingYaw, true);
        }

        /// <summary>For scripted use and tests: the rabbits out now, put into into (cleared first), the first to run first.</summary>
        public void GetActive(List<RabbitActor> into)
        {
            into.Clear();
            for (int i = 0; i < _rabbits.Length; i++)
            {
                RabbitActor rabbit = _rabbits[i];
                if (rabbit == null || !rabbit.IsActive) continue;
                int at = into.Count;
                while (at > 0 && into[at - 1].Order > rabbit.Order) at--;
                into.Insert(at, rabbit);
            }
        }

        internal override void Tick(float dt)
        {
            WildlifeDirector director = Director;
            _sinceMeeting += dt;
            if (director.RiderDown) _ridingFor = 0f;
            else if (director.RiderSpeed > RabbitRules.PlaceMinSpeed) _ridingFor += dt;

            Schedule();
            TickRabbits(dt, false);
        }

        internal override void Coast(float dt)
        {
            TickRabbits(dt, true);
        }

        internal override void Show(WildlifeSpotting eyes)
        {
            for (int i = 0; i < _rabbits.Length; i++)
            {
                RabbitActor rabbit = _rabbits[i];
                if (rabbit != null && rabbit.IsActive) eyes.Look(AnimalKind.Rabbit, rabbit.transform.position + Vector3.up * (0.7f * RabbitRig.Height));
            }
        }

        internal override void DespawnAll()
        {
            for (int i = 0; i < _rabbits.Length; i++)
            {
                if (_rabbits[i] != null && _rabbits[i].IsActive) _rabbits[i].Deactivate();
            }
        }

        internal override void ResetRun()
        {
            // The schedule starts again from the seed at the run's first frame
            _scheduled = false;
            _scripted = 0;
            _sinceMeeting = RabbitRules.RestSeconds;
            _ridingFor = 0f;
            base.ResetRun();
        }

        internal override bool WarmUp()
        {
            // First the shared body, then the pooled rabbits, one a call
            if (_warmStep == 0) RabbitBody.WarmUp(Director.Template());
            else Ensure(_warmStep - 1);
            _warmStep++;
            return _warmStep > _rabbits.Length;
        }

        internal override void Shift(Vector3 delta)
        {
            for (int i = 0; i < _rabbits.Length; i++)
            {
                if (_rabbits[i] != null && _rabbits[i].IsActive) _rabbits[i].Shift(delta);
            }
        }

        private void TickRabbits(float dt, bool coasting)
        {
            for (int i = 0; i < _rabbits.Length; i++)
            {
                if (_rabbits[i] != null && _rabbits[i].IsActive) _rabbits[i].Tick(dt, coasting);
            }
        }

        #region Placing

        private void Schedule()
        {
            WildlifeDirector director = Director;
            float riderZ = director.RiderCourseZ;
            if (!_scheduled)
            {
                _schedule.Start(director.Seed);
                _scheduled = true;
            }

            _schedule.CatchUp(riderZ);
            if (!_schedule.IsDue(riderZ)) return;

            // Natural spawning off: this meeting is passed over, so the next comes where it would have
            if (!director.Spawning)
            {
                _schedule.Advance();
                return;
            }

            // Not now: it waits, and is let go if the rider is long past it (CatchUp)
            if (!IsQuiet()) return;

            if (TryPlace()) _schedule.Advance();
            else _schedule.Retry();
        }

        // Nothing else has the rider's eye, and the rider is on the way
        private bool IsQuiet()
        {
            WildlifeDirector director = Director;
            return ActiveCount == 0
                && _sinceMeeting >= RabbitRules.RestSeconds
                && _ridingFor >= RabbitRules.AfterFallSeconds
                && !director.RiderDown
                && !director.RiderHeld
                && director.RiderSpeed > RabbitRules.PlaceMinSpeed
                && director.SasquatchDistance > RabbitRules.SasquatchApart
                && !director.Bear.Active;
        }

        private bool TryPlace()
        {
            WildlifeDirector director = Director;
            int seed = director.Seed;
            int serial = _schedule.Serial;
            Vector3 rider = director.RiderPosition;

            // Ahead means down the slope, even for a rider going across it
            Vector3 heading = director.RiderForward;
            var forward = new Vector3(heading.x, 0f, Mathf.Max(heading.z, 0.5f)).normalized;
            var right = new Vector3(forward.z, 0f, -forward.x);

            for (int k = 0; k < RabbitRules.PlaceAttempts; k++)
            {
                int attempt = _schedule.Tries * RabbitRules.PlaceAttempts + k;
                float ahead = RabbitSchedule.Ahead(seed, serial, attempt);
                float side = RabbitSchedule.Side(seed, serial, attempt);
                Vector3 spot = rider + forward * ahead + right * side;
                if (!CanSit(spot.x, spot.z, out _spots[0]) || !RunsOut(_spots[0], forward) || OthersNear(_spots[0])) continue;

                int count = 1;
                int wanted = RabbitSchedule.Count(seed, serial);
                for (int i = 1; i < wanted; i++)
                {
                    RabbitSchedule.Offset(seed, serial, i, out float dx, out float dz);
                    Vector3 last = _spots[count - 1];
                    if (CanSit(last.x + dx, last.z + dz, out Vector3 next)) _spots[count++] = next;
                }

                PlaceGroup(serial, count, 0f, false);
                _sinceMeeting = 0f;
                return true;
            }
            return false;
        }

        // Open snow (runs allowed), not too steep, clear of trees and rocks
        private bool CanSit(float x, float z, out Vector3 ground)
        {
            ground = default;
            WildlifeDirector director = Director;
            if (!director.IsOpenSnow(x, z, true)) return false;
            if (!director.TryGetGround(x, z, out float height, out Vector3 normal)) return false;
            if (normal.y < RabbitRules.MinGroundUp) return false;

            ground = new Vector3(x, height, z);
            return director.IsClear(ground, RabbitRules.ClearRadius);
        }

        // The rabbits run on below the spot, and the rider behind them watches: no chute, cliff or jump there
        private bool RunsOut(Vector3 from, Vector3 forward)
        {
            for (float on = RabbitRules.RunOutStep; on <= RabbitRules.RunOut; on += RabbitRules.RunOutStep)
            {
                if (!Director.IsFreeSnow(from.x + forward.x * on, from.z + forward.z * on)) return false;
            }
            return true;
        }

        private bool OthersNear(Vector3 spot)
        {
            const float apart = RabbitRules.OthersApart;
            IReadOnlyList<ElkHerd> herds = Director.Elk.Herds;
            for (int i = 0; i < herds.Count; i++)
            {
                if (herds[i] == null) continue;
                Vector3 at = herds[i].transform.position;
                float dx = at.x - spot.x;
                float dz = at.z - spot.z;
                if (dx * dx + dz * dz < apart * apart) return true;
            }
            return Director.Foxes.AnyNear(spot.x, spot.z, apart);
        }

        // Rabbits on the first count spots, the first of them first to run
        private RabbitActor PlaceGroup(int serial, int count, float facingYaw, bool scripted)
        {
            int seed = Director.Seed;
            _group = 1 - _group;
            RabbitGroup group = _groups[_group];
            group.Reset();
            group.Count = count;

            bool brief = Towing();
            float groupDelay = RabbitSchedule.Delay(seed, serial, count - 1);
            RabbitActor first = null;
            for (int i = 0; i < count; i++)
            {
                RabbitActor rabbit = Free();
                float yaw = scripted ? facingYaw + 25f * i : RabbitSchedule.Facing(seed, serial, i);
                rabbit.Activate(_spots[i], yaw, RabbitSchedule.BrainSeed(seed, serial, i), group, i,
                    RabbitSchedule.Delay(seed, serial, i), groupDelay, RabbitSchedule.LeadSeconds(seed, serial, i, brief), ++_order);
                if (first == null) first = rabbit;
            }
            return first;
        }

        // With a hurt skier on the sled the rabbits are off again sooner
        private bool Towing()
        {
            if (Director.Mode != GameMode.Rescue) return false;
            RescueDirector rescue = RescueDirector.Instance;
            return rescue != null && rescue.Run != null && rescue.Run.State == RescueState.Towing;
        }

        private Vector3 OnSnow(Vector3 at)
        {
            if (Director.TryGetGround(at.x, at.z, out float height, out _)) at.y = height;
            return at;
        }

        #endregion

        #region The pool

        // A rabbit from the pool; when every one is out the oldest makes way
        private RabbitActor Free()
        {
            int oldest = 0;
            for (int i = 0; i < _rabbits.Length; i++)
            {
                RabbitActor rabbit = _rabbits[i];
                if (rabbit == null || !rabbit.IsActive) return Ensure(i);
                if (rabbit.Order < _rabbits[oldest].Order) oldest = i;
            }
            _rabbits[oldest].Deactivate();
            return _rabbits[oldest];
        }

        // The pooled rabbit in slot index, built the first time it is wanted
        private RabbitActor Ensure(int index)
        {
            RabbitActor rabbit = _rabbits[index];
            if (rabbit != null) return rabbit;

            var root = new GameObject("Rabbit " + index);
            root.SetActive(false);
            root.layer = 0;
            root.transform.SetParent(Director.transform, false);

            rabbit = root.AddComponent<RabbitActor>();
            rabbit.Build(Director, RabbitBody.Create(root.transform, Director.Template()));
            _rabbits[index] = rabbit;
            return rabbit;
        }

        #endregion
    }
}
