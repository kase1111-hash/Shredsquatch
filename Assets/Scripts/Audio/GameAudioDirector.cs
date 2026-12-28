using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Film;
using Shredsquatch.Lake.Curling;
using Shredsquatch.MiniGames;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Progression;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;
using Shredsquatch.Tricks;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// Decides what the game sounds like from moment to moment: turns gameplay events into
    /// one-shots, keeps the wind, snow, ice and grind loops in step with the rider, gives the
    /// Sasquatch its footfalls, breath and growls, gives the animals their calls and the chased
    /// bear its breath (GameAudioDirector.Wildlife.cs), plays the chase's, the slalom's, the town's
    /// and the lifts' news and the town's bells (GameAudioDirector.Town.cs), gives the rider a
    /// voice (RiderMood decides when) and picks the music for the state of the chase.
    /// AudioManager does the actual playing.
    /// </summary>
    public partial class GameAudioDirector : MonoBehaviour
    {
        public static GameAudioDirector Instance { get; private set; }

        private const float BeltSoundGap = 1.5f;    // a board that hops along a belt does not ring at every touch
        private const float TopSpeedKmh = 120f;
        private const float MinLandingAirtime = 0.25f;   // shorter hops over bumps stay quiet
        private const float HardLandingAirtime = 1.4f;
        private const float BigTrickPoints = 3000f;
        private const float CoinStreakWindow = 1.2f;     // coins along a line are 8-14 m apart: up to a second at cruise
        private const float TargetStreakWindow = 2f;     // targets stand further apart, and a throw takes time to land
        private const float AchievementGap = 0.25f;      // two unlocked together must not play as one doubled sting
        private const float HeartbeatDistance = 150f;      // m
        private const float FootstepDistance = 260f;
        private const float WallHeardFrom = 420f;       // the avalanche's wall of snow
        private const float GrowlDistance = 180f;
        private const float DazedGrowlDelay = 2.5f;      // no snarl over its birdies; it wakes up cross
        private const float SasquatchMinDistance = 25f;  // full volume inside this range
        private const float SasquatchMaxDistance = 420f;
        private const float CreditsMusicDuck = 0.6f;
        private const float FallMusicDuck = 0.15f;       // the music sinks away down a crevasse

        // Player
        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private JumpController _jump;
        private CrashHandler _crash;
        private TrickController _tricks;
        private RailGrindController _rails;
        private PowerupManager _powerups;
        private CrevasseWatcher _crevasse;

        // Sasquatch
        private SasquatchAI _sasquatch;
        private AudioSource _sasquatchSteps;   // footfalls, heard from where it is
        private AudioSource _sasquatchVoice;   // growls, on their own source: each footfall changes its source's pitch
        private float _footstepTimer;
        private float _growlTimer;
        private float _heartbeatTimer;
        private readonly ChaseMusicRule _chaseMusic = new ChaseMusicRule();
        private bool _wasRepelled;

        // The music follows the time of day the run has reached, so being put back up the slope
        // never switches it back; and the last track asked for, which sets the next fade's pace
        private readonly DayProgress _day = new DayProgress();
        private MusicTrack? _musicAsked;

        // The rider's voice. A trick's name and points arrive just before its combo count
        private readonly RiderMood _mood = new RiderMood();
        private bool _trickWaiting;
        private string _trickName;
        private int _trickPoints;

        // Down a crevasse: the beds cut and the music sinks; at the bottom, silence
        private bool _falling;
        // One thump a touchdown: JumpController's OnLand and TrickController's grade (OnLanded) come
        // in the same frame in either order, so the touchdown's sound is played in LateUpdate
        private bool _landPending;
        private float _landPendingAir;
        private bool _landPendingClean;
        private int _sketchyFrame = -1;
        private bool _onBelt;                  // on a snow belt, and when the board last came onto one
        private float _beltSounded = -10f;
        private bool _squashed;

        private AchievementManager _achievements;

        private float _lastCoinTime = -10f;
        private int _coinStreak;
        private float _lastTargetTime = -10f;
        private int _targetStreak;
        private float _lastAchievementTime = -10f;
        private float _rumble;
        private float _gust;
        private float _stormWind;       // the steady wind under the gusts, 0-1
        private float _stormSide;       // where it blows to, -1 to 1

        // The howl is heard this far over on the side the wind comes from
        private const float StormPan = 0.5f;
        private bool _mealIsOn;         // the Sasquatch has caught the rider and eats before the sting
        private GameState _lastState = GameState.MainMenu;
        private bool _subscribed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnRunStarted += HandleRunStarted;
                gm.OnReturnedToMenu += HandleReturnedToMenu;
                gm.OnGameOver += HandleGameOver;
                gm.OnCoinCollected += HandleCoin;
                gm.OnBestDistanceBeaten += HandleBestBeaten;
                gm.OnTargetScored += HandleTargetScored;
                _subscribed = true;
                _lastState = gm.CurrentState;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            GameManager gm = GameManager.Instance;
            if (gm != null && _subscribed)
            {
                gm.OnRunStarted -= HandleRunStarted;
                gm.OnReturnedToMenu -= HandleReturnedToMenu;
                gm.OnGameOver -= HandleGameOver;
                gm.OnCoinCollected -= HandleCoin;
                gm.OnBestDistanceBeaten -= HandleBestBeaten;
                gm.OnTargetScored -= HandleTargetScored;
            }

            SetPlayer(null);
            SetSasquatch(null);
            SetAchievementManager(null);
        }

        #region Wiring

        /// <summary>Listen to the rider's components. Pass null to stop.</summary>
        public void SetPlayer(GameObject player)
        {
            if (_jump != null)
            {
                _jump.OnJump -= HandleJump;
                _jump.OnLand -= HandleLand;
                _jump.OnPerfectPop -= HandlePerfectPop;
                _jump.OnChargeFull -= HandleChargeFull;
            }
            if (_crash != null)
            {
                _crash.OnRagdollStart -= HandleCrash;
                _crash.OnRecoveryComplete -= HandleRecovered;
                _crash.OnGraze -= HandleGraze;
            }
            if (_tricks != null)
            {
                _tricks.OnTrickCompleted -= HandleTrick;
                _tricks.OnComboUpdated -= HandleCombo;
                _tricks.OnGrabStarted -= HandleGrab;
                _tricks.OnLanded -= HandleLanded;
            }
            if (_rails != null)
            {
                _rails.OnGrindStart -= HandleGrindStart;
                _rails.OnGrindComplete -= HandleGrindComplete;
                _rails.OnGrindFail -= HandleGrindFail;
                _rails.OnSecondRail -= HandleSecondRail;
                _rails.OnTeeterKnock -= HandleTeeterKnock;
                _rails.OnBendAhead -= HandleBendAhead;
            }
            if (_powerups != null)
            {
                _powerups.OnPowerupActivated -= HandlePowerupOn;
                _powerups.OnPowerupExpired -= HandlePowerupOff;
            }

            bool has = player != null;
            _physics = has ? player.GetComponent<SnowboardPhysics>() : null;
            _input = has ? player.GetComponent<PlayerInput>() : null;
            _jump = has ? player.GetComponent<JumpController>() : null;
            _crash = has ? player.GetComponent<CrashHandler>() : null;
            _tricks = has ? player.GetComponent<TrickController>() : null;
            _rails = has ? player.GetComponent<RailGrindController>() : null;
            _powerups = has ? player.GetComponent<PowerupManager>() : null;
            _crevasse = has ? player.GetComponent<CrevasseWatcher>() : null;
            _trickWaiting = false;

            if (_jump != null)
            {
                _jump.OnJump += HandleJump;
                _jump.OnLand += HandleLand;
                _jump.OnPerfectPop += HandlePerfectPop;
                _jump.OnChargeFull += HandleChargeFull;
            }
            if (_crash != null)
            {
                _crash.OnRagdollStart += HandleCrash;
                _crash.OnRecoveryComplete += HandleRecovered;
                _crash.OnGraze += HandleGraze;
            }
            if (_tricks != null)
            {
                _tricks.OnTrickCompleted += HandleTrick;
                _tricks.OnComboUpdated += HandleCombo;
                _tricks.OnGrabStarted += HandleGrab;
                _tricks.OnLanded += HandleLanded;
            }
            if (_rails != null)
            {
                _rails.OnGrindStart += HandleGrindStart;
                _rails.OnGrindComplete += HandleGrindComplete;
                _rails.OnGrindFail += HandleGrindFail;
                _rails.OnSecondRail += HandleSecondRail;
                _rails.OnTeeterKnock += HandleTeeterKnock;
                _rails.OnBendAhead += HandleBendAhead;
            }
            if (_powerups != null)
            {
                _powerups.OnPowerupActivated += HandlePowerupOn;
                _powerups.OnPowerupExpired += HandlePowerupOff;
            }
        }

        /// <summary>Give the Sasquatch its voice and listen for its entrance, its daze and its catch.</summary>
        public void SetSasquatch(SasquatchAI sasquatch)
        {
            if (sasquatch == _sasquatch && (sasquatch == null || _sasquatchSteps != null)) return;

            if (_sasquatch != null)
            {
                _sasquatch.OnSpawn -= HandleSasquatchSpawn;
                _sasquatch.OnStunned -= HandleSasquatchStunned;
                _sasquatch.OnAngered -= HandleSasquatchAngered;
                _sasquatch.OnCatchPlayer -= HandleSasquatchCatch;
            }

            // The sources live on the Sasquatch; take them back before moving on
            if (_sasquatchSteps != null) Destroy(_sasquatchSteps);
            if (_sasquatchVoice != null) Destroy(_sasquatchVoice);
            _sasquatchSteps = null;
            _sasquatchVoice = null;

            _sasquatch = sasquatch;
            _chaseMusic.Reset();

            if (_sasquatch == null) return;

            _sasquatch.OnSpawn += HandleSasquatchSpawn;
            _sasquatch.OnStunned += HandleSasquatchStunned;
            _sasquatch.OnAngered += HandleSasquatchAngered;
            _sasquatch.OnCatchPlayer += HandleSasquatchCatch;

            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                _sasquatchSteps = audio.CreateWorldSource(_sasquatch.gameObject, SoundId.SasquatchFootstep, false,
                    SasquatchMinDistance, SasquatchMaxDistance);
                _sasquatchVoice = audio.CreateWorldSource(_sasquatch.gameObject, SoundId.SasquatchGrowl, false,
                    SasquatchMinDistance, SasquatchMaxDistance);
                _sasquatch.SetProximityClip(audio.EnsureClip(SoundId.BreathLoop));
            }
        }

        public void SetAchievementManager(AchievementManager achievements)
        {
            if (_achievements != null) _achievements.OnAchievementUnlocked -= HandleAchievement;
            _achievements = achievements;
            if (_achievements != null) _achievements.OnAchievementUnlocked += HandleAchievement;
        }

        /// <summary>
        /// Low rumble for something heavy nearby (Avalanche boulders), 0-1. Call every frame it
        /// applies; it dies away when the calls stop.
        /// </summary>
        public void AddRumble(float level)
        {
            _rumble = Mathf.Max(_rumble, Mathf.Clamp01(level));
        }

        /// <summary>Extra howl on top of the storm bed while a gust blows (Storm mode), 0-1.</summary>
        public void AddGust(float level)
        {
            _gust = Mathf.Max(_gust, Mathf.Clamp01(level));
        }

        /// <summary>
        /// Storm mode's steady wind, 0-1, and the side the wind as a whole blows to, -1 (left) to 1
        /// (right): the storm is heard from the other one. It stays as it was last set.
        /// </summary>
        public void SetStormWind(float steady, float side)
        {
            _stormWind = Mathf.Clamp01(steady);
            _stormSide = Mathf.Clamp(side, -1f, 1f);
        }

        /// <summary>
        /// The rider has dropped into a crevasse: a scream, the ride's beds cut out and the music
        /// sinks away. ToyAudio calls this with the fall's sound, and the director also notices
        /// CrevasseWatcher.IsFalling by itself; calling it again changes nothing.
        /// </summary>
        public void BeginCrevasseFall()
        {
            if (_falling || !IsRiding()) return;

            _falling = true;
            _trickWaiting = false;
            Say(_mood.Fell());

            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.SilenceLoops();
        }

        /// <summary>The bottom of the crevasse, in the dark: the scream stops dead and the music goes with it.</summary>
        public void CrevasseSquashed()
        {
            _falling = true;
            _squashed = true;
            _trickWaiting = false;
            _mood.Fell();   // nothing more to say this run, if the fall was never heard

            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                audio.StopVoice();
                audio.SilenceLoops();
            }
        }

        #endregion

        private void Update()
        {
            AudioManager audio = AudioManager.Instance;
            GameManager gm = GameManager.Instance;
            if (audio == null || gm == null) return;

            GameState state = gm.CurrentState;
            float dt = Time.unscaledDeltaTime;

            if (state == GameState.Playing)
            {
                if (!_falling && _crevasse != null && _crevasse.IsFalling) BeginCrevasseFall();

                if (_falling) audio.SilenceLoops();
                else UpdateRideLoops(audio, gm);

                UpdateChase(audio, Time.deltaTime);
                UpdateWildlife(audio);
                UpdateTown(Time.deltaTime);
                UpdateLightShow(audio);
                UpdateDogRace(audio);

                // A trick whose combo count never followed it still gets its cheer
                if (_trickWaiting) LandTrick(1);
                Say(_mood.Update(Time.time));
            }
            else
            {
                audio.SilenceLoops();

                // The ride stands still for a game of curling or another, which have beds of their own
                if (gm.AtCurling && CurlingDirector.Instance != null) CurlingDirector.Instance.DriveLoops(audio);
                else if (gm.AtGame != MiniGameKind.None && MiniGameDirector.Instance != null) MiniGameDirector.Instance.DriveLoops(audio);
                if (state == GameState.Film && SasquatchFilmDirector.Instance != null) SasquatchFilmDirector.Instance.DriveLoops(audio);
            }

            UpdateMusic(audio, gm, state);
            _lastState = state;

            _rumble = Mathf.MoveTowards(_rumble, 0f, dt * 1.5f);
            _gust = Mathf.MoveTowards(_gust, 0f, dt * 1.5f);
        }

        private void UpdateRideLoops(AudioManager audio, GameManager gm)
        {
            if (_physics == null)
            {
                audio.SilenceLoops();
                return;
            }

            float speed = Mathf.Clamp01(_physics.CurrentSpeedKmh / TopSpeedKmh);
            bool grounded = _physics.IsGrounded;
            bool down = _crash != null && (_crash.IsInRagdoll || _crash.IsRecovering);
            bool grinding = _rails != null && _rails.IsGrinding;
            bool nitro = _powerups != null && _powerups.NitroActive;

            // Air rushing past: grows with speed, and is all there is to hear in the air
            float wind = Mathf.Lerp(0.05f, 0.75f, speed * Mathf.Sqrt(speed));
            if (!grounded) wind = Mathf.Min(1f, wind * 1.25f + 0.05f);
            if (nitro) wind = Mathf.Min(1f, wind + 0.15f);
            audio.SetLoop(AudioLoop.Wind, wind, Mathf.Lerp(0.75f, 1.3f, speed) + (nitro ? 0.1f : 0f));

            // The board on snow: a soft glide, louder on edge and when skidding to brake. On
            // glacier ice the hiss gives way to a glassy scrape, crossfaded by how icy it is
            float snow = 0f;
            float snowPitch = 1f;
            float ice = 0f;
            float icePitch = 1f;
            if (grounded && !down && !grinding && _physics.CurrentSpeedKmh > 5f)
            {
                float carve = Mathf.Clamp01(Mathf.Abs(_physics.LeanAngle) / Constants.Carving.CarveMaxAngle);
                bool braking = _input != null && _input.IsBraking;
                float icy = Mathf.Clamp01(_physics.IceAmount);

                snow = (Mathf.Lerp(0.08f, 0.3f, speed) + 0.45f * carve * carve + (braking ? 0.35f : 0f)) * (1f - icy);
                snowPitch = 0.85f + 0.3f * speed + 0.12f * carve - (braking ? 0.1f : 0f);
                if (_physics.Ride.Kind == RideKind.SnowBike) snowPitch *= 0.9f;     // heavier
                if (_physics.Ride.IsSled)
                {
                    // Two thin runners: a finer hiss than a board's
                    snowPitch *= 1.22f;
                    snow *= 0.8f;
                }

                // The edge chatters rather than bites: carving and braking scrape, but less than in snow
                ice = (0.15f + 0.45f * speed + 0.3f * carve * carve + (braking ? 0.25f : 0f)) * icy;
                icePitch = 0.85f + 0.35f * speed + 0.1f * carve;
            }

            // On a snow belt the motor hums instead, higher as it picks the rider up
            bool belt = grounded && !down && _physics.OnBelt;
            if (belt && !_onBelt && Time.time - _beltSounded > BeltSoundGap)
            {
                _beltSounded = Time.time;
                Play(SoundId.BeltOn, 0.6f);
            }
            _onBelt = belt;
            if (belt) snow = 0f;
            audio.SetLoop(AudioLoop.Belt, belt ? 0.35f : 0f, 0.8f + 0.4f * speed);
            audio.SetLoop(AudioLoop.Snow, Mathf.Clamp01(snow), snowPitch);
            audio.SetLoop(AudioLoop.Ice, Mathf.Clamp01(ice), icePitch);

            // Boxes are plastic and sound duller than steel rails
            float grindPitch = (0.8f + 0.5f * speed) * (grinding && _rails.IsBoxGrinding ? 0.8f : 1f);
            // It sings higher as the rider tips to the right and lower to the left, and is heard from that side
            // (the knocks of the warning are HandleTeeterKnock's)
            float tilt = grinding ? _rails.Balance : 0f;
            grindPitch *= 1f - 0.06f * tilt;
            audio.SetLoopPan(AudioLoop.Grind, -0.6f * tilt);
            audio.SetLoop(AudioLoop.Grind, grinding && !down ? 0.6f : 0f, grindPitch);

            audio.SetLoop(AudioLoop.Rumble, _rumble, 1f);

            bool storm = gm.CurrentMode == GameMode.Storm;
            audio.SetLoop(AudioLoop.Storm, storm ? Mathf.Clamp01(0.40f + 0.15f * _stormWind + 0.45f * _gust) : SnowstormLevel(), 1f + 0.15f * _gust);
            audio.SetLoopPan(AudioLoop.Storm, storm ? -StormPan * _stormSide : 0f);
        }

        // A snowstorm of the weather's is heard as well, quietly: there is no wind in it to brace against. Less under a roof
        private static float SnowstormLevel()
        {
            EnvironmentController sky = EnvironmentController.Instance;
            if (sky == null) return 0f;
            float open = Snowfall.Instance != null ? Snowfall.Instance.Share : 1f;
            return 0.12f * sky.StormShare * Mathf.Lerp(0.3f, 1f, open);
        }

        private void UpdateChase(AudioManager audio, float dt)
        {
            // In Avalanche Mode the wall of snow is the chaser: nerves, heartbeat and music are the same
            AvalancheFront wall = AvalancheDirector.Wall;
            bool active = wall != null || (_sasquatch != null && _sasquatch.IsActive);
            float distance = wall != null ? wall.Gap : active ? _sasquatch.DistanceToPlayer : float.MaxValue;
            bool stunned = wall == null && active && _sasquatch.IsStunned;

            // Its music as it closes in, for a while: the day's tracks have their turn too
            _chaseMusic.Tick(dt, active, distance);

            // The rider's nerves: a gasp at its first close approach, yelps while it is right behind
            Say(_mood.UpdateChase(Time.time, active, distance, stunned));

            // Nothing of the chase reaches the bottom of a crevasse, or comes indoors
            if (!active || _falling || (wall != null ? wall.Held : _sasquatch.IsWaitingOutside)) return;

            // Heartbeat: faster and louder as it closes in
            if (distance < HeartbeatDistance)
            {
                float danger = Mathf.InverseLerp(HeartbeatDistance, 30f, distance);
                _heartbeatTimer -= dt;
                if (_heartbeatTimer <= 0f)
                {
                    _heartbeatTimer = Mathf.Lerp(1.05f, 0.5f, danger);
                    audio.Play(SoundId.Heartbeat, Mathf.Lerp(0.45f, 1f, danger));
                }
            }
            else
            {
                _heartbeatTimer = 0f;
            }

            if (wall != null)
            {
                // The snow roars, from far off already
                AddRumble(Mathf.Lerp(0.12f, 1f, Mathf.InverseLerp(WallHeardFrom, 25f, distance)));
                return;
            }

            if (_sasquatchSteps == null || _sasquatchVoice == null) return;

            // Seeing stars: it stands there, so no footfalls and no snarls; the first footfall
            // comes as soon as it sets off again
            bool repelled = _sasquatch.IsRepelled;
            _growlTimer -= dt;
            if (stunned)
            {
                _footstepTimer = 0f;
                _wasRepelled = repelled;
                return;
            }

            // Footfalls at its bounding cadence, positioned on the beast itself
            if (distance < FootstepDistance)
            {
                _footstepTimer -= dt;
                if (_footstepTimer <= 0f)
                {
                    float speedMs = Mathf.Max(1f, _sasquatch.CurrentSpeed / 3.6f);
                    _footstepTimer = Mathf.Clamp(6.5f / speedMs, 0.24f, 0.6f);

                    AudioClip step = audio.EnsureClip(SoundId.SasquatchFootstep);
                    if (step != null)
                    {
                        _sasquatchSteps.pitch = Random.Range(0.92f, 1.06f);
                        _sasquatchSteps.volume = GameSettings.SfxVolume;
                        _sasquatchSteps.PlayOneShot(step, Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(FootstepDistance, 40f, distance)));
                    }
                }
            }

            // An occasional snarl when it is close, and one when the repellent hits it
            if ((distance < GrowlDistance && _growlTimer <= 0f) || (repelled && !_wasRepelled))
            {
                _growlTimer = Random.Range(5f, 9f);
                AudioClip growl = audio.EnsureClip(SoundId.SasquatchGrowl);
                if (growl != null)
                {
                    _sasquatchVoice.volume = GameSettings.SfxVolume;
                    _sasquatchVoice.PlayOneShot(growl, 1f);
                }
            }
            _wasRepelled = repelled;
        }

        private void UpdateMusic(AudioManager audio, GameManager gm, GameState state)
        {
            switch (state)
            {
                case GameState.MainMenu:
                    AskForMusic(audio, MusicTrack.Menu);
                    audio.SetMusicDuck(1f);
                    break;
                case GameState.Playing:
                    // The day's track for the time of day reached (Morning, Ride, Evening, Night),
                    // the light show's carol while in it, the chase's over all of them while it is on
                    _day.Reach(gm.CurrentRun.Distance);
                    AskForMusic(audio, MusicChoice.ForRide(_day.Phase, _chaseMusic.On, _inLightShow));
                    audio.SetMusicDuck(_squashed ? 0f : (_falling ? FallMusicDuck : 1f));
                    break;
                case GameState.Paused:
                    // Nobody gives chase during a game of curling or in the lodge: the day has its music back, and the chase's rests
                    if (gm.AtGame != MiniGameKind.None)
                    {
                        _chaseMusic.Tick(Time.unscaledDeltaTime, false, float.MaxValue);
                        AskForMusic(audio, MusicChoice.ForRide(_day.Phase, _chaseMusic.On, _inLightShow));
                    }
                    audio.SetMusicDuck(0.4f);
                    break;
                case GameState.Film:
                    // The day's own tracks, by the film's hour
                    if (SasquatchFilmDirector.Instance != null) AskForMusic(audio, MusicChoice.ForPhase(SasquatchFilmDirector.Instance.Phase));
                    audio.SetMusicDuck(1f);
                    break;
                case GameState.GameOver:
                    // The credits, and the results after them, have the menu theme, turned down
                    if (gm.LastEndReason == RunEndReason.Coffee)
                    {
                        AskForMusic(audio, MusicTrack.Menu);
                        audio.SetMusicDuck(CreditsMusicDuck);
                        break;
                    }

                    // Silence makes the results land; the menu theme returns with the menu
                    if (_lastState != GameState.GameOver)
                    {
                        audio.StopMusic();
                        _musicAsked = null;
                    }
                    break;
            }
        }

        // A time-of-day change fades slowly, as the light does; any other change at the usual
        // pace (MusicChoice.FadeFor). AudioManager ignores a track already asked for
        private void AskForMusic(AudioManager audio, MusicTrack track)
        {
            audio.PlayMusic(track, MusicChoice.FadeFor(_musicAsked, track));
            _musicAsked = track;
        }

        #region The rider's voice

        private static bool IsRiding()
        {
            GameManager gm = GameManager.Instance;
            return gm != null && gm.CurrentState == GameState.Playing;
        }

        /// <summary>
        /// Say a line in the voice of the outfit being worn, if the rider's mouth is free for it
        /// (RiderMood.CanSay). Only during a run.
        /// </summary>
        private void Say(RiderLine line)
        {
            if (line == RiderLine.None || !IsRiding()) return;

            float now = Time.time;
            if (!_mood.CanSay(line, now)) return;

            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;

            GameManager gm = GameManager.Instance;
            RiderSkinType skin = Cosmetics.Resolve(GameSettings.RiderSkin, gm.Progress.BestDistance);
            VoiceClip clip = RiderVoices.Line(skin, GameSettings.RiderColor, line);
            if (clip.IsEmpty) return;

            float seconds = audio.PlayVoice(clip.Id, clip.Pitch, LineVolume(line));
            if (seconds > 0f) _mood.Said(line, now, seconds);
        }

        // The clips differ in level already (a gasp is mostly breath, a cheer is belted out):
        // these bring each line to about the level of the stings it rides with. The scream is
        // the whole moment
        private static float LineVolume(RiderLine line)
        {
            switch (line)
            {
                case RiderLine.FallScream: return 1f;
                case RiderLine.Gasp: return 0.9f;
                case RiderLine.Yelp: return 0.85f;
                case RiderLine.Oof:
                case RiderLine.Phew: return 0.75f;
                default: return 0.7f;   // the cheers
            }
        }

        private void LandTrick(int combo)
        {
            _trickWaiting = false;
            if (IsRiding()) _mood.TrickLanded(Time.time, _trickName, _trickPoints, combo);
            _trickName = null;
        }

        #endregion

        #region Event sounds

        private static void PlayPitched(SoundId id, float pitch, float volume)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayPitched(id, pitch, volume);
        }

        private static void Play(SoundId id, float volume = 1f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(id, volume);
        }

        private void HandleRunStarted()
        {
            ResetRun();
            Play(SoundId.RunStart, 0.9f);

            // The rider may be put on the bike only after this, so what is picked is asked, not what is ridden
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.CurrentMode != GameMode.DogSled && Gear.ResolveRide(GearSettings.Ride, gm.Progress.SnowBikeUnlocked) == RideKind.SnowBike) Play(SoundId.BikeBell, 0.7f);
        }

        private void HandleReturnedToMenu() => ResetRun();

        // Whatever the last run left ringing or waiting goes: its sting, its last words, the fall
        private void ResetRun()
        {
            CancelInvoke(nameof(PlayGameOverSting));
            CancelInvoke(nameof(PlayMeal));
            _mealIsOn = false;

            _coinStreak = 0;
            _lastCoinTime = -10f;
            _targetStreak = 0;
            _lastTargetTime = -10f;
            _chaseMusic.Reset();
            _day.Reset();
            _musicAsked = null;
            _heartbeatTimer = 0f;
            _footstepTimer = 0f;
            _growlTimer = Random.Range(3f, 6f);
            _wasRepelled = false;
            _rumble = 0f;
            _gust = 0f;
            _stormWind = _stormSide = 0f;

            _mood.Reset();
            _trickWaiting = false;
            _trickName = null;
            _falling = false;
            _squashed = false;
            ResetWildlife();
            ResetTown();

            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                audio.StopVoice();
                audio.StopMoment();
            }
        }

        private void HandleGameOver()
        {
            EndBearChase();

            GameManager gm = GameManager.Instance;
            RunEndReason reason = gm != null ? gm.LastEndReason : RunEndReason.Caught;

            // The crevasse has had its fall and its squash; the dark stays silent
            if (reason == RunEndReason.Crevasse) return;

            // The credits have music of their own
            if (reason == RunEndReason.Coffee) return;

            // After the Sasquatch has eaten; without one there is only the end of the run to wait out
            if (reason == RunEndReason.Caught) Invoke(nameof(PlayGameOverSting), _mealIsOn ? CatchMeal.StingAt : 1.1f);
            else if (reason == RunEndReason.Buried) Invoke(nameof(PlayGameOverSting), 1.6f);     // after the roar of the snow
            else PlayGameOverSting();
        }

        private void PlayGameOverSting()
        {
            // The player may already have hit "ride again"
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.CurrentState == GameState.GameOver) Play(SoundId.GameOver, 0.9f);
        }

        private void HandleCoin(int coins)
        {
            // Coins picked up in quick succession climb in pitch
            float now = Time.unscaledTime;
            _coinStreak = now - _lastCoinTime <= CoinStreakWindow ? Mathf.Min(_coinStreak + 1, PitchLadder.CoinRungs - 1) : 0;
            _lastCoinTime = now;

            if (AudioManager.Instance != null)
            {
                // Each step of the ladder keeps the coin's two notes in the music's key
                AudioManager.Instance.PlayPitched(SoundId.Coin, PitchLadder.Coin(_coinStreak), 0.9f);
            }
        }

        private void HandleTargetScored(TargetScore target)
        {
            // Targets hit in quick succession climb in pitch, like coins, and stay in the music's key
            float now = Time.unscaledTime;
            _targetStreak = now - _lastTargetTime <= TargetStreakWindow ? Mathf.Min(_targetStreak + 1, PitchLadder.TargetRungs - 1) : 0;
            _lastTargetTime = now;

            // A slalom gate rings its own bell up the same ladder: gates come about a second apart,
            // inside the streak window, so the ladder climbs gate by gate
            if (AudioManager.Instance != null)
            {
                SoundId id = target.Kind == ScoreTargetKind.SlalomGate ? SoundId.GatePass : SoundId.ScorePop;
                AudioManager.Instance.PlayPitched(id, PitchLadder.Target(_targetStreak), 0.9f);
            }
        }

        private void HandleBestBeaten() => Play(SoundId.NewBest);

        private void HandleAchievement(Achievement achievement)
        {
            // The coffee that finishes the game saves the run while its receipt comes up: a sound
            // there would tell it from any other coffee. The results page lists what it unlocked
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.LastSale == CoffeeSale.SoldAndDone) return;

            // Several can unlock in the same frame (a run that ends on two milestones)
            float now = Time.unscaledTime;
            if (now - _lastAchievementTime < AchievementGap) return;
            _lastAchievementTime = now;

            Play(SoundId.Achievement, 0.9f);
        }

        private void HandleJump(float estimatedAirtime)
        {
            Play(SoundId.Jump, Mathf.Lerp(0.7f, 1f, Mathf.InverseLerp(0.5f, 2f, estimatedAirtime)));
        }

        private void HandleLand(float airTime, bool wasClean)
        {
            if (airTime < MinLandingAirtime) return;
            _landPending = true;
            _landPendingAir = airTime;
            _landPendingClean = wasClean;
        }

        /// <summary>How the landing was judged: a stomp slaps down, a sketchy landing makes the touchdown's thump a hard one.</summary>
        private void HandleLanded(LandingResult result)
        {
            switch (result.Grade)
            {
                case LandingGrade.Stomp:
                    Play(SoundId.Stomp);
                    break;
                case LandingGrade.Sketchy:
                    _sketchyFrame = Time.frameCount;
                    break;
            }
        }

        /// <summary>Plays this frame's touchdown once: hard after a long air or a sketchy grade, soft otherwise.</summary>
        private void LateUpdate()
        {
            bool sketchy = _sketchyFrame == Time.frameCount;
            if (_landPending)
            {
                float airTime = _landPendingAir;
                if (sketchy || airTime >= HardLandingAirtime || !_landPendingClean)
                {
                    Play(SoundId.LandHard, sketchy && airTime < HardLandingAirtime
                        ? 0.8f
                        : Mathf.Lerp(0.7f, 1f, Mathf.InverseLerp(HardLandingAirtime, 3f, airTime)));
                }
                else
                {
                    Play(SoundId.LandSoft, Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(MinLandingAirtime, HardLandingAirtime, airTime)));
                }
            }
            else if (sketchy)
            {
                Play(SoundId.LandHard, 0.8f);
            }
            _landPending = false;
            _sketchyFrame = -1;
        }

        private void HandlePerfectPop(int points) => Play(SoundId.PerfectPop);

        private void HandleChargeFull() => Play(SoundId.ChargeFull);

        private void HandleCrash()
        {
            // Through the ice there is a splash instead (ThinIceWatcher)
            if (_crash == null || _crash.LastCause != WipeoutCause.Dunk)
            {
                Play(SoundId.Crash);
                if (_physics != null && _physics.Ride.Kind != RideKind.Snowboard) Play(SoundId.BikeClatter, 0.8f);
            }

            // The wipeout knocks the wind out of the rider, and any cheer still waiting with it
            if (IsRiding()) Say(_mood.Crashed());
        }

        private void HandleRecovered()
        {
            // A rider caught while down still finishes getting up, behind the results screen
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.CurrentState != GameState.Playing) return;

            Play(SoundId.Recover);
        }

        private void HandleGraze() => Play(SoundId.NearMiss, 0.9f);
        private void HandleGrab(GrabType grab) => Play(SoundId.GrabStart, 0.8f);

        private void HandleTrick(string trickName, int points)
        {
            Play(points >= BigTrickPoints ? SoundId.TrickBig : SoundId.TrickSmall);

            // The cheer waits for the combo count, which follows at once
            _trickName = trickName;
            _trickPoints = points;
            _trickWaiting = true;
        }

        private void HandleCombo(int combo)
        {
            if (_trickWaiting) LandTrick(combo);

            if (combo < 2 || AudioManager.Instance == null) return;

            // One step up the pentatonic scale per link in the chain
            AudioManager.Instance.PlayPitched(SoundId.ComboUp, PitchLadder.Combo(combo));
        }

        private void HandleGrindStart(string railName) => Play(SoundId.GrindStart);

        private void HandleGrindComplete(int points)
        {
            Play(SoundId.GrindEnd);
            if (points >= BigTrickPoints) Play(SoundId.TrickBig);
            else if (points > 0) Play(SoundId.TrickSmall, 0.8f);

            if (IsRiding()) _mood.GrindLanded(Time.time, points);
        }

        private void HandleGrindFail() => Play(SoundId.GrindFail);

        // Caught by the other rail: the board bites on it, and the catch rings
        private void HandleSecondRail(int points)
        {
            Play(SoundId.GrindStart);
            Play(SoundId.TrickSmall, 0.8f);
        }

        // Teetering on a rail: a knock over and over, louder and higher as the time to steer back runs out
        private void HandleTeeterKnock(float left) => PlayPitched(SoundId.SignKnock, 1.35f - 0.3f * left, 0.75f - 0.2f * left);

        // A sharp bend under the board in a moment: one light tick
        private void HandleBendAhead(float degrees) => PlayPitched(SoundId.ChargeFull, 1.5f, 0.35f);

        private void HandlePowerupOn(PowerupType type)
        {
            switch (type)
            {
                case PowerupType.GoldenBoard:
                    Play(SoundId.GoldenBoardOn);
                    break;
                case PowerupType.NitroTuck:
                    Play(SoundId.NitroOn);
                    break;
                case PowerupType.Repellent:
                    Play(SoundId.RepellentOn);
                    break;
            }
        }

        private void HandlePowerupOff(PowerupType type) => Play(SoundId.PowerupExpire, 0.8f);

        private void HandleSasquatchSpawn()
        {
            // It appears 800 m up the slope, far beyond anything positional audio would carry:
            // the entrance roar is played at the listener so it fills the valley
            Play(SoundId.SasquatchRoar);
            _growlTimer = Random.Range(6f, 10f);

            // The roar reaches the rider, and a moment later the rider gasps
            if (IsRiding()) _mood.SasquatchAppeared(Time.time);
        }

        private void HandleSasquatchStunned()
        {
            if (_sasquatch == null || !IsRiding()) return;

            // The bonk, the groan and the birdies come from where it stands, cutting off any snarl
            AudioManager audio = AudioManager.Instance;
            AudioClip dazed = audio != null ? audio.EnsureClip(SoundId.SasquatchDazed) : null;
            if (dazed != null && _sasquatchVoice != null)
            {
                _sasquatchVoice.Stop();
                _sasquatchVoice.volume = GameSettings.SfxVolume;
                _sasquatchVoice.PlayOneShot(dazed, 1f);
            }
            else
            {
                ToyAudio.PlayAt(ToyCue.SasquatchDazed, _sasquatch.transform.position);
            }

            _growlTimer = Mathf.Max(_growlTimer, DazedGrowlDelay);
            _mood.SasquatchDazed(Time.time, _sasquatch.DistanceToPlayer);
        }

        private void HandleSasquatchAngered()
        {
            if (_sasquatch == null || !IsRiding()) return;

            // Its entrance roar once more, this time from where it is, over whatever it was grumbling
            AudioManager audio = AudioManager.Instance;
            AudioClip roar = audio != null ? audio.EnsureClip(SoundId.SasquatchRoar) : null;
            if (roar == null || _sasquatchVoice == null) return;
            _sasquatchVoice.Stop();
            _sasquatchVoice.volume = GameSettings.SfxVolume;
            _sasquatchVoice.PlayOneShot(roar, 1f);
            _growlTimer = Mathf.Max(_growlTimer, DazedGrowlDelay);
        }

        /// <summary>
        /// The rider is caught: its roar, then its meal, then (HandleGameOver) the sting, one after the
        /// other, and then silence.
        /// </summary>
        private void HandleSasquatchCatch()
        {
            Play(SoundId.SasquatchCatch);

            // A snarl begun a moment before would run on under the roar
            if (_sasquatchVoice != null) _sasquatchVoice.Stop();

            _mealIsOn = true;
            Invoke(nameof(PlayMeal), CatchMeal.StartsAt);
        }

        private void PlayMeal()
        {
            // The player may already have hit "ride again"
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.GameOver) return;

            // On the channel for one long sound at a time, which never repeats and which a new run cuts
            AudioManager audio = AudioManager.Instance;
            if (audio != null) audio.PlayMoment(SoundId.SasquatchMunch, 0.95f);
        }

        #endregion
    }
}
