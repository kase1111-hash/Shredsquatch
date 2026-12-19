using NUnit.Framework;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Marks fade by their texture coordinates: full while more than FadeSeconds are left,
    /// smoothly down to nothing at the moment they are gone, and still exact an hour into a run.
    /// </summary>
    [TestFixture]
    public class TrackFadeTests
    {
        [Test]
        public void AFreshMark_IsAtFullStrength()
        {
            float encoded = TrackFade.Encode(130f, 100f);
            Assert.AreEqual(1f, TrackFade.Alpha(TrackFade.Left(encoded, 106f, 100f)));
            Assert.AreEqual(1f, TrackFade.Alpha(TrackFade.Left(encoded, 123f, 100f)));
        }

        [Test]
        public void AMark_IsGone_AtAndAfterItsExpiry()
        {
            float encoded = TrackFade.Encode(130f, 100f);
            Assert.AreEqual(0f, TrackFade.Alpha(TrackFade.Left(encoded, 130f, 100f)));
            Assert.AreEqual(0f, TrackFade.Alpha(TrackFade.Left(encoded, 131f, 100f)));
            Assert.AreEqual(0f, TrackFade.Alpha(TrackFade.Left(encoded, 5000f, 100f)));
        }

        [Test]
        public void TheFade_OnlyEverGoesDown()
        {
            float encoded = TrackFade.Encode(30f, 0f);
            float previous = 1f;
            for (float now = 20f; now <= 32f; now += 0.05f)
            {
                float alpha = TrackFade.Alpha(TrackFade.Left(encoded, now, 0f));
                Assert.LessOrEqual(alpha, previous + 1e-6f, "at " + now);
                Assert.GreaterOrEqual(alpha, 0f);
                previous = alpha;
            }

            Assert.Greater(TrackFade.Alpha(TrackFade.Left(encoded, 27f, 0f)), 0.4f, "half way through the fade");
            Assert.Less(TrackFade.Alpha(TrackFade.Left(encoded, 27f, 0f)), 0.6f);
        }

        [Test]
        public void TheTextureTransform_MapsTheExpiryToZero()
        {
            const float epoch = 412.5f;
            const float now = 980.25f;
            TrackFade.Transform(now, epoch, out float scale, out float offset);
            Assert.AreEqual(1f / TrackFade.FadeSeconds, scale, 1e-7f);

            float encoded = TrackFade.Encode(now, epoch);
            Assert.AreEqual(0f, encoded * scale + offset, 1e-5f);
            Assert.AreEqual(1f, TrackFade.Encode(now + TrackFade.FadeSeconds, epoch) * scale + offset, 1e-5f);
        }

        [Test]
        public void TheFade_IsStillExact_TenHoursIn()
        {
            const float now = 36000.37f;
            float encoded = TrackFade.Encode(now + 3.21f, 0f);
            float left = TrackFade.Left(encoded, now, 0f);
            Assert.AreEqual(3.21f / TrackFade.FadeSeconds, left, 0.002f);
        }

        [Test]
        public void TheColumns_RunFromNothingToFull()
        {
            Assert.AreEqual(0f, TrackFade.ColumnAlpha(0));
            Assert.AreEqual(1f, TrackFade.ColumnAlpha(TrackFade.Columns - 1));
            for (int c = 1; c < TrackFade.Columns; c++)
            {
                Assert.Greater(TrackFade.ColumnAlpha(c), TrackFade.ColumnAlpha(c - 1));
            }
        }
    }
}
