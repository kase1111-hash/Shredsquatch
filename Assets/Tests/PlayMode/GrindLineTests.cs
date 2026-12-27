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
    /// Contact grind lines: riding up the ramp grinds the whole line on top of it and pays by the
    /// metre, a rider under the line passes beneath it, a rider coming down onto it from the air
    /// grinds it, and a knock-off drops the rider through to the snow. A rider put together in
    /// code on a simulated keyboard; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class GrindLineTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float Grade = 0.23f;
        private const float LineZ = 40f;
        private const float Ramp = 2.5f;
        private const float Length = 12f;
        private const float Top = 1.05f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private JumpController _jump;
        private RailGrindController _grind;
        private GrindSurface _line;

        private int _grindsPaid;
        private int _grindPoints;
        private int _grindFails;
        private readonly List<LastTrick> _noted = new List<LastTrick>();   // the grinds TrickController told of
        private int _linesDropped;
        private GrindSurface _droppedLine;
        private int _lands;

        [SetUp]
        public override void Setup()
        {
            base.Setup();

            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)

            InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;

            _grindsPaid = 0;
            _grindPoints = 0;
            _grindFails = 0;
            _noted.Clear();
            _linesDropped = 0;
            _droppedLine = null;
            _lands = 0;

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
        public IEnumerator RidingOntoTheLowEnd_GrindsTheWholeLine()
        {
            SlopeWithFence(false, 0f);
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            _physics.ApplyBoost(12f);

            yield return Until(() => _grind.IsLineGrinding, 8f);
            Assert.IsTrue(_grind.IsLineGrinding, "riding up the ramp grinds the line");
            Assert.AreSame(_line, _grind.CurrentSurface);
            Assert.AreSame(_line, _grind.LastLine);
            Assert.AreEqual(0f, _grind.SinceLeftLine);

            while (_grind.IsLineGrinding)
            {
                Vector3 feet = _rider.transform.position;
                // Along the top run; past its end the grind's exit grace lets the rider carry on
                // falling at the line's pitch, below the end's height, before the grind closes
                if (feet.z > LineZ + Ramp && feet.z <= LineZ + Ramp + Length)
                {
                    Assert.AreEqual(_line.LineHeightAt(feet), feet.y, 0.15f, "on top of the line at z " + feet.z.ToString("F1"));
                }
                yield return null;
            }
            yield return Until(() => _grindsPaid > 0, 0.5f);

            Assert.AreEqual(1, _grindsPaid, "the grind pays once");
            float metres = Ramp + Length;
            Assert.GreaterOrEqual(_grindPoints,
                Mathf.FloorToInt(0.9f * GrindLineRules.PointsPerMetre(RailType.FenceRail) * metres) + Constants.Box.ClearBonus,
                "by the metre, and cleared");
            Assert.Greater(_grind.SinceLeftLine, 0f);
            Assert.AreEqual(1, _noted.Count, "and is the last trick");
            Assert.AreEqual("Fence Rail", _noted[0].Name);
            Assert.AreEqual(_grindPoints, _noted[0].Points);
            Assert.IsTrue(_noted[0].IsTrick);
            Assert.AreEqual(1, _noted[0].ComboCount, "a link of the combo");
            Assert.IsFalse(_grind.LastWasTransfer);

            yield return Frames(60);
            foreach (BoxCollider deck in _line.DeckColliders) Assert.IsFalse(deck.enabled, deck.name + " closes behind the rider");
        }

        [UnityTest]
        public IEnumerator StandingUnderTheLine_PassesUnderIt()
        {
            SlopeWithFence(false, 0f);
            float z = LineZ + Ramp + 3f;
            Rider(new Vector3(0.5f, -Grade * z + 0.05f, z));
            yield return SetOff();
            _physics.ApplyBoost(8f);

            float startZ = _rider.transform.position.z;
            float until = Time.time + 3f;
            while (_rider.transform.position.z < startZ + 10f && Time.time < until)
            {
                Assert.IsFalse(_grind.IsGrinding, "no grind from under the line");
                foreach (BoxCollider deck in _line.DeckColliders) Assert.IsFalse(deck.enabled, deck.name + " stays closed");
                yield return null;
            }
            Assert.GreaterOrEqual(_rider.transform.position.z, startZ + 10f, "the rider keeps going under the line");
        }

        [UnityTest]
        public IEnumerator ComingDownOntoTheLine_FromTheAir_Grinds()
        {
            SlopeWithFence(false, 0f);
            float z = LineZ + Ramp + 3f;
            Rider(new Vector3(0f, -Grade * z + Top + 2f, z));
            yield return SetOff();
            _physics.ApplyBoost(6f);

            yield return Until(() => _grind.IsLineGrinding, 1f);
            Assert.IsTrue(_grind.IsLineGrinding, "dropping onto the line grinds it");
        }

        [UnityTest]
        public IEnumerator KnockOff_DropsTheRiderThroughToTheSnow()
        {
            SlopeWithFence(true, 4f);
            Rider(new Vector3(0f, 0.05f, 0f));
            yield return SetOff();
            Assert.IsFalse(_grind.KnockOff(), "not on a line: nothing happens");

            // Put on the high line from the air, moving along it
            float z = LineZ + Ramp + 2f;
            _rider.transform.position = new Vector3(0f, _line.LineHeightAt(new Vector3(0f, 0f, z)) + 0.6f, z);
            Physics.SyncTransforms();
            _physics.ApplyBoost(8f);
            yield return Until(() => _grind.IsLineGrinding, 1.5f);
            Assert.IsTrue(_grind.IsHighGrinding, "riding the high line");
            yield return Frames(10);

            int landsBefore = _lands;
            Assert.IsTrue(_grind.KnockOff(), "knocked off the line");
            Assert.AreEqual(1, _grindFails, "the grind fails");
            Assert.AreEqual(1, _linesDropped);
            Assert.AreSame(_line, _droppedLine);
            Assert.AreEqual(0, _grindsPaid, "no points");
            Assert.IsEmpty(_noted, "and nothing to call a trick");
            GrindLineGate gate = _rider.GetComponent<GrindLineGate>();
            Assert.IsNotNull(gate, "RailGrindController adds the gate");

            float until = Time.time + 1.5f;
            while (_lands == landsBefore && Time.time < until)
            {
                // Dropped until the feet are clear below the line (GrindLineRules.DropOver); the deck
                // stays shut all the way down to the snow
                float below = _line.LineHeightAt(_rider.transform.position) - _rider.transform.position.y;
                if (!_physics.IsGrounded && below <= GrindLineRules.DropClearBelow)
                {
                    Assert.AreSame(_line, gate.Dropped, "the line stays dropped while the rider falls clear of it");
                }
                foreach (BoxCollider deck in _line.DeckColliders) Assert.IsFalse(deck.enabled, "closed under a dropped rider");
                yield return null;
            }
            Assert.Greater(_lands, landsBefore, "the rider lands on the snow");
            Vector3 feet = _rider.transform.position;
            Assert.AreEqual(-Grade * feet.z, feet.y, 0.3f, "on the snow, not the line");
            Assert.IsFalse(_grind.KnockOff());
        }

        /// <summary>A hop off a long line waits for its rider to come back to it and is paid late: the trick landed off it stays the last one.</summary>
        [UnityTest]
        public IEnumerator ATrickOffTheLine_StaysTheLastTrick_ThoughTheLineIsPaidAfterIt()
        {
            SlopeWithFence(false, 1f);
            _line.LineGroup = 77;
            float z = LineZ + Ramp + 1.5f;
            Rider(new Vector3(0f, -Grade * z + Top + 2f, z));
            yield return SetOff();
            var tricks = _rider.GetComponent<TrickController>();
            _physics.ApplyBoost(9f);
            yield return Until(() => _grind.IsLineGrinding, 1f);
            Assert.IsTrue(_grind.IsLineGrinding, "on the line");

            Press(Keyboard.current.spaceKey);
            yield return Frames(18);
            Release(Keyboard.current.spaceKey);
            yield return Until(() => !_grind.IsGrinding && !_physics.IsGrounded, 1f);
            Assert.IsFalse(_grind.IsGrinding, "hopped off");
            Assert.AreEqual(0, _grindsPaid, "and nothing paid yet");

            // Off to the side of it, spinning
            _rider.transform.position += Vector3.right * 4f;
            Physics.SyncTransforms();
            Press(Keyboard.current.dKey);
            int lands = _lands;
            yield return Until(() => _lands > lands, 3f);
            Release(Keyboard.current.dKey);
            Assert.Greater(_lands, lands, "landed");
            Assert.AreEqual(LastTrickKind.Air, tricks.Last.Kind, "a spin was landed");
            string name = tricks.Last.Name;
            int paidBefore = _grindsPaid;

            yield return Frames(60);
            Assert.AreEqual(0, paidBefore, "the line is paid after the landing");
            Assert.AreEqual(1, _grindsPaid, "and it is paid");
            Assert.AreEqual(LastTrickKind.Air, tricks.Last.Kind);
            Assert.AreEqual(name, tricks.Last.Name);
        }

        /// <summary>From one line to another by a jump: the second pays twice, and the combo waits all the way along it.</summary>
        [UnityTest]
        public IEnumerator FromOneLineToAnother_PaysTwice_AndTheComboHolds()
        {
            SlopeWithFence(false, 1f, 45f);
            GrindSurface first = _line;
            GrindSurface second = Fence(4f, false, 1f, 45f);
            float z = LineZ + Ramp + 1.5f;
            Rider(new Vector3(0f, -Grade * z + Top + 2f, z));
            yield return SetOff();
            var tricks = _rider.GetComponent<TrickController>();
            int ended = 0;
            tricks.OnComboEnded += count => ended++;
            _physics.ApplyBoost(9f);
            yield return Until(() => _grind.IsLineGrinding, 1f);
            Assert.AreSame(first, _grind.CurrentSurface);
            float from = _rider.transform.position.z;
            yield return Until(() => _rider.transform.position.z > from + 14f, 3f);
            Assert.IsTrue(_grind.IsLineGrinding, "still on it");

            Press(Keyboard.current.spaceKey);
            yield return Frames(6);
            Release(Keyboard.current.spaceKey);
            yield return Until(() => !_grind.IsGrinding && !_physics.IsGrounded, 1f);
            Assert.IsFalse(_grind.IsGrinding, "hopped off");
            _rider.transform.position += new Vector3(4f, 0.3f, 0f);
            Physics.SyncTransforms();
            yield return Until(() => _grind.IsLineGrinding, 2f);
            Assert.IsTrue(_grind.IsLineGrinding, "down onto the other line");
            Assert.AreSame(second, _grind.CurrentSurface);
            Assert.AreEqual(1, _grindsPaid, "the first is paid now");
            Assert.IsFalse(_grind.LastWasTransfer);
            Assert.AreEqual(1, tricks.ComboCount);

            yield return Until(() => !_grind.IsLineGrinding, 0.9f + ComboRules.ChainWindow);
            Assert.AreEqual(1, tricks.ComboCount, "the combo waits on a rail");
            Assert.AreEqual(0, ended);
            yield return Until(() => _grindsPaid > 1, 6f);
            Assert.AreEqual(2, _grindsPaid);
            Assert.IsTrue(_grind.LastWasTransfer);
            Assert.AreEqual("Rail to Rail", _noted[1].Name);
            Assert.AreEqual(Constants.Score.RailTransferMultiplier, _noted[1].Multiplier, 1e-3f, "one kind of rail twice adds no link: x1, and twice for the transfer");
        }

        #region The arena and the rider

        /// <summary>
        /// A long slope falling Grade a metre toward +Z through the origin, and a fence line on it at
        /// LineZ: a ramp from 0.05 m over the snow to the line Top (plus lift) up, then Length on down
        /// the slope's pitch.
        /// </summary>
        private void SlopeWithFence(bool high, float lift, float length = Length)
        {
            GameObject slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(slope);
            slope.name = "Slope";
            float angle = Mathf.Atan(Grade) * Mathf.Rad2Deg;
            Quaternion tilt = Quaternion.Euler(angle, 0f, 0f);
            slope.transform.rotation = tilt;
            slope.transform.position = tilt * new Vector3(0f, -0.5f, 100f);
            slope.transform.localScale = new Vector3(40f, 1f, 400f);

            _line = Fence(0f, high, lift, length);
        }

        private GrindSurface Fence(float x, bool high, float lift, float length)
        {
            var parent = new GameObject("Lines");
            _made.Add(parent);
            float z0 = LineZ, z1 = LineZ + Ramp, z2 = LineZ + Ramp + length;
            return GrindLineBuilder.Build(parent.transform, new GrindLineSpec
            {
                Kind = high ? RailType.Cable : RailType.FenceRail,
                High = high,
                Points = new[]
                {
                    new Vector3(x, -Grade * z0 + 0.05f + lift, z0),
                    new Vector3(x, -Grade * z1 + Top + lift, z1),
                    new Vector3(x, -Grade * z2 + Top + lift, z2)
                }
            });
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
            _grind = _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
        }

        private IEnumerator SetOff()
        {
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            // Nobody steers here: Easy's balance holds long enough (LongRailTests has the others')
            _manager.StartRun(GameMode.Standard, Difficulty.Easy);
            yield return Frames(3);

            _grind.OnGrindComplete += points =>
            {
                _grindsPaid++;
                _grindPoints = points;
            };
            _grind.OnGrindFail += () => _grindFails++;
            _rider.GetComponent<TrickController>().OnTrickScored += trick =>
            {
                if (trick.Kind == LastTrickKind.Grind) _noted.Add(trick);
            };
            _grind.OnLineDropped += line =>
            {
                _linesDropped++;
                _droppedLine = line;
            };
            _jump.OnLand += (airTime, clean) => _lands++;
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
