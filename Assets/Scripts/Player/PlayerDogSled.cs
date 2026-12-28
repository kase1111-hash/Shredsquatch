using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The dogsled under the rider and the team that pulls it, for as long as the ride is one (RideKind.DogSled). SnowboardPhysics rides it
    /// and RiderAnimator stands the rider on it; this has the sled and the dogs where they belong. Six huskies, four on light graphics, and
    /// the sandy one leads. They run round the bend the sled is in, over lips and down again each in its turn, up kickers and through
    /// halls, and step round a tree the rider steers them at, holding back as they do. The sled's back swings out in a bend. After a fall
    /// the sled lies on its side and the dogs sit and look round; they come to no harm.
    /// The bodies are built a piece a frame, from Prepare on or the moment one is ridden, and stay for the next ride. Nothing is allocated
    /// a frame.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-5)]
    public sealed partial class PlayerDogSled : MonoBehaviour
    {
        /// <summary>The player's own; null without a rider.</summary>
        public static PlayerDogSled Local { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Local = null;

        private const int HighQuality = 2;          // shadows from this quality level on
        private const float Teleport = 9f;          // metres in a frame: no ride goes that fast

        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;

        private readonly DogTeamBodies _bodies = new DogTeamBodies();
        private DogTeam _team;
        private DogSledBody _sled;
        private bool _wanted, _shown;

        private Trail _trail;
        private SleighFrame _frame;                 // the sled as it is drawn, in the team's space
        private bool _fresh = true;                 // put it there, with nothing of where it was
        private Vector3 _was;
        private float _swing, _roll, _lean;

        /// <summary>Everything is built: it can be ridden, and shown, without holding up a frame.</summary>
        public bool Warm => _sled != null && _team.Look.Light == TerrainGenerator.LightTreeLine;

        /// <summary>It is being ridden and stands there to be seen.</summary>
        public bool IsShown => _shown;

        /// <summary>The team (for whoever runs beside it); null until Warm.</summary>
        public DogTeam Team => _team;

        /// <summary>What the dogs do while they stand, at a gate say, and how impatient they are to be off (0 to 1).</summary>
        public DogRest Rest { get; set; } = DogRest.Stand;
        public float Eager { get; set; } = 0.35f;

        /// <summary>The sled as drawn, seen from the rider's root.</summary>
        public SledPlace Under { get; private set; } = DogSledPoseSolver.Level;

        private bool Riding => _physics != null && _physics.Ride.IsSled;
        private static bool Playing => GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing;

        private void Awake()
        {
            Local = this;
            _physics = GetComponent<SnowboardPhysics>();
            _trail = new Trail(this);
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            // The rider brings it along with itself, after this
            _crash = GetComponent<CrashHandler>();
            _input = GetComponent<PlayerInput>();
            if (_physics == null) return;
            _physics.OnMotionReset += HandleMotionReset;
            _physics.OnRelocated += HandleRelocated;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_physics != null)
            {
                _physics.OnMotionReset -= HandleMotionReset;
                _physics.OnRelocated -= HandleRelocated;
            }
            TearDown();
            if (Local == this) Local = null;
        }

        /// <summary>Begin to build, a piece a frame, before it is ridden (a race that is being got ready). Costs nothing once it is Warm.</summary>
        public void Prepare() => _wanted = true;

        /// <summary>Somebody ran into the team, or a tree stood in its way: they hop and yelp, and run on.</summary>
        public void Startle()
        {
            if (!_shown) return;
            _team.Startle();
            Bark(1, 0.45f, 1.35f);
        }

        /// <summary>Off, or won: the dogs dance on the spot and bark, all of them.</summary>
        public void Cheer()
        {
            if (!_shown) return;
            _cheer = CheerSeconds;
            Bark(4, 0.6f, 1.05f);
        }

        /// <summary>Where the sled is in the world, and the way it faces (radians about up from +z). False while there is none to be seen.</summary>
        public bool TryGetSled(out Vector3 at, out float yaw)
        {
            at = default;
            yaw = 0f;
            if (!_shown) return false;
            at = _team.transform.position + SleighOutfit.ToUnity(_frame.At);
            yaw = _frame.Yaw;
            return true;
        }

        /// <summary>The same of a pair of its dogs, from the one behind to the leaders (Team.Rows of them).</summary>
        public bool TryGetPair(int row, out Vector3 at, out float yaw)
        {
            at = default;
            yaw = 0f;
            if (!_shown || row < 0 || row >= _team.Rows) return false;
            SleighFrame pair = _team.RowFrame(row);
            at = _team.transform.position + SleighOutfit.ToUnity(pair.At);
            yaw = pair.Yaw;
            return true;
        }

        private void LateUpdate()
        {
            bool riding = Riding;
            if (!riding && !_wanted) return;
            if (!Warm && !Build())
            {
                Show(false);
                return;
            }
            _wanted = false;
            if (!riding)
            {
                if (_shown) LetGo();
                return;
            }

            // Paused, everything waits where it is
            GameManager game = GameManager.Instance;
            if (game != null && game.CurrentState == GameState.Paused && _shown) return;
            Ride(Time.deltaTime, Playing);
        }

        // One piece a call, until everything is there
        private bool Build()
        {
            if (_team != null && _sled != null) TearDown();     // the graphics have changed
            if (_terrain == null) _terrain = FindAnyObjectByType<TerrainGenerator>();
            Material material = _terrain != null ? LightShowBodies.MaterialOf(_terrain.PlainMaterial) : null;
            if (material == null) return false;

            bool light = TerrainGenerator.LightTreeLine, shadows = QualitySettings.GetQualityLevel() >= HighQuality;
            var look = new DogTeamLook { Dogs = DogTeamRig.Dogs(light), Roll = 3, Colour = ShowPaint.Blue, Light = light, OwnLeader = true, Leader = DogCoat.Sandy };
            if (!_bodies.Warm(look)) return false;
            if (_team == null)
            {
                _team = DogTeam.Create(null, _bodies, look, material, shadows);
                _team.name = "Player's dog team";
                return false;
            }
            _sled = DogSledBody.Create(_team.transform, _bodies, look.Colour, light, material, shadows);
            _sled.Show(false);
            _fresh = true;
            return true;
        }

        private void TearDown()
        {
            _shown = false;
            if (_team != null) Destroy(_team.gameObject);
            _team = null;
            _sled = null;
            _bodies.Clear();
        }

        private void Show(bool shown)
        {
            if (_sled == null || _shown == shown) return;
            _shown = shown;
            _sled.Show(shown);
            if (!shown) _team.Hide();
        }

        // Off it: another ride, or the title screen
        private void LetGo()
        {
            Show(false);
            Under = DogSledPoseSolver.Level;
            _fresh = true;
            _barks = 0;
            _physics.SledPull = 0f;
            _physics.SledCap = float.PositiveInfinity;
        }

        private void Ride(float dt, bool playing)
        {
            WipeoutPhase phase = _crash != null ? _crash.Phase : WipeoutPhase.None;
            float progress = _crash != null ? _crash.PhaseProgress : 0f, speed = playing ? _physics.CurrentSpeed : 0f;
            bool down = phase != WipeoutPhase.None;
            if (down) speed = Mathf.Max(0f, _crash.SlideSpeed);

            // Down a crevasse the rider falls alone. The team stays at its edge
            if (_physics.InCrevasse && !_fresh)
            {
                _trail.Hold(dt);
                Dogs(dt, 0f, true, playing);
                Stand(0f, 0f, dt);
                Bark(dt, playing, 0f);
                return;
            }

            Vector3 root = transform.position;
            if ((root - _was).sqrMagnitude > Teleport * Teleport) _fresh = true;
            _was = root;

            // It comes to lie beside a rider who has fallen, on the side they did not roll to
            float away = DogSledTip.Away(phase, progress), over = DogSledTip.Over(phase, progress);
            float side = down && _crash.Tumble.Side > 0 ? -1f : 1f, yaw = transform.eulerAngles.y * Mathf.Deg2Rad;
            var ahead = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            Vector3 at = root + ahead * (-DogTeamRig.BoardZ + DogSledTip.Before * away) + new Vector3(ahead.z, 0f, -ahead.x) * (side * DogSledTip.Aside * away);

            if (_fresh)
            {
                _team.Begin();
                _swing = _roll = _lean = 0f;
                _nextBark = IdleBark();
            }
            Watch(dt, speed, playing && !down && !_fresh);
            _trail.Follow(dt, at, yaw, speed, down, _fresh);
            _fresh = false;

            Dogs(dt, speed, down, playing);

            float lean = down ? 0f : _physics.LeanAngle, ease = 1f - Mathf.Exp(-5f * dt);
            _lean = Mathf.Lerp(_lean, lean, ease);
            _swing = Mathf.Lerp(_swing, down ? 0f : DogSledRules.Swing(lean, 1f - 0.7f * Mathf.Clamp01(_physics.IceAmount)), ease);
            Stand(over, side, dt);
            Bark(dt, playing, speed);

            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (tracks != null && playing && !down && _physics.IsGrounded && _physics.GroundIsTerrain) _team.LeavePrints(tracks, TrackProfile.PrintLife);
        }

        // What the dogs are up to, and a step of it
        private void Dogs(float dt, float speed, bool down, bool playing)
        {
            _cheer = Mathf.Max(0f, _cheer - dt);
            bool standing = speed < 0.3f;
            _team.Rest = down && speed < 1.2f ? DogRest.Sit : Rest;
            _team.Eager = down ? 0f : _cheer > 0f ? 1f : standing ? Mathf.Clamp01(Eager) : 0f;
            _team.Watched = down ? transform.position + 0.6f * Vector3.up : (Vector3?)null;
            _team.Airborne = !down && _trail.Flying;
            Show(_team.Step(dt, speed, _trail));
        }

        // The sled as its rider makes it: its back out in a bend, on its inner runner; over on its side after a fall
        private void Stand(float over, float side, float dt)
        {
            if (!_shown) return;
            _frame = DogSledPath.Swung(_team.SledFrame, _swing, 0f);
            float inner = 0.16f * _lean;
            _frame = DogSledPath.Rolled(_frame, inner, inner < 0f ? -DogTeamRig.RunnerHalf : DogTeamRig.RunnerHalf);
            if (over > 0f) _frame = DogSledPath.Rolled(_frame, DogSledTip.OnItsSide * over * side, DogSledTip.Edge * side);
            _sled.Stand(_frame);

            Transform root = transform;
            Quaternion back = Quaternion.Inverse(root.rotation);
            Vector3 forward = SleighOutfit.ToUnity(_frame.Forward);
            bool riding = _input != null && Playing;
            float grade = -forward.y / Mathf.Max(0.2f, new Vector2(forward.x, forward.z).magnitude);
            Under = new SledPlace
            {
                Position = back * (_team.transform.position + SleighOutfit.ToUnity(_frame.At) - root.position),
                Rotation = back * Quaternion.LookRotation(forward, SleighOutfit.ToUnity(_frame.Up)),
                Kick = riding && _physics.IsGrounded ? DogSledRules.Kick(_physics.CurrentSpeedKmh, grade, _input.IsTucking, _input.IsBraking) : 0f
            };
        }

        private void HandleMotionReset() => _fresh = true;

        // Put down a little way off: the team is there too, but goes on as it was
        private void HandleRelocated()
        {
            _was = transform.position;
            _trail.Jump();
        }

        private void HandleShifted(Vector3 delta)
        {
            _was += delta;
            _trail.Shift(delta);
            if (_team != null) _team.Shift(delta);
        }

        #region Barks

        private const float CheerSeconds = 1.8f;

        private float _cheer, _nextBark, _barkVolume, _barkPitch, _untilBark;
        private int _barks;

        private void Bark(int times, float volume, float pitch)
        {
            _barks = Mathf.Max(_barks, times);
            _barkVolume = volume;
            _barkPitch = pitch;
            _untilBark = 0f;
        }

        // The barks that are due, and one of its own now and then: higher and quieter as they run
        private void Bark(float dt, bool playing, float speed)
        {
            if (!playing || AudioManager.Instance == null) return;
            _nextBark -= dt;
            if (_barks == 0 && _nextBark <= 0f) Bark(speed > 3f ? 1 : 2, speed > 3f ? 0.22f : 0.32f, speed > 3f ? 1.45f : 1.2f);
            if (_barks == 0) return;
            _untilBark -= dt;
            if (_untilBark > 0f) return;
            _barks--;
            _untilBark = Random.Range(0.16f, 0.34f);
            _nextBark = IdleBark();
            AudioManager.Instance.PlayPitched(SoundId.DogBark, _barkPitch * Random.Range(0.88f, 1.14f), _barkVolume);
        }

        private static float IdleBark() => Random.Range(13f, 26f);

        #endregion
    }
}
