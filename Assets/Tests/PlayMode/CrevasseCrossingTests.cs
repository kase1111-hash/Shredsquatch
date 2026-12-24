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
    /// A rider on the glacier's real snow and real holes. Straight down over a ladder's rung at 100 km/h the board skims to
    /// the far lip and rides on; at an easy pace it goes in, and the fall stays between the rung's walls; and
    /// down the middle of a bowl's bridge it rides on snow with a hole on either side. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class CrevasseCrossingTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float Frame = 1f / 60f;
        private const float RunUp = 24f;

        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private CrevasseWatcher _watcher;
        private TerrainGenerator _terrain;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);
            CourseOrigin.Reset();
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            var manager = new GameObject("GameManager");
            _made.Add(manager);
            _manager = manager.AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            if (_rider != null) Object.DestroyImmediate(_rider);
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator AFastRider_SkimsOverARung()
        {
            Rung(out Crevasse rung, out float x);
            yield return RideFrom(x, (float)rung.MinZ - RunUp);

            float far = (float)rung.MaxZ + 1f, fastest = 0f;
            bool overIt = false;
            for (int i = 0; i < 240 && _rider.transform.position.z < far + 10f; i++)
            {
                if (_rider.transform.position.z < rung.MinZ) HoldSpeed(100f);
                yield return null;
                Vector3 p = _rider.transform.position;
                Assert.IsFalse(_watcher.IsFalling, "fell in at z " + (p.z - rung.MinZ) + " m into it");
                if (!GlacierLayout.IsCrevasse(Seed, Settings, p.x, p.z)) continue;
                overIt = true;
                Assert.IsTrue(_terrain.TryGetGroundHeight(p.x, p.z, out float rim));
                Assert.Greater(p.y, rim - 0.3f, "never far under the rim");
                Assert.Less(p.y, rim + 1f, "a skim, not a jump");
                fastest = Mathf.Max(fastest, _physics.CurrentSpeedKmh);
            }

            Assert.IsTrue(overIt, "the ride went over the rung");
            Assert.GreaterOrEqual(_rider.transform.position.z, far, "and past it");
            Assert.Greater(fastest, 85f);
            Assert.Greater(_physics.CurrentSpeedKmh, 60f, "the far lip did not stop the board");
            yield return Until(() => _physics.IsGrounded, 1f);
            Assert.IsTrue(_physics.IsGrounded, "back on the ice");
            Assert.IsFalse(_crash.IsDown, "on its feet");
            Assert.IsFalse(_watcher.IsFalling);
        }

        [UnityTest]
        public IEnumerator ASlowRider_FallsIn_BetweenItsWalls()
        {
            Rung(out Crevasse rung, out float x);
            yield return RideFrom(x, (float)rung.MinZ - 8f);
            for (int i = 0; i < 240 && !_watcher.IsFalling; i++)
            {
                HoldSpeed(35f);
                yield return null;
            }
            Assert.IsTrue(_watcher.IsFalling, "35 km/h is no pace to cross 8 m at");

            float rim = _rider.transform.position.y;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                Vector3 p = _rider.transform.position;
                Assert.IsTrue(GlacierLayout.IsCrevasse(Seed, Settings, p.x, p.z), "in the wall at (" + (p.x - rung.MinX) + ", " + (p.z - rung.MinZ) + ") of the rung");
            }
            Assert.Less(_rider.transform.position.y, rim - 5f, "and down");
        }

        [UnityTest]
        public IEnumerator TheBridge_IsRiddenAsSnow_WithAHoleOnEitherSide()
        {
            Crevasse[] cell = null;
            int left = 0, top = 0, bottom = 0;
            for (int column = -10; column < 10 && cell == null; column++)
            {
                for (int row = 0; row < GlacierLayout.RowsPerField && cell == null; row++)
                {
                    Crevasse[] some = GlacierLayout.PiecesOf(Seed, Settings, column, row);
                    if (GlacierLayout.TryGetBridge(some, out left, out top, out bottom)
                        && Open((left + 1.5f) * 4f, top * 4f - 10f, top * 4f - 1f)) cell = some;
                }
            }
            Assert.IsNotNull(cell, "seed " + Seed + " has a bowl with a clear way in");

            float x = (left + 0.5f * GlacierLayout.BridgeWidth) * 4f;
            yield return RideFrom(x, top * 4f - 8f);
            Assert.Less(_physics.Grip, 1f, "ice above it");
            int onIt = 0;
            for (int i = 0; i < 900 && _rider.transform.position.z < bottom * 4f - 1f; i++)
            {
                HoldSpeed(60f);
                yield return null;
                Assert.IsFalse(_watcher.IsFalling, "the bridge holds");
                Vector3 p = _rider.transform.position;
                if (!_physics.IsGrounded || p.z < top * 4f + 1f) continue;
                onIt++;
                Assert.IsFalse(_terrain.IsDrawnAsIce(p.x, p.z), "drawn as snow");
                Assert.AreEqual(1f, _physics.Grip, 1e-4f, "and gripping as snow");
            }
            Assert.GreaterOrEqual(_rider.transform.position.z, bottom * 4f - 1f, "over it");
            Assert.Greater(onIt, 60);
        }

        #region The glacier and the rider

        /// <summary>A rung that is 8 m deep for 6 m either side of x, with a clear run-up and a clear way on below it.</summary>
        private static void Rung(out Crevasse rung, out float x)
        {
            var found = new List<Crevasse>();
            double from = GlacierLayout.FieldStart(0);
            GlacierLayout.CrevassesInRect(Seed, Settings, -900, from, 900, GlacierLayout.FieldEnd(Seed, 0), found);
            foreach (Crevasse c in found)
            {
                if (c.Kind != CrevasseKind.Ladder) continue;
                for (int qa = c.Left + 1; qa < c.Right - 1; qa++)
                {
                    bool deep = true;
                    for (int side = -1; side <= 1; side++)
                    {
                        int rows = 0;
                        for (int qb = c.Top; qb < c.Bottom; qb++) if (c.ContainsQuad(qa + side, qb)) rows++;
                        deep &= rows == GlacierLayout.RungDepth && c.ContainsQuad(qa + side, c.Top) == c.ContainsQuad(qa, c.Top);
                    }
                    x = (qa + 0.5f) * 4f;
                    if (!deep || !Open(x, (float)c.MinZ - RunUp - 2f, (float)c.MinZ - 1f) || !Open(x, (float)c.MaxZ + 1f, (float)c.MaxZ + 20f)) continue;
                    rung = c;
                    return;
                }
            }
            Assert.Fail("seed " + Seed + " has no rung with a clear run-up");
            rung = default;
            x = 0f;
        }

        // Whole ice down that line, with no crag or anything else that is built in the way
        private static bool Open(float x, float fromZ, float toZ)
        {
            for (float z = fromZ; z <= toZ; z += 2f)
            {
                if (GlacierLayout.IsCrevasse(Seed, Settings, x, z)) return false;
                if (!GlacierLayout.NearCrevasse(Seed, Settings, x, z, GlacierLayout.KeepOut) && TerrainFeatures.IsReserved(Seed, Settings, x, z)) return false;
                if (CragLayout.Blocks(Seed, Settings, x, z, 3.0)) return false;
            }
            return true;
        }

        /// <summary>The mountain round (x, z) built, and the rider set off there, facing straight down.</summary>
        private IEnumerator RideFrom(float x, float z)
        {
            _rider = new GameObject("Player") { tag = "Player" };
            _rider.SetActive(false);
            _rider.transform.position = new Vector3(x, 0f, z);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
            _watcher = _rider.AddComponent<CrevasseWatcher>();

            var ground = new GameObject("TerrainGenerator");
            _made.Add(ground);
            _terrain = ground.AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float snow), "on loaded snow");
            _rider.transform.position = new Vector3(x, snow + 0.05f, z);

            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            _physics.SetTerrain(_terrain);
            _watcher.SetTerrain(_terrain);
            Physics.SyncTransforms();
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            yield return null;
            Assert.IsTrue(_physics.IsGrounded, "standing on the ice");
        }

        private void HoldSpeed(float kmh)
        {
            _physics.ApplyBoost((kmh - _physics.CurrentSpeedKmh) / 3.6f);
        }

        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }

        #endregion
    }
}
