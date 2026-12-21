using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Powerups;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Coins and power-ups over the snow as drawn (decision 2): coins half a metre up (their prefab
    /// lifts their centre to a metre), power-ups 1.5 m as before, the game scene sets both, and the
    /// height is read off the Ground colliders with triggers passed over.
    /// </summary>
    [TestFixture]
    public class PowerupHeightTests
    {
        private const int GroundLayer = 8;

        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _created)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _created.Clear();
        }

        private GameObject Track(GameObject go)
        {
            _created.Add(go);
            return go;
        }

        // A box on the Ground layer from (x, bottom, z) up to top, size wide across
        private GameObject GroundBox(string name, float bottom, float top, float wide, bool trigger)
        {
            GameObject box = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            box.name = name;
            box.layer = GroundLayer;
            box.transform.position = new Vector3(0f, (bottom + top) * 0.5f, 0f);
            box.transform.localScale = new Vector3(wide, top - bottom, wide);
            box.GetComponent<BoxCollider>().isTrigger = trigger;
            return box;
        }

        [Test]
        public void Defaults_CoinsHalfAsHigh_PowerupsAsBefore()
        {
            PowerupSpawner spawner = Track(new GameObject("Spawner")).AddComponent<PowerupSpawner>();
            Assert.That(spawner.CoinHeight, Is.EqualTo(Constants.Powerup.CoinLift));
            Assert.That(spawner.CoinHeight, Is.EqualTo(0.5f));
            Assert.That(spawner.PowerupHeight, Is.EqualTo(1.5f));
        }

        [Test]
        public void GameScene_SetsTheSplitHeights()
        {
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes", "GameScene.unity")).Replace("\r\n", "\n");
            int at = scene.IndexOf("m_EditorClassIdentifier: Shredsquatch.Powerups.PowerupSpawner\n", System.StringComparison.Ordinal);
            Assert.That(at, Is.GreaterThanOrEqualTo(0), "the game scene has a power-up spawner");

            int start = scene.LastIndexOf("\n--- ", at, System.StringComparison.Ordinal);
            int end = scene.IndexOf("\n--- ", at, System.StringComparison.Ordinal);
            string block = scene.Substring(start, (end < 0 ? scene.Length : end) - start);

            StringAssert.Contains("\n  _powerupHeight: 1.5\n", block);
            StringAssert.Contains("\n  _coinHeight: 0.5\n", block);
            StringAssert.DoesNotContain("_spawnHeight", block);
        }

        [Test]
        public void OnSurface_ReadsTheSnowNotATrigger()
        {
            GroundBox("Snow", 0f, 2f, 10f, false);
            GroundBox("Trigger", 2f, 5f, 2f, true);
            Transform player = Track(new GameObject("Player")).transform;
            player.position = Vector3.zero;

            PowerupSpawner spawner = Track(new GameObject("Spawner")).AddComponent<PowerupSpawner>();
            spawner.SetPlayerReference(player);
            Physics.SyncTransforms();

            Assert.That(spawner.OnSurface(0f, 0f, 0.5f, out Vector3 on), Is.True, "over the box");
            Assert.That(on.y, Is.EqualTo(2.5f).Within(1e-3f), "half a metre over its top, under the trigger");
            Assert.That(on.x, Is.EqualTo(0f).Within(1e-4f), "straight over the point asked");
            Assert.That(on.z, Is.EqualTo(0f).Within(1e-4f));

            Assert.That(spawner.OnSurface(10000f, 10000f, 0.5f, out _), Is.False, "nothing there");
        }
    }
}
