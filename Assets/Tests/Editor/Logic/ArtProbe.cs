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

        // Faces look the same way whose normals' product is over SameWay (1.8 degrees), and lie over one another by more than LeastOverlap (m2)
        private const float SameWay = 0.9995f, LeastOverlap = 2e-5f;

        /// <summary>
        /// The smallest gap (m) between faces of two parts that look the same way, lie over one another and are nearer than within;
        /// float.MaxValue if there are none. what says which parts and where. facing: only faces that look at least half that way (none: all).
        /// </summary>
        public static float LeastGap(ArtModel model, float within, out string what, Vec3 facing = default)
        {
            var faces = new List<(Vec3 A, Vec3 B, Vec3 C, Vec3 Normal, int Part)>();
            for (int p = 0; p < model.Parts.Count; p++)
            {
                List<Vec3> v = model.Parts[p].Vertices;
                for (int i = 0; i + 2 < v.Count; i += 3)
                {
                    Vec3 n = Vec3.Cross(v[i + 1] - v[i], v[i + 2] - v[i]);
                    if (n.Length < 1e-9f) continue;
                    n = n.Normalized();
                    if (facing.Length > 0f && Vec3.Dot(n, facing) < 0.5f) continue;
                    faces.Add((v[i], v[i + 1], v[i + 2], n, p));
                }
            }

            float least = float.MaxValue;
            what = model.Name + ": no two faces within " + within + " m";
            for (int i = 0; i < faces.Count; i++)
            {
                for (int k = i + 1; k < faces.Count; k++)
                {
                    var a = faces[i];
                    var b = faces[k];
                    if (a.Part == b.Part || Vec3.Dot(a.Normal, b.Normal) < SameWay) continue;
                    Vec3 middle = (b.A + b.B + b.C) * (1f / 3f);
                    float off = Vec3.Dot(a.Normal, middle - a.A), gap = Math.Abs(off);
                    if (gap >= within || gap >= least || Overlap(a.A, a.B, a.C, a.Normal, b.A, b.B, b.C) < LeastOverlap) continue;
                    least = gap;
                    string upper = model.Parts[off > 0f ? b.Part : a.Part].Name, lower = model.Parts[off > 0f ? a.Part : b.Part].Name;
                    what = FormattableString.Invariant($"{model.Name}: {upper} {gap * 1000f:F1} mm over {lower} at ({middle.X:F2}, {middle.Y:F2}, {middle.Z:F3})");
                }
            }
            return least;
        }

        // How much (m2) of the triangle b lies over the triangle a, seen along a's normal n
        private static float Overlap(Vec3 a0, Vec3 a1, Vec3 a2, Vec3 n, Vec3 b0, Vec3 b1, Vec3 b2)
        {
            Vec3 u = Vec3.Cross(Math.Abs(n.Y) < 0.9f ? new Vec3(0f, 1f, 0f) : new Vec3(1f, 0f, 0f), n).Normalized(), w = Vec3.Cross(n, u);
            (double X, double Y) Flat(Vec3 p) => (Vec3.Dot(p - a0, u), Vec3.Dot(p - a0, w));
            double Side((double X, double Y) p, (double X, double Y) q, (double X, double Y) r) => (q.X - p.X) * (r.Y - p.Y) - (q.Y - p.Y) * (r.X - p.X);

            var left = new List<(double X, double Y)> { Flat(a0), Flat(a1), Flat(a2) };
            var by = new[] { Flat(b0), Flat(b1), Flat(b2) };
            if (Side(by[0], by[1], by[2]) < 0) (by[1], by[2]) = (by[2], by[1]);

            // Cut off what is outside each edge of b in turn
            for (int e = 0; e < 3 && left.Count > 0; e++)
            {
                var kept = new List<(double X, double Y)>();
                for (int i = 0; i < left.Count; i++)
                {
                    (double X, double Y) from = left[i], to = left[(i + 1) % left.Count];
                    double s0 = Side(by[e], by[(e + 1) % 3], from), s1 = Side(by[e], by[(e + 1) % 3], to);
                    if (s0 >= 0) kept.Add(from);
                    if (s0 >= 0 == s1 >= 0) continue;
                    double t = s0 / (s0 - s1);
                    kept.Add((from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t));
                }
                left = kept;
            }

            double twice = 0;
            for (int i = 0; i < left.Count; i++)
            {
                (double X, double Y) p = left[i], q = left[(i + 1) % left.Count];
                twice += p.X * q.Y - p.Y * q.X;
            }
            return (float)Math.Abs(twice * 0.5);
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
