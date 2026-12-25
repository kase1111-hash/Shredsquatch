using NUnit.Framework;
using Shredsquatch.Audio;
using Shredsquatch.Audio.Synth;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What music a run rides to (MusicChoice): the day's track for the time of day the run has
    /// reached, the chase over all of them, and a slow fade only between the day's tracks.
    /// </summary>
    [TestFixture]
    public class MusicChoiceTests
    {
        [Test]
        public void EachTimeOfDay_HasItsTrack()
        {
            Assert.AreEqual(MusicTrack.Morning, MusicChoice.ForPhase(TimeOfDay.Dawn));
            Assert.AreEqual(MusicTrack.Ride, MusicChoice.ForPhase(TimeOfDay.Midday));
            Assert.AreEqual(MusicTrack.Evening, MusicChoice.ForPhase(TimeOfDay.Dusk));
            Assert.AreEqual(MusicTrack.Night, MusicChoice.ForPhase(TimeOfDay.Night));
        }

        [Test]
        public void TheChase_OverridesTheTimeOfDay()
        {
            foreach (TimeOfDay phase in new[] { TimeOfDay.Dawn, TimeOfDay.Midday, TimeOfDay.Dusk, TimeOfDay.Night })
            {
                Assert.AreEqual(MusicTrack.Chase, MusicChoice.ForRide(phase, true), phase.ToString());
                Assert.AreEqual(MusicChoice.ForPhase(phase), MusicChoice.ForRide(phase, false), phase.ToString());
            }
        }

        [Test]
        public void TheMusic_FollowsTheFurthestPoint_NotATeleportBack()
        {
            var day = new DayProgress();
            Assert.AreEqual(MusicTrack.Morning, MusicChoice.ForRide(day.Phase, false), "every run starts at dawn");

            day.Reach(3.05f);
            Assert.AreEqual(MusicTrack.Ride, MusicChoice.ForRide(day.Phase, false));

            // Put back 100 m up the slope (a recovery), into the dawn's last stretch
            day.Reach(2.95f);
            Assert.AreEqual(MusicTrack.Ride, MusicChoice.ForRide(day.Phase, false), "a teleport back does not switch it");

            day.Reach(6.1f);
            Assert.AreEqual(MusicTrack.Evening, MusicChoice.ForRide(day.Phase, false));
            day.Reach(10.1f);
            Assert.AreEqual(MusicTrack.Night, MusicChoice.ForRide(day.Phase, false));
            Assert.AreEqual(MusicTrack.Chase, MusicChoice.ForRide(day.Phase, true));
            day.Reach(DayCycle.DayKm + 0.1f);
            Assert.AreEqual(MusicTrack.Morning, MusicChoice.ForRide(day.Phase, false), "the next dawn");
        }

        [Test]
        public void OnlyTheDaysTracks_FadeSlowly()
        {
            MusicTrack[] day = { MusicTrack.Morning, MusicTrack.Ride, MusicTrack.Evening, MusicTrack.Night };
            foreach (MusicTrack from in day)
            {
                Assert.IsTrue(MusicChoice.IsDayTrack(from));
                foreach (MusicTrack to in day)
                {
                    float expected = from == to ? MusicChoice.FadeSeconds : MusicChoice.DayFadeSeconds;
                    Assert.AreEqual(expected, MusicChoice.FadeFor(from, to), $"{from} to {to}");
                }

                // Into and out of the chase, from the menu, and from silence (a new run): the usual pace
                Assert.AreEqual(MusicChoice.FadeSeconds, MusicChoice.FadeFor(from, MusicTrack.Chase));
                Assert.AreEqual(MusicChoice.FadeSeconds, MusicChoice.FadeFor(MusicTrack.Chase, from));
                Assert.AreEqual(MusicChoice.FadeSeconds, MusicChoice.FadeFor(MusicTrack.Menu, from));
                Assert.AreEqual(MusicChoice.FadeSeconds, MusicChoice.FadeFor(from, MusicTrack.Menu));
                Assert.AreEqual(MusicChoice.FadeSeconds, MusicChoice.FadeFor(null, from));
            }

            Assert.IsFalse(MusicChoice.IsDayTrack(MusicTrack.Menu));
            Assert.IsFalse(MusicChoice.IsDayTrack(MusicTrack.Chase));
            Assert.AreEqual(4f, MusicChoice.DayFadeSeconds, 0f);
            Assert.AreEqual(1.5f, MusicChoice.FadeSeconds, 0f);
        }

        [Test]
        public void TheLightShow_HasItsCarol_UnlessTheChaseIsOn()
        {
            foreach (TimeOfDay phase in new[] { TimeOfDay.Dawn, TimeOfDay.Midday, TimeOfDay.Dusk, TimeOfDay.Night })
            {
                Assert.AreEqual(MusicTrack.Carol, MusicChoice.ForRide(phase, false, true), phase.ToString());
                Assert.AreEqual(MusicTrack.Chase, MusicChoice.ForRide(phase, true, true), phase.ToString());
                foreach (bool chase in new[] { false, true }) Assert.AreEqual(MusicChoice.ForRide(phase, chase), MusicChoice.ForRide(phase, chase, false), phase.ToString());

                // Into the lights and out of them as slowly as the light changes
                MusicTrack day = MusicChoice.ForPhase(phase);
                Assert.AreEqual(MusicChoice.DayFadeSeconds, MusicChoice.FadeFor(day, MusicTrack.Carol));
                Assert.AreEqual(MusicChoice.DayFadeSeconds, MusicChoice.FadeFor(MusicTrack.Carol, day));
            }
            Assert.AreEqual(MusicChoice.FadeSeconds, MusicChoice.FadeFor(MusicTrack.Chase, MusicTrack.Carol));
            Assert.AreEqual(MusicChoice.FadeSeconds, MusicChoice.FadeFor(MusicTrack.Carol, MusicTrack.Chase));
            Assert.AreEqual(MusicChoice.FadeSeconds, MusicChoice.FadeFor(MusicTrack.Carol, MusicTrack.Menu));
            Assert.IsFalse(MusicChoice.IsDayTrack(MusicTrack.Carol));
        }

        [Test]
        public void TheCarol_IsMadeOnTheWay_AndHeardInTheShowOnly()
        {
            foreach (MusicTrack track in System.Enum.GetValues(typeof(MusicTrack)))
            {
                Assert.AreEqual(track == MusicTrack.Carol, MusicChoice.IsMadeOnTheWay(track), track.ToString());
            }

            // Down the first two laps: never heard outside the show, always begun half a minute or more before it
            int shows = 0;
            bool inside = false;
            for (double z = 0; z < CourseMap.CycleStart(2); z += 8)
            {
                bool hears = LightShowSounds.Hears(z);
                Assert.AreEqual(CourseMap.SectionAt(z) == CourseSection.LightShow, hears, z + " m");
                if (hears && !inside)
                {
                    shows++;
                    Assert.IsTrue(LightShowSounds.IsNear(z - LightShowSounds.ReadyAhead + 16), z + " m");
                    Assert.IsFalse(LightShowSounds.IsNear(z - LightShowSounds.ReadyAhead - 16), z + " m");
                }
                inside = hears;
            }
            Assert.AreEqual(2, shows);
            Assert.IsFalse(LightShowSounds.IsNear(0), "not at the start");
        }

        [Test]
        public void TheMenuTheme_SitsUnderTheRest()
        {
            Assert.AreEqual(0.85f, MusicChoice.Gain(MusicTrack.Menu), 0f);
            foreach (MusicTrack track in new[] { MusicTrack.Ride, MusicTrack.Chase, MusicTrack.Morning, MusicTrack.Evening, MusicTrack.Night, MusicTrack.Carol })
            {
                Assert.AreEqual(1f, MusicChoice.Gain(track), 0f, track.ToString());
            }
        }

        [Test]
        public void TheTracks_AreAppendedInOrder()
        {
            // AudioManager keeps one source per value, by number
            Assert.AreEqual(0, (int)MusicTrack.Menu);
            Assert.AreEqual(1, (int)MusicTrack.Ride);
            Assert.AreEqual(2, (int)MusicTrack.Chase);
            Assert.AreEqual(3, (int)MusicTrack.Morning);
            Assert.AreEqual(4, (int)MusicTrack.Evening);
            Assert.AreEqual(5, (int)MusicTrack.Night);
            Assert.AreEqual(6, (int)MusicTrack.Carol);
            Assert.AreEqual(7, System.Enum.GetValues(typeof(MusicTrack)).Length);
        }
    }
}
