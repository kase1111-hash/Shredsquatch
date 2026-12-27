using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Shredsquatch.Core;
using Shredsquatch.Throwing;

namespace Shredsquatch.Player
{
    // Read input before the gameplay scripts so every one of them sees this frame's presses
    // (a lip launch decides on the spot whether jump was involved). The on-screen touch
    // controls (TouchControls, order -110) hand over their frame before this reads it.
    [DefaultExecutionOrder(-100)]
    public class PlayerInput : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionAsset _inputActions;

        // Input action references
        private InputAction _steerAction;
        private InputAction _tuckAction;
        private InputAction _brakeAction;
        private InputAction _jumpAction;
        private InputAction _spinAction;
        private InputAction _spinMouseAction;   // the mouse's share of Spin, apart so aiming can leave it out
        private InputAction _grabAction;
        private InputAction _flipAction;
        private InputAction _lookAction;        // the mouse (with an asset: the mouse and the stick)
        private InputAction _lookStickAction;
        private InputAction _pauseAction;
        private InputAction _throwAction;
        private InputAction _aimAction;
        private InputAction _crosshairAction;
        private InputAction _viewAction;
        private InputAction _lookBackAction;     // B, left stick click: held, the view looks back up the slope
        private InputAction _tuckButtonAction;   // X (west) held tucks
        private InputAction _moveStickAction;    // the left stick as one vector: tuck forward, brake back (ControlRules.StickHold)
        private InputAction _bumperLeftAction;   // Q, LB: deep carve on the snow, rodeo in the air
        private InputAction _bumperRightAction;  // E, RB
        private InputAction _throwPullAction;    // RT as a value: how far it is pulled (ThrowCharge, TriggerPull)

        // The snowball being charged by RT, the throw key or the mouse; RT holding pellets; and the
        // highest pull seen since the last frame (OnThrowPull)
        private readonly ThrowCharge _charge = new ThrowCharge();
        private readonly TriggerPull _pull = new TriggerPull();
        private float _pullPeak;

        // The left stick's forward and back holds (ControlRules.StickHold's last answers), and
        // this frame's tuck from W or the stick and from X, for ResolveTuck
        private bool _stickForward, _stickBack;
        private bool _tuckForward, _tuckButton;

        // The bumpers: which went down since the last frame, and which went down last
        private bool _bumperLeftWasPressed, _bumperRightWasPressed;
        private int _lastBumper = 1;

        // Whether the rider is in a full spin air (a launch, or air past SpinRules.SteerAirGrace), for the mouse's spin (MouseSpinning)
        private Shredsquatch.Tricks.TrickController _tricks;
        private SnowboardPhysics _physics;

        // Movement
        public float SteerInput { get; private set; }      // -1 to 1

        /// <summary>Any source of tuck (TuckSources is not None): W, the left stick forward, X held, jump held, the touch stick up.</summary>
        public bool IsTucking { get; private set; }

        /// <summary>S, LT, the left stick pulled back near straight (ControlRules.StickHold), or the touch stick down.</summary>
        public bool IsBraking { get; private set; }

        // Jump
        public bool JumpPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool JumpReleased { get; private set; }

        // Tricks
        /// <summary>
        /// Spin, -1 to 1: only while MouseSpinning mouse X as a rate per second (MouseSpin.Rate), and
        /// the touch stick in the air. Q/E and the bumpers no longer spin (they carve and rodeo); the
        /// left stick and A/D spin through TrickController's steer spin.
        /// </summary>
        public float SpinInput { get; private set; }

        /// <summary>
        /// True while mouse X spins the rider (in the air for tricks, not aiming, not on the touch controls,
        /// MouseSpin.Spins). While true MouseLook.x is 0: the mouse turns the rider, not the view. Mouse Y
        /// still looks.
        /// </summary>
        public bool MouseSpinning { get; private set; }

        // In the air for tricks, as last frame left it (this reads input before the trick controller runs)
        private bool AirborneForTricks => _tricks != null ? _tricks.FullSpinAir : (_physics != null && _physics.InTrickAir && Shredsquatch.Tricks.SpinRules.FullSteerSpin(_physics.Launched, _physics.AirTime));

        public int GrabInput { get; private set; }         // 0=none, 1-4 for grabs

        /// <summary>FlipAxis past ControlRules.FlipPush forward / back, or a touch flip. TrickController reads FlipAxis.</summary>
        public bool FlipForward { get; private set; }
        public bool FlipBackward { get; private set; }
        // Held flip controls, even when W and S are both down and the axis cancels out to 0
        public bool FlipForwardHeld { get; private set; }
        public bool FlipBackwardHeld { get; private set; }

