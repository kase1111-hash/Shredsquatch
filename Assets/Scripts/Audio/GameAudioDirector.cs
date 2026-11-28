using UnityEngine;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Progression;
using Shredsquatch.Sasquatch;
using Shredsquatch.Tricks;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// Decides what the game sounds like from moment to moment: turns gameplay events into
    /// one-shots, keeps the wind, snow and grind loops in step with the rider, gives the
    /// Sasquatch its footfalls, breath and growls, and picks the music for the state of the chase.
    /// AudioManager does the actual playing.
    /// </summary>
    public class GameAudioDirector : MonoBehaviour
    {
        public static GameAudioDirector Instance { get; private set; }

        private const float TopSpeedKmh = 120f;
        private const float MinLandingAirtime = 0.25f;   // shorter hops over bumps stay quiet
        private const float HardLandingAirtime = 1.4f;
        private const float BigTrickPoints = 3000f;
        private const float CoinStreakWindow = 1.2f;     // coins along a line are 8-14 m apart: up to a second at cruise
        private const float AchievementGap = 0.25f;      // two unlocked together must not play as one doubled sting
        private const float ChaseMusicEnter = 300f;      // m
        private const float ChaseMusicExit = 450f;
        private const float HeartbeatDistance = 150f;
        private const float FootstepDistance = 260f;
        private const float GrowlDistance = 180f;
        private const float SasquatchMinDistance = 25f;  // full volume inside this range
        private const float SasquatchMaxDistance = 420f;

        // Player
        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private JumpController _jump;
        private CrashHandler _crash;
        private TrickController _tricks;
        private RailGrindController _rails;
        private PowerupManager _powerups;

        // Sasquatch
        private SasquatchAI _sasquatch;
        private AudioSource _sasquatchSteps;   // footfalls, heard from where it is
        private AudioSource _sasquatchVoice;   // growls, on their own source: each footfall changes its source's pitch
        private float _footstepTimer;
        private float _growlTimer;
        private float _heartbeatTimer;
        private bool _chaseMusic;
        private bool _wasRepelled;

        private AchievementManager _achievements;

        private float _lastCoinTime = -10f;
        private int _coinStreak;
        private float _lastAchievementTime = -10f;
        private float _rumble;
        private float _gust;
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
                gm.OnGameOver += HandleGameOver;
                gm.OnCoinCollected += HandleCoin;
                gm.OnBestDistanceBeaten += HandleBestBeaten;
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
                gm.OnGameOver -= HandleGameOver;
                gm.OnCoinCollected -= HandleCoin;
                gm.OnBestDistanceBeaten -= HandleBestBeaten;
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
            }
            if (_rails != null)
            {
                _rails.OnGrindStart -= HandleGrindStart;
                _rails.OnGrindComplete -= HandleGrindComplete;
                _rails.OnGrindFail -= HandleGrindFail;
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

            if (_jump != null)
            {
                _jump.OnJump += HandleJump;
                _jump.OnLand += HandleLand;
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
            }
            if (_rails != null)
            {
                _rails.OnGrindStart += HandleGrindStart;
                _rails.OnGrindComplete += HandleGrindComplete;
                _rails.OnGrindFail += HandleGrindFail;
            }
            if (_powerups != null)
            {
                _powerups.OnPowerupActivated += HandlePowerupOn;
                _powerups.OnPowerupExpired += HandlePowerupOff;
            }
        }

        /// <summary>Give the Sasquatch its voice and listen for its entrance and its catch.</summary>
        public void SetSasquatch(SasquatchAI sasquatch)
        {
            if (sasquatch == _sasquatch && (sasquatch == null || _sasquatchSteps != null)) return;

            if (_sasquatch != null)
            {
                _sasquatch.OnSpawn -= HandleSasquatchSpawn;
                _sasquatch.OnCatchPlayer -= HandleSasquatchCatch;
            }

            // The sources live on the Sasquatch; take them back before moving on
            if (_sasquatchSteps != null) Destroy(_sasquatchSteps);
            if (_sasquatchVoice != null) Destroy(_sasquatchVoice);
            _sasquatchSteps = null;
            _sasquatchVoice = null;

            _sasquatch = sasquatch;
            _chaseMusic = false;

            if (_sasquatch == null) return;

            _sasquatch.OnSpawn += HandleSasquatchSpawn;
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
                UpdateRideLoops(audio, gm);
                UpdateChase(audio, Time.deltaTime);
            }
            else
            {
                audio.SilenceLoops();
            }

            UpdateMusic(audio, state);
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

            // The board on snow: a soft glide, louder on edge and when skidding to brake
            float snow = 0f;
            float snowPitch = 1f;
            if (grounded && !down && !grinding && _physics.CurrentSpeedKmh > 5f)
            {
                float carve = Mathf.Clamp01(Mathf.Abs(_physics.LeanAngle) / Constants.Carving.CarveMaxAngle);
                bool braking = _input != null && _input.IsBraking;
                snow = Mathf.Lerp(0.08f, 0.3f, speed) + 0.45f * carve * carve + (braking ? 0.35f : 0f);
                snowPitch = 0.85f + 0.3f * speed + 0.12f * carve - (braking ? 0.1f : 0f);
            }
            audio.SetLoop(AudioLoop.Snow, Mathf.Clamp01(snow), snowPitch);

            // Boxes are plastic and sound duller than steel rails
            float grindPitch = (0.8f + 0.5f * speed) * (grinding && _rails.IsBoxGrinding ? 0.8f : 1f);
            audio.SetLoop(AudioLoop.Grind, grinding && !down ? 0.6f : 0f, grindPitch);

            audio.SetLoop(AudioLoop.Rumble, _rumble, 1f);

            bool storm = gm.CurrentMode == GameMode.Storm;
            audio.SetLoop(AudioLoop.Storm, storm ? Mathf.Clamp01(0.45f + 0.5f * _gust) : 0f, 1f + 0.15f * _gust);
        }

        private void UpdateChase(AudioManager audio, float dt)
        {
            bool active = _sasquatch != null && _sasquatch.IsActive;
            float distance = active ? _sasquatch.DistanceToPlayer : float.MaxValue;

            // Hysteresis so the music doesn't flap at the threshold
            if (!active) _chaseMusic = false;
            else if (distance < ChaseMusicEnter) _chaseMusic = true;
            else if (distance > ChaseMusicExit) _chaseMusic = false;

            if (!active) return;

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

            if (_sasquatchSteps == null || _sasquatchVoice == null) return;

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
            bool repelled = _sasquatch.IsRepelled;
            _growlTimer -= dt;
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

        private void UpdateMusic(AudioManager audio, GameState state)
        {
            switch (state)
            {
                case GameState.MainMenu:
                    audio.PlayMusic(MusicTrack.Menu);
                    audio.SetMusicDuck(1f);
                    break;
                case GameState.Playing:
                    audio.PlayMusic(_chaseMusic ? MusicTrack.Chase : MusicTrack.Ride);
                    audio.SetMusicDuck(1f);
                    break;
                case GameState.Paused:
                    audio.SetMusicDuck(0.4f);
                    break;
                case GameState.GameOver:
                    // Silence makes the results land; the menu theme returns with the menu
                    if (_lastState != GameState.GameOver) audio.StopMusic();
                    break;
            }
        }

        #region Event sounds

        private static void Play(SoundId id, float volume = 1f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.Play(id, volume);
        }

        private void HandleRunStarted()
        {
            _coinStreak = 0;
            _chaseMusic = false;
            _heartbeatTimer = 0f;
            _footstepTimer = 0f;
            _growlTimer = Random.Range(3f, 6f);
            _rumble = 0f;
            _gust = 0f;
            Play(SoundId.RunStart, 0.9f);
        }

        private void HandleGameOver()
        {
            GameManager gm = GameManager.Instance;
            bool caught = gm != null && gm.LastEndReason == RunEndReason.Caught;

            // Let the catch roar ring before the sting
            if (caught) Invoke(nameof(PlayGameOverSting), 1.1f);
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

        private void HandleBestBeaten() => Play(SoundId.NewBest);

        private void HandleAchievement(Achievement achievement)
        {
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

            if (airTime >= HardLandingAirtime || !wasClean)
            {
                Play(SoundId.LandHard, Mathf.Lerp(0.7f, 1f, Mathf.InverseLerp(HardLandingAirtime, 3f, airTime)));
            }
            else
            {
                Play(SoundId.LandSoft, Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(MinLandingAirtime, HardLandingAirtime, airTime)));
            }
        }

        private void HandleCrash() => Play(SoundId.Crash);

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
        }

        private void HandleCombo(int combo)
        {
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
        }

        private void HandleGrindFail() => Play(SoundId.GrindFail);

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
        }

        private void HandleSasquatchCatch() => Play(SoundId.SasquatchCatch);

        #endregion
    }
}
