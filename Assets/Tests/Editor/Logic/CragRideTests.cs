using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Riding into a crag: its uphill point turns a rider aside at any speed, its flanks let one slide along, and nobody is held.</summary>
    [TestFixture]
    public class CragRideTests
    {
        private const int Seed = 5;

        private static List<Crag> Crags(CliffScene scene, int most)
        {
            var all = new List<Crag>();
            CragLayout.InRect(scene.Seed, scene.Settings, -700, 0, 700, CourseMap.CycleStart(1), all);
            var some = new List<Crag>();
            for (int k = 0; k < all.Count && some.Count < most; k += Math.Max(1, all.Count / most)) some.Add(all[k]);

            // And two at least of every style
            foreach (CragStyle style in Enum.GetValues(typeof(CragStyle)))
            {
                int missing = 2 - some.FindAll(c => c.Style == style).Count;
                foreach (Crag c in all) if (c.Style == style && missing-- > 0) some.Add(c);
            }
            return some;
        }

        // All that a crag has to hit, in a space that begins at its point
        private static List<Vec3> Solid(CliffScene scene, in Crag c) => Solid(scene, in c, out _);

        // And what there is on it to ride on
        private static List<Vec3> Solid(CliffScene scene, in Crag c, out List<Vec3> cap)
        {
            double lift = scene.Snow(c.X, c.Z);
            RockFaceArt.Built built = CragArt.Build("crag", in c, c.X, c.Z, (x, z) => scene.Snow(x, z) - lift, false);
            cap = new List<Vec3>(built.Cap);
            cap.AddRange(built.Ice);      // a slab's ice is ridden where its cap has a hole for it
            var all = new List<Vec3>(built.Solid);
            foreach (List<Vec3> more in built.MoreSolids) all.AddRange(more);
            return all;
        }

        [Test]
        public void StraightDownTheHill_NothingOfACragStopsARider()
        {
            // The game's judgement is the speed into the solid across the ground, on any face that is upright enough to be
            // one (WallRules): here every one that looks up the hill, however high, since a rider who meets the point dead
            // centre runs up its keel onto the roof
            var scene = new CliffScene(Seed);
            double steepest = 0, upright = 0;
            foreach (Crag c in Crags(scene, 40))
            {
                List<Vec3> solid = Solid(scene, in c);
                for (int i = 0; i < solid.Count; i += 3)
                {
                    Vec3 n = Vec3.Cross(solid[i + 1] - solid[i], solid[i + 2] - solid[i]).Normalized();
                    double flat = Math.Sqrt(n.X * n.X + n.Z * n.Z);
                    if (n.Z >= 0 || Math.Abs(n.Y) > WallRules.FaceUp) continue;
                    steepest = Math.Max(steepest, -n.Z / flat);
                    if (Math.Abs(n.Y) < 0.05) upright = Math.Max(upright, -n.Z / flat);
                }
            }
            double into = 100 * steepest;
            TestContext.WriteLine("At 100 km/h straight down: " + into.ToString("F1") + " km/h into the rock");
            Assert.That(steepest, Is.GreaterThan(0.2), "found the slanting faces");
            Assert.That(into, Is.LessThan(WallRules.CrashKmh));

            // The walls themselves, which are what a rider heading straight down brushes, at the most any board does
            double fastest = Shredsquatch.Core.Constants.Speed.TuckMax * BoardSpeed.MaxScale;
            TestContext.WriteLine("Into its walls at " + fastest.ToString("F0") + " km/h: " + (fastest * upright).ToString("F1") + " km/h");
            Assert.That(upright, Is.GreaterThan(0.2), "found the walls");
            Assert.That(fastest * upright, Is.LessThan(WallRules.CrashKmh));
        }

        [Test]
        public void ARiderWhoMeetsACrag_ComesOutBelowIt()
        {
            var scene = new CliffScene(Seed);
            float[] speeds = { 12f, 30f, 48f };
            float[] headings = { 0f, 8f, -8f, 30f, -30f };
            var held = new List<string>();
            int rides = 0;
            foreach (Crag crag in Crags(scene, 10))
            {
                Crag c = crag;
                double lift = scene.Snow(c.X, c.Z);
                double Snow(double x, double z) => scene.Snow(c.X + x, c.Z + z) - lift;
                var rider = new CliffRider(Solid(scene, in c, out List<Vec3> cap), cap, Snow);
                foreach (float speed in speeds)
                {
                    foreach (float heading in headings)
                    {
                        for (double from = -c.Reach; from <= c.Reach; from += c.HalfWidth * 0.5)
                        {
                            rides++;
                            if (!rider.GoesOver(from - Math.Sin(heading * Math.PI / 180) * 25, -8, heading, speed, c.Length + 6, t => 0f))
                                held.Add(c.Place + " " + c.X.ToString("F0") + "," + c.Z.ToString("F0") + " from " + from.ToString("F1") + " heading " + heading + " at " + speed + ": held at " + rider.X.ToString("F1") + "," + rider.Z.ToString("F1"));
                        }
                    }
                }
            }
            Assert.That(held, Is.Empty, held.Count + " of " + rides + "\n" + string.Join("\n", held));
        }

        [Test]
        public void ARiderWhoSteersIntoTheRock_IsNotHeldEither()
        {
            var scene = new CliffScene(Seed);
            var held = new List<string>();
            foreach (Crag crag in Crags(scene, 6))
            {
                Crag c = crag;
                double lift = scene.Snow(c.X, c.Z);
                double Snow(double x, double z) => scene.Snow(c.X + x, c.Z + z) - lift;
                var rider = new CliffRider(Solid(scene, in c, out List<Vec3> cap), cap, Snow);
                foreach (int side in new[] { -1, 1 })
                {
                    // Beside its middle, turning in towards it for a second and a half, then letting go
                    if (!rider.GoesOver(side * (c.Reach + 3), c.Length * 0.35, 0f, 30f, c.Length + 6, t => t < 1.5f ? -side * 0.6f : 0f))
                        held.Add(c.X.ToString("F0") + "," + c.Z.ToString("F0") + " side " + side + ": held at " + rider.X.ToString("F1") + "," + rider.Z.ToString("F1"));
                }
            }
            Assert.That(held, Is.Empty, string.Join("\n", held));
        }

        [Test]
        public void ARiderInTheWayThrough_ComesOutOnTheOtherSide()
        {
            var scene = new CliffScene(Seed);
            var all = new List<Crag>();
            CragLayout.InRect(Seed, scene.Settings, -700, 0, 700, CourseMap.CycleStart(1), all);
            int rides = 0, touched = 0;
            foreach (Crag crag in all.FindAll(o => o.Legs > 1).GetRange(0, 12))
            {
                Crag c = crag;
                double lift = scene.Snow(c.X, c.Z);
                double Snow(double x, double z) => scene.Snow(c.X + x, c.Z + z) - lift;
                var rider = new CliffRider(Solid(scene, in c, out List<Vec3> cap), cap, Snow);
                foreach (float kmh in new[] { 12f, 30f, 48f })
                {
                    foreach (float heading in new[] { 0f, 8f, -8f })
                    {
                        // Coming in anywhere over the middle half of the opening
                        for (double from = -0.5 * c.GapHalf; from <= 0.5 * c.GapHalf + 0.01; from += 0.25 * c.GapHalf)
                        {
                            rides++;
                            string how = c.Style + " at " + c.X.ToString("F0") + "," + c.Z.ToString("F0") + " from " + from.ToString("F1") + " heading " + heading + " at " + kmh;
                            Assert.That(rider.GoesOver(from, 2, heading, kmh, c.Length + 3, t => 0f), Is.True, how);
                            Assert.That(Math.Abs(rider.X), Is.LessThan(c.LegOffset + 6), how + ": not out of the other end");
                            if (heading == 0) Assert.That(rider.X, Is.EqualTo(from).Within(0.01), how + ": straight down touches nothing");
                            else if (Math.Abs(rider.X - from) < 0.9 * (c.Length + 1) * Math.Tan(8 * Math.PI / 180)) touched++;
                        }
                    }
                }
            }
            TestContext.WriteLine(rides + " rides, " + touched + " that brushed a side");
        }

        [Test]
        public void AtFullSpeed_EvenTheSidesOfTheWayThroughAreOnlyBrushed()
        {
            // 126 km/h and a heading of 8 degrees meets a leg's side at 8 degrees, or its nose's at 8 + 12.4
            double nose = Math.Atan(Crag.NoseSpread), way = 8 * Math.PI / 180;
            Assert.That(126 * Math.Sin(way), Is.LessThan(WallRules.CrashKmh));
            Assert.That(100 * Math.Sin(way + nose), Is.LessThan(WallRules.CrashKmh));
        }
    }
}
