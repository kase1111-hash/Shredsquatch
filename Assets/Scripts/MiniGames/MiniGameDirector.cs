using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;
using Shredsquatch.Lifts;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// Every mini game but the curling, which has a director of its own: the darts, the marshmallows and the shuffleboard in the lodge's
    /// game corner, and the ice fishing on the lake. Puts the sets (IMiniGameSet) down at the place the rider comes
    /// to, tells them of it, and when they stop on its mat pauses the run (GameManager.StartMiniGame) and runs
    /// the games there: the clock, the camera, the sounds and the pay. The page (GameFlowUI.MiniGame) shows the session
    /// and hands on what the player holds. Afterwards, or as soon as they have had enough, the ride goes on from
    /// the mat: 3, 2, 1 over the rider's own view. Everything the run counts stands still meanwhile, for time does.
    /// A fault switches the games off with one warning, and never keeps a run paused.
    /// </summary>
    public sealed class MiniGameDirector : MonoBehaviour
    {
        /// <summary>The one director in the scene (created by SceneInitializer.EnsureSystems).</summary>
        public static MiniGameDirector Instance { get; private set; }

        private const float ScanInterval = 0.5f;

        // Shown from this far above the mat until this far below it (m)
        private const double ShowAhead = 280, ShowPast = 60;

        /// <summary>The ride begins again at this pace: indoors, with a doorway to go through, and on the lake (km/h).</summary>
        public const float LodgeRideOnKmh = 20f, LakeRideOnKmh = 45f;

        /// <summary>The lodge's floor lies this far over the snow it is drawn on (m): what stands on it does too.</summary>
        private const float FloorOver = 0.05f;

        // On the lake the two words come this far above the mat; in the lodge LodgeGamePlace says where (m)
        private const double LakeFirstWord = 170, LakeSecondWord = 70;

        // How far past its place a word is still worth saying (a rider put down there)
        private const double StillWorthIt = 40;

        // Longer than this in one frame is a hitch, not time to play
        private const float LongestStep = 0.1f;

        // One game at the place the rider is near
        private sealed class Stand
        {
            public MiniGamePlace Place;
            public MiniGameKind Kind;
            public IMiniGame Game;
            public IMiniGameSet Set;
            public double GroundY;
            public Quaternion Facing = Quaternion.identity;
            public bool Placed;
        }

        private static readonly MiniGameKind[] OnTheLake = { MiniGameKind.IceFishing };

        private readonly Dictionary<MiniGameKind, Stand> _stands = new Dictionary<MiniGameKind, Stand>();
        private readonly List<Stand> _here = new List<Stand>(4);
        private readonly GameCornerSet _corner = new GameCornerSet();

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

        private readonly MiniGameStage _stage = new MiniGameStage();
        private MiniGameInput _input;

        // The place the rider is near
        private bool _known;
        private bool _lake;
        private MiniGamePlace _place;
        private bool _cornerPlaced;
        private double _rugY, _signY;

        private float _nextScan;
        private int _told;          // how much the rider has been told of this place (0-2)
        private bool _asked;        // ...has been on its mat, and played or thought better of it
        private bool _turnedAway;   // ...or was too fast or had somebody on the sled, and has been told
        private bool _playing;
        private bool _givenBack;    // the rider's own view is back for the count
        private bool _failed;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        #region What the page needs

        /// <summary>The cards, the game that is on, the score and the countdown.</summary>
        public MiniGameSession Session { get; } = new MiniGameSession();

        /// <summary>A game is on, from its card to the end of the count: the run is paused for it.</summary>
        public bool IsPlaying => _playing;

        /// <summary>The game that was just played out made the player's best score yet.</summary>
        public bool NewBest { get; private set; }

        /// <summary>What the player holds, and how far they have dragged since the last time. Said every frame.</summary>
        public void Hold(in MiniGameInput input)
        {
            // A drag counts until it has been played, however the two are updated
            float x = _input.DragX, y = _input.DragY;
            _input = input;
            _input.DragX += x;
            _input.DragY += y;
        }

        /// <summary>Another of the games on the card.</summary>
        public void Pick(int index)
        {
            Session.Pick(index);
        }

        /// <summary>PLAY on the card.</summary>
        public void Play()
        {
            if (!_playing || Session.Phase != MiniGamePhase.Card || Session.Game == null) return;
            // The run is paused for the card's first game: say which it is before anything of it counts
            if (!_gameManager.StartMiniGame(Session.Kind, _place.Cycle, _place.Lane)) return;
            NewBest = false;
            _input = default;
            Session.Play();
        }

        /// <summary>ANOTHER GAME under the score.</summary>
        public void Another()
        {
            Session.Another();
        }

        /// <summary>RIDE ON, or the leave key.</summary>
        public void Leave()
        {
            if (_playing) Session.Leave();
        }

        /// <summary>
        /// The player looked away (another tab, a call, another window): the game waits, and whatever the button was held for
        /// is put down, nor does the run go on by itself at the end of the 3, 2, 1.
        /// </summary>
        public void LookAway()
        {
            if (_playing) Session.Wait(true);
        }

        /// <summary>For tests: the sets that stand near the rider.</summary>
        public int PlacedSets
        {
            get
            {
                int placed = 0;
                for (int i = 0; i < _here.Count; i++) placed += _here[i].Placed ? 1 : 0;
                return placed;
            }
        }

        /// <summary>For tests: the root of a game's set, or null when it does not stand anywhere.</summary>
        public Transform RootOf(MiniGameKind kind) => _stands.TryGetValue(kind, out Stand stand) && stand.Placed ? stand.Set.Root : null;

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
            foreach (Stand stand in _stands.Values) stand.Set.Destroy();
            _corner.Destroy();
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
        }

        private void Unhook()
        {
            if (_gameManager == null) return;
            _gameManager.OnRunStarted -= StartOver;
            _gameManager.OnReturnedToMenu -= StartOver;
            _gameManager = null;
        }

        // A new run, or none: nothing is left of a game (what has been played is GameManager's to forget)
        private void StartOver()
        {
            _playing = false;
            PutAway();
        }

        private void PutAway()
        {
            _known = false;
            _told = 0;
            _asked = _turnedAway = false;
            Session.Clear();
            for (int i = 0; i < _here.Count; i++) Hide(_here[i]);
            _here.Clear();
            _cornerPlaced = false;
            _corner.Hide();
            _nextScan = 0f;
        }

        private static void Hide(Stand stand)
        {
            if (stand.Placed) stand.Set.Hide();
            stand.Placed = false;
        }

        private void HandleShifted(Vector3 delta)
        {
            for (int i = 0; i < _here.Count; i++)
            {
                if (_here[i].Placed) Seat(_here[i]);
            }
            if (_cornerPlaced) _corner.Place(transform, _seed, _place.Cycle, _place.Lane, _rugY, _signY);
        }

        private void Update()
        {
            if (_failed) return;
            try
            {
                Hook();
                if (_gameManager == null || _rider == null) return;

                if (_playing) PlayOn(Mathf.Min(Time.unscaledDeltaTime, LongestStep));
                else if (_gameManager.CurrentState == GameState.Playing && ResolveWorld()) Ride();
            }
            catch (Exception e)
            {
                Fail(e);
            }

            // As the curling's director says it: whatever game they stopped for, the snow goes on falling
            if (Snowfall.Instance != null) Snowfall.Instance.RunsWhilePaused = _gameManager != null && _gameManager.AtGame != MiniGameKind.None;
        }

        // Never every frame: one warning, then there are no games, and a run that waited for one goes on
        private void Fail(Exception e)
        {
            _failed = true;
            bool wasPlaying = _playing;
            _playing = false;
            Debug.LogWarning("[MiniGameDirector] mini games switched off: " + e.Message);
            for (int i = 0; i < _here.Count; i++)
            {
                try
                {
                    Hide(_here[i]);
                }
                catch (Exception)
                {
                    // The set that failed may fail at this too: the rest and the run matter more
                    _here[i].Placed = false;
                }
            }
            if (_camera != null) _camera.ClearStage();
            if (wasPlaying && AtOneOfMine) _gameManager.ResumeGame();
        }

        private bool AtOneOfMine => _gameManager != null && _gameManager.AtGame != MiniGameKind.None && !_gameManager.AtCurling;

        #region Riding past

        private bool ResolveWorld()
        {
            if (_worldGiven) return _ground != null && _settings != null;
            if (_terrain == null) return false;
            if (_terrain.Seed != _seed) PutAway();
            _seed = _terrain.Seed;
            _settings = _terrain.Features;
            _ground = _terrainGround;
            return _settings != null;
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
            double z = CourseOrigin.CourseZ(rider.z);
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + ScanInterval;
                Scan(rider.x, z);
            }
            if (!_known) return;

            for (int i = 0; i < _here.Count; i++)
            {
                if (_here[i].Placed) _here[i].Set.Show(null, Time.deltaTime);
            }

            bool open = GameModes.HasStops(_gameManager.CurrentMode) && AnyLeft();
            Tell(rider.x, z, open && !_gameManager.CurrentRun.Towing);
            if (!_place.OnTheMat(rider.x, z))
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
                    TurnAway(MiniGameText.TooFast);
                    break;
                case CurlingWelcome.Towing:
                    TurnAway(MiniGameText.Towing);
                    break;
            }
        }

        private bool MayPlay(Stand stand) => stand.Placed && _gameManager.GameVisit.MayPlay(stand.Kind, stand.Place.Cycle, stand.Place.Lane);

        // The sets come up one after the other while the rider is still far off: until then every game here counts
        private bool AnyLeft()
        {
            for (int i = 0; i < _here.Count; i++)
            {
                if (_gameManager.GameVisit.MayPlay(_here[i].Kind, _here[i].Place.Cycle, _here[i].Place.Lane)) return true;
            }
            return false;
        }

        // Said once for each time they come on to it. Whoever slows down on it yet may still play
        private void TurnAway(string why)
        {
            if (_turnedAway) return;
            _turnedAway = true;
            Say(why, 2f);
        }

        /// <summary>Course z of the two words before the mat the rider is coming to: in time to choose a side, and in time to brake.</summary>
        public double FirstWordFrom => _lake ? _place.MatFromZ - LakeFirstWord : CourseMap.SectionStart(CourseSection.Lodge, _place.Cycle) + LodgeGamePlace.FirstWordV;
        public double SecondWordFrom => _lake ? _place.MatFromZ - LakeSecondWord : CourseMap.SectionStart(CourseSection.Lodge, _place.Cycle) + LodgeGamePlace.SecondWordV;

        private void Tell(double x, double z, bool open)
        {
            int word = z >= SecondWordFrom ? 2 : z >= FirstWordFrom ? 1 : 0;
            if (word <= _told) return;

            _told = word;
            if (!open || z > (word == 2 ? SecondWordFrom : FirstWordFrom) + StillWorthIt) return;
            int side = x < _place.MatFromX ? 1 : x > _place.MatToX ? -1 : 0;
            Say(word == 2 ? MiniGameText.SlowDown(_lake, side) : MiniGameText.ComingUp(_lake, side), 3.5f);
        }

        // Which place is the rider near, and does everything stand there? One set a scan: each is made the first time it is needed
        private void Scan(float x, double z)
        {
            bool found = LodgeGamePlace.TryNext(_seed, _settings, x, z, ShowAhead, out MiniGamePlace next), lake = false;
            if (!found) found = lake = LakeGamePlace.TryNext(_seed, _settings, x, z, ShowAhead, out next);

            if (_known && (!found || !Same(next, _place) || lake != _lake))
            {
                // Just past it, still in its lane and with nothing nearer: let it stand
                bool past = z > _place.MatToZ && z <= _place.MatToZ + ShowPast && LaneOf(x, _lake) == _place.Lane;
                if (found || !past) PutAway();
                else return;
            }
            if (!_known)
            {
                if (!found) return;
                _known = true;
                _lake = lake;
                _place = next;
                Gather();
            }
            if (_here.Count == 0) return;

            if (!_cornerPlaced && !_lake)
            {
                PlaceCorner();
                return;
            }
            for (int i = 0; i < _here.Count; i++)
            {
                if (!_here[i].Placed)
                {
                    Put(_here[i]);
                    return;
                }
            }
        }

        private static bool Same(in MiniGamePlace a, in MiniGamePlace b) => a.Cycle == b.Cycle && a.Lane == b.Lane;

        // As the places themselves count their lanes
        private int LaneOf(float x, bool lake)
        {
            if (!lake) return (int)Math.Round(CourseMap.LodgeLane(x) / CourseMap.LodgeLanePitch);
            // The lake's own place is asked for its lane: a rider in the middle of it is in it
            return x > _place.X - 200f && x < _place.X + 200f ? _place.Lane : int.MinValue;
        }

        // The games there are here
        private void Gather()
        {
            MiniGameKind[] kinds = _lake ? OnTheLake : LodgeGamePlace.Kinds;
            for (int i = 0; i < kinds.Length; i++)
            {
                if (!_stands.TryGetValue(kinds[i], out Stand stand))
                {
                    IMiniGame game = MiniGameCatalog.Game(kinds[i]);
                    IMiniGameSet set = game != null ? MiniGameCatalog.Set(kinds[i]) : null;
                    if (set == null) continue;
                    _stands[kinds[i]] = stand = new Stand { Kind = kinds[i], Game = game, Set = set };
                }
                stand.Place = _lake ? _place : LodgeGamePlace.At(_seed, _place.Cycle, _place.Lane, kinds[i]);
                stand.Placed = false;
                _here.Add(stand);
            }
        }

        private void Put(Stand stand)
        {
            MiniGamePlace at = stand.Place;
            if (!_ground(at.X, at.Z, out double y) || !_ground(at.X, at.Z - 2, out double above) || !_ground(at.X, at.Z + 2, out double below)) return;

            // What runs along the hill lies on it; what looks across it stands upright
            float yaw = at.Yaw * Mathf.Deg2Rad, ahead = Mathf.Cos(yaw);
            stand.Facing = Quaternion.LookRotation(new Vector3(Mathf.Sin(yaw), (float)((below - above) * 0.25) * ahead, ahead), Vector3.up);
            stand.GroundY = y + (_lake ? 0f : FloorOver);

            MiniGameModels.Template = _terrain != null ? _terrain.PlainMaterial : null;
            Seat(stand);
            stand.Placed = true;
            // The first one here: their sounds are made now, long before anybody throws anything
            if (AudioManager.Instance != null) AudioManager.Instance.PrepareMiniGameClips();
        }

        private void Seat(Stand stand)
        {
            var at = new Vector3(stand.Place.X, CourseOrigin.WorldY(stand.GroundY), CourseOrigin.WorldZ(stand.Place.Z));
            stand.Set.Place(at, stand.Facing, stand.Place.Side);
            Transform root = stand.Set.Root;
            if (root != null && root.parent == null) root.SetParent(transform, true);
        }

        private void PlaceCorner()
        {
            double start = CourseMap.SectionStart(CourseSection.Lodge, _place.Cycle), x = 0.5 * (_place.MatFromX + _place.MatToX);
            if (!_ground(x, start + LodgeGamePlace.RugV0, out _rugY) || !_ground(x, start + GameCornerSet.SignV, out _signY)) return;
            MiniGameModels.Template = _terrain != null ? _terrain.PlainMaterial : null;
            _corner.Place(transform, _seed, _place.Cycle, _place.Lane, _rugY, _signY);
            _cornerPlaced = true;
        }

        private static void Say(string words, float seconds)
        {
            if (HUDController.Instance != null) HUDController.Instance.ShowPrompt(words, seconds);
        }

        #endregion

        #region Playing

        private void Begin()
        {
            int left = 0;
            for (int i = 0; i < _here.Count; i++) left += MayPlay(_here[i]) ? 1 : 0;
            if (left == 0) return;
            var games = new IMiniGame[left];
            for (int i = 0, k = 0; i < _here.Count; i++)
            {
                if (MayPlay(_here[i])) games[k++] = _here[i].Game;
            }

            _asked = true;
            _input = default;
            _givenBack = false;
            NewBest = false;
            Session.Begin(_gameManager.CurrentDifficulty, UnityEngine.Random.Range(int.MinValue, int.MaxValue), games);
            Camera eye = Camera.main;
            if (eye != null) _stage.From(Vec(eye.transform.position), Vec(eye.transform.position + eye.transform.forward * 6f), eye.fieldOfView);

            // SLOW DOWN is done with: the HUD stands still for the game, and would say it again after it
            if (HUDController.Instance != null) HUDController.Instance.ShowPrompt(null);

            _playing = true;
            if (_gameManager.StartMiniGame(Session.Kind, _place.Cycle, _place.Lane)) return;
            _playing = false;
            Session.Clear();
        }

        private void PlayOn(float seconds)
        {
            // Ended from outside: a new run, the menu, a fault that sent the game back to it
            if (!AtOneOfMine)
            {
                _playing = false;
                Session.Clear();
                if (_camera != null) _camera.ClearStage();
                return;
            }

            Session.Advance(seconds, _input);
            _input.DragX = _input.DragY = 0f;
            Hear(Session.TakeNews());

            if (Session.Phase == MiniGamePhase.Done)
            {
                GoOnRiding();
                return;
            }

            // LEAVE THE GAME? and a player who looked away hold the picture still
            float shown = Session.Asking || Session.Waiting ? 0f : seconds;
            bool card = Session.Phase == MiniGamePhase.Card, on = Session.Phase == MiniGamePhase.Play || Session.Phase == MiniGamePhase.Result;
            for (int i = 0; i < _here.Count; i++)
            {
                if (_here[i].Placed) _here[i].Set.Show(on && _here[i].Kind == Session.Kind ? _here[i].Game : null, shown);
            }

            if (Session.Phase == MiniGamePhase.Countdown)
            {
                if (!_givenBack && _camera != null) _camera.ClearStage();
                _givenBack = true;
                return;
            }
            if (_camera == null || !_stands.TryGetValue(Session.Kind, out Stand stand) || stand.Set.Root == null) return;

            bool tall = UiFormats.ForScreen(Screen.width, Screen.height) == UiFormat.Tall;
            Vec3 eye, look;
            float fieldOfView;
            if (card) MiniGameStage.Card(stand.Kind, stand.Place.Side, tall, out eye, out look, out fieldOfView);
            else stand.Game.Stage(tall, out eye, out look, out fieldOfView);
            Transform root = stand.Set.Root;
            _stage.Glide(Vec(root.TransformPoint(Vec(eye))), Vec(root.TransformPoint(Vec(look))), fieldOfView, shown, card);
            Vector3 from = Vec(_stage.Eye), way = Vec(_stage.Look) - from;
            if (way.sqrMagnitude > 1e-4f) _camera.SetStage(from, Quaternion.LookRotation(way, Vector3.up), _stage.FieldOfView);
        }

        // The run goes on as it was, straight down the hill and with a moment to find one's feet
        private void GoOnRiding()
        {
            _playing = false;
            _gameManager.ResumeGame();

            if (_physics != null) _physics.SetSpeedAfterRecovery(_lake ? LakeRideOnKmh : LodgeRideOnKmh, 0f);
            if (_crash != null) _crash.Shield();
            var hunter = FindObjectOfType<SasquatchAI>();
            if (hunter != null) hunter.HoldAtLeast(ChaseTuning.For(_gameManager.CurrentDifficulty).LodgeMinGap);
            var boulders = FindObjectOfType<AvalancheDirector>();
            if (boulders != null) boulders.ClearSlope();
        }

        private void Hear(MiniGameNews news)
        {
            if (news == MiniGameNews.None) return;

            Session.Tell(out MiniGameView view);
            for (int i = 0; i < MiniGameSounds.Table.Length; i++)
            {
                MiniGameSounds.Row row = MiniGameSounds.Table[i];
                if ((news & row.News) != 0) Sound(row.Sound, row.VolumeAt(view.Force));
            }

            // From the first thing that counted this place has had its game, whether they stay to its end or not
            if ((news & MiniGameNews.Scored) != 0 && Session.Game != null) _gameManager.NoteMiniGame(Session.Game.Result);
            if ((news & MiniGameNews.Bullseye) != 0) Speak(ShoutMood.Cheer);
            if ((news & MiniGameNews.Finished) == 0 || Session.Game == null) return;

            MiniGameResult result = Session.Game.Result;
            NewBest = _gameManager.FinishMiniGame(result);
            Sound(result.Outcome == MiniGameOutcome.Won ? SoundId.TrickBig : SoundId.TrickSmall, 1f);
            Speak(ShoutMood.Cheer);
        }

        // The regular at the board is the one voice there is
        private void Speak(ShoutMood mood)
        {
            if (Session.Kind == MiniGameKind.Darts && _stands.TryGetValue(MiniGameKind.Darts, out Stand stand) && stand.Set is DartsSet darts && darts.Regular != null)
            {
                ToyAudio.Shout(darts.Regular.Mouth, darts.Regular.Voice, mood);
            }
        }

        private static void Sound(SoundId id, float volume)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUi(id, volume);
        }

        /// <summary>
        /// What is heard under a game (GameAudioDirector asks each frame of a paused run, with every loop of the ride
        /// silenced): the wind over the lake. The lodge is quiet, for its games are listened to.
        /// </summary>
        public void DriveLoops(AudioManager audio)
        {
            if (!_playing || Session.Asking || Session.Waiting || Session.Kind != MiniGameKind.IceFishing) return;
            audio.SetLoop(AudioLoop.Wind, 0.12f, 0.75f);
        }

        private static Vector3 Vec(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
        private static Vec3 Vec(Vector3 v) => new Vec3(v.x, v.y, v.z);

        #endregion
    }
}
