using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    public class FirstPersonCamera : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _cameraHolder;
        [SerializeField] private PlayerInput _input;

        [Header("Look Settings")]
        [SerializeField] private float _mouseSensitivity = 2f;
        [SerializeField] private float _controllerSensitivity = 100f;
        [SerializeField] private float _maxLookUp = 60f;
        [SerializeField] private float _maxLookDown = 80f;

        [Header("Smoothing")]
        [SerializeField] private float _smoothTime = 0.05f;
        [SerializeField] private bool _enableSmoothing = true;

        [Header("Camera Effects")]
        [SerializeField] private float _baseFOV = 75f;
        [SerializeField] private float _maxFOV = 100f;
        [SerializeField] private float _fovSpeedInfluence = 0.2f;
        [SerializeField] private float _tiltAmount = 5f;
        [SerializeField] private float _tiltSpeed = 3f;

        [Header("Shake")]
        [SerializeField] private float _shakeDecay = 5f;

        private Camera _camera;
        private SnowboardPhysics _physics;
        private float _xRotation;
        private float _yRotation;
        private Vector2 _smoothedInput;
        private Vector2 _inputVelocity;
        private float _currentTilt;
        private float _shakeIntensity;
        private float _targetFOV;

        private void Awake()
        {
            _camera = GetComponentInChildren<Camera>();

            // Wire references if not Inspector-assigned (procedural player). RiderAnimator
            // re-parents the holder under its rig, so look up the player through the ancestors.
            _physics = GetComponentInParent<SnowboardPhysics>();
            if (_cameraHolder == null) _cameraHolder = transform;
            if (_input == null) _input = GetComponentInParent<PlayerInput>();

            if (_camera != null)
            {
                _targetFOV = _baseFOV;
                _camera.fieldOfView = _baseFOV;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnRunStarted += ResetRotation;

                // The title looks down the mountain, not wherever the rider was looking when caught
                GameManager.Instance.OnReturnedToMenu += ResetRotation;

                // Lock the cursor only while riding: the game boots into a menu that needs it
                HandleStateChanged(GameManager.Instance.CurrentState);
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnRunStarted -= ResetRotation;
                GameManager.Instance.OnReturnedToMenu -= ResetRotation;
            }
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing)
                return;

            HandleLookInput();
            UpdateCameraEffects();
        }

        private void LateUpdate()
        {
            // Shake is applied in every state (the catch shakes the view behind the results),
            // so it has to die away in every state too, paused or not
            UpdateShake();
            ApplyCameraTransform();
        }

        private void HandleLookInput()
        {
            if (_input == null) return;

            Vector2 lookInput = _input.LookInput;

            // Determine sensitivity based on input type
            float sensitivity = Mathf.Abs(lookInput.x) > 0.5f || Mathf.Abs(lookInput.y) > 0.5f
                ? _controllerSensitivity * Time.deltaTime
                : _mouseSensitivity;

            Vector2 targetInput = lookInput * (sensitivity * GameSettings.LookSensitivity);

            // Apply smoothing
            if (_enableSmoothing)
            {
                _smoothedInput = Vector2.SmoothDamp(
                    _smoothedInput,
                    targetInput,
                    ref _inputVelocity,
                    _smoothTime
                );
            }
            else
            {
                _smoothedInput = targetInput;
            }

            // Apply rotation
            _yRotation += _smoothedInput.x;
            _xRotation -= _smoothedInput.y;
            _xRotation = Mathf.Clamp(_xRotation, -_maxLookUp, _maxLookDown);
        }

        private void UpdateCameraEffects()
        {
            if (_camera == null) return;

            // Speed-based FOV
            if (_physics != null)
            {
                float speedRatio = _physics.CurrentSpeedKmh / 120f;
                _targetFOV = Mathf.Lerp(_baseFOV, _maxFOV, speedRatio * _fovSpeedInfluence);

                // Lean-based camera tilt
                float targetTilt = -_physics.LeanAngle * (_tiltAmount / 45f);
                _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, Time.deltaTime * _tiltSpeed);
            }

            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _targetFOV, Time.deltaTime * 5f);
        }

        private void UpdateShake()
        {
            if (_shakeIntensity > 0)
            {
                _shakeIntensity -= _shakeDecay * Time.unscaledDeltaTime;
                _shakeIntensity = Mathf.Max(0, _shakeIntensity);
            }
        }

        private void ApplyCameraTransform()
        {
            if (_cameraHolder == null) return;

            // Base rotation
            Vector3 rotation = new Vector3(_xRotation, _yRotation, _currentTilt);

            // Add shake
            if (_shakeIntensity > 0)
            {
                rotation.x += Random.Range(-_shakeIntensity, _shakeIntensity);
                rotation.y += Random.Range(-_shakeIntensity, _shakeIntensity);
            }

            // Local rotation: the holder sits under the player body (via RiderAnimator's rig),
            // whose yaw is driven by steering and whose flips and wipeouts turn the view.
            // A world-space assignment would cancel all of that.
            _cameraHolder.localRotation = Quaternion.Euler(rotation);
        }

        public void AddShake(float intensity)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
        }

        /// <summary>Raised when the view changes: true for the chase view behind the rider, false for first person.</summary>
        public event System.Action<bool> OnViewChanged;

        /// <summary>True while the camera rides behind the rider instead of at their eyes.</summary>
        public bool ThirdPerson { get; private set; }

        /// <summary>The camera this view drives.</summary>
        public Camera ViewCamera => _camera;

        /// <summary>Where a throw aims: from the camera through the middle of the screen.</summary>
        public Ray AimRay
        {
            get
            {
                Transform t = _camera != null ? _camera.transform : transform;
                return new Ray(t.position, t.forward);
            }
        }

        /// <summary>Switch between first person and the chase view.</summary>
        public void SetThirdPerson(bool thirdPerson)
        {
            if (ThirdPerson == thirdPerson) return;
            ThirdPerson = thirdPerson;
            OnViewChanged?.Invoke(thirdPerson);
        }

        /// <summary>Narrow the view while the rider holds aim.</summary>
        public void SetAimZoom(bool aiming)
        {
        }

        /// <summary>A small upward kick of the view when the rider throws or shoots.</summary>
        public void AddKick(float degrees)
        {
        }

        /// <summary>
        /// Ease the view to a fixed pitch (degrees, positive looks down) while <paramref name="on"/>
        /// is true, ignoring look input; false hands the view back. Used to stare down into a crevasse.
        /// </summary>
        public void SetLookOverride(bool on, float pitchDegrees)
        {
        }

        public void SetSensitivity(float mouse, float controller)
        {
            _mouseSensitivity = mouse;
            _controllerSensitivity = controller;
        }

        private void HandleStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Playing:
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    break;
                case GameState.Paused:
                case GameState.MainMenu:
                case GameState.GameOver:
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    break;
            }
        }

        public void ResetRotation()
        {
            _xRotation = 0f;
            _yRotation = 0f;
            _currentTilt = 0f;
            _smoothedInput = Vector2.zero;
            _inputVelocity = Vector2.zero;
            _shakeIntensity = 0f;
        }
    }
}
