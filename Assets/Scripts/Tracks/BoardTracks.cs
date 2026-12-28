using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The rider's board in the snow: a groove behind it while it rides the snow, a narrower,
    /// deeper carve with the snow thrown up on the outside of the turn when leaning hard (deeper
    /// and darker still, its berm thrown further out, in a deep carve), a wide skid when braking
    /// across, a thin scratch on the glacier's ice, the smear of a body sliding in a wipeout and a
    /// sitzmark where the slide came to rest (CrashHandler.OnSlideStopped). On the snow bike the marks are
    /// its own (TrackProfile.Bike), and a boot's little ski draws a second line inside a turn. The line breaks in the
    /// air, on boxes, rails and kickers and on a teleport, and starts afresh on landing. A carving
    /// or braking board also throws snow (CarveSpray), and any board on loose snow raises dust, as a
    /// landing, a sliding body and its coming to rest do (SnowDust, SnowDustRules). Added to the
    /// player by SnowTrackSystem.SetPlayer. Runs after the board's physics.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class BoardTracks : MonoBehaviour
    {
        /// <summary>Slower than this (m/s) lays nothing: a rider standing, or held still for a shot.</summary>
        private const float MinSpeed = 1.5f;

        /// <summary>Still sliding this fast in a wipeout, the body leaves a smear.</summary>
        private const float SlideSpeed = 2f;

        /// <summary>The line is laid from this far ahead of the feet, under the board's nose, so the unfinished end is always beneath the board.</summary>
        private const float NoseReach = 0.7f;

        private const float SitzmarkStrength = 0.9f;

        /// <summary>How far off the board's middle its dust leaves it: at an edge, at the ends of a board skidding across, round a body.</summary>
        private const float EdgeReach = 0.15f;
        private const float SkidReach = 0.5f;
        private const float BodyReach = 0.3f;

        /// <summary>A landing's ring of dust, and that of a body coming to rest: metres a puff opens to, m/s it spreads at.</summary>
        private const float RingSize = 1.3f;
        private const float RingSpread = 3f;

        /// <summary>Frames a landing waits for the physics to say what it was on.</summary>
        private const int LandingFrames = 3;

        /// <summary>Further than this (m) in one frame, the rider was put down somewhere else.</summary>
        private const float Teleport = 30f;

        /// <summary>Feet this near the top of the river's ice are on it, and not on something that stands there (m).</summary>
        private const float NearIce = 0.8f;

        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private CrashHandler _crash;
        private RailGrindController _rails;
        private JumpController _jump;
        private TrickController _tricks;

        private SnowboardPhysics _heardPhysics;
        private CrashHandler _heardCrash;
        private JumpController _heardJump;
        private TrickController _heardTricks;

        // The board trail, looked up as a run sets off
        private BoardTrail _trail;

        // A landing still to raise its dust: the air it ended, the frames it has left, a stomp or not
        private float _landedAir;
        private int _landing;
        private bool _stomped;

        // Where the rider was last frame
        private Vector3 _was;
        private bool _hasBeen;

        // The snow thrown up, made on the first frame of play; the camera it faces
        private CarveSpray _spray;
        private Camera _camera;

        private SnowTrackSystem _system;
        private int _stroke = -1;
        private int _footStroke = -1;       // the snow bike's second line, opened the first time it is needed
        private int _footSide;

        // A dogsled's two runners, over all, and what its brake tears up between them
        private const float SledWidth = 2f * (Sleighs.DogTeamRig.RunnerHalf + TrackProfile.RunnerGroove), SledStrength = 0.8f, ClawWidth = 0.16f;

        private void Awake()
        {
            FindParts();
            CourseOrigin.Shifted += HandleShifted;
        }

        private void OnEnable()
        {
            FindParts();
            Listen();
        }

        private void OnDisable()
        {
            StopListening();
            LiftAll();
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            StopListening();
            if (_system != null && _stroke >= 0) _system.CloseStroke(_stroke);
            if (_system != null && _footStroke >= 0) _system.CloseStroke(_footStroke);
            _stroke = _footStroke = -1;
            _spray?.Dispose();
            _spray = null;
        }

        private void FindParts()
        {
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            if (_input == null) _input = GetComponent<PlayerInput>();
            if (_crash == null) _crash = GetComponent<CrashHandler>();
            if (_rails == null) _rails = GetComponent<RailGrindController>();
            if (_jump == null) _jump = GetComponent<JumpController>();
            if (_tricks == null) _tricks = GetComponent<TrickController>();
        }

        private void Listen()
        {
            if (_heardPhysics == _physics && _heardCrash == _crash && _heardJump == _jump && _heardTricks == _tricks) return;

            StopListening();
            _heardPhysics = _physics;
            if (_heardPhysics != null)
            {
                _heardPhysics.OnMotionReset += HandleMotionReset;
                _heardPhysics.OnCrash += HandleCrash;
            }
            _heardCrash = _crash;
            if (_heardCrash != null) _heardCrash.OnSlideStopped += HandleSlideStopped;
            _heardJump = _jump;
            if (_heardJump != null) _heardJump.OnLand += HandleLand;
            _heardTricks = _tricks;
            if (_heardTricks != null) _heardTricks.OnLanded += HandleLanded;
        }

        private void StopListening()
        {
            if (_heardPhysics != null)
            {
                _heardPhysics.OnMotionReset -= HandleMotionReset;
                _heardPhysics.OnCrash -= HandleCrash;
            }
            _heardPhysics = null;
            if (_heardCrash != null) _heardCrash.OnSlideStopped -= HandleSlideStopped;
            _heardCrash = null;
            if (_heardJump != null) _heardJump.OnLand -= HandleLand;
            _heardJump = null;
            if (_heardTricks != null) _heardTricks.OnLanded -= HandleLanded;
            _heardTricks = null;
        }

        private void Update()
        {
            if (!TryGetStroke(out SnowTrackSystem system)) return;

            GameManager manager = GameManager.Instance;
            GameState state = manager != null ? manager.CurrentState : GameState.MainMenu;
            if (state == GameState.Paused) return;   // the line waits where it is, and the spray hangs in the air
            if (state != GameState.Playing)
            {
                LiftAll();
                _spray?.Clear();
                _landing = 0;
                _stomped = false;
                _hasBeen = false;
                return;
            }

            Vector3 travel = Travel();
            Vector3 mark = transform.position + travel * NoseReach;
            float heading = Mathf.Atan2(travel.x, travel.z);
            float speed = _physics.CurrentSpeed;
            bool contact = OnTheSnow() && speed >= MinSpeed;

            bool down = _crash != null && _crash.IsInRagdoll;
            bool braking = _input != null && _input.IsBraking;
            bool ice = system.IsIceAt(mark);

            bool bike = _physics.Ride.Kind == RideKind.SnowBike, sled = _physics.Ride.IsSled;
            TrackLook look;
            if (down)
            {
                // Caught an edge and still sliding: the body smears the snow; stopped, nothing more
                contact = contact && speed >= SlideSpeed;
                look = TrackProfile.BodySlide();
            }
            else if (sled)
            {
                look = new TrackLook(TrackKind.Runners, SledWidth, SledStrength, 0f, TrackProfile.BoardLife);
            }
            else
            {
                // Scratch where the snow under the mark is drawn as ice. The ice's edge is ragged,
                // cell by cell, while the physics' IceAmount fades evenly down the slope at its ends:
                // by that, the board would cut grooves into drawn ice and scratch drawn snow.
                // A deep carve cuts deeper and darker, its berm thrown further out (TrackLook.Deep)
                look = bike
                    ? TrackProfile.Bike(_physics.LeanAngle, braking, ice, _physics.CarveDepth)
                    : TrackProfile.Board(_physics.LeanAngle, braking, ice, _physics.CarveDepth);
            }

            system.Mark(_stroke, mark, heading, look, contact);
            if (sled) MarkClaw(system, travel, heading, contact && !down && braking);
            else if (bike || _footStroke >= 0) MarkFootSki(system, travel, heading, bike && contact && !down, braking, ice);
            StepSpray(travel, contact && !down, braking, ice);
            StepDust(travel, contact, down, braking);
        }

        // The claw of the dogsled's brake, between its runners, while the rider stands on it
        private void MarkClaw(SnowTrackSystem system, Vector3 travel, float heading, bool down)
        {
            if (_footStroke < 0 && (!down || (_footStroke = system.OpenStroke()) < 0)) return;
            _footSide = 0;
            system.Mark(_footStroke, transform.position - travel * 0.3f, heading,
                new TrackLook(TrackKind.Groove, ClawWidth, 1f, 0f, TrackProfile.BoardLife), down);
        }

        // The little ski under the boot the bike leans over, while it is down
        private void MarkFootSki(SnowTrackSystem system, Vector3 travel, float heading, bool contact, bool braking, bool ice)
        {
            int side = contact ? TrackProfile.FootSkiSide(_physics.LeanAngle, braking) : 0;
            if (_footStroke < 0)
            {
                if (side == 0) return;
                _footStroke = system.OpenStroke();
                if (_footStroke < 0) return;
            }
            // From one side to the other the line starts afresh
            if (side != 0 && _footSide != 0 && side != _footSide) system.Lift(_footStroke);
            if (side != 0) _footSide = side;

            Vector3 aside = new Vector3(travel.z, 0f, -travel.x) * (_footSide * TrackProfile.FootSkiOut);
            system.Mark(_footStroke, transform.position + aside, heading,
                TrackProfile.FootSki(_physics.LeanAngle, ice), side != 0);
        }

        private void LiftAll()
        {
            if (_system == null) return;
            if (_stroke >= 0) _system.Lift(_stroke);
            if (_footStroke >= 0) _system.Lift(_footStroke);
        }

        /// <summary>
        /// The dust: beside a board running over loose snow, to the outside of its turn when it carves,
        /// round a body sliding down, and a ring round a landing. None on ice, off the snow or in the air.
        /// </summary>
        private void StepDust(Vector3 travel, bool contact, bool down, bool braking)
        {
            SnowDust dust = SnowDust.Instance;
            if (dust == null) return;

            Vector3 feet = transform.position;
            if (!_hasBeen && _trail == null) _trail = GetComponent<BoardTrail>();
            if (_hasBeen && (feet - _was).sqrMagnitude > Teleport * Teleport) dust.ClearAll();
            _was = feet;
            _hasBeen = true;

            bool onTheSnow = contact || _landing > 0 && OnTheSnow();
            DustSurface surface = onTheSnow ? SnowDust.SurfaceAt(feet) : DustSurface.None;
            if (_landing > 0) Land(dust, feet, onTheSnow, surface, down);

            float kmh = _physics.CurrentSpeedKmh;
            if (!contact) surface = DustSurface.None;
            if (down)
            {
                dust.Plume(feet, travel, _physics.Velocity, SnowDustRules.SlideRate(_physics.CurrentSpeed, surface),
                    0f, BodyReach, SnowDustRules.SlideStrength);
                return;
            }

            float lean = _physics.LeanAngle, deep = _physics.CarveDepth;
            float rate = SnowDustRules.Rate(kmh, lean, deep, braking, surface);
            if (_trail != null && _trail.IsLaying) rate *= SnowDustRules.TrailShare;
            dust.Plume(feet, travel, _physics.Velocity, rate,
                braking ? 0f : SnowDustRules.Side(lean), braking ? SkidReach : EdgeReach,
                SnowDustRules.Strength(kmh, lean, deep, braking));
        }

        // A landing's ring, once the physics knows what the board is on; a rider who went down with it raises the fall's instead
        private void Land(SnowDust dust, Vector3 feet, bool onTheSnow, DustSurface surface, bool down)
        {
            if (onTheSnow && !down)
            {
                int count = SnowDustRules.LandingPuffs(_landedAir, surface, dust.IsLight);
                if (count > 0 && _stomped) count += SnowDustRules.StompPuffs;
                dust.Puff(feet, _physics.Velocity * SnowDustRules.Carry, count, RingSize, RingSpread);
                _landing = 0;
            }
            else
            {
                _landing--;
            }
            if (_landing <= 0) _stomped = false;
        }

        // The board touched down after airTime seconds: the dust waits for this frame's Update
        private void HandleLand(float airTime, bool clean)
        {
            _landedAir = airTime;
            _landing = LandingFrames;
        }

        private void HandleLanded(LandingResult result)
        {
            _stomped = result.Grade == LandingGrade.Stomp;
        }

        /// <summary>
        /// The snow thrown up: new bits only while the board carves or brakes on the snow (not down,
        /// not on ice: CarveSprayRules); the bits already flying fly on regardless.
        /// </summary>
        private void StepSpray(Vector3 travel, bool throwing, bool braking, bool ice)
        {
            if (_spray == null) _spray = new CarveSpray();
            if (_camera == null) _camera = Camera.main;

            float kmh = throwing ? _physics.CurrentSpeedKmh : 0f;
            _spray.Step(transform.position, travel, _physics.Velocity, kmh, _physics.LeanAngle, _physics.CarveDepth,
                braking, ice ? 1f : 0f, _camera, Time.deltaTime);
        }

        private bool TryGetStroke(out SnowTrackSystem system)
        {
            system = SnowTrackSystem.Instance;
            if (system == null || _physics == null) return false;

            if (system != _system)
            {
                _system = system;
                _stroke = _footStroke = -1;
                Listen();
            }

            if (_stroke < 0) _stroke = system.OpenStroke();
            return _stroke >= 0;
        }

        /// <summary>On the mountain's own snow, or on the ice river's ice: not in the air, not on a box, rail, kicker or the start box, not down a crevasse.</summary>
        private bool OnTheSnow()
        {
            if (!_physics.IsGrounded || !_physics.GroundIsTerrain && !OnTheRiversIce()) return false;
            if (_physics.CurrentGrindSurface != null || _physics.InCrevasse) return false;
            return _rails == null || !_rails.IsGrinding;
        }

        // On top of the ice: it is a deck, but takes a mark as the glacier's does, and its packed snow a groove
        private bool OnTheRiversIce()
        {
            if (!_physics.GroundIsSigned || RideLevels.RiderLevel != RiverLevel.Top) return false;
            Vector3 feet = transform.position;
            return RideLevels.OnIce(_system != null ? _system.Terrain : null, feet.x, feet.y, feet.z, NearIce);
        }

        /// <summary>The flat way the board is really going (on ice that trails the way it points).</summary>
        private Vector3 Travel()
        {
            Vector3 velocity = _physics.Velocity;
            var travel = new Vector3(velocity.x, 0f, velocity.z);
            if (travel.sqrMagnitude < 0.01f)
            {
                Vector3 forward = transform.forward;
                travel = new Vector3(forward.x, 0f, forward.z);
                if (travel.sqrMagnitude < 1e-6f) travel = Vector3.forward;
            }
            return travel.normalized;
        }

        // The world moved: the snow in the air goes with it. The line in the snow is SnowTrackSystem's to move.
        private void HandleShifted(Vector3 delta)
        {
            _spray?.Shift(delta);
            _was += delta;
        }

        // A teleport (run start, recovery, the capture's hold): break the line, keep what it laid
        private void HandleMotionReset()
        {
            LiftAll();
        }

        // A crash: the board's line ends here. The body slides on (its smear is drawn while it is
        // down and moving), and the sitzmark goes where the slide comes to rest (HandleSlideStopped).
        private void HandleCrash()
        {
            if (TryGetStroke(out _)) LiftAll();
        }

        // The wipeout's slide came to rest (CrashHandler.OnSlideStopped): a sitzmark where the body
        // lies, along the way it slid
        private void HandleSlideStopped(Vector3 at, Vector3 direction)
        {
            if (!TryGetStroke(out SnowTrackSystem system) || !OnTheSnow()) return;

            LiftAll();
            var flat = new Vector3(direction.x, 0f, direction.z);
            if (!(flat.sqrMagnitude > 1e-6f)) flat = transform.forward;
            float yaw = Mathf.Atan2(flat.x, flat.z);
            system.Stamp(at, yaw, TrackProfile.SitzmarkLength, TrackProfile.SitzmarkWidth,
                TrackKind.Slide, SitzmarkStrength, TrackProfile.SlideLife);

            if (SnowDust.Instance != null && SnowDustRules.SurfaceShare(SnowDust.SurfaceAt(at)) > 0f)
            {
                SnowDust.Instance.Puff(at, Vector3.zero, SnowDustRules.RestPuffs, RingSize, RingSpread * 0.6f);
            }
        }
    }
}