        /// <summary>
        /// Every source making the rider tuck this frame (ControlRules.Tuck): W or the left stick
        /// forward, X held, jump held (Space, A, touch JUMP), the touch stick up.
        /// </summary>
        public TuckSource TuckSources { get; private set; }

        /// <summary>
        /// The flip axis, -1 (back) to 1 (forward), raw: the stronger of the left stick Y and W/S, or
        /// +1/-1 while the touch stick flips (TouchCommands.FlipForward/FlipBackward). No threshold
        /// and no take-off guard; TrickController applies both (FlipRules).
        /// </summary>
        public float FlipAxis { get; private set; }

        /// <summary>Q or LB held. Each side is read on its own, so both can be true. False on the touch controls (no rodeo on touch).</summary>
        public bool EdgeLeftHeld { get; private set; }

        /// <summary>E or RB held. As EdgeLeftHeld.</summary>
        public bool EdgeRightHeld { get; private set; }

        /// <summary>The bumper held, -1 left, 1 right, 0 none; with both held, the one pressed last (ControlRules.BumperHeld).</summary>
        public int BumperHeld { get; private set; }

        /// <summary>
        /// The edge a deep carve is held on this frame: BumperHeld, or with no bumper held the touch
        /// stick still out near the rim (TouchCommands.CarveHeld). -1 left, 1 right, 0 let go, which
        /// ends the carve (CarveRules). It never starts one: BumperPressed does.
        /// </summary>
        public int CarveHeld { get; private set; }

        /// <summary>
        /// -1 or 1 on the frame a bumper (Q/LB, E/RB) went down, or the touch stick's rim hold fired
        /// (TouchCommands.CarvePressed); 0 otherwise, or with both bumpers down in one frame. On the
        /// snow, SnowboardPhysics latches a deep carve on it; in the air nothing reads it. One frame
        /// only.
        /// </summary>
        public int BumperPressed { get; private set; }

        // Camera
        /// <summary>
        /// This frame's mouse movement, scaled to about a tenth of a pixel per unit: add it to the view as
        /// it is. Its x is 0 while MouseSpinning (mouse X then spins the rider).
        /// </summary>
        public Vector2 MouseLook { get; private set; }

        /// <summary>How far the right stick is pushed (each axis -1 to 1): a turning rate, to be scaled by time.</summary>
        public Vector2 StickLook { get; private set; }

        /// <summary>Mouse and stick look together, for anything that only needs to know the player is looking round.</summary>
        public Vector2 LookInput { get; private set; }

        /// <summary>How far a finger turned the view this frame, in degrees (x yaw to the right, y pitch up): add it to the view as it is.</summary>
        public Vector2 TouchLook { get; private set; }

        /// <summary>A finger holds the view (looking round, or aiming a throw), moving or not.</summary>
        public bool TouchLooking { get; private set; }

        // Throwing and the view
        /// <summary>
        /// A snowball goes this frame: F, the left mouse button or RT was let go, or held until the
        /// throw was fully charged (ThrowCharge), or the finger came off the touch THROW button.
        /// Pellets do not wait for that: ThrowStarted.
        /// </summary>
        public bool ThrowPressed { get; private set; }

        /// <summary>F or the left mouse button went down this frame, or the touch controls threw: toy pellets fire on it.</summary>
        public bool ThrowStarted { get; private set; }

        /// <summary>A snowball is being charged (F, the left mouse button, RT or the touch THROW held, and it has not gone yet): the arm is drawn back.</summary>
        public bool ThrowCharging { get; private set; }

        /// <summary>
        /// Throw held (toy pellets keep firing): F or the left mouse button held, the touch THROW
        /// held, or RT held past TriggerPull.PelletOn (until under PelletOff).
        /// </summary>
        public bool ThrowHeld { get; private set; }

        /// <summary>How far RT is pulled this frame, 0-1 (raw).</summary>
        public float ThrowPull { get; private set; }

        /// <summary>How hard the snowball that goes this frame is thrown (ThrowPressed), 0-1: 0 a quick tap, 1 held all the way (ThrowCharge). 1 while none goes.</summary>
        public float ThrowStrength { get; private set; } = 1f;

        /// <summary>How hard pellets go this frame, 0-1: TriggerPull.Strength of the pull while RT alone holds them, else 1.</summary>
        public float PelletStrength { get; private set; } = 1f;

        /// <summary>Aim (right mouse, gamepad Y/Triangle) is held down.</summary>
        public bool AimHeld { get; private set; }

