using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Tricks;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The chase's, the landings' and the callouts' words, and the results' chase lines.</summary>
    [TestFixture]
    public class UiChaseWordingTests
    {
        // The longest line the results panel already fits
        private static readonly int LongestNews = "Achievement: Get Me Off This Mountain!".Length;

        private static readonly string[] Banned = { "Army Men", "Cloud", "Strife", "Final Fantasy", "Amped", "SSX", "Waldo", "Wally" };

        [Test]
        public void TheChaseLines()
        {
            Assert.AreEqual("SASQUATCH!", ChaseText.SpawnTitle);
            Assert.AreEqual("It's behind you. Don't crash.", ChaseText.FirstSubtitle);
            Assert.AreEqual("Another one, and it's faster", ChaseText.NextSubtitle);
            Assert.AreEqual("ESCAPED!", ChaseText.EscapedTitle);
            Assert.AreEqual("IT GAVE UP!", ChaseText.GaveUpTitle);
            Assert.AreEqual("It's coming!", ChaseText.WipeoutSubtitle);
            Assert.AreEqual("+3,000  It has lost your trail", ChaseText.EscapedSubtitle(3000));
            Assert.AreEqual("+10,500  It has lost your trail", ChaseText.EscapedSubtitle(10500));
            Assert.AreEqual("+2,000  You outlasted it", ChaseText.GaveUpSubtitle(2000));
            Assert.AreEqual("It has lost your trail", ChaseText.EscapedSubtitle(0));
            Assert.AreEqual("YOU'VE WORKED UP A SWEAT", ChaseText.SweatTitle);
            Assert.AreEqual("Here's some points. Success is attractive.", ChaseText.SweatSubtitle);
        }

        [Test]
        public void TheResultsLine()
        {
            Assert.IsNull(ChaseText.News(0, 0));
            Assert.AreEqual("Escaped the Sasquatch!", ChaseText.News(1, 0));
            Assert.AreEqual("Escaped the Sasquatch 2 times!", ChaseText.News(2, 0));
            Assert.AreEqual("Outlasted the Sasquatch!", ChaseText.News(0, 1));
            Assert.AreEqual("Outlasted 3 Sasquatches!", ChaseText.News(0, 3));
            Assert.AreEqual("Shook off 3 Sasquatches!", ChaseText.News(1, 2));

            for (int a = 0; a <= 9999; a += a < 20 ? 1 : 997)
            {
                for (int b = 0; b <= 9999; b += b < 20 ? 1 : 997)
                {
                    string line = ChaseText.News(a, b);
                    if (line != null) Assert.LessOrEqual(line.Length, LongestNews, line);
                }
            }
        }

        [Test]
        public void TheLandingWords()
        {
            Assert.AreEqual("+1,234  STOMPED!", LandingText.Points(1234, LandingGrade.Stomp));
            Assert.AreEqual("+1,234  SKETCHY", LandingText.Points(1234, LandingGrade.Sketchy));
            Assert.AreEqual("+1,234", LandingText.Points(1234, LandingGrade.Clean));
            Assert.AreEqual("BAIL", LandingText.Points(0, LandingGrade.Crash));
            Assert.IsNull(LandingText.Word(LandingGrade.Clean));
            Assert.AreEqual("STOMPED!", LandingText.Word(LandingGrade.Stomp));
            Assert.AreEqual("SKETCHY", LandingText.Word(LandingGrade.Sketchy));
            Assert.AreEqual("BAIL", LandingText.Word(LandingGrade.Crash));

            Assert.AreEqual("+3,094  STOMPED!  SMOOTH", LandingText.Points(3094, LandingGrade.Stomp, true));
            Assert.AreEqual("+2,375  SMOOTH", LandingText.Points(2375, LandingGrade.Clean, true));
            Assert.AreEqual("+2,625  STOMPED!", LandingText.Points(2625, LandingGrade.Stomp, false));
            Assert.AreEqual("BAIL", LandingText.Points(0, LandingGrade.Crash, true));

            Assert.AreEqual("+6,000  AGAIN", LandingText.Points(6000, LandingGrade.Clean, false, true));
            Assert.AreEqual("+6,000  STOMPED!  AGAIN", LandingText.Points(6000, LandingGrade.Stomp, false, true));
            Assert.AreEqual("+6,000  STOMPED!  AGAIN", LandingText.Points(6000, LandingGrade.Stomp, true, true), "two words at most");
            Assert.AreEqual("+6,000  SKETCHY  AGAIN", LandingText.Points(6000, LandingGrade.Sketchy, false, true));
            Assert.AreEqual("+3,094  STOMPED!  SMOOTH", LandingText.Points(3094, LandingGrade.Stomp, true, false));
            Assert.AreEqual("BAIL", LandingText.Points(0, LandingGrade.Crash, false, true));
        }

        [Test]
        public void ABail_SaysWhy_InAWordOrTwo()
        {
            Assert.IsNull(LandingText.Reason(BailReason.None));
            var seen = new HashSet<string>();
            foreach (BailReason reason in System.Enum.GetValues(typeof(BailReason)))
            {
                if (reason == BailReason.None) continue;
                string why = LandingText.Reason(reason);
                Assert.IsTrue(seen.Add(why), why);
                Assert.LessOrEqual(why.Length, 14, why);
                Assert.AreEqual(why.ToUpperInvariant(), why);
            }
            Assert.Greater(LandingText.BailSeconds, LandingText.CalloutSeconds);
        }

        [Test]
        public void NoBannedWords()
        {
            var lines = new List<string>
            {
                ChaseText.SpawnTitle, ChaseText.FirstSubtitle, ChaseText.NextSubtitle, ChaseText.EscapedTitle,
                ChaseText.GaveUpTitle, ChaseText.WipeoutSubtitle, ChaseText.EscapedSubtitle(3000), ChaseText.GaveUpSubtitle(2000),
                ChaseText.SweatTitle, ChaseText.SweatSubtitle,
                DisplayText.PageHint, DisplayText.DefaultLimitHint, DisplayText.BrowserHint, DisplayText.FastHint, DisplayText.CounterHint, DisplayText.EdgesOnHint, DisplayText.EdgesOffHint,
                ChaseText.News(1, 0), ChaseText.News(0, 2), ChaseText.News(2, 2),
                LandingText.Stomped, LandingText.Sketchy, LandingText.Bail, LandingText.Smooth, LandingText.Again, LandingText.RailToRail, LandingText.PerfectPop, LandingText.CarHop,
                LandingText.Reason(BailReason.UpsideDown), LandingText.Reason(BailReason.UnderTurned), LandingText.Reason(BailReason.OverTurned),
                LandingText.Reason(BailReason.SpinShort), LandingText.Reason(BailReason.OverSpun), LandingText.Reason(BailReason.Sideways),
                LandingText.PlowHop, LandingText.CloseCall, LandingText.ChairHop, LandingText.CabinHop,
                HudLayout.ChaseLost, HudLayout.TakeoffCue,
                SlalomMeter.FinishTitle(true), SlalomMeter.FinishTitle(false), SlalomMeter.FinishSubtitle(1950, 10, 10, 21.4f),
                SlalomMeter.News(1, 1), SlalomMeter.News(3, 2), SlalomMeter.Gate(4, 10), SlalomMeter.Missed(4, 10)
            };
            foreach (string line in lines)
            {
                Assert.IsNotNull(line);
                foreach (string word in Banned)
                {
                    StringAssert.DoesNotContain(word.ToLowerInvariant(), line.ToLowerInvariant(), line);
                }
            }
        }
    }
}
