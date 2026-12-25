using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests
{
    /// <summary>Where the snow tunnels are, and what keeps off them.</summary>
    public class SnowTunnelLayoutTests
    {
        private static readonly int[] Seeds = { 1, 7, 42, 777, 1234, 31337 };
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        private static readonly (SnowTunnelPlace Place, CourseSection Section)[] Places =
        {
            (SnowTunnelPlace.Glacier, CourseSection.Glacier), (SnowTunnelPlace.Couloir, CourseSection.Couloir), (SnowTunnelPlace.TreeLine, CourseSection.TreeLine)
        };

        private static List<SnowTunnel> Of(int seed, CourseSection section, int cycle = 0, double half = 900)
        {
            var found = new List<SnowTunnel>();
            SnowTunnelLayout.InRect(seed, S, -half, CourseMap.SectionStart(section, cycle), half, CourseMap.SectionEnd(section, cycle), found);
            return found;
        }

        private static IEnumerable<SnowTunnel> All(double half = 900) => Seeds.SelectMany(seed => Places.SelectMany(p => Of(seed, p.Section, 0, half)));

        [Test]
        public void EveryPlaceHasThem_AndThereIsAlwaysOneNotFarOff()
        {
            foreach (int seed in Seeds)
            {
                foreach ((SnowTunnelPlace place, CourseSection section) in Places)
                {
                    for (int cycle = 0; cycle < 2; cycle++)
                    {
                        List<SnowTunnel> tunnels = Of(seed, section, cycle, 1500);
                        Assert.That(tunnels, Is.Not.Empty, $"{seed} {place} {cycle}");
                        Assert.That(tunnels.All(t => t.Place == place && t.Cycle == cycle));
                        double nearest = tunnels.Min(t => Math.Abs(t.CentreX(t.StartZ)));
                        Assert.That(nearest, Is.LessThan(place == SnowTunnelPlace.Glacier ? 300 : place == SnowTunnelPlace.Couloir ? 500 : 700), $"{seed} {place} {cycle}");
                    }
                }
            }
        }

        [Test]
        public void TheyAreAboutFiveHundredMetres_OnTheSnowsGrid_WhollyInTheirSection()
        {
            foreach (SnowTunnel t in All())
            {
                Assert.That(t.EndZ - t.StartZ, Is.InRange(478, 530));
                Assert.That(t.StartZ / 4 % 1, Is.EqualTo(0));
                Assert.That(t.EndZ / 4 % 1, Is.EqualTo(0));
                CourseSection section = Places.First(p => p.Place == t.Place).Section;
                Assert.That(t.TopZ - SnowTunnelLayout.KeepAbove - 20, Is.GreaterThan(CourseMap.SectionStart(section, t.Cycle)));
                Assert.That(t.FootZ + SnowTunnelLayout.KeepBelow + 20, Is.LessThan(CourseMap.SectionEnd(section, t.Cycle)));
            }
        }

        [Test]
        public void ItIsTheSame_WhoeverAsks()
        {
            foreach (int seed in Seeds.Take(3))
            {
                foreach ((SnowTunnelPlace _, CourseSection section) in Places)
                {
                    foreach (SnowTunnel t in Of(seed, section))
                    {
                        for (double z = t.TopZ + 1; z < t.FootZ; z += 37)
                        {
                            Assert.That(SnowTunnelLayout.TryLine(seed, t.CentreX(z) + 5, z, out SnowTunnel same), $"{section} {z}");
                            Assert.That((same.Line, same.StartZ, same.EndZ), Is.EqualTo((t.Line, t.StartZ, t.EndZ)));

                            // A chunk that only has a bit of it finds it as well
                            var found = new List<SnowTunnel>();
                            SnowTunnelLayout.InRect(seed, S, t.CentreX(z) - 2, z - 2, t.CentreX(z) + 2, z + 2, found);
                            Assert.That(found.Count(f => f.Line == t.Line && f.Place == t.Place), Is.EqualTo(1));
                        }
                    }
                }
            }
        }

        [Test]
        public void TheChunksPieces_CoverItOnce()
        {
            foreach (SnowTunnel t in All(500))
            {
                var pieces = new List<(double From, double To)>();
                for (int cz = (int)Math.Floor(t.TopZ / 256) - 1; cz * 256 < t.FootZ + 256; cz++)
                {
                    for (int cx = -4; cx <= 4; cx++) SnowTunnelLayout.Pieces(in t, cx * 256 - 128, cz * 256 - 128, cx * 256 + 128, cz * 256 + 128, 48, pieces);
                }
                pieces.Sort();
                Assert.That(pieces[0].From, Is.EqualTo(t.TopZ));
                Assert.That(pieces[pieces.Count - 1].To, Is.EqualTo(t.FootZ));
                for (int i = 0; i < pieces.Count; i++)
                {
                    Assert.That(pieces[i].To - pieces[i].From, Is.InRange(4, 48));
                    if (i > 0) Assert.That(pieces[i].From, Is.EqualTo(pieces[i - 1].To));
                }
            }
        }

        [Test]
        public void SwitchedOff_ThereAreNone()
        {
            var off = new TerrainFeatureSettings { SnowTunnels = false };
            var found = new List<SnowTunnel>();
            SnowTunnelLayout.InRect(42, off, -900, 9000, 900, 21000, found);
            Assert.That(found, Is.Empty);
            SnowTunnel t = Of(42, CourseSection.Glacier)[0];
            Assert.That(SnowTunnelLayout.IsReserved(42, off, t.CentreX(t.StartZ), t.StartZ), Is.False);
            Assert.That(SnowTunnelLayout.IsReserved(42, S, t.CentreX(t.StartZ), t.StartZ), Is.True);
        }

        [Test]
        public void OnTheGlacier_NoCrevasseIsUnderIt_AndItsFloorIsSnow()
        {
            foreach (int seed in Seeds)
            {
                foreach (SnowTunnel t in Of(seed, CourseSection.Glacier))
                {
                    for (double z = t.TopZ - 30; z <= t.FootZ + 30; z += 2)
                    {
                        for (double u = -t.Shape.Outer; u <= t.Shape.Outer; u += 0.8)
                        {
                            Assert.That(GlacierLayout.IsCrevasse(seed, S, t.CentreX(z) + u, z), Is.False, $"{seed} {z} {u}");
                        }
                        Assert.That(GlacierLayout.IceUnderfoot(seed, S, t.CentreX(z) + 2, z), Is.EqualTo(0).Within(z > t.TopZ && z < t.FootZ ? 0 : 1));
                    }
                }
            }
        }

        [Test]
        public void ItIsRoomy_AndThereIsAWayPast()
        {
            foreach (SnowTunnelPlace place in Enum.GetValues(typeof(SnowTunnelPlace)))
            {
                SnowTunnelShape shape = SnowTunnelShape.Of(place);
                Assert.That(2 * shape.Half, Is.GreaterThanOrEqualTo(12));
                Assert.That(shape.High, Is.GreaterThanOrEqualTo(6.5));
            }
            foreach (int seed in Seeds)
            {
                foreach (SnowTunnel t in Of(seed, CourseSection.Couloir))
                {
                    for (double z = t.TopZ; z <= t.FootZ; z += 8)
                    {
                        double middle = t.CentreX(z), foot = t.Shape.Outer * SnowTunnel.Widen(t.Drift(z));
                        Assert.That(CourseMap.TryGetGully(seed, middle, z, out CouloirGully gully));
                        Assert.That(middle - foot - gully.FloorLeftX, Is.GreaterThan(3), $"{seed} {z}");
                        Assert.That(gully.FloorRightX - middle - foot, Is.GreaterThan(3), $"{seed} {z}");
                    }
                }
            }
        }

        [Test]
        public void InTheTreeLine_NoTrunkIsInItOrLeansOverIt()
        {
            var trees = new List<TreeLineTree>();
            foreach (int seed in Seeds)
            {
                foreach (SnowTunnel t in Of(seed, CourseSection.TreeLine))
                {
                    double x = t.CentreX(0.5 * (t.TopZ + t.FootZ));
                    trees.Clear();
                    CourseMap.TreesInRect(seed, x - 60, t.TopZ - 20, x + 60, t.FootZ + 20, trees);
                    Assert.That(trees, Is.Not.Empty);
                    foreach (TreeLineTree tree in trees) Assert.That(Math.Abs(t.Across(tree.X, tree.Z)), Is.GreaterThan(t.Shape.Outer + 2), $"{seed} {tree.X} {tree.Z}");
                }
            }
        }

        [Test]
        public void EverythingElseKeepsOff()
        {
            var rails = new List<RailLineSpec>();
            var crags = new List<Crag>();
            var rocks = new List<GreatRock>();
            var cabins = new List<AFrameCabin>();
            var belts = new List<SnowBelt>();
            foreach (int seed in Seeds)
            {
                foreach ((SnowTunnelPlace _, CourseSection section) in Places)
                {
                    foreach (SnowTunnel t in Of(seed, section, 0, 500))
                    {
                        double x = t.CentreX(0.5 * (t.StartZ + t.EndZ)), x0 = x - 50, x1 = x + 50, z0 = t.TopZ - 40, z1 = t.FootZ + 40;
                        rails.Clear();
                        crags.Clear();
                        rocks.Clear();
                        cabins.Clear();
                        belts.Clear();
                        RailLineLayout.LinesInRect(seed, S, x0, z0, x1, z1, rails);
                        CourseMap.CouloirRailLines(seed, S, x0, z0, x1, z1, rails);
                        CragLayout.InRect(seed, S, x0, z0, x1, z1, crags);
                        GreatRockLayout.InRect(seed, S, x0, z0, x1, z1, rocks);
                        AFrameLayout.InRect(seed, S, x0, z0, x1, z1, cabins);
                        SnowBeltLayout.InRect(seed, S, x0, z0, x1, z1, belts);
                        foreach (RailLineSpec rail in rails)
                        {
                            for (int k = 0; k + 1 < rail.X.Length; k++)
                            {
                                for (double at = 0; at <= 1; at += 0.05)
                                {
                                    double rx = rail.X[k] + (rail.X[k + 1] - rail.X[k]) * at, z = rail.Z[k] + (rail.Z[k + 1] - rail.Z[k]) * at;
                                    Assert.That(Free(in t, rx, z, 1), $"rail {seed} {section} {rx} {z}");
                                }
                            }
                        }
                        foreach (Crag c in crags) Assert.That(Free(in t, c.X, c.Z, 3), $"crag {seed} {section} {c.X} {c.Z}");
                        foreach (GreatRock r in rocks) Assert.That(Free(in t, r.Shape.X, r.Shape.Z, 3), $"rock {seed} {section} {r.Shape.X} {r.Shape.Z}");
                        foreach (AFrameCabin c in cabins) Assert.That(Free(in t, c.X, c.Z, 3), $"cabin {seed} {section} {c.X} {c.Z}");
                        foreach (SnowBelt b in belts) Assert.That(Free(in t, b.X, b.Z, 3), $"belt {seed} {section} {b.X} {b.Z}");

                        for (double z = t.TopZ - 10; z < t.FootZ + 10; z += 41)
                        {
                            for (double u = -10; u <= 10; u += 5)
                            {
                                double px = t.CentreX(z) + u;
                                Assert.That(TerrainFeatures.IsReserved(seed, S, px, z), $"{seed} {section} {u} {z}");
                                Assert.That(TerrainFeatures.BlocksPark(seed, S, px, z), $"{seed} {section} {u} {z}");
                                Assert.That(CragLayout.Blocks(seed, S, px, z, 0) || GreatRockLayout.Blocks(seed, S, px, z, 0) || LiftLayout.IsReserved(seed, S, px, z), Is.False, $"{seed} {section} {u} {z}");
                            }
                        }
                    }
                }
            }
        }

        private static bool Free(in SnowTunnel t, double x, double z, double off)
        {
            return z < t.TopZ - 4 || z > t.FootZ + 4 || Math.Abs(t.Across(x, z)) > t.Shape.Outer + off;
        }

        [Test]
        public void TheHump_IsHighEnoughOverTheHollow_ToHideABoulder()
        {
            foreach (SnowTunnel t in All(500))
            {
                double z = 0.5 * (t.StartZ + t.EndZ), wide = SnowTunnel.Widen(t.Drift(z)), last = double.MaxValue;
                for (double u = 0; u < t.Shape.Outer + 1; u += 0.25)
                {
                    double x = t.CentreX(z) + u * wide, heap = t.HeapAt(x, z);
                    Assert.That(heap, Is.LessThanOrEqualTo(last + 1e-6), "highest in the middle");
                    last = heap;
                    if (t.Covers(x, z)) Assert.That(new AvalancheRider { Heap = (float)heap }.IsOver(AvalancheSim.MaxRadius), $"{t.Place} at {u}");
                }
                Assert.That(t.HeapAt(t.CentreX(z), z), Is.EqualTo(t.Shape.Top).Within(1e-6));
                Assert.That(last, Is.EqualTo(0), "nothing beside it");

                // Between the ridges it is open to the sky: there is nothing to be on top of
                double lead = t.StartZ - 5;
                Assert.That(t.Covers(t.CentreX(lead), lead), Is.False);
                Assert.That(t.HeapAt(t.CentreX(lead), lead), Is.EqualTo(0));
                Assert.That(t.HeapAt(t.CentreX(lead) + (t.Shape.Half + 0.5) * SnowTunnel.Widen(t.Drift(lead)), lead), Is.GreaterThan(1), "a ridge");
            }
        }

        [Test]
        public void ARiderIsPutBack_OnTheFloorOrBesideIt()
        {
            foreach (SnowTunnel t in All(500))
            {
                for (double z = t.TopZ + 3; z < t.FootZ; z += 29)
                {
                    for (double u = -14; u <= 14; u += 1.5)
                    {
                        double x = t.CentreX(z) + u * SnowTunnel.Widen(t.Drift(z));
                        double inside = t.Across(SnowTunnelLayout.NearestOpenX(t.Seed, S, x, z, true), z), outside = t.Across(SnowTunnelLayout.NearestOpenX(t.Seed, S, x, z, false), z);
                        if (Math.Abs(u) < t.Shape.Half) Assert.That(Math.Abs(inside), Is.LessThan(t.Shape.Flat));
                        Assert.That(Math.Abs(outside), Is.GreaterThan(t.Shape.Outer + 0.5));
                        Assert.That(SnowTunnelLayout.BlocksRider(t.Seed, S, t.CentreX(z) + inside * SnowTunnel.Widen(t.Drift(z)), z), Is.EqualTo(Math.Abs(inside) > t.Shape.Flat && Math.Abs(inside) < t.Shape.Outer + 0.8));
                    }
                }
            }
        }

        [Test]
        public void WhoChases_RunsInAtTheMouth_OrPastIt()
        {
            foreach (SnowTunnel t in All(500))
            {
                double z = t.StartZ + 200, x = t.CentreX(z), above = t.TopZ - 30;

                // After a rider inside: by the mouth
                Assert.That(SnowTunnelLayout.TryWayRound(t.Seed, S, t.CentreX(above) + 20, above, false, x, z, true, out double wx, out double wz));
                Assert.That(Math.Abs(t.Across(wx, wz)), Is.LessThan(t.Shape.Flat));
                Assert.That(wz, Is.EqualTo(t.TopZ + 2));

                // After one beside it, from above on the other side: past it, not through it
                Assert.That(SnowTunnelLayout.TryWayRound(t.Seed, S, t.CentreX(above) - 5, above, false, x + 1.1 * (t.Shape.Outer + 3), z, false, out wx, out wz));
                Assert.That(t.Across(wx, wz), Is.GreaterThan(t.Shape.Outer));

                // Both inside: nothing between them
                Assert.That(SnowTunnelLayout.TryWayRound(t.Seed, S, t.CentreX(z - 50), z - 50, true, x, z, true, out _, out _), Is.False);
            }
        }

        [Test]
        public void TheCoins_LeadIn_AndWindUpBothWalls_WhereABoardGoes()
        {
            var coins = new List<SnowTunnelCoin>();
            foreach (SnowTunnel t in All(500))
            {
                coins.Clear();
                SnowTunnelLayout.Coins(in t, -5000, 0, 5000, 1e6, coins);
                Assert.That(coins.Count, Is.InRange(40, 90));
                Assert.That(coins.Count(c => c.Z < t.TopZ), Is.GreaterThanOrEqualTo(3));
                Assert.That(coins.Max(c => t.Across(c.X, c.Z)), Is.GreaterThan(t.Shape.BankU - 1.2));
                Assert.That(coins.Min(c => t.Across(c.X, c.Z)), Is.LessThan(1.2 - t.Shape.BankU));
                foreach (SnowTunnelCoin c in coins)
                {
                    double u = t.Across(c.X, c.Z);
                    Assert.That(Math.Abs(u), Is.LessThan(t.Shape.BankU));
                    Assert.That(c.Up - t.Shape.BankRise(u), Is.InRange(0.4, 0.75));
                }

                // The chunks lay every one of them once
                var parts = new List<SnowTunnelCoin>();
                for (int cz = (int)Math.Floor(t.TopZ / 256) - 1; cz * 256 < t.FootZ + 256; cz++)
                {
                    for (int cx = -4; cx <= 4; cx++) SnowTunnelLayout.Coins(in t, cx * 256 - 128, cz * 256 - 128, cx * 256 + 128, cz * 256 + 128, parts);
                }
                Assert.That(parts.Count, Is.EqualTo(coins.Count));
            }
        }
    }
}
