using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The ski jump's look and its solids (SkiJumpArt, SkiJumpSite): cheap enough for a phone, and what looks solid is.</summary>
    [TestFixture]
    public class SkiJumpArtTests
    {
        private static readonly SkiJumpPlace Place = SkiJumpLayout.At(42, 0, 0);

        private static float Ground(double x, double z)
        {
            double v = z - CourseMap.SectionStart(CourseSection.Cliffs, 0);
            return (float)(CliffTerraces.Height(42, 0, x, v) - CliffTerraces.Fall(v));
        }

        private static List<SkiJumpItem> Items()
        {
            var items = new List<SkiJumpItem>();
            SkiJumpSite.Items(Place, items);
            return items;
        }

        [Test]
        public void AWholeJump_StaysInItsBudget([Values(false, true)] bool light)
        {
            SkiJumpArt.Build(Items(), Place.X, Place.LipZ, Ground, light, out ArtModel solids, out ArtModel flat);
            Assert.That(solids.TriangleCount + flat.TriangleCount, Is.InRange(2000, light ? SkiJumpArt.LightMaxTriangles : SkiJumpArt.MaxTriangles));
            Assert.LessOrEqual(solids.Parts.Count + flat.Parts.Count, SkiJumpArt.MaxParts);
            foreach (ArtModel model in new[] { solids, flat })
            {
                foreach (ArtPart part in model.Parts)
                {
                    foreach (Vec3 v in part.Vertices) Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z), part.Name);
                }
            }
        }

        [Test]
        public void EveryKind_IsDrawn([Values(false, true)] bool light)
        {
            foreach (SkiJumpItemKind kind in Enum.GetValues(typeof(SkiJumpItemKind)))
            {
                List<SkiJumpItem> some = Items().FindAll(i => i.Kind == kind);
                Assert.Greater(some.Count, 0, kind.ToString());
                SkiJumpArt.Build(some, Place.X, Place.LipZ, Ground, light, out ArtModel solids, out ArtModel flat);
                Assert.Greater(solids.TriangleCount + flat.TriangleCount, 0, kind.ToString());
            }
        }

        [Test]
        public void WhatIsPainted_LiesOnTheSnowOrTheTable()
        {
            var items = Items().FindAll(i => i.Kind == SkiJumpItemKind.Line || i.Kind == SkiJumpItemKind.InRun || i.Kind == SkiJumpItemKind.Funnel);
            SkiJumpArt.Build(items, Place.X, Place.LipZ, Ground, false, out _, out ArtModel flat);
            foreach (ArtPart part in flat.Parts)
            {
                for (int i = 0; i < part.Vertices.Count; i++)
                {
                    Vec3 v = part.Vertices[i];
                    Assert.That(v.Y - Ground(Place.X + v.X, Place.LipZ + v.Z), Is.InRange(0.02f, 0.2f));
                    Assert.Greater(part.Normals[i].Y, 0.7f, "seen from above");
                }
            }
        }

        [Test]
        public void Solids_AreClosedUpright_AndTheScreenHangsOverEveryHead()
        {
            var walls = new List<Vec3>();
            foreach (SkiJumpItem item in Items()) SkiJumpSite.Solid(in item, Place.X, Place.LipZ, Ground, walls);
            Assert.Greater(walls.Count, 0);
            Assert.AreEqual(0, walls.Count % 3);
            Assert.Less(walls.Count / 3, 200, "a small collider");
            for (int i = 0; i < walls.Count; i += 3)
            {
                Vec3 normal = Vec3.Cross(walls[i + 1] - walls[i], walls[i + 2] - walls[i]);
                Assert.Greater(normal.Length, 1e-5f, "no sliver");
                Assert.Greater(normal.Normalized().Y, -0.5f, "nothing faces the snow");
            }

            SkiJumpItem board = Items().Find(i => i.Kind == SkiJumpItemKind.Board);
            float foot = SkiJumpArt.ScreenFoot(in board, Ground);
            for (double u = -15; u <= 15; u += 3) Assert.Greater(foot - Ground(Place.X + u, Place.BoardZ), 7.5f);
        }

        [Test]
        public void TheRails_StandBesideTheTable_AsHighAsTheyLook()
        {
            Vec3[][] deck = SkiJumpSite.Deck(in Place, Place.X, Place.LipZ, Ground);
            foreach (int side in new[] { -1, 1 })
            {
                Vec3[][] rail = SkiJumpSite.RailCuts(in Place, side, Place.X, Place.LipZ, Ground);
                Assert.Less(rail[0][1].Y - Ground(Place.X + rail[0][1].X, Place.LipZ + rail[0][1].Z), 0.1f, "its head is a point on the snow");
                for (int i = 1; i < rail.Length; i++)
                {
                    float over = Math.Max(Ground(Place.X + rail[i][1].X, Place.LipZ + rail[i][1].Z),
                        rail[i][1].Z > -SkiJumpLayout.TableLength ? SkiJumpSite.DeckHeight(deck, rail[i][1].Z, side < 0 ? 0 : SkiJumpSite.DeckAcross) : float.MinValue);
                    Assert.AreEqual(SkiJumpSite.RailHigh, rail[i][1].Y - over, 0.01f);
                    Assert.Greater(Math.Min(Math.Abs(rail[i][0].X), Math.Abs(rail[i][2].X)), SkiJumpLayout.TableHalf + 0.2, "beside the table");
                }
            }
        }
    }
}
