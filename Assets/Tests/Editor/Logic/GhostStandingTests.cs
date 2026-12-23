using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Who is ahead in the race against the ghost, what is said of it, and how it ends.</summary>
    [TestFixture]
    public class GhostStandingTests
    {
        private const double Frame = 1.0 / 60.0;

        private static GhostTape Steady(double seconds, double speed) => GhostTapeTests.Ride(seconds, t => speed);

        [Test]
        public void Gap_IsInMetresAndSeconds()
        {
            GhostTape tape = Steady(100.0, 20.0);
            var standing = new GhostStanding();
            standing.Step(tape, 50.0, 960.0, Frame);
            Assert.AreEqual(40.0, standing.GapMetres, 0.1);
            Assert.AreEqual(2.0, standing.GapSeconds, 0.01);
            standing.Step(tape, 50.0, 1040.0, Frame);
            Assert.AreEqual(-40.0, standing.GapMetres, 0.1);
            Assert.AreEqual(-2.0, standing.GapSeconds, 0.01);
        }

        [Test]
        public void Passing_IsToldOnce_AndNotAgainAtOnce()
        {
            GhostTape tape = Steady(400.0, 20.0);
            var standing = new GhostStanding();
            int passed = 0, wasPassed = 0;
            double lastNews = -100.0;
            for (double t = 0.0; t < 200.0; t += Frame)
            {
                // Now 6 m ahead, now 6 m behind, changing over every 7 s, with a wobble across the line
                double lead = (int)(t / 7.0) % 2 == 0 ? -6.0 : 6.0;
                if (t % 7.0 < 0.5) lead = (int)(t * 20.0) % 2 == 0 ? 2.0 : -2.0;
                GhostNews news = standing.Step(tape, t, tape.DistanceAt(t) + lead, Frame);
                if (news == GhostNews.None) continue;
                Assert.GreaterOrEqual(t - lastNews, GhostStanding.BetweenNews - 0.1);
                lastNews = t;
                Assert.AreEqual(news == GhostNews.RiderPassed, lead > 0.0);
                if (news == GhostNews.RiderPassed) passed++;
                else wasPassed++;
            }
            Assert.Greater(passed + wasPassed, 4);
            Assert.Greater(passed, 0);
            Assert.LessOrEqual(passed + wasPassed, 10);
        }

        [Test]
        public void FirstLeader_HasPassedNobody()
        {
            GhostTape tape = Steady(400.0, 20.0);
            var standing = new GhostStanding();
            for (double t = 0.0; t < 100.0; t += Frame)
            {
                Assert.AreEqual(GhostNews.None, standing.Step(tape, t, t * 14.0, Frame));
            }
        }

        [Test]
        public void SlowerRider_FindsTheGhostWaitingWhereItsRunEnded()
        {
            GhostTape tape = Steady(100.0, 20.0);
            var standing = new GhostStanding();
            standing.Step(tape, 130.0, 1900.0, Frame);
            Assert.AreEqual(100.0, standing.GapMetres, 0.4);
            Assert.IsFalse(standing.IsOver);
            Assert.AreEqual(1.0, standing.Presence);

            // Later than the ghost, a few metres past where it stopped are no win: it ended on the same mat
            Assert.AreEqual(GhostNews.None, standing.Step(tape, 139.0, 2001.0, Frame));
            Assert.AreNotEqual(GhostNews.Beaten, standing.Step(tape, 139.5, 2000.0 + tape.SameEnd - 1.0, Frame));
            Assert.IsFalse(standing.IsBeaten);
            Assert.IsFalse(standing.IsOver);

            Assert.AreEqual(GhostNews.Beaten, standing.Step(tape, 140.0, 2001.0 + tape.SameEnd, Frame));
            Assert.IsTrue(standing.IsOver);
            for (int i = 0; i < 120; i++) Assert.AreEqual(GhostNews.None, standing.Step(tape, 141.0, 2030.0 + i, Frame));
            Assert.AreEqual(0.0, standing.Presence);
            Assert.AreEqual(149.0, standing.BeatenBy, 0.4);
        }

        [Test]
        public void FasterRider_IsToldAtTheEnd_AndTheGhostRidesOnBehind()
        {
            GhostTape tape = Steady(100.0, 20.0);
            var standing = new GhostStanding();
            Assert.AreEqual(GhostNews.Beaten, standing.Step(tape, 80.0, 2001.0, Frame));
            Assert.IsTrue(standing.IsBeaten);
            Assert.IsFalse(standing.IsOver);
            Assert.AreEqual(-401.0, standing.GapMetres, 0.4);
            Assert.AreEqual(1.0, standing.Presence);
            standing.Step(tape, 100.1, 2300.0, Frame);
            Assert.IsTrue(standing.IsOver);

            standing.Reset();
            Assert.IsFalse(standing.IsBeaten);
            Assert.AreEqual(1.0, standing.Presence);
        }

        [TestCase(28.0, 3.44, "GHOST +28 m 3.4 s")]
        [TestCase(-28.0, -3.44, "GHOST -28 m 3.4 s")]
        [TestCase(0.4, 0.1, "GHOST LEVEL")]
        [TestCase(-0.9, -0.1, "GHOST LEVEL")]
        [TestCase(88.0, 12.2, "GHOST +88 m 12 s")]
        [TestCase(88.0, 400.0, "GHOST +88 m")]
        [TestCase(128.0, 6.4, "GHOST +128 m 6 s")]
        [TestCase(128.0, 9.96, "GHOST +128 m")]
        [TestCase(999.7, 40.0, "GHOST +1.0 km")]
        [TestCase(1240.0, 40.0, "GHOST +1.2 km")]
        [TestCase(-12340.0, -400.0, "GHOST -12.3 km")]
        public void GapText(double metres, double seconds, string text) => Assert.AreEqual(text, GhostText.Gap(metres, seconds));

        [Test]
        public void BeatenText()
        {
            Assert.AreEqual("BEATEN +0 m", GhostText.Beaten(-0.2));
            Assert.AreEqual("BEATEN +120 m", GhostText.Beaten(120.0));
            Assert.AreEqual("BEATEN +2.5 km", GhostText.Beaten(2500.0));
            Assert.AreEqual("BEATEN +120.0 km", GhostText.Beaten(120000.0));
        }

        [Test]
        public void NoGapIsWiderThanTheModesOwnName()
        {
            // Ems of the font's bold: what the phone's HUD has room for is the 9.47 of the widest of
            // these (PhoneLayoutTests has the web's own measure of "AVALANCHE MODE", 7.5 % more)
            const double room = 9.47;
            for (int s = 0; s < 130; s += 1)
            {
                foreach (double far in new[] { 1.0, 9.0, 28.0, 99.4, 99.6, 400.0, 999.4, 999.6, 8800.0, 88800.0, 888800.0 })
                {
                    Assert.LessOrEqual(Ems(GhostText.Gap(far, s * 0.9)), room, GhostText.Gap(far, s * 0.9));
                    Assert.LessOrEqual(Ems(GhostText.Gap(-far, -s * 0.9)), room);
                }
            }
            foreach (double far in new[] { 0.0, 888.0, 8888.0, 888800.0 }) Assert.LessOrEqual(Ems(GhostText.Beaten(far)), room, GhostText.Beaten(far));
        }

        // Advance widths of the bold face
        private static double Ems(string text)
        {
            double sum = 0.0;
            foreach (char c in text)
            {
                if (char.IsDigit(c)) sum += 0.556;
                else if (c == ' ' || c == '.') sum += 0.278;
                else if (c == '+') sum += 0.584;
                else if (c == '-') sum += 0.333;
                else if (c == 'G' || c == 'O') sum += 0.778;
                else if (c == 'H' || c == 'N' || c == 'B' || c == 'A') sum += 0.722;
                else if (c == 'S' || c == 'E' || c == 'V') sum += 0.667;
                else if (c == 'T' || c == 'L') sum += 0.611;
                else if (c == 'W') sum += 0.944;
                else if (c == 'm') sum += 0.889;
                else if (c == 's' || c == 'k') sum += 0.556;
                else Assert.Fail("not measured: " + c);
            }
            return sum;
        }
    }
}
