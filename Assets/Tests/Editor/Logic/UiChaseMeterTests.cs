using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The HUD's chase meter apart from the HUD: up while the Sasquatch hunts, fuller the closer
    /// it is, pulsing close in, and saying "SASQUATCH  LOST" a few seconds after it escapes or
    /// gives up.
    /// </summary>
    [TestFixture]
    public class UiChaseMeterTests
    {
        [Test]
        public void Hidden_UntilItHunts()
        {
            var meter = new ChaseMeter();
            meter.Update(false, 500f, false, 0.1f);
            Assert.IsFalse(meter.Visible);
            meter.Update(true, 500f, false, 0.1f);
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual(ChaseCaption.Hunting, meter.Caption);
        }

        [Test]
        public void Fill_AndMetres_FollowTheGap()
        {
            var meter = new ChaseMeter();
            meter.Update(true, 250f, false, 0.1f);
            Assert.AreEqual(0.75f, meter.Fill, 1e-5f);
            meter.Update(true, 1000f, false, 0.1f);
            Assert.AreEqual(0f, meter.Fill, 1e-5f);
            meter.Update(true, 1500f, false, 0.1f);
            Assert.AreEqual(0f, meter.Fill, 1e-5f);
            meter.Update(true, -5f, false, 0.1f);
            Assert.AreEqual(1f, meter.Fill, 1e-5f);
            Assert.AreEqual(0, meter.Metres);

            meter.Update(true, 123.5f, false, 0.1f);
            Assert.AreEqual(124, meter.Metres);
            meter.Update(true, 123456f, false, 0.1f);
            Assert.AreEqual(ChaseMeter.MaxMetres, meter.Metres);
        }

        [Test]
        public void Dazed_SaysSo_AndDoesNotPulse()
        {
            var meter = new ChaseMeter();
            meter.Update(true, 100f, false, 0.1f);
            Assert.IsTrue(meter.Pulsing, "under 150 m it pulses");
            meter.Update(true, 100f, true, 0.1f);
            Assert.AreEqual(ChaseCaption.Dazed, meter.Caption);
            Assert.IsFalse(meter.Pulsing);
            meter.Update(true, 160f, false, 0.1f);
            Assert.IsFalse(meter.Pulsing);
        }

        [Test]
        public void Danger_RunsFromTheRedZoneIn()
        {
            var meter = new ChaseMeter();
            meter.Update(true, 300f, false, 0.1f);
            Assert.AreEqual(0f, meter.Danger, 1e-5f);
            meter.Update(true, 40f, false, 0.1f);
            Assert.AreEqual(1f, meter.Danger, 1e-5f);
            meter.Update(true, 170f, false, 0.1f);
            Assert.AreEqual(0.5f, meter.Danger, 1e-5f);
            meter.Update(false, 170f, false, 0.1f);
            Assert.AreEqual(0f, meter.Danger);
        }

        [Test]
        public void OnHard_ItStartsLater()
        {
            Assert.AreSame(ChaseGaps.Normal, ChaseGaps.For(Difficulty.Normal));
            Assert.AreSame(ChaseGaps.Normal, ChaseGaps.For(Difficulty.Easy));

            var meter = new ChaseMeter { Gaps = ChaseGaps.For(Difficulty.Hard) };
            meter.Update(true, 200f, false, 0.1f);
            Assert.AreEqual(0.6f, meter.Fill, 1e-5f);
            Assert.AreEqual(0f, meter.Danger, "where it settles on Hard is not the red yet");
            Assert.That(200f, Is.InRange(meter.Gaps.Danger, meter.Gaps.Warn), "but amber");
            meter.Update(true, 95f, false, 0.1f);
            Assert.AreEqual(0.5f, meter.Danger, 1e-5f);
            Assert.IsFalse(meter.Pulsing);
            meter.Update(true, 79f, false, 0.1f);
            Assert.IsTrue(meter.Pulsing);
            meter.Update(true, 500f, false, 0.1f);
            Assert.AreEqual(0f, meter.Fill);

            meter.Reset();
            Assert.AreSame(ChaseGaps.Hard, meter.Gaps, "a reset between stretches is still the same run");
        }

        [Test]
        public void OnExtreme_ItStartsLaterStill()
        {
            var meter = new ChaseMeter { Gaps = ChaseGaps.For(Difficulty.Extreme) };
            meter.Update(true, 126f, false, 0.1f);
            Assert.AreEqual(0f, meter.Danger, "where it settles on Extreme is not the red yet");
            Assert.That(126f, Is.InRange(meter.Gaps.Danger, meter.Gaps.Warn), "but amber");
            Assert.That(meter.Fill, Is.InRange(0.5f, 0.75f), "with room left on the bar for what is worse");
            meter.Update(true, 70f, false, 0.1f);
            Assert.AreEqual(0.5f, meter.Danger, 1e-5f);
            Assert.IsFalse(meter.Pulsing);
            meter.Update(true, 54f, false, 0.1f);
            Assert.IsTrue(meter.Pulsing);
            meter.Update(true, 40f, false, 0.1f);
            Assert.AreEqual(1f, meter.Danger, 1e-5f);
        }

        [Test]
        public void Lost_DrainsThenGoes_AndANewHuntStartsAfresh()
        {
            var meter = new ChaseMeter();
            meter.Update(true, 600f, false, 0.1f);
            meter.Lost();
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual(ChaseCaption.Lost, meter.Caption);
            Assert.AreEqual(600, meter.Metres, "its metres stay where they were");

            float last = meter.Fill;
            for (float t = 0f; t < ChaseMeter.LostSeconds - 0.15f; t += 0.1f)
            {
                meter.Update(false, 0f, false, 0.1f);
                Assert.IsTrue(meter.Visible);
                Assert.LessOrEqual(meter.Fill, last);
                last = meter.Fill;
            }
            meter.Update(false, 0f, false, 0.2f);
            Assert.IsFalse(meter.Visible);
            Assert.AreEqual(0f, meter.Fill);

            meter.Lost();
            meter.Update(true, 450f, false, 0.1f);
            Assert.AreEqual(ChaseCaption.Hunting, meter.Caption, "a new one ends the lost one's caption");
            Assert.AreEqual(450, meter.Metres);
        }

        [Test]
        public void Reset_HidesItAll()
        {
            var meter = new ChaseMeter();
            meter.Update(true, 100f, false, 0.1f);
            meter.Reset();
            Assert.IsFalse(meter.Visible);
            Assert.AreEqual(0f, meter.Fill);
            Assert.AreEqual(0, meter.Metres);
            Assert.IsFalse(meter.Pulsing);
        }

        [Test]
        public void Captions_AreTheLayoutsWords()
        {
            Assert.AreEqual(HudLayout.ChaseName, ChaseMeter.Text(ChaseCaption.Hunting));
            Assert.AreEqual(HudLayout.ChaseDazed, ChaseMeter.Text(ChaseCaption.Dazed));
            Assert.AreEqual(HudLayout.ChaseLost, ChaseMeter.Text(ChaseCaption.Lost));
            Assert.AreEqual("SASQUATCH  LOST", HudLayout.ChaseLost);
        }
    }
}
