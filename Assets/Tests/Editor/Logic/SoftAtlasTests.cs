using System;
using System.Runtime.InteropServices;
using NUnit.Framework;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The one picture the trails and the dust are cut from: soft edges, no neighbour showing, flames that repeat without a seam.</summary>
    [TestFixture]
    public class SoftAtlasTests
    {
        private static readonly byte[] Picture = SoftAtlas.Build();

        private static int Alpha(int x, int y) => Picture[(y * SoftAtlas.Size + x) * 4 + 3];

        [Test]
        public void ItIsTheSameEveryTime()
        {
            Assert.AreEqual(SoftAtlas.Size * SoftAtlas.Size * 4, Picture.Length);
            CollectionAssert.AreEqual(Picture, SoftAtlas.Build());
        }

        // Two clear pixels round each shape, so none shows a hard edge or its neighbour drawn small
        [Test]
        public void EveryCellIsClearAtItsEdge_AndNotInItsMiddle()
        {
            for (int cell = 0; cell < 8; cell++)
            {
                if (cell == (int)SoftCell.Streak) continue;     // runs on along u; clear along v below
                int left = cell % 4 * SoftAtlas.CellSize, bottom = SoftAtlas.Size / 2 + cell / 4 * SoftAtlas.CellSize;
                int most = 0;
                for (int y = 0; y < SoftAtlas.CellSize; y++)
                {
                    for (int x = 0; x < SoftAtlas.CellSize; x++)
                    {
                        int alpha = Alpha(left + x, bottom + y);
                        most = Math.Max(most, alpha);
                        bool edge = x < 2 || y < 2 || x >= SoftAtlas.CellSize - 2 || y >= SoftAtlas.CellSize - 2;
                        if (edge) Assert.AreEqual(0, alpha, (SoftCell)cell + " at " + x + ", " + y);
                    }
                }
                Assert.Greater(most, 180, ((SoftCell)cell).ToString());
            }
        }

        [Test]
        public void TheStreaksAreClearAtBothSidesAndSolidInTheMiddle()
        {
            foreach (float u in new[] { SoftAtlas.StreakU, SoftAtlas.SolidU })
            {
                int x = (int)(u * SoftAtlas.Size);
                Assert.Less(Alpha(x, (int)(SoftAtlas.StreakV0 * SoftAtlas.Size)), 8);
                Assert.Less(Alpha(x, (int)(SoftAtlas.StreakV1 * SoftAtlas.Size)), 8);
                Assert.Greater(Alpha(x, (int)(SoftAtlas.SolidV * SoftAtlas.Size)), 230);
            }
        }

        [Test]
        public void TheFlamesRepeatWithoutASeam_AndHaveGapsBetweenThem()
        {
            int top = (int)(SoftAtlas.Size * SoftAtlas.FlameTop);
            int gaps = 0;
            for (int y = 0; y < top; y++)
            {
                int across = Math.Abs(Alpha(SoftAtlas.Size - 1, y) - Alpha(0, y));
                int beside = 0;
                for (int x = 1; x < SoftAtlas.Size; x++) beside = Math.Max(beside, Math.Abs(Alpha(x, y) - Alpha(x - 1, y)));
                Assert.LessOrEqual(across, beside + 2, "row " + y);
            }
            for (int x = 0; x < SoftAtlas.Size; x++)
            {
                Assert.Less(Alpha(x, top - 1), 8, "nothing burns through the top");
                if (Alpha(x, top / 2) < 40) gaps++;
            }
            Assert.Greater(gaps, SoftAtlas.Size / 6, "the snow shows between them");
        }

        // SoftMeshView tells the graphics card this layout by hand
        [Test]
        public void APointIsLaidOutAsTheMeshSaysItIs()
        {
            Assert.AreEqual(40, Marshal.SizeOf<SoftVertex>());
            Assert.AreEqual(12, (int)Marshal.OffsetOf<SoftVertex>("R"));
            Assert.AreEqual(28, (int)Marshal.OffsetOf<SoftVertex>("U"));
            Assert.AreEqual(36, (int)Marshal.OffsetOf<SoftVertex>("Add"));
        }

        [Test]
        public void AFullMeshTakesNoMore()
        {
            var mesh = new SoftMesh(4, 6);
            for (int i = 0; i < 4; i++) Assert.AreEqual(i, mesh.Add(default, default, 1f, 0f, 0f, 0f));
            Assert.AreEqual(-1, mesh.Add(default, default, 1f, 0f, 0f, 0f));
            mesh.Quad(0, 1, 2, 3);
            mesh.Quad(0, 1, 2, 3);
            mesh.Quad(-1, 1, 2, 3);
            Assert.AreEqual(2, mesh.Triangles);
            Assert.IsFalse(mesh.HasRoom(1, 0));
            mesh.Clear();
            Assert.IsTrue(mesh.HasRoom(4, 6));
        }

        [Test]
        public void SunlitSnowIsDay_MoonlitSnowIsNight()
        {
            Assert.AreEqual(0f, TrailLight.Dark(0.95f, 0.93f, 0.85f));
            Assert.AreEqual(0f, TrailLight.Dark(1f, 1f, 1f));
            Assert.Greater(TrailLight.Dark(0.14f, 0.17f, 0.3f), 0.85f);
            Assert.AreEqual(1f, TrailLight.Dark(0f, 0f, 0f));
        }
    }
}
