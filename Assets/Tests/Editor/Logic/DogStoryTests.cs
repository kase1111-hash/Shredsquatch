using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Chris in the lodge: he and his rug are in every one of them, nobody else on the rug and nothing in the way to it; what he
    /// says, once to a visit, to the end; and that his words fit.
    /// </summary>
    [TestFixture]
    public class DogStoryTests
    {
        private static IEnumerable<(LodgePlan Plan, List<PersonSpot> People)> Lodges()
        {
            for (int seed = 1; seed <= 12; seed++)
                for (int cycle = 0; cycle < 3; cycle++)
                    for (int lane = -1; lane <= 1; lane++)
                    {
                        LodgePlan plan = LodgeLayout.PlanAt(seed * 7919, cycle, lane);
                        var people = new List<PersonSpot>();
                        LodgePeopleLayout.Spots(plan, people);
                        yield return (plan, people);
                    }
        }

        [Test]
        public void HeIsInEveryLodge_ByHimself_AndTheOnlyOneOfHisLook()
        {
            foreach ((LodgePlan plan, List<PersonSpot> people) in Lodges())
            {
                PersonSpot chris = people.Single(p => p.Story);
                Assert.AreEqual(PersonLooks.Chris, chris.Look);
                Assert.AreEqual(1, people.Count(p => p.Look == PersonLooks.Chris));
                Assert.AreEqual(plan.CentreX + DogStory.ChrisX * plan.Side, chris.X, 1e-6);
                Assert.AreEqual(plan.StartZ + DogStory.ChrisV, chris.Z, 1e-6);
                foreach (PersonSpot other in people)
                {
                    if (!other.Story) Assert.Greater((other.X - chris.X) * (other.X - chris.X) + (other.Z - chris.Z) * (other.Z - chris.Z), 36, "he keeps to himself");
                }
                Assert.Less(plan.Side > 0 ? chris.RoomRight : chris.RoomLeft, DogStory.RugX0 - DogStory.ChrisX, "he does not hop on to the rug, before a rider");
            }
        }

        [Test]
        public void NobodyIsEverPickedToLookLikeHim_AndTheHikerLeavesHimHisPlace()
        {
            foreach (PersonCast cast in new[] { PersonCast.Town, PersonCast.Lodge, PersonCast.Shopkeeper, PersonCast.Kid })
                for (int i = 0; i <= 100; i++) Assert.AreNotEqual(PersonLooks.Chris, PersonLooks.Pick(cast, i / 100.0));

            var settings = new TerrainFeatureSettings();
            int hikers = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                double z = CourseMap.SectionStart(CourseSection.Lodge, 0), x = CourseMap.LodgeLane(0);
                var people = new List<PersonSpot>();
                LodgePeopleLayout.Spots(LodgeLayout.PlanAt(seed, 0, 0), people);
                hikers += HikerLayout.Join(new HikerAsk(seed, settings, null, x - 60, z, x + 60, z + CourseMap.LodgeLength), people);
                Assert.AreEqual(1, people.Count(p => p.Story), "seed " + seed);
                Assert.IsFalse(people.Any(p => p.Story && p.Hiker));
            }
            Assert.Greater(hikers, 5, "he does come to the lodge");
        }

        [Test]
        public void TheRugIsFreeToStandOn_AndLiesBeforeHim()
        {
            foreach ((LodgePlan plan, List<PersonSpot> people) in Lodges())
            {
                LodgeCovering rug = plan.Coverings.Single(c => c.Kind == LodgeFloorKind.OldRug);
                Assert.LessOrEqual(rug.X1 - rug.X0, 3, "a small one");
                Assert.LessOrEqual(rug.V1 - rug.V0, 5);
                for (double v = rug.V0 - 6; v <= rug.V1; v += 0.5)
                    for (double x = rug.X0; x <= rug.X1; x += 0.5)
                        Assert.IsFalse(plan.FloorBlocked(x, v, 0.4), "nothing on it, nor on the way to it: " + x + ", " + v);

                PersonSpot chris = people.Single(p => p.Story);
                double middleX = plan.CentreX + 0.5 * (rug.X0 + rug.X1), middleZ = plan.StartZ + 0.5 * (rug.V0 + rug.V1);
                Assert.Less(System.Math.Abs(middleX - chris.X) + System.Math.Abs(middleZ - chris.Z), 4, "right before him");
                Assert.IsTrue(DogStory.OnRug(chris.X, chris.Z, middleX, middleZ));
                // What counts is what is seen
                foreach (double e in new[] { -0.05, 0.05 })
                {
                    Assert.AreEqual(e > 0, DogStory.OnRug(chris.X, chris.Z, plan.CentreX + rug.X0 + e, middleZ));
                    Assert.AreEqual(e < 0, DogStory.OnRug(chris.X, chris.Z, plan.CentreX + rug.X1 + e, middleZ));
                    Assert.AreEqual(e > 0, DogStory.OnRug(chris.X, chris.Z, middleX, plan.StartZ + rug.V0 + e));
                    Assert.AreEqual(e < 0, DogStory.OnRug(chris.X, chris.Z, middleX, plan.StartZ + rug.V1 + e));
                }
                Assert.IsFalse(DogStory.OnRug(chris.X, chris.Z, 2 * plan.CentreX - middleX, middleZ), "not on the hall's other side");
                foreach (PersonSpot other in people) Assert.IsFalse(DogStory.OnRug(chris.X, chris.Z, other.X, other.Z), "somebody stands on it");
            }
        }

        [Test]
        public void HeTellsItInTwoLines_OnceAVisit_AndToTheEnd()
        {
            var teller = new DogStoryTeller();
            Assert.IsNull(teller.Step(false, false, DogStorySteps.Unheard, 10f));
            Assert.IsNull(teller.Step(true, false, DogStorySteps.Unheard, 11f), "somebody races over it");
            Assert.AreEqual(DogStory.First, teller.Step(true, true, DogStorySteps.Unheard, 12f));
            Assert.IsNull(teller.Step(true, true, DogStorySteps.Told, 13f));
            // The rider rolls on; it is told to the end all the same
            Assert.IsNull(teller.Step(false, false, DogStorySteps.Told, 14f));
            Assert.AreEqual(DogStory.Second, teller.Step(false, false, DogStorySteps.Told, 12f + DogStory.Between));
            Assert.IsNull(teller.Step(false, false, DogStorySteps.Told, 16f));

            // Back too soon is the same visit; after that he tells it again
            Assert.IsNull(teller.Step(true, true, DogStorySteps.Told, 17f));
            Assert.AreEqual(DogStory.First, teller.Step(true, true, DogStorySteps.Told, 12f + DogStory.Again));
            Assert.AreEqual(DogStory.Second, teller.Step(true, true, DogStorySteps.Told, 23.1f));
            for (float t = 24f; t < 60f; t += 0.5f) Assert.IsNull(teller.Step(true, true, DogStorySteps.Told, t), "not over and over to one who stays");

            // The dog is found
            Assert.IsNull(teller.Step(false, false, DogStorySteps.Found, 61f));
            Assert.AreEqual(DogStory.Thanks, teller.Step(true, true, DogStorySteps.Found, 62f));
            for (float t = 63f; t < 80f; t += 0.5f) Assert.IsNull(teller.Step(true, true, DogStorySteps.Found, t), "one line, that time");
        }

        [Test]
        public void KnockedOverInTheMiddle_HeLeavesTheRestUnsaid_AndANewBodyStartsAfresh()
        {
            var teller = new DogStoryTeller();
            Assert.AreEqual(DogStory.First, teller.Step(true, true, DogStorySteps.Unheard, 5f));
            // He is not asked while he is down
            Assert.IsNull(teller.Step(false, false, DogStorySteps.Told, 5f + 3f * DogStory.Between));

            Assert.AreEqual(DogStory.First, teller.Step(true, true, DogStorySteps.Told, 30f));
            teller.Reset();
            Assert.IsNull(teller.Step(false, false, DogStorySteps.Told, 33f));
            Assert.AreEqual(DogStory.First, teller.Step(true, true, DogStorySteps.Told, 33.5f));
        }

        [Test]
        public void HisWordsFitABubble_AndTheHudsArePlain()
        {
            foreach (string line in new[] { DogStory.First, DogStory.Second, DogStory.Thanks })
            {
                Assert.LessOrEqual(line.Length, NpcLines.MaxLength, line);
                foreach (char c in line) Assert.IsTrue(c >= ' ' && c < 127, line);
            }
            Assert.Greater(DogStory.Between, DogStory.Seconds, "the first is down when the second comes");
            Assert.AreEqual("YOU FOUND CHRIS'S DOG!", DogStory.Found);
            Assert.AreEqual("DOGSLED RACING IS OPEN", DogStory.Opened);
        }
    }
}
