using NUnit.Framework;
using Shredsquatch.Slalom;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The HUD's slalom row apart from the HUD: it counts the gates from the news, flashes a miss,
    /// keeps the course clock, and goes once the course is done or left.
    /// </summary>
    [TestFixture]
    public class UiSlalomMeterTests
    {
        private const int Course = 2;

        [Test]
        public void Entered_ShowsGateZero()
        {
            var meter = new SlalomMeter();
            Assert.IsFalse(meter.Visible);
            meter.Heard(News(SlalomMoment.Entered, 0));
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual("GATE 0/10", meter.Caption);
            Assert.IsTrue(meter.Clean);
            Assert.AreEqual(0f, meter.Fill);
        }

        [Test]
        public void GatesPassed_CountUp()
        {
            var meter = Entered();
            for (int gate = 1; gate <= 4; gate++) meter.Heard(News(SlalomMoment.GatePassed, gate, gate * 0.9f));
            Assert.AreEqual("GATE 4/10", meter.Caption);
            Assert.AreEqual(0.4f, meter.Fill, 1e-5f);
            Assert.AreEqual(4, meter.PassedGates);
            Assert.AreEqual(36, meter.Tenths);
        }

        [Test]
        public void AMiss_Flashes_ThenTheCaptionComesBack()
        {
            var meter = Entered();
            for (int gate = 1; gate <= 3; gate++) meter.Heard(News(SlalomMoment.GatePassed, gate));
            meter.Heard(News(SlalomMoment.GateMissed, 4, 3.6f, false));
            Assert.AreEqual("MISSED  4/10", meter.Caption);
            Assert.IsTrue(meter.Missing);
            Assert.IsFalse(meter.Clean);
            Assert.AreEqual(1, meter.MissedGates);

            meter.Tick(0.5f);
            Assert.IsTrue(meter.Missing);
            meter.Tick(0.55f);
            Assert.IsFalse(meter.Missing);
            Assert.AreEqual("GATE 4/10", meter.Caption);
            Assert.IsFalse(meter.Clean, "a miss stays on the run");
        }

        [Test]
        public void TheClock_RunsFromTheFirstGate()
        {
            var meter = Entered();
            meter.Tick(5f);
            Assert.AreEqual(0, meter.Tenths, "not before the first gate");
            meter.Heard(News(SlalomMoment.GatePassed, 1, 0f));
            meter.Tick(1.25f);
            Assert.AreEqual(12, meter.Tenths);
        }

        [Test]
        public void Finished_HoldsTheRow_ThenGoes()
        {
            var meter = Entered();
            meter.Heard(News(SlalomMoment.Finished, 10, 21.4f, true));
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual(1f, meter.Fill);
            Assert.AreEqual(214, meter.Tenths);
            meter.Tick(SlalomMeter.DoneSeconds - 0.1f);
            Assert.IsTrue(meter.Visible);
            Assert.AreEqual(214, meter.Tenths, "the clock stopped at the finish");
            meter.Tick(0.2f);
            Assert.IsFalse(meter.Visible);
        }

        [Test]
        public void Abandoned_GoesAtOnce()
        {
            var meter = Entered();
            meter.Heard(News(SlalomMoment.GatePassed, 1));
            meter.Heard(News(SlalomMoment.Abandoned, 1));
            Assert.IsFalse(meter.Visible);
        }

        [Test]
        public void AnotherCoursesNews_IsIgnored()
        {
            var meter = Entered();
            meter.Heard(new SlalomNews(SlalomMoment.GatePassed, Course + 1, 5, 10, 5, 100, 4f, true));
            Assert.AreEqual("GATE 0/10", meter.Caption);
            meter.Heard(new SlalomNews(SlalomMoment.Abandoned, Course + 1, 5, 10, 0, 0, 4f, true));
            Assert.IsTrue(meter.Visible);
        }

        [Test]
        public void TheWords()
        {
            Assert.AreEqual("12.3 s", SlalomMeter.Time(123));
            Assert.AreEqual("0.0 s", SlalomMeter.Time(-4));
            Assert.AreEqual("99.9 s", SlalomMeter.Time(5000));
            Assert.AreSame(SlalomMeter.Time(77), SlalomMeter.Time(77), "each time text is made once");
            Assert.AreEqual("GATE 10/10", SlalomMeter.Gate(10, 10));
            Assert.AreEqual("MISSED  10/10", SlalomMeter.Missed(10, 10));
            Assert.AreEqual("SLALOM CLEAN!", SlalomMeter.FinishTitle(true));
            Assert.AreEqual("SLALOM DONE", SlalomMeter.FinishTitle(false));
            Assert.AreEqual("+1,950  10/10 gates in 21.4 s", SlalomMeter.FinishSubtitle(1950, 10, 10, 21.4f));
            Assert.AreEqual("8/10 gates in 30.0 s", SlalomMeter.FinishSubtitle(0, 8, 10, 30f));

            Assert.IsNull(SlalomMeter.News(0, 0));
            Assert.AreEqual("Rode a clean slalom!", SlalomMeter.News(1, 1));
            Assert.AreEqual("Rode a slalom!", SlalomMeter.News(1, 0));
            Assert.AreEqual("Rode 3 slaloms, 2 clean!", SlalomMeter.News(3, 2));
            Assert.AreEqual("Rode 3 clean slaloms!", SlalomMeter.News(3, 3));
            Assert.AreEqual("Rode 3 slaloms!", SlalomMeter.News(3, 0));

            int longest = "Achievement: Get Me Off This Mountain!".Length;
            for (int n = 1; n <= 9999; n += n < 20 ? 1 : 997)
            {
                for (int c = 0; c <= n; c += c < 20 ? 1 : 997)
                {
                    Assert.LessOrEqual(SlalomMeter.News(n, c).Length, longest);
                }
            }
        }

        private static SlalomMeter Entered()
        {
            var meter = new SlalomMeter();
            meter.Heard(News(SlalomMoment.Entered, 0));
            return meter;
        }

        private static SlalomNews News(SlalomMoment moment, int gate, float seconds = 0f, bool clean = true)
        {
            return new SlalomNews(moment, Course, gate, 10, gate, 0, seconds, clean);
        }
    }
}
