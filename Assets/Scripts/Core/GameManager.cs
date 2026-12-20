using UnityEngine;
using System;

namespace Shredsquatch.Core
{
    public class GameManager : MonoBehaviour, IRecoverable
    {
        public static GameManager Instance { get; private set; }

        [Header("Game State")]
        [SerializeField] private GameState _currentState = GameState.MainMenu;
        [SerializeField] private GameMode _currentMode = GameMode.Standard;

        [Header("References")]
        [SerializeField] private Transform _player;

        public GameState CurrentState => _currentState;
        public GameMode CurrentMode => _currentMode;
        public RunStats CurrentRun { get; private set; } = new RunStats();
        public PlayerProgress Progress { get; private set; } = new PlayerProgress();

        /// <summary>What the most recently finished run changed in the saved progress.</summary>
        public RunResult LastRunResult { get; private set; } = new RunResult();

        /// <summary>Why the most recently finished run ended.</summary>
        public RunEndReason LastEndReason { get; private set; } = RunEndReason.Caught;

        /// <summary>
        /// Set by the menu UI while it exists: it reads the pause key itself (Esc also means
        /// "back" in its sub-pages), so the rider must not toggle pause on the same press.
        /// </summary>
        public bool MenuOwnsPause { get; set; }

        // Events
        public event Action<GameState> OnStateChanged;
        public event Action<float> OnDistanceChanged;
        public event Action OnGameOver;
        public event Action OnRunStarted;

        /// <summary>
        /// The game is back at the title (from the results, the pause menu or an error recovery)
        /// and no run is starting. Raised after the state change. Whatever a run start puts back
        /// at the top of the mountain (the rider, the terrain around them, the camera, what the
        /// last run left lying on the slope) listens to this as well, so the title is shown over
        /// the start line instead of wherever the last run ended.
        /// </summary>
        public event Action OnReturnedToMenu;

        /// <summary>
        /// A run's stats are final and saved (caught, ended from the pause menu, or restarted).
        /// Raised before OnGameOver; a restart raises this without ever entering GameOver.
        /// </summary>
        public event Action OnRunRecorded;

        /// <summary>A coin was picked up; the argument is the run's coin count so far.</summary>
        public event Action<int> OnCoinCollected;

        /// <summary>The run just passed the previous best distance (once per run).</summary>
        public event Action OnBestDistanceBeaten;

        /// <summary>
        /// Something on the slope paid points (ScoreTarget): raised after the points are added, so
        /// the run's trick score already includes them. The points pop up from its Position.
        /// </summary>
        public event Action<TargetScore> OnTargetScored;

        // A first best of a few metres is not worth a fanfare
        private const float MinBestToCelebrateKm = 0.5f;

        private bool _bestBeaten;

        // Shorter runs than this that the player abandoned are not worth a leaderboard entry
        private const float MinRecordedDistanceKm = 0.05f;

        private bool _runRecorded = true;   // nothing to record until a run starts

        // Distance tracking
        private Vector3 _startPosition;
        private float _lastDistanceUpdate;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadProgress();
        }

