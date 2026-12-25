using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A scene built the way the game builds it (SceneInitializer) has the couloir's rockfall and
    /// the course's section banners, both handed the rider.
    /// </summary>
    [TestFixture]
    public class CourseSceneTests
    {
        private HashSet<GameObject> _before;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _before = new HashSet<GameObject>();
            foreach (GameObject root in Roots()) _before.Add(root);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;

            // Everything the scene build made (not the engine's own "[...]" objects)
            foreach (GameObject root in Roots())
            {
                if (root != null && !_before.Contains(root) && !root.name.StartsWith("[")) Object.Destroy(root);
            }
            yield return null;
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

        [UnityTest]
        public IEnumerator ASceneBuild_HasTheRockfallAndTheBanners_WithTheRider()
        {
            // This test is about the wiring: the many systems a scene build starts may complain
            // about what a test scene lacks (no prefabs, no camera)
            LogAssert.ignoreFailingMessages = true;

            new GameObject("GameManager").AddComponent<GameManager>();
            var rider = new GameObject("Player");
            rider.tag = "Player";
            rider.AddComponent<CharacterController>();
            rider.AddComponent<PlayerInput>();
            rider.AddComponent<SnowboardPhysics>();
            rider.AddComponent<JumpController>();
            rider.AddComponent<CrashHandler>();
            rider.AddComponent<PlayerController>();
            yield return null;

            // The scene build adopts the scene's rider; no Sasquatch is wanted here
            var scene = new GameObject("SceneInitializer");
            scene.SetActive(false);
            SceneInitializer init = scene.AddComponent<SceneInitializer>();
            FieldInfo sasquatch = typeof(SceneInitializer).GetField("_initializeSasquatch", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(sasquatch, "SceneInitializer._initializeSasquatch");
            sasquatch.SetValue(init, false);
            scene.SetActive(true);
            yield return null;
            yield return null;

            CouloirRockfall[] rockfalls = Object.FindObjectsByType<CouloirRockfall>(FindObjectsSortMode.None);
            CourseAnnouncer[] announcers = Object.FindObjectsByType<CourseAnnouncer>(FindObjectsSortMode.None);
            Assert.AreEqual(1, rockfalls.Length, "one rockfall");
            Assert.AreEqual(1, announcers.Length, "one banner announcer");
            Assert.IsTrue(rockfalls[0].HasPlayer, "the rockfall has the rider");
            IcicleDirector[] icicles = Object.FindObjectsByType<IcicleDirector>(FindObjectsSortMode.None);
            Assert.AreEqual(1, icicles.Length, "one for the ice river's icicles");
            Assert.IsTrue(icicles[0].HasPlayer, "the icicles have the rider");
            Assert.IsTrue(announcers[0].HasPlayer, "the announcer has the rider");
            Assert.AreSame(rockfalls[0].gameObject, announcers[0].gameObject, "both on the game modes object");
        }
    }
}
