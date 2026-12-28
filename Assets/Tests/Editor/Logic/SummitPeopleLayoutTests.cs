using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The people at the start: enough to look busy, no more than there are bodies for, none in the way and none in a wall.</summary>
    [TestFixture]
    public class SummitPeopleLayoutTests
    {
        private static List<PersonSpot> All(bool light, int seed = 42, TerrainFeatureSettings s = null)
        {
            var spots = new List<PersonSpot>();
            SummitPeopleLayout.PeopleInRect(seed, s ?? new TerrainFeatureSettings(), -200, -200, 200, 400, light, spots);
            return spots;
        }

        [Test]
        public void ThereIsABodyForEverybody()
        {
            Assert.AreEqual(SummitPeopleLayout.Count, All(false).Count);
            Assert.AreEqual(SummitPeopleLayout.LightCount, All(true).Count);
            Assert.LessOrEqual(SummitPeopleLayout.Count, PersonRules.Pool);
            Assert.LessOrEqual(SummitPeopleLayout.LightCount, PersonRules.LightPool);
            CollectionAssert.IsSubsetOf(All(true).Select(p => p.Key), All(false).Select(p => p.Key));

            // About as many as one sees at a busy lift, those who never move with them
            Assert.That(SummitPeopleLayout.Count + SummitArt.Figures, Is.InRange(14, 25));
        }

        [Test]
        public void NobodyStandsInTheWay_OrInAWall()
        {
            var s = new TerrainFeatureSettings();
            foreach (PersonSpot spot in All(false))
            {
                bool walks = spot.Activity == PersonActivity.Walk;
                for (double t = 0; t <= 1; t += 0.02)
                {
                    double x = walks ? spot.X + (spot.WalkToX - spot.X) * t : spot.X, z = walks ? spot.Z + (spot.WalkToZ - spot.Z) * t : spot.Z;
                    Assert.Greater(Math.Abs(x), 4, "on the belt's way: " + spot.Key);
                    Assert.IsFalse(SnowBeltLayout.Blocks(42, s, x, z, 0.4), "in the arch or the cabin");
                    if (spot.Activity != PersonActivity.Sit && !spot.Raised) Assert.IsFalse(SummitLayout.Blocks(42, s, x, z, 0.4), $"in something solid at {x:F1}, {z:F1}");
                    foreach (SummitPlace flag in SummitLayout.Places.Where(p => !p.Solid)) Assert.IsFalse(flag.Meets(x, z, 0.4), $"in a {flag.Thing} at {x:F1}, {z:F1}");
                    if (!walks) break;
                }
                Assert.IsTrue(spot.Summit);
                Assert.AreNotEqual(PersonCast.Town, spot.Cast, "there is no street here to speak of");
            }
            PersonSpot sits = All(false).Single(p => p.Activity == PersonActivity.Sit);
            Assert.IsTrue(SummitLayout.Places.Any(p => p.Thing == SummitThing.Bench && p.Meets(sits.X, sits.Z, 0)), "on a bench");
            Assert.AreEqual(-1f, Math.Sin(sits.Yaw), 1e-3f, "and looking at the belt");
            PersonSpot host = All(false).Single(p => p.Raised);
            Assert.IsTrue(SummitLayout.Places.Any(p => p.Thing == SummitThing.Terrace && p.Meets(host.X, host.Z, -0.0)), "on the terrace");
        }

        [Test]
        public void EverybodyIsThemselves()
        {
            List<PersonSpot> all = All(false);
            Assert.AreEqual(all.Count, all.Select(p => p.Key).Distinct().Count());
            Assert.IsTrue(all.All(p => p.Key >= SummitPeopleLayout.KeyFrom));
            for (int i = 0; i < all.Count; i++)
            {
                for (int k = 0; k < i; k++) Assert.Greater(Math.Abs(all[i].X - all[k].X) + Math.Abs(all[i].Z - all[k].Z), 0.8, "two in one place");
            }

            // Nobody in town, at the lodge or by the lake has a key of theirs
            var others = new List<PersonSpot>();
            var s = new TerrainFeatureSettings();
            foreach (int seed in new[] { 1, 42 })
            {
                double town = TownLayout.TownStart(0);
                TownPeopleLayout.SpotsInRect(seed, -400, town, 400, town + 700, others);
                LakeLayout.Fishers(seed, -400, 0, 400, 60000, false, others);
                SkiJumpLayout.PeopleInRect(seed, s, -900, 0, 900, 40000, false, others);
            }
            Assert.Greater(others.Count, 20);
            var keys = new HashSet<int>(all.Select(p => p.Key));
            Assert.IsFalse(others.Any(p => keys.Contains(p.Key)));
        }

        [Test]
        public void EachVoice_HasOnePlace_AndThePhoneHasThemAll()
        {
            foreach (bool light in new[] { false, true })
            {
                List<PersonSpot> tell = All(light).Where(p => p.Advice > 0).ToList();
                Assert.AreEqual(5, tell.Count);
                CollectionAssert.AreEquivalent(Enum.GetValues(typeof(AdviceVoice)), tell.Select(p => p.Voice).ToArray());
                for (int run = 0; run < 12; run++)
                {
                    double last = 0;
                    for (int stage = 1; stage <= AdviceClock.Stages; stage++)
                    {
                        PersonSpot who = tell.Single(p => p.Advice == stage && p.Voice == AdviceClock.VoiceOf(stage, run));
                        Assert.Greater(who.Z, last + 20, "in order, down the hill");
                        last = who.Z;
                    }
                }
            }
            List<PersonSpot> everybody = All(false);
            Assert.AreEqual(PersonLooks.LiftAttendant, everybody.Single(p => p.Voice == AdviceVoice.Attendant && p.Advice == 1).Look);
            Assert.AreEqual(PersonCast.Kid, PersonLooks.Get(everybody.Single(p => p.Advice > 0 && p.Voice == AdviceVoice.Kid).Look).Cast);
            Assert.AreEqual(PersonShape.Granny, PersonLooks.Get(everybody.Single(p => p.Advice > 0 && p.Voice == AdviceVoice.Granny).Look).Shape);
        }

        [Test]
        public void TheAttendant_StandsWhereTheMotorCabinIsNot()
        {
            var sides = new HashSet<int>();
            for (int seed = 1; seed <= 20; seed++)
            {
                Assert.IsTrue(SnowBeltLayout.TryNear(seed, new TerrainFeatureSettings(), 0, 0, 0, 0, 0, out SnowBelt belt));
                PersonSpot attendant = All(false, seed).Single(p => p.Advice == 1);
                Assert.AreEqual(-belt.Side, Math.Sign(attendant.X));
                Assert.Less(Math.Cos(attendant.Yaw), 0, "facing up the hill");
                sides.Add(belt.Side);
            }
            Assert.AreEqual(2, sides.Count);
        }

        [Test]
        public void TheRectangle_IsKeptTo_AndSwitchedOffThereIsNobody()
        {
            var above = new List<PersonSpot>();
            SummitPeopleLayout.PeopleInRect(42, new TerrainFeatureSettings(), -200, -50, 200, 90, false, above);
            Assert.IsTrue(above.All(p => p.Z < 90));
            Assert.AreEqual(All(false).Count(p => p.Z < 90), above.Count);
            SummitPeopleLayout.PeopleInRect(42, new TerrainFeatureSettings(), -200, 400, 200, 900, false, above);
            Assert.AreEqual(All(false).Count(p => p.Z < 90), above.Count);

            Assert.IsEmpty(All(false, 42, new TerrainFeatureSettings { Summit = false }));
            Assert.IsEmpty(All(false, 42, new TerrainFeatureSettings { Enabled = false }));
            Assert.DoesNotThrow(() => SummitPeopleLayout.PeopleInRect(42, null, 0, 0, 1, 1, false, null));
            // The start belt may be switched off: the attendant stands there all the same
            Assert.AreEqual(SummitPeopleLayout.Count, All(false, 42, new TerrainFeatureSettings { SnowBelts = false }).Count);
        }
    }
}
