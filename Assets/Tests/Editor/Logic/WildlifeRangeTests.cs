using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The animals past the mountain: on the tree line and the moguls of every cycle and nowhere
    /// else, each keeping to its own stretch of snow, with herds and foxes on every cycle's
    /// stretches, a flock in some of the tall trees and one bear at most a cycle, in the tree line.
    /// The mountain is as it was.
    /// </summary>
    [TestFixture]
    public class WildlifeRangeTests
    {
        private const float Far = float.MaxValue;
        private static readonly int[] Cycles = { 0, 1, 2, 9, 40 };
        private static readonly int[] Seeds = { 0, 1, 42, 2026, -77, 90210 };

        // ------------------------------------------------------------------ the stretches

        [Test]
        public void OnTheMountain_ItIsTheOldStretch()
        {
            Assert.IsFalse(WildlifeRange.Contains(0));
            Assert.IsFalse(WildlifeRange.Contains(WildlifeRules.StartZ - 1f));
            Assert.IsTrue(WildlifeRange.Contains(WildlifeRules.StartZ));
            Assert.IsTrue(WildlifeRange.Contains(WildlifeRules.LimitZ));
            Assert.IsFalse(WildlifeRange.Contains(WildlifeRules.LimitZ + 1f));

            foreach (double z in new[] { -50.0, 0.0, 600.0, 5000.0, WildlifeRules.LimitZ })
            {
                Assert.AreEqual(WildlifeRules.LimitZ, WildlifeRange.End(z), 1e-9);
                Assert.AreEqual(WildlifeRules.LimitZ - z, WildlifeRange.SnowLeft(z), 1e-9);
                Assert.AreEqual((float)z, WildlifeRange.MountainZ(z));
            }
        }

        [Test]
        public void PastTheMountain_ItIsTheTreeLineAndTheMogulsOfEveryCycle_AndNothingElse()
        {
            foreach (int cycle in Cycles)
            {
                double from = Math.Max(CourseMap.CycleStart(cycle), WildlifeRules.LimitZ + 1.0);
                var met = new HashSet<CourseSection>();
                for (double z = from; z < CourseMap.CycleStart(cycle + 1); z += 5)
                {
                    CourseSection section = CourseMap.SectionAt(z);
                    bool open = section == CourseSection.TreeLine || section == CourseSection.Moguls;
                    if (WildlifeRange.Contains(z))
                    {
                        Assert.IsTrue(open, "z " + z + " is " + section);
                        met.Add(section);
                        Assert.GreaterOrEqual(WildlifeRange.SnowLeft(z), 0.0, "z " + z);
                    }
                    if (!open) Assert.LessOrEqual(WildlifeRange.SnowLeft(z), 0.0, section + " has no snow for them at " + z);
                }
                Assert.AreEqual(2, met.Count, "cycle " + cycle + " has both");
            }
        }

        [Test]
        public void AStretch_EndsInsideItsOwnSections_AndCountsDownToItsEnd()
        {
            foreach (int cycle in Cycles)
            {
                foreach (CourseSection section in new[] { CourseSection.TreeLine, CourseSection.Moguls })
                {
                    CourseSpan span = CourseMap.Span(section, cycle);
                    double middle = 0.5 * (span.Start + span.End);
                    if (middle <= WildlifeRules.LimitZ) continue;

                    Assert.IsTrue(WildlifeRange.TryGetStretch(middle, out double start, out double end));
                    Assert.LessOrEqual(start, span.Start + WildlifeRange.Margin + 1e-6);
                    Assert.GreaterOrEqual(end, span.End - WildlifeRange.Margin - 1e-6);
                    Assert.IsTrue(WildlifeRange.IsOpen(CourseMap.SectionAt(start)));
                    Assert.IsTrue(WildlifeRange.IsOpen(CourseMap.SectionAt(end)));
                    Assert.AreEqual(end - middle, WildlifeRange.SnowLeft(middle), 1e-6);

                    // The chase's own end of the snow, 100 m short, falls inside the stretch
                    float last = WildlifeRange.MountainZ(end - 99.0);
                    Assert.GreaterOrEqual(last, BearChase.EndOfSnowZ, "cycle " + cycle);
                    Assert.Less(WildlifeRange.MountainZ(end - 101.0), BearChase.EndOfSnowZ, "cycle " + cycle);
                }
            }
        }

        // ------------------------------------------------------------------ the bears

        [Test]
        public void EveryCycle_HasOneBearAtMost_AndItComesInTheTreeLine()
        {
            foreach (int seed in Seeds)
            {
                List<float> placed = Ride(new BearSchedule(seed), 0f, 200000f, z => Far);
                int mountain = placed.FindAll(z => z <= WildlifeRules.LimitZ).Count;
                Assert.That(mountain, Is.InRange(1, BearSchedule.MaxPerRun), "seed " + seed + ": the mountain is as it was");

                var cycles = new HashSet<int>();
                foreach (float z in placed)
                {
                    if (z <= WildlifeRules.LimitZ) continue;
                    Assert.AreEqual(CourseSection.TreeLine, CourseMap.SectionAt(z), "seed " + seed + " at " + z);
                    Assert.IsTrue(cycles.Add(CourseMap.CycleOf(z)), "seed " + seed + ": two in one cycle at " + z);
                }
                int whole = CourseMap.CycleOf(200000);
                Assert.GreaterOrEqual(cycles.Count, whole, "seed " + seed + ": one in every cycle ridden through");
            }
        }

        [Test]
        public void ACyclesBear_IsDueWhereTheSeedSays_WithRoomForAChase()
        {
            var due = new HashSet<double>();
            foreach (int seed in Seeds)
            {
                foreach (int cycle in Cycles)
                {
                    CourseSpan trees = CourseMap.Span(CourseSection.TreeLine, cycle);
                    double z = BearSchedule.CycleZ(seed, cycle);
                    Assert.AreEqual(z, BearSchedule.CycleZ(seed, cycle));
                    Assert.That(z, Is.InRange(trees.Start, trees.Start + BearSchedule.CycleDueShare * trees.Length));
                    Assert.GreaterOrEqual(trees.End - z, BearSchedule.CycleRoom, "due while there is still room");
                    due.Add(Math.Round(z - trees.Start, 1));
                }
            }
            Assert.Greater(due.Count, Seeds.Length * Cycles.Length / 2, "not the same place every time");
        }

        [Test]
        public void ACyclesBear_WaitsForTheSasquatch_AndIsLetGoWhenThereIsNoRoomLeft()
        {
            const int seed = 7;
            CourseSpan trees = CourseMap.Span(CourseSection.TreeLine, 1);
            var due = (float)BearSchedule.CycleZ(seed, 1);

            // Near until 150 m on: the bear comes once it has fallen back
            float clear = due + 150f;
            List<float> placed = Ride(new BearSchedule(seed), (float)trees.Start, (float)trees.End,
                z => z < clear ? BearSchedule.SasquatchClear - 1f : BearSchedule.SasquatchClear);
            Assert.AreEqual(1, placed.Count);
            Assert.That(placed[0], Is.InRange(clear, clear + BearSchedule.CyclePostponeBy + 5f));

            // Near all the way: none this cycle, and the next cycle has its own
            float end = (float)CourseMap.SectionEnd(CourseSection.TreeLine, 2);
            placed = Ride(new BearSchedule(seed), (float)trees.Start, end,
                z => CourseMap.CycleOf(z) == 1 ? BearSchedule.SasquatchClear - 1f : Far);
            Assert.AreEqual(1, placed.Count);
            Assert.AreEqual(2, CourseMap.CycleOf(placed[0]));

            // The rider down, or a bear still out: put off; not a Standard run: none
            var schedule = new BearSchedule(seed);
            Assert.AreEqual(BearCall.Postpone, schedule.Check(due + 1f, GameMode.Standard, Far, true, false));
            Assert.AreEqual(BearCall.Postpone, schedule.Check(due + 1f, GameMode.Standard, Far, false, true));
            Assert.AreEqual(BearCall.Wait, schedule.Check(due + 1f, GameMode.Storm, Far, false, false));
            Assert.AreEqual(BearCall.Place, schedule.Check(due + 1f, GameMode.Standard, Far, false, false));
        }

        [Test]
        public void EveryBear_HasItsOwnNumber()
        {
            var schedule = new BearSchedule(3);
            var numbers = new HashSet<int>();
            for (int i = 0; i < BearSchedule.MaxPerRun; i++)
            {
                Assert.IsTrue(numbers.Add(schedule.Serial(2000f)));
                schedule.Placed(2000f);
            }
            foreach (int cycle in Cycles)
            {
                Assert.IsTrue(numbers.Add(schedule.Serial((float)CourseMap.SectionStart(CourseSection.TreeLine, cycle) + 5f)), "cycle " + cycle);
            }
        }

        // ------------------------------------------------------------------ the rest

        [Test]
        public void Herds_ComeOnTheHighCountrysStretches_AndStandOnThem()
        {
            foreach (int seed in Seeds)
            {
                var schedule = new ElkSchedule();
                schedule.Reset(seed);
                int placed = 0;
                for (float z = 0f; z < 60000f; z += 3f)
                {
                    schedule.Reach(seed, z);
                    if (!schedule.IsDue(z)) continue;

                    ElkSpot spot = schedule.Spot(seed, 0f, z);
                    float stands = ElkSchedule.PastFog(spot.Z, z, 200f);
                    Assert.LessOrEqual(spot.Z, WildlifeRange.End(z) + 0.01, "seed " + seed + " rider " + z);
                    Assert.LessOrEqual(stands, WildlifeRange.End(z) + 0.01, "seed " + seed + " rider " + z);
                    Assert.Greater(stands, z);
                    if (z > WildlifeRules.LimitZ)
                    {
                        Assert.IsTrue(WildlifeRange.IsOpen(CourseMap.SectionAt(z)), "seed " + seed + " rider " + z);
                        placed++;
                    }
                    schedule.Place(seed, z);
                }
                Assert.GreaterOrEqual(placed, CourseMap.CycleOf(60000) , "seed " + seed + ": about one a cycle at least");
            }
        }

        [Test]
        public void AStretchsFirstHerd_IsRolledAfresh_AndNotOneForEveryKilometreRiddenBefore()
        {
            double start = CourseMap.SectionStart(CourseSection.TreeLine, 3) + WildlifeRange.Margin;
            var schedule = new ElkSchedule();
            schedule.Reset(5);
            schedule.Reach(5, (float)start + 1f);
            Assert.That(schedule.NextZ, Is.InRange(start - 0.1, start + ElkSchedule.FirstInStretch + 0.1));

            // Reached once: standing further in changes nothing
            float next = schedule.NextZ;
            schedule.Reach(5, (float)start + 60f);
            Assert.AreEqual(next, schedule.NextZ);

            // On the mountain it does nothing at all
            schedule.Reset(5);
            next = schedule.NextZ;
            schedule.Reach(5, 4000f);
            Assert.AreEqual(next, schedule.NextZ);
        }

        [Test]
        public void Foxes_MayLieOnTheHighCountrysStretches_ShortOfTheirEnds()
        {
            foreach (int cycle in Cycles)
            {
                double middle = CourseMap.SectionStart(CourseSection.TreeLine, cycle) + 0.5 * CourseMap.LengthOf(CourseSection.TreeLine);
                Assert.IsTrue(FoxRules.MayPlaceAt(middle), "cycle " + cycle);
                double end = WildlifeRange.End(middle);
                Assert.IsTrue(FoxRules.MayPlaceAt(end - FoxRules.EndMargin - 1.0));
                Assert.IsFalse(FoxRules.MayPlaceAt(end - FoxRules.EndMargin + 1.0));
                Assert.IsTrue(FoxRules.NearTheEnd(end - FoxRules.EndMargin + 1.0));
                if (CourseMap.SectionStart(CourseSection.Town, cycle) > WildlifeRules.LimitZ)
                {
                    Assert.IsFalse(FoxRules.MayPlaceAt(CourseMap.SectionStart(CourseSection.Town, cycle) + 300));
                }
            }
        }

        [Test]
        public void SomeOfTheTallTrees_HoldBirds_SatOnTheirSecondTier()
        {
            double z = CourseMap.SectionStart(CourseSection.TreeLine, 2) + 400;
            Assert.AreEqual(BirdRules.TreeLineChance, BirdRules.TreeChance(z));
            Assert.IsTrue(BirdRules.TreeHasFlock(0.5 * BirdRules.TreeLineChance, z));
            Assert.IsFalse(BirdRules.TreeHasFlock(2.0 * BirdRules.TreeLineChance, z));

            var spots = new BirdPerchSpot[BirdPerch.MaxCandidates];
            foreach (bool light in new[] { false, true })
            foreach (float height in new[] { (float)CourseMap.TreeHeightMin, 22f, (float)CourseMap.GladeHeightMax })
            {
                TreeLineArt.GladeSecondTier(height, light, out float baseY, out float apex, out float radius);
                int count = BirdPerch.TallCandidates(height, light, spots);
                Assert.GreaterOrEqual(count, 3 * BirdRig.MaxBirds, "room to choose");
                for (int i = 0; i < count; i++)
                {
                    float up = spots[i].Y - BirdRig.PerchHeight - baseY;
                    float outward = MathF.Sqrt(spots[i].X * spots[i].X + spots[i].Z * spots[i].Z);
                    Assert.That(up, Is.InRange(0f, 0.5f * apex));
                    float surface = radius * (1f - up / apex);
                    Assert.That(outward, Is.InRange(0.85f * surface, surface), "on the boughs, not beside them");
                }

                var output = new BirdPerchSpot[BirdRig.MaxBirds];
                Assert.AreEqual(6, new BirdCrowns().PerchTall(height, light, 6, 99, 0f, -30f, output));
            }
        }

        [Test]
        public void TheSecondTier_IsWhereTheGladeModelsHaveIt()
        {
            foreach (bool light in new[] { false, true })
            {
                TreeLineArt.GladeSecondTier(TreeLineArt.ReferenceHeight, light, out float baseY, out float apex, out float radius);
                ArtModel model = TreeLineArt.Model(TreeLineRole.Glade, 0, light);
                float widest = 0f;
                bool point = false;
                foreach (ArtPart part in model.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        if (Math.Abs(v.Y - baseY) < 0.6f) widest = Math.Max(widest, MathF.Sqrt(v.X * v.X + v.Z * v.Z));
                        if (Math.Abs(v.Y - baseY - apex) < 0.6f) point = true;
                    }
                }
                Assert.AreEqual(radius, widest, 0.25f * radius, "light " + light);
                Assert.IsTrue(point, "its point, light " + light);
            }
        }

        private static List<float> Ride(BearSchedule schedule, float from, float to, Func<float, float> sasquatch)
        {
            var placed = new List<float>();
            for (float z = from; z < to; z += 2f)
            {
                BearCall call = schedule.Check(z, GameMode.Standard, sasquatch(z), false, false);
                if (call == BearCall.Place)
                {
                    schedule.Placed(z);
                    placed.Add(z);
                }
                else if (call == BearCall.Postpone)
                {
                    schedule.Postpone(z);
                }
            }
            return placed;
        }
    }
}
