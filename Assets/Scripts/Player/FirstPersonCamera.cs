using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Throwing;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The rider's view. In first person the camera sits in the rider's eyes: mouse and stick
    /// look, a wider view at speed, a tilt into carves, shake. The chase view (V, gamepad Select)
    /// rides behind and above the rider instead, swinging round behind the line they ride, kept
    /// clear of the snow and the trees; look input orbits it, and aiming slides it over the right
    /// shoulder. Aiming narrows the view and steadies the look in both; throws kick it up a touch.
    /// On the touch controls a finger drags the view round and both views ease back to straight
    /// ahead once it lets go. Left alone for a second and a half, the first-person look eases back
    /// to straight ahead too, so a look round never stays turned. Held, the look-back key turns either view
    /// up the slope (FirstPersonCamera.LookBack), and a catch is seen from outside (FirstPersonCamera.Catch).
    /// The calm camera setting leaves out all that moves the view for show. A narrow (portrait) screen
    /// gets a wider view.
    /// </summary>
    // After RiderAnimator (order 0), which places the camera mount and the body for the frame
    [DefaultExecutionOrder(20)]
    public partial class FirstPersonCamera : MonoBehaviour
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

        // Aiming: the view narrows over about a sixth of a second
        private const float AimZoomSeconds = 0.16f;

        // A throw nods the view up, and it settles back
        private const float MaxKick = 6f;
        private const float KickSettleRate = 12f;

        // Look override (staring down into a crevasse): eased to the angle over this long
        private const float OverrideSeconds = 0.4f;
        private const float OverrideMaxPitch = 85f;
        private const float OverrideSettleRate = 90f;   // degrees per second back into the view's range after

        // Chase view, metres: behind and above the rider, looking a little way down their line
        private const float ChasePivotHeight = 0.9f;
        private const float ChaseBack = 4.5f;
        private const float ChaseUp = 1.8f;
        private const float ChaseLookAhead = 10f;
        private const float ChaseLookUp = 0.6f;
        private const float ChaseAnchorHeight = 1.2f;   // where the boom is swept from: the rider's chest
        private const float ChaseSlopeFollow = 0.6f;    // how much of the slope's pitch the view takes on
        private const float ChaseTurnRate = 5f;         // swinging round behind a new heading, 1/s
        private const float ChasePitchMin = -15f;
        private const float ChasePitchMax = 50f;
        private const float ChaseTiltShare = 0.5f;

        // Tilting off a rail rolls the view: up to so many degrees from the rider's eyes, where there is no
        // board to see it on, and a hint of it from behind; and while they teeter it shivers
        private const float RailRoll = 6f;
        private const float RailRollRate = 12f;
        private const float RailShiver = 1.2f;
        private const float ChaseRailShare = 0.3f;
        private const float ChaseRecentreDelay = 1.2f;  // seconds of no look input before it drifts back behind
        private const float ChaseRecentreRate = 1.5f;
        private const float ChaseClearance = 0.5f;      // above the snow
        private const float ChaseCollisionRadius = 0.3f;
        private const int DefaultLayerMask = 1 << 0;   // most tree and rock prefabs: the boom keeps out of them too
        private const float ChaseReturnSpeed = 6f;      // m/s the boom grows back after something pulled it in
        private const float ChaseSnapDistance = 20f;    // a jump this far (teleport, respawn) cuts instead of gliding
        private const float MinChaseSpeed = 3f;         // slower than this over the ground: facing sets the heading, the slope is kept

        // With a rescue sled in tow the chase view hangs further back and higher, so the sled is in the picture
        private const float TowBack = 9.5f;
        private const float TowUp = 3f;
        private const float TowLookAhead = 6f;
        private const float TowEaseSeconds = 0.9f;

        // Behind a dog team there is no other view than this one: over the rider's head, high enough that the whole team and the way
        // before it are in the picture, on a phone held upright too
        private const float SledViewBack = 5.7f;
        private const float SledViewUp = 4.1f;
        private const float SledViewAhead = 9f;

        // Aiming in the chase view: over the right shoulder
        private const float ShoulderHeight = 1.55f;
        private const float ShoulderRight = 0.7f;
        private const float ShoulderBack = 2.2f;
        private const float ShoulderUp = 0.3f;

        // On the touch controls a look round is a drag and a lift, with no stick to bring the
        // view back: both views drift back to straight ahead this long after the finger lets go
        private const float TouchRecentreDelay = 0.5f;

        private const float FirstPersonRecentreDelay = 1.5f;   // seconds of no look input before the first-person look drifts back to straight ahead

        // Changing views glides rather than cuts
        private const float ViewBlendSeconds = 0.3f;

        // The crash camera (first person only): while the rider tumbles and lies in the snow the view
        // steps out behind and above the body, which never turns with it, and glides back into the
        // eyes as they get up. The player's chosen view does not change.
        private const float CrashBlendIn = 0.25f;
        private const float CrashBlendOut = 0.55f;
        private const float CrashBack = 5.5f;
        private const float CrashUp = 2.4f;
        private const float CrashPitch = 18f;
        private const float CrashLookUp = 0.4f;

        // Closer than this to the eyes the rider's own head and torso would fill the picture
        private const float HeadClearance = 0.5f;

        /// <summary>
        /// The near plane (m): as far out as the rider's own arms allow (they come to 0.147 m), since
        /// a nearer one costs depth precision, and surfaces close together then show through each
        /// other far down the course.
        /// </summary>
        internal const float NearClip = 0.14f;

        private Camera _camera;
        private Transform _cameraTransform;
        private bool _cameraIsChild;     // the camera hangs under the holder (the chase view needs it apart)
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private bool _crashCam;
        private readonly IndoorView _indoorView = new IndoorView();   // eyes only under a low roof (IndoorZone)
        private Transform _root;
        private float _xRotation;
        private float _yRotation;
        private Vector2 _smoothedInput;
        private Vector2 _inputVelocity;
        private float _currentTilt;
        private RailGrindController _rails;
        private float _railRoll;
        private float _shakeIntensity;
        private float _targetFOV;
        private float _speedFOV;

        // Aim, kick, override
        private bool _aimZoom;
        private float _aimBlend;
        private float _kickPitch;
        private bool _overrideOn;
        private float _overrideFrom;
        private float _overrideTarget;
        private float _overrideTime;
        private bool _settlePitch;

        // Camera rest pose under the holder (identity in the scene), and its lights
        private Vector3 _cameraRestPosition;
        private Quaternion _cameraRestRotation = Quaternion.identity;
        private int _cameraChildCount = -1;

        // Chase state
        private float _chaseYaw;
        private float _chaseSlope;
        private bool _chaseSnap = true;
        private float _boomLength = -1f;
        private float _lookIdle;
        private Vector3 _lastRootPosition;
        private bool _hasLastRootPosition;
        private int _groundMask;
        private int _boomMask;
        private readonly RaycastHit[] _boomHits = new RaycastHit[16];

        // A sled in tow: how far the view has gone back for it, whether the chase view is up only because of
        // it, and whether the player has turned that down this run
        private bool _towing;
        private float _towBlend;
        private bool _towForced;
        private bool _towRefused;

        // On a dogsled, and how far the view has gone back for it
        private bool _onSled;
        private float _sledBlend;

        // Lent out for a scene of its own (SetStage), the run paused behind it
        private bool _staged;
        private Vector3 _stagePosition;
        private Quaternion _stageRotation = Quaternion.identity;
        private float _stageFov;

        // View switch glide
        private float _viewBlend = 1f;
        private float _viewBlendSeconds = ViewBlendSeconds;
        private Vector3 _blendFromPosition;
        private Quaternion _blendFromRotation = Quaternion.identity;

        private void Awake()
        {
            _camera = GetComponentInChildren<Camera>();
            if (_camera != null)
            {
                _cameraTransform = _camera.transform;
                _cameraIsChild = _cameraTransform != transform;
                _cameraRestPosition = _cameraTransform.localPosition;
                _cameraRestRotation = _cameraTransform.localRotation;
            }

            // Wire references if not Inspector-assigned (procedural player). RiderAnimator
            // re-parents the holder under its rig, so look up the player through the ancestors.
            _physics = GetComponentInParent<SnowboardPhysics>();
            _crash = GetComponentInParent<CrashHandler>();
            _rails = GetComponentInParent<RailGrindController>();
            if (_cameraHolder == null) _cameraHolder = transform;
            if (_input == null) _input = GetComponentInParent<PlayerInput>();

            var player = GetComponentInParent<PlayerController>();
            if (player != null) _root = player.transform;
            else if (_physics != null) _root = _physics.transform;
            else _root = transform.root;

            // The boom keeps out of the snow and of solid things: trees and rocks sit on Obstacles
            // or on Default depending on which prefab or factory made them, and lift towers and
            // ramps are on Default. The rider is on Player; triggers and the rider's own colliders
            // are passed over in KeepClear.
            int ground = LayerMask.GetMask("Ground");
            int obstacles = LayerMask.GetMask("Obstacles");
            _groundMask = ground != 0 ? ground : 1 << 8;
            _boomMask = _groundMask | (obstacles != 0 ? obstacles : 1 << 10) | DefaultLayerMask;

            CourseOrigin.Shifted += HandleShifted;

            _targetFOV = _baseFOV;
            _speedFOV = _baseFOV;
            if (_camera != null)
            {
                _camera.fieldOfView = _baseFOV;
                _camera.nearClipPlane = NearClip;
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
                LockCursor(!ControlScheme.Touch);
            }

            if (_physics != null) _physics.OnMotionReset += HandleMotionReset;
            GameSettings.Changed += HandleSettingsChanged;
            ControlScheme.Changed += HandleControlSchemeChanged;

            // The view the player chose last time, straight away (listeners hear about it now)
            SetThirdPerson(GameSettings.ThirdPerson);
            _viewBlend = 1f;
        }

        // The world moved, the rider and this view with it: that is no jump for the chase view to snap over
        private void HandleShifted(Vector3 delta)
        {
            _lastRootPosition += delta;
            _catchEye += delta;
            _catchFrom += delta;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnRunStarted -= ResetRotation;
                GameManager.Instance.OnReturnedToMenu -= ResetRotation;
            }

            if (_physics != null) _physics.OnMotionReset -= HandleMotionReset;
            GameSettings.Changed -= HandleSettingsChanged;
            ControlScheme.Changed -= HandleControlSchemeChanged;
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing)
                return;

            HandleViewToggle();
            HandleLookInput();
            UpdateLookBack();
            UpdateCameraEffects();
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;

            // Shake is applied in every state (the catch shakes the view behind the results),
            // so it has to die away in every state too, paused or not
            UpdateShake();
            UpdateOverride(dt);
            UpdateAimAndKick(dt);
            AdoptCameraLights();

            UpdateSledView();
            UpdateIndoorView(dt);
            UpdateCrashCamera();

            // A camera on the holder itself (the fallback rider) can only see through the eyes
            if ((ShowsChase || _crashCam) && _cameraIsChild) ApplyChaseView(dt, _crashCam);
            else ApplyCameraTransform();

            ApplyViewBlend();
            ApplyFieldOfView();
            UpdateCatch();
            ApplyStage();
            UpdateCameraAtHead();
        }

        #region Look

        private void HandleViewToggle()
        {
            if (_input == null || !_input.ViewToggled) return;

            // Under a low roof or behind a dog team there is only one view: a press that shows nothing must not change the setting
            if (_indoorView.Forced || _onSled) return;

            // The view that came up for the sled is not asked for again on this run
            if (_towForced)
            {
                _towForced = false;
                _towRefused = true;
            }

            // Remembered for the next run (and the next visit: browsers only keep what is saved)
            GameSettings.ThirdPerson = !ThirdPerson;
            GameSettings.Save();
            SetThirdPerson(GameSettings.ThirdPerson);
            ToyAudio.Play(ToyCue.ViewSwitch);
        }

        private void HandleLookInput()
        {
            if (_input == null) return;

            Vector2 mouse = _input.MouseLook;
            Vector2 stick = _input.StickLook;
            Vector2 touch = _input.TouchLook;

            // A finger resting on the view still holds it where it is
            bool looking = mouse.sqrMagnitude > 0.0001f || stick.sqrMagnitude > 0.0001f
                || touch.sqrMagnitude > 0.0001f || _input.TouchLooking;
            _lookIdle = looking ? 0f : _lookIdle + Time.deltaTime;

            // Staring into a crevasse: the view is not the player's to turn
            if (_overrideOn)
            {
                _smoothedInput = Vector2.zero;
                _inputVelocity = Vector2.zero;
                return;
            }

            // The mouse moves the view by how far it moved; the stick turns it at a rate
            float scale = GameSettings.LookSensitivity * Mathf.Lerp(1f, ThrowTuning.AimLookScale, _aimBlend);
            Vector2 targetInput = (mouse * _mouseSensitivity + stick * (_controllerSensitivity * Time.deltaTime)) * scale;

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

            // A finger turns the view by the degrees it was dragged, straight on: smoothing would
            // leave the view trailing behind the finger, and a drag is already as steady as an
            // aim needs, so aiming does not slow it either
            if (touch.x != 0f || touch.y != 0f)
            {
                _yRotation += touch.x * GameSettings.LookSensitivity;
                _xRotation -= touch.y * GameSettings.LookSensitivity;
            }

            float lowest = ShowsChase ? ChasePitchMin : -_maxLookUp;
            float highest = ShowsChase ? ChasePitchMax : _maxLookDown;
            float inside = Mathf.Clamp(_xRotation, lowest, highest);
            if (_settlePitch)
            {
                // Handed back from an override past this view's range: ease into it, no jump
                _xRotation = Mathf.MoveTowards(_xRotation, inside, OverrideSettleRate * Time.deltaTime);
                _settlePitch = _xRotation != inside;
            }
            else
            {
                _xRotation = inside;
            }

            // Left alone, the look drifts back to straight ahead (in the chase view, round behind
            // the rider): sooner on the touch controls, once the finger lets go
            float delay = ControlScheme.Touch ? TouchRecentreDelay
                : ShowsChase ? ChaseRecentreDelay : FirstPersonRecentreDelay;
            if (_lookIdle > delay && !_aimZoom && !_settlePitch)
            {
                float k = 1f - Mathf.Exp(-ChaseRecentreRate * Time.deltaTime);
                _yRotation = Mathf.DeltaAngle(0f, _yRotation) * (1f - k);
                _xRotation *= 1f - k;
            }
        }

        private void UpdateOverride(float dt)
        {
            if (!_overrideOn) return;

            _overrideTime += dt;
            float t = ProceduralAnimation.EaseInOutCubic(_overrideTime / OverrideSeconds);
            _xRotation = Mathf.Lerp(_overrideFrom, _overrideTarget, t);
        }

        private void UpdateAimAndKick(float dt)
        {
            float step = AimZoomSeconds > 0f ? dt / AimZoomSeconds : 1f;
            _aimBlend = Mathf.MoveTowards(_aimBlend, _aimZoom ? 1f : 0f, step);

            if (_kickPitch > 0f)
            {
                _kickPitch *= Mathf.Exp(-KickSettleRate * dt);
                if (_kickPitch < 0.01f) _kickPitch = 0f;
            }
        }

        #endregion

        private void UpdateCameraEffects()
        {
            if (_camera == null) return;
            if (GameSettings.CalmCamera)
            {
                StillView();
                return;
            }

            // Speed-based FOV
            if (_physics != null)
            {
                _targetFOV = SpeedFov.Target(_baseFOV, _maxFOV, _fovSpeedInfluence, _physics.CurrentSpeedKmh);

                // Lean-based camera tilt
                float targetTilt = -_physics.LeanAngle * (_tiltAmount / 45f);
                _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, Time.deltaTime * _tiltSpeed);
            }

            // + balance leans left, as + roll does
            float roll = 0f;
            if (_rails != null && _rails.IsGrinding)
            {
                float over = _rails.Balance;
                roll = RailRoll * Mathf.InverseLerp(GrindTilt.WarnFrom, 1f, Mathf.Abs(over)) * Mathf.Sign(over);
                if (_rails.Teetering) roll += RailShiver * Mathf.Sin(Time.time * 50f);
            }
            _railRoll = ProceduralAnimation.Damp(_railRoll, roll, RailRollRate, Time.deltaTime);

            _speedFOV = Mathf.Lerp(_speedFOV, _targetFOV, Time.deltaTime * 5f);
        }

        /// <summary>
        /// Look from here instead of from the rider, until ClearStage: the curling's cameras, with the run paused.
        /// The place is the world's; the field of view is the picture's height in degrees, whatever its shape. Say
        /// it again each frame that it moves.
        /// </summary>
        public void SetStage(Vector3 position, Quaternion rotation, float fieldOfView)
        {
            _staged = true;
            _stagePosition = position;
            _stageRotation = rotation;
            _stageFov = fieldOfView;
        }

        /// <summary>Back to the rider at once, in the view the player had. Does nothing when nobody has the camera.</summary>
        public void ClearStage()
        {
            EndCatch();
            if (!_staged) return;
            _staged = false;
            _viewBlend = 1f;
            _chaseSnap = true;
            _boomLength = -1f;
            if (_cameraTransform == null || !_cameraIsChild) return;
            _cameraTransform.localPosition = _cameraRestPosition;
            _cameraTransform.localRotation = _cameraRestRotation;
        }

        /// <summary>True while something else has the camera (SetStage).</summary>
        public bool IsStaged => _staged;

        private void ApplyStage()
        {
            // The fallback rider's camera is the holder itself, and stays with the rider
            if (!_staged || !_cameraIsChild || _camera == null) return;
            _cameraTransform.SetPositionAndRotation(_stagePosition, _stageRotation);
            _camera.fieldOfView = _stageFov;
        }

        private void ApplyFieldOfView()
        {
            if (_camera == null) return;

            // On a narrow (portrait) screen the view widens so the slope ahead still fits across
            // it; speed and aim widen by the same factor, so aiming still zooms in
            float aim = ProceduralAnimation.EaseOutCubic(_aimBlend);
            float fov = Mathf.Lerp(_speedFOV, ThrowTuning.AimFov, aim);
            _camera.fieldOfView = ViewFov.Apply(fov, _camera.aspect, _baseFOV);
        }

        private void UpdateShake()
        {
            if (_shakeIntensity > 0)
            {
                _shakeIntensity -= _shakeDecay * Time.unscaledDeltaTime;
                _shakeIntensity = Mathf.Max(0, _shakeIntensity);
            }
        }

        private Vector2 ShakeOffset()
        {
            if (_shakeIntensity <= 0f) return Vector2.zero;
            return new Vector2(Random.Range(-_shakeIntensity, _shakeIntensity), Random.Range(-_shakeIntensity, _shakeIntensity));
        }

        private void ApplyCameraTransform()
        {
            if (_cameraHolder == null) return;

            // Base rotation, the throw's kick nodding it up, and the shake
            Vector2 shake = ShakeOffset();
            // (looking back, a lean goes the other way round)
            float lean = (_currentTilt + _railRoll) * (1f - 2f * _lookBack.Share);
            Vector3 rotation = new Vector3(_xRotation + _lookBack.Pitch - _kickPitch + shake.x,
                _yRotation + _lookBack.Yaw + shake.y, lean);

            // Local rotation: the holder sits under the player body (via RiderAnimator's rig),
            // whose yaw is driven by steering and whose flips and wipeouts turn the view.
            // A world-space assignment would cancel all of that.
            _cameraHolder.localRotation = LevelEyes(Time.deltaTime) * Quaternion.Euler(rotation);

            if (_cameraIsChild && _viewBlend >= 1f)
            {
                _cameraTransform.localPosition = _cameraRestPosition;
                _cameraTransform.localRotation = _cameraRestRotation;
            }
        }

        #region Chase view

        /// <summary>
        /// Place the camera behind the rider: on a boom from the rider's middle, turned to follow
        /// the way they are going (not the way the board points: spins and flips do not whirl it
        /// round), pulled in by anything between it and the rider, and held above the snow.
        /// </summary>
        private void ApplyChaseView(float dt, bool crash)
        {
            // The head (and the headlamp now on it) looks the way the rider rides, or back with them
            if (_cameraHolder != null) _cameraHolder.localRotation = Quaternion.Euler(0f, _lookBack.Yaw, 0f);

            Vector3 rootPosition = RootPosition();
            if (_hasLastRootPosition && (rootPosition - _lastRootPosition).sqrMagnitude > ChaseSnapDistance * ChaseSnapDistance)
            {
                _chaseSnap = true;
            }
            _lastRootPosition = rootPosition;
            _hasLastRootPosition = true;

            TrackHeading(dt);

            if (crash)
            {
                ApplyCrashView(rootPosition, dt);
                _chaseSnap = false;
                return;
            }

            float aim = ProceduralAnimation.EaseInOutCubic(_aimBlend);
            float pitch = Mathf.Clamp(_xRotation + _lookBack.Pitch, ChasePitchMin, OverrideMaxPitch);
            float yaw = _chaseYaw + _yRotation + _lookBack.Yaw;

            // Looking back, the lens stands down the slope from the rider and looks up it, past their shoulder
            float back = _lookBack.Share;
            Vector3 aside = new Vector3(BackAside * back, 0f, 0f);

            // Riding: up and back on the boom, looking a little way down the line. Never past
            // OverrideMaxPitch: much further and the look would pass straight down and flip round.
            float ridePitch = Mathf.Min(_chaseSlope * ChaseSlopeFollow * (1f - 2f * back) + pitch, OverrideMaxPitch);
            Quaternion rideFrame = Quaternion.Euler(ridePitch, yaw, 0f);
            Vector3 pivot = rootPosition + Vector3.up * ChasePivotHeight;
            _towBlend = Mathf.MoveTowards(_towBlend, _towing ? 1f : 0f, dt / TowEaseSeconds);
            float tow = ProceduralAnimation.EaseInOutCubic(_towBlend);
            _sledBlend = Mathf.MoveTowards(_sledBlend, _onSled ? 1f : 0f, dt / TowEaseSeconds);
            if (_chaseSnap) _sledBlend = _onSled ? 1f : 0f;
            float team = ProceduralAnimation.EaseInOutCubic(_sledBlend);
            float up = Mathf.Lerp(Mathf.Lerp(ChaseUp, TowUp, tow), SledViewUp, team);
            float behind = Mathf.Lerp(Mathf.Lerp(ChaseBack, TowBack, tow), SledViewBack, team);
            float ahead = Mathf.Lerp(Mathf.Lerp(ChaseLookAhead, TowLookAhead, tow), SledViewAhead, team);
            Vector3 ridePosition = pivot + rideFrame * (aside + new Vector3(0f, up, -behind));
            Vector3 lookPoint = pivot + rideFrame * (aside + new Vector3(0f, ChaseLookUp, ahead));

            // Aiming: close over the right shoulder, looking exactly where the look points
            Quaternion aimFrame = Quaternion.Euler(pitch - _chaseSlope * back, yaw, 0f);
            Vector3 shoulder = rootPosition + Vector3.up * ShoulderHeight + aimFrame * new Vector3(ShoulderRight, 0f, 0f);
            Vector3 aimPosition = shoulder + aimFrame * new Vector3(0f, ShoulderUp, -ShoulderBack);

            Vector3 anchor = Vector3.Lerp(rootPosition + Vector3.up * ChaseAnchorHeight, shoulder, aim);
            Vector3 desired = Vector3.Lerp(ridePosition, aimPosition, aim);
            Vector3 position = KeepClear(anchor, desired, dt);

            Quaternion rideRotation = LookAt(lookPoint - position, rideFrame);
            Quaternion rotation = Quaternion.Slerp(rideRotation, aimFrame, aim);

            Vector2 shake = ShakeOffset();
            rotation *= Quaternion.Euler(-_kickPitch + shake.x, shake.y, (_currentTilt * ChaseTiltShare + _railRoll * ChaseRailShare) * (1f - 2f * back));

            if (IsFinite(position))
            {
                _cameraTransform.SetPositionAndRotation(position, rotation);
                Vector3 from = Quaternion.Euler(0f, -yaw, 0f) * (position - rootPosition);
                ChaseBehind = -from.z;
                ChaseAside = from.x;
            }
            _chaseSnap = false;
        }

        /// <summary>
        /// First person while the rider is down: behind and above the body on a fixed boom along the
        /// slide (no look input, no turning with the tumble), looking at the body.
        /// </summary>
        private void ApplyCrashView(Vector3 rootPosition, float dt)
        {
            float pitch = Mathf.Min(CrashPitch + _chaseSlope * ChaseSlopeFollow, OverrideMaxPitch);
            Quaternion frame = Quaternion.Euler(pitch, _chaseYaw, 0f);
            Vector3 anchor = rootPosition + Vector3.up * ChaseAnchorHeight;
            Vector3 desired = rootPosition + Vector3.up * ChasePivotHeight + frame * new Vector3(0f, CrashUp, -CrashBack);
            Vector3 position = KeepClear(anchor, desired, dt);

            Quaternion rotation = LookAt(rootPosition + Vector3.up * CrashLookUp - position, frame);
            Vector2 shake = ShakeOffset();
            rotation *= Quaternion.Euler(shake.x, shake.y, 0f);

            if (IsFinite(position))
            {
                _cameraTransform.SetPositionAndRotation(position, rotation);
            }
        }

        // On a dogsled the view is from behind, whatever the player has chosen; that is theirs again afterwards
        private void UpdateSledView()
        {
            bool on = _physics != null && _physics.Ride.IsSled;
            if (on == _onSled) return;
            bool chase = ShowsChase;
            _onSled = on;
            if (ShowsChase != chase) GlideToView();
        }

        /// <summary>
        /// Under a low roof the chase view goes into the rider's eyes, and out again past it. The player's
        /// own choice (ThirdPerson, GameSettings) is untouched. A view just changed stays for a moment.
        /// </summary>
        private void UpdateIndoorView(float dt)
        {
            IndoorZone zone = IndoorZone.Current;
            bool chase = ShowsChase;
            _indoorView.Step(zone != null && zone.Kind == IndoorKind.LowRoof, dt);
            if (ShowsChase != chase) GlideToView();
        }

        /// <summary>
        /// In first person, step out into the crash camera as the rider goes down and glide back
        /// into the eyes as they start to get up.
        /// </summary>
        private void UpdateCrashCamera()
        {
            bool want = !ShowsChase && _cameraIsChild && _crash != null && _crash.IsInRagdoll;
            if (want && !_crashCam)
            {
                BeginViewBlend(CrashBlendIn);
                _crashCam = true;
                _chaseSnap = true;
                _boomLength = -1f;
                _hasLastRootPosition = false;
            }
            else if (!want && _crashCam)
            {
                BeginViewBlend(CrashBlendOut);
                _crashCam = false;
            }
        }

        /// <summary>Follow the line the rider is riding: their direction of travel, and the slope's pitch while on the snow.</summary>
        private void TrackHeading(float dt)
        {
            Vector3 velocity = _physics != null ? _physics.Velocity : Vector3.zero;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);

            float yaw = _chaseYaw;
            if (flat.sqrMagnitude > MinChaseSpeed * MinChaseSpeed)
            {
                yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            }
            else if (_root != null)
            {
                Vector3 facing = _root.forward;
                facing.y = 0f;
                if (facing.sqrMagnitude > 0.0001f) yaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
            }

            // On the snow, the pitch of the line ridden without the physics' press into the slope
            // (stopped, that press alone would point the view straight down); in the air, where the
            // arc would nod the view up and down, or too slow to tell, keep the slope it had
            bool grounded = _physics == null || _physics.IsGrounded;
            float stick = _physics != null ? _physics.GroundStickSpeed : 0f;
            float slope = ChaseSlope.Target(_chaseSlope, _chaseSnap, grounded,
                velocity.x, velocity.y, velocity.z, stick, MinChaseSpeed);

            if (_chaseSnap || float.IsNaN(_chaseYaw) || float.IsNaN(_chaseSlope))
            {
                _chaseYaw = yaw;
                _chaseSlope = slope;
                return;
            }

            float k = 1f - Mathf.Exp(-ChaseTurnRate * dt);
            _chaseYaw += Mathf.DeltaAngle(_chaseYaw, yaw) * k;
            _chaseSlope = Mathf.Lerp(_chaseSlope, slope, k);
        }

        /// <summary>
        /// Pull the camera in towards the anchor if a tree or the slope is in the way (at once,
        /// so it never shows the inside of anything), let it back out smoothly, and keep it above
        /// the snow under it. In a building, under the ceiling too, and the floor is looked for from
        /// just over the lens: from high above, the ray would find the roof and put the view on it.
        /// </summary>
        private Vector3 KeepClear(Vector3 anchor, Vector3 desired, float dt)
        {
            Vector3 boom = desired - anchor;
            float length = boom.magnitude;
            if (length < 0.001f) return desired;
            Vector3 direction = boom / length;

            float allowed = length;
            if (TryFindObstruction(anchor, direction, length, out float distance))
            {
                allowed = Mathf.Max(0.3f, distance - 0.05f);
            }

            if (_chaseSnap || _boomLength < 0f || allowed < _boomLength) _boomLength = allowed;
            else _boomLength = Mathf.Min(allowed, _boomLength + ChaseReturnSpeed * dt);

            Vector3 position = anchor + direction * Mathf.Min(_boomLength, length);

            float ceiling = CeilingOver(position, anchor, out bool indoors, out float want);
            position.y = _indoorView.Duck(position.y, want, _chaseSnap, dt);

            float top = IndoorView.ProbeTop(Mathf.Max(position.y, anchor.y), indoors, ceiling);
            Vector3 probe = new Vector3(position.x, top, position.z);
            if (Physics.Raycast(probe, Vector3.down, out RaycastHit ground, 80f, _groundMask, QueryTriggerInteraction.Ignore))
            {
                float floor = ground.point.y + ChaseClearance;
                if (position.y < floor) position.y = floor;
            }

            position.y = IndoorView.UnderCeiling(position.y, ceiling);
            return position;
        }

        /// <summary>
        /// The lowest ceiling the lens must stay under: the one over the rider, and the one over the lens
        /// itself, which trails a few metres behind through a doorway. +infinity under the open sky. In a tunnel, which
        /// falls with the slope, only the piece the lens is in counts. want: the ceiling the view is to be under
        /// of its own accord, the same or lower: a tunnel's the lens has yet to come into, and a mouth ahead of
        /// the rider, so the view comes down to it on the way.
        /// </summary>
        private float CeilingOver(Vector3 lens, Vector3 chest, out bool indoors, out float want)
        {
            IndoorZone rider = IndoorZone.Overhead;
            bool tunnel = rider != null && rider.Under != UnderKind.None;
            IndoorZone behind = IndoorZone.Over(new Vector3(lens.x, chest.y, lens.z));

            // Up a steep slope the floor under the lens may be higher than the rider's chest: right under the roof it is not
            float yaw = _chaseYaw * Mathf.Deg2Rad, slope = Mathf.Tan(Mathf.Clamp(_chaseSlope, -60f, 60f) * Mathf.Deg2Rad);
            bool known = !float.IsNaN(yaw) && !float.IsNaN(slope);
            Vector3 way = known ? new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)) : Vector3.forward;
            if (behind == null && (tunnel || known))
            {
                float y = tunnel ? rider.RoofAt(lens) - 1f : chest.y - Vector3.Dot(lens - chest, way) * slope;
                behind = IndoorZone.Over(new Vector3(lens.x, y, lens.z));
                if (behind != null && behind.Under == UnderKind.None) behind = null;
            }

            indoors = behind != null || (rider != null && !tunnel);
            float ceiling = behind != null ? behind.RoofAt(lens) : float.PositiveInfinity;
            if (rider != null && !(tunnel && (behind == null || behind.Under != UnderKind.None))) ceiling = Mathf.Min(ceiling, rider.RoofAt(lens));
            want = ceiling;
            if (tunnel && behind == null) want = rider.RoofAt(lens);
            if (rider != null || !known) return ceiling;

            for (int i = 1; i <= 3; i++)
            {
                float ahead = IndoorView.MouthAhead * i / 3f;
                IndoorZone mouth = IndoorZone.Over(chest + (way + Vector3.down * slope) * ahead);
                if (mouth == null || mouth.Under == UnderKind.None) continue;
                want = Mathf.Min(want, mouth.RoofAt(lens) + IndoorView.MouthSlack * Mathf.Min(mouth.Ahead(chest, way), ahead));
                break;
            }
            return ceiling;
        }

        /// <summary>
        /// How far along the boom the first solid thing is. Triggers (coins, targets, other riders)
        /// and the rider's own colliders do not count, nor does anything the sweep starts inside
        /// (as with a single sphere cast).
        /// </summary>
        private bool TryFindObstruction(Vector3 anchor, Vector3 direction, float length, out float distance)
        {
            distance = float.MaxValue;
            int count = Physics.SphereCastNonAlloc(anchor, ChaseCollisionRadius, direction, _boomHits, length,
                _boomMask, QueryTriggerInteraction.Ignore);

            bool found = false;
            for (int i = 0; i < count; i++)
            {
                float d = _boomHits[i].distance;
                if (d <= 0f || d >= distance) continue;     // started inside it, or a nearer one is known

                Collider c = _boomHits[i].collider;
                if (c == null || (_root != null && c.transform.IsChildOf(_root))) continue;

                distance = d;
                found = true;
            }

            return found;
        }

        private static Quaternion LookAt(Vector3 direction, Quaternion fallback)
        {
            if (direction.sqrMagnitude < 0.0001f) return fallback;
            return Quaternion.LookRotation(direction, Vector3.up);
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z)
                && !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
        }

        private void HandleMotionReset()
        {
            // Teleported (a new run, a respawn after a fall): cut straight to the new spot
            _chaseSnap = true;
            _viewBlend = 1f;
            _crashCam = false;
            _indoorView.Reset();
        }

        #endregion

        #region View switching

        private void BeginViewBlend() => BeginViewBlend(ViewBlendSeconds);

        private void BeginViewBlend(float seconds)
        {
            _viewBlendSeconds = seconds > 0f ? seconds : ViewBlendSeconds;
            bool riding = GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing;
            if (!_cameraIsChild || !riding || GameSettings.CalmCamera)
            {
                _viewBlend = 1f;
                return;
            }

            // Kept relative to the rider: at speed they leave a fixed point metres behind mid-glide
            _blendFromPosition = _cameraTransform.position - RootPosition();
            _blendFromRotation = _cameraTransform.rotation;
            _viewBlend = 0f;
        }

        private Vector3 RootPosition()
        {
            return _root != null ? _root.position : transform.position;
        }

        /// <summary>Glide from where the camera was when the view changed to where the new view puts it.</summary>
        private void ApplyViewBlend()
        {
            if (_viewBlend >= 1f || !_cameraIsChild) return;

            _viewBlend = Mathf.Min(1f, _viewBlend + Time.deltaTime / _viewBlendSeconds);

            Vector3 targetPosition;
            Quaternion targetRotation;
            if (ShowsChase || _crashCam)
            {
                targetPosition = _cameraTransform.position;
                targetRotation = _cameraTransform.rotation;
            }
            else
            {
                // First person: the eyes, wherever the holder now points them
                Transform parent = _cameraTransform.parent;
                targetPosition = parent != null ? parent.TransformPoint(_cameraRestPosition) : _cameraRestPosition;
                targetRotation = parent != null ? parent.rotation * _cameraRestRotation : _cameraRestRotation;
            }

            if (_viewBlend >= 1f)
            {
                if (!ShowsChase && !_crashCam)
                {
                    _cameraTransform.localPosition = _cameraRestPosition;
                    _cameraTransform.localRotation = _cameraRestRotation;
                }
                return;
            }

            float t = ProceduralAnimation.EaseInOutCubic(_viewBlend);
            Vector3 position = Vector3.Lerp(RootPosition() + _blendFromPosition, targetPosition, t);

            // The way in or out of a view must not pass through a ceiling either
            position.y = IndoorView.UnderCeiling(position.y, CeilingOver(position, RootPosition() + Vector3.up * ChaseAnchorHeight, out _, out _));
            _cameraTransform.SetPositionAndRotation(position,
                Quaternion.Slerp(_blendFromRotation, targetRotation, t));
        }

        /// <summary>
        /// Once the camera is placed for the frame: is it in or right by the rider's head (the
        /// holder sits at the eyes)? Tells the rider when that changes, so the head and torso hide
        /// from where the camera really is, glides between the views included.
        /// </summary>
        private void UpdateCameraAtHead()
        {
            if (_cameraTransform == null || _cameraHolder == null) return;

            // The crash camera always shows the whole body, even at the start of its glide out
            Vector3 offset = _cameraTransform.position - _cameraHolder.position;
            bool atHead = !_crashCam && offset.sqrMagnitude < HeadClearance * HeadClearance;
            if (atHead == CameraAtHead) return;

            CameraAtHead = atHead;
            OnCameraAtHeadChanged?.Invoke(atHead);
        }

        /// <summary>
        /// Lights hung on the camera (the night headlamp) belong on the rider's head: move them
        /// to the holder, where the eyes are, so they stay with the rider in the chase view.
        /// </summary>
        private void AdoptCameraLights()
        {
            if (!_cameraIsChild || _cameraHolder == null || _cameraHolder == _cameraTransform) return;

            int count = _cameraTransform.childCount;
            if (count == _cameraChildCount) return;

            for (int i = count - 1; i >= 0; i--)
            {
                Transform child = _cameraTransform.GetChild(i);
                if (child.GetComponent<Light>() == null) continue;

                Vector3 localPosition = _cameraRestPosition + _cameraRestRotation * child.localPosition;
                Quaternion localRotation = _cameraRestRotation * child.localRotation;
                child.SetParent(_cameraHolder, false);
                child.localPosition = localPosition;
                child.localRotation = localRotation;
            }

            _cameraChildCount = _cameraTransform.childCount;
        }

        #endregion

        /// <summary>Shake the view. Not with the calm camera on.</summary>
        public void AddShake(float intensity)
        {
            if (GameSettings.CalmCamera) return;
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
        }

        /// <summary>Raised when the view changes: true for the chase view behind the rider, false for first person.</summary>
        public event System.Action<bool> OnViewChanged;

        /// <summary>The view the player has chosen: behind the rider instead of at their eyes. What is shown is ShowsChase.</summary>
        public bool ThirdPerson { get; private set; }

        /// <summary>
        /// True while the chase view is shown: the player's choice, except under a low roof
        /// (IndoorKind.LowRoof), where only the rider's eyes fit. On a dogsled it always is.
        /// </summary>
        public bool ShowsChase => _onSled || ThirdPerson && !_indoorView.Forced;

        /// <summary>
        /// Metres the chase view last had the camera behind the rider, level and along the way it looks:
        /// the boom, or what is left of it by a tree, on a steep slope or over the shoulder while aiming.
        /// </summary>
        public float ChaseBehind { get; private set; } = ChaseBack;

        /// <summary>...and to the right of them, across the way it looks: over the shoulder while aiming.</summary>
        public float ChaseAside { get; private set; }

        /// <summary>
        /// True while the camera is in or right by the rider's head, where their own head and
        /// torso would fill the picture: first person, the near end of a glide between the views,
        /// or a chase boom pushed in against the rider. Follows where the camera really is.
        /// </summary>
        public bool CameraAtHead { get; private set; } = true;

        /// <summary>Raised when CameraAtHead changes, after the camera has been placed for the frame.</summary>
        public event System.Action<bool> OnCameraAtHeadChanged;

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

        /// <summary>
        /// How far the player has turned the look from straight ahead, degrees to the right (-180 to
        /// 180). Only look input moves it (the mouse, the right stick, a finger on the view): spins,
        /// flips and wipeouts turn the rider and the view with it, not this. It eases back to 0 when
        /// the look is left alone (first person 1.5 s, chase view 1.2 s, touch 0.5 s). A quick throw
        /// follows the look instead of the rider's travel from 60 degrees. The look-back key counts: 180 while
        /// it is held.
        /// </summary>
        public float LookYaw => Mathf.DeltaAngle(0f, _yRotation + _lookBack.Yaw);

        /// <summary>
        /// Turn the player's own look to yawDegrees right of straight ahead and pitchDegrees down
        /// (negative looks up, kept inside this view's range), as look input would, and start the
        /// wait before it eases back again. For scripted views and tests.
        /// </summary>
        public void SetLook(float yawDegrees, float pitchDegrees)
        {
            if (float.IsNaN(yawDegrees) || float.IsNaN(pitchDegrees)) return;
            _yRotation = Mathf.DeltaAngle(0f, yawDegrees);
            _xRotation = ShowsChase ? Mathf.Clamp(pitchDegrees, ChasePitchMin, ChasePitchMax)
                : Mathf.Clamp(pitchDegrees, -_maxLookUp, _maxLookDown);
            _smoothedInput = Vector2.zero;
            _inputVelocity = Vector2.zero;
            _settlePitch = false;
            _lookIdle = 0f;
        }

        /// <summary>Switch between first person and the chase view.</summary>
        public void SetThirdPerson(bool thirdPerson)
        {
            if (ThirdPerson == thirdPerson) return;

            bool chase = ShowsChase;
            ThirdPerson = thirdPerson;
            if (ShowsChase != chase) GlideToView();

            OnViewChanged?.Invoke(thirdPerson);
        }

        /// <summary>The view shown has just changed: glide into it from where the camera is.</summary>
        private void GlideToView()
        {
            BeginViewBlend();
            _chaseSnap = true;
            _boomLength = -1f;
            _hasLastRootPosition = false;

            // Each view has its own range of pitch
            _xRotation = ShowsChase
                ? Mathf.Clamp(_xRotation, ChasePitchMin, ChasePitchMax)
                : Mathf.Clamp(_xRotation, -_maxLookUp, _maxLookDown);
        }

        /// <summary>Narrow the view while the rider holds aim (and slow the look for a steady hand).</summary>
        public void SetAimZoom(bool aiming)
        {
            _aimZoom = aiming;
        }

        /// <summary>A small upward kick of the view when the rider throws or shoots.</summary>
        public void AddKick(float degrees)
        {
            if (!(degrees > 0f) || GameSettings.CalmCamera) return;
            _kickPitch = Mathf.Min(MaxKick, _kickPitch + degrees);
        }

        /// <summary>
        /// Ease the view to a fixed pitch (degrees, positive looks down) while <paramref name="on"/>
        /// is true, ignoring look input; false hands the view back. Used to stare down into a crevasse.
        /// </summary>
        public void SetLookOverride(bool on, float pitchDegrees)
        {
            if (!on)
            {
                if (_overrideOn) _settlePitch = true;
                _overrideOn = false;
                return;
            }

            float target = Mathf.Clamp(pitchDegrees, -OverrideMaxPitch, OverrideMaxPitch);
            if (_overrideOn && Mathf.Approximately(target, _overrideTarget)) return;

            _overrideOn = true;
            _overrideFrom = _xRotation;
            _overrideTarget = target;
            _overrideTime = 0f;
        }

        public void SetSensitivity(float mouse, float controller)
        {
            _mouseSensitivity = mouse;
            _controllerSensitivity = controller;
        }

        private void HandleSettingsChanged()
        {
            // At once, under the pause menu too
            if (GameSettings.CalmCamera)
            {
                StillView();
                _viewBlend = 1f;
            }

            if (_towForced)
            {
                // Another setting was changed: the view shown for the sled is not the saved one, and stays
                if (!GameSettings.ThirdPerson) return;

                // The view itself was picked on the display page: it is the rider's from here on, as with the view key
                _towForced = false;
                _towRefused = true;
            }
            if (GameSettings.ThirdPerson != ThirdPerson) SetThirdPerson(GameSettings.ThirdPerson);
        }

        private void HandleStateChanged(GameState state)
        {
            if (state != GameState.Playing) _lookBack.Clear();

            switch (state)
            {
                case GameState.Playing:
                    // On the touch controls fingers do the looking: a locked pointer would only
                    // get in the way (and a phone browser may not allow one)
                    LockCursor(!ControlScheme.Touch);
                    break;
                case GameState.Paused:
                case GameState.MainMenu:
                case GameState.GameOver:
                case GameState.Film:
                    LockCursor(false);
                    break;
            }
        }

        private void HandleControlSchemeChanged()
        {
            // Picking up the keys mid-ride locks the cursor again; touching the screen frees it
            if (GameManager.Instance != null) HandleStateChanged(GameManager.Instance.CurrentState);
            else LockCursor(!ControlScheme.Touch);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void ResetRotation()
        {
            ClearStage();
            _xRotation = 0f;
            _yRotation = 0f;
            _lookBack.Clear();
            _backSlope = 0f;
            _level = 0f;
            _currentTilt = 0f;
            _railRoll = 0f;
            _smoothedInput = Vector2.zero;
            _inputVelocity = Vector2.zero;
            _shakeIntensity = 0f;
            _kickPitch = 0f;
            _aimZoom = false;
            _aimBlend = 0f;
            _overrideOn = false;
            _settlePitch = false;
            _lookIdle = 0f;
            _speedFOV = _baseFOV;
            _targetFOV = _baseFOV;
            _chaseSnap = true;
            _boomLength = -1f;
            ChaseBehind = ChaseBack;
            ChaseAside = 0f;
            _hasLastRootPosition = false;
            _viewBlend = 1f;
            _crashCam = false;
            _towBlend = 0f;
            _towRefused = false;
            _indoorView.Reset();
        }

        /// <summary>
        /// A rescue sled is behind the rider, or no longer. While it is, the chase view hangs further back so
        /// that it is seen, and comes up by itself for a rider who looks through their own eyes. Their
        /// saved choice is not touched, comes back afterwards, and the view button still works: pressed, it
        /// is theirs for the rest of the run.
        /// </summary>
        public void SetTowing(bool towing)
        {
            if (_towing == towing) return;
            _towing = towing;
            if (towing)
            {
                if (ThirdPerson || _towRefused) return;
                _towForced = true;
                SetThirdPerson(true);
            }
            else if (_towForced)
            {
                _towForced = false;
                SetThirdPerson(GameSettings.ThirdPerson);
            }
        }
    }
}
