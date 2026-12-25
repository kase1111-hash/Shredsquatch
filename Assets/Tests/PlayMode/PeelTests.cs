using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A rider on the bare mountain and a peel on the snow in front of the board: over it, they go down in the shortest
    /// wipeout there is and get up again, the peel is used up, and in the air they clear it. Every frame is 1/60 s of
    /// game time.
    /// </summary>
    [TestFixture]
    public class PeelRiderTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float StartZ = 40f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<Vector3> _lying = new List<Vector3>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private PeelDirector _peels;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            ControlScheme.SetTouch(false);
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            SecretCode.Set(false);
            _manager = Make("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so the rider's actions let go of the devices
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            SecretCode.Set(false);
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator OverAPeel_TheRiderGoesDown_TheShortWay_AndTheHastenedWay([Values(false, true)] bool hastened)
        {
            yield return Riding(60f);
            SecretCode.Set(hastened);
            Drop(27f);
            Assert.AreEqual(1, _peels.Lying);

            yield return Until(() => _crash.IsDown, 2f);
            Assert.IsTrue(_crash.IsDown, "over it and down");
            float from = Time.time;
            Assert.AreEqual(WipeoutPhase.Tumble, _crash.Phase);
            Assert.AreNotEqual(0f, _crash.Tumble.Spin, "round and round");
            Assert.AreEqual(0, _peels.Lying, "the peel is used up");
            Assert.IsTrue(_physics.MovementLocked);

            yield return Until(() => !_crash.IsDown, 4f);
            Assert.IsFalse(_crash.IsDown, "up again without a press");
            float full = WipeoutRules.PlanSlip(60f, 1).LockedFor;
            Assert.AreEqual(hastened ? full * WipeoutRules.HastenedShare : full, Time.time - from, 5f * Frame);
            Assert.IsFalse(_physics.MovementLocked, "the controls are back");
        }

        [UnityTest]
        public IEnumerator OverOneThatOnlyJustLanded_TheRiderRidesOn()
        {
            yield return Riding(60f);
            Drop(9f);
            float peelZ = Lying().z;
            yield return Until(() => _rider.transform.position.z > peelZ + 2f, 2f);
            Assert.Greater(_rider.transform.position.z, peelZ, "over it");
            Assert.IsFalse(_crash.IsDown, "a light throw that misses is no trap for whoever threw it");
            Assert.AreEqual(1, _peels.Lying, "it lies there for the next one");
        }

        [UnityTest]
        public IEnumerator InTheAir_ThePeelIsCleared()
        {
            yield return Riding(60f);
            Drop(27f);
            float peelZ = Lying().z;

            // A hop's worth of height from just before it until past it
            yield return Until(() => _rider.transform.position.z > peelZ - 3f, 2f);
            Assert.IsFalse(_crash.IsDown);
            float highest = 0f;
            while (_rider.transform.position.z < peelZ + 2f && _rider.transform.position.z > StartZ)
            {
                Vector3 at = _rider.transform.position;
                if (highest < 0.1f)
                {
                    _rider.GetComponent<CharacterController>().enabled = false;
                    _rider.transform.position = at + Vector3.up * 2f;
                    _rider.GetComponent<CharacterController>().enabled = true;
                    highest = 2f;
                }
                yield return null;
                Assert.IsFalse(_crash.IsDown, "over it, not on it");
            }
            Assert.AreEqual(1, _peels.Lying, "it lies there still");
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        // A peel metres ahead of the board, on the line it takes
        private void Drop(float metres)
        {
            Vector3 way = _physics.Velocity;
            way.y = 0f;
            Vector3 at = _rider.transform.position + way.normalized * metres;
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(at.x, at.z, out float ground));
            ToyEvents.DropPeel(new Vector3(at.x, ground, at.z));
        }

        private Vector3 Lying()
        {
            _peels.GetLying(_lying);
            Assert.AreEqual(1, _lying.Count);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(_lying[0].x, _lying[0].z, out float ground));
            Assert.AreEqual(ground, _lying[0].y, 0.05f, "on the snow");
            return _lying[0];
        }

        private IEnumerator Riding(float kmh)
        {
            _rider = Make("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();

            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.Features.Enabled = false;
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(0f, StartZ, out float ground));
            _rider.transform.position = new Vector3(0f, ground + 0.05f, StartZ);

            _peels = Make("GameModes").AddComponent<PeelDirector>();
            _peels.SetPlayer(_rider);
            _peels.SetTerrain(_terrain);

            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;
            _manager.StartRun(GameMode.Standard);
            for (int i = 0; i < 3; i++) yield return null;

            _physics.ApplyBoost(Mathf.Max(0f, kmh - _physics.CurrentSpeedKmh) / 3.6f);
            yield return Until(() => _physics.IsGrounded, 1f);
            Assert.IsTrue(_physics.IsGrounded, "the rider should be on the snow");
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }
    }

    /// <summary>
    /// The peels themselves and the others on them, on no mountain at all: three at most, the world moving back under
    /// them, a clean slope for a new run, and the business mogul and the Sasquatch going down.
    /// </summary>
    [TestFixture]
    public class PeelTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<Vector3> _lying = new List<Vector3>();
        private float _savedCaptureDeltaTime;
        private GameManager _game;
        private GameObject _rider;
        private PeelDirector _peels;
        private int _paid;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            CourseOrigin.Reset();
            _paid = 0;
            _game = Make("GameManager").AddComponent<GameManager>();
            yield return null;
            _game.OnTargetScored += Count;

            _rider = Make("Rider");
            _rider.AddComponent<PowerupManager>();
            _game.SetPlayerReference(_rider.transform);
            _peels = Make("GameModes").AddComponent<PeelDirector>();
            _peels.SetPlayer(_rider);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_game != null) _game.OnTargetScored -= Count;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            CourseOrigin.Reset();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            yield return null;
        }

        private void Count(TargetScore score) => _paid += score.Points;

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator ThreeAtMost_TheOldestGoes_AndANewRunIsClean()
        {
            _game.StartRun(GameMode.Standard);
            yield return null;
            for (int i = 0; i < 4; i++)
            {
                ToyEvents.DropPeel(new Vector3(10f + 3f * i, 0f, 20f));
                yield return Frames(10);
                Assert.AreEqual(Mathf.Min(i + 1, 3), _peels.Lying);
            }
            _peels.GetLying(_lying);
            foreach (Vector3 at in _lying) Assert.Greater(at.x, 12f, "the first one down is the one that went");

            _game.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(0, _peels.Lying, "clean snow for a new run");
        }

        [UnityTest]
        public IEnumerator FarBehind_ItIsTakenAway()
        {
            _game.StartRun(GameMode.Standard);
            yield return null;
            ToyEvents.DropPeel(new Vector3(5f, 0f, 10f));
            yield return Frames(30);
            Assert.AreEqual(1, _peels.Lying);
            _rider.transform.position = new Vector3(0f, 0f, 10f + PeelRules.KeptBehind + 20f);
            yield return Frames(3);
            Assert.AreEqual(0, _peels.Lying);
        }

        [UnityTest]
        public IEnumerator TheWorldMovesBack_AndThePeelWithIt()
        {
            _game.StartRun(GameMode.Standard);
            yield return null;
            ToyEvents.DropPeel(new Vector3(6f, 2f, 5000f));
            yield return Frames(20);
            _peels.GetLying(_lying);
            double before = CourseOrigin.CourseZ(_lying[0].z);

            CourseOrigin.Shift(4096.0, -896.0);
            _peels.GetLying(_lying);
            Assert.AreEqual(before, CourseOrigin.CourseZ(_lying[0].z), 0.01, "the same place on the course");
            Assert.AreEqual(5000f - 4096f, _lying[0].z, 0.1f, "and nearer the world's middle");
            yield return Frames(3);
            _peels.GetLying(_lying);
            Assert.AreEqual(1, _lying.Count);
            Assert.AreEqual(5000f - 4096f, _lying[0].z, 0.1f);
        }

        [UnityTest]
        public IEnumerator TheBusinessMogul_SlipsForNothing_AndRidesOn()
        {
            var npcs = Make("NpcRiders").AddComponent<NpcDirector>();
            npcs.SetPlayer(_rider);
            yield return null;
            _game.StartRun(GameMode.Standard);
            yield return null;
            float inside = (float)CourseMap.SectionStart(CourseSection.Moguls, 0) + 540f;
            Assert.IsTrue(MogulRules.TryGetSection(inside, out float start, out _, out _));
            _rider.transform.position = new Vector3(0f, 0f, start + 10f);
            yield return Frames(3);
            NpcRider mogul = npcs.Mogul;
            Assert.IsNotNull(mogul);

            // Put down in front of him again and again: he weaves between the bumps
            for (int i = 0; i < 60 * 10 && !mogul.IsMugged; i++)
            {
                if (i % 40 == 0) ToyEvents.DropPeel(mogul.transform.position + mogul.transform.forward * Mathf.Max(3f, mogul.Speed * 0.45f));
                _rider.transform.position = mogul.transform.position - new Vector3(0f, 0f, 40f);
                yield return null;
            }
            Assert.IsTrue(mogul.IsMugged, "over it he goes");
            Assert.AreEqual(0, _paid, "and nobody is paid for it");
            Assert.IsFalse(_rider.GetComponent<PowerupManager>().HasGoldSkis, "nor given his skis");
        }

        [UnityTest]
        public IEnumerator TheSasquatch_SlipsIntoADaze_ForNoPoints_AndRunsOn()
        {
            var beast = Make("Sasquatch").AddComponent<SasquatchAI>();
            beast.SetPlayerReference(_rider.transform);
            _peels.SetSasquatch(beast);
            yield return null;
            Assert.IsFalse(beast.Slip(), "nothing to slip before it is on the hunt");
            _game.StartRun(GameMode.Standard);
            yield return null;
            _rider.transform.position = new Vector3(0f, 0f, (ChaseRules.SpawnKm + 0.2f) * 1000f);
            for (int i = 0; i < 60 && !beast.IsActive; i++) yield return null;
            Assert.IsTrue(beast.IsActive, "it comes");

            // Well behind the rider and up to its pace
            beast.transform.position = _rider.transform.position - new Vector3(0f, 0f, 90f);
            yield return Frames(60);
            Assert.Less(PeelRules.LeastSpeed, beast.Velocity.magnitude, "running");

            for (int i = 0; i < 60 * 5 && !beast.IsStunned; i++)
            {
                if (i % 40 == 0) ToyEvents.DropPeel(beast.transform.position + beast.Velocity * 0.45f);
                yield return null;
            }
            Assert.IsTrue(beast.IsStunned, "dazed, as by a snowball");
            Assert.AreEqual(0, _paid, "for no points");
            bool spun = false;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                spun |= Mathf.Abs(beast.SlipYaw) > 45f;
            }
            Assert.IsTrue(spun, "round it goes");

            for (int i = 0; i < 60 * 6 && beast.IsStunned; i++) yield return null;
            Assert.IsFalse(beast.IsStunned, "and on again");
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, beast.SlipYaw), 3f, "facing the way it runs");
            Assert.IsFalse(beast.Slip(), "not again so soon: it is still shaking it off");
        }
    }
}
