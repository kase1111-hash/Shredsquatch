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
            return some;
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
                double lift = scene.Snow(c.X, c.Z);
                List<Vec3> solid = CragArt.Build("crag", in c, c.X, c.Z, (x, z) => scene.Snow(x, z) - lift, false).Solid;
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
                var rider = new CliffRider(CragArt.Build("crag", in c, c.X, c.Z, (x, z) => scene.Snow(x, z) - lift, false).Solid, new List<Vec3>(), Snow);
                foreach (float speed in speeds)
                {
                    foreach (float heading in headings)
                    {
                        for (double from = -c.HalfWidth; from <= c.HalfWidth; from += c.HalfWidth * 0.5)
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
                var rider = new CliffRider(CragArt.Build("crag", in c, c.X, c.Z, (x, z) => scene.Snow(x, z) - lift, false).Solid, new List<Vec3>(), Snow);
                foreach (int side in new[] { -1, 1 })
                {
                    // Beside its middle, turning in towards it for a second and a half, then letting go
                    if (!rider.GoesOver(side * (c.HalfWidth + 3), c.Length * 0.35, 0f, 30f, c.Length + 6, t => t < 1.5f ? -side * 0.6f : 0f))
                        held.Add(c.X.ToString("F0") + "," + c.Z.ToString("F0") + " side " + side + ": held at " + rider.X.ToString("F1") + "," + rider.Z.ToString("F1"));
                }
            }
            Assert.That(held, Is.Empty, string.Join("\n", held));
        }
    }
}
