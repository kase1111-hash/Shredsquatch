using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Yukigassen;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The snow gauntlet on the first river's real chunks: built on the way there, two teams that come out as the rider nears
    /// them, snowballs that find one who rides straight on, one of the rider's that puts a thrower out, and a count that is
    /// paid once. The rider is a bare object the test moves, or the real one on a floor of the test's where a hit has to turn the board.
    /// </summary>
    [TestFixture]
    public class YukigassenTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private HashSet<GameObject> _before;
        private GameManager _game;
        private TerrainGenerator _terrain;
        private YukigassenDirector _gauntlet;
        private Transform _player;
        private CrashHandler _crash;
        private SnowboardPhysics _physics;
        private float _savedCaptureDeltaTime;

        [SetUp]
        public void SetUp()
        {
            CourseOrigin.Reset();
            _before = new HashSet<GameObject>(Roots());
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _crash = null;
            _physics = null;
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

        // A run with the river loaded round the gauntlet and the rider on the ice, 90 m above the start line
        private IEnumerator Begin(bool real, GameMode mode = GameMode.Standard)
        {
            _game = new GameObject("GameManager").AddComponent<GameManager>();
            _terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            double start = IceRiverLayout.Start(0) + IceRiverLayout.GauntletFrom;
            for (int cz = Mathf.RoundToInt((float)(start - 100) / ChunkSize); cz <= Mathf.RoundToInt((float)(start + 340) / ChunkSize); cz++)
                generate.Invoke(_terrain, new object[] { new Vector2Int(0, cz) });
            yield return null;
            Physics.SyncTransforms();

            var body = new GameObject("Player");
            _player = body.transform;
            float x = IceRiverLayout.CentreX(Seed, 0, 0, IceRiverLayout.GauntletFrom);
            var above = new Vector3(x, _terrain.GroundHeightAt(x, (float)start - 90f) + (float)IceRiverLayout.Depth, (float)start - 90f);
            _player.position = above;
            if (real)
            {
                body.tag = "Player";
                var controller = body.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.radius = 0.3f;
                controller.center = new Vector3(0f, 0.9f, 0f);
                body.AddComponent<PlayerInput>();
                _physics = body.AddComponent<SnowboardPhysics>();
                body.AddComponent<JumpController>();
                _crash = body.AddComponent<CrashHandler>();
                body.AddComponent<PlayerController>();
                yield return null;

                // A floor just under the top of the ice, for wherever the ice itself is not built
                var floor = new GameObject("Floor").AddComponent<BoxCollider>();
                floor.size = new Vector3(60f, 1f, 600f);
                float tip = Mathf.Atan(YukigassenLayout.Fall);
                Quaternion turned = Quaternion.Euler(tip * Mathf.Rad2Deg, 0f, 0f);
                floor.transform.SetPositionAndRotation(above + turned * new Vector3(0f, -0.52f, 200f), turned);
                Physics.SyncTransforms();
            }
            _game.SetPlayerReference(_player);
            _gauntlet = new GameObject("SnowGauntlet").AddComponent<YukigassenDirector>();
            _gauntlet.SetPlayer(body);
            _gauntlet.SetTerrain(_terrain);
            yield return null;
            Assert.IsNull(_gauntlet.Sim, "nothing before a run");

            _game.StartRun(mode, Difficulty.Normal);
            for (int i = 0; i < 240 && _gauntlet.Sim == null; i++)
            {
                if (!real) _player.position = above;
                yield return null;
            }
            Assert.IsNotNull(_gauntlet.Sim, "the set stands");
            Assert.IsTrue(_gauntlet.Field.IsShown);
        }

        private void Stand(float u, float w) => _player.position = _gauntlet.Field.At(u, w, 0f);

        private static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        private List<YukigassenActor> Out()
        {
            var actors = new List<YukigassenActor>();
            for (int i = 0; i < YukigassenLayout.Spots; i++) if (_gauntlet.ActorAt(i) != null) actors.Add(_gauntlet.ActorAt(i));
            return actors;
        }

        [UnityTest]
        public IEnumerator StraightThrough_TheyThrow_TheyHit_AndItIsPaidOnce()
        {
            yield return Begin(false);
            int most = 0, down = 0;
            for (float w = -90f; w < YukigassenLayout.Length + 10f; w += 20f / 60f)
            {
                Stand(0f, w);
                yield return null;
                List<YukigassenActor> actors = Out();
                most = Mathf.Max(most, actors.Count);
                foreach (YukigassenActor actor in actors)
                {
                    Assert.IsTrue(actor.GetComponentInChildren<SkinnedMeshRenderer>().enabled);
                    if (Mathf.Abs(actor.transform.position.z - _player.position.z) > 150f) down++;
                }
            }
            Assert.That(most, Is.InRange(4, 11));
            Assert.AreEqual(0, down, "nobody is drawn far off");
            Assert.AreEqual(YukigassenPhase.Done, _gauntlet.Sim.Phase);
            Assert.Greater(_gauntlet.Sim.Thrown, 6);
            Assert.Greater(_gauntlet.Sim.Score.Taken, 2, "one who rides straight on is hit");
            Assert.AreEqual(1, _game.CurrentRun.TimesFrom(ScoreSource.SnowGauntlet));
            Assert.AreEqual(YukigassenPay.Points(YukigassenResult.Lost), _game.CurrentRun.PointsFrom(ScoreSource.SnowGauntlet));
            Assert.AreEqual(YukigassenPay.River(0, 0), _game.GauntletPaid);

            foreach (Collider collider in _gauntlet.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(collider.isTrigger, "nothing solid to run into");
            _game.ReturnToMenu();
            yield return Wait(3);
            Assert.AreEqual(0, Out().Count);
            Assert.IsNull(_gauntlet.Field);
        }

        [UnityTest]
        public IEnumerator ASnowballOfTheRiders_PutsOneOut_AndPaysOnce()
        {
            yield return Begin(false);
            Stand(0f, -20f);
            yield return Wait(40);
            List<YukigassenActor> actors = Out();
            Assert.Greater(actors.Count, 2);
            YukigassenActor who = actors[0];
            var capsule = who.GetComponent<CapsuleCollider>();
            Assert.IsTrue(capsule.enabled);
            Assert.Greater(capsule.bounds.max.y, who.transform.position.y + YukigassenLayout.WallHigh + 0.4f, "there to be hit over the wall");
            int spot = who.Spot;
            var shot = new ShotInfo(AmmoKind.Snowball, who.transform.position + Vector3.up * 1.4f, Vector3.back, Vector3.forward, 30f, Color.white, _player.position);

            Assert.IsTrue(who.OnShot(shot), "a hit shows the hit marker");
            Assert.IsFalse(who.OnShot(shot), "once");
            Assert.AreEqual(1, _gauntlet.Sim.Score.Landed);
            Assert.AreEqual(YukigassenPay.HitPoints, _game.CurrentRun.PointsFrom(ScoreSource.GauntletHit));
            yield return Wait(30);
            Assert.AreEqual(YukigassenAct.Out, _gauntlet.Sim.Throwers[spot].Act);
            Assert.IsFalse(capsule.enabled, "no throw looks for them any more");
            Assert.IsFalse(_gauntlet.GetComponentInChildren<YukigassenWall>().OnShot(shot), "a wall is nobody");
        }

        [UnityTest]
        public IEnumerator AHit_TurnsTheRider_AndCostsALittle_ButNeverAWipeout()
        {
            yield return Begin(true);
            var controller = _crash.GetComponent<PlayerController>();
            controller.TeleportTo(_gauntlet.Field.At(0f, -25f, 0.1f), Quaternion.identity);
            _physics.SetSpeedAfterRecovery(70f);
            int taken = 0;
            float slowest = 200f;
            for (int i = 0; i < 1200 && _gauntlet.Sim.Phase <= YukigassenPhase.Running; i++)
            {
                float before = _physics.CurrentSpeedKmh;
                yield return null;
                Assert.IsFalse(_crash.IsDown, "nobody goes over for a snowball");
                if (_gauntlet.Sim.Score.Taken > taken)
                {
                    taken = _gauntlet.Sim.Score.Taken;
                    slowest = Mathf.Min(slowest, _physics.CurrentSpeedKmh / Mathf.Max(1f, before));
                    if (taken == 2) break;
                }
            }
            Assert.Greater(taken, 0, "somebody hit them");
            Assert.That(slowest, Is.InRange(0.8f, 1.02f), "a little slower");
        }

        [UnityTest]
        public IEnumerator WhenTheWorldMoves_ItGoesWithIt()
        {
            yield return Begin(false);
            Stand(0f, -20f);
            yield return Wait(30);
            YukigassenActor actor = Out()[0];
            Vector3 gate = _gauntlet.Field.At(0f, 0f, 0f), body = actor.transform.position;
            var delta = new Vector3(0f, 500f, -12288f);
            CourseOrigin.Shift(12288.0, -500.0);
            Assert.Less((gate + delta - _gauntlet.Field.At(0f, 0f, 0f)).magnitude, 0.02f, "the set");
            Assert.Less((body + delta - actor.transform.position).magnitude, 0.02f, "a thrower");
        }

        [UnityTest]
        public IEnumerator InAnAvalanche_TheFortsStandEmpty()
        {
            yield return Begin(false, GameMode.Avalanche);
            Stand(0f, -20f);
            yield return Wait(30);
            Assert.AreEqual(0, Out().Count);
            Assert.AreEqual(YukigassenPhase.Off, _gauntlet.Sim.Phase);

            // Empty, but no ghosts: whoever rides into a wall rides it down
            YukigassenFort fort = _gauntlet.Sim.Layout.Fort[0];
            for (float w = fort.W - 6f; w < fort.W + 6f; w += 20f / 60f)
            {
                Stand(fort.U, w);
                yield return null;
            }
            Assert.IsTrue(_gauntlet.Sim.Broken[0]);
            Assert.AreEqual(0, _gauntlet.Sim.Thrown);
            Assert.AreEqual(YukigassenPhase.Off, _gauntlet.Sim.Phase);
        }
    }
}
