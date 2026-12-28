using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where the A-frame cabins stand: near trees, beside the way down and never on it, looking up at who comes, and changing nothing that was there before them.</summary>
    [TestFixture]
    public class AFrameLayoutTests
    {
        private const double Side = 1024;
        private static readonly double End = CourseMap.CycleStart(1);

        private static TerrainFeatureSettings On() => new TerrainFeatureSettings();
        private static TerrainFeatureSettings Off() => new TerrainFeatureSettings { AFrames = false };

        private static List<AFrameCabin> All(int seed, TerrainFeatureSettings s)
        {
            var found = new List<AFrameCabin>();
            AFrameLayout.InRect(seed, s, -Side, 0, Side, End, found);
            return found;
        }

        private static string At(int seed, in AFrameCabin c) => "seed " + seed + ": " + c.Place + " cabin at " + c.X.ToString("F0") + ", " + c.Z.ToString("F0");

        // The ground a cabin and margin round it cover, every metre or so
        private static IEnumerable<(double X, double Z)> Ground(AFrameCabin c, double margin)
        {
            double across = 0.5 * c.Width + AFrameCabin.Bank + margin, back = -0.5 * c.Length - AFrameCabin.Bank - margin, front = 0.5 * c.Length + c.Deck + AFrameCabin.Steps + margin;
            for (double a = -across; a <= across + 1e-9; a += across / 5)
            {
                for (double b = back; b <= front + 1e-9; b += (front - back) / 12)
                {
                    c.At(a, b, out double x, out double z);
                    yield return (x, z);
                }
            }
        }

        [Test]
        public void EveryPlaceHasItsCabins_InEverySizeAndColour()
        {
            const int seeds = 12;
            var places = new int[4];
            var sizes = new int[AFrameCabin.Sizes];
            var doors = new int[AFrameCabin.Doors];
            var chunks = new Dictionary<(int, int, int), int>();
            int all = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                foreach (AFrameCabin c in All(seed, On()))
                {
                    all++;
                    places[(int)c.Place]++;
                    sizes[c.Size]++;
                    doors[c.Door]++;
                    var chunk = (seed, (int)Math.Floor(c.X / 256 + 0.5), (int)Math.Floor(c.Z / 256 + 0.5));
                    chunks.TryGetValue(chunk, out int n);
                    chunks[chunk] = n + 1;
                }
            }
            int most = 0;
            foreach (int n in chunks.Values) most = Math.Max(most, n);
            TestContext.WriteLine("Places " + string.Join(" ", places) + ", sizes " + string.Join(" ", sizes) + ", doors " + string.Join(" ", doors) + ", most in a chunk " + most);
            Assert.That(places[(int)AFramePlace.Hamlet], Is.EqualTo(3 * seeds), "three by every start");
            Assert.That(places[(int)AFramePlace.Glade], Is.GreaterThan(50 * seeds));
            Assert.That(places[(int)AFramePlace.TreeLine], Is.GreaterThan(8 * seeds));
            Assert.That(places[(int)AFramePlace.Lake], Is.GreaterThan(10 * seeds));
            foreach (int n in sizes) Assert.That(n, Is.GreaterThan(all / 12));
            foreach (int n in doors) Assert.That(n, Is.GreaterThan(all / 12));
            Assert.That(most, Is.LessThanOrEqualTo(10));
        }

        [Test]
        public void TheThreeByTheStart_AreOneOfEachSize_AndClearOfTheStartLane()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                var found = new List<AFrameCabin>();
                AFrameLayout.InRect(seed, On(), -100, 0, 100, 250, found);
                found.RemoveAll(c => c.Place != AFramePlace.Hamlet);
                Assert.That(found.Count, Is.EqualTo(3), "seed " + seed);
                Assert.That(found[0].Size != found[1].Size && found[1].Size != found[2].Size && found[0].Size != found[2].Size, "seed " + seed);
                Assert.That(found[0].Door != found[1].Door && found[1].Door != found[2].Door && found[0].Door != found[2].Door, "seed " + seed);
                foreach (AFrameCabin c in found)
                {
                    foreach (var (x, z) in Ground(c, 0)) Assert.That(Math.Abs(x), Is.GreaterThan(24), At(seed, in c));
                    Assert.That(c.Z, Is.InRange(50, 170));
                }
            }
        }

        [Test]
        public void ACabin_StandsOnGroundNothingElseWants()
        {
            var s = On();
            for (int seed = 1; seed <= 12; seed++)
            {
                foreach (AFrameCabin c in All(seed, s))
                {
                    string where = At(seed, in c);
                    CourseSection section = CourseMap.SectionAt(c.Z);
                    Assert.That(section, Is.EqualTo(c.Place == AFramePlace.TreeLine ? CourseSection.TreeLine : c.Place == AFramePlace.Lake ? CourseSection.Lake : CourseSection.Mountain), where);
                    double low = double.MaxValue, high = double.MinValue;
                    foreach (var (x, z) in Ground(c, 1))
                    {
                        Assert.That(TerrainFeatures.IsReservedByTerrain(seed, s, x, z), Is.False, where + " is on a chute, a drop or a wall");
                        Assert.That(StructureLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a cabin");
                        Assert.That(LiftLayout.IsReserved(seed, s, x, z), Is.False, where + " is under a lift");
                        Assert.That(SlalomLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a slalom");
                        Assert.That(RailLineLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a long rail");
                        Assert.That(TownLayout.IsReserved(seed, s, x, z), Is.False, where + " is in town");
                        Assert.That(RunLayout.IsOnRun(seed, s, x, z), Is.False, where + " is on a run");
                        Assert.That(ForestLayout.NearGroomedCentre(seed, s, x, z, AFrameLayout.RunClear - 2), Is.False, where + " is too near a groomed run");
                        Assert.That(CragLayout.Blocks(seed, s, x, z, CragLayout.KeepOff - 1), Is.False, where + " is at a crag");
                        if (c.Place == AFramePlace.Lake) Assert.That(LakeLayout.Shore(seed, x, z), Is.GreaterThan(1.5), where + " is on the ice");
                        if (c.Place == AFramePlace.TreeLine)
                        {
                            Assert.That(CourseMap.TryGetLane(seed, x, z, out TreeLineLane lane), Is.True);
                            Assert.That(lane.Kind == TreeLineLaneKind.Tunnel && Math.Abs(x - lane.CentreX) > lane.HalfWidth, where + " is in the way of the " + lane.Kind);
                        }
                        double y = TerrainFeatures.HeightOffset(seed, s, x, z) - CourseMap.Drop(z);
                        low = Math.Min(low, y);
                        high = Math.Max(high, y);
                    }
                    Assert.That(high - low, Is.LessThan(Shredsquatch.Art.AFrameArt.PlinthDeep - 0.8), where + ": its walls end over the snow");
                }
            }
        }

        [Test]
        public void EveryCabin_LooksUpTheHill_AndTowardWhoComesBy()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                foreach (AFrameCabin c in All(seed, On()))
                {
                    double ahead = -Math.Cos(c.Yaw), across = Math.Sin(c.Yaw);
                    Assert.That(ahead, Is.GreaterThan(0.28), At(seed, in c) + " looks away from the riders above it");
                    if (c.Place == AFramePlace.TreeLine) continue;
                    double middle = c.Place == AFramePlace.Hamlet ? 0 : c.Place == AFramePlace.Lake ? LakeLayout.LaneX(LakeLayout.LaneOf(c.X)) : RunLayout.CentreX(seed, RunLayout.TrackOf(c.X), c.Z);
                    Assert.That(across * Math.Sign(middle - c.X), Is.GreaterThan(0.5), At(seed, in c) + " turns its back on the run");
                }
            }
        }

        [Test]
        public void AGladesCabin_HasTreesNear_AndIsSeenFromTheRun()
        {
            var s = On();
            int near = 0, all = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                foreach (AFrameCabin c in All(seed, s))
                {
                    if (c.Place != AFramePlace.Glade) continue;
                    all++;
                    double off = Math.Abs(c.X - RunLayout.CentreX(seed, RunLayout.TrackOf(c.X), c.Z));
                    Assert.That(off, Is.InRange(27, 40), At(seed, in c));
                    var trees = new List<ForestLayout.Tree>();
                    ForestLayout.Plan(seed, s, c.X - 45, c.Z - 45, c.X + 45, c.Z + 45, (x, z) => 1, (x, z) => TerrainFeatures.IsReserved(seed, s, x, z), trees);
                    if (trees.Count >= 3) near++;
                    foreach (ForestLayout.Tree tree in trees) Assert.That(c.Distance(tree.X, tree.Z), Is.GreaterThan(AFrameLayout.KeepOff - 1e-6), At(seed, in c) + ": a tree through it");
                }
            }
            TestContext.WriteLine(near + " of " + all + " have trees within 45 m");
            Assert.That(near, Is.GreaterThan(0.9 * all));
        }

        [Test]
        public void TwoCabins_StandApart()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                List<AFrameCabin> all = All(seed, On());
                for (int i = 0; i < all.Count; i++)
                {
                    for (int k = 0; k < all.Count; k++)
                    {
                        if (i == k || Math.Abs(all[i].X - all[k].X) > 30 || Math.Abs(all[i].Z - all[k].Z) > 30) continue;
                        double[] corners = all[k].Outline();
                        for (int n = 0; n < corners.Length; n += 2) Assert.That(all[i].Distance(corners[n], corners[n + 1]), Is.GreaterThan(1.5), At(seed, all[i]) + " and the next");
                    }
                }
            }
        }

        [Test]
        public void EveryOtherLayout_IsTheSameWithAFramesAndWithout()
        {
            ulong Everything(int seed, TerrainFeatureSettings s)
            {
                ulong h = 14695981039346656037UL;
                for (double z = 40 + seed; z < End; z += 83)
                {
                    for (double x = -640 + seed; x < 640; x += 91)
                    {
                        ulong bits = (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) ? 1u : 0) | (StructureLayout.IsReserved(seed, s, x, z) ? 2u : 0)
                            | (TownLayout.IsReserved(seed, s, x, z) ? 4u : 0) | (LiftLayout.IsReserved(seed, s, x, z) ? 8u : 0)
                            | (SlalomLayout.IsReserved(seed, s, x, z) ? 16u : 0) | (SectionLayouts.IsReserved(seed, s, x, z) ? 32u : 0)
                            | (RailLineLayout.IsReserved(seed, s, x, z) ? 64u : 0) | (RunLayout.IsOnRun(seed, s, x, z) ? 128u : 0);
                        h = (h ^ bits) * 1099511628211UL;
                        h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(TerrainFeatures.HeightOffset(seed, s, x, z))) * 1099511628211UL;
                    }
                }
                return h;
            }

            const int seeds = 20;
            var before = new ulong[seeds];
            for (int seed = 0; seed < seeds; seed++) before[seed] = Everything(seed + 1, Off());
            for (int seed = 0; seed < seeds; seed++)
            {
                All(seed + 1, On());
                Assert.That(Everything(seed + 1, On()), Is.EqualTo(before[seed]), "seed " + (seed + 1));
            }
        }

        [Test]
        public void TheTerrain_KeepsThingsOffACabin()
        {
            var s = On();
            foreach (AFrameCabin c in All(3, s))
            {
                foreach (var (x, z) in Ground(c, 1))
                {
                    Assert.That(TerrainFeatures.IsReserved(3, s, x, z), Is.True, At(3, in c));
                    Assert.That(TerrainFeatures.IsReservedApartFromWalls(3, s, x, z), Is.True, At(3, in c));
                    Assert.That(TerrainFeatures.BlocksPark(3, s, x, z), Is.True, At(3, in c));
                }
                c.At(0, 0.5 * c.Length + c.Deck + AFrameCabin.Steps + 8, out double aheadX, out double aheadZ);
                Assert.That(TerrainFeatures.IsReserved(3, s, aheadX, aheadZ), Is.True, "a tree could hide its glass");
                Assert.That(AFrameLayout.Blocks(3, s, aheadX, aheadZ, 1), Is.False, "but a rider may stand there");
                Assert.That(AFrameLayout.Blocks(3, s, c.X, c.Z, 0), Is.True);
                double[] landing = { c.X - 3, c.Z - 40, c.X + 3, c.Z - 40, c.X + 8, c.Z + 20, c.X - 8, c.Z + 20 };
                Assert.That(AFrameLayout.Meets(3, s, landing, 0), Is.True);
            }
        }

        [Test]
        public void TheWayRound_LeadsPastEveryCabin()
        {
            var s = On();
            // The last three have two cabins close behind each other, where one used to turn back and forth between them
            foreach (int seed in new[] { 1, 2, 3, 4, 9, 10, 12 })
            {
                foreach (AFrameCabin c in All(seed, s))
                {
                    if (Math.Abs(c.X) > Side - 100) continue;
                    foreach (double way in new[] { 0.0, 0.6, -0.6, Math.PI })
                    {
                        // Something that runs straight for where it is told to, half a metre at a time
                        double dx = Math.Sin(way), dz = Math.Cos(way), x = c.X - 30 * dx + 2, z = c.Z - 30 * dz, toX = c.X + 30 * dx, toZ = c.Z + 30 * dz;
                        if (AFrameLayout.Blocks(seed, s, x, z, 3) || AFrameLayout.Blocks(seed, s, toX, toZ, 3)) continue;
                        int n = 0;
                        for (; n < 400; n++)
                        {
                            double left = Math.Sqrt((toX - x) * (toX - x) + (toZ - z) * (toZ - z));
                            if (left < 1) break;
                            AFrameLayout.TryWayRound(seed, s, x, z, toX, toZ, out double wayX, out double wayZ);
                            double far = Math.Max(0.5, Math.Sqrt((wayX - x) * (wayX - x) + (wayZ - z) * (wayZ - z)));
                            x += 0.5 * (wayX - x) / far;
                            z += 0.5 * (wayZ - z) / far;
                            Assert.That(AFrameLayout.Blocks(seed, s, x, z, 0), Is.False, At(seed, in c) + ": through it on the way " + way);
                        }
                        Assert.That(n, Is.LessThan(400), At(seed, in c) + ": stuck on the way " + way);
                    }
                }
            }
            Assert.That(AFrameLayout.TryWayRound(1, Off(), 0, 0, 40, 200, out double sameX, out double sameZ), Is.False);
            Assert.That(sameX == 40 && sameZ == 200, "and then the place asked for comes back");
        }

        [Test]
        public void ChunkByChunk_InAnyOrderAndOnAnyThread_TheSameCabinsComeOut()
        {
            List<AFrameCabin> whole = All(77, On());
            Assert.That(whole.Count, Is.GreaterThan(40));
            All(78, On());
            var parts = new List<AFrameCabin>();
            int rows = (int)Math.Ceiling(End / 256);
            Parallel.For(0, rows * 8, n =>
            {
                var chunk = new List<AFrameCabin>();
                double x = -Side + n % 8 * 256, z = (rows - 1 - n / 8) * 256;
                AFrameLayout.InRect(77, new TerrainFeatureSettings(), x, z, x + 256, Math.Min(End, z + 256), chunk);
                lock (parts) parts.AddRange(chunk);
            });
            whole.Sort((a, b) => a.Z.CompareTo(b.Z));
            parts.Sort((a, b) => a.Z.CompareTo(b.Z));
            Assert.That(parts, Is.EqualTo(whole));
        }

        [Test]
        public void SwitchedOff_OrAskedForOddPlaces_ThereAreNone()
        {
            foreach (TerrainFeatureSettings s in new[] { Off(), new TerrainFeatureSettings { Enabled = false }, null })
            {
                Assert.That(All(3, s), Is.Empty);
                Assert.That(AFrameLayout.Blocks(3, s, -41, 70, 20), Is.False);
                Assert.That(AFrameLayout.Meets(3, s, new double[] { -60, 40, 60, 40, 60, 200, -60, 200 }, 0), Is.False);
            }
            foreach (double a in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 1e9, -1e9 })
            {
                Assert.That(AFrameLayout.Blocks(1, On(), a, 100, 4), Is.False);
                Assert.That(AFrameLayout.Blocks(1, On(), 0, a, 4), Is.False);
                Assert.That(AFrameLayout.Meets(1, On(), new[] { a, 0, 1, 0, 1, 1 }, 1), Is.False);
                Assert.That(AFrameLayout.TryWayRound(1, On(), a, 0, 1, 1, out _, out _), Is.False);
            }
            AFrameLayout.InRect(1, On(), double.NaN, 0, 1, 1, new List<AFrameCabin>());
            AFrameLayout.InRect(1, On(), 0, 0, 1, 1, null);
        }
    }
}
