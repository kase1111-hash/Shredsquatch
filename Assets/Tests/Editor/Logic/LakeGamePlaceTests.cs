using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.MiniGames;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The ice fishing's place on the lake: one to a lake, found from above, its mat on snow, its hole on good ice, nothing in the way.</summary>
    [TestFixture]
    public class LakeGamePlaceTests
    {
        private static readonly TerrainFeatureSettings On = new TerrainFeatureSettings();

        private static IEnumerable<(int Seed, int Cycle, int Lane, MiniGamePlace Place)> Places()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    for (int lane = -1; lane <= 1; lane++)
                    {
                        Assert.IsTrue(LakeGamePlace.At(seed * 37, cycle, lane, out MiniGamePlace place));
                        yield return (seed * 37, cycle, lane, place);
                    }
                }
            }
        }

        [Test]
        public void ComingDown_TheNextOneIsFound_AndPastItTheOneAfter()
        {
            foreach (var (seed, cycle, lane, place) in Places())
            {
                float x = place.X;
                Assert.IsTrue(LakeGamePlace.TryNext(seed, On, x, place.MatFromZ - 100, 300, out MiniGamePlace next));
                Assert.AreEqual((cycle, lane, place.Z), (next.Cycle, next.Lane, next.Z));
                Assert.IsTrue(LakeGamePlace.TryNext(seed, On, x, place.MatToZ - 0.5, 0, out next), "still on it");
                Assert.IsFalse(LakeGamePlace.TryNext(seed, On, x, place.MatFromZ - 500, 300, out _), "too far off yet");
                Assert.IsFalse(LakeGamePlace.TryNext(seed, On, x, place.MatToZ + 1, 300, out _), "gone by");
                Assert.IsTrue(LakeGamePlace.TryNext(seed, On, x, place.MatToZ + 1, 1e9, out next));
                Assert.AreEqual(cycle + 1, next.Cycle);
            }
            Assert.IsFalse(LakeGamePlace.TryNext(7, new TerrainFeatureSettings { Sections = false }, 0f, 0, 1e9, out _), "no lake, no fishing");
            Assert.IsFalse(LakeGamePlace.TryNext(7, On, float.NaN, 0, 1e9, out _));
        }

        [Test]
        public void TheMat_IsOnSnow_TheHoleOnGoodIce_AndNothingSolidIsNear()
        {
            foreach (var (seed, cycle, lane, place) in Places())
            {
                string at = $"seed {seed} lake {cycle}/{lane}";
                Assert.AreEqual(LakeGamePlace.MatAside, Math.Abs((place.MatFromX + place.MatToX) * 0.5 - place.X), 0.01, at);
                Assert.AreEqual(Math.Sign((place.MatFromX + place.MatToX) * 0.5 - place.X), place.Side, at);
                Assert.Greater(place.MatToZ, place.MatFromZ + 8, at);
                Assert.Less(place.MatToZ, place.Z, at + ": who does not stop goes by above the hole's side");

                double mat = place.Z - LakeGamePlace.MatFromHole;
                for (double x = place.MatFromX + 0.5; x < place.MatToX; x += 1)
                {
                    for (double z = mat - 25; z < mat + LakeGamePlace.MatLength; z += 1) Assert.AreEqual(0.0, LakeLayout.IceAt(seed, x, z), at + " has snow to brake on");
                }
                for (double x = place.X - 6; x <= place.X + 6; x += 2)
                {
                    for (double z = place.Z - 6; z <= place.Z + 6; z += 2) Assert.IsFalse(LakeLayout.ThinAt(seed, x, z), at);
                }
                Assert.IsTrue(LakeLayout.Blocks(seed, On, place.X, place.Z), at + ": no pickup in the hole");
                Assert.AreEqual(CourseSection.Lake, CourseMap.SectionAt(place.Z), at);
            }
        }
    }
}
