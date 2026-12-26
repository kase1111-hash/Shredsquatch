using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// White snow foxes that see the rider coming, lie down and curl up, and blend into the
    /// snow until the rider is past (or breaks cover when the rider comes too close).
    ///
    /// Foxes come by distance down the slope (FoxSchedule): the first when the rider is 1.2-1.8 km
    /// down, then one every 0.7-1.3 km, one in five with a partner, never more than two out at
    /// once. Each is placed 90-160 m ahead of the rider and 8-28 m to one side, on open snow
    /// (groomed runs too), clear of trees, where nobody sees it appear. A fox is a pooled SnowFox
    /// under the director; it goes once the rider is past and it is out of sight, once it has
    /// run off out of sight, or 400 m away.
    /// </summary>
    public sealed class FoxSpecies : WildlifeSpecies
    {
        /// <summary>Room for the foxes placed on their own and one more placed by a script.</summary>
        internal const int PoolSize = FoxRules.MaxAlive + 1;

        private readonly SnowFox[] _foxes = new SnowFox[PoolSize];
        private readonly FoxSchedule _schedule = new FoxSchedule();
        private bool _scheduled;
        private int _order;
        private int _scripted;
        private int _warmStep;

        internal FoxSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Foxes";

        public override int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _foxes.Length; i++)
                {
                    SnowFox fox = _foxes[i];
                    if (fox != null && fox.IsActive) count++;
                }
                return count;
            }
        }

        /// <summary>
        /// For scripted use and tests: a fox standing on the snow at at (its height is taken from
        /// the snow there when that is loaded), facing facingYaw degrees about +Y from +Z (0 =
        /// facing downhill, 180 = facing up the slope), sniffing where it stands until it sees
        /// the rider. Works whether or not natural spawning is on; when every fox is out, the
        /// oldest one makes way. Never null.
        /// </summary>
        public SnowFox SpawnFox(Vector3 at, float facingYaw)
        {
            int index = FreeIndex();
            if (index < 0)
            {
                index = OldestIndex();
                _foxes[index].Deactivate();
            }

            SnowFox fox = Ensure(index);
            if (Director.TryGetGround(at.x, at.z, out float height, out _)) at.y = height;

            _scripted++;
            uint seed = (uint)_scripted * 2654435761u;
            fox.Activate(at, facingYaw, seed != 0u ? seed : 1u, false, ++_order);
            return fox;
        }

        /// <summary>One of the PoolSize foxes, or null where none has been built or it is not out.</summary>
        internal SnowFox FoxAt(int index)
        {
            SnowFox fox = _foxes[index];
            return fox != null && fox.IsActive ? fox : null;
        }

        /// <summary>A fox is out within range metres of (x, z).</summary>
        internal bool AnyNear(float x, float z, float range)
        {
            for (int i = 0; i < _foxes.Length; i++)
            {
                SnowFox fox = _foxes[i];
                if (fox == null || !fox.IsActive) continue;
                Vector3 at = fox.transform.position;
                float dx = at.x - x;
                float dz = at.z - z;
                if (dx * dx + dz * dz < range * range) return true;
            }
            return false;
        }

        internal override void Tick(float dt)
        {
            Schedule();
            TickFoxes(dt, false);
        }

        internal override void Coast(float dt)
        {
            TickFoxes(dt, true);
        }

        internal override void Show(WildlifeSpotting eyes)
        {
            for (int i = 0; i < _foxes.Length; i++)
            {
                SnowFox fox = FoxAt(i);
                if (fox != null && fox.Camouflage < SpottingRules.HiddenFrom) eyes.Look(AnimalKind.Fox, fox.Body.TopOfHead);
            }
        }

        internal override void DespawnAll()
        {
            for (int i = 0; i < _foxes.Length; i++)
            {
                SnowFox fox = _foxes[i];
                if (fox != null && fox.IsActive) fox.Deactivate();
            }
        }

        internal override void ResetRun()
        {
            // The schedule starts again from the seed at the run's first frame
            _scheduled = false;
            _scripted = 0;
            base.ResetRun();
        }

        internal override bool WarmUp()
        {
            // First the shared body, then the pooled foxes, one a call
            if (_warmStep == 0)
            {
                if (!CritterBody.WarmUp(CritterKind.Fox, Director.Template(), Director.SnowMaterial())) return false;
                _warmStep = 1;
                return false;
            }

            int index = _warmStep - 1;
            if (index < _foxes.Length)
            {
                Ensure(index);
                _warmStep++;
            }
            return _warmStep - 1 >= _foxes.Length;
        }

        internal override void Shift(Vector3 delta)
        {
            for (int i = 0; i < _foxes.Length; i++)
            {
                SnowFox fox = _foxes[i];
                if (fox != null && fox.IsActive) fox.Shift(delta);
            }
        }

        private void TickFoxes(float dt, bool coasting)
        {
            for (int i = 0; i < _foxes.Length; i++)
            {
                SnowFox fox = _foxes[i];
                if (fox != null && fox.IsActive) fox.Tick(dt, coasting);
            }
        }

        #region Placing

        private void Schedule()
        {
            WildlifeDirector director = Director;
            var riderZ = (float)CourseOrigin.CourseZ(director.RiderPosition.z);
            if (!_scheduled)
            {
                _schedule.Start(director.Seed);
                _scheduled = true;
            }

            _schedule.CatchUp(riderZ);
            if (!_schedule.IsDue(riderZ)) return;

            // Natural spawning off: this fox is passed over, so the next comes where it would have
            if (!director.Spawning)
            {
                _schedule.Advance();
                return;
            }

            if (ActiveCount < FoxRules.MaxAlive && TryPlace()) _schedule.Advance();
            else _schedule.Retry();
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

            for (int k = 0; k < FoxRules.PlaceAttempts; k++)
            {
                int attempt = _schedule.Attempt * FoxRules.PlaceAttempts + k;
                float ahead = FoxSchedule.Ahead(seed, serial, attempt);
                float side = FoxSchedule.Side(seed, serial, attempt);
                float x = rider.x + forward.x * ahead + right.x * side;
                float z = rider.z + forward.z * ahead + right.z * side;
                if (!CanStand(x, z, ahead, out Vector3 ground)) continue;

                Place(ground, FoxSchedule.Facing(seed, serial, 0), FoxSchedule.BrainSeed(seed, serial, 0));

                // One in five has a partner close by
                if (FoxSchedule.IsPair(seed, serial) && ActiveCount < FoxRules.MaxAlive)
                {
                    FoxSchedule.PairOffset(seed, serial, out float dx, out float dz);
                    if (CanStand(ground.x + dx, ground.z + dz, ahead + dz, out Vector3 partner))
                    {
                        Place(partner, FoxSchedule.Facing(seed, serial, 1), FoxSchedule.BrainSeed(seed, serial, 1));
                    }
                }
                return true;
            }
            return false;
        }

        // Open snow (runs allowed) that is not too steep, clear of trees and rocks, where nobody sees a fox appear
        private bool CanStand(float x, float z, float ahead, out Vector3 ground)
        {
            ground = default;
            if (!FoxRules.MayPlaceAt(CourseOrigin.CourseZ(z))) return false;

            WildlifeDirector director = Director;
            if (!director.IsOpenSnow(x, z, true)) return false;
            if (!director.TryGetGround(x, z, out float height, out Vector3 normal)) return false;
            if (normal.y < FoxRules.MinGroundUp) return false;

            ground = new Vector3(x, height, z);
            if (!director.IsClear(ground, FoxRules.ClearRadius)) return false;
            return ahead >= FoxRules.UnseenAhead || director.OutOfSight(ground, CritterSize.Of(CritterKind.Fox).Height);
        }

        private void Place(Vector3 ground, float facingYaw, uint seed)
        {
            int index = FreeIndex();
            if (index < 0) return;
            Ensure(index).Activate(ground, facingYaw, seed, true, ++_order);
        }

        #endregion

        #region The pool

        private int FreeIndex()
        {
            for (int i = 0; i < _foxes.Length; i++)
            {
                SnowFox fox = _foxes[i];
                if (fox == null || !fox.IsActive) return i;
            }
            return -1;
        }

        private int OldestIndex()
        {
            int oldest = 0;
            for (int i = 1; i < _foxes.Length; i++)
            {
                if (_foxes[i].Order < _foxes[oldest].Order) oldest = i;
            }
            return oldest;
        }

        // The pooled fox in slot index, built the first time it is wanted (its body is shared per kind)
        private SnowFox Ensure(int index)
        {
            SnowFox fox = _foxes[index];
            if (fox != null) return fox;

            var root = new GameObject("SnowFox " + index);
            root.SetActive(false);
            root.layer = 0;
            root.transform.SetParent(Director.transform, false);

            fox = root.AddComponent<SnowFox>();
            CritterBody body = CritterBody.Create(CritterKind.Fox, root.transform, Director.Template(), Director.SnowMaterial());
            fox.Build(Director, body);
            _foxes[index] = fox;
            return fox;
        }

        #endregion
    }
}
