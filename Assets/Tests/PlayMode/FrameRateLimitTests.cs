using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>The frame rate limit reaches the engine and is put back with the scene, and the FPS counter comes and goes with its setting.</summary>
    [TestFixture]
    public class FrameRateLimitTests
    {
        private int _limit;
        private bool _showFps;
        private int _vSync;
        private int _target;
        private GameObject _obj;

        [SetUp]
        public void SetUp()
        {
            _limit = GameSettings.FrameRateLimit;
            _showFps = GameSettings.ShowFps;
            _vSync = QualitySettings.vSyncCount;
            _target = Application.targetFrameRate;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_obj != null) Object.Destroy(_obj);
            yield return null;
            GameSettings.FrameRateLimit = _limit;
            GameSettings.ShowFps = _showFps;
            QualitySettings.vSyncCount = _vSync;
            Application.targetFrameRate = _target;
        }

        [UnityTest]
        public IEnumerator TheLimit_IsKept_AndPutBackWithTheScene()
        {
            QualitySettings.vSyncCount = 3;
            Application.targetFrameRate = 77;
            GameSettings.FrameRateLimit = 60;

            _obj = new GameObject("Display");
            _obj.AddComponent<FrameRateLimiter>();
            AssertKeeps(60);

            // At once, with no wait for the next look
            foreach (int limit in new[] { 120, 240, 60 })
            {
                GameSettings.FrameRateLimit = limit;
                AssertKeeps(limit);
            }
            yield return null;

            // A change of quality level brings its own vSyncCount: it is seen to within the second
            QualitySettings.vSyncCount = 3;
            yield return new WaitForSecondsRealtime(1.3f);
            AssertKeeps(60);

            Object.Destroy(_obj);
            yield return null;
            Assert.AreEqual(3, QualitySettings.vSyncCount);
            Assert.AreEqual(77, Application.targetFrameRate);

            // ...and nothing of it is left listening
            GameSettings.FrameRateLimit = 120;
            Assert.AreEqual(3, QualitySettings.vSyncCount);
            Assert.AreEqual(77, Application.targetFrameRate);
        }

        private static void AssertKeeps(int limit)
        {
            FramePlan plan = FrameRateRules.Plan(limit, FrameRateLimiter.ScreenRate, !Application.isMobilePlatform);
            Assert.AreEqual(plan.VSyncCount, QualitySettings.vSyncCount, "vSyncCount for " + limit);
            Assert.AreEqual(plan.TargetFrameRate, Application.targetFrameRate, "targetFrameRate for " + limit);
        }

        [UnityTest]
        public IEnumerator TheCounter_ComesAndGoesWithItsSetting()
        {
            GameSettings.ShowFps = false;
            _obj = new GameObject("Display");
            var counter = _obj.AddComponent<FpsCounter>();
            yield return null;
            Assert.IsFalse(counter.IsShown);
            Assert.IsNull(GameObject.Find("FPS Canvas"), "nothing is built until it is wanted");

            GameSettings.ShowFps = true;
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.IsTrue(counter.IsShown);
            StringAssert.IsMatch("^[0-9]+ FPS$", counter.Text);

            Canvas canvas = GameObject.Find("FPS Canvas").GetComponent<Canvas>();
            Assert.Greater(canvas.sortingOrder, 20, "over the menus");
            Assert.IsFalse(canvas.GetComponent<GraphicRaycaster>().enabled, "it takes no clicks");

            GameSettings.ShowFps = false;
            yield return null;
            yield return null;
            Assert.IsFalse(counter.IsShown);

            Object.Destroy(_obj);
            yield return null;
            Assert.IsNull(GameObject.Find("FPS Canvas"), "the canvas goes with it");
        }
    }
}