        /// <summary>The crosshair key (C, right-stick click) went down this frame.</summary>
        public bool CrosshairToggled { get; private set; }

        /// <summary>The view key (V, gamepad Select) went down this frame.</summary>
        public bool ViewToggled { get; private set; }

        /// <summary>
        /// The look back up the slope (B, left stick click) is held on a ride. False on a menu and on the touch
        /// controls; one held from before the ride went on must be let go first.
        /// </summary>
        public bool LookBackHeld { get; private set; }

        // Menu
        public bool PausePressed { get; private set; }

        // Frame state tracking for button events
        private bool _jumpWasPressed;
        private bool _jumpWasReleased;
        private bool _pauseWasPressed;
        private bool _throwWasPressed;
        private bool _crosshairWasPressed;
        private bool _viewWasPressed;
        private bool _lookBackStale;    // held since a menu was up

        // What the on-screen touch controls asked for this frame, if they are in use
        private TouchCommands _touch;
        private bool _hasTouch;

        private void Awake()
        {
            SetupInputActions();
            _tricks = GetComponent<Shredsquatch.Tricks.TrickController>();
            _physics = GetComponent<SnowboardPhysics>();
        }

        private void Start()
        {
            // A rider put together in code may add these after this one woke
            if (_tricks == null) _tricks = GetComponent<Shredsquatch.Tricks.TrickController>();
            if (_physics == null) _physics = GetComponent<SnowboardPhysics>();
        }

        private void SetupInputActions()
        {
            // If no InputActionAsset assigned, create default inline actions
            if (_inputActions == null)
            {
                CreateDefaultInputActions();
            }
            else
            {
                // Get actions from asset
                var gameplay = _inputActions.FindActionMap("Gameplay");
                if (gameplay != null)
                {
                    _steerAction = gameplay.FindAction("Steer");
                    _tuckAction = gameplay.FindAction("Tuck");
                    _brakeAction = gameplay.FindAction("Brake");
                    _jumpAction = gameplay.FindAction("Jump");
                    _spinAction = gameplay.FindAction("Spin");
                    _spinMouseAction = gameplay.FindAction("SpinMouse");
                    _grabAction = gameplay.FindAction("Grab");
                    _flipAction = gameplay.FindAction("Flip");
                    _lookAction = gameplay.FindAction("Look");
                    _lookStickAction = gameplay.FindAction("LookStick");
                    _pauseAction = gameplay.FindAction("Pause");
                    _throwAction = gameplay.FindAction("Throw");
                    _aimAction = gameplay.FindAction("Aim");
                    _crosshairAction = gameplay.FindAction("Crosshair");
                    _viewAction = gameplay.FindAction("View");
                    _lookBackAction = gameplay.FindAction("LookBack");
                    _tuckButtonAction = gameplay.FindAction("TuckButton");
                    _moveStickAction = gameplay.FindAction("MoveStick");
                    _bumperLeftAction = gameplay.FindAction("BumperLeft");
                    _bumperRightAction = gameplay.FindAction("BumperRight");
                    _throwPullAction = gameplay.FindAction("ThrowPull");
                }
            }

            // Subscribe to button events
            if (_jumpAction != null)
            {
                _jumpAction.started += OnJumpStarted;
                _jumpAction.canceled += OnJumpCanceled;
            }

            if (_pauseAction != null) _pauseAction.started += OnPauseStarted;
            if (_throwAction != null) _throwAction.started += OnThrowStarted;
            if (_crosshairAction != null) _crosshairAction.started += OnCrosshairStarted;
            if (_viewAction != null) _viewAction.started += OnViewStarted;
            if (_bumperLeftAction != null) _bumperLeftAction.performed += OnBumperLeft;
            if (_bumperRightAction != null) _bumperRightAction.performed += OnBumperRight;
            if (_throwPullAction != null) _throwPullAction.performed += OnThrowPull;
        }

