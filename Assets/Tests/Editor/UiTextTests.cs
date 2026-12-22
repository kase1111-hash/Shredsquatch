using System.Globalization;
using System.Threading;
using NUnit.Framework;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How numbers are written on the HUD and in the menus.
    /// </summary>
    [TestFixture]
    public class UiTextTests
    {
        [TestCase(0f, "0.00 km")]
        [TestCase(0.004f, "0.00 km")]
        [TestCase(0.29f, "0.29 km")]
        [TestCase(3.42f, "3.42 km")]
        [TestCase(5.1f, "5.10 km")]
        [TestCase(12.05f, "12.05 km")]
        [TestCase(123.456f, "123.45 km")]
        public void Km_WritesTwoDecimals(float km, string expected)
        {
            Assert.AreEqual(expected, UiText.Km(km));
        }

        [Test]
        public void Km_NeverShowsAMilestoneEarly()
        {
            // The 5 km unlock happens at 5.0, so 4.999 km must not read as "5.00 km"
            Assert.AreEqual("4.99 km", UiText.Km(4.999f));
            Assert.AreEqual("4.99 km", UiText.Km(4.9951f));
            Assert.AreEqual("5.00 km", UiText.Km(5f));
            Assert.AreEqual("9.99 km", UiText.Km(9.9999f));
        }

        [Test]
        public void Km_AgreesWithTheCachedHundredths()
        {
            for (float km = 0f; km < 31f; km += 0.0137f)
            {
                Assert.AreEqual(UiText.Km(km), UiText.KmFromHundredths(UiText.Hundredths(km)));
            }
        }

        [Test]
        public void Hundredths_NeverDecreasesAsDistanceGrows()
        {
            int last = 0;
            for (float km = 0f; km < 31f; km += 0.0009f)
            {
                int now = UiText.Hundredths(km);
                Assert.GreaterOrEqual(now, last, "at " + km);
                last = now;
            }
        }

        [TestCase(float.NaN)]
        [TestCase(-1f)]
        [TestCase(float.NegativeInfinity)]
        public void Km_TreatsNonsenseAsZero(float km)
        {
            Assert.AreEqual("0.00 km", UiText.Km(km));
        }

        [Test]
        public void Km_SurvivesHugeValues()
        {
            Assert.DoesNotThrow(() => UiText.Km(float.MaxValue));
            Assert.DoesNotThrow(() => UiText.Km(float.PositiveInfinity));
        }

        [TestCase(0, "0")]
        [TestCase(950, "950")]
        [TestCase(128450, "128,450")]
        [TestCase(1234567, "1,234,567")]
        public void Number_GroupsThousands(int value, string expected)
        {
            Assert.AreEqual(expected, UiText.Number(value));
        }

        [TestCase(117.6f, "118")]
        [TestCase(0.4f, "0")]
        [TestCase(15f, "15")]
        public void Whole_RoundsToTheNearest(float value, string expected)
        {
            Assert.AreEqual(expected, UiText.Whole(value));
        }

        [TestCase(38.24f, "38.2")]
        [TestCase(87.36f, "87.4")]
        [TestCase(1f, "1.0")]
        [TestCase(0f, "0.0")]
        public void Tenths_KeepsOneDecimal(float value, string expected)
        {
            Assert.AreEqual(expected, UiText.Tenths(value));
        }

        [TestCase(0f, "0:00")]
        [TestCase(59.9f, "0:59")]
        [TestCase(312.4f, "5:12")]
        [TestCase(3725f, "62:05")]
        [TestCase(-3f, "0:00")]
        public void Clock_WritesMinutesAndSeconds(float seconds, string expected)
        {
            Assert.AreEqual(expected, UiText.Clock(seconds));
        }

        [TestCase(0.0, "0:00.000")]
        [TestCase(-3.0, "0:00.000")]
        [TestCase(59.9999, "0:59.999")]
        [TestCase(60.0, "1:00.000")]
        [TestCase(4264.3829, "71:04.382")]
        [TestCase(7200.0005, "120:00.000")]
        [TestCase(double.NaN, "0:00.000")]
        public void ClockMs_WritesMinutesSecondsAndMilliseconds(double seconds, string expected)
        {
            Assert.AreEqual(expected, UiText.ClockMs(seconds));
        }

        [Test]
        public void ClockMs_KeepsItsMilliseconds_AfterHoursOfFrames()
        {
            // An hour and a half of a fast screen's frames, summed as GameManager sums it
            double seconds = 0.0;
            float frame = 1f / 256f;
            for (int i = 0; i < 5400 * 256; i++) seconds += frame;
            Assert.AreEqual("90:00.000", UiText.ClockMs(seconds));
        }

        [TestCase(3.4159f, "3.42 s")]
        [TestCase(0f, "0.00 s")]
        [TestCase(-1f, "0.00 s")]
        public void Seconds_WritesHundredths(float seconds, string expected)
        {
            Assert.AreEqual(expected, UiText.Seconds(seconds));
        }

        [TestCase(0f, "0%")]
        [TestCase(0.7f, "70%")]
        [TestCase(0.05f, "5%")]
        [TestCase(1f, "100%")]
        public void Percent_WritesWholePercent(float value, string expected)
        {
            Assert.AreEqual(expected, UiText.Percent(value));
        }

        [TestCase(1f, "x1")]
        [TestCase(1.1f, "x1.1")]
        [TestCase(1.3f, "x1.3")]
        [TestCase(1.5f, "x1.5")]
        [TestCase(2f, "x2")]
        [TestCase(4f, "x4")]
        [TestCase(1.25f, "x1.3")]
        [TestCase(float.NaN, "x1")]
        public void Times_WritesAMultiplierWithoutATrailingZero(float value, string expected)
        {
            Assert.AreEqual(expected, UiText.Times(value));
        }

        [Test]
        public void Formatting_IgnoresTheMachinesRegion()
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                // German writes 3,42 and 128.450
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");

                Assert.AreEqual("3.42 km", UiText.Km(3.42f));
                Assert.AreEqual("128,450", UiText.Number(128450));
                Assert.AreEqual("38.2", UiText.Tenths(38.24f));
                Assert.AreEqual("118", UiText.Whole(117.6f));
                Assert.AreEqual("5:12", UiText.Clock(312f));
                Assert.AreEqual("70%", UiText.Percent(0.7f));
                Assert.AreEqual("x1.5", UiText.Times(1.5f));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }
    }
}
