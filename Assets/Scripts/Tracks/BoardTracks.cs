using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The rider's board in the snow: a groove behind it while it rides the snow, a narrower,
    /// deeper carve with the snow thrown up on the outside of the turn when leaning hard, a wide
    /// skid when braking across, a thin scratch on the glacier's ice, the smear of a body sliding
    /// after an edge catch and a sitzmark where a crash stopped it dead. The line breaks in the
    /// air, on boxes, rails and kickers and on a teleport, and starts afresh on landing.
    /// Added to the player by SnowTrackSystem.SetPlayer. Runs after the board's physics.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class BoardTracks : MonoBehaviour
    {
        /// <summary>Slower than this (m/s) lays nothing: a rider standing, or held still for a shot.</summary>
        private const float MinSpeed = 1.5f;

        /// <summary>Still sliding this fast after an edge catch, the body leaves a smear.</summary>
        private const float SlideSpeed = 2f;

        /// <summary>The line is laid from this far ahead of the feet, under the board's nose, so the unfinished end is always beneath the board.</summary>
        private const float NoseReach = 0.7f;

        private const float SitzmarkStrength = 0.9f;

        private SnowboardPhysics _physics;
        private PlayerInput _input;
        private CrashHandler _crash;
        private RailGrindController _rails;

        private SnowboardPhysics _heardPhysics;

        private SnowTrackSystem _system;
        private int _stroke = -1;

        private void Awake()
        {
            FindParts();
        }

        private void OnEnable()
        {
            FindParts();
            Listen();
        }

        private void OnDisable()
        {
            StopListening();
            if (_system != null && _stroke >= 0) _system.Lift(_stroke);
        }

        private void OnDestroy()
        {
            StopListening();
            if (_system != null && _stroke >= 0) _system.CloseStroke(_stroke);
            _stroke = -1;
        }

        private void FindParts()
        {
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
            if (_input == null) _input = GetComponent<PlayerInput>();
            if (_crash == null) _crash = GetComponent<CrashHandler>();
            if (_rails == null) _rails = GetComponent<RailGrindController>();
        }

        private void Listen()
        {
            if (_heardPhysics == _physics) return;

            StopListening();
            _heardPhysics = _physics;
            if (_heardPhysics == null) return;
            _heardPhysics.OnMotionReset += HandleMotionReset;
            _heardPhysics.OnCrash += HandleCrash;
        }

        private void StopListening()
        {
            if (_heardPhysics != null)
            {
                _heardPhysics.OnMotionReset -= HandleMotionReset;
                _heardPhysics.OnCrash -= HandleCrash;
            }
            _heardPhysics = null;
        }

        private void Update()
        {
            if (!TryGetStroke(out SnowTrackSystem system)) return;

            GameManager manager = GameManager.Instance;
            GameState state = manager != null ? manager.CurrentState : GameState.MainMenu;
            if (state == GameState.Paused) return;   // the line waits where it is
            if (state != GameState.Playing)
            {
                system.Lift(_stroke);
                return;
            }

            Vector3 travel = Travel();
            Vector3 mark = transform.position + travel * NoseReach;
            float heading = Mathf.Atan2(travel.x, travel.z);
            float speed = _physics.CurrentSpeed;
            bool contact = OnTheSnow() && speed >= MinSpeed;

            TrackLook look;
            if (_crash != null && _crash.IsInRagdoll)
            {
                // Caught an edge and still sliding: the body smears the snow; stopped, nothing more
                contact = contact && speed >= SlideSpeed;
                look = TrackProfile.BodySlide();
            }
            else
            {
                // Scratch where the snow under the mark is drawn as ice. The ice's edge is ragged,
                // cell by cell, while the physics' IceAmount is the same right across the slope:
                // by that, the board would cut grooves into drawn ice and scratch drawn snow.
                bool braking = _input != null && _input.IsBraking;
                look = TrackProfile.Board(_physics.LeanAngle, braking, system.IsIceAt(mark.x, mark.z));
            }

            system.Mark(_stroke, mark, heading, look, contact);
        }

        private bool TryGetStroke(out SnowTrackSystem system)
        {
            system = SnowTrackSystem.Instance;
            if (system == null || _physics == null) return false;

            if (system != _system)
            {
                _system = system;
                _stroke = -1;
                Listen();
            }

            if (_stroke < 0) _stroke = system.OpenStroke();
            return _stroke >= 0;
        }

        /// <summary>On the mountain's own snow: not in the air, not on a box, rail, kicker or the start box, not down a crevasse.</summary>
        private bool OnTheSnow()
        {
            if (!_physics.IsGrounded || !_physics.GroundIsTerrain) return false;
            if (_physics.CurrentGrindSurface != null || _physics.InCrevasse) return false;
            return _rails == null || !_rails.IsGrinding;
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

        // A teleport (run start, recovery, the capture's hold): break the line, keep what it laid
        private void HandleMotionReset()
        {
            if (_system != null && _stroke >= 0) _system.Lift(_stroke);
        }

        // Stopped dead by a tree, a rock or a boulder: a sitzmark where the rider went down. The
        // wipeout has begun by now (CrashHandler raises OnRagdollStart first, while the board
        // still has its speed); TriggerCrash has just stopped the board. An edge catch slides on
        // instead, and the line turns into the body's smear.
        private void HandleCrash()
        {
            if (!TryGetStroke(out SnowTrackSystem system) || !OnTheSnow()) return;

            system.Lift(_stroke);
            Vector3 forward = transform.forward;
            float yaw = Mathf.Atan2(forward.x, forward.z);
            system.Stamp(transform.position, yaw, TrackProfile.SitzmarkLength, TrackProfile.SitzmarkWidth,
                TrackKind.Slide, SitzmarkStrength, TrackProfile.SlideLife);
        }
    }
}