        private void CreateDefaultInputActions()
        {
            // Steer: A/D, the arrow keys, Left Stick X
            _steerAction = new InputAction("Steer", InputActionType.Value);
            _steerAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            _steerAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/leftArrow")
                .With("Positive", "<Keyboard>/rightArrow");
            _steerAction.AddBinding("<Gamepad>/leftStick/x");

            // Tuck: W (the left stick forward is read from MoveStick by ControlRules.StickHold); X
            // held. Jump held tucks too (ResolveTuck). RT throws now
            _tuckAction = new InputAction("Tuck", InputActionType.Button);
            _tuckAction.AddBinding("<Keyboard>/w");
            _tuckButtonAction = new InputAction("TuckButton", InputActionType.Button);
            _tuckButtonAction.AddBinding("<Gamepad>/buttonWest");

            // The left stick as one vector, for tuck and brake by its direction. The Gamepad
            // layout's leftStick already has its dead zone: no second one here
            _moveStickAction = new InputAction("MoveStick", InputActionType.Value);
            _moveStickAction.AddBinding("<Gamepad>/leftStick");

            // Brake: S, Left Trigger (and the left stick pulled back, from MoveStick)
            _brakeAction = new InputAction("Brake", InputActionType.Button);
            _brakeAction.AddBinding("<Keyboard>/s");
            _brakeAction.AddBinding("<Gamepad>/leftTrigger");

            // Jump: Space, A button
            _jumpAction = new InputAction("Jump", InputActionType.Button);
            _jumpAction.AddBinding("<Keyboard>/space");
            _jumpAction.AddBinding("<Gamepad>/buttonSouth");

            // Air spin is the left stick X and A/D (TrickController's steer spin) and, in the air,
            // mouse X, as its own action so aiming can leave it out. The mouse's binding is raw:
            // the pixels it moved this frame, made a rate per second by MouseSpin.Rate
            _spinMouseAction = new InputAction("SpinMouse", InputActionType.Value);
            _spinMouseAction.AddBinding("<Mouse>/delta/x");

            // The bumpers and Q/E no longer spin: they carve on the snow and rodeo in the air
            _bumperLeftAction = new InputAction("BumperLeft", InputActionType.Button);
            _bumperLeftAction.AddBinding("<Keyboard>/q");
            _bumperLeftAction.AddBinding("<Gamepad>/leftShoulder");
            _bumperRightAction = new InputAction("BumperRight", InputActionType.Button);
            _bumperRightAction.AddBinding("<Keyboard>/e");
            _bumperRightAction.AddBinding("<Gamepad>/rightShoulder");

            // Grab: 1-4 keys, D-Pad (encoded as Vector2)
            _grabAction = new InputAction("Grab", InputActionType.Value, binding: "<Gamepad>/dpad");
            _grabAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/1")
                .With("Down", "<Keyboard>/4")
                .With("Left", "<Keyboard>/3")
                .With("Right", "<Keyboard>/2");

            // Flip: Vertical axis (W/S when airborne, Left Stick Y)
            _flipAction = new InputAction("Flip", InputActionType.Value);
            _flipAction.AddBinding("<Gamepad>/leftStick/y");
            _flipAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/s")
                .With("Positive", "<Keyboard>/w");

            // Look: the mouse (pixels scaled down to degrees-sized steps) and the right stick
            // (a rate) are separate actions, so a fast flick of the mouse is never read as a stick
            _lookAction = new InputAction("Look", InputActionType.Value);
            _lookAction.AddBinding("<Mouse>/delta").WithProcessor("scaleVector2(x=0.1,y=0.1)");
            _lookStickAction = new InputAction("LookStick", InputActionType.Value);
            _lookStickAction.AddBinding("<Gamepad>/rightStick").WithProcessor("stickDeadzone");

            // Pause: Escape, Start button
            _pauseAction = new InputAction("Pause", InputActionType.Button);
            _pauseAction.AddBinding("<Keyboard>/escape");
            _pauseAction.AddBinding("<Gamepad>/start");

            // Throw: left mouse, F (each a full pull while held). RT is its own value: how far and how
            // long it is pulled charges the throw (ThrowCharge)
            _throwAction = new InputAction("Throw", InputActionType.Button);
            _throwAction.AddBinding("<Mouse>/leftButton");
            _throwAction.AddBinding("<Keyboard>/f");
            _throwPullAction = new InputAction("ThrowPull", InputActionType.Value);
            _throwPullAction.AddBinding("<Gamepad>/rightTrigger");

            // Aim (held): right mouse, Y/Triangle
            _aimAction = new InputAction("Aim", InputActionType.Button);
            _aimAction.AddBinding("<Mouse>/rightButton");
            _aimAction.AddBinding("<Gamepad>/buttonNorth");

            // Crosshair on/off: C, right-stick click
            _crosshairAction = new InputAction("Crosshair", InputActionType.Button);
            _crosshairAction.AddBinding("<Keyboard>/c");
            _crosshairAction.AddBinding("<Gamepad>/rightStickPress");

            // First person / chase view: V, Select
            _viewAction = new InputAction("View", InputActionType.Button);
            _viewAction.AddBinding("<Keyboard>/v");
            _viewAction.AddBinding("<Gamepad>/select");

            // Look back up the slope (held): B, left-stick click
            _lookBackAction = new InputAction("LookBack", InputActionType.Button);
            _lookBackAction.AddBinding("<Keyboard>/b");
            _lookBackAction.AddBinding("<Gamepad>/leftStickPress");
        }

