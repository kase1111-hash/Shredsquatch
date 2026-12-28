using System;
using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Core
{
    // The run that is kept while it is ridden, and what is done with one that was cut off.
    //
    // Every run counts once. It is written down while it is ridden (KeepRun), under a name of its own, and as it is
    // recorded that copy goes, and its name into the list of runs counted, in the same write as the progress it
    // counts in (SaveProgress). So whichever of those writes was the last to reach the disk, the file says either that
    // the run is still open or that it has counted. A browser's page keeps a copy of its own as well (KeptRunStore),
    // which can be ahead of the file: the file's list tells whether its run has counted.
    public partial class GameManager
    {
        /// <summary>
        /// The run is being written down: whoever holds a part of it outside CurrentRun puts it into the KeptRun.
        /// Its Stats are a copy.
        /// </summary>
        public event Action<KeptRun> OnRunKept;

        /// <summary>
        /// A kept run is being ridden on: raised once OnRunStarted has reset everyone, the rider stands at the place
        /// and CurrentRun is as it was, in the same frame. Whoever put a part in takes it back out.
        /// </summary>
        public event Action<KeptRun> OnRunContinued;

        /// <summary>
        /// The last visit left this run behind, and nothing has been done with it yet: it is not counted, nor ridden
        /// on, and nothing has come from the player's account. Whoever saved less than it knows can catch up.
        /// </summary>
        public event Action<KeptRun> OnRunFound;

        /// <summary>The saved progress was replaced (another device's was merged in, at the title): show it again.</summary>
        public event Action OnProgressReplaced;

        // Seconds between two times a run ridden without a pause goes to the disk, and not to PlayerPrefs alone
        private const float DiskEvery = 30f;

        // A run ridden on starts at this speed (km/h), as after a game of curling
        private const float RideOnKmh = 50f;

        // m: the rider was put down at the place, or at open snow near it
        private const double NearThePlace = 200.0;

        private const int FramesToListen = 3;

        // The run being ridden: its name and how often it was written down (0 when it never was)
        private string _runId = string.Empty;
        private int _serial;
        private float _onDiskAt;

        // The place it is ridden on from, as long as the rider knows of no newer one
        private bool _hasPlace;
        private double _placeZ;
        private float _placeX;

        // What the last visit left behind: the run that was cut off, and the one before it when that never reached
        // the progress either
        private KeptRun _cutOff;
        private KeptRun _alsoCutOff;
        private bool? _canRideOn;       // null until the mountain is there to ask
        private bool _cutOffWaits;      // to be looked at once everyone listens
        private int _cutOffFrame;
        private TerrainGenerator _mountain;

        /// <summary>
        /// The runs of the last visit have not been looked at yet, for the first few frames. Until then nothing may
        /// come into the progress from elsewhere: it could have one of them in it, which would then count again.
        /// </summary>
        internal bool CutOffWaits => _cutOffWaits;

        /// <summary>
        /// When the run recorded last was over, which can be long ago for one that was cut off. The same each time
        /// that run is recorded, should the browser forget that it was.
        /// </summary>
        public DateTime RunEndedAt { get; private set; } = DateTime.Now;

        /// <summary>
        /// The run that was cut off and can be ridden on, null when there is none. At the title only, from Awake on.
        /// One that cannot be ridden on any more is banked by itself as the game starts, then OnProgressReplaced.
        /// </summary>
        public KeptRun CutOffRun => _currentState == GameState.MainMenu && CutOffCanBeRiddenOn() ? _cutOff : null;

        private bool CutOffCanBeRiddenOn()
        {
            if (_cutOff == null) return false;
            if (_canRideOn.HasValue) return _canRideOn.Value;

            TerrainGenerator mountain = Mountain();
            bool can = KeptRunRules.CanRideOn(_cutOff, mountain != null ? mountain.Seed : (int?)null);
            if (mountain != null || !can) _canRideOn = can;
            return can;
        }

        private TerrainGenerator Mountain()
        {
            if (_mountain == null) _mountain = FindObjectOfType<TerrainGenerator>();
            return _mountain;
        }

        // From Awake, once the progress is loaded
        private void FindCutOffRun()
        {
            _cutOff = KeptRunStore.Read(out _alsoCutOff);
            _canRideOn = null;
            _cutOffWaits = _cutOff != null;
            _cutOffFrame = Time.frameCount;
            if (_cutOff == null) return;

            bool settled = KeptRunRules.SettleBike(_alsoCutOff, Progress);
            settled |= KeptRunRules.SettleBike(_cutOff, Progress);
            if (!settled) return;

            // The kept runs stay as they are: neither has counted yet
            PlayerPrefs.SetString("PlayerProgress", JsonUtility.ToJson(Progress));
            PlayerPrefs.Save();
        }

        // From Update: a few frames after the start everyone who counts a recorded run listens
        private void BankWhatCannotBeRiddenOn()
        {
            if (_currentState != GameState.MainMenu || Time.frameCount < _cutOffFrame + FramesToListen) return;
            LookAtWhatIsLeft();

            bool banked = Bank(ref _alsoCutOff);
            if (!CutOffCanBeRiddenOn()) banked |= Bank(ref _cutOff);
            if (banked) SafeExecution.TryInvoke(OnProgressReplaced, "OnProgressReplaced");
        }

        private void LookAtWhatIsLeft()
        {
            if (!_cutOffWaits) return;
            _cutOffWaits = false;
            if (_alsoCutOff != null) SafeExecution.TryInvoke(OnRunFound, _alsoCutOff, "OnRunFound");
            if (_cutOff != null) SafeExecution.TryInvoke(OnRunFound, _cutOff, "OnRunFound");
        }

        /// <summary>Write the run down now, as well as every few seconds. The page calls it as it is hidden. Nothing outside a run.</summary>
        public void KeepRun()
        {
            if (WriteRunDown()) ToDisk();
        }

        /// <summary>The same every few seconds of riding (KeptRunKeeper), and to the disk only now and then.</summary>
        public void KeepRunInPassing()
        {
            if (!WriteRunDown()) return;
            if (_serial == 1 || Time.unscaledTime - _onDiskAt >= DiskEvery) ToDisk();
        }

        private void ToDisk()
        {
            _onDiskAt = Time.unscaledTime;
            SafeExecution.Try(PlayerPrefs.Save, "KeepRun");
        }

        // PlayerPrefs.Save is left to the caller. False when there is nothing to keep: no run, one recorded already
        // (the coffee that finishes the game does that with the receipt still to come), or one that has hardly started
        private bool WriteRunDown()
        {
            if (!KeptRunStore.Enabled || _runRecorded || !(CurrentRun.Distance >= KeptRunRules.LeastKm)) return false;
            if (_currentState != GameState.Playing && _currentState != GameState.Paused) return false;

            KeptRun run = DescribeRun();
            SafeExecution.TryInvoke(OnRunKept, run, "OnRunKept");
            // Points that one of them added are in the copy's sources too
            if (run.Stats.TrickScore != CurrentRun.TrickScore) run.Stats.CopySources(out run.Points, out run.Times);
            KeptRunStore.Write(run);
            return true;
        }

        // What GameManager knows of the run
        private KeptRun DescribeRun()
        {
            if (string.IsNullOrEmpty(_runId)) _runId = Guid.NewGuid().ToString("N");
            _serial++;

            var rider = _player != null ? _player.GetComponent<PlayerController>() : null;
            if (rider != null && rider.TryPlaceToRideOnFrom(out Vector3 at)) SetPlace(CourseOrigin.CourseZ(at.z), at.x);
            double placeZ = _hasPlace ? _placeZ : _player != null ? CourseOrigin.CourseZ(_player.position.z) : _startCourseZ + RunMetres;
            float placeX = _hasPlace ? _placeX : _player != null ? _player.position.x : 0f;

            TerrainGenerator mountain = Mountain();
            var run = new KeptRun
            {
                RunId = _runId,
                Serial = _serial,
                Mode = _currentMode,
                Difficulty = CurrentDifficulty,
                Seed = mountain != null ? mountain.Seed : 0,
                StartCourseZ = _startCourseZ,
                CourseZ = Math.Max(placeZ, _startCourseZ),
                X = placeX,
                Metres = RunMetres,
                BestBeaten = _bestBeaten,
                Tape = TapeText()
            };
            run.Stats.CopyFrom(CurrentRun);
            run.Stats.CopySources(out run.Points, out run.Times);
            GameVisit.Keep(run);
            run.YukigassenRiver = GauntletPaid;
            return run;
        }

        private void SetPlace(double courseZ, float x)
        {
            _hasPlace = true;
            _placeZ = courseZ;
            _placeX = x;
        }

        private string TapeText()
        {
            if (!GameModes.IsMountain(_currentMode)) return string.Empty;
            GhostTape tape = _recorder.Finish(_currentMode);
            return tape != null ? Convert.ToBase64String(GhostCodec.Encode(tape)) : string.Empty;
        }

        private static GhostTape ReadTape(KeptRun run)
        {
            if (string.IsNullOrEmpty(run.Tape)) return null;
            try
            {
                return GhostCodec.TryDecode(Convert.FromBase64String(run.Tape), out GhostTape tape) ? tape : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        // From RecordRun, before the progress is written: the page's copy says at once how the run ended. The file may
        // not reach the disk before the page closes, and what it had of the run would then be ridden on
        private void KeepTheEnd(RunEndReason reason)
        {
            if (!KeptRunStore.KeepsEnds) return;
            if (_currentState != GameState.Playing && _currentState != GameState.Paused) return;

            KeptRun run = DescribeRun();
            SafeExecution.TryInvoke(OnRunKept, run, "OnRunKept");
            // Its numbers are final: what one of them would add for a run to be ridden on is not in what counts
            run.Stats.CopyFrom(CurrentRun);
            run.Stats.CopySources(out run.Points, out run.Times);
            WriteEnd(run, reason);
        }

        private void WriteEnd(KeptRun run, RunEndReason reason)
        {
            run.Over = true;
            run.EndReason = reason;
            run.EndedTicks = RunEndedAt.Ticks;
            KeptRunStore.WritePage(run);
        }

        // From BeginRun
        private void ForgetKept()
        {
            _runId = string.Empty;
            _serial = 0;
            _onDiskAt = Time.unscaledTime;
            _hasPlace = false;
        }

        /// <summary>Ride on from the cut-off run. False when there is none to ride on.</summary>
        public bool ContinueRun()
        {
            KeptRun run = CutOffRun;
            if (run == null) return false;

            LookAtWhatIsLeft();
            // The one before it counts first: it is not in anyone's way after that
            Bank(ref _alsoCutOff);
            _cutOff = null;

            // As every run starts, from the top. What is written down stays until this run is written down again
            // or recorded
            BeginRun(run.Mode, run.Difficulty, true);
            PutRiderBack(run);
            TakeUp(run);
            SetPlace(run.CourseZ, run.X);
            // Another device can have brought in a longer one since
            run.BestBeaten = run.BestBeaten && run.Metres / 1000.0 > Progress.BestDistanceOn(CurrentDifficulty);
            _bestBeaten = run.BestBeaten;
            GameVisit.Restore(run);
            GauntletPaid = run.YukigassenRiver;
            if (_player != null)
            {
                RunMetres = Math.Max(0.0, CourseOrigin.CourseZ(_player.position.z) - _startCourseZ);
                CurrentRun.Distance = (float)(RunMetres / 1000.0);
            }
            _lastDistanceUpdate = CurrentRun.Distance;

            SafeExecution.TryInvoke(OnRunContinued, run, "OnRunContinued");

            // Straight down the mountain, and with a moment to find one's feet (CurlingDirector.RideOn)
            if (_player != null)
            {
                var physics = _player.GetComponent<SnowboardPhysics>();
                if (physics != null) physics.SetSpeedAfterRecovery(RideOnKmh, 0f);
                var crash = _player.GetComponent<CrashHandler>();
                if (crash != null) crash.Shield();
            }
            return true;
        }

        // At the place, or on the nearest open snow. The run started where it did. Without anything that could take
        // the rider there they ride from where they are, and the run is as far as it was
        private void PutRiderBack(KeptRun run)
        {
            if (_player == null) return;
            CourseOriginShifter shifter = CourseOriginShifter.Instance;
            // Whatever goes wrong with the move, the run goes on under its own name
            if (shifter != null) SafeExecution.Try(() => shifter.MoveCourseTo(run.CourseZ, run.X), "PutRiderBack");

            double z = CourseOrigin.CourseZ(_player.position.z);
            _startCourseZ = Math.Abs(z - run.CourseZ) <= NearThePlace ? run.StartCourseZ : z - (run.CourseZ - run.StartCourseZ);
        }

        // The run's own numbers, its tape and its name
        private void TakeUp(KeptRun run)
        {
            CurrentRun.CopyFrom(run.Stats);
            CurrentRun.SetSources(run.Points, run.Times);
            RunMetres = run.Metres;
            if (GameModes.IsMountain(_currentMode)) _recorder.Restore(ReadTape(run));
            _runId = run.RunId ?? string.Empty;
            _serial = Math.Max(1, run.Serial);
        }

        /// <summary>
        /// Count the cut-off run as one the rider gave up, as if END RUN had been picked then. StartRun does it for a
        /// new run started from the title. False when there is none.
        /// </summary>
        public bool BankCutOffRun()
        {
            if (!BankAllCutOff()) return false;
            SafeExecution.TryInvoke(OnProgressReplaced, "OnProgressReplaced");
            return true;
        }

        private bool BankAllCutOff()
        {
            if (_currentState == GameState.Playing || _currentState == GameState.Paused) return false;
            LookAtWhatIsLeft();
            bool banked = Bank(ref _alsoCutOff);
            return Bank(ref _cutOff) || banked;
        }

        // Through RecordRun, like any other run, so that everyone who counts one finds it where they look
        private bool Bank(ref KeptRun cutOff)
        {
            KeptRun run = cutOff;
            if (run == null) return false;
            cutOff = null;

            _currentMode = run.Mode;
            CurrentDifficulty = Difficulties.Resolve((int)run.Difficulty);
            _recorder.Reset();
            TakeUp(run);
            _runRecorded = false;
            RunEndReason reason = run.Over ? run.EndReason : RunEndReason.Quit;
            RunEndedAt = run.EndedTicks > 0 && run.EndedTicks <= DateTime.MaxValue.Ticks ? new DateTime(run.EndedTicks) : DateTime.Now;
            // The page has the later one of two. It is over now, should the file with that in it not reach the disk
            if (_cutOff == null) WriteEnd(run, reason);
            RecordRun(reason);

            // The title stands at the top of a new day
            CurrentRun.Reset();
            RunMetres = 0.0;
            _recorder.Reset();
            return true;
        }

        /// <summary>Read the progress and the tapes from the store again, and tell the title. Not while a run is ridden.</summary>
        public void ReloadProgress()
        {
            if (_currentState == GameState.Playing || _currentState == GameState.Paused) return;

            LoadProgress();
            Array.Clear(_tapeLoaded, 0, _tapeLoaded.Length);
            Array.Clear(_bestTapes, 0, _bestTapes.Length);
            SafeExecution.TryInvoke(OnProgressReplaced, "OnProgressReplaced");
        }
    }
}
