using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>What the tests of the board, the bindings and the boots all ask of a model.</summary>
    internal static class ArtProbe
    {
        public static ArtPart Part(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) return part;
            }
            Assert.Fail(model.Name + " has no part " + name);
            return null;
        }

        /// <summary>Every triangle has a size, and every corner a unit normal on the side the face is seen from.</summary>
        public static void AssertSound(ArtModel model)
        {
            foreach (ArtPart part in model.Parts)
            {
                string name = model.Name + " " + part.Name;
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count, name);
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 face = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]);
                    Assert.That(face.Length, Is.GreaterThan(1e-9f), name + ": triangle " + i / 3 + " is a line");
                    for (int j = i; j < i + 3; j++)
                    {
                        Assert.AreEqual(1f, part.Normals[j].Length, 0.01f, name + ": normal " + j);
                        Assert.Greater(Vec3.Dot(part.Normals[j], face.Normalized()), 0.4f, name + ": normal " + j + " looks away from its face");
                    }
                }
            }
        }

        /// <summary>How far p is from the nearest triangle of a part.</summary>
        public static float Distance(Vec3 p, ArtPart part)
        {
            float best = float.MaxValue;
            List<Vec3> v = part.Vertices;
            for (int i = 0; i < v.Count; i += 3) best = Math.Min(best, (p - Nearest(p, v[i], v[i + 1], v[i + 2])).Length);
            return best;
        }

        private static Vec3 Nearest(Vec3 p, Vec3 a, Vec3 b, Vec3 c)
        {
            Vec3 n = Vec3.Cross(b - a, c - a).Normalized();
            Vec3 q = p - n * Vec3.Dot(p - a, n);
            if (Inside(q, a, b, n) && Inside(q, b, c, n) && Inside(q, c, a, n)) return q;

            Vec3 best = OnLine(p, a, b);
            foreach (Vec3 other in new[] { OnLine(p, b, c), OnLine(p, c, a) })
            {
                if ((p - other).Length < (p - best).Length) best = other;
            }
            return best;
        }

        private static bool Inside(Vec3 q, Vec3 a, Vec3 b, Vec3 n) => Vec3.Dot(Vec3.Cross(b - a, q - a), n) >= 0f;

        private static Vec3 OnLine(Vec3 p, Vec3 a, Vec3 b)
        {
            Vec3 ab = b - a;
            float t = Vec3.Dot(p - a, ab) / Math.Max(1e-12f, Vec3.Dot(ab, ab));
            return a + ab * Math.Clamp(t, 0f, 1f);
        }
    }
}
