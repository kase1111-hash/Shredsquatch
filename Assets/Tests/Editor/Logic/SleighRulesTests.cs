using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Lake;
using Shredsquatch.Npc;
using Shredsquatch.Sleighs;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Meeting a sleigh: hit by how the two closed at the face that was met, however fast, flown over with air enough,
    /// passed only close by, from behind and without a touch; and the words for it.
    /// </summary>
    [TestFixture]
    public class SleighRulesTests
    {
        private const float W = SleighRules.SleighHalfWidth, L = SleighRules.SleighHalfLength, H = SleighRules.SleighHeight;

        private static SleighTouch Meet(float x0, float y0, float z0, float x1, float y1, float z1, float dt) => SleighRules.Meet(x0, y0, z0, x1, y1, z1, W, L, H, dt);

        [Test]
        public void ARiderNeverSlipsThroughIt_HoweverFast()
        {
            foreach (float speed in new[] { 5f, 20f, 60f })
            {
                foreach (float dt in new[] { 1f / 60f, 1f / 12f })
                {
                    bool met = false;
                    for (float z = -12f; z < 12f; z += speed * dt)
                    {
                        SleighTouch touch = Meet(0.4f, 0f, z, 0.4f, 0f, z + speed * dt, dt);
                        if (touch.Meeting == SleighMeeting.None) continue;
                        met = true;
                        Assert.AreEqual(SleighMeeting.Hit, touch.Meeting);
                        Assert.AreEqual(speed, touch.Closing, 0.01f * speed);
                        Assert.AreEqual(-1f, touch.NormalZ, "from behind");
                        break;
                    }
                    Assert.IsTrue(met, $"{speed} m/s at {dt}");
                }
            }
        }

        [Test]
        public void ScrapingAlongItsSide_ClosesSlowly_AndPastItIsNoTouch()
        {
            // Down the hill fast and across a little: the side is met at the little
            SleighTouch touch = Meet(1.5f, 0f, 0f, 1.25f, 0f, 1.5f, 0.1f);
            Assert.AreEqual(SleighMeeting.Hit, touch.Meeting);
            Assert.AreEqual(1f, touch.NormalX);
            Assert.AreEqual(2.5f, touch.Closing, 0.01f);
            Assert.AreEqual(SkateHit.Bump, SkaterRules.Judge(touch.Closing * 3.6f, SkaterRules.WipeoutExtreme, false, false));

            Assert.AreEqual(SleighMeeting.None, Meet(1.5f, 0f, -5f, 1.5f, 0f, 5f, 0.1f).Meeting);
            Assert.AreEqual(SleighMeeting.None, Meet(0f, 0f, -9f, 0f, 0f, -4f, 0.1f).Meeting);
            // Within it already and standing still: still a touch, and nothing closes
            touch = Meet(0.2f, 0f, 0f, 0.2f, 0f, 0f, 0.1f);
            Assert.AreEqual(SleighMeeting.Hit, touch.Meeting);
            Assert.AreEqual(0f, touch.Closing);
        }

        [Test]
        public void WithAirEnough_ItIsFlownOver()
        {
            Assert.AreEqual(SleighMeeting.Over, Meet(0f, H + 0.4f, -3f, 0f, H + 0.2f, 0f, 0.1f).Meeting);
            Assert.AreEqual(SleighMeeting.Hit, Meet(0f, H - 0.3f, -3f, 0f, H - 0.4f, 0f, 0.1f).Meeting);
            Assert.AreEqual(SleighMeeting.Hit, Meet(0f, H + 0.3f, -2f, 0f, 0.2f, 2f, 0.1f).Meeting, "came down on it");
        }

        [Test]
        public void AClosePass_IsFromBehindToBeforeTheNoses_WithoutATouch_AndCountsOnce()
        {
            float front = SleighRig.Front(2);
            Assert.AreEqual(1, Passes(2.6f, -8f, front, false));
            Assert.AreEqual(1, Passes(-2.6f, -8f, front, false));
            Assert.AreEqual(0, Passes(6f, -8f, front, false), "from over there");
            Assert.AreEqual(0, Passes(2.6f, -8f, front, true), "touched it");
            Assert.AreEqual(0, Passes(2.6f, 0f, front, false), "came in from the side");
        }

        [Test]
        public void ADogsled_IsNarrower_SoAClosePassIsNearer()
        {
            SleighShape sled = SleighShape.Of(SleighKind.Dogs), sleigh = SleighShape.Of(SleighKind.Ride);
            Assert.AreEqual(SleighRules.SleighHalfWidth, sleigh.HalfWidth);
            Assert.AreEqual(SleighRig.Front(2), sleigh.Front(2), 1e-4f);
            Assert.Less(sled.HalfWidth, sleigh.HalfWidth);
            Assert.AreEqual(DogTeamRig.RowAt(2) + DogTeamRig.Nose, sled.Front(3), 1e-4f);
            foreach (float x in new[] { -2.4f, 2.4f }) Assert.AreEqual(1, PassesDogs(x, sled));
            Assert.AreEqual(0, PassesDogs(3f, sled), "a sleigh's close is not a dogsled's");
            Assert.AreEqual(1, Passes(3f, -8f, sleigh.Front(2), false));
        }

        private static int PassesDogs(float x, in SleighShape sled)
        {
            var passage = new SleighPassage();
            passage.Reset();
            int count = 0;
            for (float z = -8f; z < sled.Front(3) + 5f; z += 0.4f) if (passage.Step(x, z, sled.Front(3), sled.HalfWidth, sled.HalfLength)) count++;
            return count;
        }

        private static int Passes(float x, float fromZ, float front, bool touches)
        {
            var passage = new SleighPassage();
            passage.Reset();
            int count = 0;
            for (float z = fromZ; z < front + 10f; z += 0.4f)
            {
                if (touches && z > 0f && z < 0.5f) passage.Spoil();
                if (passage.Step(x, z, front)) count++;
            }
            return count;
        }

        [Test]
        public void Everybody_HasWordsForEveryMoment_ShortOnes_AndNoneTwice()
        {
            foreach (SleighCast cast in Enum.GetValues(typeof(SleighCast)))
            {
                var seen = new HashSet<string>();
                foreach (PersonMoment moment in Enum.GetValues(typeof(PersonMoment)))
                {
                    int count = SleighLines.Count(cast, moment);
                    // Nobody falls out of a sleigh, so nobody gets up
                    if (moment != PersonMoment.Up) Assert.GreaterOrEqual(count, 4, $"{cast} {moment}");
                    for (int i = 0; i < count; i++)
                    {
                        string line = SleighLines.Get(cast, moment, i);
                        Assert.That(line.Length, Is.InRange(4, NpcLines.MaxLength), line);
                        Assert.IsTrue(seen.Add(line), line);
                    }
                }
            }
            var words = new HashSet<string>();
            foreach (SleighKind kind in Enum.GetValues(typeof(SleighKind)))
            {
                Assert.Less(SleighText.Passed(kind).Length, 24);
                Assert.Less(SleighText.Over(kind).Length, 24);
                Assert.Less(SleighText.Bumped(kind).Length, 24);
                Assert.IsTrue(words.Add(SleighText.Passed(kind)) && words.Add(SleighText.Over(kind)), kind + ": the words of another");
            }
        }
    }
}
