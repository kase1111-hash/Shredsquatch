using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The bear the rider chases: a few times a run one waits ahead, breaks into a run down the
    /// slope as the rider comes, and is as hard for the rider to catch as the rider is for the
    /// Sasquatch. Ride into it to tag it (points); a throw trips it for a moment.
    ///
    /// The meetings come on a schedule rolled from the run's seed (BearSchedule: Standard runs
    /// only, at most three on the mountain and then one in each cycle's tree line). When one is
    /// due the bear is placed out of sight ahead, past the fog line on the rider's line, on open
    /// snow with room to stand (groomed runs allowed), facing down the slope; nowhere to put it,
    /// and it is tried again a little further on. One bear (BearActor) is built once and reused,
    /// so a meeting costs no more than a spawn.
    /// </summary>
    public sealed class BearSpecies : WildlifeSpecies
    {
        /// <summary>Spots tried ahead of the rider before the meeting is put off.</summary>
        private const int PlaceAttempts = 4;

        /// <summary>Scripted bears roll their weave and their way off from serials past any natural meeting's.</summary>
        private const int ScriptedSerials = 100;

        private readonly BearSchedule _schedule = new BearSchedule(0);
        private bool _scheduleSet;
        private BearActor _actor;
        private int _scripted;

        internal BearSpecies(WildlifeDirector director) : base(director)
        {
        }

        public override string Name => "Bear";

        public override int ActiveCount => _actor != null && _actor.InUse ? 1 : 0;

        /// <summary>The chase as the HUD shows it (default: no chase).</summary>
        public BearStatus Status => _actor != null ? _actor.Status : default;

        /// <summary>The bear out on the slope now (null while there is none).</summary>
        public BearActor Current => _actor != null && _actor.InUse ? _actor : null;

        /// <summary>
        /// For scripted use and tests: a bear at at (stood on the snow when there is snow there),
        /// facing headingYaw degrees about +Y from +Z (0: straight down the slope), waiting for the
        /// rider; it startles when the rider comes within BearChase.StartleGap, or at
        /// BearActor.Startle. Any bear out now is taken away first (its chase, if any, ends without
        /// a word). Put it within WildlifeRules.DespawnDistance of the rider, or it is cleared away
        /// on the next frame of a run. Works whether or not natural spawning is on.
        /// </summary>
        public BearActor SpawnBear(Vector3 at, float headingYaw)
        {
            BearActor actor = EnsureActor();
            if (actor.InUse) actor.Deactivate();

            actor.Activate(at, headingYaw, ScriptedSerials + _scripted);
            _scripted++;
            return actor;
        }

        internal override void Tick(float dt)
        {
            if (Director.Spawning) Schedule();
            if (_actor != null && _actor.InUse) _actor.Tick(dt);
        }

        internal override void Coast(float dt)
        {
            if (_actor != null && _actor.InUse) _actor.Coast(dt);
        }

        internal override void Show(WildlifeSpotting eyes)
        {
            BearActor bear = Current;
            if (bear != null && bear.Body != null) eyes.Look(AnimalKind.Bear, bear.Body.TopOfHead);
        }

        internal override void DespawnAll()
        {
            if (_actor != null && _actor.InUse) _actor.Deactivate();
        }

        internal override void ResetRun()
        {
            base.ResetRun();
            _scheduleSet = false;
            _scripted = 0;
        }

        internal override bool WarmUp()
        {
            if (!CritterBody.WarmUp(CritterKind.Bear, Director.Template(), Director.SnowMaterial())) return false;

            EnsureActor();
            return true;
        }

        // A bear due now? Then out it goes, or the meeting is put off a little
        private void Schedule()
        {
            // The run's seed is only known once its slope is built: roll the schedule on the first
            // frame of the run, and again if the slope changes before any bear came
            int seed = Director.Seed;
            if (!_scheduleSet || (_schedule.Count == 0 && _schedule.Seed != seed))
            {
                _schedule.Reset(seed);
                _scheduleSet = true;
            }

            var riderZ = (float)CourseOrigin.CourseZ(Director.RiderPosition.z);
            BearCall call = _schedule.Check(riderZ, Director.Mode, Director.SasquatchDistance, Director.RiderDown,
                ActiveCount > 0);
            if (call == BearCall.Wait) return;

            if (call == BearCall.Place && TryPlace(_schedule.Serial(riderZ)))
            {
                _schedule.Placed(riderZ);
                return;
            }
            _schedule.Postpone(riderZ);
        }

        internal override void Shift(Vector3 delta)
        {
            if (_actor != null && _actor.InUse) _actor.Shift(delta);
        }

        // Out of sight ahead on the rider's line, on open snow with room to stand
        private bool TryPlace(int index)
        {
            Vector3 rider = Director.RiderPosition;
            Vector3 forward = Director.RiderForward;
            float drift = BearPath.LineDrift(forward.x, forward.z);
            float fog = Director.FogHidden;
            float height = CritterSize.Of(CritterKind.Bear).Height;

            for (int attempt = 0; attempt < PlaceAttempts; attempt++)
            {
                float ahead = BearPath.PlaceAhead(fog, Director.Roll(index, attempt, WildlifeRules.SaltBearPlace));
                float side = BearPath.PlaceSide(Director.Roll(index, attempt, WildlifeRules.SaltBearSide));
                float z = rider.z + ahead;
                float x = rider.x + drift * ahead + side;

                if (!Director.IsOpenSnow(x, z, true)) continue;
                if (!Director.TryGetHeight(x, z, out float ground)) continue;

                var at = new Vector3(x, ground, z);
                if (!Director.IsClear(at, BearPath.ClearRadius)) continue;
                if (!Director.OutOfSight(at, height)) continue;

                EnsureActor().Activate(at, 0f, index);
                return true;
            }
            return false;
        }

        // The one bear, built on first need (or ahead of time at a quiet moment)
        private BearActor EnsureActor()
        {
            if (_actor != null) return _actor;

            var go = new GameObject("Bear");
            go.layer = 0;
            go.SetActive(false);
            go.transform.SetParent(Director.transform, false);

            _actor = go.AddComponent<BearActor>();
            _actor.Build(Director);
            return _actor;
        }
    }
}
