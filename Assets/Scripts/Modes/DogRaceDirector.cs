using System;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Runs the dogsled race (GameMode.DogSled): the sleds at the gate, the rivals, the laps, and in every other mode the camp of the musher who
    /// cannot race, at the head of the ice river, where the sled is to be had. DogRaceLine has the way, DogRaceClock and DogRaceRivals the race
    /// itself; this holds the rider at the start, moves what is seen (DogRaceDirector.Rivals, .Camp) and tells the rest of the game (DogRaceEvents).
    /// </summary>
    [DefaultExecutionOrder(12)]     // after the rider has been posed, before the camera moves (20)
    public partial class DogRaceDirector : MonoBehaviour
    {
        public static DogRaceDirector Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        // From this quality level on things cast shadows
        private const int HighQuality = 2;
        private const string LitShader = "Universal Render Pipeline/Lit";

        private readonly DogRaceClock _clock = new DogRaceClock();
        private readonly DogRaceRivals _rivals = new DogRaceRivals();
        private Transform _rider;
        private TerrainGenerator _terrain;
        private GameManager _manager;
        private GameObject _player;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private Material _template;
        private bool _templateSearched;
        private bool _failed;

        /// <summary>How far the race has come: Off in every other mode.</summary>
        public DogRaceState State { get; private set; }

        /// <summary>There is a race.</summary>
        public bool IsOn => State != DogRaceState.Off;

        /// <summary>How much of the way down is worked out, 0 to 1, while GettingReady.</summary>
        public float ReadyShare { get; private set; }

        /// <summary>Seconds to the start, while Counting.</summary>
        public float CountLeft { get; private set; }

        /// <summary>The laps, their times and splits; the rivals and where they are. Only of use while IsOn.</summary>
        public DogRaceClock Clock => _clock;
        public DogRaceRivals Rivals => _rivals;

        /// <summary>The rider's place among the four (1 to 4), and course z of the sled.</summary>
        public int Place { get; private set; } = 1;
        public double RiderZ { get; private set; }

        #region Life

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            _manager = GameManager.Instance;
            if (_manager == null) return;
            _manager.OnRunStarted += HandleRunStarted;
            _manager.OnReturnedToMenu += HandleReturnedToMenu;
            _manager.OnRunRecorded += HandleRunRecorded;
            _manager.OnRunKept += HandleRunKept;
            _manager.OnRunContinued += HandleRunContinued;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_manager != null)
            {
                _manager.OnRunStarted -= HandleRunStarted;
                _manager.OnReturnedToMenu -= HandleReturnedToMenu;
                _manager.OnRunRecorded -= HandleRunRecorded;
                _manager.OnRunKept -= HandleRunKept;
                _manager.OnRunContinued -= HandleRunContinued;
            }
            ClearBodies();
            _camp?.Clear();
            if (Instance == this) Instance = null;
        }

        public void SetPlayer(GameObject player)
        {
            _player = player;
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _template = null;
            _templateSearched = false;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        // The world moved: what is seen goes with it. The race itself is kept on the course
        private void HandleShifted(Vector3 delta)
        {
            ShiftBodies(delta);
            _camp?.Shift(delta);
        }

        private void Fail(Exception e)
        {
            _failed = true;
            Debug.LogWarning("[DogRaceDirector] No dogsled race and no camp for the rest of the session: " + e.Message);
            Stop();
            _camp?.Hide();
        }

        #endregion

        #region Runs

        private void HandleReturnedToMenu()
        {
            Stop();
            LeaveCamp();
        }

        // The results are up: the clock has stopped and nobody is told of anything more, but it all stands there still, the rider on the sled
        private void HandleRunRecorded()
        {
            if (IsOn) SetState(DogRaceState.Off);
        }

        private void HandleRunStarted()
        {
            Stop();
            LeaveCamp();
            if (_failed || _manager == null || _manager.CurrentMode != GameMode.DogSled) return;
            BeginRace();
        }

        private void HandleRunKept(KeptRun run)
        {
            if (run == null || !IsOn) return;
            KeepRace(run.Race ??= new KeptRace());
        }

        private void HandleRunContinued(KeptRun run)
        {
            if (run != null && IsOn && run.Race != null && run.Race.On) RideOn(run.Race);
        }

        /// <summary>No race any more: nobody at the gate, nothing on the way, the rider on what they have picked.</summary>
        private void Stop()
        {
            LetGo();
            EndRace();
            SetState(DogRaceState.Off);
        }

        private void SetState(DogRaceState state)
        {
            if (State == state) return;
            State = state;
            DogRaceEvents.Raise(state);
        }

        #endregion

        #region Per frame

        private void LateUpdate()
        {
            if (_failed || _manager == null || _terrain == null) return;
            GameState state = _manager.CurrentState;
            try
            {
                if (state == GameState.Playing && _rider != null) Ride();
                else if (_ahead) PrepareAhead(state == GameState.Paused || state == GameState.MainMenu ? StillMs : RidingMs);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void Ride()
        {
            float dt = Time.deltaTime, now = Time.time;
            Vector3 rider = _rider.position;
            double z = CourseOrigin.CourseZ(rider.z);
            if (IsOn) Race(rider, z, dt, now);
            else if (_ahead) PrepareAhead(RidingMs);
            if (!_failed) Camp(rider, z, dt, now);
        }

        #endregion

        // A lit material of the rider's to copy
        private Material Template()
        {
            if (_templateSearched || _player == null) return _template;
            _templateSearched = true;
            Renderer[] renderers = _player.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material material = renderers[i] != null ? renderers[i].sharedMaterial : null;
                if (material == null || material.shader == null || material.shader.name != LitShader || material.renderQueue >= 3000) continue;
                _template = material;
                break;
            }
            return _template;
        }

        private static bool Shadows => QualitySettings.GetQualityLevel() >= HighQuality;
    }
}
