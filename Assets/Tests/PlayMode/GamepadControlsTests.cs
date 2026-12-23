using System.Collections;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Throwing;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The gamepad and keyboard scheme as PlayerInput reads it: X and a held jump tuck, RT throws
    /// and never tucks, the left stick tucks forward and brakes back only near straight, the
    /// bumpers (and Q/E) press for one frame and hold as long as they are down without spinning,
    /// and the flip axis comes through raw. A bare rider with PlayerInput alone: nothing is in the
    /// air, so nothing spins.
    /// </summary>
    [TestFixture]
    public class GamepadControlsTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Gamepad _pad;
        private GameObject _playerObj;
        private PlayerInput _input;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            ControlScheme.SetTouch(false);

            _playerObj = new GameObject("Player");
            _input = _playerObj.AddComponent<PlayerInput>();
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so it lets go of what it holds in it
            if (_playerObj != null) Object.DestroyImmediate(_playerObj);
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator XHeld_Tucks_FromTheButton()
        {
            Press(_pad.buttonWest, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.IsTucking, "X held tucks");
            Assert.AreEqual(TuckSource.Button, _input.TuckSources);
            Assert.IsFalse(_input.ThrowPressed, "X no longer throws");

            Release(_pad.buttonWest, queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.IsTucking);
        }

        [UnityTest]
        public IEnumerator JumpHeld_Tucks()
        {
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
            Assert.AreNotEqual(TuckSource.None, _input.TuckSources & TuckSource.Jump, "Space held tucks");
            Assert.IsTrue(_input.IsTucking);

            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.IsTucking);

            Press(_pad.buttonSouth, queueEventOnly: true);
            yield return null;
            Assert.AreNotEqual(TuckSource.None, _input.TuckSources & TuckSource.Jump, "A held tucks");

            Release(_pad.buttonSouth, queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.IsTucking);
        }

        [UnityTest]
        public IEnumerator RT_NeverTucks_AndThrowsAtFullStrengthWhenHeld()
        {
            Set(_pad.rightTrigger, 1f, queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.IsTucking, "RT throws now");
            Assert.IsFalse(_input.ThrowPressed, "how hard it goes is not known yet");
            Assert.IsFalse(_input.ThrowStarted, "only a key or a button fires a pellet as it goes down: RT holds them");
            Assert.IsTrue(_input.ThrowHeld, "past the pellets' line");
            Assert.IsTrue(_input.ThrowCharging);
            Assert.AreEqual(1f, _input.ThrowPull, 1e-6f);

            float from = Time.time;
            while (!_input.ThrowPressed && Time.time < from + 2f) yield return null;
            Assert.IsTrue(_input.ThrowPressed, "fully charged, it goes by itself");
            Assert.AreEqual(1f, _input.ThrowStrength, 1e-3f);
            Assert.AreEqual(ThrowCharge.ChargeFull, Time.time - from, 0.12f);

            yield return null;
            Assert.IsFalse(_input.ThrowPressed, "once per pull");
            Assert.IsFalse(_input.ThrowCharging);

            Set(_pad.rightTrigger, 0f, queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.ThrowPressed, "nor as it comes back");
        }

        [UnityTest]
        public IEnumerator ATapOfRTOrF_IsALightThrow_AsItIsLetGo()
        {
            Set(_pad.rightTrigger, 1f, queueEventOnly: true);
            yield return null;
            Set(_pad.rightTrigger, 0f, queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.ThrowPressed);
            Assert.Less(_input.ThrowStrength, 0.1f);

            Press(_keyboard[Key.F], queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.ThrowPressed);
            Assert.IsTrue(_input.ThrowStarted, "a pellet goes as the key goes down");
            Assert.AreEqual(1f, _input.PelletStrength, 1e-6f);
            Release(_keyboard[Key.F], queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.ThrowPressed, "a snowball as it comes up");
            Assert.IsFalse(_input.ThrowStarted);
            Assert.Less(_input.ThrowStrength, 0.1f);
        }

        [UnityTest]
        public IEnumerator TheStick_TucksForward_BrakesBack_OnlyNearStraight()
        {
            Set(_pad.leftStick, new Vector2(0f, 0.9f), queueEventOnly: true);
            yield return null;
            Assert.AreNotEqual(TuckSource.None, _input.TuckSources & TuckSource.Forward, "the stick forward tucks");
            Assert.IsFalse(_input.IsBraking);

            Set(_pad.leftStick, new Vector2(0.95f, 0.3f), queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.IsTucking, "a hard carve a little forward of sideways does not tuck");
            Assert.IsFalse(_input.IsBraking);

            Set(_pad.leftStick, new Vector2(0f, -0.9f), queueEventOnly: true);
            yield return null;
            Assert.IsTrue(_input.IsBraking, "the stick back brakes");
            Assert.IsFalse(_input.IsTucking);

            Set(_pad.leftStick, Vector2.zero, queueEventOnly: true);
            yield return null;
            Assert.IsFalse(_input.IsBraking);
        }

        [UnityTest]
        public IEnumerator ABumper_PressesForOneFrame_AndHolds()
        {
            Press(_pad.rightShoulder, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(1, _input.BumperPressed);
            Assert.AreEqual(1, _input.BumperHeld);
            Assert.AreEqual(1, _input.CarveHeld, "a bumper holds a carve");
            Assert.IsTrue(_input.EdgeRightHeld);
            Assert.IsFalse(_input.EdgeLeftHeld);
            Assert.AreEqual(0f, _input.SpinInput, 1e-6f, "the bumpers no longer spin");

            yield return null;
            Assert.AreEqual(0, _input.BumperPressed, "a press lasts one frame");
            Assert.AreEqual(1, _input.BumperHeld, "the hold lasts");

            Press(_pad.leftShoulder, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(-1, _input.BumperPressed);
            Assert.AreEqual(-1, _input.BumperHeld, "with both held, the one pressed last");
            Assert.IsTrue(_input.EdgeLeftHeld && _input.EdgeRightHeld, "each side is read on its own");

            // One release a frame: a queued event copies the pad's current state, so two queued in
            // one frame would put the first button back down
            Release(_pad.rightShoulder, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(-1, _input.BumperHeld, "the left is still held");
            Release(_pad.leftShoulder, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(0, _input.BumperHeld);
            Assert.AreEqual(0, _input.CarveHeld);
        }

        [UnityTest]
        public IEnumerator QAndE_AreTheBumpers()
        {
            Press(_keyboard[Key.Q], queueEventOnly: true);
            yield return null;
            Assert.AreEqual(-1, _input.BumperPressed);
            Assert.IsTrue(_input.EdgeLeftHeld);
            Assert.AreEqual(0f, _input.SpinInput, 1e-6f, "Q no longer spins");

            Release(_keyboard[Key.Q], queueEventOnly: true);
            yield return null;

            Press(_keyboard[Key.E], queueEventOnly: true);
            yield return null;
            Assert.AreEqual(1, _input.BumperPressed);
            Assert.IsTrue(_input.EdgeRightHeld);
            Assert.AreEqual(0f, _input.SpinInput, 1e-6f, "E no longer spins");

            Release(_keyboard[Key.E], queueEventOnly: true);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheFlipAxis_IsRaw()
        {
            Set(_pad.leftStick, new Vector2(0f, 0.3f), queueEventOnly: true);
            yield return null;
            Assert.That(_input.FlipAxis, Is.GreaterThan(0f).And.LessThan(0.5f), "a small push comes through as it is");
            Assert.IsFalse(_input.FlipForward, "short of the flip line");

            Set(_pad.leftStick, Vector2.zero, queueEventOnly: true);
            Press(_keyboard.wKey, queueEventOnly: true);
            yield return null;
            Assert.AreEqual(1f, _input.FlipAxis, 1e-4f, "W is a full push");
            Assert.IsTrue(_input.FlipForward);

            Release(_keyboard.wKey, queueEventOnly: true);
            yield return null;
        }
    }
}
