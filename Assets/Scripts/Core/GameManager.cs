using UnityEngine;
using System;
using Shredsquatch.Modes;
using Shredsquatch.Lake.Curling;
using Shredsquatch.MiniGames;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Core
{
    [DefaultExecutionOrder(5)]      // after the physics (0) has moved the rider: the clock and the distance are of this frame
    public partial class GameManager : MonoBehaviour, IRecoverable
    {
        public static GameManager Instance { get; private set; }

        [Header("Game State")]
        [SerializeField] private GameState _currentState = GameState.MainMenu;
        [SerializeField] private GameMode _currentMode = GameMode.Standard;

        [Header("References")]
        [SerializeField] private Transform _player;

        public GameState CurrentState => _currentState;
        public GameMode CurrentMode => _currentMode;

        /// <summary>How hard the run is, set before OnRunStarted. Between runs: the last one's.</summary>
        public Difficulty CurrentDifficulty { get; private set; }
        public RunStats CurrentRun { get; private set; } = new RunStats();
        public PlayerProgress Progress { get; private set; } = new PlayerProgress();

        /// <summary>What the most recently finished run changed in the saved progress.</summary>
        public RunResult LastRunResult { get; private set; } = new RunResult();

        /// <summary>Why the most recently finished run ended.</summary>
        public RunEndReason LastEndReason { get; private set; } = RunEndReason.Caught;

        /// <summary>
        /// The run being ridden, null while nobody is riding (menus, a paused run, the results).
        /// What the rider does is counted through this, so nothing lands on a run that is over.
        /// </summary>
        public RunStats LiveRun => _currentState == GameState.Playing ? CurrentRun : null;

        /// <summary>
        /// How the last BuyCoffee of this run went. It keeps a sale that finished the game apart from
        /// one that did not while the receipt is up, so nothing the player sees may be read from it then.
        /// </summary>
        public CoffeeSale LastSale { get; private set; } = CoffeeSale.None;

        /// <summary>The game the run is paused for (StartCurling, StartMiniGame); None while it is ridden, or paused for anything else.</summary>
        public MiniGameKind AtGame { get; private set; }

        /// <summary>...the curling on the lake, which has a director and a page of its own.</summary>
        public bool AtCurling => AtGame == MiniGameKind.Curling;

        /// <summary>Which mini games have been played on this run's last lake and in its last lodge.</summary>
        public MiniGameVisit GameVisit { get; } = new MiniGameVisit();

        /// <summary>The ice river whose gauntlet was the last to pay on this run (YukigassenPay.River), or -1.</summary>
        public long GauntletPaid { get; private set; } = -1;

        /// <summary>
        /// How far down the run is (m), taken in the same moment as its clock (CurrentRun.RunSeconds).
        /// CurrentRun.Distance is the same in kilometres, and rounds to a few millimetres or worse.
        /// </summary>
        public double RunMetres { get; private set; }

        /// <summary>
        /// The pace of the best run on the mountain (GameModes.IsMountain) that was recorded on the current
        /// run's difficulty, or null when there is none yet.
        /// </summary>
        public GhostTape BestTape => BestTapeFor(CurrentDifficulty);

        /// <summary>The same for any difficulty. Read from the store when it is first asked for.</summary>
        public GhostTape BestTapeFor(Difficulty difficulty)
        {
            int at = (int)difficulty;
            if (!_tapeLoaded[at])
            {
                _tapeLoaded[at] = true;
                _bestTapes[at] = GhostTapeStore.Load(difficulty);
            }
            return _bestTapes[at];
        }

        /// <summary>
        /// Set by the menu UI while it exists: it reads the pause key itself (Esc also means
        /// "back" in its sub-pages), so the rider must not toggle pause on the same press.
        /// </summary>
        public bool MenuOwnsPause { get; set; }

        /// <summary>
        /// The last run was given up by the game after a fault rather than by the rider, which the title
        /// then says. Until the next run starts.
        /// </summary>
        public bool RunCutShort { get; private set; }

        // Events
        public event Action<GameState> OnStateChanged;
        public event Action<float> OnDistanceChanged;
        public event Action OnGameOver;
        public event Action OnRunStarted;

        /// <summary>
        /// The slope is cleared: the closing film is about to have it to itself (the state is Film), or
        /// the game is back at the title (from the results, the pause menu or an error recovery)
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

        /// <summary>The run just passed its difficulty's previous best distance (once per run).</summary>
        public event Action OnBestDistanceBeaten;

        /// <summary>
        /// Something on the slope paid points (ScoreTarget): raised after the points are added, so
        /// the run's trick score already includes them. The points pop up from its Position.
        /// </summary>
        public event Action<TargetScore> OnTargetScored;

        /// <summary>
        /// The rider asked for a coffee: TooPoor, or a sale. Raised before a sale pauses the run, so
        /// the menu knows to put the receipt up in place of the pause page.
        /// </summary>
        public event Action<CoffeeSale> OnCoffeeSale;

        /// <summary>A game of curling was played to its end, and how it went. The run is still paused for it.</summary>
        public event Action<CurlingResult> OnCurlingFinished;

        /// <summary>
        /// Something counted in a mini game (NoteMiniGame), and how it stands: a heavy fish or a bullseye is worth
        /// telling of whether the game is played out or not. The run is still paused for it.
        /// </summary>
        public event Action<MiniGameResult> OnMiniGameNoted;

        /// <summary>A mini game was played to its end, and paid for. The run is still paused for it.</summary>
        public event Action<MiniGameResult> OnMiniGameFinished;

        /// <summary>A snow gauntlet was ridden to its end, and paid for.</summary>
        public event Action<YukigassenScore> OnYukigassenFinished;

        /// <summary>
        /// The rider came on to the bike shop's mat: TooPoor (the ride goes on), or CanBuy or Owned, raised
        /// before the run pauses, so the menu knows to put the shop up in place of the pause page.
        /// </summary>
        public event Action<BikeSale> OnBikeShop;

        /// <summary>The snow bike was bought, and saved.</summary>
        public event Action OnSnowBikeBought;

        // The animals and the slaloms report on static events: this keeps the run's counts of them
        private readonly RunCounter _counter = new RunCounter();

        // A first best of a few metres is not worth a fanfare
        private const float MinBestToCelebrateKm = 0.5f;

        private bool _bestBeaten;

        // Where the mini game that is on is played, and whether it has paid
        private int _gameCycle, _gameLane;
        private bool _gamePaid;

        // The heaviest fish before this game: one is kept as it is landed, so at the end the record is this game's already (g)
        private int _fishToBeat;

        // The run's pace, kept in case it turns out the best one
        private readonly GhostRecorder _recorder = new GhostRecorder();
        private readonly GhostTape[] _bestTapes = new GhostTape[Difficulties.Order.Length];     // by Difficulty
        private readonly bool[] _tapeLoaded = new bool[Difficulties.Order.Length];

        // Shorter runs than this that the player abandoned are not worth a leaderboard entry
        private const float MinRecordedDistanceKm = KeptRunRules.LeastKm;

        private bool _runRecorded = true;   // nothing to record until a run starts

        // Distance tracking
        private double _startCourseZ;   // course z of the rider as the run starts, wherever the world has moved to since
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
            FindCutOffRun();
            _counter.Listen(this);
        }

        private void Start()
        {
            // Register with error recovery system
            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.RegisterRecoverable(this);
            }

            if (KeptRunStore.Enabled) KeptRunKeeper.Ensure();
        }

        private void OnDestroy()
        {
            _counter.Stop();

            if (ErrorRecoveryManager.Instance != null)
            {
                ErrorRecoveryManager.Instance.UnregisterRecoverable(this);
            }

            // "Instance?." does not see that an object is destroyed: it would go on asking this one, and hear of a run
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_currentState == GameState.Playing)
            {
                UpdateRunStats();
            }
            else if (_cutOffWaits)
            {
                BankWhatCannotBeRiddenOn();
            }
        }

        public void StartRun(GameMode mode = GameMode.Standard, Difficulty difficulty = Difficulty.Normal)
        {
            // Starting over from the pause menu (or mid-run) must not throw the old run away
            if (_currentState == GameState.Playing || _currentState == GameState.Paused)
            {
                RecordRun(RunEndReason.Quit);
            }
            else
            {
                // Nor one that was cut off and not ridden on
                BankAllCutOff();
            }
            BeginRun(mode, difficulty);
        }

        // ridingOn: the rider is about to be put where a kept run was
        private void BeginRun(GameMode mode, Difficulty difficulty, bool ridingOn = false)
        {
            // Restarting from pause would otherwise leave the new run frozen
            Time.timeScale = 1f;

            _currentMode = mode;
            CurrentDifficulty = Difficulties.Resolve((int)difficulty);
            CurrentRun.Reset();
            s_runs++;
            RunMetres = 0.0;
            _recorder.Reset();
            _lastDistanceUpdate = 0f;
            _runRecorded = false;
            _bestBeaten = false;
            LastSale = CoffeeSale.None;
            AtGame = MiniGameKind.None;
            GameVisit.Forget();
            GauntletPaid = -1;
            RunCutShort = false;
            FilmSeen = false;
            ForgetKept();

            // Every run starts where the world began, before anyone hears that one has started
            CourseOrigin.Reset();

            SetState(GameState.Playing);
            SafeExecution.TryInvoke(OnRunStarted, "OnRunStarted");

            if (mode == GameMode.DogSled && !ridingOn) SafeExecution.Try(GoToTheGate, "GoToTheGate");

            // OnRunStarted handlers move the rider back to the spawn point, so measure from there
            if (_player != null)
            {
                _startCourseZ = CourseOrigin.CourseZ(_player.position.z);
            }
        }

        // A dogsled race starts at the head of the first ice river, not at the top
        private void GoToTheGate()
        {
            CourseOriginShifter shifter = CourseOriginShifter.Instance;
            Terrain.TerrainGenerator mountain = Mountain();
            if (shifter == null || mountain == null) return;
            DogRacePlace gate = DogRaceStart.At(mountain.Seed, 0, 0);
            shifter.MoveCourseTo(gate.RowZ, (float)gate.RiderX, true);
        }

        /// <summary>The rider stopped at the sled camp and may have the sled: raised before the run pauses, so the menu shows its card and not the pause page.</summary>
        public event Action OnSledCamp;

        /// <summary>
        /// The musher at the ice river offers the rider the sled: the run pauses for the question. ResumeGame rides on; TakeDogsled takes it. False,
        /// and nothing happens, outside a ride, in a race and before dogsled racing is open.
        /// </summary>
        public bool VisitSledCamp()
        {
            if (_currentState != GameState.Playing || _currentMode == GameMode.DogSled || !Progress.IsModeUnlocked(GameMode.DogSled)) return false;
            SafeExecution.TryInvoke(OnSledCamp, "OnSledCamp");
            PauseGame();
            return true;
        }

        /// <summary>Take the sled: this run ends and is counted, and a race of the same difficulty begins. False when there is none to have.</summary>
        public bool TakeDogsled()
        {
            if (_currentState != GameState.Playing && _currentState != GameState.Paused) return false;
            if (!Progress.IsModeUnlocked(GameMode.DogSled)) return false;
            StartRun(GameMode.DogSled, CurrentDifficulty);
            return true;
        }

        public void PauseGame()
        {
            if (_currentState == GameState.Playing)
            {
                SetState(GameState.Paused);
                Time.timeScale = 0f;
                KeepRun();
            }
        }

        public void ResumeGame()
        {
            if (_currentState == GameState.Paused)
            {
                AtGame = MiniGameKind.None;
                SetState(GameState.Playing);
                Time.timeScale = 1f;
            }
        }

        /// <summary>
        /// The rider reached the coffee bar. Only while riding (None otherwise). With too few coins
        /// nothing is sold and the ride goes on. A sale takes the coins, raises OnCoffeeSale and then
        /// pauses for the receipt. The sale that finishes the game (SoldAndDone) saves the run here
        /// and now, so closing the page on the receipt loses nothing; the menu then ends the run
        /// with RunEndReason.Coffee. Call it once per visit; the caller can ignore the answer.
        /// </summary>
        public CoffeeSale BuyCoffee()
        {
            if (_currentState != GameState.Playing) return CoffeeSale.None;

            // A run nothing gives chase in could be ridden for ever: it never finishes the game
            LastSale = CurrentRun.BuyCoffee(GameModes.HasChaser(_currentMode, CurrentDifficulty), CurrentDifficulty);
            if (LastSale == CoffeeSale.SoldAndDone) RecordRun(RunEndReason.Coffee);

            SafeExecution.TryInvoke(OnCoffeeSale, LastSale, "OnCoffeeSale");
            if (LastSale != CoffeeSale.TooPoor) PauseGame();
            return LastSale;
        }

        /// <summary>
        /// The rider has stopped on the curling mat: pause for a game (the menu shows the curling's page in place
        /// of the pause page). ResumeGame takes the run up where it was. False when no run is being ridden.
        /// </summary>
        public bool StartCurling()
        {
            if (_currentState != GameState.Playing) return false;

            AtGame = MiniGameKind.Curling;
            PauseGame();
            return true;
        }

        /// <summary>
        /// A game of curling was played to its last stone: its points and coins (CurlingPay), the run's counts and
        /// the achievement. A game left early never comes here, and pays nothing.
        /// </summary>
        public void FinishCurling(CurlingResult result)
        {
            if (!AtCurling) return;

            CurrentRun.CurlingGames++;
            if (result == CurlingResult.Won) CurrentRun.CurlingWins++;
            AddBonusScore(CurlingPay.Points(result), ScoreSource.Curling);
            CurrentRun.AddCoins(CurlingPay.Coins(result));
            SafeExecution.TryInvoke(OnCurlingFinished, result, "OnCurlingFinished");
            KeepRun();
        }

        /// <summary>
        /// The rider stopped for a mini game on this lake or in this lodge (its cycle and lane): pause the run for it.
        /// While it is paused for one already, another at the same stop takes its place: from the card, or after the
        /// score. ResumeGame takes the run up where it was. False when no run is being ridden, when this place has had
        /// that game (GameVisit), and for the curling, which has StartCurling.
        /// </summary>
        public bool StartMiniGame(MiniGameKind kind, int cycle, int lane)
        {
            bool another = _currentState == GameState.Paused && AtGame != MiniGameKind.None && !AtCurling;
            if (_currentState != GameState.Playing && !another) return false;
            if (!GameVisit.MayPlay(kind, cycle, lane)) return false;

            AtGame = kind;
            _gameCycle = cycle;
            _gameLane = lane;
            _gamePaid = false;
            _fishToBeat = Progress.BestFishGrams;
            if (!another) PauseGame();
            return true;
        }

        /// <summary>
        /// Something counted in the mini game that is on (MiniGameNews.Scored): this place has had it from now on, and
        /// a fish that was landed or a bullseye stays the player's even if they leave before the end. It pays nothing.
        /// </summary>
        public void NoteMiniGame(in MiniGameResult soFar)
        {
            if (AtGame == MiniGameKind.None || AtCurling || soFar.Kind != AtGame) return;

            bool first = GameVisit.MayPlay(AtGame, _gameCycle, _gameLane);
            GameVisit.Note(AtGame, _gameCycle, _gameLane);
            bool heaviest = false;
            if (soFar.Kind == MiniGameKind.IceFishing)
            {
                CurrentRun.BiggestFish = Math.Max(CurrentRun.BiggestFish, soFar.BestGrams);
                heaviest = Progress.KeepFish(soFar.BestGrams, soFar.BestKind);
            }
            SafeExecution.TryInvoke(OnMiniGameNoted, soFar, "OnMiniGameNoted");

            if (first) KeepRun();
            if (heaviest) SaveRecord();
        }

        /// <summary>
        /// The mini game that is on was played to its end: its points and coins (MiniGamePay), the run's counts, the
        /// record and the achievements. Once for each game started; one that is left early never comes here. True when
        /// its score is the player's best yet.
        /// </summary>
        public bool FinishMiniGame(in MiniGameResult result)
        {
            if (AtGame == MiniGameKind.None || AtCurling || result.Kind != AtGame || _gamePaid) return false;
            _gamePaid = true;

            NoteMiniGame(result);
            bool won = result.Outcome == MiniGameOutcome.Won;
            GameVisit.Note(AtGame, _gameCycle, _gameLane, won);
            if (won) CurrentRun.MiniGameWins++;
            AddBonusScore(MiniGamePay.Points(result.Outcome), MiniGamePay.SourceOf(AtGame));
            CurrentRun.AddCoins(MiniGamePay.Coins(result.Outcome));
            bool best = Progress.KeepMiniGame(AtGame, result.Score);
            SafeExecution.TryInvoke(OnMiniGameFinished, result, "OnMiniGameFinished");
            KeepRun();
            if (best) SaveRecord();
            return best || (AtGame == MiniGameKind.IceFishing && Progress.BestFishGrams > _fishToBeat);
        }

        /// <summary>The story that opens dogsled racing went a step further (the DogStorySteps number), and that is saved.</summary>
        public event Action<int> OnDogStory;

        /// <summary>
        /// A step of the story that opens dogsled racing: only the next one counts. It is saved here and now, and then
        /// OnDogStory. False when it changed nothing.
        /// </summary>
        public bool TellDogStory(int step)
        {
            if (!Progress.TellDogStory(step)) return false;
            SaveRecord();
            SafeExecution.TryInvoke(OnDogStory, step, "OnDogStory");
            return true;
        }

        // A record is the player's from this moment, however the run ends
        private void SaveRecord()
        {
            try
            {
                SaveProgress();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[GameManager] SaveProgress failed — a record may be lost: {ex.Message}");
            }
        }

        /// <summary>
        /// The rider came to the end of a snow gauntlet: its points and coins (YukigassenPay), the run's counts and the
        /// achievement. The ride goes on meanwhile. river is YukigassenPay.River: each pays once, also after a run was
        /// kept and taken up again. False, and nothing is paid, outside a ride or for a river that has.
        /// </summary>
        public bool FinishYukigassen(long river, YukigassenScore score)
        {
            if (_currentState != GameState.Playing || river < 0 || river == GauntletPaid) return false;
            GauntletPaid = river;

            YukigassenResult result = score.Result;
            CurrentRun.GauntletGames++;
            if (result == YukigassenResult.Won) CurrentRun.GauntletWins++;
            CurrentRun.GauntletTaken += Math.Max(0, score.Taken);
            AddBonusScore(YukigassenPay.Points(result), ScoreSource.SnowGauntlet);
            CurrentRun.AddCoins(YukigassenPay.Coins(result));
            SafeExecution.TryInvoke(OnYukigassenFinished, score, "OnYukigassenFinished");
            KeepRun();
            return true;
        }

        /// <summary>Another for every run started since the game was: tells one run from the next.</summary>
        public int RunNumber => s_runs;
        private static int s_runs;      // of the process, not of this object: whoever remembers a run may outlive it

        /// <summary>What the bike shop has for the rider as things stand.</summary>
        public BikeSale BikeShopHas => BikeShopRules.Judge(Progress.SnowBikeUnlocked, Progress.Purse, CurrentRun.CoinsHeld);

        /// <summary>
        /// The rider reached the bike shop. Only while riding (None otherwise). With too few coins it only says
        /// so and the ride goes on; otherwise the run pauses for the shop's page. The answer is what it had.
        /// </summary>
        public BikeSale VisitBikeShop()
        {
            if (_currentState != GameState.Playing) return BikeSale.None;

            BikeSale has = BikeShopHas;
            SafeExecution.TryInvoke(OnBikeShop, has, "OnBikeShop");
            if (has != BikeSale.TooPoor) PauseGame();
            return has;
        }

        /// <summary>
        /// Buy the snow bike, during a run (it is only sold at the lodge). It is written to disk here and now, so
        /// closing the page the next moment loses nothing. False when it is already owned or the coins fall short.
        /// </summary>
        public bool BuySnowBike()
        {
            if (_currentState != GameState.Playing && _currentState != GameState.Paused) return false;
            if (!Progress.BuySnowBike(CurrentRun)) return false;

            // What the run paid towards it goes to disk with it, or a closed page would give the coins back
            WriteRunDown();
            try
            {
                SaveProgress();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[GameManager] SaveProgress failed — the snow bike may be lost: {ex.Message}");
            }
            SafeExecution.TryInvoke(OnSnowBikeBought, "OnSnowBikeBought");
            return true;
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
            AtGame = MiniGameKind.None;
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
            // falling into a crevasse always ends a real run. Nor is one that has been kept: ridden on from a
            // place a little up the hill from where it had come to, it can have fallen short again
            if (reason == RunEndReason.Quit && CurrentRun.Distance < MinRecordedDistanceKm && _serial == 0)
            {
                LastRunResult = new RunResult
                {
                    PreviousBestDistance = Progress.BestDistanceOn(CurrentDifficulty),
                    PreviousBestTrickScore = Progress.BestTrickScoreOn(CurrentDifficulty),
                    PreviousBestRescueScore = Progress.BestRescueScoreOn(CurrentDifficulty),
                    PreviousBestRescued = Progress.BestRescuedOn(CurrentDifficulty),
                    PreviousBestDogLap = Progress.BestDogLapOn(CurrentDifficulty)
                };
                return;
            }

            // Recording and saving should not be silently swallowed:
            // failing here means the player loses earned progress
            try
            {
                LastRunResult = Progress.RecordRun(CurrentRun, reason, CurrentDifficulty, _currentMode);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[GameManager] Recording the run failed — progress may be incomplete: {ex.Message}");
            }

            // One that was cut off has its own time (Bank)
            if (_currentState == GameState.Playing || _currentState == GameState.Paused) RunEndedAt = System.DateTime.Now;

            // Beside the progress, so that both are written out together
            KeepTape();
            KeepTheEnd(reason);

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

        /// <summary>Keep this run's pace if it is its difficulty's best yet. A tape that fails costs the tape alone.</summary>
        private void KeepTape()
        {
            if (!GameModes.IsMountain(_currentMode)) return;
            try
            {
                GhostTape tape = _recorder.Finish(_currentMode);
                if (tape == null || !tape.Beats(BestTape)) return;
                _bestTapes[(int)CurrentDifficulty] = tape;
                GhostTapeStore.Save(tape, CurrentDifficulty);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[GameManager] The run's pace was not kept: {ex.Message}");
            }
        }

        public void ReturnToMenu()
        {
            // Leaving mid-run (pause menu) still banks the distance
            if (_currentState == GameState.Playing || _currentState == GameState.Paused)
            {
                RecordRun(RunEndReason.Quit);
            }

            // The title sits over the start, so the world goes back to where it began
            CourseOrigin.Reset();

            Time.timeScale = 1f;
            AtGame = MiniGameKind.None;
            SetState(GameState.MainMenu);

            // Not a run start: nothing here resets the stats, starts the clock or records again
            SafeExecution.TryInvoke(OnReturnedToMenu, "OnReturnedToMenu");
        }

        /// <summary>The closing film has been on since the last run ended: its credits lead to the results now.</summary>
        public bool FilmSeen { get; private set; }

        // Where it was asked for, and so where it leads back to
        private bool _filmFromTitle;

        /// <summary>
        /// Show the closing film: from the results of a finish, or again from the title. Nothing about the
        /// run that ended is touched; what it left on the slope is cleared as for the title. False from anywhere else.
        /// </summary>
        public bool StartFilm()
        {
            if (_currentState != GameState.GameOver && _currentState != GameState.MainMenu) return false;

            _filmFromTitle = _currentState == GameState.MainMenu;
            FilmSeen = !_filmFromTitle;
            Time.timeScale = 1f;
            SetState(GameState.Film);
            SafeExecution.TryInvoke(OnReturnedToMenu, "OnReturnedToMenu");
            return true;
        }

        /// <summary>Leave the film for the page it was asked for from: the title, or the results, which are not announced again.</summary>
        public void EndFilm()
        {
            if (_currentState != GameState.Film) return;

            if (_filmFromTitle) ReturnToMenu();
            else SetState(GameState.GameOver);
        }

        private void SetState(GameState newState)
        {
            _currentState = newState;
            SafeExecution.TryInvoke(OnStateChanged, newState, "OnStateChanged");
        }

        private void UpdateRunStats()
        {
            if (_player == null) return;

            CurrentRun.RunSeconds += Time.deltaTime;

            // Calculate distance in kilometers using Z-axis (downhill direction)
            // This accurately tracks how far down the mountain the player has traveled
            // Using Max ensures we only count forward progress (can't go backwards)
            // On the course, not in the world: the world moves back under a long run (CourseOrigin)
            double downhillDistance = Math.Max(0.0, CourseOrigin.CourseZ(_player.position.z) - _startCourseZ);
            CurrentRun.Distance = (float)(downhillDistance / 1000.0); // Convert to km
            RunMetres = downhillDistance;
            if (GameModes.IsMountain(_currentMode)) _recorder.Add(CurrentRun.RunSeconds, downhillDistance);

            if (!_bestBeaten && GameModes.CountsForBests(_currentMode))
            {
                float best = Progress.BestDistanceOn(CurrentDifficulty);
                if (best >= MinBestToCelebrateKm && CurrentRun.Distance > best)
                {
                    _bestBeaten = true;
                    SafeExecution.TryInvoke(OnBestDistanceBeaten, "OnBestDistanceBeaten");
                }
            }

            // Notify listeners periodically (every 0.1km)
            if (CurrentRun.Distance - _lastDistanceUpdate >= 0.1f)
            {
                _lastDistanceUpdate = CurrentRun.Distance;
                SafeExecution.TryInvoke(OnDistanceChanged, CurrentRun.Distance, "OnDistanceChanged");
            }
        }

        public void AddTrickScore(int points, int comboLength, ScoreSource source = ScoreSource.Trick)
        {
            CurrentRun.AddPoints(source, points);
            if (source == ScoreSource.Trick)
            {
                // A grind keeps the combo like a trick, and is counted with its own source
                CurrentRun.TrickCount++;
                if (points > CurrentRun.BestTrick) CurrentRun.BestTrick = points;
            }

            if (comboLength > CurrentRun.MaxCombo)
            {
                CurrentRun.MaxCombo = comboLength;
            }
        }

        /// <summary>
        /// Points for something that is not a trick (a close call, hopping a boulder): they count
        /// toward the trick score without counting as a trick landed.
        /// </summary>
        public void AddBonusScore(int points, ScoreSource source = ScoreSource.Other)
        {
            CurrentRun.AddPoints(source, points);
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

            AddBonusScore(points, RunStats.SourceOf(kind));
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
            CurrentRun.AddPoints(ScoreSource.Coin, Constants.Score.CoinValue);

            SafeExecution.TryInvoke(OnCoinCollected, CurrentRun.CoinsCollected, "OnCoinCollected");
        }

        /// <summary>
        /// The time of day where the rider is now. The day repeats every lap (DayCycle.DayKm): dawn
        /// for the first 3 km of each, midday to 6, dusk to 10 and night to its end.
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
            if (_runRecorded) KeptRunStore.Settle(_runId, _cutOff);     // in the same write, so a run counts once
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
                RunCutShort = true;

                // The world goes back to where it began before anyone hears of the title
                CourseOrigin.Reset();

                // Return to menu, and to the top of the mountain like any other way back to it
                _currentState = GameState.MainMenu;
                SafeExecution.TryInvoke(OnStateChanged, _currentState, "RecoveryStateChange");
                SafeExecution.TryInvoke(OnReturnedToMenu, "RecoveryReturnToMenu");
            }

            // Its run was over and saved before it began: there is only the way back
            else if (_currentState == GameState.Film)
            {
                ReturnToMenu();
            }

            // Reset run stats
            CurrentRun.Reset();
            RunMetres = 0.0;
            _recorder.Reset();
            _lastDistanceUpdate = 0f;
            _runRecorded = true;
            LastSale = CoffeeSale.None;
            AtGame = MiniGameKind.None;

            Debug.Log("[GameManager] Recovery complete - returned to safe state");
        }
    }
}