        private void OnEnable()
        {
            _steerAction?.Enable();
            _tuckAction?.Enable();
            _brakeAction?.Enable();
            _jumpAction?.Enable();
            _spinAction?.Enable();
            _spinMouseAction?.Enable();
            _grabAction?.Enable();
            _flipAction?.Enable();
            _lookAction?.Enable();
            _lookStickAction?.Enable();
            _pauseAction?.Enable();
            _throwAction?.Enable();
            _aimAction?.Enable();
            _crosshairAction?.Enable();
            _viewAction?.Enable();
            _lookBackAction?.Enable();
            _tuckButtonAction?.Enable();
            _moveStickAction?.Enable();
            _bumperLeftAction?.Enable();
            _bumperRightAction?.Enable();
            _throwPullAction?.Enable();
        }

        private void OnDisable()
        {
            _steerAction?.Disable();
            _tuckAction?.Disable();
            _brakeAction?.Disable();
            _jumpAction?.Disable();
            _spinAction?.Disable();
            _spinMouseAction?.Disable();
            _grabAction?.Disable();
            _flipAction?.Disable();
            _lookAction?.Disable();
            _lookStickAction?.Disable();
            _pauseAction?.Disable();
            _throwAction?.Disable();
            _aimAction?.Disable();
            _crosshairAction?.Disable();
            _viewAction?.Disable();
            _lookBackAction?.Disable();
            _tuckButtonAction?.Disable();
            _moveStickAction?.Disable();
            _bumperLeftAction?.Disable();
            _bumperRightAction?.Disable();
            _throwPullAction?.Disable();

            // A pull held when the rider was switched off must come back before it throws
            _charge.Reset(true);
            _pull.Reset();
            _pullPeak = 0f;
            _stickForward = _stickBack = false;
            LookBackHeld = false;
            _lookBackStale = true;

            // A press seen just before the player was switched off is not news when it comes back
            ClearPresses();
        }

        private void OnDestroy()
        {
            // Unsubscribe from events
            if (_jumpAction != null)
            {
                _jumpAction.started -= OnJumpStarted;
                _jumpAction.canceled -= OnJumpCanceled;
            }

            if (_pauseAction != null) _pauseAction.started -= OnPauseStarted;
            if (_throwAction != null) _throwAction.started -= OnThrowStarted;
            if (_crosshairAction != null) _crosshairAction.started -= OnCrosshairStarted;
            if (_viewAction != null) _viewAction.started -= OnViewStarted;
            if (_bumperLeftAction != null) _bumperLeftAction.performed -= OnBumperLeft;
            if (_bumperRightAction != null) _bumperRightAction.performed -= OnBumperRight;
            if (_throwPullAction != null) _throwPullAction.performed -= OnThrowPull;

            // Dispose inline actions if we created them
            if (_inputActions == null)
            {
                _steerAction?.Dispose();
                _tuckAction?.Dispose();
                _brakeAction?.Dispose();
                _jumpAction?.Dispose();
                _spinAction?.Dispose();
                _spinMouseAction?.Dispose();
                _grabAction?.Dispose();
                _flipAction?.Dispose();
                _lookAction?.Dispose();
                _lookStickAction?.Dispose();
                _pauseAction?.Dispose();
                _throwAction?.Dispose();
                _aimAction?.Dispose();
                _crosshairAction?.Dispose();
                _viewAction?.Dispose();
                _lookBackAction?.Dispose();
                _tuckButtonAction?.Dispose();
                _moveStickAction?.Dispose();
                _bumperLeftAction?.Dispose();
                _bumperRightAction?.Dispose();
                _throwPullAction?.Dispose();
            }
        }

        private void Update()
        {
            ReadMovementInput();
            ReadJumpInput();
            ReadThrowInput();
            ReadTrickInput();
            ReadCameraInput();
            ReadMenuInput();
            if (_hasTouch) AddTouchCommands();
            ResolveTuck();      // after the touch frame: the touch JUMP held and the touch stick tuck too
        }

        private void LateUpdate()
        {
            ClearPresses();
        }

        /// <summary>
        /// What the on-screen touch controls ask for this frame. TouchControls hands it over each
        /// frame before this reads its actions; it is added to what the keys, mouse and gamepad
        /// say, and dropped at the end of the frame.
        /// </summary>
        public void SetTouchCommands(in TouchCommands commands)
        {
            _touch = commands;
            _hasTouch = true;
        }

