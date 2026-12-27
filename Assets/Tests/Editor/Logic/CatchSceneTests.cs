using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The moment before the results of a catch: two and a half seconds, sooner for a press once the mashing
    /// is over, and neither rushed nor held up by a hitch or a hidden tab.
    /// </summary>
    [TestFixture]
    public class CatchSceneTests
    {
        private const float Frame = 1f / 60f;

        private static float Until(CatchScene scene, System.Func<float, bool> pressed)
        {
            float seconds = 0f;
            for (int i = 0; i < 1000; i++)
            {
                bool done = scene.Step(Frame, pressed(seconds));
                seconds += Frame;
                if (done) return seconds;
            }
            Assert.Fail("it never ended");
            return 0f;
        }

        [Test]
        public void LeftAlone_ItRunsItsTime_Once()
        {
            var scene = new CatchScene();
            Assert.IsFalse(scene.Step(Frame, true), "not begun");
            scene.Begin();
            Assert.AreEqual(CatchScene.Seconds, Until(scene, _ => false), 0.05f);
            Assert.IsFalse(scene.Running);
            Assert.IsFalse(scene.Step(5f, true), "and only once");
        }

        [Test]
        public void MashedKeysDoNothing_ALaterPressEndsIt()
        {
            var scene = new CatchScene();
            scene.Begin();
            Assert.AreEqual(1f, Until(scene, t => t < CatchScene.SkipAfter - Frame || t > 1f - Frame), 0.05f);

            scene.Begin();
            Assert.AreEqual(CatchScene.SkipAfter, Until(scene, _ => true), 0.05f);
        }

        [Test]
        public void AHiddenTab_DoesNotRunItOut()
        {
            var scene = new CatchScene();
            scene.Begin();
            Assert.IsFalse(scene.Step(300f, false));
            Assert.AreEqual(CatchScene.MostStep, scene.Age, 1e-4f);
            Assert.IsFalse(scene.Step(-1f, false));
            Assert.IsFalse(scene.Step(float.NaN, false));
            Assert.AreEqual(CatchScene.MostStep, scene.Age, 1e-4f);
            scene.Stop();
            Assert.IsFalse(scene.Step(5f, true), "another page came up");
        }
    }
}
