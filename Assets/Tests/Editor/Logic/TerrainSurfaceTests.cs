using System;
using NUnit.Framework;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The height and normal of the snow as it is drawn: exact on both triangles of a grid cell,
    /// split along the same diagonal TerrainChunk winds its mesh along.
    /// </summary>
    [TestFixture]
    public class TerrainSurfaceTests
    {
        private const float H00 = 3.2f, H10 = 1.1f, H01 = -0.7f, H11 = 4.9f;

        [Test]
        public void Corners_AreExact()
        {
            Assert.AreEqual(H00, TerrainSurface.PlanarHeight(H00, H10, H01, H11, 0f, 0f), 1e-6f);
            Assert.AreEqual(H10, TerrainSurface.PlanarHeight(H00, H10, H01, H11, 1f, 0f), 1e-6f);
            Assert.AreEqual(H01, TerrainSurface.PlanarHeight(H00, H10, H01, H11, 0f, 1f), 1e-6f);
            Assert.AreEqual(H11, TerrainSurface.PlanarHeight(H00, H10, H01, H11, 1f, 1f), 1e-6f);
        }

        [Test]
        public void Edges_AndTheDiagonal_AreStraight()
        {
            for (int i = 0; i <= 10; i++)
            {
                float t = i / 10f;
                Assert.AreEqual(H00 + (H10 - H00) * t, TerrainSurface.PlanarHeight(H00, H10, H01, H11, t, 0f), 1e-5f, "z0 edge");
                Assert.AreEqual(H01 + (H11 - H01) * t, TerrainSurface.PlanarHeight(H00, H10, H01, H11, t, 1f), 1e-5f, "z1 edge");
                Assert.AreEqual(H00 + (H01 - H00) * t, TerrainSurface.PlanarHeight(H00, H10, H01, H11, 0f, t), 1e-5f, "x0 edge");
                Assert.AreEqual(H10 + (H11 - H10) * t, TerrainSurface.PlanarHeight(H00, H10, H01, H11, 1f, t), 1e-5f, "x1 edge");
                Assert.AreEqual(H00 + (H11 - H00) * t, TerrainSurface.PlanarHeight(H00, H10, H01, H11, t, t), 1e-5f, "diagonal");
            }
        }

        [Test]
        public void EachHalf_IsThePlaneThroughItsCorners()
        {
            var random = new Random(7);
            for (int i = 0; i < 500; i++)
            {
                float tx = (float)random.NextDouble();
                float tz = (float)random.NextDouble();
                float height = TerrainSurface.PlanarHeight(H00, H10, H01, H11, tx, tz);

                // Barycentric weights on the triangle the point is in
                float expected = tx >= tz
                    ? Plane(0f, 0f, H00, 1f, 0f, H10, 1f, 1f, H11, tx, tz)
                    : Plane(0f, 0f, H00, 0f, 1f, H01, 1f, 1f, H11, tx, tz);
                Assert.AreEqual(expected, height, 1e-4f, "at " + tx + ", " + tz);
            }
        }

        [Test]
        public void TheBilinearHeight_CutsThroughByAtMostAQuarterOfTheTwist()
        {
            float twist = H00 - H10 - H01 + H11;
            var random = new Random(11);
            for (int i = 0; i < 500; i++)
            {
                float tx = (float)random.NextDouble();
                float tz = (float)random.NextDouble();
                float gap = Math.Abs(TerrainSurface.PlanarHeight(H00, H10, H01, H11, tx, tz)
                    - TerrainSurface.BilinearHeight(H00, H10, H01, H11, tx, tz));
                Assert.LessOrEqual(gap, Math.Abs(twist) / 4f + 1e-4f);
            }

            float centre = Math.Abs(TerrainSurface.PlanarHeight(H00, H10, H01, H11, 0.5f, 0.5f)
                - TerrainSurface.BilinearHeight(H00, H10, H01, H11, 0.5f, 0.5f));
            Assert.AreEqual(Math.Abs(twist) / 4f, centre, 1e-4f);
        }

        [Test]
        public void Normal_FacesUp_AndMatchesTheMeshWinding()
        {
            // One cell of TerrainChunk's grid, 4 m on a side: vertices v (x0,z0), v+1 (x1,z0),
            // v+width (x0,z1), v+width+1 (x1,z1); triangles (v, v+width, v+width+1) and
            // (v+width+1, v+1, v)
            const float s = 4f;
            float[] p00 = { 0f, H00, 0f };
            float[] p10 = { s, H10, 0f };
            float[] p01 = { 0f, H01, s };
            float[] p11 = { s, H11, s };

            float[] upper = FaceNormal(p00, p01, p11);   // the tz > tx half
            float[] lower = FaceNormal(p11, p10, p00);   // the tx >= tz half
            Assert.Greater(upper[1], 0f, "the winding faces up");
            Assert.Greater(lower[1], 0f, "the winding faces up");

            TerrainSurface.PlanarNormal(H00, H10, H01, H11, 0.2f, 0.7f, s, out float ux, out float uy, out float uz);
            TerrainSurface.PlanarNormal(H00, H10, H01, H11, 0.7f, 0.2f, s, out float lx, out float ly, out float lz);

            Assert.AreEqual(upper[0], ux, 1e-5f);
            Assert.AreEqual(upper[1], uy, 1e-5f);
            Assert.AreEqual(upper[2], uz, 1e-5f);
            Assert.AreEqual(lower[0], lx, 1e-5f);
            Assert.AreEqual(lower[1], ly, 1e-5f);
            Assert.AreEqual(lower[2], lz, 1e-5f);
            Assert.AreEqual(1f, ux * ux + uy * uy + uz * uz, 1e-5f);
        }

        [Test]
        public void FlatGround_IsLevel()
        {
            Assert.AreEqual(2f, TerrainSurface.PlanarHeight(2f, 2f, 2f, 2f, 0.3f, 0.8f), 1e-6f);
            TerrainSurface.PlanarNormal(2f, 2f, 2f, 2f, 0.3f, 0.8f, 2f, out float x, out float y, out float z);
            Assert.AreEqual(0f, x, 1e-6f);
            Assert.AreEqual(1f, y, 1e-6f);
            Assert.AreEqual(0f, z, 1e-6f);
        }

        // Height at (x, z) of the plane through three points
        private static float Plane(float x1, float z1, float h1, float x2, float z2, float h2, float x3, float z3, float h3,
            float x, float z)
        {
            float det = (z2 - z3) * (x1 - x3) + (x3 - x2) * (z1 - z3);
            float a = ((z2 - z3) * (x - x3) + (x3 - x2) * (z - z3)) / det;
            float b = ((z3 - z1) * (x - x3) + (x1 - x3) * (z - z3)) / det;
            float c = 1f - a - b;
            return a * h1 + b * h2 + c * h3;
        }

        // Unity's front face: Cross(b - a, c - a), normalised
        private static float[] FaceNormal(float[] a, float[] b, float[] c)
        {
            float ex = b[0] - a[0], ey = b[1] - a[1], ez = b[2] - a[2];
            float fx = c[0] - a[0], fy = c[1] - a[1], fz = c[2] - a[2];
            float x = ey * fz - ez * fy;
            float y = ez * fx - ex * fz;
            float z = ex * fy - ey * fx;
            float length = (float)Math.Sqrt(x * x + y * y + z * z);
            return new[] { x / length, y / length, z / length };
        }
    }
}
