using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Decision F's wipeout with a rider put together in code on the bare mountain and a simulated
    /// keyboard: a short tumble that slides on down the slope and stops, a beat lying still, a get-up
    /// with no input, then riding on at 35 km/h and invincible for 1.5 s. Presses made while down never
    /// hop the body, a jump held through the get-up jumps once on its release, a wipeout while invincible
    /// is refused, and a pause freezes the wipeout. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class WipeoutTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float StartZ = 40f;   // where the rider stands on the bare mountain

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private JumpController _jump;
        private CrashHandler _crash;

        private int _jumps;
        private float _lastJumpTime;
        private int _slideStops;
        private Vector3 _slideStoppedAt;

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;

            _jumps = 0;
            _lastJumpTime = -1f;
            _slideStops = 0;
            _slideStoppedAt = Vector3.zero;

            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so the rider's actions let go of the devices
            if (_rider != null) Object.DestroyImmediate(_rider);
            for (int i = 0; i < _made.Count; i++)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            if (_managerObject != null) Object.DestroyImmediate(_managerObject);

            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator AKnockdown_GetsUpAndRidesOn_WithNoInput()
        {
            yield return OnTheMountainAt(60f);
            float kmh = Mathf.Max(60f, _physics.CurrentSpeedKmh);
            float impact = Time.time;
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 60f), "the knockdown should take");
            Assert.IsTrue(_crash.IsInRagdoll);
            Assert.IsTrue(_physics.MovementLocked, "no control while down");

            yield return Until(() => !_crash.IsInRagdoll, 1.6f);
            Assert.IsFalse(_crash.IsInRagdoll, "the rider gets up by themselves");
            Assert.AreEqual(WipeoutRules.DownSeconds(kmh), Time.time - impact, 2.5f * Frame, "down for the tumble and the settle");
            Assert.IsTrue(_crash.IsRecovering);
            float getUp = Time.time;

            yield return Until(() => !_crash.IsRecovering, 1.2f);
            Assert.IsFalse(_crash.IsRecovering);
            Assert.AreEqual(WipeoutRules.GetUpSeconds, Time.time - getUp, 2.5f * Frame, "the get-up takes 0.7 s");
            Assert.IsFalse(_physics.MovementLocked, "the controls are back");
            Assert.Less(Time.time - impact, WipeoutRules.LockedSeconds(kmh) + 2.5f * Frame);
            Assert.AreEqual(Constants.Speed.CrashRestart, _physics.CurrentSpeedKmh, 2f, "riding on at 35 km/h");
            Assert.IsTrue(_crash.IsInvincible, "invincible once back up");
            float back = Time.time;

            yield return Frames(30);
            Assert.IsTrue(_crash.IsInvincible);
            Assert.IsFalse(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 80f), "no wipeout while invincible");
            Assert.AreEqual(WipeoutPhase.None, _crash.Phase);

            yield return Until(() => !_crash.IsInvincible, 2f);
            Assert.AreEqual(WipeoutRules.InvincibleSeconds, Time.time - back, 2.5f * Frame, "invincible for 1.5 s");
            Assert.IsTrue(_crash.Vulnerable);
        }

        [UnityTest]
        public IEnumerator AJumpPressWhileDown_NeverHops()
        {
            yield return OnTheMountainAt(60f);
            int jumpsWhileDown = 0;
            _jump.OnJump += airtime =>
            {
                if (_crash.IsDown) jumpsWhileDown++;
            };
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 60f), "the knockdown should take");

            // Space pressed and let go every 0.1 s through the tumble, the settle and the get-up
            float highest = 0f;
            int frame = 0;
            float until = Time.time + 3f;
            while (_crash.IsDown && Time.time < until)
            {
                if (frame % 6 == 0) Press(_keyboard.spaceKey, queueEventOnly: true);
                else if (frame % 6 == 3) Release(_keyboard.spaceKey, queueEventOnly: true);
                frame++;
                yield return null;
                highest = Mathf.Max(highest, OverTheSnow());
            }
            Release(_keyboard.spaceKey, queueEventOnly: true);

            Assert.IsFalse(_crash.IsDown, "the rider got up");
            Assert.AreEqual(0, jumpsWhileDown, "no jump while down");
            Assert.Less(highest, 0.3f, "the body never left the snow");
            yield return null;
            Assert.AreEqual(Constants.Speed.CrashRestart, _physics.CurrentSpeedKmh, 2f, "riding on at 35 km/h on time");
        }

        [UnityTest]
        public IEnumerator AJumpHeldThroughTheGetUp_JumpsOnceOnRelease()
        {
            yield return OnTheMountainAt(60f);
            float impact = Time.time;
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 60f), "the knockdown should take");

            yield return Until(() => Time.time - impact >= 0.5f, 1f);
            Press(_keyboard.spaceKey, queueEventOnly: true);

            yield return Until(() => !_crash.IsDown, 3f);
            Assert.IsFalse(_crash.IsDown);
            Assert.AreEqual(0, _jumps, "no jump before the controls are back");
            float back = Time.time;

            yield return Until(() => Time.time - back >= 0.3f, 1f);
            Assert.AreEqual(0, _jumps, "held, not yet let go");
            float released = Time.time;
            Release(_keyboard.spaceKey, queueEventOnly: true);

            yield return Frames(30);
            Assert.AreEqual(1, _jumps, "one jump, on the release");
            Assert.GreaterOrEqual(_lastJumpTime, released);
        }

        [UnityTest]
        public IEnumerator TheBodySlidesDownhill_AndRestsBeforeGettingUp()
        {
            yield return OnTheMountainAt(80f);
            Vector3 start = _rider.transform.position;
            Assert.IsTrue(_crash.LandingCrash(_rider.transform.forward, 0f, 60f), "a landing crash should take");
            Assert.AreEqual(WipeoutPhase.Tumble, _crash.Phase);

            // The tumble: on down the slope, never back up it, slowing
            Vector3 last = start;
            float lastSpeed = float.MaxValue;
            while (_crash.Phase == WipeoutPhase.Tumble)
            {
                yield return null;
                Vector3 now = _rider.transform.position;
                Assert.GreaterOrEqual(now.z, last.z - 0.005f, "never uphill");
                float speed = new Vector2(now.x - last.x, now.z - last.z).magnitude / Frame;
                if (_crash.Phase == WipeoutPhase.Tumble) Assert.LessOrEqual(speed, lastSpeed + 0.5f, "the slide slows");
                lastSpeed = speed;
                last = now;
            }
            float slid = new Vector2(last.x - start.x, last.z - start.z).magnitude;
            Assert.AreEqual(WipeoutPhase.Settle, _crash.Phase);
            Assert.That(last.z - start.z, Is.InRange(4f, 8f), "slid 4 to 8 m on down");
            Assert.AreEqual(1, _slideStops, "the slide stops once");
            Assert.Less(new Vector2(_slideStoppedAt.x - last.x, _slideStoppedAt.z - last.z).magnitude, 0.35f, "it stops where the body is");

            // The settle: lying still
            Vector3 rest = _rider.transform.position;
            while (_crash.Phase == WipeoutPhase.Settle) yield return null;
            Vector3 after = _rider.transform.position;
            Assert.Less(new Vector2(after.x - rest.x, after.z - rest.z).magnitude, 0.02f, "still while lying in the snow");
            Assert.AreEqual(WipeoutPhase.GetUp, _crash.Phase);
            Assert.AreEqual(1, _slideStops);
            Assert.Greater(slid, 4f);
        }

        [UnityTest]
        public IEnumerator AWipeoutWhileInvincible_IsRefused_AndALandingCrashSaysSo()
        {
            yield return OnTheMountainAt(50f);
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 60f));
            Assert.IsFalse(_crash.LandingCrash(_rider.transform.forward, 0f, 90f), "already down: no second wipeout");
            Assert.IsFalse(_crash.Knockdown(_rider.transform.position + _rider.transform.forward, 60f));

            yield return Until(() => _crash.IsInvincible, 3f);
            Assert.IsTrue(_crash.IsInvincible);
            Assert.IsFalse(_crash.Vulnerable);
            for (int i = 0; i < 60; i++)
            {
                Assert.IsFalse(_crash.LandingCrash(_rider.transform.forward, 0f, 90f), "invincible: the landing is not a crash");
                Assert.IsFalse(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 80f), "invincible: no knockdown");
                Assert.AreEqual(WipeoutPhase.None, _crash.Phase);
                Assert.IsFalse(_physics.MovementLocked);
                yield return null;
            }

            yield return Until(() => !_crash.IsInvincible, 2f);
            Assert.IsTrue(_crash.LandingCrash(_rider.transform.forward, 0f, 90f), "after the invincibility a bad landing crashes again");
        }

        [UnityTest]
        public IEnumerator PausingMidTumble_FreezesTheWipeout()
        {
            yield return OnTheMountainAt(70f);
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - _rider.transform.forward, 70f));
            yield return Frames(20);
            Assert.AreEqual(WipeoutPhase.Tumble, _crash.Phase);

            _manager.PauseGame();
            yield return null;
            WipeoutPhase phase = _crash.Phase;
            float progress = _crash.PhaseProgress;
            Vector3 at = _rider.transform.position;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                Assert.AreEqual(phase, _crash.Phase, "paused: the phase holds");
                Assert.AreEqual(progress, _crash.PhaseProgress, 1e-6f, "paused: the clock holds");
                Assert.Less(Vector3.Distance(at, _rider.transform.position), 1e-4f, "paused: the body holds");
            }

            _manager.ResumeGame();
            yield return Frames(2);
            Assert.Greater(_crash.PhaseProgress, progress, "resumed: the tumble carries on");
            yield return Until(() => !_crash.IsDown, 3f);
            Assert.IsFalse(_crash.IsDown, "and the rider gets up");
        }

        #region The mountain and the rider

        /// <summary>
        /// The bare mountain with the rider on it at StartZ facing straight downhill, the run started and
        /// the board pushed to about kmh, on the snow.
        /// </summary>
        private IEnumerator OnTheMountainAt(float kmh)
        {
            Rider(new Vector3(0f, 0f, StartZ));
            Mountain();
            yield return SetOff();
            _physics.ApplyBoost(Mathf.Max(0f, kmh - _physics.CurrentSpeedKmh) / 3.6f);
            yield return Until(() => _physics.IsGrounded, 1f);
            Assert.IsTrue(_physics.IsGrounded, "the rider should be on the snow");
            Assert.AreEqual(kmh, _physics.CurrentSpeedKmh, 6f, "the rider should be riding at about " + kmh + " km/h");
        }

        /// <summary>The bare mountain (no kickers, boxes or cliffs) round the rider, who is put on its snow at StartZ.</summary>
        private void Mountain()
        {
            var terrainObject = new GameObject("TerrainGenerator");
            _made.Add(terrainObject);
            _terrain = terrainObject.AddComponent<TerrainGenerator>();
            _terrain.Features.Enabled = false;
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();

            Assert.IsTrue(_terrain.TryGetSurfaceHeight(0f, StartZ, out float ground), "the rider's spot should be on loaded snow");
            _rider.transform.position = new Vector3(0f, ground + 0.05f, StartZ);
        }

        /// <summary>
        /// The rider, put together on an inactive object and woken in SetOff, as the game's Instantiate
        /// wakes a rider. Feet at feet, facing +Z (straight downhill).
        /// </summary>
        private void Rider(Vector3 feet)
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.transform.SetPositionAndRotation(feet, Quaternion.identity);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _jump = _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
        }

        /// <summary>Wakes the rider, starts the run and lets the board settle; what it raises is counted from here.</summary>
        private IEnumerator SetOff()
        {
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);

            _jump.OnJump += airtime =>
            {
                _jumps++;
                _lastJumpTime = Time.time;
            };
            _crash.OnSlideStopped += (position, direction) =>
            {
                _slideStops++;
                _slideStoppedAt = position;
            };
        }

        /// <summary>The rider's feet over the snow under them, in metres.</summary>
        private float OverTheSnow()
        {
            Vector3 feet = _rider.transform.position;
            if (!_terrain.TryGetSurfaceHeight(feet.x, feet.z, out float ground)) return 0f;
            return feet.y - ground;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        /// <summary>Frames until the condition holds or the seconds of game time have passed.</summary>
        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }

        #endregion
    }
}
