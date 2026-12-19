using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The dark down a crevasse (CrevasseDark): it closes in on the way down but leaves some
    /// light until the bottom, so the squash's hard shake is seen, and goes black soon after it,
    /// never jumping and never lightening again.
    /// </summary>
    [TestFixture]
    public class CrevasseDarkTests
    {
        private const float StillFalling = -1f;

        // When the bottom can come: straight away (a fast drop), a normal drop (~0.7 s), off the
        // lip (~1.1 s), and the latest CrevasseWatcher allows (1.3 s)
        private static readonly float[] Bottoms = { 0f, 0.35f, 0.7f, 1.1f, 1.3f, 3f };

        [Test]
        public void ClearAtTheDrop_ThenClosingIn()
        {
            Assert.AreEqual(0f, CrevasseDark.At(0f, StillFalling));

            float previous = 0f;
            for (float t = 0.1f; t <= CrevasseDark.CloseInTime; t += 0.1f)
            {
                float dark = CrevasseDark.At(t, StillFalling);
                Assert.GreaterOrEqual(dark, previous, $"lighter again at {t} s");
                previous = dark;
            }
            Assert.Greater(previous, 0.5f, "the dark should have closed in well before the bottom");
        }

        [Test]
        public void SomeLightIsLeft_UntilTheBottom()
        {
            Assert.Less(CrevasseDark.BeforeBottom, 1f);
            for (float t = 0f; t <= 5f; t += 0.05f)
            {
                Assert.LessOrEqual(CrevasseDark.At(t, StillFalling), CrevasseDark.BeforeBottom, $"too dark at {t} s");
            }
            Assert.AreEqual(CrevasseDark.BeforeBottom, CrevasseDark.At(5f, StillFalling), 1e-6f);
        }

        [Test]
        public void TheBottom_NoJumpToBlack()
        {
            foreach (float bottom in Bottoms)
            {
                Assert.AreEqual(CrevasseDark.At(bottom, StillFalling), CrevasseDark.At(bottom, bottom), 1e-6f,
                    $"bottom at {bottom} s: the dark jumped");

                // A frame after the bottom there is still light to see the shake by
                Assert.Less(CrevasseDark.At(bottom + 1f / 60f, bottom), 0.8f, $"bottom at {bottom} s");
                Assert.Less(CrevasseDark.At(bottom + CrevasseDark.AfterBottom * 0.5f, bottom), 0.9f, $"bottom at {bottom} s");
            }
        }

        [Test]
        public void BlackSoonAfterTheBottom_AndStaysBlack()
        {
            Assert.Greater(CrevasseDark.AfterBottom, 0.1f, "too short for the shake to be seen");
            Assert.LessOrEqual(CrevasseDark.AfterBottom, 0.6f, "the dark should follow the squash quickly");

            foreach (float bottom in Bottoms)
            {
                Assert.AreEqual(1f, CrevasseDark.At(bottom + CrevasseDark.AfterBottom, bottom), 1e-5f, $"bottom at {bottom} s");
                Assert.AreEqual(1f, CrevasseDark.At(bottom + 10f, bottom), 1e-5f, $"bottom at {bottom} s");
            }
        }

        [Test]
        public void NeverLightensAgain()
        {
            foreach (float bottom in Bottoms)
            {
                float previous = 0f;
                for (float t = 0f; t <= bottom + 1f; t += 0.002f)
                {
                    float dark = CrevasseDark.At(t, t >= bottom ? bottom : StillFalling);
                    Assert.GreaterOrEqual(dark, previous - 1e-6f, $"bottom at {bottom} s: lighter again at {t} s");
                    Assert.That(dark, Is.InRange(0f, 1f));
                    previous = dark;
                }
                Assert.AreEqual(1f, previous, 1e-5f, $"bottom at {bottom} s: not black in the end");
            }
        }
    }
}
