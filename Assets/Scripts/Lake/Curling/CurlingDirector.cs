using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Lifts;
using Shredsquatch.MiniGames;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Lake.Curling
{
    /// <summary>
    /// The curling on the frozen lake. Puts the sheet, the mat and the Keeper of the ice down on the lake the rider
    /// comes to, tells them it is there, and when they stop on the mat pauses the run (GameManager.StartCurling) and
    /// runs one game: its clock, its cameras, its sounds and its pay. The page (GameFlowUI.Curling) shows it and hands
    /// the player's keys, pad and fingers on through Hold. After the game, or as soon as the player has had enough, the
    /// ride goes on from the mat: 3, 2, 1 over the rider's own view, straight down the lake with the Sasquatch no
    /// nearer than the lodge would leave it. Everything the run counts stands still meanwhile, for time does.
    /// A fault switches the curling off with one warning, and never keeps a run paused.
    /// </summary>
    public sealed class CurlingDirector : MonoBehaviour
    {
        /// <summary>The one director in the scene (created by SceneInitializer.EnsureSystems).</summary>
        public static CurlingDirector Instance { get; private set; }

        private const float ScanInterval = 0.5f;

        // Shown from this far up the lake until this far past the sheet's end (m)
        private const double ShowAhead = 260, ShowPast = 70;

        /// <summary>
        /// The mat takes a rider anywhere on the snow round it: from so far above its upper edge to so far below
        /// its lower one, and right across the snow (m).
        /// </summary>
        public const double MatAbove = 12, MatBelow = 5;

        /// <summary>The ride begins again at this pace (km/h).</summary>
        public const float RideOnKmh = 50f;

        // Longer than this in one frame is a hitch, not time to play
        private const float LongestStep = 0.1f;

        private TerrainGenerator _terrain;
        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private FirstPersonCamera _camera;
        private GameManager _gameManager;

        // The world: a TerrainGenerator's, or one a test gives
        private bool _worldGiven;
        private int _seed;
        private TerrainFeatureSettings _settings;
        private GroundSampler _ground;
        private GroundSampler _terrainGround;

        private readonly CurlingGame _game = new CurlingGame();
        private readonly CurlingStage _stage = new CurlingStage();
        private readonly CurlingVisit _visit = new CurlingVisit();
        private CurlingSet _set;

        // The lake the rider is on, and whether everything is set up on it
        private bool _known;
        private bool _placed;
        private LakeArea _apron, _sheet;
        private double _groundY;
        private Quaternion _along = Quaternion.identity;

        private float _nextScan;
        private int _told;          // how much the rider has been told of this lake's curling (0-2)
        private bool _asked;        // ...has been on its mat, and played or thought better of it
        private bool _turnedAway;   // ...or was too fast or had somebody on the sled, and has been told
        private bool _playing;
        private bool _givenBack;    // the rider's own view is back for the count
        private bool _failed;

        private float _turn;
        private bool _button;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        #region What the page needs

        /// <summary>The game being played, or the last one.</summary>
        public CurlingGame Game => _game;

        /// <summary>A game is on, from its card to the end of the count: the run is paused for it.</summary>
        public bool IsPlaying => _playing;

        /// <summary>For tests: the curling is set up on a lake near the rider.</summary>
        public bool IsPlaced => _placed;

        /// <summary>The root of everything drawn (the sheet's own space), or null before the first lake.</summary>
        public Transform SheetRoot => _set != null ? _set.Root : null;

        /// <summary>What the player holds: a direction (-1 to 1) and the one big button. Said every frame.</summary>
        public void Hold(float turn, bool button)
        {
            _turn = turn;
            _button = button;
        }

        /// <summary>
        /// The player looked away (another tab, a call, another window): the game waits, and a stone being
        /// weighed is not thrown, nor does the run go on by itself at the end of the 3, 2, 1.
        /// </summary>
        public void LookAway()
        {
            if (_playing) _game.Wait(true);
        }

        #endregion

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one;
            _terrainGround = TerrainGround;
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            Hook();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            Unhook();
            if (_set != null) _set.Destroy();
            if (Instance == this) Instance = null;
        }

#if !UNITY_EDITOR
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) LookAway();
        }
