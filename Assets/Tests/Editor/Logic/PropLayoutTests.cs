using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Props;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the props stand: the same every time and in every chunk, off the ground that is
    /// someone else's (chutes, drops, crevasses, runs, ice, the spawn), a sign at the top of
    /// every run and beside every crevasse, and a few props per chunk.
    /// </summary>
    [TestFixture]
    public class PropLayoutTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private const double Chunk = 256;

        // The test mountain: seven chunks across, and down to the end of the second cycle's ice field
        private const int ColumnsEachSide = 3;
        private static readonly int Rows = CourseRows.Last(CourseSection.Glacier, 1) + 1;

        private static readonly Dictionary<int, List<PropPlan>> _mountains = new Dictionary<int, List<PropPlan>>();
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private static List<PropPlan> Mountain(int seed)
        {
            if (_mountains.TryGetValue(seed, out List<PropPlan> plans)) return plans;

            plans = new List<PropPlan>();
            for (int cz = 0; cz < Rows; cz++)
            {
                for (int cx = -ColumnsEachSide; cx <= ColumnsEachSide; cx++)
                {
                    double minX = cx * Chunk - Chunk * 0.5, minZ = cz * Chunk - Chunk * 0.5;
                    PropLayout.Plan(seed, Settings, minX, minZ, minX + Chunk, minZ + Chunk, null, null, plans);
                }
            }
            _mountains[seed] = plans;
            return plans;
        }

        private static double MinX => -ColumnsEachSide * Chunk - Chunk * 0.5;
        private static double MaxX => ColumnsEachSide * Chunk + Chunk * 0.5;
        private static double MaxZ => Rows * Chunk - Chunk * 0.5;

        private static bool IsSign(PropKind kind)
        {
            return kind == PropKind.TrailSign || kind == PropKind.WarningSign || kind == PropKind.InfoSign;
        }

        // The sections with a row of signs before them
        private static readonly CourseSection[] SignedSections =
        {
            CourseSection.Town, CourseSection.LightShow, CourseSection.Boulders, CourseSection.IceRiver, CourseSection.Lake, CourseSection.Couloir,
            CourseSection.TreeLine, CourseSection.Cliffs, CourseSection.TrickPark, CourseSection.Lodge, CourseSection.Resort, CourseSection.Moguls
        };

        // A warning of the course's sign rows (PropLayout.SectionRowZ)
        private static bool IsSectionSign(PropPlan p)
        {
            return p.Kind == PropKind.WarningSign && Array.Exists(SignedSections, section => p.Text == CourseMap.Title(section));
        }

        private static string Key(PropPlan p)
        {
            return p.Kind + "|" + p.X.ToString("R") + "|" + p.Z.ToString("R") + "|" + p.Yaw.ToString("R") + "|" + p.Variant
                + "|" + p.Count + "|" + p.Seed + "|" + p.Text;
        }

        [Test]
        public void Plan_IsTheSameEveryTime()
        {
            foreach (int seed in Seeds)
            {
                var first = new List<PropPlan>();
                var again = new List<PropPlan>();
                PropLayout.Plan(seed, Settings, -128, 2944, 128, 3200, null, null, first);
                PropLayout.Plan(seed, Settings, -128, 2944, 128, 3200, null, null, again);

                Assert.AreEqual(first.Count, again.Count);
                for (int i = 0; i < first.Count; i++) Assert.AreEqual(Key(first[i]), Key(again[i]));
            }
        }

        [Test]
        public void Plan_ChunksAgreeWithOneBigArea()
        {
            // On the mountain, and round the head of every section, where its signs are
            var places = new List<double> { -128, 1920, 4992 };
            for (int order = 0; order < CourseMap.SectionsPerCycle; order++) places.Add((CourseRows.First(CourseMap.SectionInOrder(order)) - 1.5) * Chunk);
            foreach (int seed in Seeds)
            {
                foreach (double z0 in places)
                {
                    var whole = new List<PropPlan>();
                    PropLayout.Plan(seed, Settings, -384, z0, 384, z0 + 512, null, null, whole);

                    var pieces = new List<PropPlan>();
                    for (int i = 0; i < 3; i++)
                    {
                        for (int j = 0; j < 2; j++)
                        {
                            double x = -384 + i * 256, z = z0 + j * 256;
                            PropLayout.Plan(seed, Settings, x, z, x + 256, z + 256, null, null, pieces);
                        }
                    }

                    var a = new List<string>();
                    var b = new List<string>();
                    foreach (PropPlan p in whole) a.Add(Key(p));
                    foreach (PropPlan p in pieces) b.Add(Key(p));
                    a.Sort(StringComparer.Ordinal);
                    b.Sort(StringComparer.Ordinal);
                    Assert.AreEqual(a, b, "seed " + seed + " at z " + z0 + ": each prop is built once, by the chunk it stands in");
                }
            }
        }

        [Test]
        public void ScatteredProps_KeepOffReservedGroundRunsIceAndTheSpawn()
        {
            foreach (int seed in Seeds)
            {
                foreach (PropPlan p in Mountain(seed))
                {
                    if (IsSign(p.Kind) && !(p.Kind == PropKind.InfoSign && p.Text != PropLayout.HalfpipeText && p.Text != PropLayout.BunnyHillText)) continue;

                    string what = p.Kind + " at (" + p.X.ToString("F0") + ", " + p.Z.ToString("F0") + ")";
                    Assert.GreaterOrEqual(p.Z, PropLayout.SpawnZ, what + " is past the spawn");
                    Assert.IsFalse(p.Z < PropLayout.StartLaneZ && Math.Abs(p.X) < PropLayout.StartLaneHalfWidth, what + " keeps off the start lane");
                    Assert.IsFalse(TerrainFeatures.IsReserved(seed, Settings, p.X, p.Z), what + " is on reserved ground");
                    Assert.IsFalse(RunLayout.ClearsTrees(seed, Settings, p.X, p.Z), what + " is on a run");
                    Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, Settings, p.X, p.Z), what + " is on the ice");
                }
            }
        }

        [Test]
        public void Signs_KeepOffReservedGroundAndTheRunsSnow_AndOnlyGlacierWarningsStandOnIce()
        {
            foreach (int seed in Seeds)
            {
                foreach (PropPlan p in Mountain(seed))
                {
                    string what = p.Kind + " " + p.Text + " at (" + p.X.ToString("F0") + ", " + p.Z.ToString("F0") + ")";
                    if (GlacierLayout.IceAmount(seed, Settings, p.X, p.Z) > 0)
                    {
                        Assert.AreEqual(PropKind.WarningSign, p.Kind, what + " stands on the ice");
                        Assert.That(p.Text, Is.EqualTo(PropLayout.GlacierWord).Or.EqualTo(PropLayout.CrevasseWord), what);
                    }

                    if (!IsSign(p.Kind)) continue;
                    Assert.IsTrue(PropArt.CanWrite(p.Text), what + " can be spelled");
                    if (p.Z < PropLayout.SpawnZ) continue;   // the two friendly signs at the start

                    // The course's sign rows may stand on the couloir's lowest walls, which the scatter keeps off
                    if (IsSectionSign(p) && CourseMap.CouloirWall(seed, p.X, p.Z) <= PropLayout.SignWallLimit)
                    {
                        Assert.IsFalse(TerrainFeatures.IsReservedApartFromWalls(seed, Settings, p.X, p.Z), what + " is on reserved ground");
                    }
                    else
                    {
                        Assert.IsFalse(TerrainFeatures.IsReserved(seed, Settings, p.X, p.Z), what + " is on reserved ground");
                    }
                    Assert.IsFalse(RunLayout.IsOnRun(seed, Settings, p.X, p.Z), what + " is on a run's snow");
                    Assert.IsFalse(GlacierLayout.NearCrevasse(seed, Settings, p.X, p.Z, PropLayout.CrevasseClear), what + " is at a crevasse's lip");
                }
            }
        }

        [Test]
        public void Start_HasOnlyTwoFriendlySigns()
        {
            foreach (int seed in Seeds)
            {
                var start = new List<PropPlan>();
                PropLayout.Plan(seed, Settings, -400, -300, 400, PropLayout.SpawnZ, null, null, start);

                Assert.AreEqual(2, start.Count, "seed " + seed);
                foreach (PropPlan p in start)
                {
                    Assert.IsTrue(IsSign(p.Kind));
                    Assert.Greater(Math.Abs(p.X), 10, "beside the way down, not on it");
                    Assert.Greater(p.Z, 30, "out in front of the rider at the start");
                }
                Assert.IsTrue(start.Exists(p => p.Kind == PropKind.WarningSign && p.Text == PropLayout.SlowWord));
            }
        }

        [Test]
        public void EveryRunStart_HasATrailSignAtItsEdge()
        {
            foreach (int seed in Seeds)
            {
                List<PropPlan> plans = Mountain(seed);
                var segments = new List<RunSegment>();
                RunLayout.SegmentsInRect(seed, Settings, MinX + 60, 0, MaxX - 60, MaxZ - 100, segments);

                int starts = 0, signed = 0;
                foreach (RunSegment segment in segments)
                {
                    if (!segment.StartsRun) continue;
                    starts++;

                    bool treeRun = segment.Kind == RunKind.TreeRun;
                    double centre = treeRun
                        ? RunLayout.TreeRunCentreX(seed, segment.Track, segment.StartZ)
                        : RunLayout.CentreX(seed, segment.Track, segment.StartZ);
                    string word = PropLayout.TrailWord(segment.Kind);

                    List<PropPlan> found = plans.FindAll(p => p.Kind == PropKind.TrailSign && p.Text == word
                        && p.Variant == (int)segment.Difficulty
                        && p.Z > segment.StartZ && p.Z < segment.StartZ + 80 && Math.Abs(p.X - centre) < 50);
                    if (found.Count > 0)
                    {
                        signed++;
                        Assert.LessOrEqual(found.Count, treeRun ? 1 : 2, "one sign a side");
                        continue;
                    }

                    // The one excuse: the top of the run lies in a drop's landing, which keeps
                    // the ground clear all round
                    double edge = treeRun ? RunLayout.TreeRunHalfWidth : RunLayout.HalfWidth;
                    double z = segment.StartZ + 6;
                    Assert.IsTrue(TerrainFeatures.IsReserved(seed, Settings, centre - edge - 4, z)
                        && TerrainFeatures.IsReserved(seed, Settings, centre + edge + 4, z),
                        "seed " + seed + ": the " + segment.Kind + " run starting at (" + centre.ToString("F0")
                        + ", " + segment.StartZ.ToString("F0") + ") has a trail sign");
                }

                Assert.Greater(starts, 10, "the test area has runs in it");

                // Every unsigned start was checked above to lie in a drop's or cliff's landing.
                // Cliffs have wide landings, so a few more run tops land in one than with drops alone.
                Assert.GreaterOrEqual(signed, starts * 0.9, "seed " + seed + ": " + signed + " of " + starts + " run starts signed");
            }

            Assert.AreEqual("TREE RUN", PropLayout.TrailWord(RunKind.TreeRun));
        }

        [Test]
        public void DropsAndCliffs_AreSignedBesideTheirRunUps()
        {
            foreach (int seed in Seeds)
            {
                List<PropPlan> plans = Mountain(seed);
                int drops = 0, signed = 0;

                for (int j = 0; j * TerrainFeatures.DropCellZ < MaxZ - 400; j++)
                {
                    for (int i = (int)Math.Floor(MinX / TerrainFeatures.DropCellX) + 1; (i + 1) * TerrainFeatures.DropCellX < MaxX - 100; i++)
                    {
                        if (!TerrainFeatures.TryGetDrop(seed, Settings, i, j, out DropFeature drop)) continue;
                        drops++;

                        string word = drop.IsCliff ? PropLayout.CliffWord : PropLayout.DropWord;
                        double runUp = drop.LipZ - drop.RunUp - drop.Table;
                        if (plans.Exists(p => p.Kind == PropKind.WarningSign && p.Text == word
                            && Math.Abs(p.Z - runUp) < 10 && Math.Abs(p.X - drop.LipX) < drop.Core + 20))
                        {
                            signed++;
                        }
                    }
                }

                Assert.Greater(drops, 5, "seed " + seed + ": the test area has drops");
                Assert.GreaterOrEqual(signed, drops * 0.8, "seed " + seed + ": nearly every drop is signed (" + signed + " of " + drops + ")");
            }

            // And every DROP sign stands before a drop's run-up
            foreach (int seed in Seeds)
            {
                foreach (PropPlan p in Mountain(seed))
                {
                    if (p.Text != PropLayout.DropWord && p.Text != PropLayout.CliffWord) continue;
                    int i = (int)Math.Floor(p.X / TerrainFeatures.DropCellX);
                    int j = (int)Math.Floor(p.Z / TerrainFeatures.DropCellZ);
                    bool near = false;
                    for (int ii = i - 1; ii <= i + 1; ii++)
                    {
                        if (TerrainFeatures.TryGetDrop(seed, Settings, ii, j, out DropFeature drop)
                            && Math.Abs(p.Z - (drop.LipZ - drop.RunUp - drop.Table)) < 10) near = true;
                    }
                    Assert.IsTrue(near, "a " + p.Text + " sign at (" + p.X.ToString("F0") + ", " + p.Z.ToString("F0") + ") warns of a drop");
                }
            }
        }

        [Test]
        public void Glacier_HasARowOfWarningsAboveEachFieldAndASignBesideEachCrevasse()
        {
            foreach (int seed in Seeds)
            {
                List<PropPlan> plans = Mountain(seed);

                // The rows of GLACIER warnings, on the snow above each field in the test area
                for (int band = 0; GlacierLayout.FieldStart(band) < MaxZ; band++)
                {
                    double rowZ = PropLayout.GlacierRowZ(seed, band);
                    Assert.Less(rowZ, GlacierLayout.FieldStart(band), "above the ice");
                    Assert.GreaterOrEqual(rowZ, GlacierLayout.FieldStart(band) - PropLayout.GlacierWarning);

                    List<PropPlan> row = plans.FindAll(p => p.Text == PropLayout.GlacierWord && Math.Abs(p.Z - rowZ) <= 8.01);
                    Assert.GreaterOrEqual(row.Count, 10, "seed " + seed + " band " + band + ": a row across the slope");
                    foreach (PropPlan p in row) Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, Settings, p.X, p.Z), "on the snow");
                }

                // A CREVASSE warning beside the top of each crevasse, never at its lip: one for all the holes of a cell
                var crevasses = new List<Crevasse>();
                GlacierLayout.CrevassesInRect(seed, Settings, MinX + 40, GlacierLayout.StartZ, MaxX - 40, MaxZ - 40, crevasses);
                Assert.Greater(crevasses.Count, 10, "the test area has crevasses");

                int kinds = 0, ladders = 0, hardSide = 0;
                foreach (Crevasse c in crevasses)
                {
                    if (c.Piece > 0) continue;
                    kinds |= 1 << (int)c.Kind;
                    Crevasse[] cell = GlacierLayout.PiecesOf(seed, Settings, c.Column, c.Row);
                    List<PropPlan> boards = plans.FindAll(p => p.Text == PropLayout.CrevasseWord && Math.Abs(p.Z - (c.MinZ + 6)) < 0.01
                        && Array.TrueForAll(cell, h => h.Distance(p.X, p.Z) >= PropLayout.CrevasseClear)
                        && Array.Exists(cell, h => h.Distance(p.X, p.Z) < 16));
                    string where = "seed " + seed + ": the " + c.Kind + " at (" + c.MinX + ", " + c.MinZ + ")";
                    Assert.GreaterOrEqual(boards.Count, 1, where + " is not signed");

                    // Beside the way a ladder's first rung leaves open, not in it, unless something else stands there
                    if (c.Kind == CrevasseKind.Ladder)
                    {
                        double middle = (c.Column + 0.5) * GlacierLayout.ColumnQuads * GlacierLayout.Quad;
                        ladders++;
                        if (boards.Exists(p => c.MinX + c.MaxX < 2 * middle == p.X < middle)) hardSide++;
                    }
                }
                Assert.GreaterOrEqual(hardSide, ladders * 0.75, "seed " + seed + ": the boards stand out of the way");
                Assert.AreEqual(31, kinds, "every kind of crevasse is about");
            }
        }

        [Test]
        public void BunnyHillBoards_OnlyOnTheBunnySlope()
        {
            // BUNNY HILL boards stand on the first 600 m, the bunny slope's 0.15 grade, and no further
            foreach (int seed in Seeds)
            {
                int boards = 0;
                foreach (PropPlan p in Mountain(seed))
                {
                    if (p.Text != PropLayout.BunnyHillText) continue;
                    boards++;
                    Assert.Less(p.Z, CourseMap.BunnyEndZ, "seed " + seed + ": a BUNNY HILL board at (" + p.X.ToString("F0") + ", " + p.Z.ToString("F0") + ")");
                }
                Assert.GreaterOrEqual(boards, 1, "seed " + seed + ": the start's board");
            }
        }

        [Test]
        public void SectionSigns_StandBeforeEachSection()
        {
            // A row of warnings across the slope before each of the course's sections, titled as the
            // section: never on the ice, on a high couloir wall or beside a tree-line trunk
            var trunks = new List<TreeLineTree>();
            CourseSection[] sections = SignedSections;
            foreach (CourseSection section in Enum.GetValues(typeof(CourseSection)))
            {
                Assert.AreEqual(CourseMap.HasFlag(section, SectionFlags.Banner), Array.IndexOf(sections, section) >= 0, $"{section}: signs and a banner go together");
            }
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle <= 2; cycle++)
                {
                    foreach (CourseSection section in sections)
                    {
                        double rowZ = PropLayout.SectionRowZ(seed, section, cycle);
                        string title = CourseMap.Title(section);
                        Assert.Less(rowZ, CourseMap.SectionStart(section, cycle) + 20, "at the head of the section");

                        // The chunks round the row, seven across as on the test mountain
                        var plans = new List<PropPlan>();
                        int cz0 = (int)Math.Floor((rowZ - 20 + Chunk * 0.5) / Chunk);
                        int cz1 = (int)Math.Floor((rowZ + 20 + Chunk * 0.5) / Chunk);
                        for (int cz = cz0; cz <= cz1; cz++)
                        {
                            for (int cx = -ColumnsEachSide; cx <= ColumnsEachSide; cx++)
                            {
                                double minX = cx * Chunk - Chunk * 0.5, minZ = cz * Chunk - Chunk * 0.5;
                                PropLayout.Plan(seed, Settings, minX, minZ, minX + Chunk, minZ + Chunk, null, null, plans);
                            }
                        }

                        string where = "seed " + seed + ", cycle " + cycle + ", " + title + " at z " + rowZ.ToString("F0");
                        List<PropPlan> row = plans.FindAll(p => p.Text == title);
                        Assert.GreaterOrEqual(row.Count, 12, where + ": a row across the slope");
                        foreach (PropPlan p in row)
                        {
                            string what = where + ": the sign at (" + p.X.ToString("F0") + ", " + p.Z.ToString("F0") + ")";
                            Assert.AreEqual(PropKind.WarningSign, p.Kind, what);
                            Assert.IsTrue(PropArt.CanWrite(p.Text), what + " can be spelled");
                            Assert.LessOrEqual(Math.Abs(p.Z - rowZ), 9, what + " stands in the row");
                            Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, Settings, p.X, p.Z), what + " is on the ice");
                            Assert.LessOrEqual(CourseMap.CouloirWall(seed, p.X, p.Z), PropLayout.SignWallLimit, what + " is on a high wall");
                            Assert.GreaterOrEqual(CourseMap.NearestTree(seed, p.X, p.Z, PropLayout.SignTrunkClear, trunks),
                                PropLayout.SignTrunkClear, what + " is beside a trunk");
                        }
                    }
                }

                // And nowhere else on the test mountain
                foreach (PropPlan p in Mountain(seed))
                {
                    int index = Array.FindIndex(sections, x => CourseMap.Title(x) == p.Text);
                    if (index < 0) continue;

                    // A town's row stands above it, in the cycle before
                    int cycle = Math.Max(0, CourseMap.CycleOf(p.Z + 100));
                    Assert.LessOrEqual(Math.Abs(p.Z - PropLayout.SectionRowZ(seed, sections[index], cycle)), 9,
                        "seed " + seed + ": a " + p.Text + " sign at z " + p.Z.ToString("F0") + " stands in its row");
                }
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => PropLayout.SectionRowZ(42, CourseSection.Glacier, 0));
        }

        [Test]
        public void NoScatteredProps_WhereASectionKeepsThemOff()
        {
            // The town, the light show, the frozen lake, the couloir, the tree line, the cliffs, the trick park, the
            // Alpine Lodge and the resort have no room for scattered props, while the boulder field and the mogul field keep their share
            for (double z = CourseMap.HighCountryZ; z < CourseMap.CycleStart(2); z += 13)
            {
                CourseSection section = CourseMap.SectionAt(z);
                if (section != CourseSection.Glacier && section != CourseSection.Boulders && section != CourseSection.Moguls)
                {
                    Assert.AreEqual(0.0, PropLayout.CellChance(z), "z " + z);
                }
                else
                {
                    Assert.Greater(PropLayout.CellChance(z), 0.0, "z " + z);
                }
            }

            foreach (int seed in Seeds)
            {
                int moguls = 0, boulders = 0;
                foreach (PropPlan p in Mountain(seed))
                {
                    CourseSection section = CourseMap.SectionAt(p.Z);
                    if (section == CourseSection.Moguls && !IsSign(p.Kind)) moguls++;
                    if (section == CourseSection.Boulders && !IsSign(p.Kind)) boulders++;
                    if (section != CourseSection.Couloir && section != CourseSection.TreeLine && section != CourseSection.Cliffs
                        && section != CourseSection.TrickPark && section != CourseSection.Lodge
                        && section != CourseSection.LightShow && section != CourseSection.Resort) continue;

                    string what = "seed " + seed + ": " + p.Kind + " " + p.Text + " at (" + p.X.ToString("F0") + ", " + p.Z.ToString("F0") + ")";
                    Assert.AreEqual(PropKind.WarningSign, p.Kind, what);
                    Assert.IsTrue(IsSectionSign(p), what);
                }
                Assert.Greater(boulders, 5, "seed " + seed + ": and in the boulder field");
                Assert.Greater(moguls, 5, "seed " + seed + ": snowmen, balloons and trees on the moguls");
            }
        }

        [Test]
        public void Density_IsAFewPropsPerChunk()
        {
            foreach (int seed in Seeds)
            {
                int scattered = 0, all = 0, chunks = 0;
                for (int cz = 1; cz < 34; cz++)
                {
                    for (int cx = -ColumnsEachSide; cx <= ColumnsEachSide; cx++)
                    {
                        var plans = new List<PropPlan>();
                        double minX = cx * Chunk - Chunk * 0.5, minZ = cz * Chunk - Chunk * 0.5;
                        PropLayout.Plan(seed, Settings, minX, minZ, minX + Chunk, minZ + Chunk, null, null, plans);
                        chunks++;
                        all += plans.Count;
                        foreach (PropPlan p in plans)
                        {
                            if (p.Kind == PropKind.Snowman || p.Kind == PropKind.Balloons || p.Kind == PropKind.ChristmasTree) scattered++;
                        }
                    }
                }

                double scatteredPerChunk = (double)scattered / chunks;
                double allPerChunk = (double)all / chunks;
                Assert.That(scatteredPerChunk, Is.InRange(2.2, 4.5), "seed " + seed + " snowmen, balloons and trees per chunk");
                Assert.That(allPerChunk, Is.InRange(3.0, 6.0), "seed " + seed + " props per chunk, signs included");
            }
        }

        [Test]
        public void Mix_HasEveryKindInSensibleGroups()
        {
            foreach (int seed in Seeds)
            {
                var kinds = new HashSet<PropKind>();
                var looks = new HashSet<int>();
                var texts = new HashSet<string>();
                int groups = 0;

                List<PropPlan> plans = Mountain(seed);
                foreach (PropPlan p in plans)
                {
                    kinds.Add(p.Kind);
                    switch (p.Kind)
                    {
                        case PropKind.Snowman:
                            Assert.That(p.Variant, Is.InRange(0, PropArt.SnowmanLooks - 1));
                            Assert.That(p.Yaw, Is.InRange(-60f, 60f), "snowmen look uphill, at the rider");
                            looks.Add(p.Variant);
                            if (plans.Exists(q => q.Kind == PropKind.Snowman && (q.X != p.X || q.Z != p.Z)
                                && (q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z) < 4 * 4))
                            {
                                groups++;
                            }
                            break;

                        case PropKind.Balloons:
                            Assert.That(p.Count, Is.InRange(3, 5));
                            break;

                        case PropKind.InfoSign:
                            texts.Add(p.Text);
                            Assert.AreEqual(PropLayout.InfoStyle(p.Text), p.Variant);
                            if (p.Text == PropLayout.BunnyHillText) Assert.Less(p.Z, 2000, "the bunny hill is at the top");
                            break;

                        case PropKind.TrailSign:
                            Assert.That(p.Variant, Is.InRange(0, PropArt.TrailDifficulties - 1));
                            break;
                    }
                }

                foreach (PropKind kind in Enum.GetValues(typeof(PropKind))) Assert.IsTrue(kinds.Contains(kind), "seed " + seed + " has " + kind);
                Assert.AreEqual(PropArt.SnowmanLooks, looks.Count, "every snowman look turns up");
                Assert.Greater(groups, 20, "snowmen often stand in little groups");
                Assert.GreaterOrEqual(texts.Count, PropLayout.InfoTexts.Count - 1, "most info boards turn up");
            }
        }

        [Test]
        public void Blocked_KeepsPropsOffTheCallersGround()
        {
            foreach (int seed in Seeds)
            {
                var open = new List<PropPlan>();
                PropLayout.Plan(seed, Settings, -640, 1000, 640, 3000, null, null, open);

                // Block the left half of the area: nothing may stand there now
                var blocked = new List<PropPlan>();
                PropLayout.Plan(seed, Settings, -640, 1000, 640, 3000, null, (x, z) => x < 0, blocked);

                Assert.Greater(open.FindAll(p => p.X < 0).Count, 0);
                Assert.AreEqual(0, blocked.FindAll(p => p.X < 0).Count);
                Assert.Greater(blocked.Count, 0);
            }
        }

        [Test]
        public void Glades_GrowMoreChristmasTrees()
        {
            int woods = 0, glades = 0;
            foreach (int seed in Seeds)
            {
                woods += CountKind(seed, 0.9, PropKind.ChristmasTree);
                glades += CountKind(seed, 0.1, PropKind.ChristmasTree);
            }
            Assert.Greater(glades, woods * 1.25, "decorated trees stand in the glades more than in the woods");
        }

        // Plan a stretch of the forest with the same tree cover everywhere and count one kind
        private static int CountKind(int seed, double cover, PropKind kind)
        {
            var plans = new List<PropPlan>();
            PropLayout.Plan(seed, Settings, -2048, 2000, 2048, 5000, (x, z) => cover, null, plans);
            return plans.FindAll(p => p.Kind == kind).Count;
        }

        [Test]
        public void FeaturesOff_StillScattersButSignsNothingThatIsNotThere()
        {
            var off = new TerrainFeatureSettings { Enabled = false };
            var plans = new List<PropPlan>();
            PropLayout.Plan(42, off, -640, 0, 640, 12000, null, null, plans);

            Assert.Greater(plans.Count, 100);
            foreach (PropPlan p in plans)
            {
                Assert.AreNotEqual(PropKind.TrailSign, p.Kind);
                Assert.AreNotEqual(PropLayout.DropWord, p.Text);
                Assert.AreNotEqual(PropLayout.CrevasseWord, p.Text);
                Assert.AreNotEqual(PropLayout.HalfpipeText, p.Text);
            }

            Assert.AreEqual(0, PropLayout.Plan(42, Settings, 10, 10, 10, 20, null, null, plans), "an empty area has nothing");
            Assert.AreEqual(0, PropLayout.Plan(42, Settings, 0, 0, 100, 100, null, null, null));
        }

        [Test]
        public void Balloons_InABunchAreAllDifferentColours()
        {
            var colours = new int[5];
            for (int seed = -50; seed < 50; seed++)
            {
                for (int count = 3; count <= 5; count++)
                {
                    PropLayout.BalloonColours(seed * 7919, count, colours);
                    var seen = new HashSet<int>();
                    for (int i = 0; i < count; i++)
                    {
                        Assert.That(colours[i], Is.InRange(0, PropArt.BalloonColourCount - 1));
                        Assert.IsTrue(seen.Add(colours[i]), "seed " + seed + ": colour " + colours[i] + " twice");
                    }

                    for (int i = 0; i < count; i++)
                    {
                        Assert.That(PropLayout.BalloonHeight(seed, i), Is.InRange(0, PropArt.BalloonHeights - 1));
                        PropLayout.BalloonLean(seed, i, count, out float heading, out float tilt);
                        Assert.That(tilt, Is.InRange(7f, 14f));
                        Assert.That(heading, Is.InRange(i * 360f / count - 20f, i * 360f / count + 20f));
                    }
                }
            }
        }

        [Test]
        public void Reservations_CoverEachPropsFootprint()
        {
            foreach (PropPlan p in Mountain(42))
            {
                float r = PropLayout.ReserveRadius(p);
                double half = PropLayout.SignHalfWidth(p.Kind, p.Text);
                Assert.Greater(r, half, p.Kind + " " + p.Text);
                Assert.GreaterOrEqual(r, 2f);
            }
            Assert.GreaterOrEqual(PropLayout.ReserveRadius(new PropPlan { Kind = PropKind.ChristmasTree }), 3f,
                "pines keep their branches out of the decorated tree");
        }

        [Test]
        public void Rock_SwingsBothWays_LessEachTime_AndEndsUpright()
        {
            const float seconds = 0.9f, most = 16f;
            Assert.AreEqual(0f, PropMotion.Rock(0f, seconds, most));
            Assert.AreEqual(0f, PropMotion.Rock(seconds, seconds, most));
            Assert.AreEqual(0f, PropMotion.Rock(1f, 0f, most));
            float first = 0f, back = 0f, late = 0f;
            for (float t = 0f; t < seconds; t += 0.005f)
            {
                float angle = PropMotion.Rock(t, seconds, most);
                Assert.LessOrEqual(System.Math.Abs(angle), most);
                if (t < seconds / 6f) first = System.Math.Max(first, angle);
                else if (t < seconds / 3f) back = System.Math.Min(back, angle);
                else if (t > seconds * 2f / 3f) late = System.Math.Max(late, System.Math.Abs(angle));
            }
            Assert.Greater(first, most * 0.6f, "away from the tap first");
            Assert.Less(back, -first * 0.4f, "then back past upright");
            Assert.Less(late, first * 0.2f, "and to rest");
        }

        [Test]
        public void Topple_GoesOverSpeedingUpThenRocksBackAndLiesStill()
        {
            Assert.AreEqual(0f, PropMotion.Topple(0f, 90f));
            Assert.AreEqual(0f, PropMotion.Topple(-1f, 90f));

            float previous = 0f;
            float previousStep = 0f;
            for (float t = 0.05f; t <= PropMotion.ToppleTime + 1e-4f; t += 0.05f)
            {
                float angle = PropMotion.Topple(t, 90f);
                Assert.Greater(angle, previous, "it keeps going over");
                Assert.GreaterOrEqual(angle - previous, previousStep - 1e-3f, "and gathers speed");
                previousStep = angle - previous;
                previous = angle;
            }

            Assert.AreEqual(90f, PropMotion.Topple(PropMotion.ToppleTime, 90f), 1e-3f);
            float rebound = PropMotion.Topple(PropMotion.ToppleTime + PropMotion.ReboundTime * 0.4f, 90f);
            Assert.Less(rebound, 90f);
            Assert.Greater(rebound, 90f - PropMotion.ReboundDegrees);
            Assert.AreEqual(90f, PropMotion.Topple(PropMotion.ToppleTime + PropMotion.ReboundTime, 90f), 1e-4f);
            Assert.AreEqual(90f, PropMotion.Topple(10f, 90f));

            Assert.AreEqual(0f, PropMotion.SkidDistance(0f));
            Assert.AreEqual(PropMotion.Skid, PropMotion.SkidDistance(5f));
            Assert.Greater(PropMotion.SkidDistance(0.3f), PropMotion.SkidDistance(0.1f));

            Assert.AreEqual(1.5f, PropMotion.Bounce(-5f, 0.3f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, PropMotion.Bounce(-1f, 0.3f, 0.5f));
        }

        [Test]
        public void Twinkle_TakesTurns()
        {
            Assert.AreEqual(0, PropMotion.TwinkleStep(0.1f, 0.5f, 0f));
            Assert.AreEqual(1, PropMotion.TwinkleStep(0.6f, 0.5f, 0f));
            Assert.AreEqual(0, PropMotion.TwinkleStep(1.1f, 0.5f, 0f));
            Assert.AreEqual(1, PropMotion.TwinkleStep(0.1f, 0.5f, 0.5f));
            Assert.AreEqual(1, PropMotion.TwinkleStep(-0.1f, 0.5f, 0f));
            Assert.AreEqual(0, PropMotion.TwinkleStep(3f, 0f, 0f));
        }
    }
}
