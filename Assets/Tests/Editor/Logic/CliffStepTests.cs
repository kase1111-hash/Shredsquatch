using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Drops and cliff jumps end in a vertical step with a jagged lip (CliffStep), and a board that rolls
    /// off one is in the air at its edge, however low the step or slow the board.
    /// </summary>
    [TestFixture]
    public class CliffStepTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };

        [Test]
        public void Lips_StandOnTheSnowsGrid()
        {
            foreach (int seed in Seeds)
            {
                foreach (DropFeature d in new CliffScene(seed).Drops())
                {
                    Assert.AreEqual(0.0, Math.IEEERemainder(d.LipZ, CliffStep.Cell), 1e-9, "the lip row is a grid row");
                }
            }
        }

        [Test]
        public void Step_FallsInOneCell_DownTheMiddleOfTheLane()
        {
            foreach (int seed in Seeds)
            {
                foreach (DropFeature drop in new CliffScene(seed).Drops())
                {
                    DropFeature d = drop;
                    Assert.AreEqual(d.Height, CliffStep.Profile(seed, in d, d.LipX, d.LipZ), 1e-9);
                    double foot = CliffStep.Profile(seed, in d, d.LipX, d.LipZ + CliffStep.Cell);
                    Assert.AreEqual(d.Height * d.StepShare, d.Height - foot, 1e-9);
                    Assert.GreaterOrEqual(d.Height - foot, d.IsCliff ? 8.0 : d.Height, "nearly all of it is the edge");
                    Assert.AreEqual(0.0, CliffStep.Profile(seed, in d, d.LipX, d.LipZ + d.Landing), 1e-9);
                }
            }
        }

        [Test]
        public void LipRow_IsStraightInTheLane_AndJaggedBesideIt()
        {
            int jogged = 0, columns = 0;
            var shapes = new HashSet<string>();
            int drops = 0;
            foreach (int seed in Seeds)
            {
                foreach (DropFeature drop in new CliffScene(seed).Drops())
                {
                    DropFeature d = drop;
                    if (d.IsCliff) drops++;
                    CliffStep.Columns(in d, out int first, out int last);
                    string shape = "";
                    for (int k = first; k <= last; k++)
                    {
                        double jog = CliffStep.Jog(seed, in d, k);
                        Assert.That(jog, Is.InRange(-CliffStep.MostUp * CliffStep.Cell, CliffStep.MostDown * CliffStep.Cell));
                        Assert.AreEqual(0.0, Math.IEEERemainder(jog, CliffStep.Cell), 1e-9);
                        if (Math.Abs(k * CliffStep.Cell - d.LipX) <= d.Core + CliffStep.StraightMargin) Assert.AreEqual(0.0, jog, "straight under the launch zone");
                        else
                        {
                            columns++;
                            if (jog != 0) jogged++;
                        }
                        shape += jog + ",";
                    }
                    if (d.IsCliff) shapes.Add(shape);       // a drop has only a few columns beside its lane
                }
            }
            Assert.Greater(jogged, columns / 2, "the lip beside the lane is a line of notches and buttresses");
            Assert.Greater(shapes.Count, drops * 9 / 10, "and hardly two cliffs alike");
        }

        [Test]
        public void EveryStepSteepEnoughToHoldABoard_IsUnderTheCap()
        {
            // The step tapers at the lane's sides. Wherever it is too low for the steep rule (under
            // 6.93 m in a cell) but still a drop, the cap must cross all of it
            foreach (double height in new[] { 5.0, 7.0, 10.0, 13.0 })
            {
                CliffScene scene = CliffScene.WithDrop(height, out DropFeature d);
                RockFaceArt.Built built = scene.Face(in d, false, out double ox, out double oz);
                CliffStep.Columns(in d, out int first, out int last);
                for (double x = first * CliffStep.Cell + 1; x < last * CliffStep.Cell; x += 1)
                {
                    double from = Math.Min(CliffStep.LipRow(scene.Seed, in d, x - 2), CliffStep.LipRow(scene.Seed, in d, x + 2));
                    double to = CliffStep.LipRow(scene.Seed, in d, x) + CliffStep.Cell + 0.3;
                    for (double z = from; z <= to; z += 0.4)
                    {
                        double cap = CliffScene.Top(built.Cap, x - ox, z - oz);
                        Assert.IsFalse(double.IsNaN(cap), $"{height} m: no cap at x {x - d.LipX:F1}, u {z - d.LipZ:F1}");
                        Assert.GreaterOrEqual(cap, scene.Snow(x, z) - 0.02, $"{height} m: snow through the cap at x {x - d.LipX:F1}, u {z - d.LipZ:F1}");
                    }
                }
            }
        }

        [Test]
        public void RollingOffALip_IsInTheAirWithinAMetreOfTheEdge(
            [Values(5.0, 7.0, 10.0, 13.0)] double height, [Values(40, 80, 120)] int kmh, [Values(60, 240)] int fps)
        {
            CliffScene scene = CliffScene.WithDrop(height, out DropFeature d);
            RockFaceArt.Built built = scene.Face(in d, false, out double ox, out double oz);

            // The way down the middle of the lane: the snow, the cap over it out to its edge, the snow below
            var ground = new List<(double Z, double Y)>();
            double edge = double.NaN;
            for (double z = d.LipZ - 40; z < d.LipZ + 90; z += 0.125)
            {
                double snow = scene.Snow(d.LipX, z);
                double cap = z < d.LipZ + 12 ? CliffScene.Top(built.Cap, d.LipX - ox, z - oz) : double.NaN;
                if (double.IsNaN(cap) && !double.IsNaN(edge) && z - edge < 0.2) ground.Add((edge + 1e-6, snow));
                if (!double.IsNaN(cap)) edge = z;
                ground.Add((z, double.IsNaN(cap) ? snow : Math.Max(cap, snow)));
            }
            Assert.GreaterOrEqual(edge, d.LipZ + CliffStep.Cell + 0.3 - 0.125, "the edge stands in front of the whole step");

            for (int phase = 0; phase < 8; phase++)
            {
                Roll(ground, d.LipZ - 7 - phase / 8.0 * kmh / 3.6 / fps, kmh / 3.6, 1.0 / fps, out double left, out double landed);
                string at = $"{height} m, {kmh} km/h, {fps} fps, phase {phase}: left {left - edge:F2} m past the edge";
                Assert.That(left - edge, Is.InRange(-1.0, 1.0), at);
                Assert.Greater(landed, edge + 3, at + " and came down on the face");
            }
        }

        // SnowboardPhysics.CheckGround, ApplyGravity and the controller's push out of the snow, in the plane
        // straight down the slope: a board riding at v from z until it lands. left: where it left the ground
        private static void Roll(List<(double Z, double Y)> ground, double z, double v, double dt, out double left, out double landed)
        {
            const double radius = 0.5, skin = 0.08, band = 1.0, gravity = 20, stick = 5;
            double y = Height(ground, z, out double grade) + 0.12, vz = 0, vy = 0;
            bool grounded = true, supported = true;
            left = landed = double.NaN;

            for (int frame = 0; frame < 20000; frame++)
            {
                double snow = Height(ground, z, out grade);
                double ny = 1 / Math.Sqrt(1 + grade * grade), nz = -grade * ny;
                bool hit = y + 0.1 >= snow && y - snow <= band && !CrestPop.TooSteep((float)ny);
                bool was = grounded;
                grounded = hit && (was || CrestPop.Touchdown(supported, (float)(y - snow),
                    CrestPop.TouchdownReach((float)radius, (float)skin, (float)ny), (float)(vz * nz + vy * ny)));

                if (was && !grounded && double.IsNaN(left)) left = z;
                if (!was && grounded)
                {
                    landed = z;
                    return;
                }

                if (grounded)
                {
                    vz = v * ny;
                    vy = v * ny * grade - stick;
                }
                else
                {
                    if (was) vy += stick;
                    vy -= gravity * dt;
                }
                z += vz * dt;
                y += vy * dt;
                supported = PushOut(ground, ref z, ref y, radius + skin);
            }
        }

        private static double Height(List<(double Z, double Y)> ground, double z, out double grade)
        {
            int low = 0, high = ground.Count - 1;
            while (high - low > 1)
            {
                int mid = (low + high) / 2;
                if (ground[mid].Z <= z) low = mid;
                else high = mid;
            }
            (double z0, double y0) = ground[low];
            (double z1, double y1) = ground[high];
            grade = (y1 - y0) / (z1 - z0);
            return y0 + grade * (z - z0);
        }

        // The round foot of the capsule against the line of the ground; true when something under it holds it up
        private static bool PushOut(List<(double Z, double Y)> ground, ref double z, ref double y, double radius)
        {
            bool held = false;
            for (int turn = 0; turn < 4; turn++)
            {
                double cy = y + 0.5, best = double.MaxValue, bestZ = 0, bestY = 0;
                for (int i = 0; i + 1 < ground.Count; i++)
                {
                    if (ground[i + 1].Z < z - 1 || ground[i].Z > z + 1) continue;
                    double ez = ground[i + 1].Z - ground[i].Z, ey = ground[i + 1].Y - ground[i].Y;
                    double t = Math.Min(Math.Max(((z - ground[i].Z) * ez + (cy - ground[i].Y) * ey) / (ez * ez + ey * ey), 0), 1);
                    double pz = ground[i].Z + t * ez, py = ground[i].Y + t * ey;
                    double far = Math.Sqrt((z - pz) * (z - pz) + (cy - py) * (cy - py));
                    if (far < best)
                    {
                        best = far;
                        bestZ = pz;
                        bestY = py;
                    }
                }
                if (best >= radius || best < 1e-9) break;
                double nz = (z - bestZ) / best, ny = (cy - bestY) / best;
                z += nz * (radius - best);
                y += ny * (radius - best);
                if (ny > 0.3) held = true;
            }
            return held;
        }

        [Test]
        public void InStep_CoversTheStepsRows_AndNothingElse()
        {
            foreach (DropFeature drop in new CliffScene(42).Drops())
            {
                DropFeature d = drop;
                CliffStep.Columns(in d, out int first, out int last);
                for (int k = first; k <= last; k++)
                {
                    double x = k * CliffStep.Cell, lip = CliffStep.LipRow(42, in d, x);
                    Assert.IsTrue(CliffStep.InStep(42, in d, x, lip, 0.1), "lip row");
                    Assert.IsTrue(CliffStep.InStep(42, in d, x, lip + CliffStep.Cell, 0.1), "foot row");
                }
                Assert.IsFalse(CliffStep.InStep(42, in d, d.LipX, d.LipZ - CliffStep.Cell, 0.1), "the table");
                Assert.IsFalse(CliffStep.InStep(42, in d, d.LipX, d.LipZ + 2 * CliffStep.Cell, 0.1), "the landing");
                Assert.IsFalse(CliffStep.InStep(42, in d, d.LipX + d.Core + d.Shoulder + 1, d.LipZ, 0.1), "beside it");
            }
        }

        [Test]
        public void InRect_GivesEachFaceToOneChunk()
        {
            var scene = new CliffScene(2026);
            var all = scene.Drops();
            var shared = new List<DropFeature>();
            for (int x = -900; x < 900; x += 300)
            {
                for (int z = 0; z < 12000; z += 300) CliffStep.InRect(2026, scene.Settings, x, z, x + 300, z + 300, shared);
            }
            Assert.Greater(all.Count, 20);
            Assert.AreEqual(all.Count, shared.Count);
        }

        [Test]
        public void SnowEdge_KeepsTheOldSlope_AndTakesTheGentlerSideAtAnEdge()
        {
            Assert.AreEqual((3.0 - 1.0) / 8, SnowEdge.Slope(1, 2.5, 3, 4));
            Assert.IsFalse(SnowEdge.IsBreak(0, 1.4, 0, 4), "a mogul");
            Assert.IsTrue(SnowEdge.IsBreak(1, 0, -6, 4), "a 5 m lip");
            Assert.AreEqual(-0.25, SnowEdge.Slope(1, 0, -6, 4), 1e-12, "the table's own slope at the lip");
            Assert.AreEqual(-0.25, SnowEdge.Slope(6, 0, -1, 4), 1e-12, "the landing's own slope at the foot");
        }

        [Test]
        public void SteepRule_BeginsAtSixtyDegrees()
        {
            Assert.IsFalse(CrestPop.TooSteep((float)Math.Cos(59 * Math.PI / 180)));
            Assert.IsTrue(CrestPop.TooSteep((float)Math.Cos(61 * Math.PI / 180)));
        }

        [Test]
        public void FallGuard_LetsALongFlightBe_AndCatchesAFallThroughTheSnow()
        {
            Assert.IsFalse(FallGuard.FellThrough(-140, 0, false, 0), "not far enough to ask");
            Assert.IsFalse(FallGuard.FellThrough(-200, 0, true, -230), "over the snow, still flying");
            Assert.IsFalse(FallGuard.FellThrough(-200, 0, true, -200), "landing");
            Assert.IsTrue(FallGuard.FellThrough(-200, 0, true, -150), "under the snow");
            Assert.IsTrue(FallGuard.FellThrough(-151, 0, false, 0), "no snow known");
            Assert.IsTrue(FallGuard.FellThrough(-151, 0, true, float.NaN));
        }
    }
}
