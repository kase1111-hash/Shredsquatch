using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using Shredsquatch.Core;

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

        // Whether the rider is in a full spin air (a launch, or air past SpinRules.SteerAirGrace), for the mouse's spin (MouseSpinning)
        private Shredsquatch.Tricks.TrickController _tricks;
        private SnowboardPhysics _physics;

        // Movement
        public float SteerInput { get; private set; }      // -1 to 1
        public bool IsTucking { get; private set; }
        public bool IsBraking { get; private set; }

        // Jump
        public bool JumpPressed { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool JumpReleased { get; private set; }

        // Tricks
        /// <summary>
        /// Spin, -1 to 1: Q/E and the bumpers, and only while MouseSpinning mouse X as a rate per second
        /// (MouseSpin.Rate), whichever is pushed harder.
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
        public bool FlipForward { get; private set; }
        public bool FlipBackward { get; private set; }
        // Held flip controls, even when W and S are both down and the axis cancels out to 0
        public bool FlipForwardHeld { get; private set; }
        public bool FlipBackwardHeld { get; private set; }

        /// <summary>
        /// Every source making the rider tuck this frame (ControlRules.Tuck): W or the left stick
        /// forward, X held, jump held (Space, A, touch JUMP), the touch stick up. Not read from the
        /// devices yet: None.
        /// </summary>
        public TuckSource TuckSources { get; private set; }

        /// <summary>
        /// The flip axis, -1 (back) to 1 (forward), raw: the stronger of the left stick Y and W/S, or
        /// +1/-1 while the touch stick flips (TouchCommands.FlipForward/FlipBackward). No threshold
        /// and no take-off guard; TrickController applies both (FlipRules). Not read yet: 0.
        /// </summary>
        public float FlipAxis { get; private set; }

        /// <summary>Q or LB held. Each side is read on its own, so both can be true. False on the touch controls (no rodeo on touch). Not read yet: false.</summary>
        public bool EdgeLeftHeld { get; private set; }

        /// <summary>E or RB held. As EdgeLeftHeld. Not read yet: false.</summary>
        public bool EdgeRightHeld { get; private set; }

        /// <summary>The bumper held, -1 left, 1 right, 0 none; with both held, the one pressed last (ControlRules.BumperHeld). Not read yet: 0.</summary>
        public int BumperHeld { get; private set; }

        /// <summary>
        /// -1 or 1 on the frame a bumper (Q/LB, E/RB) went down, or the touch stick's rim hold fired
        /// (TouchCommands.CarvePressed); 0 otherwise, or with both bumpers down in one frame. On the
        /// snow, SnowboardPhysics latches a deep carve on it; in the air nothing reads it. One frame
        /// only. Not read yet: 0.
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
        /// <summary>Throw (left mouse, F, gamepad X/Square) went down this frame.</summary>
        public bool ThrowPressed { get; private set; }

        /// <summary>Throw is held down (toy pellets keep firing).</summary>
        public bool ThrowHeld { get; private set; }

        /// <summary>How far RT is pulled this frame, 0-1 (raw, for a HUD meter if wanted). Not read yet: 0.</summary>
        public float ThrowPull { get; private set; }

        /// <summary>True when this frame's ThrowPressed came from RT alone (not a key, the mouse or touch). ProjectileThrower ignores it for pellets, which RT fires by holding. Not read yet: false.</summary>
        public bool ThrowFromTrigger { get; private set; }

        /// <summary>
        /// How hard this frame's throw goes, 0-1 (ThrowTuning.SpeedShare turns it into a speed): 1 for
        /// a key, the mouse or touch; the pull's strength when RT let a throw go (TriggerPull); while
        /// RT alone holds pellets, TriggerPull.Strength of the current pull; 1 otherwise. Not read
        /// yet: 1.
        /// </summary>
        public float ThrowStrength { get; private set; } = 1f;

        /// <summary>Aim (right mouse, gamepad Y/Triangle) is held down.</summary>
        public bool AimHeld { get; private set; }

        /// <summary>The crosshair key (C, right-stick click) went down this frame.</summary>
        public bool CrosshairToggled { get; private set; }

        /// <summary>The view key (V, gamepad Select) went down this frame.</summary>
        public bool ViewToggled { get; private set; }

        // Menu
        public bool PausePressed { get; private set; }

        // Frame state tracking for button events
        private bool _jumpWasPressed;
        private bool _jumpWasReleased;
        private bool _pauseWasPressed;
        private bool _throwWasPressed;
        private bool _crosshairWasPressed;
        private bool _viewWasPressed;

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

            // Tuck: W, Right Trigger
            _tuckAction = new InputAction("Tuck", InputActionType.Button);
            _tuckAction.AddBinding("<Keyboard>/w");
            _tuckAction.AddBinding("<Gamepad>/rightTrigger");

            // Brake: S, Left Trigger
            _brakeAction = new InputAction("Brake", InputActionType.Button);
            _brakeAction.AddBinding("<Keyboard>/s");
            _brakeAction.AddBinding("<Gamepad>/leftTrigger");

            // Jump: Space, A button
            _jumpAction = new InputAction("Jump", InputActionType.Button);
            _jumpAction.AddBinding("<Keyboard>/space");
            _jumpAction.AddBinding("<Gamepad>/buttonSouth");

            // Spin: Q/E, Bumpers; Mouse X as its own action so aiming can leave it out. The mouse's
            // binding is raw: the pixels it moved this frame, made a rate per second by MouseSpin.Rate
            _spinAction = new InputAction("Spin", InputActionType.Value);
            _spinAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/q")
                .With("Positive", "<Keyboard>/e");
            _spinAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Gamepad>/leftShoulder")
                .With("Positive", "<Gamepad>/rightShoulder");
            _spinMouseAction = new InputAction("SpinMouse", InputActionType.Value);
            _spinMouseAction.AddBinding("<Mouse>/delta/x");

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

            // Throw: left mouse, F, X/Square
            _throwAction = new InputAction("Throw", InputActionType.Button);
            _throwAction.AddBinding("<Mouse>/leftButton");
            _throwAction.AddBinding("<Keyboard>/f");
            _throwAction.AddBinding("<Gamepad>/buttonWest");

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
            _touch = default;
            _hasTouch = false;
        }

        /// <summary>
        /// Add the touch controls' frame to the keys and gamepad: the stronger steer and spin, a
        /// button held or pressed by either, the touch grab when no key holds one. A flip pushed
        /// on the stick counts as held too, so a lip launch treats it like a held W or S.
        /// </summary>
        private void AddTouchCommands()
        {
            TouchCommands touch = _touch;

            float steer = Mathf.Clamp(touch.Steer, -1f, 1f);
            if (Mathf.Abs(steer) > Mathf.Abs(SteerInput)) SteerInput = steer;
            IsTucking |= touch.Tuck;
            IsBraking |= touch.Brake;

            JumpPressed |= touch.JumpPressed;
            JumpHeld |= touch.JumpHeld;
            JumpReleased |= touch.JumpReleased;

            float spin = Mathf.Clamp(touch.Spin, -1f, 1f);
            if (Mathf.Abs(spin) > Mathf.Abs(SpinInput)) SpinInput = spin;
            if (GrabInput == 0 && touch.Grab >= 1 && touch.Grab <= 4) GrabInput = touch.Grab;
            if (touch.FlipForward) FlipForward = FlipForwardHeld = true;
            if (touch.FlipBackward) FlipBackward = FlipBackwardHeld = true;

            ThrowPressed |= touch.ThrowPressed;
            ThrowHeld |= touch.ThrowHeld;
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

        private void OnThrowStarted(InputAction.CallbackContext ctx)
        {
            // On the touch controls, a mouse click is most likely the browser's copy of a tap
            if (ControlScheme.Touch && IsMouse(ctx.control)) return;
            _throwWasPressed = true;
        }

        private void ReadMovementInput()
        {
            SteerInput = _steerAction?.ReadValue<float>() ?? 0f;
            IsTucking = _tuckAction?.IsPressed() ?? false;
            IsBraking = _brakeAction?.IsPressed() ?? false;
        }

        private void ReadJumpInput()
        {
            JumpPressed = _jumpWasPressed;
            JumpHeld = _jumpAction?.IsPressed() ?? false;
            JumpReleased = _jumpWasReleased;
        }

        private void ReadThrowInput()
        {
            ThrowPressed = _throwWasPressed;
            ThrowHeld = IsHeld(_throwAction);
            AimHeld = IsHeld(_aimAction);
            CrosshairToggled = _crosshairWasPressed;
            ViewToggled = _viewWasPressed;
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

            // Flip input
            float flipValue = _flipAction?.ReadValue<float>() ?? 0f;
            FlipForward = flipValue > 0.5f;
            FlipBackward = flipValue < -0.5f;
            ReadFlipKeysHeld();
        }

        /// <summary>
        /// Spin from the keys and bumpers, or from the mouse when it is pushed harder (as one action
        /// with both bindings would). The mouse spins only in the air (MouseSpinning), as a rate per
        /// second (MouseSpin.Rate), and on the ground it only looks, so moving it is never "used Q/E".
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
                float mouse = MouseSpinning ? MouseSpin.Rate(_spinMouseAction.ReadValue<float>(), Time.deltaTime) : 0f;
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
            Vector2 mouse = ControlScheme.Touch ? Vector2.zero : look;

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
