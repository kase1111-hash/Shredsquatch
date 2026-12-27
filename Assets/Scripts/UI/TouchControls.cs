using System.Collections.Generic;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Throwing;
using Shredsquatch.Tricks;
using Shredsquatch.UI.Layout;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using ETouchPhase = UnityEngine.InputSystem.TouchPhase;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The on-screen touch controls at work. Every frame it reads the fingers on the screen,
    /// works out whether the player is using touch (a finger on the screen turns it on; a key,
    /// a gamepad or a real mouse click turns it off), hands the fingers to TouchPad, which holds
    /// the rules, passes what that asks for to the rider's PlayerInput, and tells TouchOverlay
    /// what to draw. The controls only take fingers while a run is being ridden with no menu up,
    /// and during the 3, 2, 1 before one goes on: thumbs that are down by then steer from its first frame.
    /// </summary>
    // Before PlayerInput (-100), which adds this frame's touch to the keys and the gamepad
    [DefaultExecutionOrder(-110)]
    [DisallowMultipleComponent]
    public sealed class TouchControls : MonoBehaviour
    {
        public static TouchControls Instance { get; private set; }

        // Browsers make mouse clicks out of taps, a moment after the finger lifts: only a mouse
        // button pressed this long after the last finger left the screen is a real mouse
        private const float MouseAfterTouchSeconds = 1f;

        // How often to look for the rider again while there is none (it can appear after this)
        private const float PlayerLookupSeconds = 0.5f;

        // Fingers from the old input manager get ids well away from the Input System's own
        private const int LegacyIdBase = 1 << 20;

        private enum Phase
        {
            Down,
            Move,
            Up
        }

        /// <summary>One finger as this frame reports it, in canvas units.</summary>
        private struct Contact
        {
            public int Id;
            public Phase Phase;
            public float X, Y;
        }

        private readonly TouchPad _pad = new TouchPad();
        private readonly List<Contact> _contacts = new List<Contact>(10);

        // The fingers the pad has been told are down, and where each was last seen
        private readonly Dictionary<int, Vector2> _down = new Dictionary<int, Vector2>();
        private readonly List<int> _gone = new List<int>(10);

        private readonly UiRect[] _buttons = new UiRect[TouchLayout.Buttons.Length];

        private TouchOverlay _overlay;
        private bool _holdsEnhancedTouch;

        // The rider's parts, found once they exist
        private PlayerInput _input;
        private TrickController _tricks;
        private RailGrindController _grind;
        private SnowboardPhysics _physics;
        private float _nextPlayerLookup;

        // The screen the layout was last worked out for, and its canvas
        private int _screenWidth;
        private int _screenHeight;
        private float _scale = 1f;
        private UiFormat _format;

        // The frame before was one of the count before a ride goes on
        private bool _wasCounting;

        // When a finger was last on the screen (unscaled seconds)
        private float _lastTouchTime = float.NegativeInfinity;

        /// <summary>True while the controls take fingers this frame: touch in use, riding, no menu up.</summary>
        public bool Active { get; private set; }

        // With domain reload off in the editor, statics outlive the objects that set them
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        #region Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // A second set would hand the rider every finger twice
                enabled = false;
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            _holdsEnhancedTouch = true;
        }

        private void OnDisable()
        {
            if (_holdsEnhancedTouch && EnhancedTouchSupport.enabled) EnhancedTouchSupport.Disable();
            _holdsEnhancedTouch = false;

            // Fingers on the screen now are ignored until they lift, as when the controls go off
            _pad.Forget();
            Active = false;
            if (_overlay != null) _overlay.Show(false);
        }

        private void Start()
        {
            // A phone or a tablet starts on the touch controls; anything else at its first touch
            if (WebPage.TouchFirst) ControlScheme.SetTouch(true);

            _overlay = TouchOverlay.Create(transform);
            _overlay.Show(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            // The overlay hangs under this object and goes with it; one placed elsewhere goes too
            if (_overlay != null && !_overlay.transform.IsChildOf(transform)) Destroy(_overlay.gameObject);
        }

        private void Update()
        {
            float now = Time.unscaledTime;

            UpdateLayout();
            ReadContacts();

            // The finger that turns touch on already counts: on a phone it is the player's first
            // touch of the ride, and it should steer or jump like any other
            if (_contacts.Count > 0) _lastTouchTime = now;
            if (FingerLanded()) ControlScheme.SetTouch(true);
            else if (ControlScheme.Touch && OtherControlsUsed(now)) ControlScheme.SetTouch(false);

            FindPlayer(now);

            bool active = ControlScheme.Touch && Riding();
            bool counting = ControlScheme.Touch && !active && GameFlowUI.Instance != null && GameFlowUI.Instance.IsCountingIn;
            bool airborne = _tricks != null && _tricks.FullSpinAir && !(_grind != null && _grind.IsGrinding);   // a mogul hop still steers
            ProjectileThrower thrower = ProjectileThrower.Local;
            bool pellets = thrower != null && thrower.UsesPellets;

            // Going off forgets every finger, so nothing held carries over into a menu
            _pad.SetContext(active || counting, airborne, pellets, _tricks != null && _tricks.JumpWasLetGo,
                _tricks != null && _tricks.JumpWasOffRail);
            FeedPad();
            // While a deep carve is on, the stick out at the far rim is steering out of it
            bool deepCarving = _physics != null && _physics.DeepCarving;
            // Off open snow (a short pop, a grind), or while it is counted, a carve could not start, so the rim hold waits
            bool offSnow = counting || (_physics != null && (!_physics.IsGrounded || _physics.CurrentGrindSurface != null))
                || (_grind != null && _grind.IsGrinding);
            TouchCommands commands = _pad.Step(Time.unscaledDeltaTime, deepCarving, offSnow);
            Active = active;

            if (active)
            {
                if (_wasCounting)
                {
                    // A button held since the count is pressed as the ride goes on: nobody heard it go down
                    commands.JumpPressed |= commands.JumpHeld;
                    commands.ThrowPressed |= commands.ThrowHeld;
                }
                if (_input != null) _input.SetTouchCommands(in commands);
            }
            _wasCounting = counting;
            if ((active || counting) && _pad.PauseTapped) ControlScheme.RequestPause();

            DrawOverlay(active || counting);
        }

        #endregion

        #region Fingers

        /// <summary>
        /// Work out the canvas for the screen and place the controls on it, whenever the screen
        /// changes size (a phone turned round, a window resized). Touches come in pixels; the
        /// layout is in canvas units, pixels over the canvas's scale.
        /// </summary>
        private void UpdateLayout()
        {
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0) return;
            if (width == _screenWidth && height == _screenHeight) return;

            _screenWidth = width;
            _screenHeight = height;
            UiLayoutSolver.CanvasSize(width, height, out float canvasWidth, out float canvasHeight, out float scale);
            _scale = scale > 0f ? scale : 1f;
            _format = UiFormats.For(canvasWidth, canvasHeight);

            Dictionary<string, UiRect> rects = UiLayoutSolver.Solve(TouchLayout.Build(_format), canvasWidth, canvasHeight);
            rects.TryGetValue(TouchLayout.StickZone, out UiRect zone);
            rects.TryGetValue(TouchLayout.StickHome, out UiRect home);
            for (int i = 0; i < _buttons.Length; i++)
            {
                rects.TryGetValue(TouchLayout.Buttons[i], out _buttons[i]);
            }

            _pad.SetLayout(zone, home, _buttons, TouchLayout.StickRadius);
        }

        /// <summary>
        /// This frame's fingers, from the Input System's touchscreen; from the old input manager
        /// only when the Input System has no touchscreen at all.
        /// </summary>
        private void ReadContacts()
        {
            _contacts.Clear();
            float toUnits = 1f / _scale;

            if (Touchscreen.current != null)
            {
                // A test fixture resetting the Input System switches enhanced touch off behind us
                if (!EnhancedTouchSupport.enabled)
                {
                    EnhancedTouchSupport.Enable();
                    _holdsEnhancedTouch = true;
                }

                var touches = ETouch.activeTouches;
                for (int i = 0; i < touches.Count; i++)
                {
                    ETouch touch = touches[i];
                    Vector2 position = touch.screenPosition;
                    Add(touch.touchId, ToPhase(touch.phase), position.x * toUnits, position.y * toUnits);
                }
                return;
            }

#if ENABLE_LEGACY_INPUT_MANAGER
            int count = UnityEngine.Input.touchCount;
            for (int i = 0; i < count; i++)
            {
                UnityEngine.Touch touch = UnityEngine.Input.GetTouch(i);
                int id = LegacyIdBase + touch.fingerId;
                float x = touch.position.x * toUnits;
                float y = touch.position.y * toUnits;

                // A tap the old manager reports only as it ends still lands before it lifts
                if (touch.phase == UnityEngine.TouchPhase.Ended && !_down.ContainsKey(id)) Add(id, Phase.Down, x, y);
                Add(id, ToPhase(touch.phase), x, y);
            }
#endif
        }

        private void Add(int id, Phase phase, float x, float y)
        {
            _contacts.Add(new Contact { Id = id, Phase = phase, X = x, Y = y });
        }

        private static Phase ToPhase(ETouchPhase phase)
        {
            switch (phase)
            {
                case ETouchPhase.Began: return Phase.Down;
                case ETouchPhase.Ended:
                case ETouchPhase.Canceled: return Phase.Up;
                default: return Phase.Move;     // Moved and Stationary (a live touch is never None)
            }
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private static Phase ToPhase(UnityEngine.TouchPhase phase)
        {
            switch (phase)
            {
                case UnityEngine.TouchPhase.Began: return Phase.Down;
                case UnityEngine.TouchPhase.Ended:
                case UnityEngine.TouchPhase.Canceled: return Phase.Up;
                default: return Phase.Move;
            }
        }
#endif

        /// <summary>A finger went down this frame, or one is on the screen that we had not seen land.</summary>
        private bool FingerLanded()
        {
            for (int i = 0; i < _contacts.Count; i++)
            {
                Contact contact = _contacts[i];
                if (contact.Phase == Phase.Down) return true;
                if (contact.Phase == Phase.Move && !_down.ContainsKey(contact.Id)) return true;
            }
            return false;
        }

        /// <summary>Tell the pad what each finger did this frame.</summary>
        private void FeedPad()
        {
            for (int i = 0; i < _contacts.Count; i++)
            {
                Contact contact = _contacts[i];
                bool known = _down.ContainsKey(contact.Id);

                switch (contact.Phase)
                {
                    case Phase.Down:
                        _pad.FingerDown(contact.Id, contact.X, contact.Y);
                        _down[contact.Id] = new Vector2(contact.X, contact.Y);
                        break;

                    case Phase.Move:
                        // A finger already down when we started looking lands now
                        if (known) _pad.FingerMove(contact.Id, contact.X, contact.Y);
                        else _pad.FingerDown(contact.Id, contact.X, contact.Y);
                        _down[contact.Id] = new Vector2(contact.X, contact.Y);
                        break;

                    default:
                        // The end of a touch we never saw begin has nothing to let go of
                        if (!known) break;
                        _pad.FingerUp(contact.Id, contact.X, contact.Y);
                        _down.Remove(contact.Id);
                        break;
                }
            }

            // A finger that disappeared without ending (the touchscreen came or went) is let go
            // where it was last seen
            _gone.Clear();
            foreach (KeyValuePair<int, Vector2> finger in _down)
            {
                if (!Listed(finger.Key)) _gone.Add(finger.Key);
            }

            for (int i = 0; i < _gone.Count; i++)
            {
                Vector2 last = _down[_gone[i]];
                _pad.FingerUp(_gone[i], last.x, last.y);
                _down.Remove(_gone[i]);
            }
        }

        private bool Listed(int id)
        {
            for (int i = 0; i < _contacts.Count; i++)
            {
                if (_contacts[i].Id == id) return true;
            }
            return false;
        }

        #endregion

        #region Control scheme

        /// <summary>
        /// The player picked up something other than the screen this frame: a key, a gamepad, or
        /// a mouse button long enough after the last touch to be a real mouse.
        /// </summary>
        private bool OtherControlsUsed(float now)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) return true;

            var gamepads = Gamepad.all;
            for (int i = 0; i < gamepads.Count; i++)
            {
                if (GamepadUsed(gamepads[i])) return true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && now - _lastTouchTime > MouseAfterTouchSeconds)
            {
                return Pressed(mouse.leftButton) || Pressed(mouse.rightButton) || Pressed(mouse.middleButton);
            }

            return false;
        }

        /// <summary>
        /// A gamepad button went down this frame, or a stick was pushed past half way (its
        /// direction buttons press there). Only the moment it happens counts, so a stick resting
        /// a little off centre never turns the touch controls off.
        /// </summary>
        private static bool GamepadUsed(Gamepad pad)
        {
            if (pad == null) return false;

            return Pressed(pad.buttonSouth) || Pressed(pad.buttonEast) || Pressed(pad.buttonWest) || Pressed(pad.buttonNorth)
                || Pressed(pad.startButton) || Pressed(pad.selectButton)
                || Pressed(pad.leftShoulder) || Pressed(pad.rightShoulder)
                || Pressed(pad.leftTrigger) || Pressed(pad.rightTrigger)
                || DpadPressed(pad.dpad) || StickPushed(pad.leftStick) || StickPushed(pad.rightStick);
        }

        private static bool DpadPressed(DpadControl dpad)
        {
            return dpad != null && (Pressed(dpad.up) || Pressed(dpad.down) || Pressed(dpad.left) || Pressed(dpad.right));
        }

        private static bool StickPushed(StickControl stick)
        {
            return stick != null && (Pressed(stick.up) || Pressed(stick.down) || Pressed(stick.left) || Pressed(stick.right));
        }

        private static bool Pressed(ButtonControl button)
        {
            return button != null && button.wasPressedThisFrame;
        }

        #endregion

        #region Game

        /// <summary>A run is being ridden with no menu over it (always, with no game manager: a test scene).</summary>
        private static bool Riding()
        {
            GameManager game = GameManager.Instance;
            if (game != null && game.CurrentState != GameState.Playing) return false;

            GameFlowUI menus = GameFlowUI.Instance;
            return menus == null || !menus.IsMenuUp;
        }

        /// <summary>Find the rider's input, tricks and jump once the rider exists (and again if it is replaced).</summary>
        private void FindPlayer(float now)
        {
            if (_input != null || now < _nextPlayerLookup) return;
            _nextPlayerLookup = now + PlayerLookupSeconds;

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                ProjectileThrower thrower = ProjectileThrower.Local;
                if (thrower != null) player = thrower.gameObject;
            }
            if (player == null) return;

            _input = player.GetComponentInChildren<PlayerInput>(true);
            _tricks = player.GetComponentInChildren<TrickController>(true);
            _grind = player.GetComponentInChildren<RailGrindController>(true);
            _physics = player.GetComponentInChildren<SnowboardPhysics>(true);
        }

        private void DrawOverlay(bool active)
        {
            if (_overlay == null) return;

            _overlay.Show(active);
            if (!active) return;

            TouchPadView view = _pad.View;
            _overlay.Render(in view, _format);
        }

        #endregion
    }
}
