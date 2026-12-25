using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A sleigh ride on a groomed run's real chunks: it comes out ahead of the rider, stands on the snow with nothing solid
    /// on it, sets out, leaves its runners' marks, pays once for a close pass, goes with the world when that moves, and is
    /// gone with the run. The rider is a bare object the test moves.
    /// </summary>
    [TestFixture]
    public class SleighTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private HashSet<GameObject> _before;
        private GameManager _game;
        private TerrainGenerator _terrain;
        private SleighDirector _sleighs;
        private SnowTrackSystem _tracks;
        private Transform _player;
        private SleighRide _ride;
        private float _savedCaptureDeltaTime;

        [SetUp]
        public void SetUp()
        {
            CourseOrigin.Reset();
            _before = new HashSet<GameObject>(Roots());
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject root in Roots())
            {
                if (root != null && !_before.Contains(root) && !root.name.StartsWith("[")) Object.DestroyImmediate(root);
            }
            CourseOrigin.Reset();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
        }

        private static List<GameObject> Roots()
        {
            var roots = new List<GameObject>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.parent == null) roots.Add(t.gameObject);
            }
            return roots;
        }

        // A run with the upper part of the slope's first ride loaded, and the rider a little above it
        private IEnumerator Begin(GameMode mode = GameMode.Standard)
        {
            _game = new GameObject("GameManager").AddComponent<GameManager>();
            _terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;
            Assert.IsTrue(FirstRide(out _ride));

            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            double x = _ride.Way.X(_ride.StartZ);
            for (int cz = Mathf.RoundToInt((float)(_ride.StartZ - 200) / ChunkSize); cz <= Mathf.RoundToInt((float)(_ride.StartZ + 200) / ChunkSize); cz++)
            {
                for (int cx = Mathf.RoundToInt((float)(x - 30) / ChunkSize); cx <= Mathf.RoundToInt((float)(x + 30) / ChunkSize); cx++)
                {
                    generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });
                }
            }
            yield return null;
            Physics.SyncTransforms();

            _player = new GameObject("Player").transform;
            _game.SetPlayerReference(_player);
            _tracks = new GameObject("Tracks").AddComponent<SnowTrackSystem>();
            _tracks.SetTerrain(_terrain);
            _sleighs = new GameObject("Sleighs").AddComponent<SleighDirector>();
            _sleighs.SetPlayer(_player.gameObject);
            _sleighs.SetTerrain(_terrain);
            yield return null;
            Assert.IsNull(_sleighs.Outfit, "nobody before a run");

            _game.StartRun(mode, Difficulty.Easy);
            yield return null;
            Stand(0, _ride.StartZ - 160);
            // It is got ready a piece a frame
            yield return Wait(40);
        }

        private bool FirstRide(out SleighRide ride)
        {
            for (double z = 0; z < 9000; z += 100)
            {
                if (SleighLayout.TryNext(Seed, _terrain.Features, 0, z, 150, 430, 200, out ride)) return true;
            }
            ride = default;
            return false;
        }

        // aside: to the side of the ride's own line
        private void Stand(double aside, double z)
        {
            double x = _ride.Way.X(z) + aside;
            float wz = CourseOrigin.WorldZ(z);
            _player.position = new Vector3((float)x, _terrain.TryGetSurfaceHeight((float)x, wz, out float y) ? y : 0f, wz);
        }

        private static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator ARide_ComesOut_OnTheSnow_GoesDownIt_AndIsGoneWithTheRun()
        {
            yield return Begin();
            SleighOutfit outfit = _sleighs.Outfit;
            Assert.IsNotNull(outfit);
            Assert.AreEqual(_ride.Key, _sleighs.Drive.Ride.Key);
            Assert.IsTrue(outfit.IsShown);
            foreach (Collider collider in outfit.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(collider.isTrigger, "nothing to stand against");
            Assert.AreEqual(0, outfit.GetComponentsInChildren<Rigidbody>(true).Length);
            foreach (Renderer renderer in outfit.GetComponentsInChildren<Renderer>()) Assert.AreEqual(1, renderer.sharedMaterials.Length, "one draw each");

            double from = _sleighs.Drive.Z;
            yield return Wait(300);
            Assert.Greater(_sleighs.Drive.Z, from + 5, "under way");
            Vector3 at = outfit.transform.position;
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(at.x, at.z, out float snow));
            Assert.AreEqual(snow, at.y, 0.05f);
            Assert.Greater(_tracks.CountOf(TrackKind.Runners), 0, "marks behind it");

            _game.ReturnToMenu();
            yield return Wait(3);
            Assert.IsNull(_sleighs.Outfit);
            Assert.IsFalse(outfit.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator AClosePass_PaysOnce()
        {
            yield return Begin();
            for (int ride = 0; ride < 2; ride++)
            {
                double z = _sleighs.Drive.Z - 20;
                while (z < _sleighs.Drive.FrontZ + 6)
                {
                    z += 0.4;
                    Stand(-2.4, z);
                    yield return null;
                }
                Stand(-2.4, _sleighs.Drive.Z - 80);
                yield return Wait(3);
            }
            Assert.AreEqual(1, _game.CurrentRun.TimesFrom(ScoreSource.SleighPass));
            Assert.AreEqual(SleighRules.PassPoints, _game.CurrentRun.PointsFrom(ScoreSource.SleighPass));
        }

        [UnityTest]
        public IEnumerator WhenTheWorldMoves_ItGoesWithIt()
        {
            yield return Begin();
            Vector3 at = _sleighs.Outfit.transform.position;
            var delta = new Vector3(0f, 500f, -12288f);
            CourseOrigin.Shift(12288.0, -500.0);
            Assert.Less((at + delta - _sleighs.Outfit.transform.position).magnitude, 0.05f);
        }

        [UnityTest]
        public IEnumerator InAnAvalanche_NobodyGoesForARide()
        {
            yield return Begin(GameMode.Avalanche);
            yield return Wait(60);
            Assert.IsNull(_sleighs.Outfit);
        }
    }
}
