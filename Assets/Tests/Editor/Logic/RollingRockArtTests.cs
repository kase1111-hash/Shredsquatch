using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The rocks that roll (RollingRockArt): few flat faces that meet at real edges, facing outward, no further
    /// out than Reach; eight shapes that differ and are far from round; and Support, which has to be the drawn mesh's.
    /// </summary>
    [TestFixture]
    public class RollingRockArtTests
    {
        private static IEnumerable<(int variant, bool small, ArtModel model)> All()
        {
            for (int v = 0; v < RollingRockArt.Variants; v++)
            {
                yield return (v, false, RollingRockArt.Build(v, false, RockTone.Pale));
                yield return (v, true, RollingRockArt.Build(v, true, RockTone.Pale));
            }
        }

        [Test]
        public void ARock_IsCheap_AndItsPartsAreKnown()
        {
            foreach ((int v, bool small, ArtModel model) in All())
            {
                string at = $"rock {v} small {small}";
                Assert.That(model.TriangleCount, Is.InRange(24, small ? RollingRockArt.SmallMaxTriangles : RollingRockArt.MaxTriangles), at);
                Assert.AreEqual(small ? 1 : 2, model.Parts.Count, at);
                foreach (ArtPart part in model.Parts)
                {
                    Assert.IsTrue(part.Name == RollingRockArt.StonePart || part.Name == RollingRockArt.DustPart, at);
                    Assert.Greater(part.TriangleCount, 0, at);
                    Assert.IsFalse(part.Emission.IsBlack, at + " shows in the dark");
                    Assert.AreEqual(0f, part.CreaseDegrees, at + " is not smoothed");
                }
                if (!small)
                {
                    int dusted = model.Parts[0].Name == RollingRockArt.DustPart ? model.Parts[0].TriangleCount : model.Parts[1].TriangleCount;
                    Assert.Less(dusted, model.TriangleCount / 3, at + " is stone first");
                }
            }
        }

        [Test]
        public void ARock_IsAsBigAsItsRadius_AndWideAcrossItsWay()
        {
            foreach ((int v, bool small, ArtModel model) in All())
            {
                string at = $"rock {v} small {small}";
                float furthest = 0f;
                foreach (ArtPart part in model.Parts)
                {
                    foreach (Vec3 p in part.Vertices) furthest = Math.Max(furthest, p.Length);
                }
                Assert.AreEqual(RollingRockArt.Reach, furthest, 1e-3f, at);

                // What the rider has to miss is about what they see
                Assert.IsTrue(model.Bounds(out Vec3 min, out Vec3 max));
                Assert.That(max.X, Is.InRange(small ? 0.6f : 0.75f, 1.12f), at);
                Assert.AreEqual(-min.X, max.X, 1e-3f, at + " is centred");
            }
        }

        [Test]
        public void TheFaces_LookOutward_AndMeetAtRealEdges()
        {
            foreach ((int v, bool small, ArtModel model) in All())
            {
                string at = $"rock {v} small {small}";

                // The flat faces, by plane
                var planes = new List<(Vec3 normal, float depth)>();
                var corners = new List<Vec3>();
                var plane = new List<int>();
                foreach (ArtPart part in model.Parts)
                {
                    for (int t = 0; t < part.Vertices.Count; t += 3)
                    {
                        Vec3 a = part.Vertices[t], n = part.Normals[t];
                        Vec3 wound = Vec3.Cross(part.Vertices[t + 1] - a, part.Vertices[t + 2] - a).Normalized();
                        Assert.Greater(Vec3.Dot(wound, n), 0.999f, at);
                        int known = planes.FindIndex(p => Vec3.Dot(p.normal, n) > 0.9995f && Math.Abs(p.depth - Vec3.Dot(n, a)) < 2e-3f);
                        if (known < 0)
                        {
                            known = planes.Count;
                            planes.Add((n, Vec3.Dot(n, a)));
                        }
                        for (int k = 0; k < 3; k++)
                        {
                            corners.Add(part.Vertices[t + k]);
                            plane.Add(known);
                        }
                    }
                }
                Assert.That(planes.Count, Is.InRange(12, 40), at + " is cut flat");

                // Faces that share an edge: their planes meet at an angle that shows, whichever way the edge goes
                int edges = 0, sharp = 0;
                for (int i = 0; i < corners.Count; i += 3)
                {
                    for (int j = 0; j < i; j += 3)
                    {
                        if (plane[i] == plane[j]) continue;
                        int shared = 0;
                        for (int k = 0; k < 9; k++)
                        {
                            if ((corners[i + k / 3] - corners[j + k % 3]).Length < 2e-3f) shared++;
                        }
                        if (shared < 2) continue;
                        double angle = Math.Acos(Math.Min(1.0, Vec3.Dot(planes[plane[i]].normal, planes[plane[j]].normal))) * 180 / Math.PI;
                        Assert.Greater(angle, 12.0, at + ": a soft edge");
                        edges++;
                        if (angle > 35.0) sharp++;
                    }
                }
                Assert.Greater(edges, 20, at);
                Assert.Greater(sharp, 0.6 * edges, at + ": most edges are hard");
            }
        }

        [Test]
        public void ARock_LurchesAsItTurns_AndNoTwoAreAlike()
        {
            var profiles = new List<float[]>();
            for (int v = 0; v < RollingRockArt.Variants; v++)
            {
                foreach (bool small in new[] { false, true })
                {
                    var profile = new float[72];
                    float least = float.MaxValue, most = 0f;
                    for (int k = 0; k < profile.Length; k++)
                    {
                        float turn = k * MathF.PI / 36f;
                        profile[k] = RollingRockArt.Support(v, small, new Vec3(0f, -MathF.Cos(turn), MathF.Sin(turn)));
                        least = Math.Min(least, profile[k]);
                        most = Math.Max(most, profile[k]);
                    }
                    Assert.Greater(most, 1.2f * least, $"rock {v} small {small} rolls like a ball");
                    Assert.Greater(least, 0.35f, $"rock {v} small {small} is a flake");
                    if (!small) profiles.Add(profile);
                }
            }

            for (int i = 0; i < profiles.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    float differ = 0f;
                    for (int k = 0; k < profiles[i].Length; k++) differ = Math.Max(differ, Math.Abs(profiles[i][k] - profiles[j][k]));
                    Assert.Greater(differ, 0.1f, $"rocks {i} and {j}");
                }
            }
        }

        [Test]
        public void Support_IsTheDrawnRocks()
        {
            var random = new ArtRandom(5);
            foreach ((int v, bool small, ArtModel model) in All())
            {
                for (int n = 0; n < 60; n++)
                {
                    Vec3 d = new Vec3(random.Range(-1f, 1f), random.Range(-1f, 1f), random.Range(-1f, 1f)).Normalized();
                    float reach = 0f;
                    foreach (ArtPart part in model.Parts)
                    {
                        foreach (Vec3 p in part.Vertices) reach = Math.Max(reach, Vec3.Dot(p, d));
                    }
                    Assert.AreEqual(reach, RollingRockArt.Support(v, small, d), 2e-3f, $"rock {v} small {small}");
                }
            }
        }

        [Test]
        public void TheTonesDiffer_AndAnyNumberIsARock()
        {
            Assert.Greater(RollingRockArt.Build(0, true, RockTone.Pale).Parts[0].Color.G, RollingRockArt.Build(0, true, RockTone.Dark).Parts[0].Color.G + 0.1f);
            Assert.AreEqual(RollingRockArt.Build(3, false, RockTone.Pale).TriangleCount, RollingRockArt.Build(3 - RollingRockArt.Variants, false, RockTone.Pale).TriangleCount);

            ArtModel splinter = RollingRockArt.Chip(RockTone.Ice);
            Assert.AreEqual(IcicleArt.PalePart, splinter.Parts[0].Name, "an icicle's splinters are ice");
            Assert.AreEqual(ArtTexture.None, splinter.Parts[0].Texture);
            ArtModel chip = RollingRockArt.Chip(RockTone.Pale);
            Assert.AreEqual(1, chip.Parts.Count);
            Assert.AreEqual(4, chip.TriangleCount);
            for (int t = 0; t < 4; t++)
            {
                Assert.Greater(Vec3.Dot(chip.Parts[0].Normals[t * 3], chip.Parts[0].Vertices[t * 3] + chip.Parts[0].Vertices[t * 3 + 1] + chip.Parts[0].Vertices[t * 3 + 2]), 0f, "a chip's faces look out");
            }
        }
    }
}
