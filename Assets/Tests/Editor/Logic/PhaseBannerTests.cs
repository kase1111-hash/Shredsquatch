using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The time-of-day banners (PhaseBanners): what each says, and that one waits for the slot
    /// rather than covering another announcement, without turning into late news.
    /// </summary>
    [TestFixture]
    public class PhaseBannerTests
    {
        [Test]
        public void EachPhase_HasItsBanner()
        {
            Assert.AreEqual("MIDDAY", PhaseBanners.For(TimeOfDay.Midday, 1, true).Title);
            Assert.AreEqual("The fog lifts. Make it count.", PhaseBanners.For(TimeOfDay.Midday, 1, true).Subtitle);
            Assert.AreEqual("DUSK", PhaseBanners.For(TimeOfDay.Dusk, 2, true).Title);
            Assert.AreEqual("NIGHT", PhaseBanners.For(TimeOfDay.Night, 1, true).Title);
            Assert.AreEqual("Headlamp on.", PhaseBanners.For(TimeOfDay.Night, 1, true).Subtitle);
            Assert.AreEqual("No headlamp yet. Finish this run and it's yours.", PhaseBanners.For(TimeOfDay.Night, 1, false).Subtitle);

            PhaseBanner dawn = PhaseBanners.For(TimeOfDay.Dawn, 2, true);
            Assert.AreEqual("DAWN", dawn.Title);
            Assert.AreEqual("Day 2. You rode out the night.", dawn.Subtitle);
            Assert.AreEqual(3f, dawn.Seconds);
            Assert.AreEqual(2.5f, PhaseBanners.For(TimeOfDay.Midday, 1, true).Seconds);
            Assert.AreEqual(3f, PhaseBanners.For(TimeOfDay.Night, 1, true).Seconds);
        }

        [Test]
        public void ABanner_ShowsAtOnce_WhenTheSlotIsFree()
        {
            var banners = new PhaseBanners();
            Assert.IsFalse(banners.TryTake(false, 0f, out _), "nothing waiting");

            banners.Queue(PhaseBanners.For(TimeOfDay.Midday, 1, true), 10f);
            Assert.IsTrue(banners.HasWaiting);
            Assert.IsTrue(banners.TryTake(false, 10f, out PhaseBanner shown));
            Assert.AreEqual("MIDDAY", shown.Title);
            Assert.IsFalse(banners.HasWaiting);
            Assert.IsFalse(banners.TryTake(false, 10.1f, out _), "once");
        }

        [Test]
        public void ABanner_WaitsForTheSlot_ButNotForEver()
        {
            var banners = new PhaseBanners();

            // A section's sign is up: the dusk waits for it, then shows
            banners.Queue(PhaseBanners.For(TimeOfDay.Dusk, 2, true), 100f);
            Assert.IsFalse(banners.TryTake(true, 100f, out _));
            Assert.IsFalse(banners.TryTake(true, 102.5f, out _));
            Assert.IsTrue(banners.TryTake(false, 103f, out PhaseBanner shown));
            Assert.AreEqual("DUSK", shown.Title);

            // Kept out too long, it is late news and goes
            banners.Queue(PhaseBanners.For(TimeOfDay.Night, 2, true), 200f);
            Assert.IsFalse(banners.TryTake(true, 200f + PhaseBanners.MaxWaitSeconds - 0.1f, out _));
            Assert.IsFalse(banners.TryTake(false, 200f + PhaseBanners.MaxWaitSeconds + 0.1f, out _));
            Assert.IsFalse(banners.HasWaiting);
        }

        [Test]
        public void ANewerPhase_TakesTheOlderOnesPlace_AndClearForgetsIt()
        {
            var banners = new PhaseBanners();
            banners.Queue(PhaseBanners.For(TimeOfDay.Dusk, 1, true), 0f);
            banners.Queue(PhaseBanners.For(TimeOfDay.Night, 1, true), 1f);
            Assert.IsTrue(banners.TryTake(false, 1f, out PhaseBanner shown));
            Assert.AreEqual("NIGHT", shown.Title);
            Assert.IsFalse(banners.TryTake(false, 1f, out _));

            banners.Queue(PhaseBanners.For(TimeOfDay.Midday, 1, true), 5f);
            banners.Clear();
            Assert.IsFalse(banners.TryTake(false, 5f, out _));
        }

        [Test]
        public void ARun_AnnouncesEachNewPhaseOnce_AndNotTheStart()
        {
            // As EnvironmentController drives it: DayProgress says when a phase begins
            var day = new DayProgress();
            var banners = new PhaseBanners();
            var shown = new System.Collections.Generic.List<string>();
            float now = 0f;

            // Down the mountain, put back over 3 km and over the end of the day on the way
            const float day2 = DayCycle.DayKm;
            float[] distances = { 0f, 1f, 2.99f, 3.05f, 2.98f, 3.02f, 5f, 6.2f, 9f, 10.1f, 11f, day2 + 0.01f, day2 - 0.05f, day2 + 0.2f, day2 + 3.1f };
            foreach (float km in distances)
            {
                now += 1f;
                if (day.Reach(km)) banners.Queue(PhaseBanners.For(day.Phase, day.Day, true), now);
                if (banners.TryTake(false, now, out PhaseBanner banner)) shown.Add(banner.Title + " " + day.Day);
            }

            CollectionAssert.AreEqual(new[] { "MIDDAY 1", "DUSK 1", "NIGHT 1", "DAWN 2", "MIDDAY 2" }, shown);
        }
    }
}
