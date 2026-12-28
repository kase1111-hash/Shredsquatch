using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A mine shaft ridden (MineShaftBuilder, RailLineBuilder, TwinRailRules) on an even slope: who slips toward the other rail
    /// lands on it and grinds on, who slips the other way at speed or steers into the wall is wrecked, a slow one scrapes along
    /// it, and the mountain over it turns a rider who misses the way in along its flank. A rider put together in code on a simulated keyboard; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class MineShaftRideTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const float Grade = 0.23f;
        private const int Ground = 8, Player = 9;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private RailGrindController _grind;
        private CrashHandler _crash;
        private MineShaft _shaft;
        private Keyboard _keyboard;
        private Key _held;

        private int _seconds, _starts, _fails, _paid;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _seconds = _starts = _fails = _paid = 0;
            _held = Key.None;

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

        #region The rails

        [UnityTest]
        public IEnumerator ASlipTowardTheOtherRail_LandsOnIt_AndIsTheSameGrind([Values(-1, 1)] int side)
        {
            Random.InitState(7);
            Shaft(true);
            yield return SetOff(new Vector3(side * (float)MineShaftShape.RailAcross, 0f, 20f), Difficulty.Normal);
            _physics.ApplyBoost(12f);
            yield return Until(() => _grind.IsLineGrinding, 6f);
            Assert.IsTrue(_grind.IsLineGrinding, "riding up the ramp grinds the rail");

            // Balanced until well inside, then leant over inward
            yield return RideUntil(() => At.z > 80f, 12f);
            Assert.AreEqual(UnderKind.Mine, IndoorZone.Tunnel);
            Assert.IsNull(IndoorZone.Current, "a mine is no building: the chase goes on");
            int points = _manager.CurrentRun.TrickScore;
            Steer(side > 0 ? Key.A : Key.D);
            yield return Until(() => _seconds > 0 || _crash.IsDown || _fails > 0, 8f);
            Steer(Key.None);

            Assert.IsFalse(_crash.IsDown);
            Assert.AreEqual(1, _seconds, "caught");
            Assert.AreEqual(0, _fails);
            Assert.IsTrue(_grind.IsLineGrinding);
            Assert.GreaterOrEqual(_manager.CurrentRun.TrickScore, points + TwinRailRules.Points);
            yield return RideUntil(() => At.z > 150f, 12f);
            Assert.IsTrue(_grind.IsLineGrinding, "and grinding on");
            Assert.AreEqual(-side * (float)MineShaftShape.RailAcross, At.x, 0.3f, "on the other rail");
            Assert.AreEqual(1, _starts, "all of it one grind");

            yield return RideUntil(() => _paid > 0 || _fails > 0, 30f);
            Assert.AreEqual(0, _fails);
            Assert.AreEqual(1, _paid, "paid once, at its end");
            Assert.Greater(At.z, (float)MineShaftShape.Exit);
        }

        [UnityTest]
        public IEnumerator ASlipTheOtherWay_AtSpeed_EndsOnTheWall()
        {
            Shaft(true);
            yield return SetOff(new Vector3((float)MineShaftShape.RailAcross, 0f, 20f), Difficulty.Normal);
            _physics.ApplyBoost(22f);
            yield return Until(() => _grind.IsLineGrinding, 6f);
            yield return RideUntil(() => At.z > 80f, 12f);
            Steer(Key.D);
            yield return Until(() => _crash.IsDown || _seconds > 0, 8f);
            Steer(Key.None);
            Assert.AreEqual(0, _seconds);
            Assert.IsTrue(_crash.IsDown);
            Assert.AreEqual(WipeoutCause.Obstacle, _crash.LastCause);
        }

        #endregion

        #region The walls

        [UnityTest]
        public IEnumerator IntoTheWall_AtSpeedIsAWipeout_SlowIsAScrape([Values(true, false)] bool fast)
        {
            Shaft(false);
            yield return SetOff(new Vector3(1.4f, 0f, 100f), Difficulty.Normal);
            if (fast) Go(80f, 15f);
            else Go(20f, 10f);
            float furthest = 0f;
            for (int i = 0; i < 50 && !_crash.IsDown; i++)
            {
                yield return null;
                furthest = Mathf.Max(furthest, At.x);
            }
            Assert.AreEqual(fast, _crash.IsDown);
            Assert.Less(At.x, (float)MineShaftShape.HalfInside, "never through it");
            Assert.Greater(furthest, (float)MineShaftShape.HalfInside - 0.6f, "they did meet it");
        }

        #endregion

        #region The mountain

        [UnityTest]
        public IEnumerator BesideTheMouth_TheRockTurnsARiderAlongIt()
        {
            Shaft(false);
            yield return SetOff(new Vector3(12f, 0f, 0f), Difficulty.Normal);
            Go(90f, 0f);
            Crag rock = MineMountain.Of(in _shaft.Ride);
            for (int i = 0; i < 900 && At.z < 215f; i++)
            {
                yield return null;
                Vector3 at = At;
                Assert.IsFalse(_crash.IsDown, "at " + at);
                Assert.IsFalse(rock.Covers(at.x, at.z, -0.6), "in the rock at " + at);
                Assert.AreEqual(UnderKind.None, IndoorZone.Tunnel, "at " + at);
            }
            Assert.GreaterOrEqual(At.z, 215f, "held at " + At);
            Assert.Greater(At.x, (float)MineMountain.HalfAt(200), "along its flank");
        }

        [UnityTest]
        public IEnumerator SteeredIntoTheMountain_AtSpeed_IsAWipeout()
        {
            Shaft(false);
            yield return SetOff(new Vector3((float)MineMountain.HalfAt(150) + 12f, 0f, 130f), Difficulty.Normal);
            Go(100f, -40f);
            for (int i = 0; i < 180 && !_crash.IsDown; i++) yield return null;
            Assert.IsTrue(_crash.IsDown, "at " + At);
            Assert.AreEqual(WipeoutCause.Obstacle, _crash.LastCause);
            Assert.IsFalse(MineMountain.Of(in _shaft.Ride).Covers(At.x, At.z, -1.5), "never into it");
        }

        #endregion

        #region The mine and the rider

        private Vector3 At => _rider.transform.position;

        private static float Floor(float z) => -Grade * z;

        /// <summary>An even slope through the origin with the solid parts of a shaft and its mountain on it, its strip from z 0, and its two rails if asked.</summary>
        private void Shaft(bool rails)
        {
            GameObject slope = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(slope);
            slope.name = "Slope";
            slope.layer = Ground;
            Quaternion tilt = Quaternion.Euler(Mathf.Atan(Grade) * Mathf.Rad2Deg, 0f, 0f);
            slope.transform.rotation = tilt;
            slope.transform.position = tilt * new Vector3(0f, -0.5f, 200f);
            slope.transform.localScale = new Vector3(160f, 1f, 600f);

            var parent = new GameObject("Chunk");
            _made.Add(parent);
            var chunk = parent.AddComponent<TerrainChunk>();
            var ride = new BigRide { Kind = BigRideKind.MineShaft, X = 0, Z = 0, Side = 1, Id = 5 };
            _shaft = new MineShaft(in ride, (x, z) => -Grade * z, 0, 0);
            for (int part = 0; part < MineShaft.Parts; part++) MineShaftBuilder.Begin(_shaft, part, chunk);

            // The mountain as the terrain stands it there (TerrainGenerator.Mines)
            RockFaceArt.Built mountain = MineMountainArt.Body("MineMountain", in ride, _shaft);
            RockFaceBuilder face = RockFaceBuilder.Begin(mountain, chunk, true);
            face.gameObject.AddComponent<LodgeWall>();
            face.AddSolid(mountain);
            if (!rails) return;

            var left = new RailLineBuilder.Job(parent.transform, _shaft.Rail(-1, true), null);
            var right = new RailLineBuilder.Job(parent.transform, _shaft.Rail(1, true), null);
            while (left.Step()) { }
            while (right.Step()) { }
            Assert.AreEqual(left.Pieces.Count, right.Pieces.Count);
            for (int i = 0; i < left.Pieces.Count; i++)
            {
                left.Pieces[i].Twin = right.Pieces[i];
                right.Pieces[i].Twin = left.Pieces[i];
            }
        }

        /// <summary>The rider at x and z, y over the slope there, and a run begun.</summary>
        private IEnumerator SetOff(Vector3 at, Difficulty difficulty)
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.layer = Player;
            _rider.transform.SetPositionAndRotation(new Vector3(at.x, Floor(at.z) + at.y + 0.1f, at.z), Quaternion.identity);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _physics.GroundMask = 1 << Ground;
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _grind = _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();

            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;
            _manager.StartRun(GameMode.Standard, difficulty);
            for (int i = 0; i < 3; i++) yield return null;

            _grind.OnSecondRail += points => _seconds++;
            _grind.OnGrindStart += name => _starts++;
            _grind.OnGrindFail += () => _fails++;
            _grind.OnGrindComplete += points => _paid++;
        }

        private void Go(float kmh, float degrees)
        {
            _rider.transform.rotation = Quaternion.Euler(0f, degrees, 0f);
            _physics.ApplyBoost(kmh / 3.6f - _physics.CurrentSpeed);
        }

        // Holds one key, or none, down
        private void Steer(Key key)
        {
            if (key == _held) return;
            // The whole keyboard at once: a key let go by itself can stay down, and the next one only cancels it out
            InputSystem.QueueStateEvent(_keyboard, key == Key.None ? new KeyboardState() : new KeyboardState(key));
            InputSystem.Update();
            _held = key;
        }

        /// <summary>Steers against the lean until the condition holds or the seconds of game time have passed.</summary>
        private IEnumerator RideUntil(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until)
            {
                bool leans = _grind.IsGrinding && Mathf.Abs(_grind.Balance) > 0.06f;
                Steer(!leans ? Key.None : _grind.Balance > 0f ? Key.D : Key.A);
                yield return null;
            }
            Steer(Key.None);
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }

        #endregion
    }
}
