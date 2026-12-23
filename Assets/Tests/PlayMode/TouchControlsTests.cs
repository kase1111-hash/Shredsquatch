using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.TestTools;
using PlayerInput = Shredsquatch.Player.PlayerInput;
using TuckSource = Shredsquatch.Player.TuckSource;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The on-screen touch controls with simulated fingers on a simulated touchscreen: a thumb on
    /// the stick zone steers the rider, a finger on JUMP presses, holds and releases it, the
    /// controls come on with a touch and go off with a key, and while they are on a mouse click
    /// (a browser's copy of a tap) neither throws nor aims. With no game manager in the scene the
    /// rider counts as riding, so the controls take fingers as soon as touch is on.
    /// </summary>
    [TestFixture]
    public class TouchControlsTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Mouse _mouse;
        private GameObject _playerObj;
        private GameObject _touchObj;
        private PlayerInput _input;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            EnhancedTouchSupport.Enable();

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Touchscreen>();
            ControlScheme.SetTouch(false);

            _playerObj = new GameObject("Player");
            _playerObj.tag = "Player";
            _input = _playerObj.AddComponent<PlayerInput>();

            _touchObj = new GameObject("TouchControls");
            _touchObj.AddComponent<TouchControls>();
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so they let go of what they hold in it
            if (_touchObj != null) Object.DestroyImmediate(_touchObj);
            if (_playerObj != null) Object.DestroyImmediate(_playerObj);
            ControlScheme.SetTouch(false);
            EnhancedTouchSupport.Disable();
            base.TearDown();
        }

        #region Where the controls are on this screen

        private static void Canvas(out float width, out float height, out float scale)
        {
            if (Screen.width <= 0 || Screen.height <= 0) Assert.Ignore("No screen to touch in this run");
            UiLayoutSolver.CanvasSize(Screen.width, Screen.height, out width, out height, out scale);
        }

        private static Dictionary<string, UiRect> Layout()
        {
            Canvas(out float width, out float height, out _);
            return UiLayoutSolver.Solve(TouchLayout.Build(UiFormats.For(width, height)), width, height);
        }

        /// <summary>The centre of a control, in screen pixels (where touches come from).</summary>
        private static Vector2 PixelCentre(string id)
        {
            Canvas(out _, out _, out float scale);
            UiRect r = Layout()[id];
            return new Vector2((r.X + 0.5f * r.W) * scale, (r.Y + 0.5f * r.H) * scale);
        }

        /// <summary>What a finger landing on this pixel takes hold of, by the same rules and layout.</summary>
        private static TouchTarget TargetAtPixel(Vector2 pixel)
        {
            Canvas(out _, out _, out float scale);
            Dictionary<string, UiRect> rects = Layout();
            var buttons = new UiRect[TouchLayout.Buttons.Length];
            for (int i = 0; i < buttons.Length; i++) buttons[i] = rects[TouchLayout.Buttons[i]];

            var pad = new TouchPad();
            pad.SetLayout(rects[TouchLayout.StickZone], rects[TouchLayout.StickHome], buttons, TouchLayout.StickRadius);
            return pad.TargetAt(pixel.x / scale, pixel.y / scale);
        }

        /// <summary>A point on the slope clear of every control, in pixels: a finger there looks round.</summary>
        private static Vector2 SlopePixel()
        {
            Vector2[] shares = { new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.65f), new Vector2(0.65f, 0.75f) };
            foreach (Vector2 share in shares)
            {
                var pixel = new Vector2(share.x * Screen.width, share.y * Screen.height);
                if (TargetAtPixel(pixel) == TouchTarget.Look) return pixel;
            }

            Assert.Fail("no open slope above the controls to look round with");
            return default;
        }

        private static float UnitsToPixels(float units)
        {
            Canvas(out _, out _, out float scale);
            return units * scale;
        }

        #endregion

        [UnityTest]
        public IEnumerator AThumbOnTheStickZone_SteersTheRider()
        {
            Vector2 home = PixelCentre(TouchLayout.StickHome);
            Assert.AreEqual(TouchTarget.Stick, TargetAtPixel(home), "the stick waits inside its zone");
            Vector2 pushed = home + new Vector2(UnitsToPixels(100f), 0f);

            BeginTouch(1, home, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(ControlScheme.Touch, "a finger on the screen turns the touch controls on");
            Assert.AreEqual(0f, _input.SteerInput, 1e-4f, "the thumb lands unpushed");

            MoveTouch(1, pushed, queueEventOnly: true);
            yield return null;
            Assert.Greater(_input.SteerInput, 0.9f, "most of the way to the rim is full lock");

            EndTouch(1, pushed, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(0f, _input.SteerInput, 1e-4f);
        }

        [UnityTest]
        public IEnumerator AFingerOnJump_PressesHoldsAndReleasesIt()
        {
            Vector2 jump = PixelCentre(TouchLayout.Jump);
            Assert.AreEqual(TouchTarget.Jump, TargetAtPixel(jump));

            BeginTouch(2, jump, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.JumpPressed);
            Assert.IsTrue(_input.JumpHeld);
            Assert.IsFalse(_input.JumpReleased);

            yield return null;
            Assert.IsFalse(_input.JumpPressed);
            Assert.IsTrue(_input.JumpHeld, "held while the finger stays");
            Assert.AreNotEqual(TuckSource.None, _input.TuckSources & TuckSource.Jump, "holding JUMP tucks");
            Assert.IsTrue(_input.IsTucking);

            EndTouch(2, jump, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.JumpReleased);
            Assert.IsFalse(_input.JumpHeld);
            Assert.IsFalse(_input.IsTucking, "and letting go stops the tuck");

            yield return null;
            Assert.IsFalse(_input.JumpReleased);
        }

        [UnityTest]
        public IEnumerator AThumbHeldAtTheRim_StartsOneDeepCarve()
        {
            Vector2 home = PixelCentre(TouchLayout.StickHome);
            Vector2 rim = home + new Vector2(UnitsToPixels(TouchLayout.StickRadius * 1.5f), 0f);

            BeginTouch(5, home, queueEventOnly: true);
            yield return null;
            MoveTouch(5, rim, queueEventOnly: true);
            yield return null;

            // Out past the rim for 0.7 s: one carve to the right after TouchPad.CarveHold, no more
            int right = 0, left = 0;
            float until = Time.unscaledTime + 0.7f;
            while (Time.unscaledTime < until)
            {
                if (_input.BumperPressed == 1) right++;
                if (_input.BumperPressed == -1) left++;
                yield return null;
            }
            Assert.AreEqual(1, right, "the rim hold presses a right carve once");
            Assert.AreEqual(0, left);
            Assert.IsFalse(_input.EdgeRightHeld, "no bumper is held on touch (no rodeo)");
            Assert.AreEqual(0, _input.BumperHeld);
            Assert.AreEqual(1, _input.CarveHeld, "but the carve is, while the thumb is out");

            EndTouch(5, rim, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(0, _input.CarveHeld, "lifted: let go");
        }

        [UnityTest]
        public IEnumerator TheTouchControls_ComeOnWithATouch_AndGoOffWithAKey()
        {
            Assert.IsFalse(ControlScheme.Touch);
            Vector2 slope = SlopePixel();

            BeginTouch(3, slope, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(ControlScheme.Touch);
            Assert.IsTrue(TouchControls.Instance.Active);
            Assert.IsTrue(_input.TouchLooking, "a finger on the slope holds the view");

            EndTouch(3, slope, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(ControlScheme.Touch, "lifting the finger leaves them on");

            Press(_keyboard.aKey, queueEventOnly: true);
            yield return null;
            Assert.IsFalse(ControlScheme.Touch, "a key turns them off");
            Assert.IsFalse(TouchControls.Instance.Active);

            Release(_keyboard.aKey, queueEventOnly: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WhileTouchIsOn_AMouseClickNeitherThrowsNorAims()
        {
            Vector2 slope = SlopePixel();
            BeginTouch(4, slope, queueEventOnly: true);
            yield return null;
            EndTouch(4, slope, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(ControlScheme.Touch);

            // The browser's copy of the tap, straight after it
            Press(_mouse.leftButton, queueEventOnly: true);
            Press(_mouse.rightButton, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(ControlScheme.Touch, "a click this soon after a tap is not a real mouse");
            Assert.IsFalse(_input.ThrowPressed);
            Assert.IsFalse(_input.ThrowHeld);
            Assert.IsFalse(_input.AimHeld);

            Release(_mouse.leftButton, queueEventOnly: true);
            Release(_mouse.rightButton, queueEventOnly: true);
            yield return null;

            // Off the touch controls the same click throws
            ControlScheme.SetTouch(false);
            Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.ThrowStarted);
            Assert.IsTrue(_input.ThrowHeld);

            Release(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.ThrowPressed, "a snowball goes as it is let go");
        }

        [UnityTest]
        public IEnumerator TheThrowButton_ThrowsOnTheLift_HarderTheLongerItWasHeld()
        {
            Vector2 at = PixelCentre(TouchLayout.Throw);
            BeginTouch(6, at, queueEventOnly: true);
            yield return null;
            EndTouch(6, at, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.ThrowPressed);
            Assert.Less(_input.ThrowStrength, 0.1f, "a tap");

            BeginTouch(7, at, queueEventOnly: true);
            float until = Time.unscaledTime + 0.8f;
            while (Time.unscaledTime < until)
            {
                yield return null;
                Assert.IsFalse(_input.ThrowPressed, "it waits for the lift");
            }
            Assert.IsTrue(_input.ThrowCharging);
            EndTouch(7, at, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.ThrowPressed);
            Assert.AreEqual(1f, _input.ThrowStrength, 1e-3f, "held: a full throw");
        }

        [UnityTest]
        public IEnumerator AMouseClickWellAfterTheLastTouch_TurnsTheTouchControlsOff()
        {
            Vector2 slope = SlopePixel();
            BeginTouch(5, slope, queueEventOnly: true);
            yield return null;
            EndTouch(5, slope, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(ControlScheme.Touch);

            yield return new WaitForSecondsRealtime(1.2f);
            Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            Assert.IsFalse(ControlScheme.Touch, "a real mouse is back in use");

            Release(_mouse.leftButton, queueEventOnly: true);
            yield return null;
        }
    }
}
