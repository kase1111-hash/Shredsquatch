using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The frozen lake's plan (LakeLayout), over up to 40 seeds, 3 cycles and 3 lanes: a safe line from bank to
    /// bank on thick ice, short thin patches with a gate near everywhere, people's places on thick ice, apart and
    /// well away from the thin, somewhere to stand up near every place, one answer whichever chunk asks.
    /// </summary>
    [TestFixture]
    public class LakeLayoutTests
    {
        private const double Length = CourseMap.LakeLength;
        private const double Quad = GlacierLayout.Quad;
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        // Every lake of the sample: its seed, cycle, lane, the course x of its middle and z of its start
        private static IEnumerable<(int Seed, int Cycle, int Lane, double X, double Z)> Lakes(int seeds = 16)
        {
            for (int i = 0; i < seeds; i++)
            {
                int seed = i * 7919 - 1234;
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    for (int lane = -1; lane <= 1; lane++) yield return (seed, cycle, lane, lane * 512.0, CourseMap.SectionStart(CourseSection.Lake, cycle));
                }
            }
        }

        private static List<T> All<T>(Action<double, double, double, double, List<T>> inRect, double x, double z)
        {
            var found = new List<T>();
            inRect(x - 256, z, x + 256, z + Length, found);
            return found;
        }

        // ---- Where -----------------------------------------------------------------------------

        [Test]
        public void APlace_IsMeasuredFromItsLaneAndItsSectionsStart()
        {
            double z = CourseMap.SectionStart(CourseSection.Lake, 2);
            Assert.IsTrue(LakeLayout.TryGetPlace(530, z + 200, out int cycle, out int lane, out double u, out double v));
            Assert.AreEqual((2, 1), (cycle, lane));
            Assert.AreEqual(18, u, 1e-9);
            Assert.AreEqual(200, v, 1e-9);
            Assert.IsTrue(LakeLayout.TryGetPlace(-256, z, out _, out lane, out u, out _));
            Assert.AreEqual(0, lane, "the line between two lanes belongs to the one on its right");
            Assert.AreEqual(-256, u, 1e-9);

            foreach (double off in new[] { z - 0.01, z + Length, 0, -500, double.NaN }) Assert.IsFalse(LakeLayout.TryGetPlace(0, off, out _, out _, out _, out _), "z " + off);

            Assert.IsTrue(LakeLayout.Reaches(z - 100, z + 1));
            Assert.IsTrue(LakeLayout.Reaches(z + Length - 1, z + Length + 300));
            Assert.IsTrue(LakeLayout.Reaches(0, z));
            Assert.IsFalse(LakeLayout.Reaches(z - 300, z));
            Assert.IsFalse(LakeLayout.Reaches(z + Length, z + Length + 300));
            Assert.IsFalse(LakeLayout.Reaches(0, 9000));
        }

        [Test]
        public void HalfTheLakes_LieTheOtherWayRound()
        {
            int left = 0, all = 0;
            foreach (var (seed, cycle, lane, _, _) in Lakes(100))
            {
                int side = LakeLayout.Side(seed, cycle, lane);
                Assert.AreEqual(1, Math.Abs(side));
                if (side < 0) left++;
                all++;
            }
            Assert.That(left / (double)all, Is.InRange(0.42, 0.58));
        }

        // ---- The safe line ---------------------------------------------------------------------

        [Test]
        public void TheSafeLine_IsOnThickIce_WithRoomEitherSide_FromBankToBank()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes(40))
            {
                for (double v = 0; v < Length; v += 2)
                {
                    double line = LakeLayout.SafeX(seed, x, z + v);
                    for (double off = 0.01 - LakeLayout.SafeHalf; off < LakeLayout.SafeHalf; off += 1.999)
                    {
                        Assert.IsFalse(LakeLayout.ThinAt(seed, line + off, z + v), $"seed {seed} lake {cycle}/{lane}: thin ice {off} m beside the line at {v}");
                        if (v > LakeLayout.IceFrom + 2 * LakeLayout.ShoreRagged && v < LakeLayout.IceTo - 2 * LakeLayout.ShoreRagged)
                            Assert.AreEqual(1.0, LakeLayout.IceAt(seed, line + off, z + v), $"seed {seed} lake {cycle}/{lane}: a drift on the line at {v}");
                    }
                    Assert.IsFalse(LakeLayout.BlocksRider(seed, On, line, z + v), $"seed {seed} lake {cycle}/{lane}: nobody may stand on the line at {v}");
                }
            }
        }

        [Test]
        public void TheSafeLine_BendsGently_AndPassesEverybodyBy()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes(40))
            {
                List<LakeArea> areas = All<LakeArea>((a, b, c, d, o) => LakeLayout.AreasInRect(seed, a, b, c, d, o), x, z);
                double before = LakeLayout.SafeX(seed, x, z);
                for (double v = 1; v < Length; v++)
                {
                    double line = LakeLayout.SafeX(seed, x + 200, z + v);
                    Assert.AreEqual(line, LakeLayout.SafeX(seed, x - 256, z + v), "one line to a lane");
                    Assert.Less(Math.Atan(Math.Abs(line - before)) * 180 / Math.PI, 22, $"seed {seed} lake {cycle}/{lane} at {v}");
                    before = line;
                    foreach (LakeArea area in areas)
                    {
                        if (area.Kind == LakeAreaKind.Walkway) continue;      // which sets its riders off down it
                        double room = area.Kind == LakeAreaKind.Shacks ? 20 : 5;
                        Assert.IsFalse(area.Contains(line, z + v, room), $"seed {seed} lake {cycle}/{lane}: the {area.Kind} {area.Index} is on the line at {v}");
                    }
                }
                Assert.AreEqual(double.PositiveInfinity, LakeLayout.SafeX(seed, double.PositiveInfinity, z - 5), "outside the section, x itself");
            }
        }

        // ---- Thin ice --------------------------------------------------------------------------

        [Test]
        public void NoThinIce_IsLongerThanAPatch_AndEveryBitOfItIsInOne()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes())
            {
                List<LakePatch> patches = All<LakePatch>((a, b, c, d, o) => LakeLayout.PatchesInRect(seed, a, b, c, d, o), x, z);
                int thin = 0;
                for (double u = -254; u < 256; u += Quad)
                {
                    double run = 0;
                    for (double v = 2; v < Length; v += Quad)
                    {
                        if (!LakeLayout.ThinAt(seed, x + u, z + v))
                        {
                            run = 0;
                            continue;
                        }
                        thin++;
                        run += Quad;
                        string at = $"seed {seed} lake {cycle}/{lane} ({u}, {v})";
                        Assert.LessOrEqual(run, LakeLayout.LongestPatch, at);
                        Assert.AreEqual(1.0, LakeLayout.IceAt(seed, x + u, z + v), at + ": thin ice is ice");
                        Assert.Less(LakeLayout.Shore(seed, x + u, z + v), -4, at + ": well inside the shore");
                        Assert.IsTrue(patches.Exists(p => x + u > p.MinX && x + u < p.MaxX && z + v > p.StartZ && z + v < p.EndZ), at + ": in a marked patch");
                    }
                }
                double most = 0;
                foreach (LakePatch p in patches)
                {
                    Assert.LessOrEqual(p.EndZ - p.StartZ, LakeLayout.LongestPatch);
                    Assert.Greater(p.MaxX - p.MinX, 20, "a patch worth going round");
                    most += (p.MaxX - p.MinX) * (p.EndZ - p.StartZ) / (Quad * Quad);
                }
                Assert.That(thin / most, Is.InRange(0.8, 1.0), "ragged, but nearly all of its place");
            }
        }

        [Test]
        public void AGate_IsNearWhereverOneComesDown()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes(40))
            {
                List<LakeGate> gates = All<LakeGate>((a, b, c, d, o) => LakeLayout.GatesInRect(seed, a, b, c, d, o), x, z);
                List<LakePatch> patches = All<LakePatch>((a, b, c, d, o) => LakeLayout.PatchesInRect(seed, a, b, c, d, o), x, z);
                for (int field = 0; field < 2; field++)
                {
                    for (int row = 0; row < 2; row++)
                    {
                        List<LakeGate> here = gates.FindAll(g => g.Field == field && g.Row == row);
                        string at = $"seed {seed} lake {cycle}/{lane} field {field} row {row}";
                        Assert.AreEqual(1, here.FindAll(g => g.Safe).Count, at);
                        LakeGate safe = here.Find(g => g.Safe);
                        Assert.AreEqual(LakeLayout.SafeX(seed, x, safe.StartZ), safe.CentreX, 1e-9, at);
                        Assert.AreEqual(LakeLayout.SafeHalf, safe.HalfWidth);
                        Assert.AreEqual(here.Count + 1, patches.FindAll(p => p.Field == field && p.Row == row).Count, at);

                        for (double u = -250; u <= 250; u += 5)
                        {
                            double nearest = Math.Max(0, 180 - Math.Abs(u));       // the thick ice along the shore
                            foreach (LakeGate g in here) nearest = Math.Min(nearest, Math.Abs(x + u - g.CentreX));
                            Assert.LessOrEqual(nearest, 43.001, at + $" u {u}");
                        }

                        foreach (LakeGate g in here)
                        {
                            Assert.GreaterOrEqual(g.HalfWidth, 8, at);
                            for (double v = g.StartZ - 40; v < g.EndZ; v += 1)
                            {
                                if (row == 1 && v < g.StartZ) continue;
                                for (double off = -g.HalfWidth + 0.01; off < g.HalfWidth; off += 1.9)
                                {
                                    Assert.IsFalse(LakeLayout.ThinAt(seed, g.CentreX + off, v), at + $": a gate is thick right through ({g.CentreX - x + off}, {v - z})");
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void ThinWithin_SaysWhereItStarts()
        {
            double z = CourseMap.SectionStart(CourseSection.Lake, 0);
            var patches = new List<LakePatch>();
            LakeLayout.PatchesInRect(42, -200, z, 200, z + 380, patches);
            LakePatch p = patches[0];
            double x = 0.5 * (p.MinX + p.MaxX);
            double first = p.StartZ;
            while (!LakeLayout.ThinAt(42, x, first)) first += Quad;

            Assert.IsTrue(LakeLayout.ThinWithin(42, x, p.StartZ - 30, 45, out double at));
            Assert.AreEqual(first, at, 1e-6);
            Assert.IsFalse(LakeLayout.ThinWithin(42, x, p.StartZ - 60, 45, out _), "too far off yet");
            Assert.IsTrue(LakeLayout.ThinWithin(42, x, first + 10, 5, out at));
            Assert.AreEqual(first + 10, at, "on it already");
            Assert.IsFalse(LakeLayout.ThinWithin(42, LakeLayout.SafeX(42, 0, z + 300), z + 300, 160, out _), "never down the safe line");
        }

        // ---- Ice and shore ---------------------------------------------------------------------

        [Test]
        public void TheIce_EndsAtItsShore_AndIsMostlyClear()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes(3))
            {
                int ice = 0, open = 0;
                for (double u = -254; u < 256; u += Quad)
                {
                    for (double v = 2; v < Length; v += Quad)
                    {
                        double shore = LakeLayout.Shore(seed, x + u, z + v);
                        bool isIce = LakeLayout.IceAt(seed, x + u, z + v) > 0;
                        string at = $"seed {seed} lake {cycle}/{lane} ({u}, {v})";
                        Assert.AreEqual(isIce, LakeLayout.IceAt(seed, x + u + 1.9, z + v - 1.9) > 0, at + ": one answer to a cell");
                        if (isIce)
                        {
                            Assert.Less(shore, 0, at);
                            Assert.LessOrEqual(Math.Abs(u), LakeLayout.IceHalf + LakeLayout.ShoreRagged, at);
                            Assert.That(v, Is.InRange(LakeLayout.IceFrom, LakeLayout.IceTo), at);
                        }
                        if (Math.Abs(u) < 180 && v > 170 && v < 1110)
                        {
                            open++;
                            if (isIce) ice++;
                            Assert.Less(shore, 0, at + ": no island or bay out there");
                        }
                    }
                }
                Assert.That(1 - ice / (double)open, Is.InRange(0.02, 0.07), $"seed {seed} lake {cycle}/{lane}: the drifts' share");
            }
        }

        [Test]
        public void TheShore_IsMeasuredInMetres_WithoutAJump()
        {
            foreach (var (seed, _, _, x, z) in Lakes(6))
            {
                for (double u = 20; u < 256; u += 3)
                {
                    foreach (double v in new[] { 60.0, 300, 640, 1000, 1220 })
                    {
                        double here = LakeLayout.Shore(seed, x + u, z + v);
                        Assert.Less(Math.Abs(LakeLayout.Shore(seed, x + u + 1, z + v) - here), 2.5, "no jump");
                        if (here > 1) Assert.AreEqual(0.0, LakeLayout.IceAt(seed, x + u, z + v) * (here > 3 ? 1 : 0), "snow outside it");
                    }
                }
                Assert.AreEqual(100, LakeLayout.Shore(seed, x, z), 15);
                Assert.Less(LakeLayout.Shore(seed, x, z + 640), -150);
                Assert.Greater(LakeLayout.Shore(seed, x + 256, z + 640), 30, "a point is wide enough to ride along");
                Assert.Greater(LakeLayout.Shore(seed, x, z - 500), 500);
            }
        }

        [Test]
        public void TheDrifts_AreSmall_AndNeverWhereTheyWouldSpoilAnything()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes())
            {
                List<LakeArea> areas = All<LakeArea>((a, b, c, d, o) => LakeLayout.AreasInRect(seed, a, b, c, d, o), x, z);
                var seen = new HashSet<(int, int)>();
                for (int i = -45; i < 45; i++)
                {
                    for (int j = 32; j < 287; j++)
                    {
                        if (!Drift(seed, x, z, areas, i, j) || seen.Contains((i, j))) continue;
                        var drift = new List<(int I, int J)> { (i, j) };
                        seen.Add((i, j));
                        for (int k = 0; k < drift.Count; k++)
                        {
                            foreach (var (a, b) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                            {
                                (int, int) next = (drift[k].I + a, drift[k].J + b);
                                if (Drift(seed, x, z, areas, next.Item1, next.Item2) && seen.Add(next)) drift.Add(next);
                            }
                        }
                        Assert.That(drift.Count, Is.InRange(3, 8), $"seed {seed} lake {cycle}/{lane}: a drift at ({i * 4}, {j * 4})");
                        foreach (var (a, b) in drift)
                        {
                            double cx = x + (a + 0.5) * Quad, cz = z + (b + 0.5) * Quad;
                            Assert.IsFalse(LakeLayout.ThinWithin(seed, cx, cz, LakeLayout.KeepFromThin, out _), "no drift slows a rider for the thin ice");
                            foreach (LakeArea area in areas) Assert.IsFalse(area.Contains(cx, cz, 1), $"a drift in the {area.Kind}");
                        }
                    }
                }
                Assert.Greater(seen.Count, 200);
            }
        }

        private static bool Drift(int seed, double x, double z, List<LakeArea> areas, int i, int j)
        {
            double cx = x + (i + 0.5) * Quad, cz = z + (j + 0.5) * Quad;
            if (LakeLayout.IceAt(seed, cx, cz) > 0 || LakeLayout.Shore(seed, cx, cz) > -6) return false;       // ice, or the snow of the shore
            foreach (LakeArea area in areas)
            {
                if ((area.Kind == LakeAreaKind.CurlingApron || area.Kind == LakeAreaKind.FishingApron || area.Kind == LakeAreaKind.Shacks) && area.Contains(cx, cz)) return false;
            }
            return true;
        }

        [Test]
        public void TheGlaciersAnswer_IsTheLakes()
        {
            var noSections = new TerrainFeatureSettings { Sections = false };
            foreach (var (seed, _, _, x, z) in Lakes(3))
            {
                Assert.IsTrue(GlacierLayout.IceVariesAcross(On, z + 640));
                Assert.IsFalse(GlacierLayout.IceVariesAcross(noSections, z + 640));
                Assert.IsTrue(GlacierMesh.MayHoldIce(seed, On, z + 300, z + 556));
                Assert.IsFalse(GlacierMesh.MayHoldIce(seed, On, z + Length + 1, z + Length + 257));
                for (double u = -255; u < 256; u += 7.3)
                {
                    for (double v = 1; v < Length; v += 11.9)
                    {
                        double ice = GlacierLayout.IceAmount(seed, On, x + u, z + v);
                        Assert.AreEqual(LakeLayout.IceAt(seed, x + u, z + v), ice);
                        Assert.AreEqual(ice > 0, GlacierMesh.IsIceUnder(seed, On, x + u, z + v, 256, 65), "drawn as it rides");
                        Assert.AreEqual(0.0, GlacierLayout.IceAmount(seed, noSections, x + u, z + v));
                    }
                }
            }
        }

        // ---- Everybody's places ----------------------------------------------------------------

        [Test]
        public void EveryLake_HasEverybodysPlaces_OfTheSizeTheyNeed()
        {
            int second = 0, lakes = 0;
            foreach (var (seed, cycle, lane, x, z) in Lakes(40))
            {
                LakeArea Get(LakeAreaKind kind, int index, double width, double length)
                {
                    string what = $"seed {seed} lake {cycle}/{lane}: {kind} {index}";
                    Assert.IsTrue(LakeLayout.TryArea(seed, cycle, lane, kind, index, out LakeArea a), what);
                    Assert.AreEqual((kind, index, cycle, lane, LakeLayout.Side(seed, cycle, lane)), (a.Kind, a.Index, a.Cycle, a.Lane, a.Side), what);
                    Assert.AreEqual(width, 2 * a.HalfWidth, 1e-9, what);
                    Assert.AreEqual(length, a.EndZ - a.StartZ, 1e-9, what);
                    Assert.Less(Math.Abs(a.CentreX - x) + a.HalfWidth, 252, what + " is on its own lake");
                    return a;
                }

                Get(LakeAreaKind.Skating, 0, 46, 90);
                Get(LakeAreaKind.Hockey, 0, 26, 56);
                Get(LakeAreaKind.RailSlot, 0, 8, 250);
                Get(LakeAreaKind.Shacks, 0, 70, 140);
                Get(LakeAreaKind.Shacks, 1, 80, 120);
                Get(LakeAreaKind.Shacks, 2, 10, 10);
                Get(LakeAreaKind.Walkway, 0, 8, 32);
                Get(LakeAreaKind.Board, 0, 8, 4);
                Get(LakeAreaKind.Rocks, 0, 33, 30);
                LakeArea apron = Get(LakeAreaKind.CurlingApron, 0, 12, 48), sheet = Get(LakeAreaKind.CurlingSheet, 0, 4.8, 30);
                Assert.That(sheet.StartZ - apron.EndZ, Is.InRange(2, 6), "the sheet starts at the mat's foot");
                Assert.Greater(Math.Abs(sheet.CentreX - apron.CentreX), apron.HalfWidth + sheet.HalfWidth + 2, "and off to one side, out of the way of who does not stop");
                LakeArea brakes = Get(LakeAreaKind.FishingApron, 0, 12, 48), hole = Get(LakeAreaKind.FishingSpot, 0, 8, 10);
                Assert.That(hole.StartZ - brakes.EndZ, Is.InRange(2, 6), "the hole is just below the mat");
                Assert.Greater(Math.Abs(hole.CentreX - brakes.CentreX), brakes.HalfWidth + hole.HalfWidth + 2, "and off to one side as well");
                Assert.IsFalse(LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.Hockey, 1, out _));

                Assert.IsTrue(LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.Cabins, 0, out LakeArea cabins));
                Assert.That((cabins.EndZ - cabins.StartZ) / 22, Is.EqualTo(3).Or.EqualTo(4).Or.EqualTo(5));
                Assert.That(Math.Abs(cabins.CentreX - x), Is.InRange(230, 240), "on a point");

                if (LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.Skating, 1, out _)) second++;
                lakes++;
            }
            Assert.That(second / (double)lakes, Is.InRange(0.35, 0.65), "a second skating area on about half of them");
        }

        [Test]
        public void ThePlaces_AreApart_OnTheirOwnGround_AndWellAwayFromThinIce()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes(40))
            {
                List<LakeArea> areas = All<LakeArea>((a, b, c, d, o) => LakeLayout.AreasInRect(seed, a, b, c, d, o), x, z);
                for (int i = 0; i < areas.Count; i++)
                {
                    LakeArea a = areas[i];
                    string at = $"seed {seed} lake {cycle}/{lane}: {a.Kind} {a.Index}";
                    for (int j = i + 1; j < areas.Count; j++)
                    {
                        LakeArea b = areas[j];
                        bool apart = Math.Abs(a.CentreX - b.CentreX) > a.HalfWidth + b.HalfWidth + 3 || a.StartZ > b.EndZ + 3 || b.StartZ > a.EndZ + 3;
                        Assert.IsTrue(apart, at + $" and {b.Kind} {b.Index}");
                    }

                    bool onSnow = a.Kind == LakeAreaKind.Walkway || a.Kind == LakeAreaKind.Board || a.Kind == LakeAreaKind.Cabins || a.Kind == LakeAreaKind.Rocks;
                    double keep = a.Kind == LakeAreaKind.RailSlot || onSnow ? 0 : LakeLayout.KeepFromThin;
                    for (double px = a.CentreX - a.HalfWidth - keep; px <= a.CentreX + a.HalfWidth + keep; px += 3)
                    {
                        for (double pz = a.StartZ - keep; pz <= a.EndZ + keep; pz += 3)
                        {
                            bool inside = a.Contains(px, pz);
                            if (a.Kind != LakeAreaKind.RailSlot) Assert.IsFalse(LakeLayout.ThinAt(seed, px, pz), at + $": thin ice at ({px - x}, {pz - z})");
                            if (!inside) continue;
                            if (onSnow) Assert.Greater(LakeLayout.Shore(seed, px, pz), 4, at + " stands on the snow");
                            else Assert.Less(LakeLayout.Shore(seed, px, pz), -4, at + " lies on the ice");
                            if (a.Kind == LakeAreaKind.Skating || a.Kind == LakeAreaKind.Hockey || a.Kind == LakeAreaKind.CurlingSheet || a.Kind == LakeAreaKind.FishingSpot)
                                Assert.AreEqual(1.0, LakeLayout.IceAt(seed, px, pz), at + " is all ice");
                            if ((a.Kind == LakeAreaKind.CurlingApron || a.Kind == LakeAreaKind.FishingApron) && Math.Abs(px - a.CentreX) < 5.9 && pz < a.EndZ - 0.1) Assert.AreEqual(0.0, LakeLayout.IceAt(seed, px, pz), at + " is all snow");
                        }
                    }
                }

                // Nothing to wreck on for 80 m below the curling's mat, and below the fishing's
                foreach ((LakeAreaKind kind, double clear) in new[] { (LakeAreaKind.CurlingApron, 20.0), (LakeAreaKind.FishingApron, 6.0) })
                {
                    LakeLayout.TryArea(seed, cycle, lane, kind, 0, out LakeArea apron);
                    foreach (LakeArea a in areas)
                    {
                        if (a.Kind != LakeAreaKind.Shacks || a.EndZ < apron.EndZ || a.StartZ > apron.EndZ + 80) continue;
                        Assert.Greater(Math.Abs(a.CentreX - apron.CentreX), a.HalfWidth + apron.HalfWidth + clear, $"{kind}, seed {seed} lake {cycle}/{lane}");
                    }
                }
            }
        }

        [Test]
        public void TheShacks_StandInRings_WithRoomToRideBetweenThem()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes(40))
            {
                string at = $"seed {seed} lake {cycle}/{lane}";
                List<LakeShack> shacks = All<LakeShack>((a, b, c, d, o) => LakeLayout.ShacksInRect(seed, a, b, c, d, o), x, z);
                Assert.AreEqual(14, shacks.Count, at);
                Assert.AreEqual(10, shacks.FindAll(s => !s.Extra).Count, at + ", 5, 4 and one when light");
                for (int i = 0; i < shacks.Count; i++)
                {
                    LakeShack s = shacks[i];
                    Assert.That(s.Paint, Is.InRange(0, 5));
                    Assert.That(s.Width, Is.InRange(1.5, 2.6));
                    Assert.That(s.Height, Is.InRange(2, 3.5));
                    Assert.IsTrue(LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.Shacks, s.Village, out LakeArea village));
                    Assert.IsTrue(village.Contains(s.X, s.Z, -s.Reach), at + ": inside its village's place");
                    Assert.IsTrue(LakeLayout.Blocks(seed, On, s.X + s.Reach + 1.2, s.Z), "no pickup against a shack");
                    Assert.IsTrue(LakeLayout.BlocksRider(seed, On, s.X, s.Z - s.Reach - 1), "nor a rider");
                    for (int j = i + 1; j < shacks.Count; j++)
                    {
                        LakeShack t = shacks[j];
                        double clear = Math.Sqrt((s.X - t.X) * (s.X - t.X) + (s.Z - t.Z) * (s.Z - t.Z)) - s.Reach - t.Reach;
                        Assert.GreaterOrEqual(clear, 8, at + ": 8 m between two");
                        if (s.Village == t.Village && t.Index == s.Index + 1) Assert.AreNotEqual(s.Paint, t.Paint, "neighbours differ");
                    }
                }
            }
        }

        [Test]
        public void EveryFisher_SitsAtAHole_OutsideAShack()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes())
            {
                string at = $"seed {seed} lake {cycle}/{lane}";
                var fishers = new List<PersonSpot>();
                var few = new List<PersonSpot>();
                LakeLayout.Fishers(seed, x - 256, z, x + 256, z + Length, false, fishers);
                LakeLayout.Fishers(seed, x - 256, z, x + 256, z + Length, true, few);
                List<LakeHole> holes = All<LakeHole>((a, b, c, d, o) => LakeLayout.HolesInRect(seed, a, b, c, d, o), x, z);
                List<LakeShack> shacks = All<LakeShack>((a, b, c, d, o) => LakeLayout.ShacksInRect(seed, a, b, c, d, o), x, z);
                Assert.AreEqual((11, 11, 7), (fishers.Count, holes.Count, few.Count), at);
                var keys = new HashSet<int>();
                for (int i = 0; i < fishers.Count; i++)
                {
                    PersonSpot p = fishers[i];
                    LakeHole hole = holes[i];
                    Assert.AreEqual(PersonActivity.Sit, p.Activity);
                    Assert.AreEqual(0.42f, p.SeatHeight, 1e-6);
                    Assert.IsTrue(p.Fishing);
                    Assert.IsTrue(keys.Add(p.Key), at + ": a key of their own");
                    Assert.AreEqual(PersonLooks.Get(p.Look).Cast, p.Cast);
                    Assert.AreEqual(hole.X - p.X, 0.95 * Math.Sin(p.Yaw), 1e-3, "facing the hole");
                    Assert.AreEqual(hole.Z - p.Z, 0.95 * Math.Cos(p.Yaw), 1e-3, "facing the hole");
                    Assert.AreEqual(1.0, LakeLayout.IceAt(seed, hole.X, hole.Z), at + ": through ice");
                    foreach (LakeShack s in shacks)
                    {
                        double away = Math.Sqrt((s.X - p.X) * (s.X - p.X) + (s.Z - p.Z) * (s.Z - p.Z)) - s.Reach;
                        Assert.Greater(away, 0.9, at + ": clear of every shack");
                        if (s.Village == hole.Village && s.Index == hole.Index) Assert.Less(away, 3, at + ": by their own");
                    }
                }
                foreach (PersonSpot p in few) Assert.IsTrue(shacks.Exists(s => !s.Extra && Math.Abs(s.X - p.X) < 4 && Math.Abs(s.Z - p.Z) < 4), at + ": by a shack that is there when light");
            }
        }

        [Test]
        public void ThePoles_MarkEveryPatch_AndEveryGate()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes())
            {
                string at = $"seed {seed} lake {cycle}/{lane}";
                List<LakePole> poles = All<LakePole>((a, b, c, d, o) => LakeLayout.PolesInRect(seed, a, b, c, d, o), x, z);
                foreach (LakePatch p in All<LakePatch>((a, b, c, d, o) => LakeLayout.PatchesInRect(seed, a, b, c, d, o), x, z))
                {
                    double before = p.MinX;
                    List<LakePole> row = poles.FindAll(o => o.Kind == LakePoleKind.Thin && o.X > p.MinX && o.X < p.MaxX && Math.Abs(o.Z - p.StartZ) < 2);
                    row.Sort((a, b) => a.X.CompareTo(b.X));
                    foreach (LakePole o in row)
                    {
                        Assert.LessOrEqual(o.X - before, 15.01, at + ": no gap in the row to slip through unwarned");
                        Assert.Less(o.Z, p.StartZ, at + ": above the ice it warns of");
                        before = o.X;
                    }
                    Assert.LessOrEqual(p.MaxX - before, 10, at);
                }
                foreach (LakeGate g in All<LakeGate>((a, b, c, d, o) => LakeLayout.GatesInRect(seed, a, b, c, d, o), x, z))
                {
                    List<LakePole> pair = poles.FindAll(o => o.Kind == LakePoleKind.Gate && Math.Abs(o.X - g.CentreX) <= g.HalfWidth && Math.Abs(o.Z - g.StartZ) < 2);
                    Assert.AreEqual(2, pair.Count, at + ": a pair to a gate");
                    Assert.Greater(Math.Abs(pair[0].X - pair[1].X), 14, at);
                }
            }
        }

        [Test]
        public void TheSigns_SayItInTime_AndStandInNobodysWay()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes())
            {
                string at = $"seed {seed} lake {cycle}/{lane}";
                List<LakeSign> signs = All<LakeSign>((a, b, c, d, o) => LakeLayout.SignsInRect(seed, a, b, c, d, o), x, z);
                List<LakePatch> patches = All<LakePatch>((a, b, c, d, o) => LakeLayout.PatchesInRect(seed, a, b, c, d, o), x, z);
                List<LakeArea> areas = All<LakeArea>((a, b, c, d, o) => LakeLayout.AreasInRect(seed, a, b, c, d, o), x, z);
                Assert.AreEqual(1, signs.FindAll(s => s.Kind == LakeSignKind.Ahead).Count, at);
                for (int field = 0; field < 2; field++)
                {
                    double start = patches.Find(p => p.Field == field && p.Row == 0).StartZ;
                    foreach (var (kind, before) in new[] { (LakeSignKind.ThinIce, 90.0), (LakeSignKind.KeepSpeed, 40.0) })
                    {
                        List<LakeSign> row = signs.FindAll(s => s.Kind == kind && Math.Abs(s.Z - (start - before)) < 0.01);
                        Assert.AreEqual(3, row.Count, at);
                        Assert.IsTrue(row.Exists(s => Math.Abs(s.X - LakeLayout.SafeX(seed, x, s.Z)) < 20), at + ": one by the safe line");
                    }
                }
                foreach (LakeSign s in signs)
                {
                    Assert.Greater(Math.Abs(s.X - LakeLayout.SafeX(seed, x, s.Z)), 14, at + ": off the line");
                    if (s.Kind != LakeSignKind.Ahead) foreach (LakeArea a in areas) Assert.IsFalse(a.Contains(s.X, s.Z, 2), at + $": a sign in the {a.Kind}");
                }
            }
        }

        [Test]
        public void TheTrees_KeepOffTheIce_AndApart()
        {
            int trees = 0, lakes = 0;
            foreach (var (seed, cycle, lane, x, z) in Lakes())
            {
                // With the next lane's, whose point it is as well
                var found = new List<TreeLineTree>();
                LakeLayout.TreesInRect(seed, x - 256, z, x + 512, z + Length, found);
                for (int i = 0; i < found.Count; i++)
                {
                    TreeLineTree t = found[i];
                    string at = $"seed {seed} lake {cycle}/{lane} tree at ({t.X - x:F1}, {t.Z - z:F1})";
                    Assert.GreaterOrEqual(LakeLayout.Shore(seed, t.X, t.Z), 11.9, at);
                    Assert.That(t.Height, Is.InRange(8.9, 17.1), at);
                    Assert.That(t.Variant, Is.InRange(0, 7), at);
                    Assert.IsTrue(LakeLayout.IsReserved(seed, On, t.X + 1, t.Z), at);
                    Assert.IsTrue(LakeLayout.BlocksRider(seed, On, t.X + 1, t.Z), at);
                    for (int j = i + 1; j < found.Count; j++)
                    {
                        double dx = t.X - found[j].X, dz = t.Z - found[j].Z;
                        Assert.GreaterOrEqual(dx * dx + dz * dz, 144, at + ": 12 m between two, room to ride through");
                    }
                }
                trees += found.FindAll(t => Math.Abs(t.X - x) < 256).Count;
                lakes++;
            }
            Assert.That(trees / (double)lakes, Is.InRange(80, 220), "wooded, with clearings");
        }

        [Test]
        public void TheCoins_ShowAGate_AndDareAPatch()
        {
            int both = 0, lakes = 0;
            foreach (var (seed, cycle, lane, x, z) in Lakes(40))
            {
                string at = $"seed {seed} lake {cycle}/{lane}";
                List<TerrainFeatures.TrailCoin> coins = All<TerrainFeatures.TrailCoin>((a, b, c, d, o) => LakeLayout.CoinsInRect(seed, a, b, c, d, o), x, z);
                List<TerrainFeatures.TrailCoin> first = coins.FindAll(c => c.Z < z + 460), second = coins.FindAll(c => c.Z >= z + 460);
                Assert.AreEqual(8, first.Count, at);
                foreach (TerrainFeatures.TrailCoin c in first) Assert.IsFalse(LakeLayout.ThinAt(seed, c.X, c.Z), at + ": the first trail shows the way through");
                if (second.Count > 0)
                {
                    Assert.AreEqual(8, second.Count, at);
                    Assert.That(second.FindAll(c => LakeLayout.ThinAt(seed, c.X, c.Z)).Count, Is.InRange(4, 5), at + ": the second lies right across");
                    both++;
                }
                foreach (List<TerrainFeatures.TrailCoin> trail in new[] { first, second })
                {
                    for (int i = 1; i < trail.Count; i++) Assert.AreEqual((trail[0].X, trail[0].Z + 10 * i), (trail[i].X, trail[i].Z), at);
                }
                lakes++;
            }
            Assert.AreEqual(lakes, both, "both on every lake");
        }

        // ---- The rest of the mountain ----------------------------------------------------------

        [Test]
        public void ScatteredThings_KeepOffTheIce_ButTheCouloirsSignsHaveRoom()
        {
            foreach (var (seed, _, _, x, z) in Lakes(8))
            {
                for (double u = -255; u < 256; u += 6.1)
                {
                    for (double v = 1; v < Length; v += 7.3)
                    {
                        bool reserved = LakeLayout.IsReserved(seed, On, x + u, z + v);
                        if (LakeLayout.Shore(seed, x + u, z + v) < 11.9) Assert.IsTrue(reserved, $"({u}, {v})");
                        if (v > 1196 && v < 1240) Assert.IsFalse(reserved, $"the far bank is the signs' ({u}, {v})");
                        if (reserved) Assert.IsTrue(TerrainFeatures.IsReserved(seed, On, x + u, z + v));
                        Assert.IsTrue(LakeLayout.BlocksPark(seed, On, x + u, z + v));
                    }
                }
                Assert.IsFalse(LakeLayout.IsReserved(seed, On, x, z - 30), "the lake's own name stands there");
                Assert.IsFalse(LakeLayout.BlocksPark(seed, On, x, z - 1));
            }
        }

        [Test]
        public void Nothing_WithoutTheSection()
        {
            double z = CourseMap.SectionStart(CourseSection.Lake, 0);
            foreach (TerrainFeatureSettings s in new[] { null, new TerrainFeatureSettings { Sections = false }, new TerrainFeatureSettings { Enabled = false } })
            {
                Assert.IsFalse(LakeLayout.On(s));
                for (double v = 5; v < Length; v += 50)
                {
                    Assert.IsFalse(LakeLayout.IsReserved(42, s, 0, z + v) || LakeLayout.BlocksPark(42, s, 0, z + v) || LakeLayout.Blocks(42, s, 100, z + v)
                        || LakeLayout.BlocksRider(42, s, 100, z + v));
                }
            }
            var none = new List<LakeArea>();
            LakeLayout.AreasInRect(42, 0, 0, 500, 9000, none);
            LakeLayout.AreasInRect(42, 500, z, 0, z + 900, none);
            LakeLayout.AreasInRect(42, 0, z, 500, z + 900, null);
            Assert.AreEqual(0, none.Count);
        }

        [Test]
        public void EverywhereNearby_ThereIsSomewhereToStandUp()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes())
            {
                for (double u = -250; u <= 250; u += 9.7)
                {
                    for (double v = 1; v < Length; v += 8.9)
                    {
                        double px = x + u, pz = z + v;
                        double open = LakeLayout.NearestOpenX(seed, px, pz);
                        string at = $"seed {seed} lake {cycle}/{lane} ({u}, {v})";
                        Assert.IsFalse(LakeLayout.BlocksRider(seed, On, open, pz), at);
                        if (!LakeLayout.BlocksRider(seed, On, px, pz)) Assert.AreEqual(px, open, at + ": where they are, when that will do");

                        // As the search does it: from there straight down or beside, within 60 m of where they were
                        double nearest = Math.Abs(open - px);
                        for (double down = 2; down <= 12 && nearest > 45; down += 2) nearest = Math.Min(nearest, Math.Abs(LakeLayout.NearestOpenX(seed, px, pz + down) - px) + down);
                        Assert.LessOrEqual(nearest, 60, at);
                        Assert.IsFalse(LakeLayout.ThinWithin(seed, open, pz, LakeLayout.Runway - Quad, out _), at + ": with a run-up to the next thin ice");
                    }
                }
            }
        }

        [Test]
        public void OutOfTheWater_IsStraightOn_PastTheField()
        {
            foreach (var (seed, cycle, lane, x, z) in Lakes())
            {
                foreach (LakePatch p in All<LakePatch>((a, b, c, d, o) => LakeLayout.PatchesInRect(seed, a, b, c, d, o), x, z))
                {
                    for (double px = p.MinX + 1; px < p.MaxX; px += 3)
                    {
                        for (double pz = p.StartZ + 1; pz < p.EndZ; pz += 8)
                        {
                            string at = $"seed {seed} lake {cycle}/{lane} ({px - x}, {pz - z})";
                            Assert.IsTrue(LakeLayout.TryOutOfWater(seed, px, pz, out double ox, out double oz), at);
                            Assert.That(oz - pz, Is.InRange(LakeLayout.WaterClear, 140.0), at + ": always further down");
                            Assert.LessOrEqual(Math.Abs(ox - px), 6, at + ": the way they were going");
                            Assert.IsFalse(LakeLayout.BlocksRider(seed, On, ox, oz), at);
                            Assert.Less(LakeLayout.Shore(seed, ox, oz), -2, at + ": on the ice");
                            Assert.IsFalse(LakeLayout.ThinWithin(seed, ox, oz, 150, out _), at + ": nobody goes in twice running");
                        }
                    }
                }
                Assert.IsFalse(LakeLayout.TryOutOfWater(seed, x, z + 200, out _, out _), "not on thick ice");
                Assert.IsFalse(LakeLayout.TryOutOfWater(seed, x, z + 600, out _, out _));
                Assert.IsFalse(LakeLayout.TryOutOfWater(seed, x, z - 200, out _, out _));
            }
        }

        [Test]
        public void ChunksAgree_WithOneBigArea()
        {
            foreach (var (seed, cycle, lane, _, z) in Lakes(2))
            {
                if (cycle == 2 || lane != 0) continue;
                Same<LakeShack>((a, b, c, d, o) => LakeLayout.ShacksInRect(seed, a, b, c, d, o), z);
                Same<LakeHole>((a, b, c, d, o) => LakeLayout.HolesInRect(seed, a, b, c, d, o), z);
                Same<LakePole>((a, b, c, d, o) => LakeLayout.PolesInRect(seed, a, b, c, d, o), z);
                Same<LakeSign>((a, b, c, d, o) => LakeLayout.SignsInRect(seed, a, b, c, d, o), z);
                Same<TreeLineTree>((a, b, c, d, o) => LakeLayout.TreesInRect(seed, a, b, c, d, o), z);
                Same<PersonSpot>((a, b, c, d, o) => LakeLayout.Fishers(seed, a, b, c, d, false, o), z);
                Same<TerrainFeatures.TrailCoin>((a, b, c, d, o) => LakeLayout.CoinsInRect(seed, a, b, c, d, o), z);
            }
        }

        // The chunks of the grid over two lanes' lakes hold each thing once between them, whatever else was asked meanwhile
        private static void Same<T>(Action<double, double, double, double, List<T>> inRect, double z)
        {
            int c0 = (int)Math.Floor(z / 256), c1 = c0 + 6;
            var whole = new List<T>();
            var pieces = new List<T>();
            inRect(-640, c0 * 256 - 128, 640, c1 * 256 + 128, whole);
            for (int cz = c1; cz >= c0; cz--)
            {
                for (int other = 0; other < 8; other++) LakeLayout.IceAt(999 + other, 0, z + 500);     // other runs' lakes, to drive these out of memory
                for (int cx = -2; cx <= 2; cx++)
                {
                    inRect(cx * 256 - 128, cz * 256 - 128, cx * 256 + 128, cz * 256 + 128, pieces);
                }
            }
            Assert.Greater(whole.Count, 0, typeof(T).Name);
            CollectionAssert.AreEquivalent(whole, pieces, typeof(T).Name);
        }

        [Test]
        public void TheRail_KeepsToItsPlace()
        {
            double z = CourseMap.SectionStart(CourseSection.Lake, 0);
            var lines = new List<RailLineSpec>();
            LakeLayout.RailLines(42, On, -300, z, 300, z + Length, lines);
            Assert.Greater(lines.Count, 0);
            foreach (RailLineSpec line in lines)
            {
                Assert.IsTrue(LakeLayout.TryArea(42, 0, LakeLayout.LaneOf(line.X[0]), LakeAreaKind.RailSlot, 0, out LakeArea slot));
                Assert.IsTrue(slot.Contains(line.X[0], line.Z[0]) && slot.Contains(line.X[line.X.Length - 1], line.Z[line.Z.Length - 1]), "a rail keeps to its place");
            }
        }

        [Test]
        public void WhoRunsAfterARider_GoesRoundTheShacks()
        {
            var settings = new TerrainFeatureSettings();
            var shacks = new List<LakeShack>();
            double top = CourseMap.SectionStart(CourseSection.Lake, 0);
            int straight = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                shacks.Clear();
                LakeLayout.ShacksInRect(seed, -256, top, 256, top + CourseMap.LakeLength, shacks);
                foreach (double across in new[] { -140.0, -110, -90, -70, 70, 90, 110, 140 })
                {
                    // A rider straight down the lake, and somebody 80 m behind who runs at them
                    double x = across, z = top + 20;
                    for (double rider = top + 100; rider < top + CourseMap.LakeLength; rider += 0.5)
                    {
                        double toX = across, toZ = rider;
                        if (LakeLayout.TryWayRound(seed, settings, x, z, toX, toZ, out double roundX, out double roundZ))
                        {
                            toX = roundX;
                            toZ = roundZ;
                        }
                        double dx = toX - x, dz = toZ - z, far = Math.Sqrt(dx * dx + dz * dz);
                        if (far > 1e-6)
                        {
                            x += dx / far * 0.5;
                            z += dz / far * 0.5;
                        }
                        foreach (LakeShack o in shacks)
                        {
                            if (Inside(o, x, z)) Assert.Fail($"seed {seed}: through the shack at {o.X:0} {o.Z:0}");
                            if (Inside(o, across, rider)) straight++;
                        }
                    }
                }
            }
            Assert.Greater(straight, 0, "some stood in the way");
        }

        private static bool Inside(LakeShack o, double x, double z)
        {
            double dx = x - o.X, dz = z - o.Z, sin = Math.Sin(o.Yaw), cos = Math.Cos(o.Yaw);
            return Math.Abs(dx * cos - dz * sin) < 0.5 * o.Width && Math.Abs(dx * sin + dz * cos) < 0.5 * o.Length;
        }
    }
}
