using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Storm Mode. A blizzard cuts how far the rider can see (EnvironmentController does that from
    /// the game mode), and a wind blows across the slope that never quite stops: it carries the rider
    /// sideways and turns the board's nose, so going straight takes a hand on the stick, and more of it
    /// in a gust. Each gust is called out a moment ahead on the side it will push toward. Tucking gives
    /// the wind less to push on, and a deep carve holds against it. WindModel decides the wind; this
    /// applies it to the rider, the rail, the snowfall, the HUD, the sound and the hands.
    /// </summary>
    public class StormDirector : MonoBehaviour
    {
        [SerializeField] private int _seed = 42;

        private const float LookEvery = 0.5f;       // s between looks at the course: the section, a lip
        private const float LongPause = 1f;         // s: after a longer one a gust does not pick up where it was

        private WindModel _wind;
        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private RailGrindController _rails;
        private bool _active;
        private readonly WindShelter _shelter = new WindShelter();   // no wind in the lodge, less in the town
        private readonly CliffLull _lull = new CliffLull();             // nor gusts at a cliff's lip
        private TerrainGenerator _terrain;
        private CourseSection _section;
        private float _lookIn;
        private float _pausedAt = -1f;
        private bool _advised;      // what to do about it has been said this run

        private void Awake()
        {
            _wind = new WindModel(_seed);
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted += HandleRunStarted;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnRunStarted -= HandleRunStarted;
            }
        }

        public void SetPlayer(GameObject player)
        {
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _input = player != null ? player.GetComponent<PlayerInput>() : null;
            _rails = player != null ? player.GetComponent<RailGrindController>() : null;
        }

        private void HandleRunStarted()
        {
            GameManager gm = GameManager.Instance;
            _wind = new WindModel(_seed, WindTuning.For(gm != null ? gm.CurrentDifficulty : Difficulty.Normal));
            _shelter.Reset();
            _lull.Reset();
            _section = CourseSection.Mountain;
            _lookIn = 0f;
            _pausedAt = -1f;
            _advised = false;
        }

        // Above or under a lip of the cliff section, where the rider lines up a landing
        private bool NearLip()
        {
            if (_section != CourseSection.Cliffs) return false;
            Vector3 at = _physics.transform.position;
            if (_terrain == null) _terrain = FindAnyObjectByType<TerrainGenerator>();
            return _terrain != null && CliffSectionLayout.NearLip(_terrain.Seed, _terrain.Features, at.x, CourseOrigin.CourseZ(at.z));
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            GameState state = gm != null ? gm.CurrentState : GameState.MainMenu;
            bool storm = gm != null && gm.CurrentMode == GameMode.Storm && _physics != null && _wind != null;

            if (!storm || state != GameState.Playing)
            {
                if (_active) Release(storm && state == GameState.Paused);
                return;
            }

            _active = true;
            if (_pausedAt >= 0f)
            {
                // Back from the pause menu with a hand on the stick at last: no gust to meet at once
                if (Time.unscaledTime - _pausedAt > LongPause) _wind.Lull();
                _pausedAt = -1f;
            }

            float dt = Time.deltaTime;
            Look(dt);
            WindRider rider = Rider();

            // Indoors, and in a tunnel, the wind dies away at once and waits; back outside it starts with a calm spell,
            // so no gust arrives unannounced
            float share = _shelter.Step(IndoorZone.Current != null || IndoorZone.Tunnel != UnderKind.None || RideLevels.RiderUnderIce, dt) * _shelter.StepSection(_section, dt);
            float calm = _lull.Step(NearLip(), _physics.IsGrounded, dt);
            if (share <= 0f) _wind.Lull();
            else if (_lull.Held && _wind.Phase != GustPhase.Blowing) _wind.Hold(dt, rider);
            else _wind.Step(dt, gm.CurrentRun.Distance, rider);

            float reach = share * calm;
            _physics.ExternalVelocity = new Vector3(_wind.Push() * reach, 0f, 0f);
            _physics.ExternalTurn = _wind.Turn() * reach;

            // On a rail the gust goes into the balance: across it, as the rider stands on it
            if (_rails != null) _rails.WindLean = _wind.Direction * _wind.Strength * reach * _physics.transform.right.x;

            if (EnvironmentController.Instance != null)
            {
                EnvironmentController.Instance.WindX = _wind.SnowDrift * share;
            }
            if (GameAudioDirector.Instance != null)
            {
                GameAudioDirector.Instance.AddGust(_wind.Strength * share);
                GameAudioDirector.Instance.SetStormWind(_wind.Steady * share,
                    _wind.Direction * Mathf.Max(_wind.Steady, _wind.Strength) * share);
            }

            Tell();
        }

        /// <summary>
        /// Leaves nothing blowing when the storm stops (game over, another mode). In a pause the snow keeps
        /// its slant: the wind is only held.
        /// </summary>
        private void Release(bool paused)
        {
            if (_physics != null)
            {
                _physics.ExternalVelocity = Vector3.zero;
                _physics.ExternalTurn = 0f;
            }
            if (_rails != null) _rails.WindLean = 0f;

            if (paused)
            {
                if (_pausedAt < 0f) _pausedAt = Time.unscaledTime;
                return;
            }
            _active = false;
            _pausedAt = -1f;
            if (EnvironmentController.Instance != null) EnvironmentController.Instance.WindX = 0f;
        }

        private void Look(float dt)
        {
            _lookIn -= dt;
            if (_lookIn > 0f) return;
            _lookIn = LookEvery;
            _section = CourseMap.SectionAt(CourseOrigin.CourseZ(_physics.transform.position.z));
        }

        // What the rider is doing decides how much of the wind they catch. The model eases between
        // stances, so popping off a kicker out of a tuck is not a jolt.
        private WindRider Rider()
        {
            bool grinding = _rails != null && (_rails.IsGrinding || _rails.IsHopHeld);
            return new WindRider
            {
                SpeedMs = _physics.CurrentSpeed,
                HeadingDeg = Mathf.DeltaAngle(0f, _physics.transform.eulerAngles.y),
                Tucking = _input != null && _input.IsTucking,
                Braking = _input != null && _input.IsBraking,
                Carve = _physics.CarveDepth,
                Airborne = !_physics.IsGrounded && !grinding,
                Grinding = grinding,
                Down = _physics.MovementLocked
            };
        }

        /// <summary>Everything the wind says: the arrows under the distance, the warning, the sound, a nudge in the hands.</summary>
        private void Tell()
        {
            HUDController hud = HUDController.Instance;
            bool right = _wind.Direction > 0;
            bool gusting = _wind.Phase != GustPhase.Calm && !_shelter.Sheltered;

            if (hud != null)
            {
                int arrows = !gusting ? (_wind.Steady > WindText.ShowFrom ? WindText.Steady : 0)
                    : _wind.Phase == GustPhase.Warning ? WindText.Coming : WindText.Most;
                hud.ShowWind(right ? arrows : -arrows);
            }
            if (!gusting) return;

            if (_wind.WarningStarted)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.Play(SoundId.GustWarning);

                // The first one of a run comes with what to do, unless something else is being said
                if (!_advised && hud != null && !hud.IsPromptVisible)
                {
                    _advised = true;
                    hud.ShowPrompt(WindText.Advice(right), WindText.AdviceSeconds);
                }
            }
            if (_wind.GustStarted && GameFeedback.Instance != null) GameFeedback.Instance.TriggerRumble(0.15f, 0.1f, 0.25f);

            // The warning sits on the side the rider is about to be pushed toward
            if (hud != null) hud.ShowHazard(!right, right, _wind.Phase == GustPhase.Warning ? WindText.ComingLabel : WindText.GustLabel);
        }
    }
}
