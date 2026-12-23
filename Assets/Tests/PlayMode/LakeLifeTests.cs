using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The skaters and the hockey game on the first lake's real chunks: out on the ice, one draw each, nothing solid but
    /// the goals and the scoreboard; run into fast both sides go over, slowly it is a bump; right through the
    /// game pays once; and all of it goes with the world when that moves. The rider is a bare object the test
    /// moves, or the real one where somebody is run into.
    /// </summary>
    [TestFixture]
    public class LakeLifeTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private HashSet<GameObject> _before;
        private readonly List<ShoutInfo> _shouts = new List<ShoutInfo>();
        private GameManager _game;
        private TerrainGenerator _terrain;
        private LakeLifeDirector _life;
        private Transform _player;
        private CrashHandler _crash;
        private SnowboardPhysics _physics;
        private LakeArea _skating, _hockey;
        private float _savedCaptureDeltaTime;

        [SetUp]
        public void SetUp()
        {
            CourseOrigin.Reset();
            _before = new HashSet<GameObject>(Roots());
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _shouts.Clear();
            _crash = null;
            _physics = null;
            ToyEvents.Shouted += Hear;
            Assert.IsTrue(LakeLayout.TryArea(Seed, 0, 0, LakeAreaKind.Skating, 0, out _skating));
            Assert.IsTrue(LakeLayout.TryArea(Seed, 0, 0, LakeAreaKind.Hockey, 0, out _hockey));
        }

        [TearDown]
        public void TearDown()
        {
            ToyEvents.Shouted -= Hear;
            foreach (GameObject root in Roots())
            {
                if (root != null && !_before.Contains(root) && !root.name.StartsWith("[")) Object.DestroyImmediate(root);
            }
            CourseOrigin.Reset();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
        }

        private void Hear(ShoutInfo shout) => _shouts.Add(shout);

        private static List<GameObject> Roots()
        {
            var roots = new List<GameObject>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.parent == null) roots.Add(t.gameObject);
            }
            return roots;
        }

        // A run with the ice under an area loaded and the rider stood at z on the course, in the area's middle and aside
        private IEnumerator Begin(LakeArea area, double z, double aside, bool real, GameMode mode = GameMode.Standard, Difficulty difficulty = Difficulty.Easy)
        {
            _game = new GameObject("GameManager").AddComponent<GameManager>();
            _terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            int left = Mathf.RoundToInt((float)(area.CentreX - 40) / ChunkSize), right = Mathf.RoundToInt((float)(area.CentreX + 40) / ChunkSize);
            for (int cz = Mathf.RoundToInt((float)(area.StartZ - 40) / ChunkSize); cz <= Mathf.RoundToInt((float)(area.EndZ + 40) / ChunkSize); cz++)
            {
                for (int cx = left; cx <= right; cx++) generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });
            }
            yield return null;
            Physics.SyncTransforms();

            var body = new GameObject("Player");
            _player = body.transform;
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
            }
            _game.SetPlayerReference(_player);
            _life = new GameObject("LakeLife").AddComponent<LakeLifeDirector>();
            _life.SetPlayer(body);
            _life.SetTerrain(_terrain);
            yield return null;
            Assert.AreEqual(0, _life.Count, "nobody before a run");

            _game.StartRun(mode, difficulty);
            yield return null;
            Stand(area.CentreX + aside, z);
            yield return null;
            yield return null;
        }

        private void Stand(double x, double z)
        {
            float wz = CourseOrigin.WorldZ(z);
            var at = new Vector3((float)x, _terrain.TryGetSurfaceHeight((float)x, wz, out float y) ? y : 0f, wz);
            if (_crash != null) _crash.GetComponent<PlayerController>().TeleportTo(at + Vector3.up * 0.05f, Quaternion.identity);
            else _player.position = at;
        }

        private static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        private void AssertOnTheIce(int least)
        {
            Assert.That(_life.Count, Is.InRange(least, LakeLifeRules.Pool));
            for (int i = 0; i < _life.Count; i++)
            {
                LakeActor actor = _life.ActorAt(i);
                Assert.IsTrue(actor.IsShown);
                Vector3 at = actor.transform.position;
                Assert.IsTrue(_terrain.TryGetSurfaceHeight(at.x, at.z, out float ice));
                Assert.AreEqual(ice, at.y, 0.05f, "on the ice");
                Assert.AreEqual(0, actor.GetComponentsInChildren<Rigidbody>(true).Length);
                foreach (Collider collider in actor.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(collider.isTrigger, "nothing to stand against");
                var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsTrue(skin.enabled);
                Assert.AreEqual(1, skin.sharedMaterials.Length, "one draw");
                Assert.AreEqual(1, skin.sharedMesh.subMeshCount);
            }
        }

        [UnityTest]
        public IEnumerator TheSkaters_AreOutOnTheirIce_AndGoRound()
        {
            yield return Begin(_skating, _skating.StartZ - 60, 0, false);
            yield return Wait(30);
            Assert.AreEqual(LakeSet.Skaters, _life.Set);
            AssertOnTheIce(SkatersLayout.LightPeople - 2);
            Assert.IsTrue(_life.Rink == null || !_life.Rink.IsShown);

            var from = new List<Vector3>();
            for (int i = 0; i < _life.Count; i++) from.Add(_life.ActorAt(i).transform.position);
            yield return Wait(120);
            for (int i = 0; i < _life.Count; i++) Assert.Greater(Vector3.Distance(from[i], _life.ActorAt(i).transform.position), 0.3f, "somebody stands still");

            _game.EndRun();
            yield return Wait(5);
            Assert.Greater(_life.Count, 0, "still there behind the results");
            _game.ReturnToMenu();
            yield return Wait(5);
            Assert.AreEqual(0, _life.Count);
        }

        [UnityTest]
        public IEnumerator TheRink_LiesOnTheIce_WithSolidGoals_AndAGameOnIt()
        {
            yield return Begin(_hockey, _hockey.StartZ - 60, 0, false);
            yield return Wait(30);
            Assert.AreEqual(LakeSet.Hockey, _life.Set);
            AssertOnTheIce((HockeyRules.LightSkaters + 1) * 2);
            Assert.IsNotNull(_life.Game);
            Assert.IsTrue(_life.Rink.IsShown);
            Physics.SyncTransforms();

            Vector3 middle = _life.Rink.Position;
            Assert.AreEqual(_hockey.CentreX, middle.x, 0.01);
            for (int side = -1; side <= 1; side++)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    float x = middle.x + side * HockeyRules.HalfWidth, z = middle.z + end * HockeyRules.HalfLength;
                    Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float ice));
                    Assert.AreEqual(ice, middle.y - end * HockeyRules.HalfLength * (float)CourseMap.LakeGrade, 0.06f, "flat on it at " + side + ", " + end);
                }
            }

            int goals = 0;
            foreach (BoxCollider box in _life.GetComponentsInChildren<BoxCollider>())
            {
                Assert.IsFalse(box.isTrigger);
                Assert.AreEqual("Rock", box.tag);
                if (box.name == "HockeyGoal") goals++;
            }
            Assert.AreEqual(2, goals);
            Vector3 puck = _life.Rink.PuckPosition;
            yield return Wait(120);
            Assert.Greater(Vector3.Distance(puck, _life.Rink.PuckPosition), 0.2f, "the puck is played");
        }

        [UnityTest]
        public IEnumerator RightThroughTheGame_PaysOnce()
        {
            yield return Begin(_hockey, _hockey.StartZ - 45, 10, false);
            for (int ride = 0; ride < 2; ride++)
            {
                for (double z = _hockey.StartZ - 45; z < _hockey.EndZ + 12; z += 0.25)
                {
                    Stand(_hockey.CentreX + 10, z);
                    yield return null;
                }
                // Back up by more than a ride's step
                Stand(_hockey.CentreX + 10, _hockey.StartZ - 45);
                yield return Wait(3);
            }
            Assert.AreEqual(1, _game.CurrentRun.TimesFrom(ScoreSource.HockeyPass));
            Assert.AreEqual(HockeyRules.PassPoints, _game.CurrentRun.PointsFrom(ScoreSource.HockeyPass));
        }

        // The real rider going down the lake at kmh, a few metres above somebody. Which one, or -1
        private IEnumerator RunInto(float kmh)
        {
            yield return Begin(_skating, _skating.StartZ - 70, 0, true, GameMode.Standard, Difficulty.Hard);
            yield return Wait(60);
            Assert.Greater(_life.Count, 0);
            Assert.IsTrue(_crash.Vulnerable);

            // Whoever has the most room above them, not to run into another first
            int who = 0;
            for (int i = 1; i < _life.Count; i++) if (_life.BodyAt(i).Z < _life.BodyAt(who).Z) who = i;
            Vector3 at = _life.ActorAt(who).transform.position;
            SkateBody body = _life.BodyAt(who);
            float metres = 3f, seconds = metres / (kmh / 3.6f);
            Stand(at.x + body.VX * seconds, CourseOrigin.CourseZ(at.z + body.VZ * seconds) - metres);
            _physics.SetSpeedAfterRecovery(kmh);
            _victim = body;
        }

        private SkateBody _victim;

        [UnityTest]
        public IEnumerator RunIntoFast_BothGoOver_AndGetUpAgain()
        {
            yield return RunInto(70f);
            for (int i = 0; i < 40 && !_crash.IsDown; i++) yield return null;
            Assert.IsTrue(_crash.IsDown, "the rider goes over");
            Assert.IsTrue(_victim.IsDown, "and so do they");
            _shouts.Clear();
            for (int i = 0; i < 360 && !_victim.InControl; i++) yield return null;
            Assert.IsTrue(_victim.InControl, "nobody is hurt");
            for (int i = 0; i < 400 && _crash.IsDown; i++) yield return null;
            Assert.IsFalse(_crash.IsDown);
            Assert.IsFalse(_shouts.Exists(s => s.Mood == ShoutMood.Angry), "nobody is cross");
            Assert.AreEqual(GameState.Playing, _game.CurrentState);
        }

        [UnityTest]
        public IEnumerator TouchedSlowly_ItIsABump_AndTheRideGoesOn()
        {
            yield return RunInto(20f);
            bool bumped = false;
            for (int i = 0; i < 90 && !bumped; i++)
            {
                yield return null;
                bumped = _victim.Stage == SkateStage.Bumped;
            }
            Assert.IsTrue(bumped, "a wobble");
            Assert.IsFalse(_crash.IsDown, "no wipeout");
            Assert.Greater(_physics.CurrentSpeedKmh, 6f, "still riding");
            yield return Wait(30);
            Assert.IsFalse(_crash.IsDown);
        }

        [UnityTest]
        public IEnumerator WhenTheWorldMoves_TheyAndTheRinkGoWithIt()
        {
            yield return Begin(_hockey, _hockey.StartZ - 40, 0, false);
            yield return Wait(20);
            var delta = new Vector3(0f, 500f, -12288f);
            Vector3 rink = _life.Rink.Position, puck = _life.Rink.PuckPosition;
            var from = new List<Vector3>();
            for (int i = 0; i < _life.Count; i++) from.Add(_life.ActorAt(i).transform.position);

            CourseOrigin.Shift(12288.0, -500.0);
            AssertNear(rink + delta, _life.Rink.Position, "the rink");
            AssertNear(puck + delta, _life.Rink.PuckPosition, "the puck");
            for (int i = 0; i < _life.Count; i++) AssertNear(from[i] + delta, _life.ActorAt(i).transform.position, "a player");

            Stand(_hockey.CentreX, _hockey.StartZ - 40);
            yield return Wait(10);
            Assert.AreEqual(LakeSet.Hockey, _life.Set);
            AssertNear(rink + delta, _life.Rink.Position, "the rink, still");
            AssertOnTheIce((HockeyRules.LightSkaters + 1) * 2);
        }

        [UnityTest]
        public IEnumerator InAnAvalanche_NobodyIsOut_AndTheRinkIsEmpty()
        {
            yield return Begin(_hockey, _hockey.StartZ - 40, 0, false, GameMode.Avalanche);
            yield return Wait(20);
            Assert.AreEqual(0, _life.Count);
            Assert.IsNull(_life.Game);
            Assert.IsTrue(_life.Rink.IsShown);
        }

        private static void AssertNear(Vector3 expected, Vector3 actual, string what)
        {
            Assert.Less((expected - actual).magnitude, 0.02f, what + " should be at " + expected + " and is at " + actual);
        }
    }
}
