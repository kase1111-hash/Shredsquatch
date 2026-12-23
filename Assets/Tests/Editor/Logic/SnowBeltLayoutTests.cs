using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where the snow belts lie: under every start, where riders need speed back, on ground nothing else wants, changing nothing that was there before them.</summary>
    [TestFixture]
    public class SnowBeltLayoutTests
    {
        private const double Side = 1024;
        private static readonly double End = CourseMap.CycleStart(2);

        private static TerrainFeatureSettings On() => new TerrainFeatureSettings();
        private static TerrainFeatureSettings Off() => new TerrainFeatureSettings { SnowBelts = false };

        private static List<SnowBelt> All(int seed, TerrainFeatureSettings s)
        {
            var found = new List<SnowBelt>();
            SnowBeltLayout.InRect(seed, s, -Side, -100, Side, End, found);
            return found;
        }

        private static string At(int seed, in SnowBelt b) => "seed " + seed + ": " + b.Place + " belt at " + b.X.ToString("F0") + ", " + b.Z.ToString("F0");

        [Test]
        public void EveryRunStartsOnABelt()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                Assert.That(SnowBeltLayout.TryNear(seed, On(), 0, 0, 0, 0, 0, out SnowBelt belt), Is.True);
                Assert.That(belt.Place, Is.EqualTo(SnowBeltPlace.Start));
                Assert.That(belt.X, Is.Zero);
                Assert.That(-belt.Z, Is.InRange(2, 6), "a little way onto it");
                Assert.That(belt.Z + belt.Arch, Is.GreaterThan(6), "the arch is before the rider, not over them");
            }
        }

        [Test]
        public void EveryPlaceHasItsBelts()
        {
            const int seeds = 8;
            var places = new int[8];
            int below = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                foreach (SnowBelt b in All(seed, On()))
                {
                    places[(int)b.Place]++;
                    if (b.Place == SnowBeltPlace.Mountain && SnowBeltLayout.BelowSomethingHard(seed, On(), b.X, b.Z)) below++;
                }
            }
            TestContext.WriteLine("Places " + string.Join(" ", places) + ", below something hard " + below);
            Assert.That(places[(int)SnowBeltPlace.Start], Is.EqualTo(seeds));
            Assert.That(places[(int)SnowBeltPlace.Mountain], Is.GreaterThan(100 * seeds));
            Assert.That(below, Is.GreaterThan(0.7 * places[(int)SnowBeltPlace.Mountain]), "most lie where riders fall");

            // Two cycles of the high country: a column every 144 m, or one to a lake, a park and a lodge (four or five lanes of 512 m)
            foreach (SnowBeltPlace place in new[] { SnowBeltPlace.Glacier, SnowBeltPlace.Boulders, SnowBeltPlace.Cliffs }) Assert.That(places[(int)place], Is.GreaterThan(20 * seeds), place.ToString());
            foreach (SnowBeltPlace place in new[] { SnowBeltPlace.Lake, SnowBeltPlace.TrickPark, SnowBeltPlace.Lodge }) Assert.That(places[(int)place], Is.InRange(6 * seeds, 10 * seeds), place.ToString());
        }

        [Test]
        public void WhereverSomebodyRides_ABeltIsNearInEveryRow()
        {
            int near = 0, all = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                List<SnowBelt> belts = All(seed, On());
                for (double row = SnowBeltLayout.FirstRow; row <= SnowBeltLayout.LastRow; row += SnowBeltLayout.RowPitch)
                {
                    for (double x = -600; x <= 600; x += 50)
                    {
                        all++;
                        foreach (SnowBelt b in belts)
                        {
                            if (Math.Abs(b.Z - row) > 115 || Math.Abs(b.X - x) > 100) continue;
                            near++;
                            break;
                        }
                    }
                }
            }
            TestContext.WriteLine(near + " of " + all + " have one within 100 m across");
            Assert.That(near, Is.GreaterThan(0.85 * all));
        }

        [Test]
        public void ABelt_LiesOnGroundNothingElseWants()
        {
            var s = On();
            for (int seed = 1; seed <= 6; seed++)
            {
                foreach (SnowBelt b in All(seed, s))
                {
                    if (b.Place == SnowBeltPlace.Start) continue;
                    string where = At(seed, in b);
                    CourseSection section = CourseMap.SectionAt(b.Z);
                    if (b.Place != SnowBeltPlace.Mountain) Assert.That(section.ToString(), Is.EqualTo(b.Place.ToString()), where);
                    else Assert.That(section, Is.EqualTo(CourseSection.Mountain), where);

                    double before = double.NaN;
                    for (double z = b.Z - SnowBelt.Lead; z <= b.Z + SnowBelt.Length + SnowBelt.Lead; z += 2.3)
                    {
                        for (double a = -3.6; a <= 3.6; a += 1.8) NothingElse(seed, s, b.Place, b.X + a, z, where);
                        double y = TerrainFeatures.HeightOffset(seed, s, b.X, z) - CourseMap.Drop(z);
                        if (!double.IsNaN(before)) Assert.That(before - y, Is.GreaterThan(0.02 * 2.3), where + " runs uphill");
                        before = y;
                    }
                    for (double a = -SnowBelt.CabinHalf; a <= SnowBelt.CabinHalf; a += SnowBelt.CabinHalf)
                    {
                        NothingElse(seed, s, b.Place, b.X + b.Side * (SnowBelt.CabinAcross + a), b.Z + b.Cabin + a, where + "'s cabin");
                        NothingElse(seed, s, b.Place, b.X + b.Side * (SnowBelt.CabinAcross + a), b.Z + b.Cabin - a, where + "'s cabin");
                    }
                }
            }
        }

        private static void NothingElse(int seed, TerrainFeatureSettings s, SnowBeltPlace place, double x, double z, string where)
        {
            Assert.That(TerrainFeatures.IsReservedByTerrain(seed, s, x, z), Is.False, where + " is on a chute, a drop or a wall");
            Assert.That(StructureLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a cabin");
            Assert.That(TownLayout.IsReserved(seed, s, x, z), Is.False, where + " is in town");
            Assert.That(LiftLayout.IsReserved(seed, s, x, z), Is.False, where + " is under a lift");
            Assert.That(SlalomLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a slalom");
            Assert.That(RailLineLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a long rail");
            Assert.That(RunLayout.IsOnRun(seed, s, x, z), Is.False, where + " is on a run");
            Assert.That(CragLayout.Blocks(seed, s, x, z, 1), Is.False, where + " is at a crag");
            Assert.That(AFrameLayout.Blocks(seed, s, x, z, 1), Is.False, where + " is at an A-frame");
            Assert.That(SectionLayouts.BlocksRider(seed, s, x, z), Is.False, where + " is in what the section built");
            if (place == SnowBeltPlace.Lake) Assert.That(LakeLayout.IceAt(seed, x, z), Is.Zero, where + " is on the ice");
            else if (place != SnowBeltPlace.TrickPark && place != SnowBeltPlace.Lodge) Assert.That(SectionLayouts.IsReserved(seed, s, x, z), Is.False, where);
        }

        [Test]
        public void TheWayOffABelt_IsFree()
        {
            var s = On();
            for (int seed = 1; seed <= 6; seed++)
            {
                foreach (SnowBelt b in All(seed, s))
                {
                    if (b.Place == SnowBeltPlace.Start || b.Place == SnowBeltPlace.TrickPark) continue;     // the park's first jump has its gate there
                    for (double down = 0; down <= SnowBeltLayout.RunOut - 4; down += 4)
                    {
                        double z = b.Z + SnowBelt.Length + down;
                        Assert.That(TerrainFeatures.IsReservedByTerrain(seed, s, b.X, z) || CragLayout.Blocks(seed, s, b.X, z, 1.5) || StructureLayout.IsReserved(seed, s, b.X, z)
                            || AFrameLayout.Blocks(seed, s, b.X, z, 1.5) || SectionLayouts.BlocksRider(seed, s, b.X, z), Is.False, At(seed, in b) + " leads into something " + down + " m on");
                    }
                }
            }
        }

        [Test]
        public void EveryOtherLayout_IsTheSameWithBeltsAndWithout()
        {
            ulong Everything(int seed, TerrainFeatureSettings s)
            {
                ulong h = 14695981039346656037UL;
                for (double z = 40 + seed; z < CourseMap.CycleStart(1); z += 83)
                {
                    for (double x = -640 + seed; x < 640; x += 91)
                    {
                        ulong bits = (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) ? 1u : 0) | (StructureLayout.IsReserved(seed, s, x, z) ? 2u : 0)
                            | (TownLayout.IsReserved(seed, s, x, z) ? 4u : 0) | (LiftLayout.IsReserved(seed, s, x, z) ? 8u : 0)
                            | (SlalomLayout.IsReserved(seed, s, x, z) ? 16u : 0) | (SectionLayouts.IsReserved(seed, s, x, z) ? 32u : 0)
                            | (RailLineLayout.IsReserved(seed, s, x, z) ? 64u : 0) | (RunLayout.IsOnRun(seed, s, x, z) ? 128u : 0)
                            | (AFrameLayout.IsReserved(seed, s, x, z) ? 256u : 0) | (CragLayout.IsReserved(seed, s, x, z) ? 512u : 0);
                        h = (h ^ bits) * 1099511628211UL;
                        h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(TerrainFeatures.HeightOffset(seed, s, x, z))) * 1099511628211UL;
                    }
                }
                return h;
            }

            const int seeds = 6;
            var before = new ulong[seeds];
            for (int seed = 0; seed < seeds; seed++) before[seed] = Everything(seed + 1, Off());
            for (int seed = 0; seed < seeds; seed++)
            {
                All(seed + 1, On());
                Assert.That(Everything(seed + 1, On()), Is.EqualTo(before[seed]), "seed " + (seed + 1));
            }
        }

        [Test]
        public void ScatteredThings_KeepOffABelt_AndOffTheWayOntoIt()
        {
            var s = On();
            foreach (SnowBelt b in All(3, s))
            {
                for (double down = -SnowBeltLayout.KeepAbove; down <= SnowBelt.Length + SnowBeltLayout.KeepBelow; down += 3)
                {
                    foreach (double a in new[] { -7.0, 0, 7.0 })
                    {
                        Assert.That(TerrainFeatures.IsReserved(3, s, b.X + a, b.Z + down), Is.True, At(3, in b));
                        Assert.That(TerrainFeatures.IsReservedApartFromWalls(3, s, b.X + a, b.Z + down), Is.True, At(3, in b));
                        Assert.That(TerrainFeatures.BlocksPark(3, s, b.X + a, b.Z + down), Is.True, At(3, in b));
                    }
                }

                // Nobody is kept off the belt itself, only out of its cabin and its posts
                for (double down = 0; down < SnowBelt.Length; down += 1.5) Assert.That(SnowBeltLayout.Blocks(3, s, b.X, b.Z + down, 1), Is.False);
                Assert.That(SnowBeltLayout.Blocks(3, s, b.X + b.Side * SnowBelt.CabinAcross, b.Z + b.Cabin, 0), Is.True);
                Assert.That(SnowBeltLayout.Blocks(3, s, b.X - SnowBelt.PostAcross, b.Z + b.Arch, 0), Is.True);
                Assert.That(SnowBeltLayout.Blocks(3, s, b.X - b.Side * SnowBelt.CabinAcross, b.Z + b.Cabin, 1), Is.False);

                double[] landing = { b.X - 3, b.Z - 40, b.X + 3, b.Z - 40, b.X + 8, b.Z + 5, b.X - 8, b.Z + 5 };
                Assert.That(SnowBeltLayout.Meets(3, s, landing, 0), Is.True);
            }
        }

        [Test]
        public void TheRise_IsWholeOnTheBelt_AndGoneBesideIt()
        {
            var s = On();
            Assert.That(SnowBeltLayout.RiseAt(1, s, 0, 10), Is.EqualTo(SnowBelt.Rise).Within(1e-9));
            Assert.That(SnowBeltLayout.RiseAt(1, s, SnowBelt.HalfWidth + 0.5 * SnowBelt.Skirt, 10), Is.EqualTo(0.5 * SnowBelt.Rise).Within(1e-9));
            Assert.That(SnowBeltLayout.RiseAt(1, s, 5, 10), Is.Zero);
            Assert.That(SnowBeltLayout.RiseAt(1, s, 0, 32), Is.Zero);
        }

        [Test]
        public void ChunkByChunk_InAnyOrderAndOnAnyThread_TheSameBeltsComeOut()
        {
            List<SnowBelt> whole = All(77, On());
            Assert.That(whole.Count, Is.GreaterThan(100));
            All(78, On());
            var parts = new List<SnowBelt>();
            int rows = (int)Math.Ceiling((End + 100) / 256);
            Parallel.For(0, rows * 8, n =>
            {
                var chunk = new List<SnowBelt>();
                double x = -Side + n % 8 * 256, z = -100 + (rows - 1 - n / 8) * 256;
                SnowBeltLayout.InRect(77, new TerrainFeatureSettings(), x, z, x + 256, Math.Min(End, z + 256), chunk);
                lock (parts) parts.AddRange(chunk);
            });
            Comparison<SnowBelt> order = (a, b) => a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.X.CompareTo(b.X);
            whole.Sort(order);
            parts.Sort(order);
            Assert.That(parts, Is.EqualTo(whole));
        }

        [Test]
        public void FarDownTheCourse_ThereAreStillBelts()
        {
            double z = CourseMap.CycleStart(40);
            var found = new List<SnowBelt>();
            SnowBeltLayout.InRect(5, On(), -400, z, 400, CourseMap.CycleStart(41), found);
            Assert.That(found.Count, Is.GreaterThan(12));
            foreach (SnowBelt b in found) Assert.That(SnowBeltLayout.TryNear(5, On(), b.X, b.Z + 3, 0, 0, 0, out SnowBelt same) && same.Equals(b), Is.True, At(5, in b));
        }

        [Test]
        public void SwitchedOff_OrAskedForOddPlaces_ThereAreNone()
        {
            foreach (TerrainFeatureSettings s in new[] { Off(), new TerrainFeatureSettings { Enabled = false }, null })
            {
                Assert.That(All(3, s), Is.Empty);
                Assert.That(SnowBeltLayout.IsReserved(3, s, 0, 5), Is.False);
                Assert.That(SnowBeltLayout.Meets(3, s, new double[] { -60, 0, 60, 0, 60, 200, -60, 200 }, 0), Is.False);
            }
            foreach (double a in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 1e9, -1e9 })
            {
                Assert.That(SnowBeltLayout.Blocks(1, On(), a, 100, 4), Is.False);
                Assert.That(SnowBeltLayout.IsReserved(1, On(), 0, a), Is.False);
                Assert.That(SnowBeltLayout.Meets(1, On(), new[] { a, 0, 1, 0, 1, 1 }, 1), Is.False);
            }
            SnowBeltLayout.InRect(1, On(), double.NaN, 0, 1, 1, new List<SnowBelt>());
            SnowBeltLayout.InRect(1, On(), 0, 0, 1, 1, null);
        }
    }
}
