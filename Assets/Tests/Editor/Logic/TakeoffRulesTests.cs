using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The kicker takeoff's timing: a release in the last 0.35 s before the lip pops at the lip, in
    /// the last 0.12 s it is a PERFECT POP, earlier on the deck it pops at once with half, and the
    /// lime band's length on each deck.
    /// </summary>
    [TestFixture]
    public class TakeoffRulesTests
    {
        [Test]
        public void Judge_GradesTheReleaseByTimeToTheLip()
        {
            Assert.AreEqual(TakeoffGrade.Perfect, TakeoffRules.Judge(0.5f, 10f, 4f, true), "0.05 s out");
            Assert.AreEqual(TakeoffGrade.Zone, TakeoffRules.Judge(1.5f, 10f, 3f, true), "0.15 s out");
            Assert.AreEqual(TakeoffGrade.Zone, TakeoffRules.Judge(3f, 10f, 1.5f, true), "0.30 s out");
            Assert.AreEqual(TakeoffGrade.Early, TakeoffRules.Judge(5f, 10f, 0.5f, true), "0.5 s out, on the deck");
            Assert.AreEqual(TakeoffGrade.None, TakeoffRules.Judge(5f, 10f, -2f, true), "on the run-up");
            Assert.AreEqual(TakeoffGrade.Zone, TakeoffRules.Judge(-0.2f, 10f, 6f, true), "just past the lip");
            Assert.AreEqual(TakeoffGrade.Perfect, TakeoffRules.Judge(2f, 30f, 4f, true), "0.067 s out at 108 km/h");
            Assert.AreEqual(TakeoffGrade.None, TakeoffRules.Judge(0.5f, 10f, 4f, false), "gates fail");
            Assert.AreEqual(TakeoffGrade.None, TakeoffRules.Judge(-0.2f, 10f, 6f, false), "gates fail past the lip");
        }

        [Test]
        public void TheWindows_AreInclusive()
        {
            Assert.AreEqual(TakeoffGrade.Zone, TakeoffRules.Judge(3.5f, 10f, 1f, true), "0.35 s exactly");
            Assert.AreEqual(TakeoffGrade.Early, TakeoffRules.Judge(3.51f, 10f, 1f, true), "just over 0.35 s");
            Assert.AreEqual(TakeoffGrade.Perfect, TakeoffRules.Judge(3f, 25f, 1f, true), "0.12 s exactly");
            Assert.AreEqual(TakeoffGrade.Zone, TakeoffRules.Judge(3.01f, 25f, 1f, true), "just over 0.12 s");
        }

        [Test]
        public void ARelease_JustBeforeTheDeck_StillCountsAsOnIt()
        {
            Assert.AreEqual(TakeoffGrade.Early, TakeoffRules.Judge(8f, 10f, -0.25f, true));
            Assert.AreEqual(TakeoffGrade.None, TakeoffRules.Judge(8f, 10f, -0.26f, true));
        }

        [Test]
        public void TimeToLip_NeverDividesBySlowerThanAMetreASecond()
        {
            Assert.AreEqual(2f, TakeoffRules.TimeToLip(2f, 0.2f), 1e-6f);
            Assert.AreEqual(2f, TakeoffRules.TimeToLip(2f, -5f), 1e-6f, "moving away");
            Assert.AreEqual(0.1f, TakeoffRules.TimeToLip(2f, 20f), 1e-6f);
        }

        [Test]
        public void Gates_NeedSpeedAndHeading()
        {
            Assert.IsTrue(TakeoffRules.Gates(6f, 6f, 30f, 30f));
            Assert.IsTrue(TakeoffRules.Gates(10f, 6f, -30f, 30f));
            Assert.IsFalse(TakeoffRules.Gates(5.9f, 6f, 0f, 30f));
            Assert.IsFalse(TakeoffRules.Gates(10f, 6f, 31f, 30f));
        }

        [Test]
        public void EachGrade_PaysItsShare()
        {
            Assert.AreEqual(0.5f, TakeoffRules.BonusShare(TakeoffGrade.Early));
            Assert.AreEqual(1f, TakeoffRules.BonusShare(TakeoffGrade.Zone));
            Assert.AreEqual(1f, TakeoffRules.BonusShare(TakeoffGrade.Perfect));
            Assert.AreEqual(1f, TakeoffRules.BonusShare(TakeoffGrade.None));

            Assert.AreEqual(1.1f, TakeoffRules.HeightScale(TakeoffGrade.Perfect), 1e-6f);
            Assert.AreEqual(1f, TakeoffRules.HeightScale(TakeoffGrade.Zone));
            Assert.AreEqual(1f, TakeoffRules.HeightScale(TakeoffGrade.Early));
            Assert.AreEqual(1f, TakeoffRules.HeightScale(TakeoffGrade.None));

            Assert.IsTrue(TakeoffRules.PopsAtLip(TakeoffGrade.Zone));
            Assert.IsTrue(TakeoffRules.PopsAtLip(TakeoffGrade.Perfect));
            Assert.IsFalse(TakeoffRules.PopsAtLip(TakeoffGrade.Early));
            Assert.IsFalse(TakeoffRules.PopsAtLip(TakeoffGrade.None));
            Assert.AreEqual(250, TakeoffRules.PerfectPopPoints);
        }

        [Test]
        public void ZoneShare_RunsFromTheZonesEntryToTheLip()
        {
            Assert.AreEqual(-1f, TakeoffRules.ZoneShare(float.PositiveInfinity));
            Assert.AreEqual(-1f, TakeoffRules.ZoneShare(0.36f));
            Assert.AreEqual(0f, TakeoffRules.ZoneShare(0.35f), 1e-6f);
            Assert.AreEqual(1f - 0.12f / 0.35f, TakeoffRules.ZoneShare(0.12f), 1e-6f, "the perfect window starts here");
            Assert.AreEqual(1f, TakeoffRules.ZoneShare(0f), 1e-6f);
            Assert.AreEqual(-1f, TakeoffRules.ZoneShare(float.NaN));
        }

        [Test]
        public void BandLength_IsAboutHalfTheDeck_HeldToTwoToThreeAndAHalfMetres()
        {
            Assert.AreEqual(2.025f, TakeoffRules.BandLength(4.5f), 1e-4f, "small kicker");
            Assert.AreEqual(2.925f, TakeoffRules.BandLength(6.5f), 1e-4f, "medium kicker");
            Assert.AreEqual(3.5f, TakeoffRules.BandLength(8.5f), 1e-4f, "large kicker");
            Assert.AreEqual(3.5f, TakeoffRules.BandLength(10f), 1e-4f, "cabin drift");
            Assert.AreEqual(1.7f, TakeoffRules.BandLength(2.0f), 1e-4f, "a short deck keeps room for the lip stripe");
            Assert.AreEqual(0f, TakeoffRules.BandLength(0.2f));
        }
    }
}
