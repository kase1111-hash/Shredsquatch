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
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Kickers never jump for the rider: they roll off the lip unless they let go of Space in the
    /// takeoff zone, which pops them at the lip, and a release in the last moment is a PERFECT POP.
    /// A jump held onto the snow charges as it lands, and nothing is charged while the rider is
    /// locked. A rider put together in code on a simulated keyboard; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class KickerTakeoffTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float Grade = 0.23f;
        private const float KickerZ = 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private JumpController _jump;

        private int _jumps;
        private Vector3 _jumpFeet;
        private int _chargeStarts;
        private int _perfectPops;
        private int _perfectPoints;
        private int _scoreAtPop;
        private bool _armedEver;

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;

            _jumps = 0;
            _jumpFeet = Vector3.zero;
            _chargeStarts = 0;
            _perfectPops = 0;
            _perfectPoints = 0;
            _scoreAtPop = 0;
            _armedEver = false;

            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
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
        public IEnumerator NoPress_RollsOffTheLip_WithoutAJump()
        {
            Vector3 lip = KickerOnSlope(ParkPiece.KickerMedium);
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            _physics.ApplyBoost(14f);

            yield return WatchUntil(() => _rider.transform.position.z > lip.z, 10f);
            Assert.Greater(_rider.transform.position.z, lip.z, "the rider reaches the lip");
            yield return Until(() => !_physics.IsGrounded, 0.3f);

            Assert.IsFalse(_physics.IsGrounded, "airborne off the lip");
            Assert.AreEqual(0, _jumps, "no jump without a press");
            Assert.IsFalse(_jump.LastLaunchWasAuto);
            Assert.IsFalse(_armedEver, "nothing armed");
        }

        [UnityTest]
        public IEnumerator AReleaseInTheZone_PopsAtTheLip()
        {
            Vector3 lip = KickerOnSlope(ParkPiece.KickerMedium);
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            _physics.ApplyBoost(14f);

            yield return Until(() => _jump.InTakeoffZone && !_jump.InPerfectWindow && _jump.TakeoffTimeToLip < TakeoffRules.Window, 10f);
            Assert.IsTrue(_jump.InTakeoffZone, "the rider reaches the takeoff zone");
            yield return Tap();
            Assert.IsTrue(_jump.TakeoffArmed, "a release in the zone arms the pop");
            Assert.AreEqual(0, _jumps, "and waits for the lip");

            yield return Until(() => _jumps > 0, 2f);
            Assert.AreEqual(1, _jumps);
            Assert.AreEqual(lip.z, _jumpFeet.z, 1.0f, "the pop comes at the lip");
            Assert.AreEqual(TakeoffGrade.Zone, _jump.LastTakeoff);

            float peak = float.MinValue;
            yield return WatchPeak(p => peak = p);
            Assert.GreaterOrEqual(peak - lip.y, 0.85f * (2f + 2f), "a medium kicker's full pop");
        }

        [UnityTest]
        public IEnumerator AFlipPushedWhileThePopWaits_StartsAtTheLip()
        {
            KickerOnSlope(ParkPiece.KickerMedium);
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            var tricks = _rider.GetComponent<TrickController>();
            _physics.ApplyBoost(14f);

            yield return Until(() => _jump.InTakeoffZone && !_jump.InPerfectWindow && _jump.TakeoffTimeToLip < TakeoffRules.Window, 10f);
            yield return Tap();
            Assert.IsTrue(_jump.TakeoffArmed, "a release in the zone arms the pop");
            Press(_keyboard.wKey, queueEventOnly: true);
            yield return Until(() => _jumps > 0, 2f);
            Assert.AreEqual(1, _jumps);
            yield return Frames(3);
            Assert.IsTrue(tricks.IsFlipping, "W pushed after the jump was let go is meant for the air");
            Release(_keyboard.wKey, queueEventOnly: true);
        }

        [UnityTest]
        public IEnumerator TheHudsCue_SaysJump_AndLetGoToARiderWhoHoldsIt()
        {
            KickerOnSlope(ParkPiece.KickerMedium);
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            var hudObject = new GameObject("HUD");
            _made.Add(hudObject);
            HUDController hud = hudObject.AddComponent<HUDController>();
            yield return null;
            hud.SetPlayer(_rider.GetComponent<PlayerController>());
            _physics.ApplyBoost(14f);

            yield return Until(() => _jump.InTakeoffZone, 10f);
            Assert.IsTrue(_jump.InTakeoffZone, "the rider reaches the takeoff zone");
            yield return Frames(2);
            Assert.AreEqual(HudLayout.TakeoffCue, CueText());

            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(3);
            Assert.IsTrue(_jump.InTakeoffZone, "still on the run-in");
            Assert.AreEqual(HudLayout.ReleaseCue, CueText(), "letting go is the jump");

            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
            yield return null;
            if (_jump.TakeoffArmed) Assert.IsNull(CueText(), "the jump is given: nothing more to do");
        }

        private static string CueText()
        {
            RectTransform[] rects = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i].name != HudLayout.JumpCueText) continue;
                return rects[i].parent.gameObject.activeSelf ? rects[i].GetComponent<UnityEngine.UI.Text>().text : null;
            }
            Assert.Fail("No HUD node " + HudLayout.JumpCueText);
            return null;
        }

        [UnityTest]
        public IEnumerator AReleaseInTheLastMoment_IsAPerfectPop()
        {
            Vector3 lip = KickerOnSlope(ParkPiece.KickerMedium);
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            _physics.ApplyBoost(14f);

            yield return Until(() => _jump.InPerfectWindow, 10f);
            Assert.IsTrue(_jump.InPerfectWindow, "the rider reaches the last moment before the lip");
            int scoreBefore = _manager.CurrentRun.TrickScore;
            yield return Tap();
            yield return Until(() => _jumps > 0, 1f);

            Assert.AreEqual(1, _perfectPops, "one PERFECT POP");
            Assert.AreEqual(TakeoffRules.PerfectPopPoints, _perfectPoints);
            Assert.AreEqual(TakeoffRules.PerfectPopPoints, _scoreAtPop - scoreBefore, "paid as the pop is raised");
            Assert.AreEqual(TakeoffGrade.Perfect, _jump.LastTakeoff);

            float peak = float.MinValue;
            yield return WatchPeak(p => peak = p);
            Assert.GreaterOrEqual(peak - lip.y, 0.85f * 4f * TakeoffRules.PerfectHeightScale, "a perfect pop flies higher");
        }

        [UnityTest]
        public IEnumerator TooSlow_IsAPlainJump()
        {
            // Standing on the deck, below the zone's least speed: a tap is a plain hop
            KickerOnSlope(ParkPiece.KickerLarge);
            ParkFeatureBuilder.GetKickerDims(ParkPiece.KickerLarge, out _, out float zLip, out float yLip, out _, out _);
            float deckY = -0.1f + (yLip + 0.1f) * 1.5f / zLip;
            Rider(new Vector3(0f, -Grade * KickerZ + deckY + 0.05f, KickerZ + 1.5f));
            yield return SetOff();

            var rampAtJump = JumpController.RampType.LargeKicker;
            _jump.OnJump += _ => rampAtJump = _jump.CurrentRamp;
            yield return Tap();
            yield return Until(() => _jumps > 0, 0.5f);

            Assert.AreEqual(1, _jumps, "a plain jump");
            Assert.AreEqual(TakeoffGrade.None, _jump.LastTakeoff);
            Assert.AreEqual(JumpController.RampType.None, rampAtJump, "no ramp lift without the speed");
        }

        [UnityTest]
        public IEnumerator JumpHeldThroughALanding_Charges()
        {
            WideDeck();
            Rider(new Vector3(0f, 2f, 0f));
            yield return SetOff();

            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
            yield return Until(() => _physics.IsGrounded, 2f);
            Assert.IsTrue(_physics.IsGrounded, "the rider comes down");

            int frames = 0;
            while (_chargeStarts == 0 && frames < 3)
            {
                yield return null;
                frames++;
            }
            Assert.AreEqual(1, _chargeStarts, "the held jump charges as the board lands (Bug 2)");
            Assert.IsTrue(_jump.IsCharging);

            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _jumps > 0, 0.5f);
            Assert.AreEqual(1, _jumps, "letting go jumps");
        }

        [UnityTest]
        public IEnumerator PressesWhileLocked_DoNothing()
        {
            WideDeck();
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();

            _physics.MovementLocked = true;
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(30);
            Assert.AreEqual(0, _chargeStarts, "no charge while locked");
            Assert.IsFalse(_jump.IsCharging);
            Assert.AreEqual(0, _jumps);

            _physics.MovementLocked = false;
            yield return Frames(2);
            Assert.AreEqual(1, _chargeStarts, "Space still held: it charges once unlocked");

            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _jumps > 0, 0.5f);
            Assert.AreEqual(1, _jumps);
        }

        #region The arena and the rider

        /// <summary>A long slope of plain boxes falling Grade a metre toward +Z, its top through the origin.</summary>
        private void Slope()
        {
            GameObject slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(slope);
            slope.name = "Slope";
            float angle = Mathf.Atan(Grade) * Mathf.Rad2Deg;
            Quaternion tilt = Quaternion.Euler(angle, 0f, 0f);
            slope.transform.rotation = tilt;
            slope.transform.position = tilt * new Vector3(0f, -0.5f, 100f);
            slope.transform.localScale = new Vector3(40f, 1f, 400f);
        }

        /// <summary>The slope and a kicker on it, level, its entry at KickerZ sunk 0.1 m. Returns the lip in world space.</summary>
        private Vector3 KickerOnSlope(ParkPiece piece)
        {
            Slope();
            GameObject kicker = ParkFeatureBuilder.BuildKicker(piece, null);
            _made.Add(kicker);
            kicker.transform.position = new Vector3(0f, -Grade * KickerZ, KickerZ);
            ParkFeatureBuilder.GetKickerDims(piece, out _, out float zLip, out float yLip, out _, out _);
            return kicker.transform.TransformPoint(new Vector3(0f, yLip, zLip));
        }

        private void WideDeck()
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            deck.name = "WideDeck";
            deck.transform.position = new Vector3(0f, -0.5f, 0f);
            deck.transform.localScale = new Vector3(120f, 1f, 120f);
        }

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
            _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
        }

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
                _jumpFeet = _rider.transform.position;
            };
            _jump.OnChargeStart += () => _chargeStarts++;
            _jump.OnPerfectPop += points =>
            {
                _perfectPops++;
                _perfectPoints = points;
                _scoreAtPop = _manager.CurrentRun.TrickScore;
            };
        }

        /// <summary>Space down for one frame and up.</summary>
        private IEnumerator Tap()
        {
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
        }

        /// <summary>Frames until the condition holds, noting whether a pop was ever armed.</summary>
        private IEnumerator WatchUntil(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until)
            {
                if (_jump.TakeoffArmed) _armedEver = true;
                yield return null;
            }
        }

        /// <summary>The highest the feet reach before the board comes down again.</summary>
        private IEnumerator WatchPeak(System.Action<float> peak)
        {
            float top = _rider.transform.position.y;
            float until = Time.time + 4f;
            yield return null;
            while (!_physics.IsGrounded && Time.time < until)
            {
                top = Mathf.Max(top, _rider.transform.position.y);
                yield return null;
            }
            peak(top);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }

        #endregion
    }
}
