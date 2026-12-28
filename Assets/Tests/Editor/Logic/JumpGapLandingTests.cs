using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What stands on the far side of the built ramps (JumpGapLanding, JumpGapLips.Landings): every one has something, where nothing else stands, with
    /// a way past it; a jump at a rider's pace comes down on it, and one that falls short meets only what can be ridden up.
    /// </summary>
    [TestFixture]
    public class JumpGapLandingTests
    {
        private static readonly int[] Seeds = { 1, 42, 1337, 90210, 190069, 55446 };
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private static IEnumerable<(int Seed, JumpGapLip Lip, string Where)> Ramps()
        {
            foreach (int seed in Seeds)
                foreach (CourseSection section in JumpGapLayout.High)
                    for (int cycle = 0; cycle < 2; cycle++)
                        for (int lane = -4; lane <= 4; lane++)
                            foreach (JumpGapLip lip in JumpGapLips.Of(seed, Settings, section, cycle, lane))
                                yield return (seed, lip, $"{section}, seed {seed}, lap {cycle}, lane {lane}, ramp {lip.Index}: {lip.Landing.Kind}");
        }

        [Test]
        public void KindsOrder_IsPinned()
        {
            // "Solid" is what comes after the rail
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, Enum.GetValues(typeof(JumpGapLandingKind)).Cast<JumpGapLandingKind>().Select(k => (int)k).ToArray());
            Assert.AreEqual("None, Rail, House, Deck, Block", string.Join(", ", Enum.GetNames(typeof(JumpGapLandingKind))));
            foreach (JumpGapLandingKind kind in Enum.GetValues(typeof(JumpGapLandingKind)))
            {
                Assert.AreEqual(kind != JumpGapLandingKind.None && kind != JumpGapLandingKind.Rail, new JumpGapLanding { Kind = kind }.IsSolid, kind.ToString());
            }
        }

        [Test]
        public void EveryBuiltRamp_HasALanding_AndItsGapKnowsIt()
        {
            int ramps = 0;
            foreach (var (seed, lip, where) in Ramps())
            {
                ramps++;
                JumpGapLanding l = lip.Landing;
                Assert.IsTrue(l.Exists, where);
                Assert.IsTrue(l.From > 6 && l.Near >= lip.Gap && l.Far - l.Near >= 11 && l.TopEnd <= l.Far && Math.Abs(l.WaySide) == 1, where);
                JumpGap gap = JumpGapLayout.Of(seed, Settings, lip.Section, lip.Cycle, lip.Lane).First(g => Math.Abs(g.X - lip.X) < 0.01 && Math.Abs(g.Z - lip.Z) < 0.01);
                Assert.AreEqual(l, gap.Landing, where);
                Assert.AreEqual(gap.Points / 2, gap.LandingBonus, where);
            }
            Assert.Greater(ramps, 1500);
        }

        [Test]
        public void GapsThatWereThereAnyway_HaveNone()
        {
            int found = 0;
            foreach (CourseSection section in JumpGapLayout.High)
            {
                for (int lane = -2; lane <= 2; lane++)
                {
                    JumpGapLip[] lips = JumpGapLips.Of(42, Settings, section, 0, lane);
                    foreach (JumpGap gap in JumpGapLayout.Of(42, Settings, section, 0, lane))
                    {
                        if (lips.Any(l => Math.Abs(l.X - gap.X) < 0.01 && Math.Abs(l.Z - gap.Z) < 0.01)) continue;
                        found++;
                        Assert.IsFalse(gap.Landing.Exists, gap.Name);
                        Assert.AreEqual(0, gap.LandingBonus, gap.Name);
                    }
                }
            }
            Assert.Greater(found, 50);
        }

        // Null where it is free; what the section and the mountain have there otherwise
        private static string Taken(int seed, CourseSection section, double x, double z, double trunks, List<TreeLineTree> trees)
        {
            if (CourseMap.SectionAt(z) != section) return "another section";
            if (StructureLayout.Blocks(seed, Settings, x, z)) return "a house";
            if (CragLayout.Blocks(seed, Settings, x, z, 0.3)) return "a crag";
            if (RailLineLayout.IsReserved(seed, Settings, x, z)) return "a long rail";
            if (SnowBeltLayout.TryNear(seed, Settings, x, z, 0, 0, 0, out _)) return "a belt";
            if (SnowWriting.IsReserved(seed, Settings, x, z)) return "what is kept free";
            switch (section)
            {
                case CourseSection.LightShow: return LightShowLayout.BlocksRider(seed, Settings, x, z) ? "a figure" : null;
                case CourseSection.Lake:
                    if (LakeLayout.ThinAt(seed, x, z)) return "thin ice";
                    if (Math.Abs(LakeLayout.SafeX(seed, x, z) - x) < 7) return "the safe way";
                    return LakeLayout.Blocks(seed, Settings, x, z) ? "something on the lake" : null;
                case CourseSection.Couloir:
                    if (SnowTunnelLayout.IsReserved(seed, Settings, x, z)) return "a tunnel";
                    return CourseMap.TryGetGully(seed, x, z, out CouloirGully gully) && gully.OnFloor ? null : "a gully's wall";
                case CourseSection.TreeLine: return CourseMap.NearestTree(seed, x, z, 3, trees) < trunks ? "a trunk" : null;
                default: return null;
            }
        }

        [Test]
        public void NothingStandsWhereALandingDoes_AndThereIsAWayPast_OnTheSideItNames()
        {
            var trees = new List<TreeLineTree>();
            foreach (var (seed, lip, where) in Ramps())
            {
                JumpGapLanding l = lip.Landing;
                for (double along = l.From; along <= l.Far; along += 1.5)
                {
                    foreach (double across in new[] { -l.Wide, 0, l.Wide })
                    {
                        lip.At(along, across, out double x, out double z);
                        Assert.IsNull(Taken(seed, lip.Section, x, z, 0.5, trees), $"{where} at {along:F1}, {across:F1}");
                    }

                    // A rail is passed on either side of its posts, and a short one is all there was room for
                    if (!l.IsSolid) continue;
                    foreach (double beside in new[] { 0.7, 1.4, 2.1 })
                    {
                        lip.At(along, l.WaySide * (l.Wide + beside), out double x, out double z);
                        Assert.IsNull(Taken(seed, lip.Section, x, z, 0.5, trees), $"{where}, beside it at {along:F1}, {beside:F1}");
                    }
                }
            }
        }

        // Each kind comes often, no kind everywhere; the light show's are never two alike in a row
        [Test]
        public void Kinds_Vary()
        {
            foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.Couloir, CourseSection.TreeLine, CourseSection.Lake, CourseSection.Cliffs })
            {
                var landings = Ramps().Where(r => r.Lip.Section == section).Select(r => r.Lip.Landing.Kind).ToArray();
                foreach (JumpGapLandingKind kind in new[] { JumpGapLandingKind.Rail, JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.Block })
                {
                    double share = landings.Count(k => k == kind) / (double)landings.Length;
                    if (section == CourseSection.Lake && kind == JumpGapLandingKind.House)
                    {
                        Assert.AreEqual(0, share, "no house stands on the ice");
                        continue;
                    }
                    Assert.IsTrue(share >= (section == CourseSection.TreeLine ? 0.05 : 0.1) && share <= 0.6, $"{section}: {kind} {share:P0}");
                }
            }
            foreach (int seed in Seeds)
            {
                for (int lane = -4; lane <= 4; lane++)
                {
                    JumpGapLip[] lips = JumpGapLips.Of(seed, Settings, CourseSection.LightShow, 0, lane);
                    for (int i = 1; i < lips.Length; i++) Assert.AreNotEqual(lips[i - 1].Landing.Kind, lips[i].Landing.Kind, $"seed {seed}, lane {lane}");
                }
            }
        }

        // Where two lanes of the tree line stand at one ramp there is one thing past it, not two in one another
        [Test]
        public void WhereTwoLanesShareARamp_TheyShareItsLanding()
        {
            int shared = 0;
            foreach (int seed in Seeds)
            {
                var seen = new Dictionary<(long, long), JumpGapLanding>();
                for (int lane = -6; lane <= 6; lane++)
                {
                    foreach (JumpGapLip lip in JumpGapLips.Of(seed, Settings, CourseSection.TreeLine, 0, lane))
                    {
                        var at = ((long)Math.Round(lip.X * 100), (long)Math.Round(lip.Z * 100));
                        if (seen.TryGetValue(at, out JumpGapLanding other))
                        {
                            shared++;
                            Assert.AreEqual(other.Kind, lip.Landing.Kind, $"seed {seed}, lane {lane}, ramp {lip.Index}");
                            Assert.IsTrue(other.Far == lip.Landing.Far && other.WaySide == lip.Landing.WaySide);
                        }
                        seen[at] = lip.Landing;
                    }
                }
            }
            Assert.Greater(shared, 0, "nothing was tried");
        }

        // A pure function of the place: asked again, the other way round and after a thousand others
        [Test]
        public void TheSame_EveryTime()
        {
            JumpGapLip[] first = JumpGapLips.Of(777, Settings, CourseSection.LightShow, 3, 11).ToArray();
            for (int lane = 1500; lane > 0; lane--) JumpGapLips.Of(778, Settings, CourseSection.Cliffs, 0, lane);
            JumpGapLip[] again = JumpGapLips.Of(777, new TerrainFeatureSettings(), CourseSection.LightShow, 3, 11);
            CollectionAssert.AreEqual(first.Select(l => l.Landing).ToArray(), again.Select(l => l.Landing).ToArray());
        }

        // ------------------------------------------------------------------ shapes

        [Test]
        public void TheBank_CanBeRidden_AndSoCanARailsFoot()
        {
            foreach (var (_, lip, where) in Ramps())
            {
                JumpGapLanding l = lip.Landing;
                double steepest = 0;
                for (double along = l.From; along < l.Far - 0.25; along += 0.25)
                {
                    // Off the end of a block's top there is a step down
                    if (Math.Abs(along + 0.125 - l.TopEnd) > 0.3) steepest = Math.Max(steepest, (l.TopAt(along + 0.25) - l.TopAt(along)) / 0.25);
                }
                Assert.Less(steepest, 0.47, where);
                double rise = l.IsSolid ? 0 : JumpGapLanding.RailFootTop;
                Assert.AreEqual(rise, l.TopAt(l.From), 1e-6, where + ": it begins at the snow");
                Assert.AreEqual(0, l.TopAt(l.From - 0.1));
                Assert.AreEqual(0, l.TopAt(l.Far + 0.1));
                Assert.Greater(l.TopAt(0.5 * (l.Near + l.TopEnd)), 0.5, where);
                Assert.LessOrEqual(Math.Max(l.TopAt(l.Near + 0.01), l.TopAt(l.TopEnd - 0.01)), 3.4 + 1e-6, where);
            }
        }

        // Over slopes as steep as each section is
        private static JumpGapLandingArt.Body Body(in JumpGapLip lip, double grade)
        {
            double z0 = lip.Z;
            return JumpGapLandingArt.Plan(in lip, 0, z0, (x, z) => (float)(-grade * (z - z0)));
        }

        // A rail's solid side begins well up its foot, so that it has no blunt end to meet: the board is on the line by then
        [Test]
        public void ARail_HasNoBluntEnd()
        {
            var points = new List<Vec3>();
            var snow = new List<float>();
            var boxes = new List<FenceBox>();
            int rails = 0;
            foreach (var (_, lip, where) in Ramps())
            {
                if (lip.Landing.Kind != JumpGapLandingKind.Rail || lip.Lane < 0) continue;
                rails++;
                JumpGapLandingArt.Body body = Body(in lip, CourseMap.Grade(lip.Z));
                JumpGapLandingArt.RailLine(in body, points, snow);
                Assert.LessOrEqual(points[0].Y - snow[0], GrindLineRules.StepUpHeight, where + ": ridden onto from the snow");
                boxes.Clear();
                FenceBoxes.Plan(points, snow, JumpGapLandingArt.LogRadius, true, boxes);
                Assert.IsNotEmpty(boxes, where);
                foreach (FenceBox box in boxes)
                {
                    Vec3 end = box.Centre - box.Forward * box.Half.Z;
                    Assert.Greater(lip.Along(end.X, lip.Z + end.Z), lip.Landing.Near + 1.2, where);
                }
            }
            Assert.Greater(rails, 100);
        }

        // ------------------------------------------------------------------ flown

        private enum Down { Snow, Bank, Top, Rail, Foot, Past, Wreck }

        private enum Leave { RollOff, Tap, Full }

        private const float Gravity = 20f;

        // One flight straight down the ramp's axis, frame by frame, by the sums the board flies by: a jump leaves at its own height whatever the ramp, a
        // roll-off the way the last of the deck points
        private static Down Fly(in JumpGapLip lip, in JumpGapLandingArt.Body body, double grade, double kmh, Leave leave, out double at)
        {
            JumpGapLanding l = lip.Landing;
            double along = 0, y = lip.Rise + JumpGapArt.Over, forward = kmh / 3.6, up;
            if (leave == Leave.RollOff)
            {
                double slope = (lip.HeightAt(1) - lip.HeightAt(0.875)) / (lip.Run / 8) - grade, angle = Math.Atan(slope);
                up = forward * Math.Sin(angle) * Math.Cos(angle);
                forward *= Math.Cos(angle) * Math.Cos(angle);
            }
            else
            {
                // The big kind of ramp is a kicker, which gives speed as well
                bool kicker = lip.Gap > 30;
                double height = (Constants.Jump.BaseHeight + (kicker ? 4 : 1)) * (leave == Leave.Full ? 1 + Constants.Jump.ChargeBonus : 1);
                up = Math.Sqrt(2 * Gravity * height);
                if (kicker) forward += 20 / 3.6;
            }

            for (int frame = 0; frame < 600; frame++)
            {
                double wasAlong = along, wasY = y;
                up -= Gravity / 60.0;
                along += forward / 60;
                y += up / 60;
                double snow = -grade * along * lip.DirZ;
                at = along;
                if (along >= l.From && along <= l.Far)
                {
                    double top = body.TopY(along), before = wasAlong >= l.From ? body.TopY(wasAlong) : -grade * wasAlong * lip.DirZ;
                    bool rail = l.Kind == JumpGapLandingKind.Rail || along > l.TopEnd;
                    if (y <= top)
                    {
                        // Came down through it from above: down on it. Else it was met from the side
                        bool over = wasY >= before - 0.02;
                        if (rail)
                        {
                            float length = (float)(l.Far - (l.Kind == JumpGapLandingKind.Rail ? l.Near : l.TopEnd - JumpGapLanding.RailLap));
                            float onIt = (float)(along - (l.Far - length));
                            if (!over && !GrindLineRules.Open(onIt, length, 0f, (float)(y - top), false, 0f, false, false, false) && top - snow > FenceBoxes.LeastLine) return Down.Wreck;
                            return along < l.Near + JumpGapLanding.RailFoot && l.Kind == JumpGapLandingKind.Rail ? Down.Foot : Down.Rail;
                        }
                        // The nose of a bank is under the snow: riding into it is riding up it
                        if (!over && top - snow > 0.5 + forward / 60 * 0.6) return Down.Wreck;
                        return along < l.Near ? Down.Bank : Down.Top;
                    }
                }
                if (y <= snow) return along < l.From ? Down.Snow : Down.Past;
            }
            at = along;
            return Down.Past;
        }

        // Slow, usual and fast, rolled off, tapped and charged, on every kind in every section: nobody meets an upright end
        [Test]
        public void HoweverItIsJumped_WhoFallsShort_RidesUpOntoIt()
        {
            var met = new HashSet<(JumpGapLandingKind, Down)>();
            foreach (var (_, lip, where) in Ramps())
            {
                double grade = CourseMap.Grade(lip.Z);
                JumpGapLandingArt.Body body = Body(in lip, grade);
                for (int kmh = 25; kmh <= 125; kmh += 5)
                {
                    foreach (Leave leave in new[] { Leave.RollOff, Leave.Tap, Leave.Full })
                    {
                        Down down = Fly(in lip, in body, grade, kmh, leave, out double at);
                        Assert.AreNotEqual(Down.Wreck, down, $"{where}: {leave} at {kmh} km/h, {at:F1} m past the lip");
                        met.Add((lip.Landing.Kind, down));
                    }
                }
            }
            foreach (JumpGapLandingKind kind in new[] { JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.Block })
            {
                foreach (Down down in new[] { Down.Snow, Down.Bank, Down.Top, Down.Past }) Assert.IsTrue(met.Contains((kind, down)), kind + ": " + down);
            }
            foreach (Down down in new[] { Down.Snow, Down.Foot, Down.Rail, Down.Past }) Assert.IsTrue(met.Contains((JumpGapLandingKind.Rail, down)), "Rail: " + down);
            Assert.IsTrue(met.Contains((JumpGapLandingKind.Block, Down.Rail)));
        }

        // A tap at an easy pace is enough on the level, a full charge in the steep; the lake's long ones ask for speed. Rolling off is never enough there
        [Test]
        public void ALanding_IsReachedAtARidersPace_AndCanBeFlownOver()
        {
            foreach (var (_, lip, where) in Ramps())
            {
                double grade = CourseMap.Grade(lip.Z);
                JumpGapLandingArt.Body body = Body(in lip, grade);
                bool row = lip.Gap > 30, steep = lip.Section == CourseSection.Couloir || lip.Section == CourseSection.Cliffs;
                Down down = Fly(in lip, in body, grade, row ? 92 : steep ? 60 : 55, Leave.Tap, out double at);
                Assert.IsTrue(down == Down.Top || down == Down.Rail || down == Down.Foot, $"{where}: a tap comes down at {at:F1}, {down}");
                down = Fly(in lip, in body, grade, row ? 80 : 55, Leave.Full, out at);
                Assert.IsTrue(down == Down.Top || down == Down.Rail || down == Down.Foot, $"{where}: a full charge comes down at {at:F1}, {down}");
                down = Fly(in lip, in body, grade, 45, Leave.RollOff, out at);
                Assert.IsTrue(down == Down.Snow || down == Down.Bank, $"{where}: rolled off, down at {at:F1}, {down}");
                Assert.AreEqual(Down.Past, Fly(in lip, in body, grade, 130, Leave.Full, out at), $"{where}: down at {at:F1}");
            }
        }

        // ------------------------------------------------------------------ who has to know

        [Test]
        public void ItIsKept_AndNoCoinIsInIt()
        {
            var coins = new List<TerrainFeatures.TrailCoin>();
            foreach (var (seed, lip, where) in Ramps())
            {
                if (lip.Cycle > 0 || Math.Abs(lip.Lane) > 1) continue;
                JumpGapLanding l = lip.Landing;
                for (double along = l.From + 0.01; along <= l.Far + JumpGapLips.RunOut - 0.1; along += 2)
                {
                    lip.At(along, 0, out double x, out double z);
                    Assert.IsTrue(JumpGapLips.IsReserved(seed, Settings, x, z), $"{where} at {along:F1}");
                    Assert.AreEqual(along <= l.Far, JumpGapLips.BlocksLanding(seed, Settings, x, z, 0), $"{where} at {along:F1}");
                }
                coins.Clear();
                TerrainFeatures.CoinTrailsInRect(seed, lip.X - 40, lip.Z - 10, lip.X + 40, lip.Z + 90, coins);
                foreach (TerrainFeatures.TrailCoin coin in coins)
                {
                    if (!l.Covers(lip.Along(coin.X, coin.Z), lip.Across(coin.X, coin.Z), 0.5)) continue;
                    Assert.IsTrue(TerrainFeatures.KeepsTrailOff(seed, Settings, coin.X, coin.Z), where + ": a coin in it");
                }
            }
        }

        [Test]
        public void ARollingRock_StopsAtAWall_NotAtARailOrABanksFoot()
        {
            foreach (var (seed, lip, where) in Ramps())
            {
                if (lip.Section != CourseSection.Couloir || lip.Cycle > 0) continue;
                JumpGapLanding l = lip.Landing;
                lip.At(0.5 * (l.Near + l.TopEnd), 0, out double x, out double z);
                Assert.AreEqual(l.IsSolid, JumpGapLips.StopsRock(seed, Settings, x, z), where);
                lip.At(l.From + 0.2, 0, out x, out z);
                Assert.IsFalse(JumpGapLips.StopsRock(seed, Settings, x, z), where + ": its foot");
                lip.At(l.Far - 0.5, 0, out x, out z);
                Assert.AreEqual(l.IsSolid && l.Kind != JumpGapLandingKind.Block, JumpGapLips.StopsRock(seed, Settings, x, z), where + ": its end");
                lip.At(l.Near + 1, l.WaySide * (l.Wide + 1), out x, out z);
                Assert.IsFalse(JumpGapLips.StopsRock(seed, Settings, x, z), where + ": beside it");
            }
        }

        [Test]
        public void AnAvalanchesBoulder_BreaksOnAWall_AndRollsPastARail()
        {
            int solid = 0;
            foreach (var (seed, lip, where) in Ramps())
            {
                JumpGapLanding l = lip.Landing;
                bool broke = false;
                for (double u = l.From - 5; u < l.TopEnd && !broke; u += 0.5)
                {
                    lip.At(u, 0, out double x, out double z);
                    broke = AvalancheStops.At(seed, Settings, (float)x, z, 1.6f);
                }
                if (!l.IsSolid) continue;
                Assert.IsTrue(broke, where);
                solid++;
            }
            Assert.Greater(solid, 20);
        }

        // What runs down the hill after a rider comes past every one of them, from right above it and from the side, and never stands in one
        [Test]
        public void WhoRuns_GoesRoundIt()
        {
            foreach (var (seed, lip, where) in Ramps())
            {
                if (!lip.Landing.IsSolid || lip.Cycle > 0) continue;
                JumpGapLanding l = lip.Landing;
                foreach (double from in new[] { -3.0, 0, 3 })
                {
                    foreach (double to in new[] { -2.0, 0, 2 })
                    {
                        lip.At(2, from, out double x, out double z);
                        lip.At(l.Far + 12, to, out double goalX, out double goalZ);
                        int steps = 0;
                        while (Math.Sqrt((goalX - x) * (goalX - x) + (goalZ - z) * (goalZ - z)) > 1 && steps++ < 400)
                        {
                            double toX = goalX, toZ = goalZ;
                            if (JumpGapLips.TryWayRound(seed, Settings, x, z, goalX, goalZ, out double nextX, out double nextZ)) (toX, toZ) = (nextX, nextZ);
                            double far = Math.Max(0.01, Math.Sqrt((toX - x) * (toX - x) + (toZ - z) * (toZ - z))), step = Math.Min(0.4, far);
                            x += (toX - x) / far * step;
                            z += (toZ - z) / far * step;
                            Assert.IsFalse(l.IsSolid && JumpGapLips.BlocksLanding(seed, Settings, x, z, 0), $"{where}: from {from} to {to}, in it at {lip.Along(x, z):F1}, {lip.Across(x, z):F1}");
                        }
                        Assert.Less(steps, 400, $"{where}: from {from} to {to} it never came past, last at {lip.Along(x, z):F1}, {lip.Across(x, z):F1}");
                    }
                }
            }
        }

        // The line of the mountain's own riders at every metre, for one who comes down the middle
        [Test]
        public void TheMountainsOwnRiders_AreLedPast_ClearOfTheTrunks()
        {
            var trees = new List<TreeLineTree>();
            int led = 0;
            foreach (var (seed, lip, where) in Ramps())
            {
                if (lip.Section != CourseSection.TreeLine && lip.Section != CourseSection.Couloir || lip.Cycle > 0) continue;
                JumpGapLanding l = lip.Landing;
                for (double along = 0; along <= l.Far + 8; along += 1)
                {
                    lip.At(along, 0, out double x, out double z);
                    if (!NpcZones.TryGetLine(seed, x, z, z, out double line, out float swing, Settings)) continue;
                    led++;
                    if (along >= l.From && along <= l.Far) Assert.LessOrEqual(swing, NpcZones.LandingSwing + 1e-6f, where);
                    Assert.IsFalse(JumpGapLips.BlocksLanding(seed, Settings, line, z, 0.25 + (along >= l.From && along <= l.Far ? swing : 0)), $"{where} at {along}");
                    if (lip.Section == CourseSection.TreeLine) Assert.Greater(CourseMap.NearestTree(seed, line, z, 3, trees), 0.9, $"{where} at {along}");
                }
            }
            Assert.Greater(led, 5000);
        }
    }
}
