using System;
using System.Collections.Generic;
using Shredsquatch.Player;
using Shredsquatch.Throwing;
using Shredsquatch.Tricks;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>What a finger landing somewhere on the screen takes hold of.</summary>
    public enum TouchTarget
    {
        /// <summary>Anywhere that is not a control: the finger turns the view.</summary>
        Look,
        Stick,
        Jump,
        Grab,
        Throw,
        View,
        Pause
    }

    /// <summary>
    /// The rules of the on-screen touch controls: which control a finger lands on, the steering
    /// stick under the left thumb, the buttons, and dragging the view round. TouchControls feeds
    /// it the fingers every frame, in reference units on the canvas (origin bottom-left, Y up),
    /// and hands what Step returns to the rider's PlayerInput. Engine-free, so every rule is
    /// tested without a phone.
    /// </summary>
    public sealed class TouchPad
    {
        // The stick, as a share of its radius: pushed less than DeadZone does nothing, and from
        // FullLock on it is full lock, so a thumb comfortably short of the rim holds the carve
        // boost (it needs |steer| of 0.68 or more)
        public const float DeadZone = 0.12f;
        public const float FullLock = 0.62f;

        // Up tucks and down brakes. Each lets go a little inside where it came on, so a thumb
        // resting near the line does not flicker between riding and tucking.
        public const float TuckOn = 0.45f;
        public const float TuckOff = 0.35f;
        public const float BrakeOn = 0.45f;
        public const float BrakeOff = 0.35f;

        // In the air, up and down flip the rider, as W and S do
        public const float FlipPush = 0.5f;

        // Steering or tucking into a kicker must not start a spin or a flip by itself: an axis
        // already pushed past TakeOffPush as the rider leaves the ground does nothing in the air
        // until it comes back inside TakeOffRelease (or the thumb lifts). One pushed together with the
        // finger coming off JUMP is meant for the air and works at once (PressClock)
        public const float TakeOffPush = 0.3f;
        public const float TakeOffRelease = 0.25f;

        // On the snow, the stick held out sideways at the rim (CarveRim of the radius, well past
        // full lock, so an ordinary hard steer short of it does not count) for CarveHold seconds
        // starts a deep carve that way, as a bumper press does. It counts once: the thumb has to
        // come back inside CarveRelease (or lift) before it can start another, and a thumb still
        // out at the rim when the board lands, or while a deep carve is on, has to come back in
        // first too (so steering out to the far rim ends a carve rather than starting another).
        // The carve lasts while the stick stays out past CarveRelease that way, as a bumper held.
        // FullLock above is only how hard the stick steers; this rim is the carve's own line.
        public const float CarveRim = 0.9f;
        public const float CarveRelease = 0.7f;
        public const float CarveHold = 0.4f;

        // A finger on THROW that moves this far (canvas units) is aiming, not only throwing
        public const float AimDrag = 30f;

        // Dragging the view round: degrees per canvas unit the finger moves
        public const float LookDegreesPerUnit = 0.2f;

        // A button takes a finger a little outside what is drawn: a circle this much wider
        // than the button
        public const float ButtonReach = 1.15f;

        // Each new press of GRAB takes the next of the four grabs
        public const int GrabTypes = 4;

        // The order the buttons are tried in when a finger lands where two of them reach
        private static readonly TouchButton[] HitOrder =
        {
            TouchButton.Pause, TouchButton.View, TouchButton.Jump, TouchButton.Grab, TouchButton.Throw
        };

        private enum Role
        {
            Ignored,    // landed while the controls were off, or on a control already held
            Stick,
            Jump,
            Grab,
            Throw,
            View,
            Pause,
            Look
        }

        private sealed class Finger
        {
            public int Id;
            public Role Role;
            public float X, Y;              // where it is now
            public float StartX, StartY;    // where it landed
            public bool Aiming;             // a finger on THROW dragged far enough to aim
            public bool Pellets;            // a finger on THROW that went down while the rider shoots pellets
            public float Held;              // how long a finger has been on THROW (s): the snowball's strength
        }

        private readonly List<Finger> _fingers = new List<Finger>();
        private readonly List<Finger> _spare = new List<Finger>();

        // The finger holding each control (one at a time), or null
        private Finger _stick;
        private Finger _jump;
        private Finger _grab;
        private Finger _throw;
        private Finger _view;
        private Finger _pause;
        private Finger _look;

        // Layout, in canvas units
        private UiRect _zone;
        private UiRect _home;
        private readonly UiRect[] _buttons = new UiRect[HitOrder.Length];
        private float _radius = TouchLayout.StickRadius;

        // What the game says about the rider
        private bool _active;
        private bool _airborne;
        private bool _jumped;
        private bool _offRail;
        private bool _pellets;
        private bool _wasAirborne;

        // The stick's push is measured from here: where the thumb landed, dragged along behind
        // it whenever it goes further than the radius (so reversing is instant)
        private float _baseX, _baseY;
        private bool _tuck;
        private bool _brake;
        private bool _spinGuard;
        private bool _flipGuard;

        // Since when the stick has been pushed each way, and when a finger last came off JUMP, on a clock of Step's
        private PressClock _pushLeft, _pushRight, _pushUp, _pushDown;
        private float _clock;
        private float _jumpUpAt = float.NegativeInfinity;

        // The deep carve at the rim: how long the stick has been held out (s), which way, and
        // whether this hold has already counted
        private float _carveHeld;
        private int _carveSide;
        private bool _carveSpent;

        // The grab the last press of GRAB took (0 before the first)
        private int _grabType;

        // What happened since the last Step: presses and lifts, and how far the view was dragged
        private bool _jumpPressed;
        private bool _jumpReleased;
        private bool _grabTapped;
        private bool _throwPressed;     // pellets: a finger went down on THROW
        private bool _throwLifted;      // snowballs: a finger came up off THROW, which throws
        private bool _throwLiftedAiming;
        private float _throwLiftedHeld; // how long the finger that came up had been on THROW (s)
        private bool _viewToggled;
        private bool _pauseTapped;
        private float _lookYaw;
        private float _lookPitch;

        /// <summary>What the overlay should draw after the last Step.</summary>
        public TouchPadView View { get; private set; }

        /// <summary>The pause button went down in the last Step.</summary>
        public bool PauseTapped { get; private set; }

        /// <summary>
        /// Where the controls are, in canvas units: the zone a thumb lands in to steer, the ring
        /// the stick waits in (the drawn base is its size), the buttons in TouchButton order
        /// (TouchLayout.Buttons) and how far the knob travels. Fingers already down keep what
        /// they hold.
        /// </summary>
        public void SetLayout(UiRect stickZone, UiRect stickHome, UiRect[] buttons, float stickRadius)
        {
            _zone = stickZone;
            _home = stickHome;
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i] = buttons != null && i < buttons.Length ? buttons[i] : default;
            }
            _radius = stickRadius > 1f ? stickRadius : 1f;
        }

        /// <summary>
        /// This frame's state of play, before the fingers: whether the controls are on (touch
        /// controls in use, riding, no menu up), whether the rider is in the air doing tricks, and
        /// whether THROW fires pellets (held) rather than snowballs (thrown on lift); jumped: the air
        /// began with a finger coming off JUMP, not off a lip; offRail: off a rail or a box. Turning the controls off forgets every
        /// finger, as Forget does.
        /// </summary>
        public void SetContext(bool active, bool airborne, bool pellets, bool jumped = false, bool offRail = false)
        {
            if (!active) Forget();
            _active = active;
            _airborne = airborne;
            _pellets = pellets;
            _jumped = jumped;
            _offRail = offRail;
        }

        /// <summary>
        /// Let go of everything without a release: every finger on the screen is ignored until it
        /// lifts, and whatever was held drops with no lift of its own (a jump being charged is
        /// dropped, not jumped; a snowball being aimed is not thrown).
        /// </summary>
        public void Forget()
        {
            for (int i = 0; i < _fingers.Count; i++)
            {
                _fingers[i].Role = Role.Ignored;
                _fingers[i].Aiming = false;
            }

            _stick = _jump = _grab = _throw = _view = _pause = _look = null;
            _tuck = _brake = false;
            _spinGuard = _flipGuard = false;
            _carveHeld = 0f;
            _carveSide = 0;
            _carveSpent = false;
            ClearEvents();
        }

        /// <summary>The control a finger landing at this point (canvas units) takes hold of.</summary>
        public TouchTarget TargetAt(float x, float y)
        {
            // The buttons first, each reaching a little past its drawn edge; where two reach,
            // the one whose centre is nearest wins
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < HitOrder.Length; i++)
            {
                UiRect r = _buttons[(int)HitOrder[i]];
                if (r.W <= 0f || r.H <= 0f) continue;

                float reach = 0.5f * Math.Min(r.W, r.H) * ButtonReach;
                float dx = x - (r.X + 0.5f * r.W);
                float dy = y - (r.Y + 0.5f * r.H);
                float distance = dx * dx + dy * dy;
                if (distance <= reach * reach && distance < bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }

            if (best >= 0) return ToTarget(HitOrder[best]);
            if (x >= _zone.X && x <= _zone.Right && y >= _zone.Y && y <= _zone.Top) return TouchTarget.Stick;
            return TouchTarget.Look;
        }

        public void FingerDown(int id, float x, float y)
        {
            // A lift we never heard about: let the old touch go first
            if (Find(id) != null) FingerUp(id, x, y);

            Finger finger = _spare.Count > 0 ? TakeSpare() : new Finger();
            finger.Id = id;
            finger.Role = Role.Ignored;
            finger.X = finger.StartX = x;
            finger.Y = finger.StartY = y;
            finger.Aiming = false;
            finger.Pellets = _pellets;
            finger.Held = 0f;
            _fingers.Add(finger);

            // A finger landing while the controls are off is ignored until it lifts
            if (!_active) return;

            switch (TargetAt(x, y))
            {
                case TouchTarget.Pause:
                    if (_pause != null) break;
                    _pause = Hold(finger, Role.Pause);
                    _pauseTapped = true;
                    break;

                case TouchTarget.View:
                    if (_view != null) break;
                    _view = Hold(finger, Role.View);
                    _viewToggled = true;
                    break;

                case TouchTarget.Jump:
                    if (_jump != null) break;
                    _jump = Hold(finger, Role.Jump);
                    _jumpPressed = true;
                    break;

                case TouchTarget.Grab:
                    if (_grab != null) break;
                    _grab = Hold(finger, Role.Grab);
                    _grabType = _grabType % GrabTypes + 1;
                    _grabTapped = true;
                    break;

                case TouchTarget.Throw:
                    if (_throw != null) break;
                    _throw = Hold(finger, Role.Throw);
                    if (finger.Pellets) _throwPressed = true;
                    break;

                case TouchTarget.Stick:
                    if (_stick != null) break;
                    _stick = Hold(finger, Role.Stick);
                    _baseX = x;
                    _baseY = y;
                    break;

                default:
                    if (_look != null) break;
                    _look = Hold(finger, Role.Look);
                    break;
            }
        }

        public void FingerMove(int id, float x, float y)
        {
            Finger finger = Find(id);
            if (finger == null) return;

            float dx = x - finger.X;
            float dy = y - finger.Y;
            finger.X = x;
            finger.Y = y;

            switch (finger.Role)
            {
                case Role.Stick:
                    FollowStick();
                    break;

                case Role.Look:
                    Turn(dx, dy);
                    break;

                case Role.Throw:
                    if (finger.Aiming)
                    {
                        Turn(dx, dy);
                    }
                    else
                    {
                        // Far enough from where it landed: from here on the drag aims
                        float fx = x - finger.StartX;
                        float fy = y - finger.StartY;
                        finger.Aiming = fx * fx + fy * fy > AimDrag * AimDrag;
                    }
                    break;
            }
        }

        public void FingerUp(int id, float x, float y)
        {
            Finger finger = Find(id);
            if (finger == null) return;

            // Whatever it moved on its way off still counts
            FingerMove(id, x, y);

            switch (finger.Role)
            {
                case Role.Stick:
                    _stick = null;
                    _tuck = _brake = false;
                    _spinGuard = _flipGuard = false;
                    _carveHeld = 0f;
                    _carveSpent = false;
                    break;

                case Role.Jump:
                    // Wherever the finger is now: it is the lift that jumps
                    _jump = null;
                    _jumpReleased = true;
                    break;

                case Role.Grab:
                    _grab = null;
                    break;

                case Role.Throw:
                    _throw = null;
                    if (!finger.Pellets)
                    {
                        _throwLifted = true;
                        _throwLiftedAiming |= finger.Aiming;
                        _throwLiftedHeld = finger.Held;
                    }
                    break;

                case Role.View:
                    _view = null;
                    break;

                case Role.Pause:
                    _pause = null;
                    break;

                case Role.Look:
                    _look = null;
                    break;
            }

            _fingers.Remove(finger);
            _spare.Add(finger);
        }

        /// <summary>
        /// Everything the fingers asked for since the last Step, for PlayerInput this frame. Also
        /// updates View and PauseTapped. dt is the frame's length in seconds (the stick's hold at
        /// the rim for a deep carve and a finger on THROW are timed by it; presses and lifts are
        /// counted, not held for). A snowball goes on the lift however long the finger stayed, the
        /// harder the longer it did (ThrowCharge), so holding THROW and dragging to aim never lets
        /// one go early.
        /// deepCarving is SnowboardPhysics.DeepCarving: while a deep carve is on, the stick's rim
        /// hold (TouchCommands.CarvePressed) stays spent until the stick comes back inside
        /// CarveRelease, so steering out to the far rim ends the carve rather than starting another.
        /// offSnow is true while the board is off open snow (any air, even a short pop, or a grind):
        /// the rim hold starts over there and fires only after CarveHold of riding on the snow.
        /// </summary>
        public TouchCommands Step(float dt, bool deepCarving = false, bool offSnow = false)
        {
            float vx = 0f, vy = 0f;
            if (_stick != null) StickPush(out vx, out vy);

            if (dt > 0f && !float.IsInfinity(dt)) _clock += dt;
            _pushLeft.Feed(-vx, _clock);
            _pushRight.Feed(vx, _clock);
            _pushUp.Feed(vy, _clock);
            _pushDown.Feed(-vy, _clock);
            if (_jumpReleased) _jumpUpAt = _clock;

            // Leaving the ground with the stick already pushed: that axis waits to be let go, unless it
            // was pushed for the jump
            if (_airborne && !_wasAirborne)
            {
                _spinGuard = _stick != null && Math.Abs(vx) > TakeOffPush && !ForTheJump(vx < 0f ? _pushLeft : _pushRight, _offRail);
                _flipGuard = _stick != null && Math.Abs(vy) > TakeOffPush && !ForTheJump(vy < 0f ? _pushDown : _pushUp);
            }
            else if (!_airborne)
            {
                _spinGuard = _flipGuard = false;
            }
            _wasAirborne = _airborne;

            if (_spinGuard && Math.Abs(vx) < TakeOffRelease) _spinGuard = false;
            if (_flipGuard && Math.Abs(vy) < TakeOffRelease) _flipGuard = false;

            if (_stick == null)
            {
                _tuck = _brake = false;
            }
            else
            {
                _tuck = _tuck ? vy >= TuckOff : vy > TuckOn;
                _brake = _brake ? vy <= -BrakeOff : vy < -BrakeOn;
            }

            int carve = StepCarve(vx, dt, deepCarving, offSnow);

            bool aiming = _throw != null && _throw.Aiming;
            bool pelletsHeld = _throw != null && _throw.Pellets;
            bool charging = _throw != null && !_throw.Pellets;
            if (charging) _throw.Held += ThrowCharge.Seconds(dt);

            var commands = new TouchCommands
            {
                Steer = Curve(vx),
                Tuck = _tuck,
                Brake = _brake,
                JumpPressed = _jumpPressed,
                JumpHeld = _jump != null,
                JumpReleased = _jumpReleased,
                Grab = _grab != null || _grabTapped ? _grabType : 0,
                LookYaw = _lookYaw,
                LookPitch = _lookPitch,
                Looking = _look != null || aiming,

                // Snowballs go on the lift, steady if the finger was aiming; pellets fire while held
                ThrowPressed = _throwPressed || _throwLifted,
                ThrowHeld = pelletsHeld || _throwLifted,
                ThrowStrength = _throwLifted ? ThrowCharge.Strength(_throwLiftedHeld) : 1f,
                ThrowCharging = charging,
                AimHeld = aiming || _throwLiftedAiming,
                ViewToggled = _viewToggled,
                CarvePressed = carve,
                CarveHeld = Math.Abs(vx) >= CarveRelease ? Math.Sign(vx) : 0
            };

            if (_airborne && _stick != null)
            {
                if (!_spinGuard) commands.Spin = Curve(vx);
                if (!_flipGuard)
                {
                    commands.FlipForward = vy > FlipPush;
                    commands.FlipBackward = vy < -FlipPush;
                }
            }

            PauseTapped = _pauseTapped;
            View = BuildView(vx, vy);
            ClearEvents();
            return commands;
        }

        private bool ForTheJump(PressClock push, bool offRail = false) =>
            _jumped && (offRail ? push.FreshOffRail(_clock, _jumpUpAt) : push.Fresh(_clock, _jumpUpAt));

        /// <summary>
        /// The deep carve at the rim: -1 or 1 on the frame the stick, on the snow, has been held out
        /// that way past CarveRim for CarveHold seconds; 0 otherwise. In the air, or while a deep
        /// carve is on, the hold starts over, and a thumb out past CarveRelease must come back in
        /// before it counts again.
        /// </summary>
        private int StepCarve(float vx, float dt, bool deepCarving, bool offSnow)
        {
            float push = Math.Abs(vx);
            if (_stick == null)
            {
                _carveHeld = 0f;
                _carveSpent = false;
                return 0;
            }

            // Off the snow a carve could not start: the hold starts over but is not spent, so a
            // thumb kept at the rim through a mogul pop carves once the board is back down
            if (offSnow && !_airborne && !deepCarving)
            {
                _carveHeld = 0f;
                return 0;
            }

            if (_airborne || deepCarving)
            {
                _carveHeld = 0f;
                _carveSpent = push >= CarveRelease;
                return 0;
            }

            if (push < CarveRim)
            {
                _carveHeld = 0f;
                if (push < CarveRelease) _carveSpent = false;
                return 0;
            }

            if (_carveSpent) return 0;

            int side = vx < 0f ? -1 : 1;
            if (side != _carveSide)
            {
                _carveSide = side;
                _carveHeld = 0f;
            }

            _carveHeld += dt > 0f && !float.IsInfinity(dt) ? dt : 0f;
            if (_carveHeld < CarveHold) return 0;

            _carveHeld = 0f;
            _carveSpent = true;
            return side;
        }

        /// <summary>
        /// Steering (and spin) from how far the stick is pushed along one axis, -1 to 1: nothing
        /// inside the dead zone, then rising straight to full lock short of the rim.
        /// </summary>
        public static float Curve(float push)
        {
            float t = (Math.Abs(push) - DeadZone) / (FullLock - DeadZone);
            if (!(t > 0f)) return 0f;
            return Math.Sign(push) * Math.Min(t, 1f);
        }

        #region Helpers

        private static TouchTarget ToTarget(TouchButton button)
        {
            switch (button)
            {
                case TouchButton.Jump: return TouchTarget.Jump;
                case TouchButton.Grab: return TouchTarget.Grab;
                case TouchButton.Throw: return TouchTarget.Throw;
                case TouchButton.View: return TouchTarget.View;
                default: return TouchTarget.Pause;
            }
        }

        private static Finger Hold(Finger finger, Role role)
        {
            finger.Role = role;
            return finger;
        }

        private Finger Find(int id)
        {
            for (int i = 0; i < _fingers.Count; i++)
            {
                if (_fingers[i].Id == id) return _fingers[i];
            }
            return null;
        }

        private Finger TakeSpare()
        {
            int last = _spare.Count - 1;
            Finger finger = _spare[last];
            _spare.RemoveAt(last);
            return finger;
        }

        private void Turn(float dx, float dy)
        {
            // Drag right to turn right, up to look up
            _lookYaw += dx * LookDegreesPerUnit;
            _lookPitch += dy * LookDegreesPerUnit;
        }

        /// <summary>Drag the base along behind a thumb that goes further than the radius.</summary>
        private void FollowStick()
        {
            float ox = _stick.X - _baseX;
            float oy = _stick.Y - _baseY;
            float distance = (float)Math.Sqrt(ox * ox + oy * oy);
            if (distance <= _radius) return;

            float k = (distance - _radius) / distance;
            _baseX += ox * k;
            _baseY += oy * k;
        }

        /// <summary>How far the stick is pushed from its base, as a share of the radius (at most 1).</summary>
        private void StickPush(out float vx, out float vy)
        {
            vx = (_stick.X - _baseX) / _radius;
            vy = (_stick.Y - _baseY) / _radius;

            float length = (float)Math.Sqrt(vx * vx + vy * vy);
            if (length > 1f)
            {
                vx /= length;
                vy /= length;
            }
        }

        private TouchPadView BuildView(float vx, float vy)
        {
            var view = new TouchPadView
            {
                StickRadius = _radius,
                Jump = _jump != null,
                Grab = _grab != null,
                Throw = _throw != null,
                View = _view != null,
                Pause = _pause != null,
                Aiming = _throw != null && _throw.Aiming
            };

            if (_stick == null)
            {
                // Waiting at home for a thumb
                view.BaseX = view.KnobX = _home.X + 0.5f * _home.W;
                view.BaseY = view.KnobY = _home.Y + 0.5f * _home.H;
                return view;
            }

            // The base is drawn the size of the home ring, centred where the push is measured
            // from but kept inside the zone (centred in it if the zone is the smaller); the knob
            // shows the push. So a thumb landing by the edge of the screen starts unpushed, with
            // the stick drawn whole beside it.
            float halfW = _home.W > 0f ? 0.5f * _home.W : _radius;
            float halfH = _home.H > 0f ? 0.5f * _home.H : _radius;
            view.StickActive = true;
            view.BaseX = KeepInside(_baseX, _zone.X, _zone.Right, halfW);
            view.BaseY = KeepInside(_baseY, _zone.Y, _zone.Top, halfH);
            view.KnobX = view.BaseX + vx * _radius;
            view.KnobY = view.BaseY + vy * _radius;
            return view;
        }

        private static float KeepInside(float centre, float min, float max, float half)
        {
            if (max - min <= 2f * half) return 0.5f * (min + max);
            return Math.Min(Math.Max(centre, min + half), max - half);
        }

        private void ClearEvents()
        {
            _jumpPressed = false;
            _jumpReleased = false;
            _grabTapped = false;
            _throwPressed = false;
            _throwLifted = false;
            _throwLiftedAiming = false;
            _throwLiftedHeld = 0f;
            _viewToggled = false;
            _pauseTapped = false;
            _lookYaw = 0f;
            _lookPitch = 0f;
        }

        #endregion
    }
}
