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
    /// The ice river's bed on a real chunk: the snow, whatever is built over it, lies twelve metres down between
    /// banks level with each other, smooth to ride on, and falls all the way.
    /// </summary>
    [TestFixture]
    public class IceRiverGroundTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private TerrainGenerator _terrain;

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            Time.timeScale = 1f;
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        // The snow itself under a course place, past any ice over it
        private static RaycastHit Snow(double x, double z)
        {
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3((float)x, 5000f, (float)z), Vector3.down, 20000f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponent<TerrainChunk>() != null) return hit;
            }
            Assert.Fail($"no snow under ({x}, {z})");
            return default;
        }

        [UnityTest]
        public IEnumerator TheBed_LiesUnderItsBanks_AndCanBeRidden()
        {
            Make("GameManager").AddComponent<GameManager>();
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            double start = IceRiverLayout.Start(0);
            int row = Mathf.RoundToInt((float)(start + 1300) / ChunkSize);
            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            generate.Invoke(_terrain, new object[] { new Vector2Int(0, row) });
            yield return null;
            Physics.SyncTransforms();

            float last = float.PositiveInfinity;
            for (double z = row * ChunkSize - 120.0; z <= row * ChunkSize + 120.0; z += 10)
            {
                float middle = IceRiverLayout.CentreX(Seed, 0, 0, (float)(z - start));
                float bank = 0.5f * (Snow(middle - 34, z).point.y + Snow(middle + 34, z).point.y);
                foreach (float across in new[] { -24f, 0f, 24f })
                {
                    RaycastHit bed = Snow(middle + across, z);
                    Assert.AreEqual((float)IceRiverLayout.Depth, bank - bed.point.y, 0.6f, $"{across} m across at {z - start:F0}");
                    Assert.Greater(bed.normal.y, 0.9f, "a floor to ride on");
                }
                float here = Snow(middle, z).point.y;
                Assert.Less(here, last - 0.3f, "and it falls");
                last = here;
            }
        }
    }
}
