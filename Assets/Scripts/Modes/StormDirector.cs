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
    /// the game mode) and gusts shove them sideways. Each gust is called out a moment ahead on the
    /// side it will push toward; tucking gives the wind less to push on. WindModel decides the
    /// gusts; this applies them to the rider, the snowfall, the HUD and the sound.
    /// </summary>
    public class StormDirector : MonoBehaviour
    {
        [SerializeField] private int _seed = 42;

        private WindModel _wind;
        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private RailGrindController _rails;
        private bool _active;
        private readonly WindShelter _shelter = new WindShelter();   // no gusts in the lodge
        private readonly CliffLull _lull = new CliffLull();             // nor at a cliff's lip
        private TerrainGenerator _terrain;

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
            if (_wind != null) _wind.Reset();
            _shelter.Reset();
            _lull.Reset();
        }

        // Above or under a lip of the cliff section, where the rider lines up a landing
        private bool NearLip()
        {
            Vector3 at = _physics.transform.position;
            double z = CourseOrigin.CourseZ(at.z);
            if (CourseMap.SectionAt(z) != CourseSection.Cliffs) return false;
            if (_terrain == null) _terrain = FindAnyObjectByType<TerrainGenerator>();
            return _terrain != null && CliffSectionLayout.NearLip(_terrain.Seed, _terrain.Features, at.x, z);
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            bool storming = gm != null && gm.CurrentMode == GameMode.Storm
                && gm.CurrentState == GameState.Playing && _physics != null && _wind != null;

            if (!storming)
            {
                if (_active)
                {
                    // Leave nothing blowing when the storm stops (pause, game over, another mode)
                    _active = false;
                    if (_physics != null) _physics.ExternalVelocity = Vector3.zero;
                    if (EnvironmentController.Instance != null) EnvironmentController.Instance.WindX = 0f;
                }
                return;
            }

            _active = true;

            // What the rider is doing decides how much of the gust they catch. The model eases
            // between stances, so popping off a kicker out of a tuck is not a sideways jolt.
            bool tucking = _input != null && _input.IsTucking;
            bool down = _physics.MovementLocked;                    // wiped out: barely pushed along
            bool grinding = _rails != null && _rails.IsGrinding;    // and a rail can still be held
            float exposure = WindModel.TargetExposure(tucking, !_physics.IsGrounded, down, grinding);

            // Indoors the wind dies away at once and waits; back outside it starts with a calm spell,
            // so no gust arrives unannounced
            float share = _shelter.Step(IndoorZone.Current != null, Time.deltaTime);
            float calm = _lull.Step(NearLip(), _physics.IsGrounded, Time.deltaTime);
            bool blowing = _wind.Phase == GustPhase.Blowing;
            if (share > 0f && (blowing || !_lull.Held)) _wind.Step(Time.deltaTime, gm.CurrentRun.Distance, exposure);
            else _wind.Lull();
            _physics.ExternalVelocity = new Vector3(_wind.Push() * share * calm, 0f, 0f);

            if (EnvironmentController.Instance != null)
            {
                EnvironmentController.Instance.WindX = _wind.SnowDrift * share;
            }

            if (_shelter.Sheltered) return;

            if (_wind.WarningStarted && AudioManager.Instance != null)
            {
                AudioManager.Instance.Play(SoundId.GustWarning);
            }

            if (GameAudioDirector.Instance != null)
            {
                GameAudioDirector.Instance.AddGust(_wind.Strength);
            }

            // The warning sits on the side the rider is about to be pushed toward
            if (_wind.Phase != GustPhase.Calm && HUDController.Instance != null)
            {
                bool right = _wind.Direction > 0;
                HUDController.Instance.ShowHazard(!right, right, _wind.Phase == GustPhase.Warning ? "GUST COMING" : "GUST");
            }
        }
    }
}
