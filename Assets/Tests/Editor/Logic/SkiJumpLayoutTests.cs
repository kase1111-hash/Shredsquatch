using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ski jumps of the cliff section (SkiJumpLayout, SkiJumpSite): where they are, the hill cut for them, the way kept free
    /// from the gate to the end of the outrun, and how far a rider flies on it.
    /// </summary>
    [TestFixture]
    public class SkiJumpLayoutTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 2026, -5 };
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        private static IEnumerable<(int seed, SkiJumpPlace place)> Jumps()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (int lane = -2; lane <= 2; lane++) yield return (seed, SkiJumpLayout.At(seed, cycle, lane));
                }
            }
        }

        private static double Start(in SkiJumpPlace place) => CourseMap.SectionStart(CourseSection.Cliffs, place.Cycle);

        // The snow as a slope on its own: the section's plane and what the terraces make of it
        private static double Snow(int seed, in SkiJumpPlace place, double x, double z)
        {
            double v = z - Start(in place);
            return CliffTerraces.Height(seed, place.Cycle, x, v) - CliffTerraces.Fall(v);
        }

        private static Func<double, double, float> Ground(int seed, SkiJumpPlace place) => (x, z) => (float)Snow(seed, in place, x, z);

        // ---- Where -------------------------------------------------------------------------------

        [Test]
        public void TheTracks_PullOnlyInThem_AndOnlyUpToTheirSpeed()
        {
            SkiJumpPlace p = SkiJumpLayout.At(42, 0, 0);
            double z = p.GateZ + 40, fast = SkiJumpLayout.TracksSpeed;
            Assert.AreEqual(SkiJumpLayout.TracksPull * 0.02, SkiJumpLayout.TracksPush(in p, p.X + 1, z, 15, 0.02), 1e-9);
            Assert.AreEqual(0.01, SkiJumpLayout.TracksPush(in p, p.X, z, fast - 0.01, 0.02), 1e-9, "never past it");
            Assert.AreEqual(0, SkiJumpLayout.TracksPush(in p, p.X, z, fast + 3, 0.02), "nor back to it");
            Assert.AreEqual(0, SkiJumpLayout.TracksPush(in p, p.X + 3, z, 15, 0.02), "beside them");
            Assert.AreEqual(0, SkiJumpLayout.TracksPush(in p, p.X, p.GateZ - 0.1, 15, 0.02), "above the gate");
            Assert.AreEqual(0, SkiJumpLayout.TracksPush(in p, p.X, p.LipZ, 15, 0.02), "over the edge");
        }

        [Test]
        public void EveryLane_HasOne_OnAJumpLaneOfTheLastLip_InsideOneColumnOfChunks()
        {
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                double middle = p.Lane * CourseMap.LodgeLanePitch;
                Assert.LessOrEqual(Math.Abs(p.X - middle) + SkiJumpLayout.Reach, 128, "in the column of chunks round its lane's middle");
                int before = CliffTerraces.WayBefore(seed, p.Cycle, SkiJumpLayout.Row, p.X + 1);
                CliffWay way = CliffTerraces.Way(seed, p.Cycle, SkiJumpLayout.Row, before);
                Assert.AreEqual(CliffWayKind.Jump, way.Kind);
                Assert.AreEqual(p.X, way.X, 1e-9);
                Assert.AreEqual(p.LipZ, way.LipZ, 1e-9);
                Assert.IsTrue(SkiJumpLayout.Is(seed, in way));
                Assert.Less(p.GateZ, p.TableZ);
                Assert.Less(p.TableZ, p.LipZ);
                Assert.Less(p.LipZ, p.HillZ);
                Assert.Less(p.HillZ, p.KPointZ);
                Assert.Less(p.KPointZ, p.HillEndZ);
                Assert.Less(p.HillEndZ, p.BoardZ);
                Assert.Less(p.BoardZ, p.OutrunEndZ);
            }
        }

        [Test]
        public void TryNear_AnswersInTheCliffsOnly()
        {
            SkiJumpPlace p = SkiJumpLayout.At(42, 1, -1);
            foreach (double z in new[] { Start(in p) + 1, p.GateZ, p.LipZ, p.OutrunEndZ - 1 })
            {
                foreach (double x in new[] { -767.0, p.X, -257 })
                {
                    Assert.IsTrue(SkiJumpLayout.TryNear(42, On, x, z, out SkiJumpPlace near));
                    Assert.AreEqual(p.X, near.X);
                    Assert.AreEqual(p.LipZ, near.LipZ);
                }
            }
            foreach (double z in new[] { double.NaN, -10, 100, Start(in p) - 1, p.OutrunEndZ + 1 }) Assert.IsFalse(SkiJumpLayout.TryNear(42, On, 0, z, out _), z.ToString());
            Assert.IsFalse(SkiJumpLayout.TryNear(42, null, p.X, p.LipZ, out _));
            Assert.IsFalse(SkiJumpLayout.TryNear(42, new TerrainFeatureSettings { Sections = false }, p.X, p.LipZ, out _));
            Assert.IsFalse(SkiJumpLayout.TryNear(42, new TerrainFeatureSettings { Enabled = false }, p.X, p.LipZ, out _));
        }

        // ---- The hill ------------------------------------------------------------------------------

        [Test]
        public void Hill_IsNoWall_AndRunsDownAllTheWay_ToThePlaneAtItsEnd()
        {
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                double start = Start(in p), steepest = 0;
                for (int i = -20; i <= 20; i++)
                {
                    double x = p.X + i * 4;
                    for (double z = start + 952; z < start + 1200; z += 4)
                    {
                        double here = Snow(seed, in p, x, z), down = here - Snow(seed, in p, x, Math.Min(z + 4, start + 1199.999));
                        Assert.Greater(down, 4 * 0.04, "a board runs on, never up");
                        Assert.Less(down, 2.5, "steeper than a board rides");
                        Assert.Less(Math.Abs(here - Snow(seed, in p, x + 4, z)), 2.5, "a bank, no wall");
                        if (i == 0) steepest = Math.Max(steepest, down / 4);
                    }
                    Assert.AreEqual(-CliffTerraces.Fall(1200), Snow(seed, in p, x, start + 1199.999), 0.05, "out on the plane, no step");
                }
                Assert.AreEqual(31, Math.Atan(steepest) * 180 / Math.PI, 0.5, "a landing hill's 31 degrees");
            }
        }

        [Test]
        public void Cut_TakesSnowAwayOnly_AndLeavesTheRestOfTheSection()
        {
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                double start = Start(in p);
                Assert.IsTrue(SkiJumpLayout.TryBowl(seed, p.Cycle, p.X + 55, out _));
                Assert.IsFalse(SkiJumpLayout.TryBowl(seed, p.Cycle, p.X + 57, out _));
                Assert.IsFalse(SkiJumpLayout.TryBowl(seed, p.Cycle, p.X - 57, out _));
                // At the edge of its reach the bowl has come up through the snow: no step there
                for (double v = SkiJumpLayout.CutFrom + 4; v < 1200; v += 4)
                {
                    foreach (int side in new[] { -1, 1 })
                    {
                        double edge = p.X + side * SkiJumpLayout.Reach;
                        double inside = CliffTerraces.Height(seed, p.Cycle, edge - side * 0.01, v), outside = CliffTerraces.Height(seed, p.Cycle, edge + side * 0.01, v);
                        Assert.AreEqual(outside, inside, 0.6, "at v " + v);
                    }
                }
            }
        }

        [Test]
        public void TheHill_IsGroomed_SoNoEarthShowsOnIt()
        {
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                foreach (double m in new[] { 32.0, 90, 150, 270 })
                {
                    foreach (double u in new[] { -44.0, 0, 30 })
                    {
                        Assert.AreEqual(1, SkiJumpLayout.Packed(seed, p.X + u, p.LipZ + m), 1e-9);
                        Assert.AreEqual(0, GroundTint.Exposure(0.85, 0, p.LipZ + m, 1, 0), 0.12, "snow on the steepest bank");
                    }
                    Assert.AreEqual(0, SkiJumpLayout.Packed(seed, p.X + SkiJumpLayout.Reach + 1, p.LipZ + m), 1e-9);
                }
                Assert.AreEqual(1, SkiJumpLayout.Packed(seed, p.X, p.GateZ), 1e-9);
                Assert.AreEqual(0, SkiJumpLayout.Packed(seed, p.X + 20, p.GateZ), 1e-9);
            }
            Assert.AreEqual(0, SkiJumpLayout.Packed(42, 0, double.NaN));
            Assert.AreEqual(0, SkiJumpLayout.Packed(42, 0, 500));
        }

        // ---- What stands there ------------------------------------------------------------------------

        [Test]
        public void TheTable_LiesOnTheSnowAtItsHead_AndEndsThreeMetresOverTheEdge()
        {
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                SkiJumpPlace place = p;
                Func<double, double, float> ground = Ground(seed, place);
                Art.Vec3[][] deck = SkiJumpSite.Deck(in place, place.X, place.LipZ, ground);
                int last = deck.Length - 1;
                for (int i = 0; i <= SkiJumpSite.DeckAcross; i++)
                {
                    Assert.Less(deck[0][i].Y, ground(place.X + deck[0][i].X, place.LipZ + deck[0][i].Z), "its head is under the snow");
                    for (int k = 1; k <= last; k++)
                    {
                        Art.Vec3 at = deck[k][i];
                        Assert.Greater(at.Y - ground(place.X + at.X, place.LipZ + at.Z), 0.03, "on the snow, not in it");
                        // No kink a board would hang on: the grade changes by a few degrees from piece to piece
                        if (k == last || k < 2) continue;
                        double before = (deck[k - 1][i].Y - at.Y) / (at.Z - deck[k - 1][i].Z), after = (at.Y - deck[k + 1][i].Y) / (deck[k + 1][i].Z - at.Z);
                        Assert.Less(Math.Abs(before - after), 0.2);
                        Assert.Greater(after, 0.05, "downhill to the edge");
                    }
                }
                Assert.AreEqual(0, deck[last][2].Z, 1e-3, "it ends at the edge");
                Assert.That(deck[last][2].Y - ground(place.X, place.LipZ), Is.InRange(2.6f, 4.2f));
            }
        }

        [Test]
        public void TheWay_IsFree_FromAboveTheGateToTheEndOfTheOutrun()
        {
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                for (double z = p.GateZ - 30; z < p.OutrunEndZ - 1; z += 1)
                {
                    bool table = z > p.TableZ - 1 && z < p.LipZ + 1, face = z > p.LipZ - 6 && z < p.LipZ + 14;
                    if (table || face) continue;
                    double half = z < p.LipZ ? 5.5 : 15;
                    for (double u = -half; u <= half; u += half / 4)
                    {
                        // Beside the table's lane the edge of the face runs a little further out
                        if (Math.Abs(u) > 8 && z < p.LipZ + 32) continue;
                        Assert.IsFalse(CliffSectionLayout.Blocks(seed, On, p.X + u, z), "seed " + seed + " " + p.Metres(z) + " m, " + u + " across");
                    }
                }
                Assert.IsTrue(CliffSectionLayout.Blocks(seed, On, p.X, p.LipZ - 3), "another rider keeps off the table");
                foreach (double z in new[] { p.GateZ, p.LipZ - 40, p.KPointZ, p.BoardZ, p.OutrunEndZ - 2 })
                {
                    Assert.IsTrue(CliffSectionLayout.IsReserved(seed, On, p.X, z));
                    Assert.IsTrue(CliffSectionLayout.BlocksPark(seed, On, p.X, z));
                }
            }
        }

        [Test]
        public void NothingOfTheFields_IsOnTheHill()
        {
            var trees = new List<TreeLineTree>();
            var boulders = new List<CliffBoulder>();
            var cabins = new List<CliffCabin>();
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                trees.Clear();
                boulders.Clear();
                cabins.Clear();
                CliffSectionLayout.PiecesInRect(seed, On, p.X - 300, p.LipZ + 8, p.X + 300, p.OutrunEndZ, trees, boulders, cabins);
                Assert.Greater(trees.Count, 0, "the fields beside it keep theirs");
                foreach (TreeLineTree t in trees) Assert.GreaterOrEqual(Math.Abs(t.X - p.X), SkiJumpLayout.ClearHalf);
                foreach (CliffBoulder b in boulders) Assert.GreaterOrEqual(Math.Abs(b.X - p.X), SkiJumpLayout.ClearHalf);
                foreach (CliffCabin c in cabins) Assert.GreaterOrEqual(Math.Abs(c.X - p.X), SkiJumpLayout.ClearHalf);
            }
        }

        [Test]
        public void WhatIsBuilt_KeepsOffTheLanesBesideIt()
        {
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                var items = new List<SkiJumpItem>();
                SkiJumpSite.Items(p, items);
                double start = Start(in p);
                foreach (SkiJumpItem item in items)
                {
                    if (item.Kind != SkiJumpItemKind.Tower && item.Kind != SkiJumpItemKind.Judges) continue;
                    // Not on the landing of a way down that is not the jump's own
                    for (int row = 0; row < CliffTerraces.Rows; row++)
                    {
                        int before = CliffTerraces.WayBefore(seed, p.Cycle, row, item.X);
                        for (int i = before - 1; i <= before + 2; i++)
                        {
                            CliffWay way = CliffTerraces.Way(seed, p.Cycle, row, i);
                            double past = item.Z - start - (way.EdgeZ - start);
                            if (past < 0 || past > 118 || Math.Abs(way.X - p.X) < 1 && row == SkiJumpLayout.Row) continue;
                            double half = item.Kind == SkiJumpItemKind.Tower ? SkiJumpSite.TowerHalf : SkiJumpSite.JudgesHalfX;
                            Assert.Greater(Math.Abs(way.X - item.X), CliffTerraces.LaneWidth(past) * 0.5 + half, item.Kind + " in a landing lane, seed " + seed + " row " + row);
                        }
                    }
                }
            }
        }

        [Test]
        public void Items_BelongToOneChunkEach()
        {
            var all = new List<SkiJumpItem>();
            var parts = new List<SkiJumpItem>();
            int first = CourseRows.First(CourseSection.Cliffs), last = CourseRows.Last(CourseSection.Cliffs);
            SkiJumpSite.ItemsInRect(42, On, -640, first * 256 - 128, 640, last * 256 + 128, all);
            for (int cz = first; cz <= last; cz++)
            {
                for (int cx = -2; cx <= 2; cx++) SkiJumpSite.ItemsInRect(42, On, cx * 256 - 128, cz * 256 - 128, cx * 256 + 128, cz * 256 + 128, parts);
            }
            Assert.Greater(all.Count, 200);
            CollectionAssert.AreEquivalent(all, parts);

            parts.Clear();
            SkiJumpSite.ItemsInRect(42, null, -640, first * 256 - 128, 640, last * 256 + 128, parts);
            SkiJumpSite.ItemsInRect(42, new TerrainFeatureSettings { Sections = false }, -640, first * 256 - 128, 640, last * 256 + 128, parts);
            Assert.AreEqual(0, parts.Count);
        }

        [Test]
        public void TheCrowd_StandsBesideTheHill_ApartFromEachOther_AndLooksUpAtTheJump()
        {
            var people = new List<PersonSpot>();
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                people.Clear();
                SkiJumpLayout.PeopleInRect(seed, On, p.X - 200, p.LipZ, p.X + 200, p.OutrunEndZ, false, people);
                Assert.AreEqual(SkiJumpSite.CrowdCount, people.Count);
                foreach (PersonSpot s in people)
                {
                    Assert.IsTrue(s.SkiJump);
                    Assert.AreEqual(PersonLines.JumpGuests, PersonLines.SpeakerOf(s));
                    Assert.Greater(Math.Abs(s.X - p.X), 20, "off the run");
                    Assert.IsFalse(SkiJumpSite.Blocks(in p, s.X, s.Z, 0.5), "not in a wall");
                    Assert.Greater(Math.Abs(s.Yaw), 90, "up the hill");
                    foreach (PersonSpot other in people)
                    {
                        if (other.Key != s.Key) Assert.Greater(Math.Sqrt((s.X - other.X) * (s.X - other.X) + (s.Z - other.Z) * (s.Z - other.Z)), 0.8);
                    }
                }
                int all = people.Count;
                people.Clear();
                SkiJumpLayout.PeopleInRect(seed, On, p.X - 200, p.LipZ, p.X + 200, p.OutrunEndZ, true, people);
                Assert.That(people.Count, Is.InRange(4, all - 4), "fewer on a phone");
            }
        }

        // ---- The flight ----------------------------------------------------------------------------------

        // Metres flown from the table at a speed (km/h), leaving it with a rise (m/s), as SnowboardPhysics falls
        private static double Fly(int seed, SkiJumpPlace p, double kmh, double rise)
        {
            Func<double, double, float> ground = Ground(seed, p);
            Art.Vec3[][] deck = SkiJumpSite.Deck(in p, p.X, p.LipZ, ground);
            double y = deck[deck.Length - 1][2].Y, out_ = 0;
            for (int i = 0; i < 1200; i++)
            {
                rise -= 20.0 / 60;
                y += rise / 60;
                out_ += kmh / 3.6 / 60;
                if (y <= ground(p.X, Math.Min(p.LipZ + out_, p.OutrunEndZ - 0.01))) return out_;
            }
            return double.MaxValue;
        }

        [Test]
        public void AGoodJump_ReachesTheRedLine_AndTheBestStopsWellBeforeTheBoard()
        {
            foreach ((int seed, SkiJumpPlace p) in Jumps())
            {
                double least = Fly(seed, p, 79, Math.Sqrt(40 * 6)), good = Fly(seed, p, 130, Math.Sqrt(40 * 6)), best = Fly(seed, p, 180, Math.Sqrt(40 * 9.9));
                Assert.That(least, Is.InRange(55, SkiJumpLayout.KPoint), "untucked: on the steep part, short of the line");
                Assert.That(good, Is.InRange(SkiJumpLayout.KPoint, SkiJumpLayout.HillSize), "tucked in: past the red line");
                Assert.Less(best, p.BoardZ - p.LipZ - 25, "nobody flies into the board");
            }
        }
    }
}
