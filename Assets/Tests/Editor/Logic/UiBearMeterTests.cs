using NUnit.Framework;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The HUD's bear meter, fed what WildlifeDirector.Bear reports each frame and the news of
    /// how a chase ended: up while a chase is on, fuller the closer the rider is, the gap in
    /// metres, a caption for a stumble, a moment of "GOT AWAY", and gone at once on a tag.
    /// </summary>
    [TestFixture]
    public class UiBearMeterTests
    {
        private const float Frame = 1f / 60f;
        private const float EscapeGap = 160f;
        private const float TagRadius = 3.5f;

        private static BearStatus Chase(float gap, bool stumbling = false)
        {
            return new BearStatus(true, gap, EscapeGap, TagRadius, stumbling);
        }

        [Test]
        public void NoChase_NoMeter()
        {
            var meter = new BearMeter();
            Assert.IsFalse(meter.Visible);

            meter.Update(default, Frame);
            Assert.IsFalse(meter.Visible, "the default status is no chase");
            Assert.AreEqual(0f, meter.Fill);
        }

        [Test]
        public void AChase_ShowsTheGapAndHowCloseTheRiderIs()
        {
            var meter = new BearMeter();
            BearStatus status = Chase(64.4f);
            meter.Update(status, Frame);

            Assert.IsTrue(meter.Visible);
            Assert.AreEqual(BearCaption.Bear, meter.Caption);
            Assert.AreEqual(HudLayout.BearName, BearMeter.Text(meter.Caption));
            Assert.AreEqual(64, meter.Metres);
            Assert.AreEqual(status.Closeness, meter.Fill, 1e-6f, "the bar is the status's closeness");

            // Fuller as the rider closes in, full at the tag, empty at the escape gap
            meter.Update(Chase(20f), Frame);
            Assert.Greater(meter.Fill, status.Closeness);
            meter.Update(Chase(TagRadius), Frame);
            Assert.AreEqual(1f, meter.Fill, 1e-6f);
            meter.Update(Chase(EscapeGap), Frame);
            Assert.AreEqual(0f, meter.Fill, 1e-6f);
            Assert.AreEqual(160, meter.Metres);
        }

        [Test]
        public void TheGap_IsWholeMetres_HeldInRange_AndShownPastTheBearToo()
        {
            Assert.AreEqual(0, BearMeter.MetresOf(0.2f));
            Assert.AreEqual(1, BearMeter.MetresOf(0.5f));
            Assert.AreEqual(118, BearMeter.MetresOf(117.6f));
            Assert.AreEqual(BearMeter.MaxMetres, BearMeter.MetresOf(1e7f));
            Assert.AreEqual(0, BearMeter.MetresOf(float.NaN));

            // Once the rider is past it the gap runs negative: how far away it is all the same
            Assert.AreEqual(6, BearMeter.MetresOf(-6.2f));
        }

        [Test]
        public void AStumble_ChangesTheCaption_WhileItLasts()
        {
            var meter = new BearMeter();
            meter.Update(Chase(30f), Frame);
            meter.Update(Chase(29f, true), Frame);
            Assert.AreEqual(BearCaption.Stumbled, meter.Caption);
            Assert.AreEqual(HudLayout.BearStumbled, BearMeter.Text(meter.Caption));

            meter.Update(Chase(27f), Frame);
            Assert.AreEqual(BearCaption.Bear, meter.Caption, "back on its feet");
        }

        [Test]
        public void AChaseThatGetsAway_SaysSoForAMoment_ThenTheMeterGoes()
        {
            var meter = new BearMeter();
            meter.Update(Chase(150f), Frame);
            float fill = meter.Fill;

            // The news and the status's end arrive in the same frame, in either order
            meter.GotAway();
            meter.Update(default, Frame);
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual(BearCaption.GotAway, meter.Caption);
            Assert.AreEqual(HudLayout.BearGotAway, BearMeter.Text(meter.Caption));
            Assert.LessOrEqual(meter.Fill, fill, "the bar drains as it goes");

            float shown = Frame;
            while (meter.Visible && shown < 5f)
            {
                meter.Update(default, Frame);
                shown += Frame;
            }
            Assert.AreEqual(BearMeter.GotAwaySeconds, shown, 2f * Frame, "up for 1.5 s, then gone");
            Assert.AreEqual(0f, meter.Fill);
        }

        [Test]
        public void TheEndingNews_AfterTheStatusEnded_StillSaysItGotAway()
        {
            var meter = new BearMeter();
            meter.Update(Chase(150f), Frame);
            meter.Update(default, Frame);
            Assert.IsFalse(meter.Visible, "the status ended first");

            meter.GotAway();
            meter.Update(default, Frame);
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual(BearCaption.GotAway, meter.Caption);
        }

        [Test]
        public void ATag_TakesTheMeterDownAtOnce()
        {
            var meter = new BearMeter();
            meter.Update(Chase(3f), Frame);
            meter.Tagged();
            Assert.IsFalse(meter.Visible);

            meter.Update(default, Frame);
            Assert.IsFalse(meter.Visible, "nothing lingers after a tag");
        }

        [Test]
        public void AStatusLaggingBehindTheNews_DoesNotBringTheChaseBack()
        {
            var meter = new BearMeter();
            meter.Update(Chase(2f), Frame);

            // Tagged, but the status still reports the chase for a frame
            meter.Tagged();
            meter.Update(Chase(2f), Frame);
            Assert.IsFalse(meter.Visible, "a tag ends it");

            // ...and the same for one that got away: it keeps saying so
            meter.Update(default, Frame);
            meter.Update(Chase(150f), Frame);
            meter.GotAway();
            meter.Update(Chase(151f), Frame);
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual(BearCaption.GotAway, meter.Caption);

            // Once the status has caught up, the next chase shows as ever
            meter.Update(default, Frame);
            meter.Update(Chase(80f), Frame);
            Assert.AreEqual(BearCaption.Bear, meter.Caption);
            Assert.AreEqual(80, meter.Metres);
        }

        [Test]
        public void ANewChase_TakesOverFromTheLastOnesGotAway()
        {
            var meter = new BearMeter();
            meter.Update(Chase(150f), Frame);
            meter.GotAway();
            meter.Update(default, Frame);

            meter.Update(Chase(90f), Frame);
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual(BearCaption.Bear, meter.Caption);
            Assert.AreEqual(90, meter.Metres);

            // ...and its own end is not cut short by the last one's clock
            meter.Update(default, Frame);
            Assert.IsFalse(meter.Visible);
        }

        [Test]
        public void Reset_ClearsEverything()
        {
            var meter = new BearMeter();
            meter.Update(Chase(40f, true), Frame);
            meter.GotAway();
            meter.Reset();

            Assert.IsFalse(meter.Visible);
            Assert.AreEqual(BearCaption.Bear, meter.Caption);
            Assert.AreEqual(0f, meter.Fill);
            Assert.AreEqual(0, meter.Metres);

            meter.Update(default, Frame);
            Assert.IsFalse(meter.Visible, "no got-away clock survives a reset");
        }
    }
}
