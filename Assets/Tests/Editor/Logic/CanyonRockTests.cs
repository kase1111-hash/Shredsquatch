using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The canyons' rock and dressing as they are built (CanyonFaces, CanyonArt): the same whichever chunk asks, light enough, and nobody held
    /// anywhere: riders go down them straight, by the bends, weaving, over the rim and set down slow in any place (CanyonRider).
    /// </summary>
    [TestFixture]
    public class CanyonRockTests
    {
        private const double ChunkSize = 256;

        private static RockFaceArt.Built Part(CliffScene scene, in BigRide r, int row, bool light)
        {
            return CanyonRider.Build(in r, scene.Snow, row * ChunkSize - 128, row * ChunkSize + 128, light);
        }

        [Test]
        public void AChunksShare_IsLightEnough_AndTheSharesMakeTheWhole()
        {
            foreach (int seed in new[] { 1, 2, 5, 7, 42 })
            {
                var scene = new CliffScene(seed);
                foreach (BigRide r in CanyonShapeTests.Canyons(seed, 2))
                {
                    int whole = CanyonRider.Build(in r, scene.Snow, r.Z - 60, r.End + 60, false).Model.TriangleCount, sum = 0;
                    for (int row = (int)Math.Floor((r.Z + 128) / ChunkSize); row <= (int)Math.Floor((r.End + 128) / ChunkSize); row++)
                    {
                        RockFaceArt.Built full = Part(scene, in r, row, false), light = Part(scene, in r, row, true);
                        Assert.Less(full.Model.TriangleCount, 6900, $"seed {seed}, row {row}");
                        Assert.Less(light.Model.TriangleCount, 3400, $"seed {seed}, row {row}: light");
                        Assert.LessOrEqual(full.Model.Parts.Count, 14, "draw calls");
                        Assert.Less(full.Solid.Count / 3 + full.MoreSolids.Sum(m => m.Count / 3), 2600, "the solid");
                        sum += full.Model.TriangleCount;
                    }
                    Assert.AreEqual(whole, sum, 0.06 * whole, $"seed {seed}: nothing twice and nothing left out");
                }
            }
        }

        [Test]
        public void TheRock_CoversTheStepInTheSnow()
        {
            foreach (int seed in new[] { 2, 5, 42 })
            {
                var scene = new CliffScene(seed);
                foreach (BigRide r in CanyonShapeTests.Canyons(seed, 2))
                {
                    CanyonShape.Canyon c = CanyonShape.Of(in r);
                    RockFaceArt.Built built = CanyonRider.Build(in r, scene.Snow, r.Z - 60, r.End + 60, false);

                    // At a rider's height across the floor the first thing met is the guide, to either side
                    var solid = new CliffRider(built.Solid, built.Cap, (u, v) => scene.Snow(r.X + u, r.Z + v));
                    for (double v = 70; v < 470; v += 9)
                    {
                        double middle = CanyonShape.MiddleAt(in c, v);
                        foreach (int side in new[] { -1, 1 })
                        {
                            double reach = 0, most = CanyonShape.RockAt(in c, side, v) + 1;
                            solid.Z = v;
                            for (; reach < most; reach += 0.1)
                            {
                                solid.X = middle + side * reach;
                                if (solid.Touches(solid.Floor(solid.X, v, scene.Snow(r.X + solid.X, r.Z + v) + 1.2), out _, out _, out _)) break;
                            }
                            Assert.Less(reach, most, $"seed {seed}: no wall at {v} on side {side}");
                            Assert.Greater(reach, CanyonShape.RockAt(in c, side, v) - CanyonShape.Guide - 1.6, $"seed {seed}: the wall at {v} on side {side} stands out into the way");
                        }
                    }
                }
            }
        }

        [Test]
        public void NobodyIsHeld_HoweverTheyRideThroughIt()
        {
            int rides = 0, followed = 0, wiped = 0;
            var held = new List<string>();
            foreach (int seed in new[] { 2, 5, 7, 42, 102, 119 })
            {
                var scene = new CliffScene(seed);
                foreach (BigRide r in CanyonShapeTests.Canyons(seed, 2))
                {
                    CanyonShape.Canyon c = CanyonShape.Of(in r);
                    var rider = new CanyonRider(in r, scene.Snow);
                    void Go(string how, double u, double v, float heading, float kmh, Func<CanyonRider, float> steer)
                    {
                        rides++;
                        if (!rider.Rides(u, v, heading, kmh, steer, 240, Math.Max(49f, kmh))) held.Add($"seed {seed} x {r.X} z {r.Z}: {how} at {kmh} from {u:F1}, {v:F1}, held at {rider.U:F1}, {rider.V:F1}");
                    }

                    foreach (float kmh in new[] { 14f, 45f, 90f, 120f })
                    {
                        Go("by the bends", 0, -20, 0f, kmh, q => q.Follow(10 + q.Kmh / 3.6 * 0.8));
                        if (kmh == 90f)
                        {
                            followed++;
                            wiped += rider.Wipeouts;
                        }
                        foreach (double u in new[] { -22.0, -7, 0, 15 }) Go("straight", u, -20, 0f, kmh, q => 0f);
                        Go("weaving", 3, -20, 0f, kmh, q => (float)Math.Sin(q.Seconds * 4));
                        foreach (double v in new[] { 70.0, 150, c.V2 - 28, 310, 400 }) Go("over the rim", v < 200 ? -33 : 33, v, v < 200 ? 60f : -60f, kmh, q => 0f);
                    }
                    for (double v = 40; v < 500; v += 46)
                    {
                        foreach (int side in new[] { -1, 1 })
                        {
                            double wall = CanyonShape.RockAt(in c, side, v) - CanyonShape.Guide - 0.7;
                            Go("set down at the wall", CanyonShape.MiddleAt(in c, v) + side * wall, v, 80f * side, 3f, q => 0f);
                        }
                        Go("set down in the middle", CanyonShape.NearestFloor(in c, CanyonShape.MiddleAt(in c, v), v, 1), v, 0f, 3f, q => 0f);
                    }
                }
            }
            Assert.IsEmpty(held, string.Join("\n", held.Take(8)));
            Assert.Greater(rides, 600);
            Assert.LessOrEqual(wiped, 1 + followed / 4, "tough, but a rider who follows the bends at 90 km/h comes through on their feet");
        }
    }
}
