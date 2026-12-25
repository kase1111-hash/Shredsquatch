using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The ski patrol on real chunks: one rides ahead once it is due, one is posted above the glacier and calls
    /// out what is below, and one near the Sasquatch stops it for a moment, once a chase and never on Hard. The
    /// player is a bare object the test moves; no camera, so every place is out of sight.
    /// </summary>
    [TestFixture]
    public class SkiPatrolTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<ShoutInfo> _shouts = new List<ShoutInfo>();
        private GameManager _game;
        private TerrainGenerator _terrain;
        private NpcDirector _npcs;
        private Transform _player;
        private float _savedCaptureDeltaTime;
        private bool _savedFog;

        [SetUp]
        public void SetUp()
        {
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            _savedFog = RenderSettings.fog;
            Time.captureDeltaTime = 1f / 60f;
            RenderSettings.fog = false;
            _shouts.Clear();
            ToyEvents.Shouted += Hear;
        }

        [TearDown]
        public void TearDown()
        {
            ToyEvents.Shouted -= Hear;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            RenderSettings.fog = _savedFog;
        }

        private void Hear(ShoutInfo shout)
        {
            _shouts.Add(shout);
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        // A run with the snow from z0 to z1 loaded and the player stood at z0 + 100
        private IEnumerator Begin(float z0, float z1, Difficulty difficulty = Difficulty.Normal, SasquatchAI sasquatch = null)
        {
            _game = GameManager.Instance != null ? GameManager.Instance : Make("GameManager").AddComponent<GameManager>();
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            // A canyon lies on this very stretch of the seed, and nobody is set down in one
            _terrain.Features.BigRides = false;
            yield return null;

            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            for (int cz = Mathf.RoundToInt(z0 / ChunkSize); cz <= Mathf.RoundToInt(z1 / ChunkSize); cz++)
            {
                generate.Invoke(_terrain, new object[] { new Vector2Int(0, cz) });
            }
            yield return null;
            Physics.SyncTransforms();

            _player = Make("Rider").transform;
            _game.SetPlayerReference(_player);
            _npcs = Make("NpcRiders").AddComponent<NpcDirector>();
            _npcs.SetPlayer(_player.gameObject);
            _npcs.SetTerrain(_terrain);
            if (sasquatch != null)
            {
                sasquatch.SetPlayerReference(_player);
                _npcs.SetSasquatch(sasquatch);
            }
            yield return null;

            _game.StartRun(GameMode.Standard, difficulty);
            yield return null;
            Stand(z0 + 100f);
        }

        private void Stand(float z)
        {
            _player.position = new Vector3(0f, _terrain.TryGetGroundHeight(0f, z, out float y) ? y : 0f, z);
        }

        private NpcRider Patroller(bool posted)
        {
            foreach (NpcRider rider in _npcs.GetComponentsInChildren<NpcRider>())
            {
                if (rider.IsPatrol && rider.IsPosted == posted) return rider;
            }
            return null;
        }

        // The player creeps down the hill until a patroller has been placed (a tree may stand in the first places)
        private IEnumerator Await(bool posted, float steps)
        {
            for (int i = 0; i < steps && Patroller(posted) == null; i++)
            {
                Stand(_player.position.z + 0.2f);
                yield return null;
            }
            Assert.IsNotNull(Patroller(posted), "a patroller was due");
        }

        [UnityTest]
        public IEnumerator OnceDue_APatrollerRidesAhead_InAPlaceOfItsOwn()
        {
            yield return Begin((float)PatrolRules.StartZ + 150f, 1900f);
            yield return Await(false, 240);

            NpcRider patroller = Patroller(false);
            Assert.AreEqual(PatrolRules.Kind(_terrain.Seed, 0), patroller.Archetype);
            Assert.Greater(patroller.Z - _player.position.z, MogulRules.AheadMin - 5f, "ahead");
            float z = patroller.Z;
            for (int i = 0; i < 120; i++)
            {
                Stand(_player.position.z + 0.2f);
                yield return null;
            }
            Assert.Greater(patroller.Z, z + 8f, "riding");
            Assert.IsFalse(patroller.IsPosted);
            var places = (NpcRider[])typeof(NpcDirector).GetField("_riders", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_npcs);
            Assert.GreaterOrEqual(System.Array.IndexOf(places, patroller), NpcSpawnRules.FirstPatrolSlot, "no rider's place");

            int patrol = 0;
            foreach (NpcRider rider in _npcs.GetComponentsInChildren<NpcRider>())
            {
                if (rider.IsPatrol) patrol++;
            }
            Assert.AreEqual(1, patrol, "one at a time");
        }

        [UnityTest]
        public IEnumerator AboveTheGlacier_APatrollerStands_AndWarnsWhoeverComes()
        {
            float post = (float)(CourseMap.SectionStart(CourseSection.Glacier, 0) - PatrolRules.PostAbove);
            yield return Begin(post - PatrolRules.PostFar - 90f, post + 60f);
            yield return Await(true, 240);

            NpcRider patroller = Patroller(true);
            Assert.AreEqual(NpcArchetype.PatrolSkier, patroller.Archetype);
            Assert.AreEqual(post, patroller.Z, 0.5f);
            Vector3 stood = patroller.transform.position;
            Assert.AreEqual(0, _shouts.Count, "not a word from so far off");

            Stand(post - PatrolRules.PostCall + 10f);
            for (int i = 0; i < 60; i++) yield return null;

            var warnings = new List<string>();
            foreach (ShoutInfo shout in _shouts)
            {
                if (shout.Speaker == patroller.transform) warnings.Add(shout.Text);
            }
            Assert.AreEqual(1, warnings.Count, "said once");
            Assert.That(warnings[0], Is.EqualTo(NpcLines.GetPost(0, 0)).Or.EqualTo(NpcLines.GetPost(0, 1)));
            Assert.Less(Vector2.Distance(new Vector2(stood.x, stood.z), new Vector2(patroller.X, patroller.Z)), 0.01f, "it stands where it was put");
        }

        [UnityTest]
        public IEnumerator NearTheSasquatch_APatrollerTurnsItsHead_OnceAChase_ButNotOnHard([Values(Difficulty.Normal, Difficulty.Hard)] Difficulty difficulty)
        {
            _game = Make("GameManager").AddComponent<GameManager>();
            yield return null;
            var beast = Make("Sasquatch").AddComponent<SasquatchAI>();
            yield return null;

            yield return Begin(5150f, 5900f, difficulty, beast);
            for (int i = 0; i < 30 && !beast.IsActive; i++) yield return null;
            Assert.IsTrue(beast.IsActive, "it comes at 5 km");
            int stuns = 0;
            beast.OnStunned += () => stuns++;
            yield return Await(false, 240);
            Assert.AreEqual(0, stuns, "nobody near it yet");

            // The player close behind the patroller, the Sasquatch beside it
            NpcRider patroller = Patroller(false);
            _shouts.Clear();
            for (int i = 0; i < 20; i++)
            {
                Stand(patroller.Z - 35f);
                beast.transform.position = patroller.transform.position + new Vector3(20f, 0f, -5f);
                yield return null;
            }

            bool hard = difficulty == Difficulty.Hard;
            Assert.AreEqual(hard ? 0 : 1, stuns);
            Assert.AreEqual(!hard, beast.IsStunned);
            bool distracting = false;
            foreach (ShoutInfo shout in _shouts)
            {
                if (shout.Speaker != patroller.transform) continue;
                for (int i = 0; i < NpcLines.DistractCount; i++) distracting |= shout.Text == NpcLines.GetDistract(i);
            }
            Assert.AreEqual(!hard, distracting, "it calls to the Sasquatch");

            // Long after the daze and the immunity that follows it, the same chase is not helped again
            for (int i = 0; i < 60 * 8; i++)
            {
                Stand(_player.position.z);
                beast.transform.position = _player.position + new Vector3(20f, 0f, 10f);
                patroller = Patroller(false);
                if (patroller != null && patroller.Z < 5900f) Stand(patroller.Z - 35f);
                yield return null;
            }
            Assert.AreEqual(hard ? 0 : 1, stuns, "once a chase");
        }
    }
}
