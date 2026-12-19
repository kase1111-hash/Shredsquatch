using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The Sasquatch's stun: a hit dazes it for a moment, hits while it is dazed or shaking it off
    /// do nothing, and it cannot be kept stunned by throwing at it nonstop.
    /// </summary>
    [TestFixture]
    public class ThrowStunWindowTests
    {
        private static StunWindow Window() => new StunWindow(Constants.Targets.StunImmunitySeconds);

        private static void Pass(StunWindow window, float seconds)
        {
            const float frame = 1f / 60f;
            for (float t = 0f; t < seconds - 1e-4f; t += frame) window.Tick(frame);
        }

        [Test]
        public void AHit_StunsForTheStunTime()
        {
            StunWindow window = Window();
            Assert.IsTrue(window.CanStun);
            Assert.IsTrue(window.TryStun(Constants.Targets.StunSeconds));
            Assert.IsTrue(window.IsStunned);
            Assert.IsFalse(window.IsImmune);

            Pass(window, Constants.Targets.StunSeconds - 0.05f);
            Assert.IsTrue(window.IsStunned, "still dazed just before the end");

            Pass(window, 0.1f);
            Assert.IsFalse(window.IsStunned, "and over it just after");
        }

        [Test]
        public void HitsWhileDazed_DoNotExtendIt()
        {
            StunWindow window = Window();
            window.TryStun(Constants.Targets.StunSeconds);
            Pass(window, 0.5f);
            float left = window.StunLeft;

            Assert.IsFalse(window.TryStun(Constants.Targets.StunSeconds));
            Assert.AreEqual(left, window.StunLeft, 1e-5f);
        }

        [Test]
        public void AfterTheDaze_ItIsImmuneForAWhile_ThenCanBeStunnedAgain()
        {
            StunWindow window = Window();
            window.TryStun(Constants.Targets.StunSeconds);
            Pass(window, Constants.Targets.StunSeconds + 0.05f);

            Assert.IsTrue(window.IsImmune);
            Assert.IsFalse(window.CanStun);
            Assert.IsFalse(window.TryStun(Constants.Targets.StunSeconds), "a hit straight after only thuds");

            Pass(window, Constants.Targets.StunImmunitySeconds - 0.2f);
            Assert.IsFalse(window.TryStun(Constants.Targets.StunSeconds), "still shaking it off");

            Pass(window, 0.3f);
            Assert.IsFalse(window.IsImmune);
            Assert.IsTrue(window.CanStun);
            Assert.IsTrue(window.TryStun(Constants.Targets.StunSeconds), "fair game again");
        }

        [Test]
        public void NonstopHits_StunItOnlyOncePerWindow()
        {
            StunWindow window = Window();
            int stuns = 0;
            const float frame = 1f / 60f;

            // Ten seconds of pellets every 0.16 s: stunned, then immune, then stunned again...
            float sinceShot = 0f;
            for (float t = 0f; t < 10f; t += frame)
            {
                sinceShot += frame;
                if (sinceShot >= 0.16f)
                {
                    sinceShot = 0f;
                    if (window.TryStun(Constants.Targets.StunSeconds)) stuns++;
                }
                window.Tick(frame);
            }

            float cycle = Constants.Targets.StunSeconds + Constants.Targets.StunImmunitySeconds;
            Assert.AreEqual((int)(10f / cycle) + 1, stuns, 1);
            Assert.Less(stuns, 4, "a stream of hits cannot keep it dazed");
        }

        [Test]
        public void TheDaze_ComesOnFast_Holds_AndEasesOff()
        {
            StunWindow window = Window();
            Assert.AreEqual(0f, window.Daze);

            window.TryStun(Constants.Targets.StunSeconds);
            Assert.AreEqual(0f, window.Daze, 1e-5f, "starts from nothing");

            window.Tick(StunWindow.DazeIn);
            Assert.AreEqual(1f, window.Daze, 1e-4f, "fully dazed in a blink");

            window.Tick(0.4f);
            Assert.AreEqual(1f, window.Daze, 1e-4f);

            window.Tick(Constants.Targets.StunSeconds - StunWindow.DazeIn - 0.4f - StunWindow.DazeOut * 0.5f);
            Assert.Greater(window.Daze, 0.1f);
            Assert.Less(window.Daze, 0.9f, "coming round");

            window.Tick(StunWindow.DazeOut);
            Assert.AreEqual(0f, window.Daze, "over it");
        }

        [Test]
        public void NothingStuns_WithoutAStun()
        {
            StunWindow window = Window();
            Assert.IsFalse(window.TryStun(0f));
            Assert.IsFalse(window.TryStun(-1f));
            Assert.IsFalse(window.TryStun(float.NaN));
            Assert.IsTrue(window.CanStun);

            window.Tick(-1f);
            window.Tick(float.NaN);
            Assert.IsTrue(window.CanStun);
        }

        [Test]
        public void Reset_ClearsTheDazeAndTheImmunity()
        {
            StunWindow window = Window();
            window.TryStun(Constants.Targets.StunSeconds);
            window.Reset();
            Assert.IsFalse(window.IsStunned);
            Assert.IsFalse(window.IsImmune);
            Assert.AreEqual(0f, window.Daze);
            Assert.IsTrue(window.TryStun(Constants.Targets.StunSeconds));
        }
    }
}
