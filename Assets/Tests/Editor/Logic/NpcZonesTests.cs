using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Riders in the high country: only in the sections with a line that runs clean, and down every one of
    /// those lines from end to end without meeting a trunk, a rock, a gully's wall, a rail or a crag, even when
    /// they give way, swerve and flee on it.
    /// </summary>
    [TestFixture]
    public class NpcZonesTests
    {
        private static readonly int[] Seeds = { 42, 777 };
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        [Test]
        public void RidersRide_InSevenSections_AndNeverOnTheGlacier_TheCliffs_InTownOrAtTheLodge()
        {
            foreach (CourseSection section in Enum.GetValues(typeof(CourseSection)))
            {
                bool rides = section == CourseSection.Moguls || section == CourseSection.TreeLine || section == CourseSection.Couloir
                    || section == CourseSection.Boulders || section == CourseSection.TrickPark || section == CourseSection.Lake
                    || section == CourseSection.IceRiver;
                Assert.AreEqual(rides, NpcZones.Count(section) > 0, section.ToString());
                Assert.LessOrEqual(NpcZones.Count(section), NpcSpawnRules.MaxActive);
                Assert.That(NpcZones.TopSpeed(section), Is.InRange(NpcSteering.MinSpeed, NpcSteering.MaxSpeed));
                if (section == CourseSection.Mountain) continue;

                for (int cycle = 0; cycle < 3; cycle++)
                {
                    double start = CourseMap.SectionStart(section, cycle), end = CourseMap.SectionEnd(section, cycle);
                    Assert.AreEqual(rides, NpcZones.TryGetZone((start + end) / 2, out NpcZone zone), section + " " + cycle);
                    if (!rides) continue;
                    Assert.AreEqual(section, zone.Section);
                    Assert.AreEqual(start, zone.Start, 1e-6);
                    Assert.AreEqual(end, zone.End, 1e-6);
                    Assert.AreEqual(end - NpcZones.StopShort, zone.StopZ, 0.5);
                    Assert.AreEqual(section == CourseSection.Moguls, zone.Overtaking, "only the moguls have room to pass");
                }
            }

            Assert.IsFalse(NpcZones.TryGetZone(2000, out _), "the mountain above is no zone");
            Assert.IsFalse(NpcZones.TryGetZone(double.NaN, out _));
            Assert.IsFalse(NpcZones.TryGetLine(42, 0, 2000, 2020, out double x, out _));
            Assert.AreEqual(0, x);
        }

        [Test]
        public void TheWarning_ThePlayerIsComing_FillsAZoneBeforeTheyReachIt()
        {
            double start = CourseMap.SectionStart(CourseSection.TreeLine, 0);
            Assert.AreEqual(NpcZones.Count(CourseSection.TreeLine), NpcSpawnRules.DesiredOnCourse(start + 200));
            double town = CourseMap.SectionEnd(CourseSection.Town, 0);
            Assert.AreEqual(0, NpcSpawnRules.DesiredOnCourse(town - 300), "nobody in the town");

            double moguls = CourseMap.SectionStart(CourseSection.Moguls, 0);
            Assert.AreEqual(NpcZones.Count(CourseSection.Moguls), NpcSpawnRules.DesiredOnCourse(moguls - NpcZones.Approach + 5));
            Assert.AreEqual(0, NpcSpawnRules.DesiredOnCourse(moguls - NpcZones.Approach - 50));
        }

        [Test]
        public void NobodyRides_OverACrevasseOfAnyKind_NorAtTheFootOfTheIce()
        {
            // The holes at the foot of the field come nearer to the next section than the others: its riders must not wait there
            var crevasses = new List<Crevasse>();
            foreach (int seed in new[] { 1, 42, 2026 })
            {
                crevasses.Clear();
                GlacierLayout.CrevassesInRect(seed, new TerrainFeatureSettings(), -600, GlacierLayout.StartZ, 600,
                    GlacierLayout.StartZ + CourseMap.CycleLength + 1400, crevasses);
                int kinds = 0, foot = 0;
                foreach (Crevasse c in crevasses)
                {
                    kinds |= 1 << (int)c.Kind;
                    if (c.Row >= GlacierLayout.FootRow) foot++;
                    for (double z = c.MinZ; z <= c.MaxZ; z += 4)
                    {
                        Assert.IsFalse(NpcZones.TryGetZone(z, out _), c.Kind + " at " + z);
                        Assert.AreEqual(0, NpcSpawnRules.DesiredCount((float)z), c.Kind + " at " + z);
                        Assert.IsFalse(Modes.RescuePlan.MayWaitAt(z), "nor lies waiting for the toboggan: " + c.Kind + " at " + z);
                    }
                }
                Assert.AreEqual(63, kinds, "every kind");
                Assert.Greater(foot, 5);
            }
        }

        [Test]
        public void TheTreeLine_IsRiddenClean()
        {
            var trees = new List<TreeLineTree>();
            Ride(CourseSection.TreeLine, (seed, x, z) => CourseMap.NearestTree(seed, x, z, 3, trees) < 1.0 ? "a tree" : null);
        }

        [Test]
        public void TheCouloir_IsRiddenClean()
        {
            var lines = new List<RailLineSpec>();
            int ridden = 0;
            Ride(CourseSection.Couloir, (seed, x, z) =>
            {
                if (!CourseMap.TryGetGully(seed, x, z, out CouloirGully gully)) return "no gully";
                if (!gully.OnFloor) return "a gully's wall";

                // The steel cables down some gullies, looked for every so often
                if (ridden++ % 10 != 0) return null;
                lines.Clear();
                SectionLayouts.RailLines(seed, Settings, x - 40, z - 120, x + 40, z + 40, lines);
                return NearRail(lines, x, z, 0.8) ? "a cable" : null;
            });
        }

        // What stands on the far side of the jump gaps is in the middle of both: they pass beside it, and still off every trunk and wall
        [Test]
        public void TheLandingsOfTheJumpGaps_AreRiddenPast()
        {
            var trees = new List<TreeLineTree>();
            Ride(CourseSection.TreeLine, (seed, x, z) =>
                CourseMap.NearestTree(seed, x, z, 3, trees) < 1.0 ? "a tree" : JumpGapLips.BlocksLanding(seed, Settings, x, z, 0) ? "a landing" : null, null, Settings);
            Ride(CourseSection.Couloir, (seed, x, z) =>
            {
                if (!CourseMap.TryGetGully(seed, x, z, out CouloirGully gully)) return "no gully";
                if (!gully.OnFloor) return "a gully's wall";
                return JumpGapLips.BlocksLanding(seed, Settings, x, z, 0.3) ? "a landing" : null;
            }, null, Settings);
        }

        [Test]
        public void TheBoulders_AreRiddenClean()
        {
            var rocks = new List<BoulderRock>();
            Ride(CourseSection.Boulders, (seed, x, z) =>
            {
                rocks.Clear();
                BoulderFieldLayout.RocksInRect(seed, Settings, x - 10, z - 10, x + 10, z + 10, rocks);
                foreach (BoulderRock rock in rocks)
                {
                    double dx = rock.X - x, dz = rock.Z - z;
                    if (rock.Solid && Math.Sqrt(dx * dx + dz * dz) < rock.Radius + 0.7) return "a boulder";
                }
                return null;
            });
        }

        [Test]
        public void TheLake_IsRiddenDownItsSafeLine_ByOneRider()
        {
            Assert.AreEqual(1, NpcZones.Count(CourseSection.Lake));
            Assert.AreEqual(60f, NpcZones.TopSpeed(CourseSection.Lake) * 3.6f, 0.1f);
            Ride(CourseSection.Lake, (seed, x, z) =>
            {
                if (LakeLayout.ThinAt(seed, x, z)) return "thin ice";
                foreach (LakeAreaKind kind in new[] { LakeAreaKind.Skating, LakeAreaKind.Hockey, LakeAreaKind.CurlingApron, LakeAreaKind.CurlingSheet, LakeAreaKind.Shacks, LakeAreaKind.FishingApron, LakeAreaKind.FishingSpot })
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (LakeLayout.TryArea(seed, CourseMap.CycleOf(z), LakeLayout.LaneOf(x), kind, i, out LakeArea area) && area.Contains(x, z)) return "the " + kind;
                    }
                }
                return null;
            });
        }

        [Test]
        public void TheTrickPark_IsRiddenClean()
        {
            Ride(CourseSection.TrickPark, (seed, x, z) => TrickParkLayout.BlocksRider(seed, Settings, x, z) ? "a park piece" : null);
        }

        [Test]
        public void TheIceRiversBanks_AreRiddenClean_BetweenTheIceAndTheWood()
        {
            Ride(CourseSection.IceRiver, (seed, x, z) =>
            {
                if (IceRiverWood.NearTrunk(seed, Settings, x, z, 2.0)) return "a tree of the wood";
                return IceRiverLayout.BlocksRider(seed, Settings, x, z) ? "a wall of the river" : IceRiverLayout.IsReserved(seed, Settings, x, z) ? "what lies by the ice" : null;
            });
        }

        [Test]
        public void TheMoguls_AreRiddenRoundTheCrags()
        {
            int crags = 0;
            Ride(CourseSection.Moguls, (seed, x, z) => CragLayout.Blocks(seed, Settings, x, z, 0.4) ? "a crag" : null, () => crags++);
            Assert.Greater(crags, 10, "there were crags to go round");
        }

        [Test]
        public void ADetour_KeepsToOneSide_UntilItIsPast()
        {
            int found = 0;
            var crags = new List<Crag>();
            foreach (int seed in Seeds)
            {
                double start = CourseMap.SectionStart(CourseSection.Moguls, 0), end = CourseMap.SectionEnd(CourseSection.Moguls, 0);
                crags.Clear();
                CragLayout.InRect(seed, Settings, -600, start, 600, end, crags);
                foreach (Crag crag in crags)
                {
                    // Straight above its point (a pair's: the right one's): the hardest place to choose a side from
                    double point = crag.X + crag.LegOffset;
                    foreach (double aside in new[] { -0.4, 0.0, 0.4 })
                    {
                        var detour = new NpcDetour();
                        var rider = new NpcCarver();
                        rider.Reset((float)(point + aside), (float)(crag.Z - 55), 20f, 6f, 0f);
                        int side = 0;
                        bool was = false;
                        for (int i = 0; i < 400 && rider.Z < crag.Z + crag.Length + 10; i++)
                        {
                            if (i % 8 == 0) detour.Update(seed, Settings, rider.X, rider.Z, rider.Heading, rider.LookAhead, point + aside);
                            was |= detour.Active;
                            float want = detour.Active ? detour.Heading(rider.X, rider.Z) : 0f;
                            rider.Step(1f / 30f, want, 20f);
                            if (rider.Z < crag.Z) continue;

                            Assert.IsFalse(CragLayout.Blocks(seed, Settings, rider.X, rider.Z, 0.4), $"seed {seed}: into the crag at {crag.X:0}, {crag.Z:0}");
                            int now = rider.X > point ? 1 : -1;
                            if (side == 0) side = now;
                        }
                        Assert.IsTrue(was, "it went round");
                        found++;
                    }
                }
            }
            Assert.Greater(found, 5);

            var clear = new NpcDetour();
            clear.Update(42, new TerrainFeatureSettings { Crags = false, GreatRocks = false, BigRides = false, SnowTunnels = false }, 0, 2000, 0f, 15f, 0);
            Assert.IsFalse(clear.Active, "nothing to go round");
        }

        private static bool NearRail(List<RailLineSpec> lines, double x, double z, double room)
        {
            foreach (RailLineSpec line in lines)
            {
                for (int i = 0; i + 1 < line.X.Length; i++)
                {
                    double ax = line.X[i], az = line.Z[i], bx = line.X[i + 1] - ax, bz = line.Z[i + 1] - az;
                    double t = Math.Max(0, Math.Min(1, ((x - ax) * bx + (z - az) * bz) / Math.Max(1e-9, bx * bx + bz * bz)));
                    double dx = ax + t * bx - x, dz = az + t * bz - z;
                    if (dx * dx + dz * dz < room * room) return true;
                }
            }
            return false;
        }

        // Rides from many places across a section to its end, steered as NpcRider steers there. hit names what a
        // rider at course (x, z) would be in, or null. On a line between things the rider is shoved to one side
        // and then the other all the way, as hard as giving way, fleeing and a snowball ask together. landings: the course's settings, for a line
        // round what stands past the jump gaps' ramps
        private static void Ride(CourseSection section, Func<int, double, double, string> hit, Action detoured = null, TerrainFeatureSettings landings = null)
        {
            const float dt = 1f / 30f;
            int rides = 0;
            foreach (int seed in Seeds)
            for (int cycle = 0; cycle < 2; cycle++)
            foreach (float speed in new[] { NpcSteering.MinSpeed, 18f, 27f })
            for (int k = 0; k < 7; k++)
            {
                double end = CourseMap.SectionEnd(section, cycle);
                double z0 = CourseMap.SectionStart(section, cycle) + NpcSpawnRules.ZoneRoom + 5 + 90 * (k % 3);
                double x0 = -210 + 67 * k;
                bool open = !NpcZones.TryGetLine(seed, x0, z0, z0, out double middle, out _, landings);
                Assert.AreEqual(section == CourseSection.Moguls, open, "only the moguls are open snow");
                if (!open) x0 = middle;
                if (CragLayout.Blocks(seed, Settings, x0, z0, 1.2)) continue;   // NpcDirector.Blocked places nobody there

                float top = NpcZones.TopSpeed(section);
                var rider = new NpcCarver();
                rider.Reset((float)x0, (float)z0, Math.Min(speed, top), 4f + k, k);
                var detour = new NpcDetour();
                float home = (float)x0;
                float stop = (float)(end - NpcZones.StopShort);
                bool on = false;
                // Time enough for the slowest down the longest, the ice river's banks
                int steps = (int)Math.Max(6000, 1.4 * (end - z0) / (Math.Min(speed, top) * dt));
                for (int step = 0; step < steps; step++)
                {
                    float target = Math.Min(Math.Min(speed, top), NpcSteering.StoppingSpeed(rider.Z, stop, 3f));
                    if (target < 0.4f) break;

                    float shove = step % 180 < 90 ? 0.8f : -0.8f;
                    float want;
                    if (NpcZones.TryGetLine(seed, rider.X, rider.Z, rider.Z + rider.LookAhead, out double centre, out float swing, landings))
                    {
                        want = rider.CarveHeading(new NpcLane((float)centre, swing + NpcSteering.EdgeMargin, true), k % 2 == 0 ? shove : 0f);
                    }
                    else
                    {
                        home = NpcSteering.MoveTowards(home, rider.X, 0.5f * dt);
                        if (step % 8 == 0) detour.Update(seed, Settings, rider.X, rider.Z, rider.Heading, rider.LookAhead, home);
                        want = rider.CarveHeading(new NpcLane(home, 28f, false));
                        if (detour.Active)
                        {
                            home = detour.X;
                            want = detour.Heading(rider.X, rider.Z);
                        }
                        if (detour.Active && !on) detoured?.Invoke();
                        on = detour.Active;
                    }

                    rider.Step(dt, want, target);
                    string what = hit(seed, rider.X, rider.Z);
                    if (what != null) Assert.Fail($"{section} seed {seed} cycle {cycle} speed {speed} rider {k}: into {what} {rider.Z - z0:0} m down, x {rider.X:0.0}");
                }
                Assert.Greater(rider.Z, stop - 1f, "it rides to the end and pulls up there");
                rides++;
            }
            Assert.Greater(rides, 60, section.ToString());
        }
    }
}
