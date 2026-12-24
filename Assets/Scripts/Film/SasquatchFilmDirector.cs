using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Film
{
    /// <summary>
    /// The thank-you of a finish on Extreme: the Sasquatch and its snowboard buddy, riding down the mountain
    /// together for as long as anybody watches. It is made when it is asked for (Open), plays while the
    /// game's state is Film, and is gone when that ends, with everything it borrowed put back in one place
    /// (Restore), however it ended.
    ///
    /// They ride reels: stretches of the real mountain that are open snow (SasquatchFilmScout), a minute or
    /// so each, joined by a white card behind which the world is put somewhere else. The player's own rider
    /// goes along unseen at the Sasquatch's feet, because the mountain is made round that. The time of day is
    /// the film's own and runs on (SasquatchFilmClock). Nothing here touches the run that was finished.
    /// </summary>
    [DefaultExecutionOrder(12)]     // after what makes the snow, and before the camera (FirstPersonCamera, 20) is put where this says
    [DisallowMultipleComponent]
    public sealed class SasquatchFilmDirector : MonoBehaviour
    {
        // A hidden tab, a hitch: they ride on from where they were
        private const float LongestStep = 1f / 15f;

        // The board of each, half as long as it rests on the snow, and how much wider the big one's line is
        private const float SasquatchHalf = 1.1f, FriendHalf = 0.7f, SasquatchWide = 1.9f;

        // Rows of the mountain looked at in a frame: while they ride, and behind the card
        private const int RowsRiding = 7, RowsHidden = 160;

        private const int FramesToSettle = 14;              // the last of a chunk's dressing goes up in the frames after it
        private const double KeptClear = 40;                // metres they stop short of something in the way
        private const double WorthIt = 240;                 // a reel shorter than this is not begun
        private const int MostTries = 8, FewestSpots = 3;
        private const double LongestSettle = 6, LongestSearch = 12;     // seconds behind the card
        private const double LastMetres = 9;
        private const float WarmUp = 0.6f;                  // seconds they have been riding when the card lifts

        // Hands meet this far from the friend's middle and this high, if their feet are about level
        private const float ClapFromFriend = 0.36f, ClapHeight = 1.84f, ClapAhead = 0.2f, ClapLevel = 0.9f, ClapReach = 2.6f;
        private const float Palm = 0.14f;                   // the big hand is this deep

        private const float SwitchAt = 0.7f;                // metres across to the other side before it changes its stance
        private const float MostTilt = 48f, FlipAbout = 1.05f;

        private const float BigBall = 1.7f;                 // the Sasquatch does not do small snowballs
        private const float BallArc = 0.7f;

        public static SasquatchFilmDirector Instance { get; private set; }

        private GameManager _game;
        private TerrainGenerator _terrain;
        private Transform _player;
        private CharacterController _controller;
        private bool _controllerWasOn;
        private FirstPersonCamera _camera;
        private readonly List<Renderer> _hidden = new List<Renderer>(), _found = new List<Renderer>();

        private SasquatchFilmSasquatch _sasquatch;
        private SasquatchFilmBuddy _buddy;
        private SasquatchFilmRiders _riders;
        private SasquatchFilmScout _scout;
        private SasquatchFilmCamera _hand;
        private SasquatchFilmBelt _belt;
        private SasquatchFilmSounds _sounds;
        private readonly SasquatchFilmCut _cut = new SasquatchFilmCut();
        private readonly SasquatchFilmClock _clock = new SasquatchFilmClock();
        private readonly SasquatchFilmView _view = new SasquatchFilmView();
        private readonly SasquatchFilmFlight[] _flights = { new SasquatchFilmFlight(), new SasquatchFilmFlight() };
        private readonly SasquatchFilmTrail[] _trails = { new SasquatchFilmTrail(SasquatchWide), new SasquatchFilmTrail(1f) };

        private readonly Vector3[] _feet = new Vector3[2], _velocity = new Vector3[2];
        private readonly Quaternion[] _slope = { Quaternion.identity, Quaternion.identity };
        private readonly float[] _pitch = new float[2], _roll = new float[2], _heading = new float[2];
        private readonly SasquatchFilmFall[] _fell = new SasquatchFilmFall[2];

        private Transform _ball;
        private Vector3 _ballFrom;
        private bool _friendSwings;
        private float _clapShare;

        private SasquatchFilmReel _reel;
        private int _tries, _settled;
        private double _setUpAt, _searchFrom;
        private bool _playing, _restored;
        private bool _reelSet, _fresh;                      // they are on a reel; and it has not begun yet
        private bool _started;                              // a frame of it has been ridden
        private bool _switch;                               // the friend rides right foot forward

        /// <summary>0..1: how much of the picture the white card hides.</summary>
        public float Card => (float)_cut.Alpha;

        public bool FirstPerson => _hand.FirstPerson;

        /// <summary>Reels begun so far.</summary>
        public int Reels { get; private set; }

        /// <summary>The Sasquatch's feet, in the world.</summary>
        public Vector3 Feet => _feet[SasquatchFilmRiders.Sasquatch];

        /// <summary>The snow under the riders is there and the card is off.</summary>
        public bool IsRolling => _playing && _reelSet && !_cut.IsHeld;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        /// <summary>
        /// Show it. False, with nothing left behind, when something is missing or goes wrong, or the game is
        /// not at a place it can be shown from: whoever asked goes on without it.
        /// </summary>
        public static bool Play(GameManager game)
        {
            if (game == null || !Make()) return false;
            if (game.StartFilm()) return true;
            if (Instance != null) Instance.End();
            return false;
        }

        // Everything it takes, before the state is changed for it; it begins when that becomes Film
        private static bool Make()
        {
            if (Instance != null) return true;
            GameObject made = null;
            try
            {
                made = new GameObject("Film");
                var director = made.AddComponent<SasquatchFilmDirector>();
                if (director.Build()) return true;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[SasquatchFilmDirector] Could not be made: " + ex.Message);
            }
            if (made != null) Destroy(made);
            Instance = null;
            return false;
        }

        private bool Build()
        {
            _game = GameManager.Instance;
            _terrain = FindObjectOfType<TerrainGenerator>();
            var player = FindObjectOfType<PlayerController>();
            Material template = RiderAnimator.OutfitTemplate;
            if (_game == null || _terrain == null || player == null || template == null) return false;

            _player = player.transform;
            _controller = player.GetComponent<CharacterController>();
            _camera = player.GetComponentInChildren<FirstPersonCamera>();
            if (_camera == null) return false;

            int seed = _terrain.Seed;
            _riders = new SasquatchFilmRiders(seed);
            _scout = new SasquatchFilmScout(seed, new SasquatchFilmGround(seed, _terrain.Features));
            _hand = new SasquatchFilmCamera(seed);
            _belt = new SasquatchFilmBelt(_terrain, _player);
            _sasquatch = new SasquatchFilmSasquatch(transform, template);
            _buddy = new SasquatchFilmBuddy(transform, template);
            _sounds = new SasquatchFilmSounds(_sasquatch.Root, transform);
            _ball = ArtMeshFactory.AttachModel("Throwing/Snowball", ProjectileArt.Snowball, transform, template);
            _ball.gameObject.SetActive(false);

            Instance = this;
            _game.OnStateChanged += HandleState;
            CourseOrigin.Shifted += HandleShifted;
            return true;
        }

        private void HandleState(GameState state)
        {
            if (state == GameState.Film) Begin();
            else if (_playing) End();
        }

        private void Begin()
        {
            if (_playing) return;
            _playing = true;
            _restored = false;
            _cut.Hold();
            _controllerWasOn = _controller != null && _controller.enabled;
            HideThePlayer();
            if (EnvironmentController.Instance != null) EnvironmentController.Instance.DayKm = (float)_clock.Km;
        }

        private void End()
        {
            Restore();
            Destroy(gameObject);
        }

        /// <summary>
        /// The one place where everything it borrowed goes back: the camera, the rider, the hour, the lines in
        /// the snow and what makes a noise. Safe to call twice, and on something half made.
        /// </summary>
        private void Restore()
        {
            if (_restored) return;
            _restored = true;
            bool played = _playing;
            _playing = false;
            if (Instance == this) Instance = null;
            if (_game != null) _game.OnStateChanged -= HandleState;
            CourseOrigin.Shifted -= HandleShifted;

            for (int i = 0; i < _trails.Length; i++) _trails[i].Close();
            _sounds?.Destroy();
            _buddy?.Destroy();
            _sasquatch?.Destroy();
            if (!played) return;

            if (EnvironmentController.Instance != null) EnvironmentController.Instance.DayKm = null;
            if (_camera != null) _camera.ClearStage();
            for (int i = 0; i < _hidden.Count; i++) if (_hidden[i] != null) _hidden[i].forceRenderingOff = false;
            _hidden.Clear();
            if (_controller != null) _controller.enabled = _controllerWasOn;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopVoice();
                AudioManager.Instance.SilenceLoops();
            }
            if (SnowDust.Instance != null) SnowDust.Instance.ClearAll();
        }

        private void OnDisable() => Restore();

        private void HandleShifted(Vector3 delta)
        {
            for (int i = 0; i < 2; i++)
            {
                _feet[i] += delta;
                _flights[i].Shift(delta.y);
                _trails[i].Shift(delta);
            }
            _ballFrom += delta;
            _view.Shift(delta);
        }

        #region What the watcher does

        /// <summary>Turn the camera: + right and + up, in degrees.</summary>
        public void Turn(float right, float up) => _hand.Turn(right, up);

        /// <summary>Nearer (+) or farther (-), in notches of a wheel.</summary>
        public void Zoom(float notches) => _hand.Zoom(notches);

        public void SwapView() => _hand.SwapView();

        /// <summary>The beds of the ride: asked for each frame by whoever keeps the loops (GameAudioDirector).</summary>
        public void DriveLoops(AudioManager audio)
        {
            if (!IsRolling) return;
            Vector3 feet = _feet[SasquatchFilmRiders.Sasquatch];
            bool ice = SnowTrackSystem.Instance != null && SnowTrackSystem.Instance.IsIceAt(feet.x, feet.z);
            SasquatchFilmSounds.Loops(audio, _riders.Rider(SasquatchFilmRiders.Sasquatch), _flights[SasquatchFilmRiders.Sasquatch].Grounded, ice,
                Vector3.Distance(_view.Position, feet));
        }

        /// <summary>The part of the day it is in the film, for its music.</summary>
        public TimeOfDay Phase => _clock.Phase;

        #endregion

        private void LateUpdate()
        {
            if (!_playing) return;
            float dt = Mathf.Min(Time.deltaTime, LongestStep);
            _clock.Step(dt);
            if (EnvironmentController.Instance != null) EnvironmentController.Instance.DayKm = (float)_clock.Km;

            _cut.Step(dt);
            _hand.Step(dt);
            if (_cut.IsHeld) BehindTheCard();
            if (_reelSet && !_fresh)
            {
                if (!_cut.IsHeld) LookAhead();
                Ride(dt);
            }
        }

        #region Reels

        // The picture is white: find another place, have it made, look it over, and put them on it
        private void BehindTheCard()
        {
            if (!_reelSet)
            {
                _scout.Step(RowsHidden, _clock.DarkIn(2));
                if (_scout.IsReady) SetUp(_scout.Take());

                // Nowhere on this whole mountain: nobody is kept in front of an empty page
                else if (_cut.HeldFor - _searchFrom > LongestSearch) _game.EndFilm();
                return;
            }

            // Riding into the card, they are still on the last one
            if (!_fresh)
            {
                _reelSet = false;
                _searchFrom = _cut.HeldFor;
                _tries = 0;
                return;
            }

            _settled = _terrain.IsSettled ? _settled + 1 : 0;
            if (_settled < FramesToSettle && _cut.HeldFor - _setUpAt < LongestSettle) return;

            Physics.SyncTransforms();
            double end = _reel.EndZ;
            if (_belt.Look(int.MaxValue, _reel.StartZ, out double at)) end = at - KeptClear;
            bool snow = _terrain.TryGetSurfaceHeight((float)_reel.LineX(_terrain.Seed, _reel.StartZ), CourseOrigin.WorldZ(_reel.StartZ), out _);
            if ((!snow || end - _reel.StartZ < WorthIt) && ++_tries < MostTries)
            {
                // The last few are kept whatever is found on them today: there has to be something to ride
                if (snow && _scout.Alive > FewestSpots) _scout.Drop(_reel.Spot);
                _reelSet = false;
                _searchFrom = _cut.HeldFor;
                return;
            }
            Roll(System.Math.Max(end, _reel.StartZ + LastMetres));
        }

        // Move the world, and the one it is made round, to the top of a reel
        private void SetUp(in SasquatchFilmReel reel)
        {
            _reel = reel;
            _reelSet = _fresh = true;
            _settled = 0;
            _setUpAt = _cut.HeldFor;
            for (int i = 0; i < 2; i++) _trails[i].Cut();
            _sounds.Cut();
            _ball.gameObject.SetActive(false);
            _sasquatch.SetVisible(false);
            _buddy.SetVisible(false);
            if (SnowDust.Instance != null) SnowDust.Instance.ClearAll();

            CourseOriginShifter.MoveOriginFor(reel.StartZ);
            float x = (float)reel.LineX(_terrain.Seed, reel.StartZ), z = CourseOrigin.WorldZ(reel.StartZ);
            _player.SetPositionAndRotation(new Vector3(x, _terrain.GroundHeightAt(x, z), z), Quaternion.identity);
            _belt.Begin(reel);
            _view.Cut();

            // Changed clothes or a new hat since: whatever is on the rider now is not to be seen
            HideThePlayer();
        }

        private void Roll(double end)
        {
            _tries = 0;
            Reels++;
            _riders.Place(_reel.StartZ, end);
            bool right = _riders.Rider(SasquatchFilmRiders.Friend).U > _riders.Rider(SasquatchFilmRiders.Sasquatch).U;
            _switch = right;
            _sasquatch.Reset();
            _buddy.Reset(right);
            for (int i = 0; i < 2; i++)
            {
                _flights[i].Reset();
                _fell[i] = SasquatchFilmFall.None;
            }
            _started = false;
            _clapShare = 0f;
            _friendSwings = false;
            _sasquatch.SetVisible(true);
            _buddy.SetVisible(true);
            _hand.NewReel();

            // They were riding long before anybody looked
            for (float t = 0f; t < WarmUp; t += LongestStep) Ride(LongestStep);
            _fresh = false;
            _view.Cut();
            if (EnvironmentController.Instance != null) EnvironmentController.Instance.SnapSky();
            _cut.Open();
        }

        private void LookAhead()
        {
            _scout.Step(RowsRiding, _clock.DarkIn(_riders.Remaining / SasquatchFilmRiders.CruiseSpeed));

            double front = System.Math.Max(_riders.Rider(SasquatchFilmRiders.Sasquatch).Z, _riders.Rider(SasquatchFilmRiders.Friend).Z);
            if (_belt.Look(2, front, out double at)) _riders.EndAt(at - KeptClear);
            if (_riders.WantsCut || _riders.Remaining < LastMetres) _cut.Close();
        }

#endregion

        #region The ride

        // One frame of the two of them, and of everything that comes of it
        private void Ride(float dt)
        {
            _riders.Step(dt);
            for (int who = 0; who < 2; who++) Put(who, dt);
            _started = true;

            SasquatchFilmRider big = _riders.Rider(SasquatchFilmRiders.Sasquatch), friend = _riders.Rider(SasquatchFilmRiders.Friend);
            float aside = _feet[SasquatchFilmRiders.Friend].x - _feet[SasquatchFilmRiders.Sasquatch].x;
            if (aside > SwitchAt) _switch = true;
            else if (aside < -SwitchAt) _switch = false;

            Vector3 clap = Clap(big, friend, dt);
            float held = (float)(big.Act == SasquatchFilmAct.Throw ? big.ActTime : friend.Act == SasquatchFilmAct.Throw ? friend.ActTime : -1.0);
            Dress(big, friend, clap, held, dt);
            Snowball(held);

            if (_fresh) return;
            Vector3 feet = _feet[SasquatchFilmRiders.Sasquatch];
            _player.SetPositionAndRotation(feet, Quaternion.identity);
            _sounds.Step(SasquatchFilmRiders.Sasquatch, big);
            _sounds.Step(SasquatchFilmRiders.Friend, friend);
            Look(big, dt);
        }

        // Where one of them is: down the line, on the snow or over it, and turned as the snow lies
        private void Put(int who, float dt)
        {
            SasquatchFilmRider rider = _riders.Rider(who);
            bool big = who == SasquatchFilmRiders.Sasquatch;
            int seed = _terrain.Seed;
            float line = Mathf.Atan2((float)(_reel.LineX(seed, rider.Z + 3) - _reel.LineX(seed, rider.Z - 3)), 6f) * Mathf.Rad2Deg;
            float yaw = line + (float)rider.Heading;
            Vector3 way = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, side = new Vector3(way.z, 0f, -way.x);
            var at = new Vector3((float)(_reel.LineX(seed, rider.Z) + rider.U), 0f, CourseOrigin.WorldZ(rider.Z));

            float half = big ? SasquatchHalf : FriendHalf;
            float last = _feet[who].y;
            float floor = Snow(at, last), nose = Snow(at + way * half, floor), tail = Snow(at - way * half, floor);
            float left = Snow(at - side * 0.6f, floor), right = Snow(at + side * 0.6f, floor);

            SasquatchFilmFlight flight = _flights[who];
            flight.Step(Mathf.Max(floor, 0.5f * (nose + tail)), _riders.TakePush(who), dt);
            at.y = (float)flight.Height;
            Vector3 before = _feet[who];
            _feet[who] = at;
            if (_started && dt > 0f) _velocity[who] = (at - before) / dt;

            // In the air it still turns to the snow under it, to come down flat
            float pitch = Mathf.Clamp(-Mathf.Atan2(nose - tail, 2f * half) * Mathf.Rad2Deg, -MostTilt, MostTilt);
            float roll = Mathf.Clamp(Mathf.Atan2(right - left, 1.2f) * Mathf.Rad2Deg, -MostTilt, MostTilt);
            float rate = flight.Grounded ? 14f : 4f;
            _pitch[who] = _started ? ProceduralAnimation.Damp(_pitch[who], pitch, rate, dt) : pitch;
            _roll[who] = _started ? ProceduralAnimation.Damp(_roll[who], roll, rate, dt) : roll;
            _heading[who] = yaw;
            _slope[who] = Quaternion.Euler(_pitch[who], yaw, _roll[who]);

            if (_fresh) return;
            if (flight.TookOff && _riders.Beat != SasquatchFilmBeat.Cruise)
            {
                _sounds.Jump(at, big);
                if (!big) _buddy.Jump();
            }
            if (flight.Landed)
            {
                float air = (float)flight.AirTime;
                if (big) _sasquatch.Land(air);
                else _buddy.Land(air);
                _sounds.Land(at, big, air);
                _trails[who].Land(at, _velocity[who], air);
            }
            if (rider.Fall == SasquatchFilmFall.Tumble && _fell[who] != SasquatchFilmFall.Tumble) _sounds.Fall(at, big);
            _fell[who] = rider.Fall;
            _trails[who].Step(at, way, _velocity[who], rider, flight.Grounded, _camera.ViewCamera, dt);
        }

        // The snow at a place, or what it was a step away where there is none (a hole in what is loaded ends the reel)
        private float Snow(Vector3 at, float otherwise)
        {
            if (_terrain.TryGetSurfaceHeight(at.x, at.z, out float height)) return height;
            if (!_fresh) _cut.Close();
            return otherwise;
        }

        // Where the two hands meet, when they are to: only with both on the snow, about level and near enough
        private Vector3 Clap(in SasquatchFilmRider big, in SasquatchFilmRider friend, float dt)
        {
            Vector3 mine = _feet[SasquatchFilmRiders.Sasquatch], other = _feet[SasquatchFilmRiders.Friend];
            Vector3 across = mine - other;
            float apart = new Vector2(across.x, across.z).magnitude;
            bool can = Mathf.Abs(across.y) < ClapLevel && apart < ClapReach && apart > 0.5f
                && _flights[SasquatchFilmRiders.Sasquatch].Grounded && _flights[SasquatchFilmRiders.Friend].Grounded;
            float wanted = can ? Mathf.Min((float)big.Reach, (float)friend.Reach) : 0f;
            _clapShare = Mathf.MoveTowards(_clapShare, wanted, 6f * dt);

            across.y = 0f;
            Vector3 at = other + across.normalized * ClapFromFriend + Vector3.up * (ClapHeight + 0.5f * (mine.y - other.y)) + Vector3.forward * ClapAhead;
            if (_riders.Clapped && _clapShare > 0.8f && !_fresh)
            {
                _sounds.Clap(at);
                if (SnowDust.Instance != null) SnowDust.Instance.Puff(at, _velocity[SasquatchFilmRiders.Friend], 5, 0.5f, 2f);
            }
            return at;
        }

        private void Dress(in SasquatchFilmRider big, in SasquatchFilmRider friend, Vector3 clap, float held, float dt)
        {
            Vector3 mine = _feet[SasquatchFilmRiders.Sasquatch], other = _feet[SasquatchFilmRiders.Friend];
            Vector3 myFace = mine + Vector3.up * 2.1f, otherFace = other + Vector3.up * 1.6f;

            Quaternion slope = _slope[SasquatchFilmRiders.Sasquatch], back = Quaternion.Inverse(slope);
            var input = new SasquatchBoardInput
            {
                Grounded = _flights[SasquatchFilmRiders.Sasquatch].Grounded,
                SpeedMs = (float)big.Speed,
                Lean = (float)big.Lean,
                Crouch = (float)big.Crouch,
                Tucking = big.Tucking,
                Braking = big.Braking,
                Grab = (SasquatchBoardGrab)big.Grab,
                Act = (SasquatchBoardAct)big.Act,
                ActTime = (float)big.ActTime,
                Look = back * Way(big.Look, myFace, otherFace),
                Reach = back * (clap + Vector3.ProjectOnPlane(mine - other, Vector3.up).normalized * Palm - mine),
                ReachWeight = _clapShare,
                ReachRight = true,      // the shoulder on that side
                Wobble = (float)big.Wobble,
                Fall = (SasquatchBoardFall)big.Fall,
                FallProgress = (float)big.FallProgress,
                BehindEyes = (float)_hand.Glide
            };
            _sasquatch.Step(mine + slope * Flipped((float)big.Flip, out Quaternion flip), slope * flip * Quaternion.Euler(0f, (float)big.Spin, 0f), input, dt);

            // The arm swings so that the ball is out of it just as the throw says
            if (friend.Act != SasquatchFilmAct.Throw) _friendSwings = false;
            else if (!_friendSwings && friend.ActTime >= SasquatchFilmRiders.ReleaseSeconds - SasquatchFilmBuddy.ThrowDelay)
            {
                _friendSwings = true;
                _buddy.Throw();
            }
            var frame = new SasquatchFilmBuddyFrame
            {
                Feet = other,
                Turn = _slope[SasquatchFilmRiders.Friend] * Quaternion.Euler(0f, (float)friend.Spin, 0f),
                Rider = friend,
                Grounded = _flights[SasquatchFilmRiders.Friend].Grounded,
                Switch = _switch,
                Look = Way(friend.Look, otherFace, myFace),
                Reach = clap,
                ReachWeight = _clapShare,
                Aiming = friend.Act == SasquatchFilmAct.Throw && held < SasquatchFilmRiders.ReleaseSeconds
            };
            _buddy.Step(frame, dt);
        }

        // Head over heels about its middle and not its feet: the place its feet are then, and the turn
        private static Vector3 Flipped(float degrees, out Quaternion turn)
        {
            turn = Quaternion.Euler(-degrees, 0f, 0f);
            Vector3 middle = Vector3.up * FlipAbout;
            return middle - turn * middle;
        }

        private Vector3 Way(SasquatchFilmLook look, Vector3 from, Vector3 friend)
        {
            switch (look)
            {
                case SasquatchFilmLook.Friend: return friend - from;
                case SasquatchFilmLook.Camera: return _hand.FirstPerson ? Vector3.zero : _view.Position - from;
                case SasquatchFilmLook.Sky: return new Vector3(0.15f, 0.8f, 1f);
                default: return Vector3.zero;
            }
        }

        // The one ball there is: in the big hand (the rider has one of its own for the small one), then on its way
        private void Snowball(float held)
        {
            bool big = _riders.Whose == SasquatchFilmRiders.Sasquatch;
            Vector3 hand = big ? _sasquatch.ThrowingHand + _slope[SasquatchFilmRiders.Sasquatch] * new Vector3(0f, 0.12f, 0.1f) : _buddy.ThrowingHand;
            Vector3 target = big ? _buddy.Head : _sasquatch.Head;
            if (_riders.BallThrown)
            {
                _ballFrom = hand;
                if (!_fresh) _sounds.Throw(hand);
            }

            float flown = (float)_riders.Ball;
            bool inHand = big && held >= 0f && flown < 0f && held < SasquatchFilmRiders.ReleaseSeconds;
            bool shown = inHand || flown >= 0f;
            if (_ball.gameObject.activeSelf != shown) _ball.gameObject.SetActive(shown);
            if (shown)
            {
                // It keeps up with them: both ends of its way are on the move
                Vector3 at = hand;
                if (flown >= 0f)
                {
                    _ballFrom += _velocity[big ? SasquatchFilmRiders.Sasquatch : SasquatchFilmRiders.Friend] * Mathf.Min(Time.deltaTime, LongestStep);
                    at = Vector3.Lerp(_ballFrom, target, flown) + Vector3.up * (BallArc * 4f * flown * (1f - flown));
                }
                _ball.position = at;
                float size = big ? BigBall : 1f;
                _ball.localScale = new Vector3(size, size, size);
            }

            if (!_riders.BallBurst || _fresh) return;
            _sounds.Burst(target);
            if (SnowDust.Instance != null) SnowDust.Instance.Puff(target, _velocity[1 - _riders.Whose], big ? 9 : 6, big ? 0.9f : 0.6f, 2.4f);
        }

        private void Look(in SasquatchFilmRider big, float dt)
        {
            Camera view = _camera.ViewCamera;
            int me = SasquatchFilmRiders.Sasquatch;
            _view.Step(_hand, _feet[me], _slope[me], _sasquatch.Eyes, _feet[SasquatchFilmRiders.Friend], _heading[me], (float)big.Lean,
                Way(big.Look, _feet[me] + Vector3.up * 2.1f, _feet[SasquatchFilmRiders.Friend] + Vector3.up * 1.6f), _terrain, _player, view != null ? view.aspect : 1.78f, dt);
            _sasquatch.SetBehindEyes(_hand.Glide > 0.7);
            _camera.SetStage(_view.Position, _view.Rotation, _view.FieldOfView);
        }

        // Everything the rider is drawn with, whatever it has put on since; it casts no shadow either
        private void HideThePlayer()
        {
            if (_controller != null) _controller.enabled = false;
            _player.GetComponentsInChildren(true, _found);
            for (int i = 0; i < _found.Count; i++)
            {
                Renderer part = _found[i];
                if (part.forceRenderingOff) continue;
                part.forceRenderingOff = true;
                _hidden.Add(part);
            }
            _found.Clear();
        }

        #endregion
    }
}
