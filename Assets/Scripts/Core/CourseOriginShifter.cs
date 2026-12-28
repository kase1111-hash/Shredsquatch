using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Keeps the rider near Unity's origin, however far down the course the run goes: each time the
    /// rider is some four kilometres out, the whole world moves back by that much between two frames
    /// (CourseOrigin.Shift) and everything that remembers a world position moves with it. It waits
    /// for a quiet moment, riding on the snow, and only a rider who never gives it one is moved
    /// mid-trick. SceneInitializer makes the only one; GameManager puts the world back when a run
    /// starts and at the title.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    [DisallowMultipleComponent]
    public sealed class CourseOriginShifter : MonoBehaviour
    {
        /// <summary>The scene's flat box under the first metres, there until the terrain is: only wanted at the start.</summary>
        private const string StartingGroundName = "StartingGround";

        // How far over the snow a rider put down by MoveCourseTo starts, metres
        private const float DropIn = 0.5f;

        public static CourseOriginShifter Instance { get; private set; }

        private Transform _rider;
        private PlayerController _controller;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private RailGrindController _grind;
        private JumpController _jump;
        private TerrainGenerator _terrain;
        private Collider _startingGround;
        private bool _startingGroundOff;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            GameObject ground = GameObject.Find(StartingGroundName);
            if (ground != null) _startingGround = ground.GetComponent<Collider>();

            CourseOrigin.Shifted += HandleShifted;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            CourseOrigin.Shifted -= HandleShifted;

            // The next scene starts at the start
            CourseOrigin.Reset();
        }

        public void SetPlayer(GameObject rider)
        {
            _rider = rider != null ? rider.transform : null;
            _controller = rider != null ? rider.GetComponent<PlayerController>() : null;
            _physics = rider != null ? rider.GetComponent<SnowboardPhysics>() : null;
            _crash = rider != null ? rider.GetComponent<CrashHandler>() : null;
            _grind = rider != null ? rider.GetComponent<RailGrindController>() : null;
            _jump = rider != null ? rider.GetComponent<JumpController>() : null;
        }

        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        // Before anything else in the frame moves, so nothing sees half of a move
        private void Update()
        {
            if (_rider == null) return;
            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.Playing) return;

            float z = _rider.position.z;
            if (z < CourseOriginMath.ShiftAt || !CourseOriginMath.ShouldShift(z, IsQuiet())) return;

            MoveOriginFor(CourseOrigin.CourseZ(z));
        }

        // Riding on the snow, with nothing that another collider or a line holds the rider to
        private bool IsQuiet()
        {
            if (_physics != null && (!_physics.IsGrounded || _physics.MovementLocked || _physics.InCrevasse)) return false;
            if (_grind != null && (_grind.IsGrinding || _grind.IsHopHeld)) return false;
            if (_crash != null && (_crash.IsInRagdoll || _crash.IsRecovering)) return false;
            return _jump == null || !_jump.IsInRampZone;
        }

        // The origin a rider at courseZ should have (the closing film puts its two there as well); the physics is
        // told of the move at once
        internal static void MoveOriginFor(double courseZ)
        {
            double z = CourseOriginMath.OffsetZFor(courseZ);
            double y = CourseOriginMath.OffsetYFor(z);
            CourseOrigin.Shift(z - CourseOrigin.OffsetZ, y - CourseOrigin.OffsetY);
            Physics.SyncTransforms();
        }

        private void HandleShifted(Vector3 delta)
        {
            // The box does not belong to the snow the rider is on now; back at the start it does again
            bool off = CourseOrigin.OffsetZ != 0.0;
            if (_startingGround == null || off == _startingGroundOff) return;
            _startingGroundOff = off;
            _startingGround.enabled = !off;
        }

        /// <summary>
        /// For tests and staged pictures: ride on from courseZ metres down the course, wherever the
        /// rider is now. Call it after GameManager.StartRun. The origin moves to suit, the snow there
        /// is built at once and the rider stands on it at the same x, or on the nearest open snow,
        /// facing down the slope with no speed. Where the run started is not touched, so its distance
        /// is then courseZ less the start's, and whatever pays by distance pays for all of it at once.
        /// Does nothing without a rider.
        /// </summary>
        public void MoveCourseTo(double courseZ)
        {
            if (_rider != null) MoveCourseTo(courseZ, _rider.position.x);
        }

        /// <summary>
        /// The same at another x across the slope: where a run that was cut off is ridden on from
        /// (GameManager.ContinueRun). True when the rider was put on open snow; without any near it they stand
        /// at the place itself. exactly: there and nowhere beside it, for a place that is kept free (a race's gate).
        /// </summary>
        public bool MoveCourseTo(double courseZ, float x, bool exactly = false)
        {
            if (_rider == null || double.IsNaN(courseZ) || double.IsInfinity(courseZ) || float.IsNaN(x) || float.IsInfinity(x)) return false;

            MoveOriginFor(courseZ);

            Vector3 at = _rider.position;
            at.x = x;
            at.z = CourseOrigin.WorldZ(courseZ);
            if (_terrain != null) at.y = _terrain.GroundHeightAt(at.x, at.z) + DropIn;
            PutRider(at);
            if (_terrain == null) return false;

            // The colliders of chunks built just now are not in the physics scene until it is told
            _terrain.GenerateInitialChunks();
            Physics.SyncTransforms();
            at.y = _terrain.GroundHeightAt(at.x, at.z) + DropIn;
            Vector3 feet = at;
            RideLevels.Follow(at);      // where they were a moment ago says nothing of the river's levels here
            bool open = !exactly && _controller != null && _controller.TryFindOpenSnow(at, out feet);
            PutRider(open ? feet : at);
            return open;
        }

        private void PutRider(Vector3 at)
        {
            if (_controller != null) _controller.StartFrom(at, Quaternion.identity);
            else _rider.SetPositionAndRotation(at, Quaternion.identity);
        }
    }
}
