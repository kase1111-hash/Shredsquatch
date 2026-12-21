using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The snow's height with no chunk under it: the modelled height follows the chunks' own, and
    /// the Sasquatch keeps its feet on the snow far behind the rider, where the streaming has not
    /// built the ground (or has already thrown it away), without being put back.
    /// </summary>
    [TestFixture]
    public class SasquatchTerrainTests
    {
        private GameObject _gameManagerObj;
        private GameObject _playerObj;
        private GameObject _terrainObj;
        private GameObject _sasquatchObj;
        private GameManager _gameManager;
        private TerrainGenerator _terrain;
        private SasquatchAI _sasquatch;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;

            _playerObj = new GameObject("Player");
            _playerObj.tag = "Player";
            _playerObj.AddComponent<CharacterController>();
            _playerObj.AddComponent<PlayerInput>();
            _playerObj.AddComponent<SnowboardPhysics>();
            yield return null;

            // A short streaming radius keeps the build small and leaves the ground 1 km behind unbuilt
            _terrainObj = new GameObject("TerrainGenerator");
            _terrain = _terrainObj.AddComponent<TerrainGenerator>();
            SetField(_terrain, "_loadDistance", 600f);
            SetField(_terrain, "_unloadDistance", 900f);
            _terrain.SetPlayerReference(_playerObj.transform);

            _sasquatchObj = new GameObject("Sasquatch");
            _sasquatch = _sasquatchObj.AddComponent<SasquatchAI>();
            _sasquatch.SetPlayerReference(_playerObj.transform);
            yield return null;

            _gameManager.SetPlayerReference(_playerObj.transform);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_sasquatchObj != null) Object.Destroy(_sasquatchObj);
            if (_terrainObj != null) Object.Destroy(_terrainObj);
            if (_playerObj != null) Object.Destroy(_playerObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ModelledHeight_FollowsTheChunks()
        {
            // On the mountain below the high country: no ice cut, gully or street after the height map
            Freeze(new Vector3(0f, 0f, 3000f));
            _terrain.GenerateInitialChunks();
            yield return null;

            var random = new System.Random(5);
            int samples = 0;
            double sum = 0.0;
            float worst = 0f;
            for (int i = 0; i < 2000 && samples < 400; i++)
            {
                float x = (float)(random.NextDouble() * 900.0 - 450.0);
                float z = 3000f + (float)(random.NextDouble() * 900.0 - 450.0);
                if (CourseMap.SectionAt(z) != CourseSection.Mountain) continue;
                if (!_terrain.TryGetGroundHeight(x, z, out float mesh)) continue;

                float modelled = _terrain.ModelledGroundHeight(x, z);
                float error = Mathf.Abs(modelled - mesh);
                worst = Mathf.Max(worst, error);
                sum += error;
                samples++;
                Assert.AreEqual(mesh, _terrain.GroundHeightAt(x, z), 1e-4f, "where a chunk is loaded, its height is used");
            }

            Assert.GreaterOrEqual(samples, 100, "too few points landed on loaded chunks");
            Assert.Less(worst, 0.6f, "the mesh is bilinear between vertices, the model smooth");
            Assert.Less(sum / samples, 0.15, "on average the two agree closely");

            foreach (float z in new[] { -50000f, 0f, 120000f })
            {
                float h = _terrain.GroundHeightAt(0f, z);
                Assert.IsFalse(float.IsNaN(h) || float.IsInfinity(h), "at z " + z);
            }
        }

        [UnityTest]
        public IEnumerator FarBehind_ItRunsOnTheSnowWithNoChunkUnderIt()
        {
            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            // Past the spawn distance, the rider held still so the gap only closes
            Freeze(new Vector3(0f, 0f, (ChaseRules.SpawnKm + 0.2f) * 1000f));
            _terrain.GenerateInitialChunks();
            yield return null;
            yield return null;
            Assert.IsTrue(_sasquatch.IsActive, "it appears past its spawn distance");

            Vector3 rider = _playerObj.transform.position;
            float startZ = rider.z - 990f;
            _sasquatchObj.transform.position = new Vector3(rider.x, _terrain.GroundHeightAt(rider.x, startZ), startZ);

            float lastZ = startZ;
            float clock = 0f;
            bool checkedOnSnow = false;
            while (clock < 5f)
            {
                yield return null;
                clock += Time.deltaTime;
                Vector3 at = _sasquatchObj.transform.position;
                Assert.Less(Mathf.Abs(at.z - lastZ), 20f, "it was put back (a jump of " + (at.z - lastZ) + " m)");
                lastZ = at.z;

                if (!checkedOnSnow && clock >= 1f)
                {
                    checkedOnSnow = true;
                    Assert.Less(Mathf.Abs(at.y - _terrain.GroundHeightAt(at.x, at.z)), 0.5f, "on the snow");
                    Assert.Greater(at.z, startZ + 10f, "running");
                }
            }
            Assert.IsTrue(_sasquatch.IsActive);
            Assert.Greater(lastZ, startZ + 50f);
        }

        // The rider stays where it is put: no controller to ignore the move, no physics to ride off
        private void Freeze(Vector3 position)
        {
            _playerObj.GetComponent<CharacterController>().enabled = false;
            _playerObj.GetComponent<SnowboardPhysics>().enabled = false;
            _playerObj.transform.position = position;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name + " was renamed: update this test");
            field.SetValue(target, value);
        }
    }
}
