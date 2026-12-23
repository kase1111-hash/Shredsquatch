using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What an A-frame cabin is drawn and hit as, and the smoke over it.</summary>
    [TestFixture]
    public class AFrameArtTests
    {
        private static List<AFrameCabin> Some(CliffScene scene, int each = 6)
        {
            var all = new List<AFrameCabin>();
            AFrameLayout.InRect(scene.Seed, scene.Settings, -700, 0, 700, CourseMap.CycleStart(1), all);
            var left = new[] { each, each, each, each };
            return all.FindAll(c => left[(int)c.Place]-- > 0);
        }

        private static AFrameArt.Built Build(in AFrameCabin c, CliffScene scene, bool light = false)
        {
            double lift = scene.Snow(c.X, c.Z);
            return AFrameArt.Build(new List<AFrameCabin> { c }, c.X, c.Z, (x, z) => scene.Snow(x, z) - lift, light);
        }

        [Test]
        public void ACabin_StaysInsideItsBudget()
        {
            for (int size = 0; size < AFrameCabin.Sizes; size++)
            {
                var c = new AFrameCabin { Size = size, Yaw = Math.PI };
                ArtModel full = AFrameArt.Build(new List<AFrameCabin> { c }, 0, 0, (x, z) => -0.25 * z, false).Model;
                AFrameArt.Built light = AFrameArt.Build(new List<AFrameCabin> { c }, 0, 0, (x, z) => -0.25 * z, true);
                TestContext.WriteLine("Size " + size + ": " + full.TriangleCount + " triangles in " + full.Parts.Count + " parts, light " + light.Model.TriangleCount + " in " + light.Model.Parts.Count);
                Assert.That(full.TriangleCount, Is.InRange(600, 1150));
                Assert.That(light.Model.TriangleCount, Is.LessThan(750));
                Assert.That(full.Parts.Count, Is.LessThanOrEqualTo(7));
                Assert.That(light.Model.Parts.Count, Is.LessThanOrEqualTo(5));
                Assert.That((light.Walls.Count + light.Roofs.Count) / 3, Is.LessThan(40));
            }
        }

        [Test]
        public void TheThreeSizes_AndTheFiveDoors_AreTold()
        {
            var tall = new float[AFrameCabin.Sizes];
            for (int size = 0; size < AFrameCabin.Sizes; size++) tall[size] = AFrameArt.RidgeY(0.5f * (float)new AFrameCabin { Size = size }.Width);
            Assert.That(tall[1] - tall[0], Is.GreaterThan(1f));
            Assert.That(tall[2] - tall[1], Is.GreaterThan(1f));

            var row = new List<AFrameCabin>();
            for (int k = 0; k < AFrameCabin.Doors; k++) row.Add(new AFrameCabin { X = 20 * k, Door = k, Size = k % 3, Wood = k % 2, Id = k });
            ArtModel model = AFrameArt.Build(row, 0, 0, (x, z) => 0, false).Model;
            var doors = new HashSet<string>();
            foreach (ArtPart part in model.Parts) if (part.Name.StartsWith(AFrameArt.DoorPart)) doors.Add(part.Color.R + "," + part.Color.G + "," + part.Color.B);
            Assert.That(doors.Count, Is.EqualTo(AFrameCabin.Doors), "a colour to each");
        }

        [Test]
        public void TheGlass_Glows_AndLooksTheCabinsWay()
        {
            var scene = new CliffScene(4);
            foreach (AFrameCabin c in Some(scene))
            {
                ArtPart glass = Build(in c, scene).Model.Parts.Find(p => p.Name == LodgeArt.WindowPart);
                Assert.That(glass.Emission.R, Is.GreaterThan(0.5f));
                double ahead = 0, all = 0;
                for (int i = 0; i < glass.Vertices.Count; i += 3)
                {
                    float area = Vec3.Cross(glass.Vertices[i + 1] - glass.Vertices[i], glass.Vertices[i + 2] - glass.Vertices[i]).Length;
                    all += area;
                    if (glass.Normals[i].X * Math.Sin(c.Yaw) + glass.Normals[i].Z * Math.Cos(c.Yaw) > 0.99) ahead += area;
                }
                Assert.That(ahead / all, Is.GreaterThan(0.7));
            }
        }

        [Test]
        public void EveryTriangle_FacesTheWayItsNormalsSay()
        {
            var scene = new CliffScene(2);
            foreach (AFrameCabin c in Some(scene, 3))
            {
                foreach (ArtPart part in Build(in c, scene).Model.Parts)
                {
                    Assert.That(part.Normals.Count, Is.EqualTo(part.Vertices.Count));
                    for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                    {
                        Vec3 cross = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]);
                        Assert.That(float.IsNaN(cross.X + cross.Y + cross.Z), Is.False);
                        if (cross.Length > 1e-5f) Assert.That(Vec3.Dot(cross.Normalized(), part.Normals[i]), Is.GreaterThan(0f), part.Name);
                    }
                }
            }
        }

        [Test]
        public void NothingBuilt_LeavesTheGroundTheLayoutKeepsForIt()
        {
            var scene = new CliffScene(6);
            foreach (AFrameCabin cabin in Some(scene))
            {
                AFrameCabin c = cabin;
                AFrameArt.Built built = Build(in c, scene);
                foreach (ArtPart part in built.Model.Parts)
                {
                    foreach (Vec3 v in part.Vertices) Assert.That(c.Distance(c.X + v.X, c.Z + v.Z), Is.LessThan(0.15), part.Name);
                }
                foreach (List<Vec3> solid in new[] { built.Walls, built.Roofs })
                {
                    foreach (Vec3 v in solid) Assert.That(c.Distance(c.X + v.X, c.Z + v.Z), Is.LessThan(0.15));
                }
            }
        }

        [Test]
        public void TheRoof_IsATopToSlideOff_AndTheSidesAreWalls_DownIntoTheSnow()
        {
            var scene = new CliffScene(3);
            foreach (AFrameCabin c in Some(scene))
            {
                double lift = scene.Snow(c.X, c.Z);
                AFrameArt.Built built = Build(in c, scene);
                for (int i = 0; i < built.Roofs.Count; i += 3)
                {
                    Vec3 n = Vec3.Cross(built.Roofs[i + 1] - built.Roofs[i], built.Roofs[i + 2] - built.Roofs[i]).Normalized();
                    Assert.That(n.Y, Is.GreaterThan(0f), "a roof or a deck from below");

                    // The slopes are roofs to the game's rule; only the little ramp of snow before the deck may be steeper on its low side
                    if (built.Roofs[i].Y > built.Roofs[built.Roofs.Count - 1].Y + 1.5) Assert.That(WallRules.IsTop(n.Y), Is.True, "slope " + n.Y);
                }

                double low = double.MaxValue;
                foreach (Vec3 v in built.Walls)
                {
                    low = Math.Min(low, v.Y);
                    Assert.That(v.Y > scene.Snow(c.X + v.X, c.Z + v.Z) - lift + 0.05 || v.Y < scene.Snow(c.X + v.X, c.Z + v.Z) - lift - 0.05, "ends at the snow");
                }
                foreach (Vec3 v in built.Walls) if (v.Y < low + 0.01) Assert.That(v.Y, Is.LessThan(scene.Snow(c.X + v.X, c.Z + v.Z) - lift - 0.5), "a wall that ends over the snow");
            }
        }

        [Test]
        public void ARiderWhoComesAtACabinSlowly_IsNotHeld()
        {
            var scene = new CliffScene(3);
            var held = new List<string>();
            int rides = 0;
            foreach (AFrameCabin cabin in Some(scene, 3))
            {
                AFrameCabin c = cabin;
                double lift = scene.Snow(c.X, c.Z);
                double Snow(double x, double z) => scene.Snow(c.X + x, c.Z + z) - lift;
                AFrameArt.Built built = Build(in c, scene);
                var deck = built.Roofs.GetRange(built.Roofs.Count - 12, 12);      // and the ramp before it: what a rider at the gable stands on
                var rider = new CliffRider(built.Walls, deck, Snow) { Building = true };
                foreach (float kmh in new[] { 12f, 35f })
                {
                    for (double from = -c.Reach; from <= c.Reach; from += c.Reach / 5)
                    {
                        rides++;
                        if (!rider.GoesOver(from, -c.Reach - 6, 0f, kmh, c.Reach + 3, t => 0f)) held.Add(c.Place + " size " + c.Size + " from " + from.ToString("F1") + " at " + kmh + ": held at " + rider.X.ToString("F1") + "," + rider.Z.ToString("F1"));
                    }
                }
            }
            Assert.That(held, Is.Empty, held.Count + " of " + rides + "\n" + string.Join("\n", held));
        }

        [Test]
        public void TheStovepipe_StandsOverTheRidge_AndTheSmokeStartsThere()
        {
            var scene = new CliffScene(8);
            foreach (AFrameCabin c in Some(scene, 2))
            {
                AFrameArt.Built built = Build(in c, scene);
                Assert.That(built.Chimneys.Count, Is.EqualTo(1));
                float highest = float.MinValue;
                foreach (ArtPart part in built.Model.Parts) foreach (Vec3 v in part.Vertices) highest = Math.Max(highest, v.Y);
                Assert.That(built.Chimneys[0].Y, Is.InRange(highest - 0.1f, highest + 0.1f));
            }
        }

        [Test]
        public void TheSmoke_RisesFromThePipe_LeansWithTheWind_AndFitsItsMesh()
        {
            var eye = new SoftEye { Position = new Vec3(0f, 4f, -30f), Right = new Vec3(1f, 0f, 0f), Up = Vec3.Up, Forward = new Vec3(0f, 0f, 1f), TanHalfFov = 0.6f, Aspect = 1.7f };
            var tip = new Vec3(2f, 6f, 0f);
            float Lean(float wind)
            {
                double sum = 0, weight = 0;
                for (float time = 0; time < 20; time += 0.31f)
                {
                    var mesh = new SoftMesh(ChimneySmokeRules.Vertices, ChimneySmokeRules.Indices);
                    for (int k = 0; k < ChimneySmokeRules.Most; k++) ChimneySmokeRules.Draw(mesh, in eye, tip, time, k * 7 + 3, wind, 1f, 1f);
                    Assert.That(mesh.VertexCount, Is.GreaterThan(0));
                    for (int i = 0; i < mesh.VertexCount; i++)
                    {
                        SoftVertex v = mesh.Vertices[i];
                        Assert.That(v.A, Is.InRange(0f, ChimneySmokeRules.Strength));
                        Assert.That(v.Y, Is.InRange(tip.Y - 0.6f, tip.Y + ChimneySmokeRules.Height + 2f));
                        sum += v.X * v.A;
                        weight += v.A;
                    }
                }
                return (float)(sum / weight);
            }
            Assert.That(Lean(3f), Is.GreaterThan(tip.X + 0.4f));
            Assert.That(Lean(-3f), Is.LessThan(tip.X - 0.4f));

            Assert.That(ChimneySmokeRules.Share(50f), Is.EqualTo(1f));
            Assert.That(ChimneySmokeRules.Share(ChimneySmokeRules.Far), Is.Zero);
            var none = new SoftMesh(ChimneySmokeRules.Vertices, ChimneySmokeRules.Indices);
            ChimneySmokeRules.Draw(none, in eye, tip, 5f, 1, 0f, 1f, 0f);
            Assert.That(none.VertexCount, Is.Zero);
        }
    }
}
