using System.Globalization;
using System.Threading;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests
{
    public class SessionNoteTests
    {
        private static string Line(double metres = 12345.0, double kmh = 87.4) =>
            SessionNote.Line("Playing", "Standard", metres, kmh, 613.2, 1704, 959, true, "Medium", 41L * 1048576L);

        [Test]
        public void SaysWhereTheRiderIsAndHowTheGameIsSet()
        {
            Assert.AreEqual("Playing Standard, 12.35 km, 87 km/h, on for 613 s, 1704x959, smooth, Medium, 41 MB managed", Line());
        }

        [Test]
        public void ReadsTheSameInEveryLanguage()
        {
            CultureInfo before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
                StringAssert.Contains("12.35 km", Line());
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = before;
            }
        }

        [Test]
        public void ShowsANumberThatIsNotOne()
        {
            StringAssert.Contains("NaN km/h", Line(kmh: double.NaN));
        }
    }
}
