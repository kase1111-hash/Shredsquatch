using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// What hangs behind a board riding a mountain built in code: snow dust while it is on the snow,
    /// a ring of it round a landing and a fall, held by a pause and gone with a new run, the title or a
    /// long teleport; and the board trail, laid on the snow and not in the air. Each in one draw.
    /// Every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class SnowDustTests
    {
        private const float StartZ = 40f;
        private const float RideSpeed = 14f;    // m/s: 50 km/h
        private const float JumpSpeed = 6f;     // m/s up

        // The player's own progress: what is ridden and unlocked here must not count as theirs
        private static readonly string[] Kept = { "PlayerProgress", "Achievements", "LocalLeaderboard" };
        private readonly Dictionary<string, string> _savedPrefs = new Dictionary<string, string>();

        private GameObject _managerObject;
        private GameObject _terrainObject;
        private GameObject _tracksObject;
        private GameObject _dustObject;
        private GameObject _rider;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private SnowboardPhysics _physics;
        private PlayerController _player;
        private SnowDust _dust;
        private BoardTrailType _savedTrail;
        private float _savedCaptureDeltaTime;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedPrefs.Clear();
            foreach (string key in Kept)
            {
                if (PlayerPrefs.HasKey(key)) _savedPrefs[key] = PlayerPrefs.GetString(key);
            }
            _savedTrail = GameSettings.BoardTrail;
            GameSettings.BoardTrail = BoardTrailType.None;
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;

            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
            yield return null;

            _rider = new GameObject("Player");
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, StartZ);

            _terrainObject = new GameObject("TerrainGenerator");
            _terrain = _terrainObject.AddComponent<TerrainGenerator>();
            _terrain.Features.Enabled = false;
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(0f, StartZ, out float ground), "the start should be on loaded snow");
            _rider.transform.position = new Vector3(0f, ground + 0.05f, StartZ);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            _player = _rider.AddComponent<PlayerController>();
            _manager.SetPlayerReference(_rider.transform);

            // Where the chase view would be
            var view = new GameObject("MainCamera") { tag = "MainCamera" };
            view.transform.SetParent(_rider.transform, false);
            view.transform.localPosition = new Vector3(0f, 2.7f, -4.5f);
            view.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            view.AddComponent<Camera>();

            _tracksObject = new GameObject("SnowTracks");
            SnowTrackSystem tracks = _tracksObject.AddComponent<SnowTrackSystem>();
            tracks.SetTerrain(_terrain);
            tracks.SetPlayer(_rider);
            _dustObject = new GameObject("SnowDust");
            _dust = _dustObject.AddComponent<SnowDust>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            if (_rider != null) Object.Destroy(_rider);
            if (_dustObject != null) Object.Destroy(_dustObject);
            if (_tracksObject != null) Object.Destroy(_tracksObject);
            if (_terrainObject != null) Object.Destroy(_terrainObject);
            if (_managerObject != null) Object.Destroy(_managerObject);
            yield return null;
            GameSettings.BoardTrail = _savedTrail;
            foreach (string key in Kept)
            {
                if (_savedPrefs.TryGetValue(key, out string kept)) PlayerPrefs.SetString(key, kept);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator RidingRaisesDust_InOneDraw()
        {
            Assert.AreEqual(0, _dust.Alive);
            Assert.IsFalse(_dust.Renderer.enabled, "nothing in the air, nothing drawn");

            yield return Ride(90);
            Assert.Greater(_dust.Alive, 3);
            Assert.IsTrue(_dust.Renderer.enabled);
            Assert.AreEqual(SoftTrailMaterial.DustQueue, _dust.Renderer.sharedMaterial.renderQueue);
            Assert.AreEqual(1, _dust.Renderer.sharedMaterials.Length);

            // Beside or behind the board, near the snow
            Assert.IsTrue(_dust.TryNewest(out Vector3 at));
            Vector3 from = at - _rider.transform.position;
            Assert.Less(from.magnitude, 5f);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(at.x, at.z, out float snow));
            Assert.That(at.y - snow, Is.InRange(0f, 2f));
        }

        [UnityTest]
        public IEnumerator InTheAirThereIsNoMore_AndALandingThrowsUpARing()
        {
            yield return Ride(60);
            yield return UntilGrounded(120);
            _physics.ApplyJumpForce(JumpSpeed);
            yield return null;
            Assert.IsFalse(_physics.IsGrounded);

            // What the board raised goes; nothing comes after it
            int alive = int.MaxValue;
            int frames = 0;
            while (!_physics.IsGrounded && frames++ < 360)
            {
                Assert.LessOrEqual(_dust.Alive, alive, "nothing is raised in the air");
                alive = _dust.Alive;
                yield return null;
            }
            Assert.Greater(frames, 20, "a real jump");
            for (int i = 0; i < 4; i++) yield return null;
            Assert.GreaterOrEqual(_dust.Alive, alive + 5, "the landing's ring");
        }

        [UnityTest]
        public IEnumerator AFallThrowsSnowUp()
        {
            yield return Ride(60);
            yield return UntilGrounded(120);
            _dust.ClearAll();
            var crash = _rider.GetComponent<CrashHandler>();
            Assert.IsTrue(crash.Knockdown(_rider.transform.position - _rider.transform.forward, 60f));
            Assert.GreaterOrEqual(_dust.Alive, 5);
        }

        [UnityTest]
        public IEnumerator APauseHoldsIt_ANewRunAndTheTitleClearIt()
        {
            yield return Ride(90);
            _manager.PauseGame();
            yield return null;
            int alive = _dust.Alive;
            Assert.Greater(alive, 0);
            Assert.IsTrue(_dust.TryNewest(out Vector3 at));
            for (int i = 0; i < 90; i++) yield return null;
            Assert.AreEqual(alive, _dust.Alive, "it hangs in the air");
            Assert.IsTrue(_dust.TryNewest(out Vector3 later));
            Assert.AreEqual(0f, (later - at).magnitude, 1e-4f);
            Assert.IsTrue(_dust.Renderer.enabled);

            _manager.StartRun(GameMode.Standard);
            Assert.AreEqual(0, _dust.Alive, "a new run starts in clear air");
            Assert.IsFalse(_dust.Renderer.enabled);

            _dust.Puff(_rider.transform.position, Vector3.zero, 4, 1f, 1f);
            Assert.AreEqual(4, _dust.Alive);
            _manager.ReturnToMenu();
            Assert.AreEqual(0, _dust.Alive);
        }

        [UnityTest]
        public IEnumerator PutDownFarAway_TheDustStaysBehindAndIsGone()
        {
            yield return Ride(90);
            Assert.Greater(_dust.Alive, 0);
            Vector3 from = _rider.transform.position;
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(from.x, from.z + 60f, out float ground));
            _player.TeleportTo(new Vector3(from.x, ground + 0.05f, from.z + 60f), _rider.transform.rotation);
            yield return null;
            Assert.AreEqual(0, _dust.Alive);
        }

        [UnityTest]
        public IEnumerator TheTrailIsLaidOnTheSnow_NotInTheAir_AndHeldByAPause()
        {
            _manager.Progress.BestDistance = 26f;
            BoardTrail trail = _rider.AddComponent<BoardTrail>();
            GameSettings.BoardTrail = BoardTrailType.Fire;
            yield return null;
            Assert.AreEqual(BoardTrailType.Fire, trail.CurrentTrail);
            Assert.AreEqual(0, trail.Fx.Triangles, "none at the title");

            yield return Ride(90);
            yield return UntilGrounded(120);
            yield return null;
            Assert.IsTrue(trail.IsLaying);
            Assert.Greater(trail.Fx.Triangles, 50);

            _manager.PauseGame();
            yield return null;
            int count = trail.Fx.Path.Count;
            float age = trail.Fx.Path.At(count - 1).Age;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(count, trail.Fx.Path.Count);
            Assert.AreEqual(age, trail.Fx.Path.At(count - 1).Age, 1e-5f);
            Assert.Greater(trail.Fx.Triangles, 50, "it hangs as it was");
            _manager.ResumeGame();
            yield return null;

            _physics.ApplyJumpForce(JumpSpeed);
            yield return null;
            yield return null;
            Assert.IsFalse(_physics.IsGrounded);
            Assert.IsFalse(trail.IsLaying);

            _manager.StartRun(GameMode.Standard);
            yield return null;
            Assert.LessOrEqual(trail.Fx.Path.Count, 3, "nothing of the last run's");
        }

        private IEnumerator Ride(int frames)
        {
            _manager.StartRun(GameMode.Standard);
            _physics.ApplyBoost(RideSpeed);
            for (int i = 0; i < frames; i++) yield return null;
        }

        private IEnumerator UntilGrounded(int frames)
        {
            for (int i = 0; i < frames && !_physics.IsGrounded; i++) yield return null;
            Assert.IsTrue(_physics.IsGrounded, "the rider should be on the snow");
        }
    }
}