#endif

        /// <summary>Wired by SceneInitializer.</summary>
        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _camera = player != null ? player.GetComponentInChildren<FirstPersonCamera>() : null;
        }

        /// <summary>Wired by SceneInitializer (its seed, features and snow are read as they are asked for).</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
            if (!_worldGiven) PutAway();
        }

        /// <summary>For tests: a world without a TerrainGenerator (its seed, settings and snow).</summary>
        public void SetWorld(int seed, TerrainFeatureSettings settings, GroundSampler ground)
        {
            _worldGiven = ground != null;
            _seed = seed;
            _settings = settings;
            _ground = ground;
            PutAway();
        }

        private void Hook()
        {
            if (_gameManager != null || GameManager.Instance == null) return;
            _gameManager = GameManager.Instance;
            _gameManager.OnRunStarted += StartOver;
            _gameManager.OnReturnedToMenu += StartOver;
            _gameManager.OnRunKept += _visit.Keep;
            _gameManager.OnRunContinued += _visit.Restore;
        }

        private void Unhook()
        {
            if (_gameManager == null) return;
            _gameManager.OnRunStarted -= StartOver;
            _gameManager.OnReturnedToMenu -= StartOver;
            _gameManager.OnRunKept -= _visit.Keep;
            _gameManager.OnRunContinued -= _visit.Restore;
            _gameManager = null;
        }

        // A new run, or none: no lake has been played on, and nothing is left of a game
        private void StartOver()
        {
            _playing = false;
            _visit.Forget();
            PutAway();
        }

        private void PutAway()
        {
            _known = _placed = false;
            _told = 0;
            _asked = _turnedAway = false;
            _game.Clear();
            if (_set != null) _set.Hide();
            _nextScan = 0f;
        }

        private void HandleShifted(Vector3 delta)
        {
            if (_placed) Seat();
        }

        private void Update()
        {
            if (_failed) return;
            try
            {
                Hook();
                if (_gameManager == null || _rider == null) return;

                if (_playing) Play(Mathf.Min(Time.unscaledDeltaTime, LongestStep));
                else if (_gameManager.CurrentState == GameState.Playing && ResolveWorld()) Ride();
            }
            catch (Exception e)
            {
                Fail(e);
            }

            // The run waits, but the snow goes on falling round the players: whatever game they stopped for, so
            // that another game's director can say the same
            if (Snowfall.Instance != null) Snowfall.Instance.RunsWhilePaused = _gameManager != null && _gameManager.AtGame != MiniGameKind.None;
        }

        // Never every frame: one warning, then the lake has no curling, and a run that waited for it goes on
        private void Fail(Exception e)
        {
            _failed = true;
            bool wasPlaying = _playing;
            _playing = false;
            Debug.LogWarning("[CurlingDirector] curling switched off: " + e.Message);
            if (_set != null) _set.Hide();
            if (_camera != null) _camera.ClearStage();
            if (wasPlaying && _gameManager != null && _gameManager.AtCurling) _gameManager.ResumeGame();
        }

        #region Riding past

        private bool ResolveWorld()
        {
            if (_worldGiven) return _ground != null && LakeLayout.On(_settings);
            if (_terrain == null) return false;
            if (_terrain.Seed != _seed) PutAway();
            _seed = _terrain.Seed;
            _settings = _terrain.Features;
            _ground = _terrainGround;
            return LakeLayout.On(_settings);
        }

        // The snow by course z and course height, as the course's own layout has them
        private bool TerrainGround(double x, double z, out double y)
        {
            y = 0;
            if (_terrain == null || !_terrain.TryGetSurfaceHeight((float)x, CourseOrigin.WorldZ(z), out float h)) return false;
            y = CourseOrigin.CourseY(h);
            return true;
        }

        private void Ride()
        {
            Vector3 rider = _rider.position;
            double x = rider.x, z = CourseOrigin.CourseZ(rider.z);
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + ScanInterval;
                Scan(x, z);
            }
            if (!_known) return;

            bool open = GameModes.HasStops(_gameManager.CurrentMode) && _visit.MayPlay(_sheet.Cycle, _sheet.Lane);
            Tell(x, z, open && !_gameManager.CurrentRun.Towing);
            if (!_placed) return;

            Vector3 there = _set.Root.InverseTransformPoint(rider);
            _stage.Idle(there.x, there.z, Time.deltaTime);
            _set.Show(_game, _stage, Time.deltaTime);

            if (!OnMat(x, z))
            {
                _asked = _turnedAway = false;
                return;
            }
            if (_asked || !open) return;

            switch (CurlingMatRules.Ask(_physics != null && _physics.IsGrounded, _crash != null && _crash.IsDown,
                _gameManager.CurrentRun.Towing, _physics != null ? _physics.CurrentSpeedKmh : 0f))
            {
                case CurlingWelcome.Play:
                    Begin();
                    break;
                case CurlingWelcome.TooFast:
                    TurnAway(CurlingText.TooFast);
                    break;
                case CurlingWelcome.Towing:
                    TurnAway(CurlingText.Towing);
                    break;
            }
        }

        // Said once for each time they come on to it. Whoever slows down on it yet may still play
        private void TurnAway(string why)
        {
            if (_turnedAway) return;
            _turnedAway = true;
            Say(why, 2f);
        }

        /// <summary>
        /// Course z of the two words before the mat: between the two fields of thin ice, in time to choose a side,
        /// and past the second, in time to brake on the snow. In between slowing down would be the wrong thing to do.
        /// </summary>
        public double FirstWordFrom => CourseMap.SectionStart(CourseSection.Lake, _sheet.Cycle) + LakeLayout.Field1To + 10;
        public double SecondWordFrom => CourseMap.SectionStart(CourseSection.Lake, _sheet.Cycle) + LakeLayout.Field2To;

        // How far past its place a word is still worth saying (a rider put down there, a lake come on to from the side)
        private const double StillWorthIt = 60;

        private void Tell(double x, double z, bool open)
        {
            int word = z >= SecondWordFrom ? 2 : z >= FirstWordFrom ? 1 : 0;
            if (word <= _told) return;

            _told = word;
            if (!open || z > (word == 2 ? SecondWordFrom : FirstWordFrom) + StillWorthIt) return;
            int side = Math.Abs(x - _apron.CentreX) <= _apron.HalfWidth ? 0 : Math.Sign(_apron.CentreX - x);
            Say(word == 2 ? CurlingText.SlowDown(side) : CurlingText.ComingUp(side), 4f);
        }

        /// <summary>On the snow round the mat.</summary>
        public bool OnMat(double x, double z)
        {
            double mat = _sheet.StartZ + CurlingSet.MatFrom;
            return Math.Abs(x - _apron.CentreX) <= _apron.HalfWidth && z >= mat - MatAbove && z <= mat + CurlingSet.MatLength + MatBelow;
        }

        private void Scan(double x, double z)
        {
            if (!LakeLayout.TryGetPlace(x, z, out int cycle, out int lane, out _, out _)
                || !CurlingRink.TryPlace(_seed, cycle, lane, out LakeArea apron, out LakeArea sheet))
            {
                if (_known) PutAway();
                return;
            }

            if (!_known || cycle != _sheet.Cycle || lane != _sheet.Lane)
            {
                if (_known) PutAway();
                _apron = apron;
                _sheet = sheet;
                _known = true;
            }

            bool near = z >= sheet.StartZ - ShowAhead && z <= sheet.EndZ + ShowPast;
            if (near == _placed) return;
            if (!near)
            {
                _placed = false;
                _set.Hide();
                return;
            }

            // The lake is one plane from bank to bank, level across: two places on the sheet say how it lies
            if (!_ground(sheet.CentreX, sheet.StartZ, out double nearY) || !_ground(sheet.CentreX, sheet.EndZ, out double farY)) return;
            _groundY = nearY;
            _along = Quaternion.LookRotation(new Vector3(0f, (float)(farY - nearY), (float)(sheet.EndZ - sheet.StartZ)), Vector3.up);
            if (_set == null) _set = new CurlingSet(transform, _terrain != null ? _terrain.PlainMaterial : null);
            _stage.ApronSide = apron.CentreX >= sheet.CentreX ? 1 : -1;
            _placed = true;
            Seat();
        }

        private void Seat()
        {
            var near = new Vector3((float)_sheet.CentreX, CourseOrigin.WorldY(_groundY), CourseOrigin.WorldZ(_sheet.StartZ));
            _set.Place(near + _along * new Vector3(0f, CurlingArt.SheetHeight, 0f), _along, _stage.ApronSide);
        }

        private static void Say(string words, float seconds)
        {
            if (HUDController.Instance != null) HUDController.Instance.ShowPrompt(words, seconds);
        }

        #endregion

        #region Playing

        private void Begin()
        {
            _asked = true;
            _turn = 0f;
            _button = false;
            _givenBack = false;
            _game.Begin(CurlingLevel.For(_gameManager.CurrentDifficulty), UnityEngine.Random.Range(int.MinValue, int.MaxValue));
            _stage.Cut();
            Camera eye = Camera.main;
            if (eye != null)
            {
                Transform sheet = _set.Root;
                _stage.From(Vec(sheet.InverseTransformPoint(eye.transform.position)),
                    Vec(sheet.InverseTransformPoint(eye.transform.position + eye.transform.forward * 8f)), eye.fieldOfView);
            }

            // SLOW DOWN is done with: the HUD stands still for the game, and would say it again after it
            if (HUDController.Instance != null) HUDController.Instance.ShowPrompt(null);

            _playing = true;
            if (!_gameManager.StartCurling()) _playing = false;
        }

        private void Play(float seconds)
        {
            // Ended from outside: a new run, the menu, a fault that sent the game back to it
            if (!_gameManager.AtCurling)
            {
                _playing = false;
                if (_camera != null) _camera.ClearStage();
                return;
            }

            _game.Advance(seconds, _turn, _button);
            Hear(_game.TakeNews());

            if (_game.Phase == CurlingPhase.Done)
            {
                RideOn();
                return;
            }
            if (_game.Phase == CurlingPhase.Countdown)
            {
                if (!_givenBack && _camera != null) _camera.ClearStage();
                _givenBack = true;
                return;
            }

            // LEAVE THE GAME? and a player who looked away hold the picture still
            float shown = _game.Asking || _game.Waiting ? 0f : seconds;
            _stage.Step(_game, shown, UiFormats.ForScreen(Screen.width, Screen.height) == UiFormat.Tall);
            _set.Show(_game, _stage, shown);
            if (_camera == null) return;

            Vector3 from = _set.Root.TransformPoint(Vec(_stage.Eye)), to = _set.Root.TransformPoint(Vec(_stage.Look));
            _camera.SetStage(from, Quaternion.LookRotation(to - from, Vector3.up), _stage.FieldOfView);
        }

        // The run goes on as it was, straight down the lake and with a moment to find one's feet
        private void RideOn()
        {
            _playing = false;
            _gameManager.ResumeGame();

            if (_physics != null) _physics.SetSpeedAfterRecovery(RideOnKmh, 0f);
            if (_crash != null) _crash.Shield();
            var hunter = FindObjectOfType<SasquatchAI>();
            if (hunter != null) hunter.HoldAtLeast(ChaseTuning.For(_gameManager.CurrentDifficulty).LodgeMinGap);
            var boulders = FindObjectOfType<AvalancheDirector>();
            if (boulders != null) boulders.ClearSlope();
        }

        private void Hear(CurlingNews news)
        {
            if (news == CurlingNews.None) return;

            if ((news & (CurlingNews.KeeperThrew | CurlingNews.PlayerThrew)) != 0)
            {
                // From the first stone on this is this lake's game
                _visit.Note(_sheet.Cycle, _sheet.Lane);
                Sound(SoundId.StonePush);
            }
            if ((news & CurlingNews.Knock) != 0) Sound(SoundId.StoneClack, Mathf.Clamp01(0.3f + 0.35f * _game.Knock));
            if ((news & CurlingNews.StoneOut) != 0) Sound(SoundId.LandSoft, 0.4f);
            if ((news & CurlingNews.TooShort) != 0) Sound(SoundId.UiBack, 0.7f);
            if ((news & CurlingNews.PlayerTurn) != 0) Sound(SoundId.UiMove);
            if ((news & CurlingNews.Count) != 0) Sound(SoundId.UiMove);
            if ((news & CurlingNews.PlayerClosest) != 0)
            {
                Sound(SoundId.TrickSmall);
                Speak(ShoutMood.Cheer);
            }
            if ((news & CurlingNews.KeeperClosest) != 0) Speak(ShoutMood.Chatter);
            if ((news & CurlingNews.Finished) == 0) return;

            CurlingResult result = _game.Score.Result;
            _gameManager.FinishCurling(result);
            Sound(result == CurlingResult.Won ? SoundId.TrickBig : SoundId.TrickSmall);
            Speak(ShoutMood.Cheer);
        }

        private void Speak(ShoutMood mood)
        {
            if (_set != null) ToyAudio.Shout(_set.Keeper.Mouth, _set.Keeper.Voice, mood);
        }

        private static void Sound(SoundId id, float volume = 1f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUi(id, volume);
        }

        /// <summary>
        /// The stone and the broom, for as long as they are heard (GameAudioDirector asks each frame of a paused run,
        /// with every loop of the ride silenced).
        /// </summary>
        public void DriveLoops(AudioManager audio)
        {
            if (!_playing || _game.Asking || _game.Waiting) return;

            float speed = 0f;
            for (int i = 0; i < _game.Sim.Thrown; i++)
            {
                if (_game.Sim.Stones[i].State == CurlingStoneState.Moving) speed = Mathf.Max(speed, _game.Sim.Stones[i].Speed);
            }
            if (speed <= 0f) return;
            float fast = Mathf.Clamp01(speed / CurlingBar.Fastest);
            audio.SetLoop(AudioLoop.Stone, 0.15f + 0.45f * fast, 0.7f + 0.5f * fast);
            if (_game.Sweeping) audio.SetLoop(AudioLoop.Sweep, 0.5f, 1.08f);
        }

        private static Vector3 Vec(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
        private static Vec3 Vec(Vector3 v) => new Vec3(v.x, v.y, v.z);

        #endregion
    }
}
