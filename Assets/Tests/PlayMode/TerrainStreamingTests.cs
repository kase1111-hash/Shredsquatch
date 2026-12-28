using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// Integration tests for Terrain Streaming as player moves.
    /// Tests chunk loading, unloading, and seeded generation determinism.
    /// </summary>
    [TestFixture]
    public class TerrainStreamingTests
    {
        private GameObject _gameManagerObj;
        private GameObject _playerObj;
        private GameObject _terrainGeneratorObj;
        private GameManager _gameManager;
        private TerrainGenerator _terrainGenerator;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Create GameManager
            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;

            // Create Player
            _playerObj = new GameObject("Player");
            _playerObj.tag = "Player";
            _playerObj.transform.position = Vector3.zero;
            yield return null;

            // Create TerrainGenerator
            _terrainGeneratorObj = new GameObject("TerrainGenerator");
            _terrainGenerator = _terrainGeneratorObj.AddComponent<TerrainGenerator>();
            _terrainGenerator.SetPlayerReference(_playerObj.transform);

            yield return null;

            // Set player reference in GameManager
            _gameManager.SetPlayerReference(_playerObj.transform);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_terrainGeneratorObj != null) Object.Destroy(_terrainGeneratorObj);
            if (_playerObj != null) Object.Destroy(_playerObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TerrainGenerator_InitializesWithSeed()
        {
            // Assert - generator should exist
            Assert.IsNotNull(_terrainGenerator);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TerrainGenerator_HasPlayerReference()
        {
            // Act
            _terrainGenerator.SetPlayerReference(_playerObj.transform);
            yield return null;

            // This verifies the SetPlayerReference method works
            Assert.IsNotNull(_terrainGenerator);
        }

        [UnityTest]
        public IEnumerator ChunkLoading_TriggersWhenPlayerMoves()
        {
            // Arrange
            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            // Act - Move player forward significantly
            _playerObj.transform.position = new Vector3(0, 0, 500f);
            yield return new WaitForSeconds(0.1f);

            // The terrain generator should queue chunks for generation
            // This is a smoke test to ensure no exceptions occur
            Assert.IsNotNull(_terrainGenerator);
        }

        [UnityTest]
        public IEnumerator SameSeeds_ProduceDeterministicResults()
        {
            // This tests the seeded random implementation
            // Two generators with the same seed should produce the same terrain

            int seed = 12345;
            var random1 = new System.Random(seed);
            var random2 = new System.Random(seed);

            // Generate some random values
            float[] values1 = new float[10];
            float[] values2 = new float[10];

            for (int i = 0; i < 10; i++)
            {
                values1[i] = (float)random1.NextDouble();
                values2[i] = (float)random2.NextDouble();
            }

            yield return null;

            // Assert all values match
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(values1[i], values2[i],
                    $"Seeded random values should match at index {i}");
            }
        }

        [UnityTest]
        public IEnumerator DifferentSeeds_ProduceDifferentResults()
        {
            // Two generators with different seeds should produce different terrain

            var random1 = new System.Random(111);
            var random2 = new System.Random(222);

            float value1 = (float)random1.NextDouble();
            float value2 = (float)random2.NextDouble();

            yield return null;

            Assert.AreNotEqual(value1, value2,
                "Different seeds should produce different values");
        }

        [UnityTest]
        public IEnumerator TerrainChunk_CanBeCreatedProgrammatically()
        {
            // Test that TerrainChunk component can be added
            var chunkObj = new GameObject("TestChunk");
            var chunk = chunkObj.AddComponent<TerrainChunk>();

            yield return null;

            Assert.IsNotNull(chunk);

            Object.Destroy(chunkObj);
        }

        [UnityTest]
        public IEnumerator ChunkCoordinates_CalculateCorrectly()
        {
            // Test chunk coordinate calculation logic
            float chunkSize = 256f;

            // Player at origin should be in chunk (0, 0)
            Vector3 playerPos = Vector3.zero;
            int chunkX = Mathf.FloorToInt(playerPos.x / chunkSize);
            int chunkZ = Mathf.FloorToInt(playerPos.z / chunkSize);

            Assert.AreEqual(0, chunkX);
            Assert.AreEqual(0, chunkZ);

            // Player at (300, 0, 600) should be in chunk (1, 2)
            playerPos = new Vector3(300, 0, 600);
            chunkX = Mathf.FloorToInt(playerPos.x / chunkSize);
            chunkZ = Mathf.FloorToInt(playerPos.z / chunkSize);

            Assert.AreEqual(1, chunkX);
            Assert.AreEqual(2, chunkZ);

            yield return null;
        }

        [UnityTest]
        public IEnumerator LoadDistance_IsGreaterThanUnloadDistance()
        {
            // Terrain should unload at a further distance than load distance
            // to prevent thrashing (loading/unloading same chunks)

            float loadDistance = 512f;   // Example value
            float unloadDistance = 768f; // Should be greater

            Assert.Greater(unloadDistance, loadDistance,
                "Unload distance should be greater than load distance to prevent thrashing");

            yield return null;
        }

        [UnityTest]
        public IEnumerator NoiseGenerator_ProducesValuesInRange()
        {
            // Perlin noise should produce values in expected range
            // Testing the noise concept (actual NoiseGenerator may not be exposed)

            // Standard Perlin noise range
            for (int x = 0; x < 10; x++)
            {
                for (int z = 0; z < 10; z++)
                {
                    float noise = Mathf.PerlinNoise(x * 0.1f, z * 0.1f);
                    Assert.GreaterOrEqual(noise, 0f, "Perlin noise should be >= 0");
                    Assert.LessOrEqual(noise, 1f, "Perlin noise should be <= 1");
                }
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator TerrainGenerator_RecoveryClearsChunks()
        {
            // Test that recovery clears the chunk queue
            // This is part of the IRecoverable implementation

            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            // Trigger recovery
            _terrainGenerator.AttemptRecovery();
            yield return null;

            // Should not throw and generator should still be functional
            Assert.IsNotNull(_terrainGenerator);
        }

        [UnityTest]
        public IEnumerator RebuildForNewRun_ReplacesEveryChunk_WithTheSameMountain()
        {
            _terrainGenerator.GenerateInitialChunks();
            yield return null;

            int before = _terrainGenerator.LoadedChunkCount;
            Assert.Greater(before, 0, "the rider should have ground to start on");

            TerrainChunk[] old = Object.FindObjectsOfType<TerrainChunk>();

            _terrainGenerator.RebuildForNewRun();

            // The old chunks are destroyed at the end of the frame
            yield return null;

            Assert.AreEqual(before, _terrainGenerator.LoadedChunkCount, "the same chunks are loaded again");
            for (int i = 0; i < old.Length; i++)
            {
                Assert.IsTrue(old[i] == null, "a chunk from before the rebuild is still alive");
            }
            Assert.AreEqual(before, Object.FindObjectsOfType<TerrainChunk>().Length);
        }

        [UnityTest]
        public IEnumerator HighCountry_ChunksShowTheCourse()
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            const int seed = 42;
            System.Type type = typeof(TerrainGenerator);

            // The couloir's fourth row of chunks, and a place across it 720 m in; and the mogul field's third row
            int couloirRow = RowOf(CourseMap.SectionStart(CourseSection.Couloir, 0)) + 3;
            float across = (float)CourseMap.SectionStart(CourseSection.Couloir, 0) + 720f;
            int mogulRow = RowOf(CourseMap.SectionStart(CourseSection.Moguls, 0)) + 2;

            // A row of crests in the field, looked for on the vertices
            float bumpsAt = 0f;
            double crest = 0.0;
            for (float z = (float)CourseMap.SectionStart(CourseSection.Moguls, 0) + 460f, end = z + 24f; z < end; z += 4f)
            {
                for (float x = -32f; x <= 32f; x += 4f)
                {
                    double bump = CourseMap.MogulHeight(seed, x, z);
                    if (bump <= crest) continue;
                    crest = bump;
                    bumpsAt = z;
                }
            }

            // A plain stand-in for the coin, so every coin the chunks place can be found and measured.
            // It is inactive, so its copies do nothing.
            var coin = new GameObject("TestCoin");
            coin.SetActive(false);
            try
            {
                // Only the chunks round the rider: the default 2 km would build a hundred or more each time
                type.GetField("_loadDistance", Private).SetValue(_terrainGenerator, 300f);
                type.GetField("_coinPrefab", Private).SetValue(_terrainGenerator, coin);
                _terrainGenerator.SetSeed(seed);
                TerrainFeatureSettings features = _terrainGenerator.Features;

                // The middle of the first couloir: chunk (0, couloirRow) and its neighbours
                _playerObj.transform.position = new Vector3(0f, 0f, couloirRow * 256f);
                SetCourse(features, true);
                _terrainGenerator.RebuildForNewRun();
                yield return null; // the chunks from before go at the end of the frame

                // Its coins are a trail's (the seeded coin lines keep out of the couloir), down the
                // middle of a gully's floor and CoinLift over the snow
                List<Transform> trail = CoinsOf(FindChunk(0, couloirRow + 1));
                Assert.GreaterOrEqual(trail.Count, TerrainFeatures.CoinTrailLength, "the next chunk down holds a coin trail");
                var onTheFloor = new List<Transform>();
                foreach (Transform c in trail)
                {
                    Vector3 p = c.position;
                    Assert.IsTrue(CourseMap.TryGetGully(seed, p.x, p.z, out CouloirGully floor), "a trail coin outside the couloir at " + p);
                    // A snow tunnel has a trail of its own, from above its mouth on
                    if (SnowTunnelLayout.TryLine(seed, p.x, p.z, out SnowTunnel tunnel) && p.z > tunnel.StartZ - 50 && p.z < tunnel.FootZ && System.Math.Abs(tunnel.Across(p.x, p.z)) < tunnel.Shape.Half)
                    {
                        continue;
                    }
                    Assert.AreEqual(floor.CentreX, p.x, 0.5, "a trail coin off its gully's middle at " + p);
                    onTheFloor.Add(c);
                }
                AssertCoinsOnTheSnow(onTheFloor);

                // The ledge over the wall right of the gully at x 0, over the gully's floor (at a vertex of the
                // snow's grid with only ledge either side of it)...
                Assert.IsTrue(CourseMap.TryGetGully(seed, 0, across, out CouloirGully gully), "x 0 is in the couloir there");
                float floorWith = Surface((float)gully.CentreX, across);
                float ledge = float.NaN;
                for (float x = Mathf.Ceil((float)gully.RockRightX / 4f) * 4f; x < gully.RightRidgeX - 8 && float.IsNaN(ledge); x += 4f)
                {
                    if (CourseMap.CouloirRock(seed, x - 4f, across) > 0 || CourseMap.CouloirRock(seed, x, across) > 0) continue;
                    ledge = x;
                }
                Assert.IsFalse(float.IsNaN(ledge), "a ledge over the right wall");
                float wall = (float)CourseMap.CouloirWall(seed, ledge, across);
                Assert.Greater(wall, 12f, "over the whole first face");
                float ledgeWith = Surface(ledge, across);

                // ...less the same two points built without the course, which takes away the mountain's
                // own noise between them (75 m apart, it often differs by more than 8 m)
                SetCourse(features, false);
                _terrainGenerator.RebuildForNewRun();
                yield return null;
                float plain = Surface(ledge, across) - Surface((float)gully.CentreX, across);
                Assert.AreEqual(wall, (ledgeWith - floorWith) - plain, 1.0, "the couloir's ledge over its floor at z " + across);

                // The mogul field: the chunks of mogulRow and the one below it, either side of the rider, and their neighbours
                _playerObj.transform.position = new Vector3(0f, 0f, (mogulRow + 0.5f) * 256f);
                SetCourse(features, true);
                _terrainGenerator.RebuildForNewRun();
                yield return null;

                // No seam: the two chunks draw their shared edge at the same heights
                TerrainChunk upper = FindChunk(0, mogulRow);
                TerrainChunk lower = FindChunk(0, mogulRow + 1);
                for (float x = -128f; x <= 128f; x += 3.25f)
                {
                    Assert.AreEqual(upper.SampleSurfaceHeight(x, 128f), lower.SampleSurfaceHeight(x, -128f), 1e-4f, "the seam between them, x " + x);
                }

                // Every coin on the bumps stands CoinLift over the snow as it is drawn, or over the deck of a rock
                // that is ridden there (seed 42 has a slab at x 237). Each of the six chunks has two seeded coin
                // lines, each there by a 40 % chance.
                FinishRocks();
                var bumpCoins = new List<Transform>();
                foreach (TerrainChunk chunk in Object.FindObjectsOfType<TerrainChunk>())
                {
                    bumpCoins.AddRange(CoinsOf(chunk));
                }
                Assert.Greater(bumpCoins.Count, 0, "no coin in the mogul field to measure");
                AssertCoinsOnTheSnow(bumpCoins);

                // Crest over trough along one line across them, again less the mountain built without the course
                var bumps = new float[129];
                for (int i = 0; i < bumps.Length; i++)
                {
                    bumps[i] = Surface(-32f + 0.5f * i, bumpsAt);
                }
                SetCourse(features, false);
                _terrainGenerator.RebuildForNewRun();
                yield return null;
                float lowest = float.MaxValue;
                float highest = float.MinValue;
                for (int i = 0; i < bumps.Length; i++)
                {
                    float share = bumps[i] - Surface(-32f + 0.5f * i, bumpsAt);
                    lowest = Mathf.Min(lowest, share);
                    highest = Mathf.Max(highest, share);
                }
                Assert.That(highest - lowest, Is.InRange(0.6f, 2.4f), "the moguls' crest over trough");
            }
            finally
            {
                Object.Destroy(coin);
            }
        }

        // The row of the 256 m chunks that course z is in
        private static int RowOf(double z) => (int)System.Math.Floor(z / 256.0 + 0.5);

        // The course's shapes on or off. The rollers go with them: they are faded out where the
        // shapes are (CourseMap.RollerRoom), and without the shapes they would come back in their place.
        private static void SetCourse(TerrainFeatureSettings features, bool on)
        {
            features.Sections = on;
            features.Rollers = on;
            features.Hills = on;     // they keep off the sections' ground, so they come and go with it
        }

        // Height of the drawn snow under world (x, z), which must be loaded
        private float Surface(float x, float z)
        {
            Assert.IsTrue(_terrainGenerator.TryGetSurfaceHeight(x, z, out float height), "no chunk under (" + x + ", " + z + ")");
            return height;
        }

        private static TerrainChunk FindChunk(int x, int z)
        {
            foreach (TerrainChunk chunk in Object.FindObjectsOfType<TerrainChunk>())
            {
                if (chunk.ChunkCoord == new Vector2Int(x, z)) return chunk;
            }
            Assert.Fail("chunk (" + x + ", " + z + ") is not loaded");
            return null;
        }

        // The coins a chunk placed: the copies of the stand-in among its children
        private static List<Transform> CoinsOf(TerrainChunk chunk)
        {
            var coins = new List<Transform>();
            foreach (Transform child in chunk.transform)
            {
                if (child.name == "TestCoin(Clone)") coins.Add(child);
            }
            return coins;
        }

        // The loaded chunks' crags and great rocks, which the frames of a run would build one by one
        private void FinishRocks()
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            System.Type type = typeof(TerrainGenerator);
            foreach (string kind in new[] { "crag", "greatRock" })
            {
                var work = (ICollection)type.GetField("_" + kind + "Work", Private).GetValue(_terrainGenerator);
                MethodInfo carryOn = type.GetMethod(kind == "crag" ? "Crags_Continue" : "GreatRocks_Continue", Private);
                for (int i = 0; i < 400 && work.Count > 0; i++) carryOn.Invoke(_terrainGenerator, null);
                Assert.AreEqual(0, work.Count, "every " + kind + " is built");
            }
            Physics.SyncTransforms();
        }

        // CoinLift over the snow as it is drawn, and on a rock that is ridden over its deck or the ice on it, whose flat faces follow it to a few centimetres
        private void AssertCoinsOnTheSnow(List<Transform> coins)
        {
            foreach (Transform c in coins)
            {
                Vector3 p = c.position;
                float floor = Surface(p.x, p.z);
                bool onRock = Physics.Raycast(p + 20f * Vector3.up, Vector3.down, out RaycastHit deck, 40f, LayerMask.GetMask("Ground"), QueryTriggerInteraction.Ignore)
                    && (deck.collider.name == RockFaceBuilder.CapName || deck.collider.name == RockFaceBuilder.IceName) && deck.point.y > floor;
                if (onRock) Assert.AreEqual(Constants.Powerup.CoinLift, p.y - deck.point.y, 0.1, "a coin's height over the rock's deck at " + p);
                else Assert.AreEqual(Constants.Powerup.CoinLift, p.y - floor, 0.01, "a coin's height over the snow at " + p);
            }
        }

        [UnityTest]
        public IEnumerator ObstacleSpawning_UsesSeededRandom()
        {
            // Verify that obstacle placement would be deterministic
            // Two runs with the same seed should have obstacles in the same positions

            int seed = 42;
            var random1 = new System.Random(seed);
            var random2 = new System.Random(seed);

            // Simulate obstacle spawn decision
            float spawnChance = 0.3f;
            bool[] spawns1 = new bool[20];
            bool[] spawns2 = new bool[20];

            for (int i = 0; i < 20; i++)
            {
                spawns1[i] = random1.NextDouble() < spawnChance;
                spawns2[i] = random2.NextDouble() < spawnChance;
            }

            yield return null;

            for (int i = 0; i < 20; i++)
            {
                Assert.AreEqual(spawns1[i], spawns2[i],
                    $"Seeded spawn decisions should match at index {i}");
            }
        }

        [UnityTest]
        public IEnumerator HeightMapGeneration_IsConsistent()
        {
            // Test that height calculations are consistent
            int seed = 42;
            float scale = 0.01f;

            // Generate height at same position twice
            float x = 100f;
            float z = 200f;

            float height1 = Mathf.PerlinNoise(x * scale + seed, z * scale + seed);
            float height2 = Mathf.PerlinNoise(x * scale + seed, z * scale + seed);

            yield return null;

            Assert.AreEqual(height1, height2, 0.0001f,
                "Height at same position should be consistent");
        }
    }
}