        // One-frame button states
        private void ClearPresses()
        {
            _jumpWasPressed = false;
            _jumpWasReleased = false;
            _pauseWasPressed = false;
            _throwWasPressed = false;
            _crosshairWasPressed = false;
            _viewWasPressed = false;
            _bumperLeftWasPressed = _bumperRightWasPressed = false;
            _touch = default;
            _hasTouch = false;
        }

        /// <summary>
        /// Add the touch controls' frame to the keys and gamepad: the stronger steer and spin, a
        /// button held or pressed by either, the touch grab when no key holds one. A flip pushed
        /// on the stick counts as held too, so a lip launch treats it like a held W or S. The
        /// stick's rim hold is a bumper press (no bumper went down this frame) and the stick kept out
        /// a bumper held, for the carve alone (CarveHeld); the touch THROW throws as hard as it was
        /// held long. The touch tuck is read by ResolveTuck.
        /// </summary>
        private void AddTouchCommands()
        {
            TouchCommands touch = _touch;

            float steer = Mathf.Clamp(touch.Steer, -1f, 1f);
            if (Mathf.Abs(steer) > Mathf.Abs(SteerInput)) SteerInput = steer;
            IsBraking |= touch.Brake;

            JumpPressed |= touch.JumpPressed;
            JumpHeld |= touch.JumpHeld;
            JumpReleased |= touch.JumpReleased;

            float spin = Mathf.Clamp(touch.Spin, -1f, 1f);
            if (Mathf.Abs(spin) > Mathf.Abs(SpinInput)) SpinInput = spin;
            if (GrabInput == 0 && touch.Grab >= 1 && touch.Grab <= 4) GrabInput = touch.Grab;
            if (touch.FlipForward)
            {
                FlipForward = FlipForwardHeld = true;
                if (FlipAxis < 1f) FlipAxis = 1f;
            }
            if (touch.FlipBackward)
            {
                FlipBackward = FlipBackwardHeld = true;
                if (FlipAxis > -1f) FlipAxis = -1f;
            }
            if (BumperPressed == 0 && touch.CarvePressed != 0) BumperPressed = touch.CarvePressed > 0 ? 1 : -1;
            if (CarveHeld == 0) CarveHeld = touch.CarveHeld;

            if (touch.ThrowPressed)
            {
                ThrowPressed = ThrowStarted = true;
                ThrowStrength = Mathf.Clamp01(touch.ThrowStrength);
            }
            if (touch.ThrowHeld)
            {
                ThrowHeld = true;
                PelletStrength = 1f;
            }
            ThrowCharging |= touch.ThrowCharging;
            AimHeld |= touch.AimHeld;
            ViewToggled |= touch.ViewToggled;

            TouchLook = new Vector2(touch.LookYaw, touch.LookPitch);
            TouchLooking = touch.Looking;
        }

        // Input action callbacks
        private void OnJumpStarted(InputAction.CallbackContext ctx) => _jumpWasPressed = true;
        private void OnJumpCanceled(InputAction.CallbackContext ctx) => _jumpWasReleased = true;
        private void OnPauseStarted(InputAction.CallbackContext ctx) => _pauseWasPressed = true;
        private void OnCrosshairStarted(InputAction.CallbackContext ctx) => _crosshairWasPressed = true;
        private void OnViewStarted(InputAction.CallbackContext ctx) => _viewWasPressed = true;
        private void OnBumperLeft(InputAction.CallbackContext ctx) => _bumperLeftWasPressed = true;
        private void OnBumperRight(InputAction.CallbackContext ctx) => _bumperRightWasPressed = true;

        // A value action reports every change: keep the highest pull between two frames, so a
        // flick that comes and goes between them still counts
        private void OnThrowPull(InputAction.CallbackContext ctx) => _pullPeak = Mathf.Max(_pullPeak, ctx.ReadValue<float>());

        private void OnThrowStarted(InputAction.CallbackContext ctx)
        {
            // On the touch controls, a mouse click is most likely the browser's copy of a tap
            if (ControlScheme.Touch && IsMouse(ctx.control)) return;
            _throwWasPressed = true;
        }

        private void ReadMovementInput()
        {
            SteerInput = _steerAction?.ReadValue<float>() ?? 0f;

            // The stick tucks forward and brakes back only near straight, so a hard carve with the
            // thumb a little forward or back of sideways does neither
            Vector2 stick = _moveStickAction?.ReadValue<Vector2>() ?? Vector2.zero;
            _stickForward = ControlRules.StickHold(_stickForward, stick.y, stick.x);
            _stickBack = ControlRules.StickHold(_stickBack, -stick.y, stick.x);

            _tuckForward = (_tuckAction?.IsPressed() ?? false) || _stickForward;
            _tuckButton = _tuckButtonAction?.IsPressed() ?? false;
            IsBraking = (_brakeAction?.IsPressed() ?? false) || _stickBack;
        }

