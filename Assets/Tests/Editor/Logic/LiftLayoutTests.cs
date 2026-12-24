using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the chairlifts and gondolas stand: the same every time, beside groomed runs or
    /// climbing from the towns, on clear ground, short of the lodges, with their kickers under the
    /// up cable, often enough for a run rider to meet them, and kept clear by the keep-off calls.
    /// </summary>
    [TestFixture]
    public class LiftLayoutTests
    {
        private static readonly int[] Seeds = { 42, 7, 1234 };
        private const int TrackSpan = 40;
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        // Every chairlift on tracks -TrackSpan..TrackSpan-1, each once
        private static List<LiftLine> Chairs(int seed, int tracks = TrackSpan)
        {
            var lines = new List<LiftLine>();
            for (int t = -tracks; t < tracks; t++)
            {
                LiftLine last = null;
                for (int g = LiftLayout.FirstSegment; g <= LiftLayout.LastSegment; g++)
                {
                    if (!LiftLayout.TryGetChairlift(seed, Settings, t, g, out LiftLine line) || ReferenceEquals(line, last)) continue;
                    last = line;
                    lines.Add(line);
                }
            }
            return lines;
        }

        private static List<LiftLine> Gondolas(int seed, int cycles = 3)
        {
            var lines = new List<LiftLine>();
            for (int c = 0; c < cycles; c++)
            {
                for (int t = -TrackSpan; t < TrackSpan; t++)
                {
                    if (LiftLayout.TryGetGondola(seed, Settings, t, c, out LiftLine line)) lines.Add(line);
                }
            }
            return lines;
        }

        private static bool Clear(int seed, bool town, double x, double z)
        {
            return !TerrainFeatures.IsReservedByTerrain(seed, Settings, x, z) && !StructureLayout.IsReserved(seed, Settings, x, z)
                && (!town || !TownLayout.IsReserved(seed, Settings, x, z));
        }

        private static string Name(LiftLine line) => $"{line.Kind} track {line.Track} key {line.Key} z {line.TopZ:F0}-{line.BottomZ:F0}";

        [Test]
        public void Salts_StayInTheLiftBlock()
        {
            int[] salts =
            {
                LiftLayout.SaltChairOn, LiftLayout.SaltChairSide, LiftLayout.SaltTowerJitter, LiftLayout.SaltKicker,
                LiftLayout.SaltCarrierPhase, LiftLayout.SaltGondolaOn, LiftLayout.SaltGondolaSide, LiftLayout.SaltLook,
                LiftLayout.SaltChairCut
            };
            Assert.AreEqual(salts.Length, salts.Distinct().Count());
            foreach (int salt in salts) Assert.That(salt, Is.InRange(200, 209));
        }

        [Test]
        public void Chairlifts_AreDeterministic_AndSharedAcrossTheirPiece()
        {
            List<LiftLine> lines = Chairs(42);
            Assert.Greater(lines.Count, 20);
            foreach (LiftLine line in lines)
            {
                int g0 = RunLayout.SegmentOf(line.TopZ), g1 = RunLayout.SegmentOf(line.BottomZ);
                for (int g = g0; g <= g1; g++)
                {
                    Assert.IsTrue(LiftLayout.TryGetChairlift(42, Settings, line.Track, g, out LiftLine again), Name(line));
                    Assert.AreSame(line, again, Name(line));
                }
            }

            // Two other seeds push this one's memo out: it is built again, alike
            Chairs(7, 4);
            Chairs(1234, 4);
            List<LiftLine> rebuilt = Chairs(42);
            Assert.AreEqual(lines.Count, rebuilt.Count);
            for (int i = 0; i < lines.Count; i++)
            {
                Assert.AreNotSame(lines[i], rebuilt[i]);
                Assert.AreEqual(lines[i].X, rebuilt[i].X);
                Assert.AreEqual(lines[i].Side, rebuilt[i].Side);
                CollectionAssert.AreEqual(lines[i].SupportZ.ToArray(), rebuilt[i].SupportZ.ToArray());
                CollectionAssert.AreEqual(lines[i].KickerSpans.ToArray(), rebuilt[i].KickerSpans.ToArray());
                Assert.AreEqual(lines[i].CarrierPhase, rebuilt[i].CarrierPhase);
                Assert.AreEqual(lines[i].Look, rebuilt[i].Look);
            }
        }

        [Test]
        public void Chairlifts_StandBesideTheRuns_InTheMountainStretch()
        {
            foreach (int seed in Seeds)
            {
                foreach (LiftLine line in Chairs(seed))
                {
                    string name = Name(line);
                    Assert.AreEqual(LiftKind.Chairlift, line.Kind);
                    Assert.GreaterOrEqual(line.TopZ, LiftLayout.FirstSegment * RunLayout.SegmentLength + LiftLayout.TerminalInset, name);
                    Assert.LessOrEqual(line.BottomZ, (LiftLayout.LastSegment + 1) * RunLayout.SegmentLength - LiftLayout.TerminalInset, name);
                    Assert.GreaterOrEqual(line.BottomZ - line.TopZ, LiftLayout.MinChairLength, name);
                    Assert.LessOrEqual(line.Length, LiftLayout.MaxSegments * RunLayout.SegmentLength, name);
                    for (double z = line.TopZ; z <= line.BottomZ; z += 12)
                    {
                        // The masts stand clear of the open snow of any run, and of a tree run's corridor
                        Assert.IsFalse(RunLayout.IsOnRun(seed, Settings, line.X, z), name + " at " + z);
                    }

                    double off = line.X - RunLayout.BaseX(line.Track);
                    Assert.That(Math.Abs(off), Is.EqualTo(LiftLayout.LineOffset).Within(1e-9).Or.EqualTo(LiftLayout.FarLineOffset).Within(1e-9), name);
                    Assert.AreEqual(Math.Sign(off), line.Side, name);
                    Assert.That(line.Look, Is.InRange(0, 3));
                    Assert.That(line.CarrierPhase, Is.InRange(0.0, 1.0));
                }
            }
        }

        [Test]
        public void Supports_AreSeatedOnClearGround_WithSpansInRange()
        {
            foreach (int seed in Seeds)
            {
                foreach (LiftLine line in Chairs(seed).Concat(Gondolas(seed)))
                {
                    bool chair = line.Kind == LiftKind.Chairlift;
                    double minSpan = chair ? LiftLayout.MinChairSpan : LiftLayout.MinGondolaSpan;
                    double maxSpan = chair ? LiftLayout.MaxChairSpan : LiftLayout.MaxGondolaSpan;
                    string name = Name(line);
                    Assert.GreaterOrEqual(line.SupportZ.Count, 3, name);
                    for (int i = 0; i < line.SupportZ.Count; i++)
                    {
                        if (i > 0)
                        {
                            double span = line.SupportZ[i] - line.SupportZ[i - 1];
                            Assert.That(span, Is.InRange(minSpan, maxSpan), name);
                        }

                        bool terminal = i == 0 || i == line.SupportZ.Count - 1;
                        double r = terminal ? LiftLayout.PadCheck : LiftLayout.TowerCheck;

                        // A gondola's bottom station may stand in its town's station lot, which the town keeps for it
                        bool lotBottom = !chair && i == line.SupportZ.Count - 1 && InLot(seed, line, out _, out _);
                        for (int a = -1; a <= 1; a++)
                        {
                            for (int b = -1; b <= 1; b++)
                            {
                                Assert.IsTrue(Clear(seed, !chair && !lotBottom, line.X + a * r, line.SupportZ[i] + b * r), $"{name} support {i}");
                            }
                        }
                    }
                }
            }
        }

        // A gondola's key is its town cycle; its bottom stands in the station lot when the town has one for any of its tries
        private static bool InLot(int seed, LiftLine gondola, out double lotZ, out double lotHalfZ)
        {
            lotZ = lotHalfZ = 0;
            double[] offsets = { LiftLayout.GondolaNearOffset, -LiftLayout.GondolaNearOffset, LiftLayout.GondolaFarOffset, -LiftLayout.GondolaFarOffset };
            foreach (double offset in offsets)
            {
                double near = RunLayout.BaseX(gondola.Track) + offset;
                if (TownLayout.TryGetStationLot(seed, gondola.Key, near, out double x, out lotZ, out _, out lotHalfZ) && x == gondola.X) return true;
            }
            return false;
        }

        [Test]
        public void NearLines_StopShortOfLodgesOnTheirSide()
        {
            int checkedLines = 0;
            foreach (int seed in Seeds)
            {
                foreach (LiftLine line in Chairs(seed))
                {
                    if (Math.Abs(Math.Abs(line.X - RunLayout.BaseX(line.Track)) - LiftLayout.LineOffset) > 1e-9) continue;
                    checkedLines++;
                    int c0 = (int)Math.Floor((line.TopZ - 100) / StructureLayout.LodgeCellLength);
                    int c1 = (int)Math.Floor((line.BottomZ + 100) / StructureLayout.LodgeCellLength);
                    for (int c = c0; c <= c1; c++)
                    {
                        if (!StructureLayout.TryGetLodge(seed, Settings, line.Track, c, out Structure lodge) || lodge.Side != line.Side) continue;
                        double keep = StructureLayout.LodgeHalfAlong + LiftLayout.LodgeKeep;
                        Assert.IsTrue(lodge.Z + keep <= line.TopZ || lodge.Z - keep >= line.BottomZ, $"{Name(line)} lodge at {lodge.Z:F0}");
                    }
                }
            }
            Assert.Greater(checkedLines, 30);
        }

        [Test]
        public void Kickers_SitUnderTheUpCable_WithClearFootprints()
        {
            int kickers = 0;
            foreach (int seed in Seeds)
            {
                foreach (LiftLine line in Chairs(seed).Concat(Gondolas(seed)))
                {
                    string name = Name(line);
                    Assert.AreEqual(line.UpCableX, line.KickerX, name);
                    Assert.AreEqual(line.X + line.Side * line.Gauge, line.UpCableX, 1e-9, name);
                    Assert.AreEqual(line.X - line.Side * line.Gauge, line.DownCableX, 1e-9, name);
                    Assert.LessOrEqual(line.KickerSpans.Count, LiftLayout.MaxKickers, name);

                    bool town = line.Kind == LiftKind.Gondola;
                    double half = line.KickerBodyHalf + LiftLayout.KickerMargin;
                    int previous = -1;
                    foreach (int span in line.KickerSpans)
                    {
                        kickers++;
                        Assert.Greater(span, previous, name);
                        Assert.AreEqual(0, span % LiftLayout.KickerEvery, name);
                        Assert.LessOrEqual(span, line.Spans - 2, name);
                        previous = span;

                        double lip = line.KickerLipZ(span);
                        for (double z = lip - line.KickerZLip - LiftLayout.KickerRunUp; z <= lip + LiftLayout.KickerLandKeep; z += 4)
                        {
                            for (int k = -1; k <= 1; k++)
                            {
                                double x = line.KickerX + k * half;
                                Assert.IsTrue(Clear(seed, town, x, z), $"{name} kicker {span}");
                                Assert.IsFalse(SlalomLayout.BlocksPark(seed, Settings, x, z), $"{name} kicker {span}");
                            }
                        }
                    }
                }
            }
            Assert.Greater(kickers, 50);
        }

        [Test]
        public void Gondolas_ClimbFromEachTown()
        {
            foreach (int seed in Seeds)
            {
                for (int c = 0; c < 3; c++)
                {
                    double start = TownLayout.TownStart(c);
                    int count = 0;
                    for (int t = -TrackSpan; t < TrackSpan; t++)
                    {
                        if (!LiftLayout.TryGetGondola(seed, Settings, t, c, out LiftLine line)) continue;
                        count++;
                        string name = Name(line);
                        Assert.AreEqual(LiftKind.Gondola, line.Kind);
                        Assert.AreEqual(t, line.Track);
                        Assert.GreaterOrEqual(line.BottomZ - line.TopZ, LiftLayout.MinGondolaLength, name);

                        double off = Math.Abs(line.X - RunLayout.BaseX(t));
                        if (InLot(seed, line, out double lotZ, out double lotHalfZ))
                        {
                            Assert.LessOrEqual(Math.Abs(line.BottomZ - lotZ), lotHalfZ, name);
                        }
                        else
                        {
                            Assert.That(line.BottomZ, Is.InRange(start - LiftLayout.GondolaBaseGap - 2 * LiftLayout.TerminalStep, start - LiftLayout.GondolaBaseGap), name);
                            Assert.That(off, Is.EqualTo(LiftLayout.GondolaNearOffset).Within(1e-9).Or.EqualTo(LiftLayout.GondolaFarOffset).Within(1e-9), name);
                        }
                    }
                    Assert.Greater(count, 0, $"seed {seed} town {c}");
                }
            }
        }

        [Test]
        public void Lifts_AreLong()
        {
            var chairs = new List<double>();
            var first = new List<double>();
            foreach (int seed in Seeds)
            {
                chairs.AddRange(Chairs(seed).Select(l => l.Length));
                for (int t = -TrackSpan; t < TrackSpan; t++)
                {
                    if (LiftLayout.TryGetGondola(seed, Settings, t, 0, out LiftLine line)) first.Add(line.Length);
                    Assert.IsTrue(LiftLayout.TryGetGondola(seed, Settings, t, 1, out line), "every later town has its gondolas");
                    Assert.Greater(line.Length, 1100, Name(line));
                }
            }
            chairs.Sort();
            Assert.GreaterOrEqual(chairs[0], LiftLayout.MinChairLength);
            Assert.Greater(chairs[chairs.Count / 2], 1200, "the usual chairlift");
            Assert.Greater(chairs[chairs.Count - 1], 2200, "the longest");
            Assert.Greater(first.Average(), 1300, "the first town's gondolas");
            Assert.LessOrEqual(first.Max(), LiftLayout.FirstGondolaLength);
        }

        [Test]
        public void Stations_DoNotStandInRows()
        {
            // No 200 m of the slope has the top stations of more than two tracks in five
            foreach (int seed in Seeds)
            {
                List<double> tops = Chairs(seed, 60).Select(l => l.TopZ).ToList();
                for (double z = 768; z < 6912; z += 100) Assert.Less(tops.Count(t => t >= z && t < z + 200), 48, "seed " + seed + " at " + z);
            }
        }

        [Test]
        public void Coverage_MeetsTheRunRider()
        {
            // Chairlifts per track-km of the mountain stretch
            int lines = 0, tracks = 0;
            foreach (int seed in Seeds)
            {
                lines += Chairs(seed, 100).Count;
                tracks += 200;
            }
            double trackKm = tracks * (LiftLayout.LastSegment + 1 - LiftLayout.FirstSegment) * RunLayout.SegmentLength / 1000.0;
            Assert.That(lines / trackKm, Is.InRange(0.35, 0.5), "chairlifts per track-km");

            // A rider down a groomed run's centre: a chairlift within 200 m (across) at least 40 % of the way
            int samples = 0, near = 0;
            foreach (int seed in Seeds)
            {
                for (int t = -TrackSpan; t < TrackSpan; t++)
                {
                    for (double z = LiftLayout.FirstSegment * RunLayout.SegmentLength; z < (LiftLayout.LastSegment + 1) * RunLayout.SegmentLength; z += 20)
                    {
                        double x = RunLayout.CentreX(seed, t, z);
                        if (!RunLayout.IsOnGroomedRun(seed, Settings, x, z)) continue;
                        samples++;
                        for (int tt = t - 2; tt <= t + 2; tt++)
                        {
                            if (LiftLayout.TryGetChairlift(seed, Settings, tt, RunLayout.SegmentOf(z), out LiftLine line)
                                && z >= line.TopZ && z <= line.BottomZ && Math.Abs(x - line.X) <= 200)
                            {
                                near++;
                                break;
                            }
                        }
                    }
                }
            }
            Assert.GreaterOrEqual(near / (double)samples, 0.40, "share of a groomed run with a chairlift in sight");

            // Gondolas: most tracks beside a town have one (the first town's climb crosses more of the mountain)
            foreach (int seed in Seeds)
            {
                for (int c = 0; c < 2; c++)
                {
                    int on = 0;
                    for (int t = -100; t < 100; t++)
                    {
                        if (LiftLayout.TryGetGondola(seed, Settings, t, c, out _)) on++;
                    }
                    Assert.GreaterOrEqual(on / 200.0, c == 0 ? 0.35 : 0.7, $"seed {seed} town {c}");
                }
            }
        }

        [Test]
        public void LinesInRect_FindsEachLineOnce()
        {
            List<LiftLine> chairs = Chairs(42, 10);
            var found = new List<LiftLine>();
            double minX = RunLayout.BaseX(-10), maxX = RunLayout.BaseX(9);
            int added = LiftLayout.LinesInRect(42, Settings, minX, 0, maxX, 8000, found);
            Assert.AreEqual(found.Count, added);
            Assert.AreEqual(found.Count, found.Distinct().Count());
            foreach (LiftLine line in chairs)
            {
                if (line.X < minX || line.X > maxX) continue;
                CollectionAssert.Contains(found, line, Name(line));
            }

            // A small rectangle on a line's cut finds it
            LiftLine first = chairs[0];
            found.Clear();
            LiftLayout.LinesInRect(42, Settings, first.X - 1, first.TopZ + 50, first.X + 1, first.TopZ + 51, found);
            CollectionAssert.Contains(found, first);
        }

        [Test]
        public void IsReserved_CoversTheCutPadsAndKickers_AndNothingElse()
        {
            int kickers = 0;
            foreach (LiftLine line in Chairs(42, 12))
            {
                string name = Name(line);
                int sign = line.Side;

                // The cut, between the first two towers' kickers
                double z = 0.5 * (line.SupportZ[1] + line.SupportZ[2]);
                if (!InKicker(line, z, 10))
                {
                    Assert.IsTrue(LiftLayout.IsReserved(42, Settings, line.X + LiftLayout.CutHalfWidth - 0.2, z), name);
                    Assert.IsTrue(LiftLayout.IsReserved(42, Settings, line.X - LiftLayout.CutHalfWidth + 0.2, z), name);
                    Assert.IsFalse(LiftLayout.IsReserved(42, Settings, line.X - sign * (LiftLayout.CutHalfWidth + 0.2), z), name);
                }

                // The top pad
                double zp = line.TopZ - 5;
                Assert.IsTrue(LiftLayout.IsReserved(42, Settings, line.X - sign * (LiftLayout.PadHalf - 0.2), zp), name);
                Assert.IsFalse(LiftLayout.IsReserved(42, Settings, line.X - sign * (LiftLayout.PadHalf + 0.2), zp), name);
                Assert.IsFalse(LiftLayout.IsReserved(42, Settings, line.X, line.TopZ - LiftLayout.PadHalf - 0.2), name);
                Assert.IsTrue(LiftLayout.BlocksPark(42, Settings, line.X - sign * (LiftLayout.ParkPadHalf - 0.2), zp), name);

                // The kickers: their footprint under the up cable
                foreach (int span in line.KickerSpans)
                {
                    kickers++;
                    double lip = line.KickerLipZ(span);
                    double half = line.KickerBodyHalf + LiftLayout.KickerMargin;
                    Assert.IsTrue(LiftLayout.IsReserved(42, Settings, line.KickerX + sign * (half - 0.2), lip), name);
                    Assert.IsFalse(LiftLayout.IsReserved(42, Settings, line.KickerX + sign * (half + 0.2), lip), name);
                    Assert.IsTrue(LiftLayout.BlocksPark(42, Settings, line.KickerX + sign * (half + LiftLayout.ParkKickerGrow - 0.2), lip), name);
                    double past = lip + LiftLayout.KickerLandKeep + 0.2;
                    if (!InKicker(line, past, 0) && past < line.BottomZ - LiftLayout.PadHalf - 1)
                    {
                        Assert.IsFalse(LiftLayout.IsReserved(42, Settings, line.KickerX + sign * 8, past), name);
                    }
                }
            }
            Assert.Greater(kickers, 3);
        }

        private static bool InKicker(LiftLine line, double z, double grow)
        {
            foreach (int span in line.KickerSpans)
            {
                double lip = line.KickerLipZ(span);
                if (z >= lip - line.KickerZLip - LiftLayout.KickerRunUp - grow && z <= lip + LiftLayout.KickerLandKeep + grow) return true;
            }
            return false;
        }

        [Test]
        public void BlocksPark_CoversIsReserved()
        {
            var random = new Random(3);
            int reserved = 0;
            foreach (LiftLine line in Chairs(42, 8))
            {
                for (int i = 0; i < 400; i++)
                {
                    double x = line.X + (random.NextDouble() - 0.5) * 60;
                    double z = line.TopZ - 30 + random.NextDouble() * (line.BottomZ - line.TopZ + 60);
                    if (!LiftLayout.IsReserved(42, Settings, x, z)) continue;
                    reserved++;
                    Assert.IsTrue(LiftLayout.BlocksPark(42, Settings, x, z), $"{x:F1}, {z:F1}");
                }
            }
            Assert.Greater(reserved, 500);
        }

        [Test]
        public void Disabled_PlacesNothing()
        {
            var noLifts = new TerrainFeatureSettings { Lifts = false };
            var allOff = new TerrainFeatureSettings { Enabled = false };
            var noRuns = new TerrainFeatureSettings { Runs = false };
            var noSections = new TerrainFeatureSettings { Sections = false };
            List<LiftLine> chairs = Chairs(42, 10);
            List<LiftLine> gondolas = Gondolas(42, 1);
            Assert.Greater(chairs.Count, 0);
            Assert.Greater(gondolas.Count, 0);

            foreach (TerrainFeatureSettings s in new[] { noLifts, allOff, null })
            {
                var found = new List<LiftLine>();
                Assert.AreEqual(0, LiftLayout.LinesInRect(42, s, -3000, 0, 3000, 9000, found));
                foreach (LiftLine line in chairs.Concat(gondolas))
                {
                    Assert.IsFalse(LiftLayout.IsReserved(42, s, line.X, line.TopZ + 1));
                    Assert.IsFalse(LiftLayout.BlocksPark(42, s, line.X, line.TopZ + 1));
                }
            }
            foreach (LiftLine line in chairs)
            {
                Assert.IsFalse(LiftLayout.TryGetChairlift(42, noRuns, line.Track, RunLayout.SegmentOf(line.TopZ), out _));
                Assert.IsFalse(LiftLayout.TryGetChairlift(42, noLifts, line.Track, RunLayout.SegmentOf(line.TopZ), out _));
            }
            foreach (LiftLine line in gondolas)
            {
                Assert.IsFalse(LiftLayout.TryGetGondola(42, noSections, line.Track, line.Key, out _));
                Assert.IsFalse(LiftLayout.TryGetGondola(42, allOff, line.Track, line.Key, out _));
            }
        }

        [Test]
        public void TerrainFeatures_IsReserved_IncludesLifts()
        {
            int seen = 0;
            foreach (LiftLine line in Chairs(42, 10))
            {
                for (int i = 1; i < line.SupportZ.Count; i++)
                {
                    double z = 0.5 * (line.SupportZ[i - 1] + line.SupportZ[i]);
                    if (TerrainFeatures.IsReservedByTerrain(42, Settings, line.X, z)) continue;
                    seen++;
                    Assert.IsTrue(TerrainFeatures.IsReserved(42, Settings, line.X, z), Name(line));
                    Assert.IsTrue(TerrainFeatures.BlocksPark(42, Settings, line.X, z), Name(line));
                }
            }
            Assert.Greater(seen, 20);
        }

        [Test]
        public void NoCable_PassesOverASnowedInCabin()
        {
            var settings = new TerrainFeatureSettings();
            var lines = new List<LiftLine>();
            var cabins = new List<Structure>();
            for (int seed = 20260200; seed < 20260240; seed++)
            {
                lines.Clear();
                LiftLayout.LinesInRect(seed, settings, -900, 0, 900, CourseMap.CycleStart(1) + 360, lines);
                foreach (LiftLine line in lines)
                {
                    double half = (line.Kind == LiftKind.Chairlift ? LiftLayout.ChairGauge : LiftLayout.GondolaGauge) + StructureLayout.CabinRoofHalfWidth;
                    cabins.Clear();
                    StructureLayout.StructuresInRect(seed, settings, line.X - half, line.TopZ - 12, line.X + half, line.BottomZ, cabins);
                    foreach (Structure cabin in cabins) Assert.AreNotEqual(StructureKind.Cabin, cabin.Kind, $"seed {seed}, lift x {line.X:0}, cabin z {cabin.Z:0}");
                }
            }
        }
    }
}
