using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ski patrol: one about every two kilometres from the first on, on skis and the snowmobile in turn, only
    /// where riders ride; posts above the glacier, the couloir and the cliffs; and once a chase, never on Hard,
    /// one of them turns the Sasquatch's head.
    /// </summary>
    [TestFixture]
    public class PatrolRulesTests
    {
        [Test]
        public void APatroller_IsDueAboutEveryTwoKilometres_FromTheFirstToTheEnd()
        {
            foreach (int seed in new[] { 1, 42, 777, 90210 })
            {
                double due = PatrolRules.NextDue(seed, 0, 0);
                Assert.That(due, Is.InRange(PatrolRules.StartZ, PatrolRules.StartZ + 200));
                int count = 1;
                for (int i = 1; due < 40000; i++)
                {
                    double next = PatrolRules.NextDue(seed, i, due);
                    Assert.That(next - due, Is.InRange(PatrolRules.GapMin, PatrolRules.GapMax));
                    Assert.AreEqual(next, PatrolRules.NextDue(seed, i, due), "the same seed, the same patrol");
                    due = next;
                    count++;
                }
                Assert.That(count, Is.InRange(17, 26));

                // Skis and the snowmobile in turn
                for (int i = 0; i < 10; i++)
                {
                    NpcArchetype kind = PatrolRules.Kind(seed, i);
                    Assert.IsTrue(NpcArchetypes.Get(kind).IsPatrol);
                    Assert.AreNotEqual(kind, PatrolRules.Kind(seed, i + 1));
                }
            }
        }

        [Test]
        public void Patrollers_RideOnlyWhereRidersRide_WithRoomBeforeTheyPullUp()
        {
            Assert.IsFalse(PatrolRules.TryPlace(PatrolRules.StartZ - 1, out _, out _));
            Assert.IsTrue(PatrolRules.TryPlace(PatrolRules.StartZ + 10, out _, out _));
            int placed = 0;
            for (double z = PatrolRules.StartZ; z < CourseMap.HighCountryZ + 3 * CourseMap.CycleLength; z += 25)
            {
                if (!PatrolRules.TryPlace(z, out float stopZ, out float topSpeed)) continue;
                placed++;
                Assert.GreaterOrEqual(stopZ - z, PatrolRules.Room - 0.5, "at " + z);
                Assert.LessOrEqual(topSpeed, NpcSteering.MaxSpeed);
                if (z < CourseMap.HighCountryZ) continue;
                Assert.IsTrue(NpcZones.TryGetZone(z, out NpcZone zone), "at " + z);
                Assert.LessOrEqual(stopZ, zone.End, "at " + z);
            }
            Assert.Greater(placed, 300);

            // Every section riders ride in has room for one
            foreach (CourseSection section in new[] { CourseSection.Moguls, CourseSection.TreeLine, CourseSection.Couloir, CourseSection.Boulders, CourseSection.TrickPark })
            {
                Assert.IsTrue(PatrolRules.TryPlace(CourseMap.SectionStart(section, 0) + 100, out _, out _), section.ToString());
            }
        }

        [Test]
        public void ThePosts_StandAboveTheGlacier_TheCouloirAndTheCliffs_InEveryCycle()
        {
            Assert.AreEqual(3, PatrolRules.PostCount);
            Assert.AreEqual(CourseSection.Glacier, PatrolRules.PostSection(0));
            Assert.AreEqual(CourseSection.Couloir, PatrolRules.PostSection(1));
            Assert.AreEqual(CourseSection.Cliffs, PatrolRules.PostSection(2));

            for (int cycle = 0; cycle < 3; cycle++)
            {
                for (int i = 0; i < PatrolRules.PostCount; i++)
                {
                    double at = CourseMap.SectionStart(PatrolRules.PostSection(i), cycle) - PatrolRules.PostAbove;
                    Assert.IsFalse(PatrolRules.TryGetPost(at - PatrolRules.PostFar - 5, out _, out _), "too far off yet");
                    Assert.IsTrue(PatrolRules.TryGetPost(at - PatrolRules.PostFar + 5, out int post, out double z));
                    Assert.AreEqual(i, post);
                    Assert.AreEqual(at, z, 1e-6);
                    Assert.IsTrue(PatrolRules.TryGetPost(at - PatrolRules.PostNear - 5, out post, out z));
                    Assert.AreEqual(at, z, 1e-6);
                    Assert.IsFalse(PatrolRules.TryGetPost(at - PatrolRules.PostNear + 5, out _, out _), "nobody appears out of thin air");
                }
            }
            Assert.IsFalse(PatrolRules.TryGetPost(3000, out _, out _));
            Assert.IsFalse(PatrolRules.TryGetPost(double.NaN, out _, out _));

            // They are manned before the riders ahead are dropped, and call only once they wave
            Assert.Less(PatrolRules.PostFar, NpcSpawnRules.DespawnDistance);
            Assert.Less(PatrolRules.PostCall, PatrolRules.PostWave);
            Assert.That(PatrolRules.PostUnseen, Is.InRange(PatrolRules.PostNear, PatrolRules.PostFar));
        }

        [Test]
        public void APosted_Patroller_FacesTheLineItStandsBeside_AndUpTheHill()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float heading = PatrolRules.PostHeading(side);
                Assert.Less(Math.Sin(heading) * side, -0.5, "toward the player's line");
                Assert.Less(Math.Cos(heading), -0.2, "and up the hill, at whoever comes");
            }
        }

        [Test]
        public void TheSasquatchsHead_IsTurnedOnceAChase_NearAPatroller_AndNeverFromHardOn()
        {
            Assert.IsTrue(PatrolRules.Distracts(Difficulty.Normal, 0, -1, 10f));
            Assert.IsTrue(PatrolRules.Distracts(Difficulty.Easy, 0, -1, PatrolRules.DistractRange));
            Assert.IsFalse(PatrolRules.Distracts(Difficulty.Normal, 0, -1, PatrolRules.DistractRange + 1f), "too far off");
            Assert.IsFalse(PatrolRules.Distracts(Difficulty.Normal, 2, 2, 10f), "once a chase");
            Assert.IsTrue(PatrolRules.Distracts(Difficulty.Normal, 3, 2, 10f), "and again in the next");
            for (int chase = 0; chase < 5; chase++)
            {
                Assert.IsFalse(PatrolRules.Distracts(Difficulty.Hard, chase, -1, 0f), "never on Hard");
                Assert.IsFalse(PatrolRules.Distracts(Difficulty.Extreme, chase, -1, 0f), "nor on Extreme");
            }
            Assert.That(PatrolRules.DistractSeconds, Is.InRange(0.5f, 2f), "a moment, not an escape");
        }
    }
}