        /// <summary>Tuck from every source, once the touch frame is in (the touch JUMP held counts as jump held).</summary>
        private void ResolveTuck()
        {
            TuckSources = ControlRules.Tuck(_tuckForward, _tuckButton, JumpHeld, _hasTouch && _touch.Tuck);
            IsTucking = TuckSources != TuckSource.None;
        }

        private void ReadJumpInput()
        {
            JumpPressed = _jumpWasPressed;
            JumpHeld = _jumpAction?.IsPressed() ?? false;
            JumpReleased = _jumpWasReleased;
        }

        /// <summary>
        /// The throw: F, the left mouse button and RT charge a snowball while held and let it go when
        /// let go (ThrowCharge: a key is a full pull); RT holds the pellets on past its pellet line.
        /// </summary>
        private void ReadThrowInput()
        {
            float now = _throwPullAction?.ReadValue<float>() ?? 0f;
            if (float.IsNaN(now)) now = 0f;
            float pull = Mathf.Max(now, _pullPeak);
            _pullPeak = 0f;
            ThrowPull = Mathf.Clamp01(now);

            // A key pressed and let go between two frames still counts as down for this one
            bool keyHeld = IsHeld(_throwAction);
            bool keyDown = _throwWasPressed || keyHeld;

            bool goes = false;
            float strength = 1f;
            if (Time.deltaTime > 0f)
            {
                goes = _charge.Step(keyDown ? 1f : pull, Time.deltaTime, out strength);
                _pull.Step(pull);
            }
            else
            {
                _charge.Reset(true);    // paused: whatever is held through the pause must come back first
                _pull.Reset();
            }

            ThrowPressed = goes;
            ThrowStrength = goes ? strength : 1f;
            ThrowStarted = _throwWasPressed;
            ThrowCharging = _charge.Charging;
            ThrowHeld = keyHeld || _pull.PelletsHeld;
            PelletStrength = !keyDown && _pull.PelletsHeld ? TriggerPull.Strength(ThrowPull) : 1f;

            AimHeld = IsHeld(_aimAction);
            CrosshairToggled = _crosshairWasPressed;
            ViewToggled = _viewWasPressed;
            ReadLookBack();
        }

        private void ReadLookBack()
        {
            bool held = !ControlScheme.Touch && IsHeld(_lookBackAction);
            GameManager game = GameManager.Instance;
            bool riding = game == null || game.CurrentState == GameState.Playing;
            _lookBackStale = held && (_lookBackStale || !riding);
            LookBackHeld = held && !_lookBackStale;
        }

        /// <summary>
        /// Whether a button action is held down. On the touch controls the mouse is left out:
        /// browsers make mouse clicks out of taps, and a tap on a button must not also throw or aim.
        /// </summary>
        private static bool IsHeld(InputAction action)
        {
            if (action == null) return false;
            if (!ControlScheme.Touch) return action.IsPressed();

            var controls = action.controls;
            for (int i = 0; i < controls.Count; i++)
            {
                if (controls[i] is ButtonControl button && button.isPressed && !IsMouse(button)) return true;
            }
            return false;
        }

        private void ReadTrickInput()
        {
            ReadSpin();

            // Grab input: Convert D-Pad Vector2 to grab index
            Vector2 grabVec = _grabAction?.ReadValue<Vector2>() ?? Vector2.zero;
            GrabInput = 0;
            if (grabVec.y > 0.5f) GrabInput = 1;      // Up = Nose
            else if (grabVec.x > 0.5f) GrabInput = 2; // Right = Indy
            else if (grabVec.x < -0.5f) GrabInput = 3; // Left = Melon
            else if (grabVec.y < -0.5f) GrabInput = 4; // Down = Stalefish

            // Flip: the raw axis for TrickController (which guards a push held from the take-off)
            float flipValue = _flipAction?.ReadValue<float>() ?? 0f;
            FlipAxis = float.IsNaN(flipValue) ? 0f : Mathf.Clamp(flipValue, -1f, 1f);
            FlipForward = FlipAxis > ControlRules.FlipPush;
            FlipBackward = FlipAxis < -ControlRules.FlipPush;
            ReadFlipKeysHeld();

            // The bumpers, each read on its own: a deep carve on the snow, a rodeo in the air
            EdgeLeftHeld = _bumperLeftAction?.IsPressed() ?? false;
            EdgeRightHeld = _bumperRightAction?.IsPressed() ?? false;
            BumperPressed = ControlRules.BumperPressed(_bumperLeftWasPressed, _bumperRightWasPressed);
            if (BumperPressed != 0) _lastBumper = BumperPressed;
            BumperHeld = ControlRules.BumperHeld(EdgeLeftHeld, EdgeRightHeld, _lastBumper);
            CarveHeld = BumperHeld;
        }

