using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Elk herds standing in the open snow beside the rider's line: they graze, lift their heads
    /// and watch the rider go by, and scatter when the rider comes near.
    ///
    /// The first herd stands a little way down the run and then one every kilometre or so
    /// (ElkSchedule, from the run's seed and the distance down the slope): 140-260 m ahead of the
    /// rider, or just past the fog line when the fog would show it nearer, 20-60 m to one side,
    /// on open snow off the groomed runs, clear of trees, where nobody sees it appear. At most two
    /// natural herds are out at once. Herds are pooled: their bodies are built once (ahead of
    /// time at a quiet moment) and only shown and hidden after that.
    /// </summary>
    public sealed class ElkSpecies : WildlifeSpecies
    {
        /// <summary>Herds kept built: the natural ones plus room for scripted ones.</summary>
        private const int PoolSize = 4;

        /// <summary>A new herd keeps this far from another one, metres.</summary>
        private const float HerdGap = 80f;

        /// <summary>Room each elk needs: no tree, rock or park piece this close (an elk is about 2.4 m long).</summary>
        private const float StandRadius = 1.6f;

        /// <summary>Steeper than about 37 degrees an elk looks wrong standing there.</summary>
        private const float MinNormalY = 0.8f;

        /// <summary>Nobody may see an elk appear: the tallest of them, antlers and all.</summary>
        private static readonly float BullHeight = CritterSize.Of(CritterKind.ElkBull).Height;

        /// <summary>How far each elk of a natural herd turns from the herd's facing, either way, degrees.</summary>
        private const float NaturalJitter = 35f;

        /// <summary>...and of a scripted herd, which faces the way it was asked to.</summary>
        private const float ScriptJitter = 15f;

        private readonly List<ElkHerd> _active = new List<ElkHerd>(PoolSize);
        private readonly List<ElkHerd> _free = new List<ElkHerd>(PoolSize);
        private readonly ElkSchedule _schedule = new ElkSchedule();
        private readonly float[] _dx = new float[ElkRules.MaxHerd];
        private readonly float[] _dz = new float[ElkRules.MaxHerd];
        private readonly Vector3[] _spots = new Vector3[ElkRules.MaxHerd];
        private readonly float[] _yaws = new float[ElkRules.MaxHerd];

        private bool _scheduled;
        private int _built;
        private int _warmStep;

        internal ElkSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Elk";

        /// <summary>Herds out on the slope now.</summary>
        public override int ActiveCount => _active.Count;

        /// <summary>The herds out on the slope now (for scripted use and tests; do not keep it across frames).</summary>
        public IReadOnlyList<ElkHerd> Herds => _active;

        /// <summary>
        /// For scripted use and tests: a herd of count elk (clamped to 1-5; the first is the bull
        /// when count is at least 2) centred on at, its elk 3-7 m apart on the ground there, facing
        /// facingYaw degrees about +Y from +Z (0 downhill, 180 uphill), grazing. Works whether or
        /// not natural spawning is on, anywhere there is snow (where none is loaded yet they stand
        /// at at.y). When every pooled herd is out, the oldest leaves to make room. Never null.
        /// </summary>
        public ElkHerd SpawnHerd(Vector3 at, int count, float facingYaw)
        {
            count = ElkRules.ClampCount(count);
            int seed = Director.Seed;
            int key = ScriptKey(at);

            ElkRules.Arrange(count, seed, key, _dx, _dz);
            for (int i = 0; i < count; i++)
            {
                float x = at.x + _dx[i];
                float z = at.z + _dz[i];
                float y = Director.TryGetHeight(x, z, out float height) ? height : at.y;
                _spots[i] = new Vector3(x, y, z);
                _yaws[i] = ElkRules.MemberYaw(facingYaw, ScriptJitter, seed, key, i);
            }

            ElkHerd herd = Take();
            herd.Place(count, _spots, _yaws, key);
            _active.Add(herd);
            return herd;
        }

        internal override void Tick(float dt)
        {
            if (!_scheduled)
            {
                _schedule.Reset(Director.Seed);
                _scheduled = true;
            }

            if (Director.Spawning) TrySpawn();
            StepHerds(dt, true);
        }

        internal override void Coast(float dt)
        {
            StepHerds(dt, false);
        }

        internal override void Show(WildlifeSpotting eyes)
        {
            for (int i = 0; i < _active.Count && eyes.Wants(AnimalKind.Elk); i++)
            {
                IReadOnlyList<CritterBody> members = _active[i].Members;
                for (int k = 0; k < members.Count; k++)
                {
                    if (members[k] != null && members[k].isActiveAndEnabled) eyes.Look(AnimalKind.Elk, members[k].TopOfHead);
                }
            }
        }

        internal override void DespawnAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ElkHerd herd = _active[i];
                _active.RemoveAt(i);
                if (herd == null) continue;
                herd.Retire();
                _free.Add(herd);
            }
        }

        internal override void ResetRun()
        {
            base.ResetRun();
            _scheduled = false;
        }

        internal override bool WarmUp()
        {
            Material template = Director.Template();
            switch (_warmStep)
            {
                case 0:
                    if (CritterBody.WarmUp(CritterKind.ElkBull, template, Director.SnowMaterial())) _warmStep++;
                    return false;
                case 1:
                    if (CritterBody.WarmUp(CritterKind.ElkCow, template, Director.SnowMaterial())) _warmStep++;
                    return false;
                default:
                    // The natural herds' bodies, built and hidden
                    if (_built < ElkRules.MaxAlive) _free.Add(Build());
                    return _built >= ElkRules.MaxAlive;
            }
        }

        private void StepHerds(float dt, bool reactive)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ElkHerd herd = _active[i];
                if (herd == null)
                {
                    // Destroyed with the scene
                    _active.RemoveAt(i);
                    continue;
                }

                herd.Tick(dt, reactive);
                if (herd.IsOut) continue;

                _active.RemoveAt(i);
                _free.Add(herd);
            }
        }

        internal override void Shift(Vector3 delta)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i] != null) _active[i].Shift(delta);
            }
        }

        #region Natural herds

        private void TrySpawn()
        {
            if (_active.Count >= ElkRules.MaxAlive) return;

            Vector3 rider = Director.RiderPosition;
            int seed = Director.Seed;
            var riderZ = (float)CourseOrigin.CourseZ(rider.z);
            _schedule.Reach(seed, riderZ);
            if (!_schedule.IsDue(riderZ)) return;

            ElkSpot spot = _schedule.Spot(seed, rider.x, riderZ);

            // In clear air (midday most of all) the fog would not hide a herd appearing where it
            // was rolled: it stands just past the fog line instead. The spot is a world one from here
            spot.Z = CourseOrigin.WorldZ(ElkSchedule.PastFog(spot.Z, riderZ, Director.FogHidden));
            int count = Layout(spot, seed);
            if (count < ElkRules.MinHerd)
            {
                _schedule.Miss();
                return;
            }

            ElkHerd herd = Take();
            herd.Place(count, _spots, _yaws, spot.Key);
            _active.Add(herd);
            _schedule.Place(seed, riderZ);
        }

        // The elk of a herd at spot that have room to stand, into _spots and _yaws; 0 when the
        // spot will not do at all (no open snow there, another herd close, or someone would see
        // an elk appear)
        private int Layout(ElkSpot spot, int seed)
        {
            if (!Director.IsOpenSnow(spot.X, spot.Z, false)) return 0;
            if (NearAnotherHerd(spot.X, spot.Z)) return 0;

            ElkRules.Arrange(spot.Count, seed, spot.Key, _dx, _dz);
            int count = 0;
            for (int i = 0; i < spot.Count; i++)
            {
                float x = spot.X + _dx[i];
                float z = spot.Z + _dz[i];
                if (!Director.IsOpenSnow(x, z, false)) continue;
                if (!Director.TryGetGround(x, z, out float height, out Vector3 normal) || normal.y < MinNormalY) continue;

                var ground = new Vector3(x, height, z);
                if (!Director.IsClear(ground, StandRadius)) continue;

                if (!Director.OutOfSight(ground, BullHeight)) return 0;

                _spots[count] = ground;
                _yaws[count] = ElkRules.MemberYaw(spot.Yaw, NaturalJitter, seed, spot.Key, i);
                count++;
            }
            return count;
        }

        private bool NearAnotherHerd(float x, float z)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                ElkHerd herd = _active[i];
                if (herd == null || !herd.IsOut) continue;

                Vector3 middle = herd.Centre;
                float dx = middle.x - x;
                float dz = middle.z - z;
                if (dx * dx + dz * dz < HerdGap * HerdGap) return true;
            }
            return false;
        }

        #endregion

        #region The pool

        // A herd to place: a free one, a new one, or (every one out) the oldest one, taken back
        private ElkHerd Take()
        {
            while (_free.Count > 0)
            {
                ElkHerd herd = _free[_free.Count - 1];
                _free.RemoveAt(_free.Count - 1);
                if (herd != null) return herd;
            }

            if (_built < PoolSize || _active.Count == 0) return Build();

            ElkHerd oldest = _active[0];
            _active.RemoveAt(0);
            oldest.Retire();
            return oldest;
        }

        private ElkHerd Build()
        {
            var root = new GameObject("ElkHerd " + _built);
            root.SetActive(false);
            root.transform.SetParent(Director.transform, false);

            var herd = root.AddComponent<ElkHerd>();
            herd.Build(Director, Director.Template(), Director.SnowMaterial());
            _built++;
            return herd;
        }

        // A scripted herd's own rolls, from where it stands
        private static int ScriptKey(Vector3 at)
        {
            return Mathf.FloorToInt(at.x) * 7919 + (int)System.Math.Floor(CourseOrigin.CourseZ(at.z));
        }

        #endregion
    }
}
