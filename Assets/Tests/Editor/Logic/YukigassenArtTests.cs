using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Yukigassen;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What a snow gauntlet is built of: every piece within its triangles and lit, nothing in the lane or low over it, walls that
    /// are as high as the game has them and that everybody can look over; and two teams nobody mixes up.
    /// </summary>
    [TestFixture]
    public class YukigassenArtTests
    {
        private const float Fall = YukigassenLayout.Fall;

        private static IEnumerable<(string name, LightShowModel model, int most)> Pieces(bool light)
        {
            yield return ("start", YukigassenArt.Gate(false, Fall, light), 5200);
            yield return ("finish", YukigassenArt.Gate(true, Fall, light), 5200);
            yield return ("lane", YukigassenArt.Lane(6.7f, Fall, light), 2000);
            foreach (int side in new[] { -1, 1 })
            {
                for (int shape = 0; shape < YukigassenLayout.Shapes; shape++) yield return ("fort " + shape + side, YukigassenArt.Fort(shape, side, YukigassenLayout.Turned(shape, side), Fall, light), 2100);
                yield return ("rubble " + side, YukigassenArt.Rubble(side, YukigassenLayout.Turned(1, side), Fall, light), 600);
                yield return ("ball " + side, YukigassenArt.Ball(side), 120);
                yield return ("held " + side, YukigassenArt.Held(side), 140);
            }
            yield return ("shadow", YukigassenArt.Shadow(Fall), 24);
        }

        [Test]
        public void EveryPiece_IsWhole_AndWithinItsTriangles()
        {
            foreach (bool light in new[] { false, true })
            {
                foreach ((string name, LightShowModel m, int most) in Pieces(light))
                {
                    Assert.That(m.Triangles, Is.InRange(1, most), name);
                    Assert.AreEqual(m.Triangles, m.Cells.Length, name);
                    Assert.AreEqual(m.Triangles * 3, m.Vertices.Length, name);
                    Assert.IsTrue(m.Vertices.Concat(m.Normals).All(v => !float.IsNaN(v.X + v.Y + v.Z) && !float.IsInfinity(v.X + v.Y + v.Z)), name);
                    Assert.IsTrue(m.Lamps.All(l => LightShowPalette.IsLight(l.Cell)), name);
                }
            }
            for (int shape = 0; shape < YukigassenLayout.Shapes; shape++)
                Assert.Less(YukigassenArt.Fort(shape, 1, 0.5f, Fall, true).Triangles, YukigassenArt.Fort(shape, 1, 0.5f, Fall, false).Triangles, "fewer with the light tree line");
        }

        [Test]
        public void NothingStandsInTheLane_AndTheClothHangsHigh()
        {
            foreach ((string name, LightShowModel m, _) in Pieces(false))
            {
                if (!name.StartsWith("start") && !name.StartsWith("finish") && name != "lane") continue;
                foreach (Vec3 v in m.Vertices)
                {
                    // The painted lines lie flat on the snow; all else is beside it or well overhead
                    float over = v.Y + Fall * v.Z;
                    if (Math.Abs(v.X) < YukigassenLayout.LaneHalf - 0.05f && over > 0.12f) Assert.Greater(over, 4.2f, $"{name}: something at {v.X:0.0}, {over:0.0}");
                }
            }
            foreach (int seed in new[] { 1, 7, 42, 99, 1234 })
            {
                foreach (YukigassenFort fort in new YukigassenLayout(seed, 0, 0).Fort)
                {
                    LightShowModel m = YukigassenArt.Fort(fort.Shape, fort.Side, fort.Yaw, Fall, false);
                    foreach (Vec3 v in m.Vertices) Assert.Greater((fort.U + v.X) * fort.Side, YukigassenLayout.LaneHalf - 0.3f, "a fort reaches into the lane, seed " + seed);
                }
            }
        }

        [Test]
        public void Everybody_LooksOverTheirWall()
        {
            for (int look = 0; look < YukigassenLooks.Count; look++)
            {
                YukigassenLooks.Look l = YukigassenLooks.Get(look);
                // A body's eyes are some 1.5 m up
                Assert.Greater(1.5f * l.Size, YukigassenLayout.WallHigh + 0.2f);
                Assert.That(l.Voice, Is.InRange(0, 7));
            }
        }

        [Test]
        public void TheTeams_AreTheirColours_AndNeighboursDiffer()
        {
            Assert.AreEqual(YukigassenLooks.TeamSize * 2, YukigassenLooks.Count);
            for (int look = 0; look < YukigassenLooks.Count; look++)
            {
                ArtColor top = YukigassenLooks.Get(look).Tone(PersonTone.Top);
                if (look < YukigassenLooks.TeamSize) Assert.Greater(top.R, top.B * 2f, "red " + look);
                else Assert.Greater(top.B, top.R * 2f, "blue " + look);
            }
            foreach (double turn in new[] { 0.0, 0.31, 0.77, 0.9999 })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    for (int place = 0; place + 2 < YukigassenLayout.Spots; place++)
                    {
                        int look = YukigassenLooks.Of(side, place, turn);
                        Assert.That(look, Is.InRange(0, YukigassenLooks.Count - 1));
                        Assert.AreEqual(side < 0, look < YukigassenLooks.TeamSize);
                        Assert.AreNotEqual(look, YukigassenLooks.Of(side, place + 2, turn), "a double at the next fort of the side");
                    }
                }
            }
        }
    }
}
