using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.UI;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The moose: about one every two kilometres, on its own, browsing a few metres beside the line the rider is on
    /// (MooseSchedule says where from the run's seed, groomed runs included), where nobody sees it appear and with
    /// room to run between it and that line. What it does there is MooseActor's. It keeps clear of the elk, the foxes
    /// and the rabbits, and none is placed while a bear is being chased, nor ahead of an avalanche.
    /// </summary>
    public sealed class MooseSpecies : WildlifeSpecies
    {
        /// <summary>The one that is out, and one more for scripted use.</summary>
        private const int PoolSize = 2;

        /// <summary>Room to stand: no tree, rock or park piece this close (it is nearly 3 m long).</summary>
        private const float StandRadius = 1.8f;
        private const float MinNormalY = 0.85f;

        private const float HerdsApart = 80f;
        private const float OthersApart = 45f;

        private readonly List<MooseActor> _active = new List<MooseActor>(PoolSize);
        private readonly List<MooseActor> _free = new List<MooseActor>(PoolSize);
        private readonly MooseSchedule _schedule = new MooseSchedule();
        private bool _scheduled;
        private int _built;
        private int _warmStep;
        private float _sinceDown = MooseRules.AfterAFall;

        internal MooseSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Moose";

        public override int ActiveCount => _active.Count;

        /// <summary>The moose that came last (null: none out).</summary>
        public MooseActor Current => _active.Count > 0 ? _active[_active.Count - 1] : null;

        /// <summary>
        /// For scripted use and tests: a moose at at (its height is the snow's where that is loaded), facing facingYaw
        /// degrees about +Y from +Z, browsing. look: WildlifeArt's moose (0 and 1 bulls, 2 the cow). Works whether or
        /// not natural spawning is on; when the pool is out, the first makes room. Never null.
        /// </summary>
        public MooseActor SpawnMoose(Vector3 at, float facingYaw, int look = 0)
        {
            if (Director.TryGetHeight(at.x, at.z, out float height)) at.y = height;
            return Put(at, facingYaw, look, Mathf.FloorToInt(at.x) * 7919 + (int)System.Math.Floor(CourseOrigin.CourseZ(at.z)));
        }

        internal override void Tick(float dt)
        {
            _sinceDown = Director.RiderDown ? 0f : Mathf.Min(_sinceDown + dt, 60f);
            if (!_scheduled)
            {
                _schedule.Reset(Director.Seed);
                _scheduled = true;
            }

            if (Director.Spawning) TrySpawn();
            Step(dt, true);
        }

        internal override void Coast(float dt)
        {
            Step(dt, false);
        }

        internal override void Shift(Vector3 delta)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i] != null) _active[i].Shift(delta);
            }
        }

        internal override void Show(WildlifeSpotting eyes)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].Body != null) eyes.Look(AnimalKind.Moose, _active[i].Body.TopOfHead);
            }
        }

        internal override void DespawnAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                MooseActor moose = _active[i];
                _active.RemoveAt(i);
                if (moose == null) continue;
                moose.Retire();
                _free.Add(moose);
            }
        }

        internal override void ResetRun()
        {
            base.ResetRun();
            _scheduled = false;
            _sinceDown = MooseRules.AfterAFall;
        }

        internal override bool WarmUp()
        {
            if (_warmStep == 0)
            {
                if (CritterBody.WarmUp(CritterKind.Moose, Director.Template(), Director.SnowMaterial())) _warmStep++;
                return false;
            }
            if (_built == 0) _free.Add(Build());
            return true;
        }

        private void Step(float dt, bool reactive)
        {
            bool may = reactive && MayCharge();
            MooseLevel level = MooseLevel.For(Level());
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                MooseActor moose = _active[i];
                if (moose == null)
                {
                    // Destroyed with the scene
                    _active.RemoveAt(i);
                    continue;
                }

                moose.Tick(dt, reactive, may, level);
                if (moose.IsOut) continue;
                _active.RemoveAt(i);
                _free.Add(moose);
            }
        }

        private static Difficulty Level()
        {
            GameManager game = GameManager.Instance;
            return game != null ? game.CurrentDifficulty : Difficulty.Normal;
        }

        /// <summary>
        /// Whether a moose may lose its temper at the rider now: they are on their board, have been since a while after
        /// the last fall, can steer, are not protected or pulling somebody to the lodge, and the Sasquatch is not
        /// already on their heels (its meter in the red). One danger at a time.
        /// </summary>
        private bool MayCharge()
        {
            if (Director.RiderDown || Director.RiderHeld || _sinceDown < MooseRules.AfterAFall || Towing()) return false;
            CrashHandler crash = Director.RiderCrash;
            if (crash != null && !crash.Vulnerable) return false;
            return Director.SasquatchDistance > ChaseGaps.For(Level()).Danger;
        }

        private bool Towing()
        {
            if (Director.Mode != GameMode.Rescue) return false;
            RescueDirector rescue = RescueDirector.Instance;
            return rescue != null && rescue.Run != null && rescue.Run.State == RescueState.Towing;
        }

        #region Placing

        private void TrySpawn()
        {
            if (_active.Count >= MooseRules.MaxAlive) return;

            WildlifeDirector director = Director;
            int seed = director.Seed;
            float riderZ = director.RiderCourseZ;
            _schedule.Reach(seed, riderZ);
            if (!_schedule.IsDue(riderZ) || director.Bear.Active || director.Mode == GameMode.Avalanche) return;

            Vector3 rider = director.RiderPosition, forward = director.RiderForward;
            float drift = BearPath.LineDrift(forward.x, forward.z);
            MooseSpot spot = _schedule.Spot(seed, rider.x, riderZ, drift, director.FogHidden);
            float z = CourseOrigin.WorldZ(spot.Z);
            float line = rider.x + drift * Mathf.Min(z - rider.z, MooseSchedule.FollowLine);
            if (!CanStand(spot.X, z, line, out Vector3 ground))
            {
                _schedule.Miss();
                return;
            }

            Put(ground, spot.Yaw, spot.Look, spot.Key);
            _schedule.Place(seed, riderZ);
        }

        // Open snow, level enough and clear; free snow all the way to the rider's line; nobody near and nobody looking
        private bool CanStand(float x, float z, float line, out Vector3 ground)
        {
            ground = default;
            WildlifeDirector director = Director;
            if (!director.IsOpenSnow(x, z, true)) return false;
            if (!director.TryGetGround(x, z, out float height, out Vector3 normal) || normal.y < MinNormalY) return false;

            ground = new Vector3(x, height, z);
            if (!director.IsClear(ground, StandRadius)) return false;
            for (int i = 1; i <= 3; i++)
            {
                if (!director.IsFreeSnow(Mathf.Lerp(x, line, i / 3f), z - 3f * i)) return false;
            }
            return !OthersNear(ground) && director.OutOfSight(ground, CritterSize.Of(CritterKind.Moose).Height);
        }

        private bool OthersNear(Vector3 spot)
        {
            IReadOnlyList<ElkHerd> herds = Director.Elk.Herds;
            for (int i = 0; i < herds.Count; i++)
            {
                if (herds[i] == null) continue;
                Vector3 at = herds[i].Centre;
                float dx = at.x - spot.x, dz = at.z - spot.z;
                if (dx * dx + dz * dz < HerdsApart * HerdsApart) return true;
            }
            return Director.Foxes.AnyNear(spot.x, spot.z, OthersApart) || Director.Rabbits.ActiveCount > 0;
        }

        private MooseActor Put(Vector3 at, float facingYaw, int look, int key)
        {
            MooseActor moose = Take();
            moose.Appear(at, facingYaw, look, key);
            _active.Add(moose);
            return moose;
        }

        private MooseActor Take()
        {
            while (_free.Count > 0)
            {
                MooseActor moose = _free[_free.Count - 1];
                _free.RemoveAt(_free.Count - 1);
                if (moose != null) return moose;
            }
            if (_built < PoolSize || _active.Count == 0) return Build();

            MooseActor oldest = _active[0];
            _active.RemoveAt(0);
            oldest.Retire();
            return oldest;
        }

        private MooseActor Build()
        {
            var root = new GameObject("Moose " + _built);
            root.SetActive(false);
            root.transform.SetParent(Director.transform, false);
            var moose = root.AddComponent<MooseActor>();
            moose.Build(Director, Director.Template(), Director.SnowMaterial());
            _built++;
            return moose;
        }

        #endregion
    }
}
