using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Lifts;
using Shredsquatch.Props;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The busy top of the mountain: nothing solid near the way down, nothing in anything else, and no other place on the course moved by it.</summary>
    [TestFixture]
    public class SummitLayoutTests
    {
        private static TerrainFeatureSettings On() => new TerrainFeatureSettings();
        private static TerrainFeatureSettings Off() => new TerrainFeatureSettings { Summit = false };

        private static IEnumerable<SummitPlace> Solids => SummitLayout.Places.Where(p => p.Solid);

        [Test]
        public void NothingSolid_IsNearTheWayDown()
        {
            TerrainFeatureSettings s = On();
            foreach (SummitPlace place in Solids)
            {
                Assert.GreaterOrEqual(Math.Abs(place.X) - place.HalfX, SummitLayout.SolidFrom, place.Thing.ToString());
                Assert.That(place.Z - place.HalfZ, Is.GreaterThan(SummitLayout.From));
            }
            for (double z = SummitLayout.From - 5; z <= SummitLayout.To + 5; z += 0.5)
            {
                for (double x = -13.5; x <= 13.5; x += 0.5) Assert.IsFalse(SummitLayout.Blocks(42, s, x, z, 2), $"something at {x}, {z}");
            }
            // The lane down the middle keeps its coins and its ramps
            for (double z = -10; z < 330; z += 1)
            {
                for (double x = -7.9; x < 8; x += 0.5)
                {
                    Assert.IsFalse(SummitLayout.IsReserved(42, s, x, z));
                    Assert.IsFalse(SummitLayout.BlocksPark(42, s, x, z));
                }
            }
        }

        [Test]
        public void TheStartBelt_ItsArchAndItsCabin_HaveRoomOnEitherSide()
        {
            TerrainFeatureSettings s = On();
            for (int seed = 1; seed <= 12; seed++)
            {
                Assert.IsTrue(SnowBeltLayout.TryNear(seed, s, 0, 0, 0, 0, 0, out SnowBelt belt));
                for (double a = -SnowBelt.CabinAcross - SnowBelt.CabinHalf; a <= SnowBelt.CabinAcross + SnowBelt.CabinHalf; a += 0.5)
                {
                    for (double b = -SnowBelt.Lead; b <= SnowBelt.Length + SnowBelt.Lead; b += 0.5) Assert.IsFalse(SummitLayout.Blocks(seed, s, belt.X + a, belt.Z + b, 2));
                }
            }
        }

        [Test]
        public void TheTwoSignsAtTheStart_StandClear_AndAreSeenFromTheBelt()
        {
            TerrainFeatureSettings s = On();
            var plans = new List<PropPlan>();
            PropLayout.Plan(42, s, -40, 0, 40, 110, null, null, plans);
            List<PropPlan> signs = plans.FindAll(p => p.Kind == PropKind.InfoSign || p.Kind == PropKind.WarningSign);
            Assert.AreEqual(2, signs.Count, "BUNNY HILL and SLOW");
            foreach (PropPlan sign in signs)
            {
                Assert.IsFalse(SummitLayout.Blocks(42, s, sign.X, sign.Z, 1.5), sign.Text);
                for (double from = 0; from <= 40; from += 4)
                {
                    for (double t = 0; t < 1; t += 0.01) Assert.IsFalse(SummitLayout.Blocks(42, s, sign.X * t, from + (sign.Z - from) * t, 0.2), sign.Text + " is hidden from " + from);
                }
            }
        }

        [Test]
        public void NothingStandsInAnythingElse()
        {
            SummitPlace[] all = Solids.ToArray();
            for (int i = 0; i < all.Length; i++)
            {
                for (int k = 0; k < i; k++)
                {
                    double x = Math.Abs(all[i].X - all[k].X) - all[i].HalfX - all[k].HalfX, z = Math.Abs(all[i].Z - all[k].Z) - all[i].HalfZ - all[k].HalfZ;
                    // The terrace is built on to the warming hut
                    Assert.Greater(Math.Max(x, z), all[k].Thing == SummitThing.WarmingHut && all[i].Thing == SummitThing.Terrace ? -1e-9 : 1, all[i].Thing + " and " + all[k].Thing);
                }
            }
        }

        [Test]
        public void TheLift_KeepsClearOfTheHuts_AndOfTheAFramesBesideIt()
        {
            TerrainFeatureSettings s = On();
            LiftLine line = SummitLayout.Lift(s);
            foreach (SummitPlace place in SummitLayout.Places)
            {
                // Chairs swing half a seat's width off their cable
                foreach (double cable in new[] { line.UpCableX, line.DownCableX })
                {
                    if (place.Z + place.HalfZ < line.TopZ) continue;
                    Assert.Greater(Math.Abs(place.X - cable) - place.HalfX, 1.2, place.Thing.ToString());
                }
                if (place.Solid) Assert.Greater(Math.Max(Math.Abs(place.X - line.X) - place.HalfX, Math.Abs(place.Z - line.TopZ) - place.HalfZ), 4, place.Thing + " at the station");
            }

            const double slope = 0.17;
            var path = new LiftPath(line);
            while (!path.Complete) Assert.IsTrue(path.SeatNext((double x, double z, out double y) => { y = -slope * z; return true; }));
            var cabins = new List<AFrameCabin>();
            for (int seed = 1; seed <= 60; seed++)
            {
                cabins.Clear();
                AFrameLayout.InRect(seed, s, 0, 0, 128, SummitLayout.To, cabins);
                foreach (double z in line.SupportZ) Assert.IsFalse(AFrameLayout.Blocks(seed, s, line.X, z, 4), "a tower in an A-frame, seed " + seed);
                foreach (AFrameCabin cabin in cabins)
                {
                    // Their roofs come down steeply to either side: only near the ridge are they anywhere near a chair
                    double half = 0.5 * cabin.Width, ridge = 0.45 + 1.6 * half;
                    for (double along = -0.5 * cabin.Length - 0.5; along <= 0.5 * cabin.Length + 1; along += 0.5)
                    {
                        for (double across = -half; across <= half; across += 0.5)
                        {
                            cabin.At(across, along, out double x, out double z);
                            if (Math.Abs(x - line.UpCableX) > 1 && Math.Abs(x - line.DownCableX) > 1) continue;
                            double floor = -slope * (cabin.Z - cabin.Reach), roof = floor + ridge - 1.6 * Math.Abs(across);
                            Assert.Greater(path.CableY(z) - 2.8, roof, $"skis through a roof, seed {seed}");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheLift_IsOneAndTheSame_FoundOnce_AndGoneWithoutLiftsOrSummit()
        {
            TerrainFeatureSettings s = On();
            LiftLine line = SummitLayout.Lift(s);
            Assert.IsNotNull(line);
            Assert.AreSame(line, SummitLayout.Lift(new TerrainFeatureSettings()));
            Assert.IsTrue(line.IsSummit);
            Assert.AreEqual(LiftKind.Chairlift, line.Kind);
            Assert.IsEmpty(line.KickerSpans);
            Assert.AreEqual(SummitLayout.LiftTop, line.TopZ);
            Assert.AreEqual(SummitLayout.LiftBottom, line.BottomZ);
            for (int i = 1; i < line.SupportZ.Count; i++) Assert.That(line.SupportZ[i] - line.SupportZ[i - 1], Is.InRange(40, 150));

            foreach (int seed in new[] { 1, 42 })
            {
                var found = new List<LiftLine>();
                Assert.AreEqual(1, LiftLayout.LinesInRect(seed, s, -500, -300, 500, 400, found));
                Assert.AreSame(line, found[0]);
                found.Clear();
                Assert.AreEqual(0, LiftLayout.LinesInRect(seed, s, -500, 400, 500, 500, found));
                Assert.AreEqual(0, LiftLayout.LinesInRect(seed, Off(), -500, -300, 500, 400, found));
                Assert.AreEqual(0, LiftLayout.LinesInRect(seed, new TerrainFeatureSettings { Lifts = false }, -500, -300, 500, 400, found));

                // No other line has its key
                LiftLayout.LinesInRect(seed, s, -1500, 0, 1500, 12000, found);
                Assert.Greater(found.Count, 1);
                Assert.AreEqual(1, found.Count(l => l.IsSummit));
            }
            Assert.IsNull(SummitLayout.Lift(null));
            Assert.IsNull(SummitLayout.Lift(Off()));
            Assert.IsNull(SummitLayout.Lift(new TerrainFeatureSettings { Lifts = false }));
            Assert.IsNull(SummitLayout.Lift(new TerrainFeatureSettings { Enabled = false }));
        }

        [Test]
        public void TheGround_IsItsOwn_WhereSomethingStands_AndRampsKeepFurtherOff()
        {
            TerrainFeatureSettings s = On();
            for (double z = -30; z <= 340; z += 1)
            {
                for (double x = -60; x <= 60; x += 1)
                {
                    bool reserved = SummitLayout.IsReserved(42, s, x, z), park = SummitLayout.BlocksPark(42, s, x, z);
                    if (reserved) Assert.IsTrue(park, $"{x}, {z}");
                    if (SummitLayout.Blocks(42, s, x, z, 0.5)) Assert.IsTrue(reserved, $"trees may grow into something at {x}, {z}");
                    if (reserved)
                    {
                        Assert.IsTrue(TerrainFeatures.IsReserved(42, s, x, z));
                        Assert.IsTrue(TerrainFeatures.IsReservedApartFromWalls(42, s, x, z));
                    }
                    if (park) Assert.IsTrue(TerrainFeatures.BlocksPark(42, s, x, z));
                    if (z < SummitLayout.From || z > SummitLayout.To) Assert.IsFalse(reserved || park || SummitLayout.Blocks(42, s, x, z, 3), $"{x}, {z}");
                }
            }
            Assert.IsTrue(SummitLayout.Reaches(-50, 0));
            Assert.IsFalse(SummitLayout.Reaches(SummitLayout.To, 9000));
            Assert.IsFalse(SummitLayout.Reaches(-90, SummitLayout.From));
        }

        [Test]
        public void SwitchedOff_ThereIsNothing()
        {
            foreach (TerrainFeatureSettings s in new[] { Off(), new TerrainFeatureSettings { Enabled = false }, null })
            {
                Assert.IsFalse(SummitLayout.Enabled(s));
                for (double z = -6; z <= 316; z += 2)
                {
                    for (double x = -46; x <= 46; x += 2)
                    {
                        Assert.IsFalse(SummitLayout.IsReserved(42, s, x, z) || SummitLayout.BlocksPark(42, s, x, z) || SummitLayout.Blocks(42, s, x, z, 3));
                    }
                }
            }
            // Without lifts only the lift's own ground is free again
            var still = new TerrainFeatureSettings { Lifts = false };
            Assert.IsTrue(SummitLayout.IsReserved(42, still, -24, 40));
            Assert.IsFalse(SummitLayout.IsReserved(42, still, SummitLayout.LiftX, 200));
            Assert.IsFalse(SummitLayout.Blocks(42, still, SummitLayout.LiftX, 174, 1));
            Assert.IsTrue(SummitLayout.Blocks(42, On(), SummitLayout.LiftX, 174, 1));
        }

        [Test]
        public void EveryOtherLayout_IsTheSameWithTheSummitAndWithout()
        {
            ulong Everything(int seed, TerrainFeatureSettings s)
            {
                ulong h = 14695981039346656037UL;
                for (double z = -40 + seed; z < CourseMap.CycleStart(1); z += z < 700 ? 7 : 83)
                {
                    for (double x = -640 + seed; x < 640; x += 37)
                    {
                        ulong bits = (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) ? 1u : 0) | (StructureLayout.IsReserved(seed, s, x, z) ? 2u : 0)
                            | (TownLayout.IsReserved(seed, s, x, z) ? 4u : 0) | (LiftLayout.IsReserved(seed, s, x, z) ? 8u : 0)
                            | (SlalomLayout.IsReserved(seed, s, x, z) ? 16u : 0) | (SectionLayouts.IsReserved(seed, s, x, z) ? 32u : 0)
                            | (RailLineLayout.IsReserved(seed, s, x, z) ? 64u : 0) | (RunLayout.IsOnRun(seed, s, x, z) ? 128u : 0)
                            | (AFrameLayout.IsReserved(seed, s, x, z) ? 256u : 0) | (CragLayout.IsReserved(seed, s, x, z) ? 512u : 0)
                            | (SnowBeltLayout.IsReserved(seed, s, x, z) ? 1024u : 0) | (LiftLayout.BlocksPark(seed, s, x, z) ? 2048u : 0);
                        h = (h ^ bits) * 1099511628211UL;
                        h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(TerrainFeatures.HeightOffset(seed, s, x, z))) * 1099511628211UL;
                        // And below it nothing at all has changed
                        if (z > SummitLayout.To) h = (h ^ (TerrainFeatures.IsReserved(seed, s, x, z) ? 1u : 0) ^ (TerrainFeatures.BlocksPark(seed, s, x, z) ? 2u : 0)) * 1099511628211UL;
                    }
                }
                return h;
            }

            foreach (int seed in new[] { 3, 42 }) Assert.AreEqual(Everything(seed, Off()), Everything(seed, On()), "seed " + seed);
        }
    }
}