        private void Start()
        {
            // Register with error recovery system
            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.RegisterRecoverable(this);
            }
        }

        private void OnDestroy()
        {
            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.UnregisterRecoverable(this);
            }
        }

        private void Update()
        {
            if (_currentState == GameState.Playing)
            {
                UpdateRunStats();
            }
        }

        public void StartRun(GameMode mode = GameMode.Standard)
        {
            // Starting over from the pause menu (or mid-run) must not throw the old run away
            if (_currentState == GameState.Playing || _currentState == GameState.Paused)
            {
                RecordRun(RunEndReason.Quit);
            }

            // Restarting from pause would otherwise leave the new run frozen
            Time.timeScale = 1f;

            _currentMode = mode;
            CurrentRun.Reset();
            _lastDistanceUpdate = 0f;
            _runRecorded = false;
            _bestBeaten = false;

            SetState(GameState.Playing);
            SafeExecution.TryInvoke(OnRunStarted, "OnRunStarted");

            // OnRunStarted handlers move the rider back to the spawn point, so measure from there
            if (_player != null)
            {
                _startPosition = _player.position;
            }
        }

        public void PauseGame()
        {
            if (_currentState == GameState.Playing)
            {
                SetState(GameState.Paused);
                Time.timeScale = 0f;
            }
        }

        public void ResumeGame()
        {
            if (_currentState == GameState.Paused)
            {
                SetState(GameState.Playing);
                Time.timeScale = 1f;
            }
        }

        public void EndRun()
        {
            EndRun(RunEndReason.Caught);
        }

        /// <summary>
        /// Finish the run in progress and show its results. Does nothing outside a run.
        /// </summary>
        public void EndRun(RunEndReason reason)
        {
            if (_currentState != GameState.Playing && _currentState != GameState.Paused) return;

            Time.timeScale = 1f;
            RecordRun(reason);

            SetState(GameState.GameOver);
            SafeExecution.TryInvoke(OnGameOver, "OnGameOver");
        }

        /// <summary>
        /// Fold the current run into the saved progress, once. A caught run always counts;
        /// one the player gave up on only counts if it actually went somewhere.
        /// </summary>
        private void RecordRun(RunEndReason reason)
        {
            if (_runRecorded) return;
            _runRecorded = true;

            LastEndReason = reason;

            // Only a run the player gave up on can be too short to count: being caught or
            // falling into a crevasse always ends a real run
            if (reason == RunEndReason.Quit && CurrentRun.Distance < MinRecordedDistanceKm)
            {
                LastRunResult = new RunResult
                {
                    PreviousBestDistance = Progress.BestDistance,
                    PreviousBestTrickScore = Progress.BestTrickScore
                };
                return;
            }

            // Recording and saving should not be silently swallowed:
            // failing here means the player loses earned progress
            try
            {
                LastRunResult = Progress.RecordRun(CurrentRun);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[GameManager] Recording the run failed — progress may be incomplete: {ex.Message}");
            }

            try
            {
                SaveProgress();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[GameManager] SaveProgress failed — run data may be lost: {ex.Message}");
            }

            SafeExecution.TryInvoke(OnRunRecorded, "OnRunRecorded");
        }

        public void ReturnToMenu()
        {
            // Leaving mid-run (pause menu) still banks the distance
            if (_currentState == GameState.Playing || _currentState == GameState.Paused)
            {
                RecordRun(RunEndReason.Quit);
            }

            Time.timeScale = 1f;
            SetState(GameState.MainMenu);

            // Not a run start: nothing here resets the stats, starts the clock or records again
            SafeExecution.TryInvoke(OnReturnedToMenu, "OnReturnedToMenu");
        }

        private void SetState(GameState newState)
        {
            _currentState = newState;
            SafeExecution.TryInvoke(OnStateChanged, newState, "OnStateChanged");
        }

        private void UpdateRunStats()
        {
            if (_player == null) return;

            CurrentRun.RunTime += Time.deltaTime;

            // Calculate distance in kilometers using Z-axis (downhill direction)
            // This accurately tracks how far down the mountain the player has traveled
            // Using Max ensures we only count forward progress (can't go backwards)
            float downhillDistance = Mathf.Max(0f, _player.position.z - _startPosition.z);
            CurrentRun.Distance = downhillDistance / 1000f; // Convert to km

            if (!_bestBeaten && Progress.BestDistance >= MinBestToCelebrateKm && CurrentRun.Distance > Progress.BestDistance)
            {
                _bestBeaten = true;
                SafeExecution.TryInvoke(OnBestDistanceBeaten, "OnBestDistanceBeaten");
            }

            // Notify listeners periodically (every 0.1km)
            if (CurrentRun.Distance - _lastDistanceUpdate >= 0.1f)
            {
                _lastDistanceUpdate = CurrentRun.Distance;
                SafeExecution.TryInvoke(OnDistanceChanged, CurrentRun.Distance, "OnDistanceChanged");
            }
        }

        public void AddTrickScore(int points, int comboLength)
        {
            // Clamp to prevent integer overflow in long sessions
            if (CurrentRun.TrickScore <= int.MaxValue - points)
                CurrentRun.TrickScore += points;
            else
                CurrentRun.TrickScore = int.MaxValue;

            CurrentRun.TrickCount++;

            if (comboLength > CurrentRun.MaxCombo)
            {
                CurrentRun.MaxCombo = comboLength;
            }
        }

        /// <summary>
        /// Points for something that is not a trick (a close call, hopping a boulder): they count
        /// toward the trick score without counting as a trick landed.
        /// </summary>
        public void AddBonusScore(int points)
        {
            if (points <= 0) return;

            if (CurrentRun.TrickScore <= int.MaxValue - points)
                CurrentRun.TrickScore += points;
            else
                CurrentRun.TrickScore = int.MaxValue;
        }

        /// <summary>
        /// A target on the slope was hit (a snowman knocked down, a sign hit, a balloon popped, a
        /// Christmas tree's lights put out, the Sasquatch stunned). Its points go into the trick
        /// score, it is counted in the run's stats, and OnTargetScored lets the popups and sounds
        /// react. Only while riding; each object should pay once, which the caller keeps track of.
        /// Returns false (and does nothing) outside a run.
        /// </summary>
        public bool ScoreTarget(ScoreTargetKind kind, int points, Vector3 position, string label = null)
        {
            if (_currentState != GameState.Playing) return false;

            AddBonusScore(points);
            CurrentRun.RecordTarget(points);
            SafeExecution.TryInvoke(OnTargetScored, new TargetScore(kind, points, position, label), "OnTargetScored");
            return true;
        }

        /// <summary>
        /// The rider wiped out (called by CrashHandler for every tumble): the run's stretch
        /// without a wipeout starts over, which is what the no-crash streak is counted from.
        /// </summary>
        public void RecordWipeout()
        {
            if (_currentState != GameState.Playing) return;

            CurrentRun.RecordWipeout();
        }

        public void UpdateMaxSpeed(float speed)
        {
            if (speed > CurrentRun.MaxSpeed)
            {
                CurrentRun.MaxSpeed = speed;
            }
        }

        public void CollectCoin()
        {
            CurrentRun.CoinsCollected++;
            // Clamp to prevent integer overflow
            if (CurrentRun.TrickScore <= int.MaxValue - Constants.Score.CoinValue)
                CurrentRun.TrickScore += Constants.Score.CoinValue;

            SafeExecution.TryInvoke(OnCoinCollected, CurrentRun.CoinsCollected, "OnCoinCollected");
        }

        /// <summary>
        /// The time of day where the rider is now. The day repeats every 12 km (DayCycle): dawn
        /// for the first 3 km of each, midday to 6, dusk to 10 and night to 12.
        /// </summary>
        public TimeOfDay GetTimeOfDay()
        {
            return Shredsquatch.Rendering.DayCycle.PhaseAt(CurrentRun.Distance);
        }

        public float GetVisibilityRange()
        {
            return GetTimeOfDay() switch
            {
                TimeOfDay.Dawn => Constants.Visibility.Dawn,
                TimeOfDay.Midday => Constants.Visibility.Midday,
                TimeOfDay.Dusk => Constants.Visibility.Dusk,
                TimeOfDay.Night => Progress.NightModeUnlocked ? Constants.Visibility.Night : Constants.Visibility.NightNoHeadlamp,
                _ => Constants.Visibility.Dawn
            };
        }

        private void SaveProgress()
        {
            string json = JsonUtility.ToJson(Progress);
            PlayerPrefs.SetString("PlayerProgress", json);
            PlayerPrefs.Save();
        }

        private void LoadProgress()
        {
            if (PlayerPrefs.HasKey("PlayerProgress"))
            {
                try
                {
                    string json = PlayerPrefs.GetString("PlayerProgress");
                    Progress = JsonUtility.FromJson<PlayerProgress>(json) ?? new PlayerProgress();
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[GameManager] Corrupt save data, resetting progress: {ex.Message}");
                    Progress = new PlayerProgress();
                }
            }
            else
            {
                Progress = new PlayerProgress();
            }
        }

        public void SetPlayerReference(Transform player)
        {
            _player = player;
        }

        /// <summary>
        /// IRecoverable implementation - reset game to a safe state.
        /// </summary>
        public void AttemptRecovery()
        {
            // Reset time scale
            Time.timeScale = 1f;

            // If we were playing, end the run gracefully
            if (_currentState == GameState.Playing || _currentState == GameState.Paused)
            {
                // Bank whatever the interrupted run achieved (this also saves)
                SafeExecution.Try(() => RecordRun(RunEndReason.Quit), "RecoveryRecord");

                // Return to menu, and to the top of the mountain like any other way back to it
                _currentState = GameState.MainMenu;
                SafeExecution.TryInvoke(OnStateChanged, _currentState, "RecoveryStateChange");
                SafeExecution.TryInvoke(OnReturnedToMenu, "RecoveryReturnToMenu");
            }

            // Reset run stats
            CurrentRun.Reset();
            _lastDistanceUpdate = 0f;
            _runRecorded = true;

            Debug.Log("[GameManager] Recovery complete - returned to safe state");
        }
    }
}