        private float _spinCarried;     // mouse pixels past a frame's full speed, for the next (MouseSpin.Take)

        /// <summary>
        /// Spin from the mouse in the air (MouseSpinning), as a rate per second (MouseSpin.Take); on
        /// the ground it only looks. An asset's Spin action, if it has one, is still read, and the
        /// mouse wins when it is pushed harder (as one action with both bindings would).
        /// While aiming the mouse only aims: sweeping the crosshair across the sky in the air must
        /// not spin the rider (and the aim) round with it. On the touch controls the mouse does not
        /// spin at all (taps can arrive as mouse movement too).
        /// </summary>
        private void ReadSpin()
        {
            float spin = _spinAction?.ReadValue<float>() ?? 0f;
            MouseSpinning = MouseSpin.Spins(AirborneForTricks, AimHeld, ControlScheme.Touch);

            if (_spinMouseAction != null)
            {
                if (!MouseSpinning) _spinCarried = 0f;
                float mouse = MouseSpinning ? MouseSpin.Take(ref _spinCarried, HandPixels(_spinMouseAction.ReadValue<float>()), Time.deltaTime) : 0f;
                if (Mathf.Abs(mouse) > Mathf.Abs(spin)) spin = mouse;
            }
            else if (!MouseSpinning && IsFromMouse(_spinAction))
            {
                // An asset with the mouse bound on Spin itself: it spins only in the air
                spin = 0f;
            }

            SpinInput = spin;
        }

        /// <summary>
        /// The keyboard flip axis is a composite that reads 0 with both of its keys down, so check
        /// the keys bound to its positive and negative parts one by one. The stick needs no help:
        /// it already shows up in FlipForward/FlipBackward.
        /// </summary>
        private void ReadFlipKeysHeld()
        {
            FlipForwardHeld = FlipForward;
            FlipBackwardHeld = FlipBackward;
            if (_flipAction == null) return;

            var controls = _flipAction.controls;
            for (int i = 0; i < controls.Count; i++)
            {
                if (!(controls[i] is ButtonControl key) || !key.isPressed) continue;

                int bindingIndex = _flipAction.GetBindingIndexForControl(key);
                if (bindingIndex < 0) continue;

                string part = _flipAction.bindings[bindingIndex].name;
                if (string.Equals(part, "positive", System.StringComparison.OrdinalIgnoreCase)) FlipForwardHeld = true;
                else if (string.Equals(part, "negative", System.StringComparison.OrdinalIgnoreCase)) FlipBackwardHeld = true;
            }
        }

        private void ReadCameraInput()
        {
            Vector2 look = _lookAction?.ReadValue<Vector2>() ?? Vector2.zero;

            // On the touch controls only a finger turns the view, never the mouse (TouchLook)
            Vector2 mouse = ControlScheme.Touch ? Vector2.zero : new Vector2(HandPixels(look.x), HandPixels(look.y));

            // While mouse X spins the rider it does not also turn the view (ReadTrickInput ran first)
            if (MouseSpinning) mouse.x = 0f;

            if (_lookStickAction != null)
            {
                MouseLook = mouse;
                StickLook = _lookStickAction.ReadValue<Vector2>();
            }
            else if (IsFromMouse(_lookAction))
            {
                // An asset with the mouse and the stick on one Look action: sort by the device
                MouseLook = mouse;
                StickLook = Vector2.zero;
            }
            else
            {
                MouseLook = Vector2.zero;
                StickLook = Vector2.ClampMagnitude(look, 1f);
            }

            LookInput = MouseLook + StickLook;
            TouchLook = Vector2.zero;
            TouchLooking = false;
        }

        private static float HandPixels(float moved) => MouseTravel.Undrawn(moved, WebPage.DrawingRatio);

        private static bool IsFromMouse(InputAction action)
        {
            return IsMouse(action?.activeControl);
        }

        private static bool IsMouse(InputControl control)
        {
            return control != null && control.device is Mouse;
        }

        private void ReadMenuInput()
        {
            PausePressed = _pauseWasPressed;
        }
    }
}
