using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The look back up the slope while its key is held (PlayerInput.LookBackHeld, LookBackTurn), in both views,
    /// and what is left out of the view while the calm camera is on (GameSettings.CalmCamera).
    /// </summary>
    public partial class FirstPersonCamera
    {
        // From the rider's eyes, how much of the slope behind the look rises with
        private const float BackSlopeShare = 0.8f;
        private const float BackPitchMost = 40f;
        private const float BackSlopeRate = 5f;

        // In the chase view the lens goes this far (m) to the right, so the rider is not in front of what is behind them
        private const float BackAside = 1.1f;

        // Calm: seconds the view takes to be held level once the rider is on something
        private const float LevelSeconds = 0.2f;

        private readonly LookBackTurn _lookBack = new LookBackTurn();
        private float _backSlope;
        private float _level;

        /// <summary>The view is turned back up the slope, or on its way there.</summary>
        public bool IsLookingBack => _lookBack.Held;

        private void UpdateLookBack()
        {
            // A stare into a crevasse, the crash camera and a low roof have the view to themselves
            bool held = _input != null && _input.LookBackHeld && !_overrideOn && !_crashCam && !_indoorView.Forced && !_staged;
            float dt = Time.deltaTime;

            // In the air the slope they left is kept
            if (_physics == null || _physics.IsGrounded)
            {
                Vector3 normal = _physics != null ? _physics.GroundNormal : Vector3.up;
                Vector3 ahead = _root != null ? _root.forward : Vector3.forward;
                float down = Mathf.Atan2(normal.x * ahead.x + normal.z * ahead.z, Mathf.Max(0.1f, normal.y)) * Mathf.Rad2Deg;
                _backSlope = ProceduralAnimation.Damp(_backSlope, down, BackSlopeRate, dt);
            }
            float pitch = ShowsChase ? 0f : Mathf.Clamp(-_backSlope * BackSlopeShare, -BackPitchMost, BackPitchMost);

            if (held != _lookBack.Held)
            {
                _smoothedInput = Vector2.zero;
                _inputVelocity = Vector2.zero;
                _settlePitch = false;
            }
            _lookBack.Step(held, ref _yRotation, ref _xRotation, pitch, GameSettings.CalmCamera, dt);
        }

        #region Calm

        /// <summary>Everything that moves the view for show, at rest.</summary>
        private void StillView()
        {
            _shakeIntensity = 0f;
            _kickPitch = 0f;
            _currentTilt = 0f;
            _railRoll = 0f;
            _targetFOV = _baseFOV;
            _speedFOV = _baseFOV;
        }

        /// <summary>
        /// The eyes hang on the rider's body, which sways after a rough landing, leans on a rail and nods as it
        /// comes down. With the calm camera the view is held level through that; in the air and in a fall it goes
        /// with them, as ever. The turn to put in front of the look.
        /// </summary>
        private Quaternion LevelEyes(float dt)
        {
            bool stands = (_physics != null && _physics.IsGrounded || _rails != null && _rails.IsGrinding)
                && (_crash == null || !_crash.IsDown);
            bool level = GameSettings.CalmCamera && stands;
            _level = Mathf.MoveTowards(_level, level ? 1f : 0f, dt / LevelSeconds);
            Transform mount = _cameraHolder.parent;
            if (_level <= 0f || mount == null) return Quaternion.identity;

            Vector3 ahead = mount.forward;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.01f) return Quaternion.identity;
            Quaternion upright = Quaternion.Inverse(mount.rotation) * Quaternion.LookRotation(ahead, Vector3.up);
            return Quaternion.Slerp(Quaternion.identity, upright, _level);
        }

        #endregion
    }
}
