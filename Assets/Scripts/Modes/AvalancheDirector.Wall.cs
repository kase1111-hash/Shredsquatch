using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The wall of snow that comes after the rider in the Sasquatch's place on all but Easy (GameModes.HasWall).
    /// AvalancheFront decides where it is; this tells it about the rider, closes the weather in as it gets near
    /// (FrontWeather), has it drawn (AvalancheWall) and ends the run under it (AvalancheBurial). Far ahead of it the
    /// boulders come as ever; with it close behind no more are sent.
    /// </summary>
    public partial class AvalancheDirector
    {
        private const float BreakVolume = 0.55f, RushVolume = 1f;
        private const float BreakShake = 1.6f;

        // How fast the snow in the air thickens and thins with how near the wall is, a second
        private const float HazeRate = 0.6f;

        // Buried: this long the snow still hangs in the air (s), so that the patrol is seen coming
        private const float HazeAfter = 1.2f;

        private readonly AvalancheFront _front = new AvalancheFront();
        private AvalancheWall _wall;
        private AvalancheBurial _burial;
        private bool _walled;           // this run has one
        private float _near;            // as the haze has it
        private bool _hazy;
        private float _sinceBuried;

        /// <summary>The wall that is after the rider now, for the HUD and the sound; null while there is none.</summary>
        public static AvalancheFront Wall { get; private set; }

        /// <summary>The end of a run under it, as it is seen; null until a run has had a wall.</summary>
        public static AvalancheBurial Burial { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Wall = null;
            Burial = null;
        }

        /// <summary>How it is drawn (for tests); null until a run has had a wall.</summary>
        public AvalancheWall WallView => _wall;

        private void ResetWall()
        {
            GameManager gm = GameManager.Instance;
            _walled = gm != null && gm.CurrentState != GameState.MainMenu && gm.CurrentState != GameState.Film
                && GameModes.HasWall(gm.CurrentMode, gm.CurrentDifficulty);
            _front.Reset(gm != null ? gm.CurrentDifficulty : Difficulty.Normal);
            if (_sim != null) _sim.Hold = false;
            Wall = null;
            _sinceBuried = 0f;
            Haze(0f, 0f);
            if (_wall != null) _wall.Hide();
            if (_burial != null) _burial.Clear();
            if (_walled) MakeWall();
        }

        // On objects of their own, in the world: what hangs under this one is boulders
        private void MakeWall()
        {
            if (_wall == null) _wall = new GameObject("Avalanche Wall").AddComponent<AvalancheWall>();
            if (_burial == null) _burial = new GameObject("Avalanche Burial").AddComponent<AvalancheBurial>();
            _wall.Attach(_terrain, _rider);
            _burial.Attach(_terrain, _rider);
            Burial = _burial;
        }

        private void RemoveWall()
        {
            if (_wall != null) Destroy(_wall.gameObject);
            if (_burial != null) Destroy(_burial.gameObject);
            if (Burial == _burial) Burial = null;
            if (Wall == _front) Wall = null;
            Haze(0f, 0f);
        }

        private void HandleRunKept(KeptRun run)
        {
            if (_walled) _front.Keep(run);
        }

        private void HoldWall()
        {
            if (_walled && GameManager.Instance != null) _front.HoldAtLeast(ChaseTuning.For(GameManager.Instance.CurrentDifficulty).LodgeMinGap);
        }

        private void TakeUpWall(KeptRun run)
        {
            if (_walled && _rider != null) _front.Restore(run, CourseOrigin.CourseZ(_rider.position.z), (float)(run.Metres / 1000.0));
        }

        /// <summary>One frame of a run. True when it has just ended under the snow.</summary>
        private bool StepWall(GameManager gm, float dt)
        {
            if (!_walled) return false;

            // Drawn from its own object, made one part a frame, long before the wall breaks loose
            if (_wall.Prepare()) _burial.Prepare();

            Vector3 at = _rider.position;
            _front.Step(dt, new FrontRider
            {
                Z = CourseOrigin.CourseZ(at.z),
                Km = gm.CurrentRun.Distance,
                Down = _crash != null && (_crash.IsInRagdoll || _crash.IsRecovering),
                Indoors = IndoorZone.Current != null,
                Covered = RideLevels.RiderUnderIce || IndoorZone.Sheltered || _physics.InCrevasse,
                Grade = (float)CourseMap.Grade(_front.Active ? _front.Z : CourseOrigin.CourseZ(at.z)),
                Footing = _terrain != null && _front.Active ? ChaseRules.Footing(_terrain.Seed, _terrain.Features, at.x, _front.Z) : 1f
            });

            if (_front.Broke) BreakLoose();
            if (_front.Caught)
            {
                Bury(gm);
                return true;
            }

            Wall = _front.Active ? _front : null;
            _sim.Hold = _front.IsClose;

            bool seen = _front.Active && !_front.Held;
            if (seen) _wall.Show(_front.Z);
            else _wall.Hide();

            Haze(_front.Near, dt);
            if (!seen) return false;
            _wall.Throw(dt, _physics.Velocity, FrontWeather.Balls(_front.Near, TerrainLight));
            _wall.Blow(dt, _physics.Velocity, FrontWeather.Gusts(_front.Near, TerrainLight));
            if (GameFeedback.Instance != null) GameFeedback.Instance.WallBehind(_front.Gap);
            return false;
        }

        private static bool TerrainLight => TerrainGenerator.LightTreeLine;

        private void BreakLoose()
        {
            Play(SoundId.BoulderWarning, WarningVolume);
            Play(SoundId.AvalancheRush, BreakVolume);
            Shake(BreakShake);
            if (HUDController.Instance != null) HUDController.Instance.AnnounceAvalanche();
        }

        private void Bury(GameManager gm)
        {
            Wall = null;
            _sinceBuried = 0f;
            _wall.ClearSnowballs();
            _sim.Clear();
            _bodies.Clear();
            Play(SoundId.AvalancheRush, RushVolume);
            if (GameFeedback.Instance != null) GameFeedback.Instance.WallCaught();

            // It has to be there when the end of the run looks for something to show
            _burial.Begin();
            gm.EndRun(RunEndReason.Buried);
        }

        // Paused it stands; over the results the wall is gone behind the white, and the air clears for the patrol
        private void RestWall(GameManager gm)
        {
            if (!_walled || gm.CurrentState != GameState.GameOver) return;
            Wall = null;
            if (!_front.Caught)
            {
                // The run was given up: it does not come on, no snowball hangs in the air, and nobody is in the fog any more
                _wall.Hide();
                Haze(0f, Time.deltaTime);
                return;
            }
            _sinceBuried += Time.deltaTime;
            if (_sinceBuried > BurialScene.Laid) _wall.Hide();
            else _wall.Show(_front.Z + 30.0 * _sinceBuried);
            Haze(_sinceBuried < HazeAfter ? _near : 0f, Time.deltaTime);
        }

        // Eased, and let go of once it is done: whatever the weather is, is the weather's
        private void Haze(float near, float dt)
        {
            _near = dt > 0f ? Mathf.MoveTowards(_near, near, HazeRate * dt) : near;
            EnvironmentController sky = EnvironmentController.Instance;
            if (sky == null) return;
            if (_near > 0.001f)
            {
                _hazy = true;
                sky.SetHaze(FrontWeather.Sees(_near), FrontWeather.Overcast(_near), FrontWeather.Snow(_near));
            }
            else if (_hazy)
            {
                _hazy = false;
                sky.ClearHaze();
            }
        }
    }
}
