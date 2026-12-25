using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where the crags stand: off everything else on the mountain, apart from each other, and changing nothing that was there before them.</summary>
    [TestFixture]
    public class CragLayoutTests
    {
        private const double Side = 1024;
        private static readonly double End = CourseMap.CycleStart(1);
        private static readonly int Styles = Enum.GetValues(typeof(CragStyle)).Length;

        private static TerrainFeatureSettings On() => new TerrainFeatureSettings();
        private static TerrainFeatureSettings Off() => new TerrainFeatureSettings { Crags = false };

        private static List<Crag> All(int seed, TerrainFeatureSettings s)
        {
            var found = new List<Crag>();
            CragLayout.InRect(seed, s, -Side, 0, Side, End, found);
            return found;
        }

        // How far down it a crag comes to its full width
        private static double Widest(in Crag c) => c.Shoulder + 0.1;

        [Test]
        public void EveryPlaceHasItsCrags()
        {
            var s = On();
            var counts = new int[8];
            const int seeds = 8;
            for (int seed = 1; seed <= seeds; seed++)
            {
                foreach (Crag c in All(seed, s)) counts[(int)c.Place]++;
            }

            // Crags a chunk, over the length each place has
            double[] lengths = { CragLayout.MountainEnd - CragLayout.FirstZ, CourseMap.LengthOf(CourseSection.Glacier), CourseMap.LengthOf(CourseSection.Boulders),
                CourseMap.LengthOf(CourseSection.Moguls), CourseMap.LengthOf(CourseSection.TrickPark), CourseMap.LengthOf(CourseSection.Lodge),
                CourseMap.LengthOf(CourseSection.TreeLine), CourseMap.LengthOf(CourseSection.Lake) };
            for (int k = 0; k < counts.Length; k++)
            {
                double each = counts[k] / (seeds * lengths[k] * 2 * Side / 65536);
                Assert.That(each, Is.InRange(k == (int)CragPlace.TreeLine ? 0.25 : 0.4, 2.4), (CragPlace)k + ": " + each.ToString("F2") + " crags a chunk");
            }
        }

        [Test]
        public void EveryPlace_HasTheStylesItShould()
        {
            // What was placed, not what was rolled: a pair finds room less often than a needle
            var seen = new Dictionary<string, int[]>();
            for (int seed = 1; seed <= 10; seed++)
            {
                foreach (Crag c in All(seed, On()))
                {
                    string where = c.Place + (c.Place != CragPlace.Mountain ? "" : c.Z < 2000 ? " low" : c.Z < 5000 ? " middle" : " high");
                    if (!seen.TryGetValue(where, out int[] n)) seen[where] = n = new int[Styles];
                    n[(int)c.Style]++;
                    double[] shares = CragMix.Shares(c.Place, c.Z);
                    bool instead = false;       // the little ridge where a pair, or a ridden rock and its landing, had no room
                    for (int k = 0; k < Styles; k++) instead |= c.Style == CragStyle.Ridge && shares[k] > 0 && (CragMix.IsPair((CragStyle)k) || CragMix.IsRidden((CragStyle)k));
                    bool gateway = c.Place == CragPlace.Lake && c.Style == CragStyle.Arch;
                    Assert.That(shares[(int)c.Style] > 0 || instead || gateway, c.Style + " in " + where);
                }
            }
            Assert.That(seen.Count, Is.EqualTo(10));
            foreach (KeyValuePair<string, int[]> place in seen)
            {
                TestContext.WriteLine(place.Key + ": " + string.Join(" ", place.Value));
                CragPlace kind = (CragPlace)Enum.Parse(typeof(CragPlace), place.Key.Split(' ')[0]);
                double[] shares = CragMix.Shares(kind, place.Key.EndsWith("low") ? 1000 : place.Key.EndsWith("middle") ? 3000 : 7000);
                int all = 0;
                foreach (int n in place.Value) all += n;
                for (int k = 0; k < Styles; k++)
                {
                    if (shares[k] > 0) Assert.That((double)place.Value[k] / all, Is.GreaterThan(0.35 * shares[k]), (CragStyle)k + " in " + place.Key);
                }
            }
        }

        [Test]
        public void TheShares_AddUp_AndEveryRollPicksOne()
        {
            foreach (CragPlace place in Enum.GetValues(typeof(CragPlace)))
            {
                foreach (double z in new[] { 1000.0, 3000, 7000 })
                {
                    double sum = 0;
                    foreach (double share in CragMix.Shares(place, z)) sum += share;
                    Assert.That(sum, Is.EqualTo(1).Within(1e-9), place + " at " + z);
                    for (double roll = 0; roll < 1; roll += 0.01) Assert.That(CragMix.Shares(place, z)[(int)CragMix.Pick(place, z, roll)], Is.GreaterThan(0));
                    Assert.That(CragMix.Shares(place, z)[(int)CragMix.Pick(place, z, 0.9999999999999)], Is.GreaterThan(0));
                    if (place != CragPlace.Lake) Assert.That(CragMix.Chance(place, z), Is.InRange(0.1, CragMix.MostChance));
                }
            }
        }

        [Test]
        public void EveryWayThrough_IsWide_FreeAndNobodyElses()
        {
            var s = On();
            int pairs = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                foreach (Crag c in All(seed, s))
                {
                    if (c.Legs == 1)
                    {
                        Assert.That(c.GapHalf, Is.Zero);
                        Assert.That(c.InGap(c.X, c.Z + 5, 4), Is.False);
                        continue;
                    }
                    pairs++;
                    string at = "seed " + seed + ": " + c.Style + " at " + c.X.ToString("F0") + ", " + c.Z.ToString("F0");
                    Assert.That(2 * c.GapHalf, Is.GreaterThanOrEqualTo(c.Style == CragStyle.Split ? 9 : 13), at);
                    for (double u = -10; u <= c.Length + 10; u += 2)
                    {
                        for (double x = -c.GapHalf + 0.6; x <= c.GapHalf - 0.5; x += 1)
                        {
                            Assert.That(CragLayout.Blocks(seed, s, c.X + x, c.Z + u, 0.5), Is.False, at + ": rock in the way");
                            if (u <= 0 || u >= c.Length) continue;
                            Assert.That(CragLayout.BlocksWithGap(seed, s, c.X + x, c.Z + u, 0), Is.True, at);
                            Assert.That(TerrainFeatures.IsReserved(seed, s, c.X + x, c.Z + u), Is.True, at + ": a tree could stand in the way");
                            Assert.That(TerrainFeatures.BlocksPark(seed, s, c.X + x, c.Z + u), Is.True, at);
                        }
                    }

                    // The snow in it runs down the hill all the way: no drop, no lip
                    for (double u = -10; u < c.Length + 10; u += 2)
                    {
                        double fall = TerrainFeatures.HeightOffset(seed, s, c.X, c.Z + u) - CourseMap.Drop(c.Z + u) - TerrainFeatures.HeightOffset(seed, s, c.X, c.Z + u + 2) + CourseMap.Drop(c.Z + u + 2);
                        Assert.That(fall, Is.InRange(-0.6, 2.4), at + " at " + u);
                    }
                    double[] through = { c.X - 1, c.Z + 5, c.X + 1, c.Z + 5, c.X + 1, c.Z + 15, c.X - 1, c.Z + 15 };
                    Assert.That(c.Meets(through, 0), Is.True, "no landing in the way through");
                }
            }
            Assert.That(pairs, Is.GreaterThan(100));
        }

        [Test]
        public void TheCoins_LeadStraightThrough_WhicheverChunkLaysThem()
        {
            var s = On();
            for (int seed = 1; seed <= 4; seed++)
            {
                var coins = new List<TerrainFeatures.TrailCoin>();
                for (double z = 0; z < End; z += 256) for (double x = -Side; x < Side; x += 256) CragLayout.CoinsInRect(seed, s, x, z, x + 256, z + 256, coins);
                int all = 0, ridden = 0;
                foreach (Crag c in All(seed, s))
                {
                    if (c.Legs < 2 && !(c.Landing > 0)) continue;
                    var mine = coins.FindAll(o => o.X == c.X && o.Z > c.Z && o.Z < c.Z + c.Length);
                    all += mine.Count;
                    if (c.Legs > 1) Assert.That(mine.Count, Is.EqualTo(CragLayout.GapCoins));
                    else
                    {
                        // Over a ledge or a slab, from where its deck begins to near its end
                        ridden++;
                        Assert.That(mine.Count, Is.EqualTo((int)Math.Ceiling((c.Length - 2) / CragDeck.CoinSpacing) - 1), c.Style + " of " + c.Length);
                    }
                    mine.Sort((a, b) => a.Z.CompareTo(b.Z));
                    double apart = c.Legs > 1 ? CragLayout.GapCoinSpacing : CragDeck.CoinSpacing;
                    for (int k = 1; k < mine.Count; k++) Assert.That(mine[k].Z - mine[k - 1].Z, Is.EqualTo(apart).Within(1e-6));
                }
                Assert.That(ridden, Is.GreaterThan(20));
                Assert.That(coins.Count, Is.EqualTo(all), "and none anywhere else");
            }
            var none = new List<TerrainFeatures.TrailCoin>();
            CragLayout.CoinsInRect(1, Off(), -Side, 0, Side, End, none);
            Assert.That(none, Is.Empty);
        }

        [Test]
        public void InTheTreeLine_TheyStandBetweenTunnels_ClearOfEveryWayDown()
        {
            var s = On();
            int found = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                foreach (Crag c in All(seed, s))
                {
                    if (c.Place != CragPlace.TreeLine) continue;
                    found++;
                    for (double u = 0; u <= c.Length; u += 2)
                    {
                        for (int k = -1; k <= 1; k++)
                        {
                            double x = c.X + k * (c.HalfWidthAt(u) + 2);
                            Assert.That(CourseMap.TryGetLane(seed, x, c.Z + u, out TreeLineLane lane), Is.True);
                            Assert.That(lane.Kind == TreeLineLaneKind.Tunnel && Math.Abs(x - lane.CentreX) > lane.HalfWidth, "seed " + seed + ": in the way of the " + lane.Kind + " at " + c.X + ", " + (c.Z + u));
                        }
                    }
                }
            }
            Assert.That(found, Is.GreaterThan(80));
        }

        [Test]
        public void ASeam_HasATunnelOnEachSide_AndNoWayDownNearer()
        {
            int seams = 0, no = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                double start = CourseMap.SectionStart(CourseSection.TreeLine, 0), end = CourseMap.SectionEnd(CourseSection.TreeLine, 0);
                for (double z = start + 3; z < end; z += 23)
                {
                    for (double x = -500; x <= 500; x += 31)
                    {
                        if (!CourseMap.TryGetSeam(seed, x, z, 30, out int module, out double seamX))
                        {
                            no++;
                            continue;
                        }
                        seams++;
                        Assert.That(Math.Abs(seamX - x), Is.LessThanOrEqualTo(0.5 * CourseMap.TreeModuleWidth + 1e-6), "the nearest one");
                        for (double u = 0; u <= 30; u += 5)
                        {
                            foreach (double side in new[] { -11.0, 0, 11 })
                            {
                                Assert.That(CourseMap.TryGetLane(seed, seamX + side, z + u, out TreeLineLane lane) && lane.Kind == TreeLineLaneKind.Tunnel, "seed " + seed + " at " + seamX + ", " + (z + u));
                                Assert.That(Math.Abs(seamX + side - lane.CentreX), Is.GreaterThan(lane.HalfWidth), "in a tunnel");
                                if (side != 0) Assert.That(lane.Module, Is.EqualTo(side > 0 ? module : module - 1));
                            }
                        }
                    }
                }
                Assert.That(CourseMap.TryGetSeam(seed, 0, start - 5, 30, out _, out _), Is.False);
                Assert.That(CourseMap.TryGetSeam(seed, 0, end - 5, 30, out _, out _), Is.False);
            }
            Assert.That(seams, Is.GreaterThan(300));
            Assert.That(no, Is.GreaterThan(300));
        }

        [Test]
        public void AtTheLake_AnArchStandsOnEveryNearBank_AndNoRockOnTheIce()
        {
            var s = On();
            for (int seed = 1; seed <= 12; seed++)
            {
                int arches = 0, others = 0;
                foreach (Crag c in All(seed, s))
                {
                    if (c.Place != CragPlace.Lake) continue;
                    if (c.Style == CragStyle.Arch) arches++;
                    else others++;
                    for (double u = 0; u <= c.Length; u += 2)
                    {
                        for (int k = -1; k <= 1; k++) Assert.That(LakeLayout.IceAt(seed, c.X + k * c.Reach, c.Z + u), Is.Zero, "seed " + seed + ": on the ice");
                    }
                }
                Assert.That(arches, Is.EqualTo((int)(2 * Side / CourseMap.LodgeLanePitch)).Within(1), "seed " + seed);
                Assert.That(others, Is.GreaterThan(8), "seed " + seed);
            }
        }

        [Test]
        public void ACrag_StandsOnGroundNothingElseWants()
        {
            var s = On();
            for (int seed = 1; seed <= 12; seed++)
            {
                foreach (Crag c in All(seed, s))
                {
                    string where = "seed " + seed + ", " + c.Place + " crag at " + c.X.ToString("F0") + ", " + c.Z.ToString("F0");
                    CourseSection section = CourseMap.SectionAt(c.Z);
                    Assert.That(CourseMap.SectionAt(c.Z + c.Length), Is.EqualTo(section), where);
                    Assert.That(section, Is.Not.EqualTo(CourseSection.Town).And.Not.EqualTo(CourseSection.Couloir)
                        .And.Not.EqualTo(CourseSection.Cliffs), where);
                    if (c.Place == CragPlace.Mountain) Assert.That(c.Z, Is.GreaterThanOrEqualTo(CragLayout.FirstZ), where);

                    for (double u = 0; u <= c.Length; u += 2.5)
                    {
                        double half = c.LegOffset + c.HalfWidthAt(u) + 1;
                        for (int k = -4; k <= 4; k++)
                        {
                            double x = c.X + k * 0.25 * half, z = c.Z + u;
                            Assert.That(TerrainFeatures.IsReservedByTerrain(seed, s, x, z), Is.False, where + " is on a chute, a drop, a crevasse or a wall");
                            Assert.That(StructureLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a cabin");
                            Assert.That(LiftLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a lift");
                            Assert.That(SlalomLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a slalom");
                            Assert.That(RailLineLayout.IsReserved(seed, s, x, z), Is.False, where + " is on a long rail");
                            Assert.That(TownLayout.IsReserved(seed, s, x, z), Is.False, where + " is in town");
                            Assert.That(AFrameLayout.IsReserved(seed, s, x, z), Is.False, where + " is at an A-frame");
                            Assert.That(RunLayout.IsOnRun(seed, s, x, z), Is.False, where + " is on a run");
                            Assert.That(GlacierLayout.NearCrevasse(seed, s, x, z, 10), Is.False, where + " is at a crevasse");
                        }
                    }
                }
            }
        }

        [Test]
        public void AGroomedRun_HasOpenSnowBesideIt()
        {
            var s = On();
            for (int seed = 1; seed <= 12; seed++)
            {
                foreach (Crag c in All(seed, s))
                {
                    if (c.Place != CragPlace.Mountain) continue;
                    for (double u = 0; u <= c.Length; u += 4)
                    {
                        for (int k = -1; k <= 1; k++)
                        {
                            Assert.That(ForestLayout.NearGroomedCentre(seed, s, c.X + k * c.Reach, c.Z + u, 38), Is.False, "seed " + seed + " at " + c.X + ", " + c.Z);
                        }
                    }
                }
            }
        }

        [Test]
        public void ThePark_TheLodgeAndTheCreeks_AreLeftFree()
        {
            var s = On();
            for (int seed = 1; seed <= 20; seed++)
            {
                foreach (Crag c in All(seed, s))
                {
                    double v = c.Z - (c.Place == CragPlace.Mountain ? 0 : CourseMap.SpanAt(c.Z).Start), across = Math.Abs(c.X - CourseMap.LodgeLane(c.X)) - c.Reach;
                    if (c.Place == CragPlace.TrickPark) Assert.That(across, Is.GreaterThan(TrickParkLayout.FenceHalf(v) + 10), "seed " + seed + ": in the park");
                    if (c.Place == CragPlace.Lodge) Assert.That(across, Is.GreaterThan(LodgeLayout.Footprint + 20), "seed " + seed + ": at the lodge");
                    if (c.Place != CragPlace.Boulders) continue;
                    for (double u = 0; u <= c.Length; u += 3)
                    {
                        for (int k = -1; k <= 1; k++)
                        {
                            Assert.That(BoulderFieldLayout.Clear(seed, 0, c.X + k * c.HalfWidthAt(u), v + u, 1), Is.True, "seed " + seed + ": in a creek, on a ramp or on the logs");
                        }
                    }
                }
            }
        }

        [Test]
        public void TwoCrags_AlwaysHaveAWayBetweenThem()
        {
            var s = On();
            int near = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                List<Crag> all = All(seed, s);
                for (int i = 0; i < all.Count; i++)
                {
                    for (int k = i + 1; k < all.Count; k++)
                    {
                        Crag a = all[i], b = all[k];
                        double across = Math.Abs(a.X - b.X) - a.Reach - b.Reach;
                        double along = Math.Max(a.Z - b.Z - b.Length, b.Z - a.Z - a.Length);
                        Assert.That(Math.Max(across, along), Is.GreaterThanOrEqualTo(CragLayout.Apart - 1e-6), "seed " + seed + " at " + a.X + ", " + a.Z);
                        if (across < 40 && along < 0) near++;
                    }
                }
            }
            Assert.That(near, Is.GreaterThan(0), "none stand side by side, so nothing was checked");
        }

        [Test]
        public void ACrag_IsNarrowUphillAndNeverTooBig()
        {
            foreach (Crag c in All(5, On()))
            {
                // A ridden one is blunt, and level with the snow where it begins
                bool ridden = CragMix.IsRidden(c.Style);
                Assert.That(c.Landing > 0, Is.EqualTo(ridden));
                Assert.That(c.HalfWidthAt(0), Is.EqualTo(c.Mouth));
                Assert.That(c.HalfWidthAt(c.Length), Is.EqualTo(c.Stern));
                Assert.That(c.Mouth > 0, Is.EqualTo(ridden));
                Assert.That(c.Stern > 0, Is.EqualTo(ridden));
                if (!ridden) Assert.That(c.HalfWidthAt(10), Is.EqualTo(2.2).Within(1e-9));
                Assert.That(c.Down, Is.LessThanOrEqualTo(CragLayout.MaxDown));
                Assert.That(c.HalfWidthAt(Widest(c)), Is.EqualTo(c.HalfWidth).Within(1e-9), "its full width somewhere");
                Assert.That(c.Length, Is.LessThanOrEqualTo(CragLayout.MaxLength));
                Assert.That(c.HalfWidth, Is.LessThanOrEqualTo(CragLayout.MaxHalfWidth));
                Assert.That(c.Height, Is.LessThanOrEqualTo(CragLayout.MaxHeight));
                Assert.That(c.Reach, Is.LessThanOrEqualTo(CragLayout.MaxReach));
            }
        }

        // Everything the other layouts say over a stretch of the course, as one number
        private static ulong Everything(int seed, TerrainFeatureSettings s)
        {
            ulong h = 14695981039346656037UL;
            void Mix(ulong v) { h = (h ^ v) * 1099511628211UL; }
            void Number(double v) { Mix((ulong)BitConverter.DoubleToInt64Bits(v)); }

            var lines = new List<RailLineSpec>();
            double end = CourseMap.SectionStart(CourseSection.Lodge, 0) + 280;
            RailLineLayout.LinesInRect(seed, s, -700, 0, 700, end, lines);
            foreach (RailLineSpec line in lines)
            {
                for (int i = 0; i < line.X.Length; i++) { Number(line.X[i]); Number(line.Z[i]); }
            }
            var lifts = new List<LiftLine>();
            LiftLayout.LinesInRect(seed, s, -700, 0, 700, end, lifts);
            foreach (LiftLine lift in lifts) { Number(lift.X); Number(lift.TopZ); Number(lift.BottomZ); }
            var rocks = new List<BoulderRock>();
            double boulders = CourseMap.SectionStart(CourseSection.Boulders, 0) + 60;
            BoulderFieldLayout.RocksInRect(seed, s, -100, boulders, 100, boulders + 300, rocks);
            foreach (BoulderRock rock in rocks) { Number(rock.X); Number(rock.Z); Number(rock.Radius); }

            for (double z = 300 + seed; z < end; z += 83)
            {
                for (double x = -640 + seed; x < 640; x += 91)
                {
                    int bits = (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) ? 1 : 0) | (StructureLayout.IsReserved(seed, s, x, z) ? 2 : 0)
                        | (TownLayout.IsReserved(seed, s, x, z) ? 4 : 0) | (LiftLayout.IsReserved(seed, s, x, z) ? 8 : 0)
                        | (SlalomLayout.IsReserved(seed, s, x, z) ? 16 : 0) | (SectionLayouts.IsReserved(seed, s, x, z) ? 32 : 0)
                        | (RailLineLayout.IsReserved(seed, s, x, z) ? 64 : 0) | (RunLayout.IsOnRun(seed, s, x, z) ? 128 : 0);
                    Mix((ulong)bits);
                    Number(TerrainFeatures.HeightOffset(seed, s, x, z));
                }
            }
            return h;
        }

        [Test]
        public void EveryOtherLayout_IsTheSameWithCragsAndWithout()
        {
            // All the seeds without first: by the time a seed comes round again the layouts have forgotten it and work it out anew
            const int seeds = 50;
            var before = new ulong[seeds];
            for (int seed = 0; seed < seeds; seed++) before[seed] = Everything(seed + 1, Off());
            for (int seed = 0; seed < seeds; seed++)
            {
                All(seed + 1, On());
                Assert.That(Everything(seed + 1, On()), Is.EqualTo(before[seed]), "seed " + (seed + 1));
            }
        }

        [Test]
        public void TheTerrain_KeepsThingsOffACrag()
        {
            var s = On();
            foreach (Crag c in All(3, s))
            {
                double x = c.X + c.LegOffset + 0.5 * c.HalfWidth, z = c.Z + Widest(c);
                Assert.That(TerrainFeatures.IsReserved(3, s, x, z), Is.True, c.Place + " " + c.X + ", " + c.Z);
                Assert.That(TerrainFeatures.IsReservedApartFromWalls(3, s, x, z), Is.True, c.Place + " " + c.X + ", " + c.Z);
                Assert.That(TerrainFeatures.BlocksPark(3, s, c.X + c.Reach + 10, z), Is.True, c.Place + " " + c.X + ", " + c.Z);
                Assert.That(CragLayout.Blocks(3, s, c.X + c.LegOffset, z, 0), Is.True, c.Place + " " + c.X + ", " + c.Z);
                Assert.That(CragLayout.Blocks(3, s, c.X + c.Reach + 0.5, z, 0), Is.False);
                Assert.That(CragLayout.Blocks(3, s, c.X + c.Reach + 0.5, z, 1), Is.True, c.Place + " " + c.X + ", " + c.Z);
            }
        }

        [Test]
        public void Blocks_FindsEveryCragWhicheverCellTheSpotIsIn()
        {
            var s = On();
            List<Crag> all = All(9, s);
            var dice = new Random(4);
            int on = 0;
            for (int n = 0; n < 20000; n++)
            {
                Crag c = all[dice.Next(all.Count)];
                double x = c.X + (dice.NextDouble() - 0.5) * 80, z = c.Z - 20 + dice.NextDouble() * (c.Length + 40), margin = dice.NextDouble() * 12;
                if (Math.Abs(x) > Side - 80 || z > End - 200) continue;
                bool expected = false;
                foreach (Crag k in all) expected |= k.Covers(x, z, margin);
                expected |= GreatRockLayout.Blocks(9, s, x, z, margin);
                Assert.That(CragLayout.Blocks(9, s, x, z, margin), Is.EqualTo(expected), x + ", " + z);
                if (expected) on++;
            }
            Assert.That(on, Is.GreaterThan(2000));
        }

        [Test]
        public void Covers_NeverMissesGroundWithinItsMargin()
        {
            var c = new Crag { X = 10, Z = 1000, Length = 44, HalfWidth = 7.2, Height = 14 };
            var dice = new Random(7);
            for (int n = 0; n < 20000; n++)
            {
                double u = dice.NextDouble() * c.Length, margin = dice.NextDouble() * 10, way = dice.NextDouble() * 2 * Math.PI, far = margin * dice.NextDouble();
                double x = c.X + (dice.NextDouble() * 2 - 1) * c.HalfWidthAt(u) + far * Math.Cos(way), z = c.Z + u + far * Math.Sin(way);
                Assert.That(c.Covers(x, z, margin), Is.True, "u " + u + ", margin " + margin);
            }
        }

        [Test]
        public void Meets_IsTrueForALandingACragStandsIn()
        {
            var s = On();
            foreach (Crag c in All(6, s))
            {
                double z = c.Z + Widest(c);
                double[] fan = { c.X - 2, z - 60, c.X + 2, z - 60, c.X + 30, z + 60, c.X - 30, z + 60 };
                double[] beside = { c.X + c.Reach + 4, z - 6, c.X + c.Reach + 8, z - 6, c.X + c.Reach + 8, z + 6, c.X + c.Reach + 4, z + 6 };
                Assert.That(CragLayout.Meets(6, s, fan, 0), Is.True);
                Assert.That(c.Meets(beside, 3), Is.False);
                Assert.That(c.Meets(beside, 5), Is.True);
                Array.Reverse(beside);      // the same strip the other way round, x and z swapped back below
                for (int k = 0; k < beside.Length; k += 2) (beside[k], beside[k + 1]) = (beside[k + 1], beside[k]);
                Assert.That(c.Meets(beside, 3), Is.False);
                Assert.That(c.Meets(beside, 5), Is.True);
            }
        }

        [Test]
        public void TheWayRound_LeadsPastEveryCragAndNeverThroughOne()
        {
            var s = On();
            int round = 0;
            for (int seed = 1; seed <= 4; seed++)
            {
                foreach (Crag c in All(seed, s))
                {
                    if (Math.Abs(c.X) > Side - 100) continue;
                    double leg = c.LegOffset;       // straight at the rock: for a pair, at the leg on the right
                    foreach (double start in new[] { leg - 6, leg, leg + 5 })
                    {
                        // Something that runs straight for where it is told to, half a metre at a time
                        double x = c.X + start, z = c.Z - 40, toX = c.X + leg - (start - leg) * 0.5, toZ = c.Z + c.Length + 50;
                        if (CragLayout.Blocks(seed, s, x, z, 1) || CragLayout.Blocks(seed, s, toX, toZ, 1)) continue;
                        for (int n = 0; n < 600 && z < toZ - 2; n++)
                        {
                            if (CragLayout.TryWayRound(seed, s, x, z, toX, toZ, out double wayX, out double wayZ)) round++;
                            double far = Math.Sqrt((wayX - x) * (wayX - x) + (wayZ - z) * (wayZ - z));
                            x += 0.5 * (wayX - x) / far;
                            z += 0.5 * (wayZ - z) / far;
                            Assert.That(CragLayout.Blocks(seed, s, x, z, 0), Is.False, "seed " + seed + ": in the crag at " + c.X + ", " + c.Z + ", " + (z - c.Z) + " m down it");
                        }
                        Assert.That(z, Is.GreaterThan(toZ - 3), "seed " + seed + ": stuck at the crag at " + c.X + ", " + c.Z);
                    }
                }
            }
            Assert.That(round, Is.GreaterThan(1000));
            Assert.That(CragLayout.TryWayRound(1, s, 0, 5000, 0, 4000, out double upX, out double upZ), Is.False, "up the hill");
            Assert.That(upX == 0 && upZ == 4000, "and then the place asked for comes back");
            Assert.That(CragLayout.TryWayRound(1, new TerrainFeatureSettings { Crags = false, GreatRocks = false }, 0, 5000, 0, 6000, out _, out _), Is.False);
        }

        [Test]
        public void Boulders_AreLeftOutWhereACragStands()
        {
            var s = On();
            double start = CourseMap.SectionStart(CourseSection.Boulders, 0);
            int gone = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var before = new List<BoulderRock>();
                BoulderFieldLayout.RocksInRect(seed, s, -Side, start, Side, start + CourseMap.BouldersLength, before);
                var after = new List<BoulderRock>(before);
                CragLayout.ClearRocks(seed, s, after);
                gone += before.Count - after.Count;
                foreach (Crag c in All(seed, s))
                {
                    foreach (BoulderRock rock in after) Assert.That(c.Covers(rock.X, rock.Z, rock.Radius + CragLayout.RockGap) || c.OnRide(rock.X, rock.Z, rock.Radius), Is.False);
                }

                var untouched = new List<BoulderRock>(before);
                CragLayout.ClearRocks(seed, Off(), untouched);
                Assert.That(untouched.Count, Is.EqualTo(before.Count));
            }
            Assert.That(gone, Is.GreaterThan(20));
        }

        [Test]
        public void ChunkByChunk_InAnyOrderAndOnAnyThread_TheSameCragsComeOut()
        {
            var s = On();
            var whole = new List<Crag>();
            CragLayout.InRect(77, s, -640, 4992, 640, 8832, whole);
            Assert.That(whole.Count, Is.GreaterThan(20));

            // Another seed's memory between, and the chunks from the bottom up on several threads
            All(78, s);
            var parts = new List<Crag>();
            Parallel.For(0, 15 * 5, n =>
            {
                var chunk = new List<Crag>();
                double x = -640 + n % 5 * 256, z = 8576 - n / 5 * 256;
                CragLayout.InRect(77, new TerrainFeatureSettings(), x, z, x + 256, z + 256, chunk);
                lock (parts) parts.AddRange(chunk);
            });

            whole.Sort((a, b) => a.Z.CompareTo(b.Z));
            parts.Sort((a, b) => a.Z.CompareTo(b.Z));
            Assert.That(parts.Count, Is.EqualTo(whole.Count));
            for (int i = 0; i < parts.Count; i++) Assert.That(parts[i], Is.EqualTo(whole[i]));
        }

        [Test]
        public void SwitchedOff_ThereAreNone()
        {
            var switched = new[] { Off(), new TerrainFeatureSettings { Enabled = false }, null };
            foreach (TerrainFeatureSettings s in switched)
            {
                Assert.That(All(3, s), Is.Empty);
                Assert.That(CragLayout.TryGet(3, s, 0, 40, out _), Is.False);
                foreach (Crag c in All(3, On())) Assert.That(CragLayout.Blocks(3, s, c.X, c.Z + 10, 5), Is.False);
            }

            // Without the course's sections the mountain has its crags and nothing below it has
            foreach (Crag c in All(3, new TerrainFeatureSettings { Sections = false })) Assert.That(c.Place, Is.EqualTo(CragPlace.Mountain));
        }

        [Test]
        public void OddPlaces_AreAnsweredQuietly()
        {
            var s = On();
            double[] odd = { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 1e9, -1e9 };
            foreach (double a in odd)
            {
                Assert.That(CragLayout.Blocks(1, s, a, 5000, 4), Is.False);
                Assert.That(CragLayout.Blocks(1, s, 0, a, 4), Is.False);
                Assert.That(CragLayout.Meets(1, s, new[] { a, 0, 1, 0, 1, 1 }, 1), Is.False);
            }
            Assert.That(CragLayout.Meets(1, s, null, 1), Is.False);
            CragLayout.InRect(1, s, double.NaN, 0, 1, 1, new List<Crag>());
            CragLayout.InRect(1, s, 0, 0, 1, 1, null);
        }
    }
}
