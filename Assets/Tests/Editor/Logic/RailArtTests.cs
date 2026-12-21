using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The scattered rails' models follow the slope: the ridden line at its Top height all along,
    /// nothing drawn above it, upright posts sunk into the snow, and the ride-on ramp starting on
    /// the snow at its uphill end.
    /// </summary>
    [TestFixture]
    public class RailArtTests
    {
        private static readonly RailKind[] Kinds = { RailKind.Fence, RailKind.Metal, RailKind.Pipe };
        private static readonly float[] Pitches = { 0f, 13f, 28f };

        private static readonly HashSet<string> LineParts = new HashSet<string> { "rail", "pipe", "bar", "marker" };
        private static readonly HashSet<string> SupportParts = new HashSet<string> { "post", "leg" };

        private static float Tan(float deg) => (float)Math.Tan(deg * Math.PI / 180.0);

        [Test]
        public void Spec_IsLongerAndTallerThanBefore()
        {
            RailSpec fence = RailArt.Spec(RailKind.Fence);
            Assert.AreEqual(12f, fence.Length);
            Assert.AreEqual(1.05f, fence.Top);
            Assert.AreEqual(2.5f, fence.EntryRamp);
            Assert.AreEqual(RailType.FenceRail, fence.Type);

            RailSpec metal = RailArt.Spec(RailKind.Metal);
            Assert.AreEqual(16f, metal.Length);
            Assert.AreEqual(0.6f, metal.Top);
            Assert.AreEqual(2.0f, metal.EntryRamp);
            Assert.AreEqual(RailType.MetalBarrier, metal.Type);

            RailSpec pipe = RailArt.Spec(RailKind.Pipe);
            Assert.AreEqual(20f, pipe.Length);
            Assert.AreEqual(0.9f, pipe.Top);
            Assert.AreEqual(2.5f, pipe.EntryRamp);
            Assert.AreEqual(RailType.PipeRail, pipe.Type);
        }

        [Test]
        public void TheLine_RunsAtTopAlongTheSlope_AndNothingStandsAboveIt()
        {
            foreach (RailKind kind in Kinds)
            {
                RailSpec spec = RailArt.Spec(kind);
                foreach (float pitch in Pitches)
                {
                    string at = kind + " at " + pitch;
                    float t = Tan(pitch);
                    ArtModel model = RailArt.Build(kind, pitch);
                    Assert.AreEqual(4, model.Parts.Count, at + ": parts");
                    Assert.Less(model.TriangleCount, 400, at);

                    float startTop = float.MinValue, endTop = float.MinValue;
                    foreach (ArtPart part in model.Parts)
                    {
                        foreach (Vec3 v in part.Vertices)
                        {
                            float overLine = v.Y - (spec.Top - v.Z * t);
                            Assert.LessOrEqual(overLine, 0.01f, at + "/" + part.Name + " stands above the line");
                            if (!LineParts.Contains(part.Name)) continue;
                            if (v.Z >= -0.1f && v.Z <= 0.5f) startTop = Math.Max(startTop, overLine);
                            if (v.Z >= spec.Length - 0.5f && v.Z <= spec.Length + 0.1f) endTop = Math.Max(endTop, overLine);
                        }
                    }
                    Assert.AreEqual(0f, startTop, 0.02f, at + ": the line's uphill end");
                    Assert.AreEqual(0f, endTop, 0.02f, at + ": the line's downhill end");
                }
            }
        }

        [Test]
        public void Supports_StandUpright_AndAreSunkIntoTheSnow()
        {
            foreach (RailKind kind in Kinds)
            {
                RailSpec spec = RailArt.Spec(kind);
                int supports = (int)Math.Round(spec.Length / spec.PostSpacing) + 1;
                foreach (float pitch in Pitches)
                {
                    float t = Tan(pitch);
                    ArtModel model = RailArt.Build(kind, pitch);
                    for (int i = 0; i < supports; i++)
                    {
                        string at = kind + " at " + pitch + ", support " + i;
                        float z = i * spec.PostSpacing;
                        var vs = new List<Vec3>();
                        foreach (ArtPart part in model.Parts)
                        {
                            if (!SupportParts.Contains(part.Name)) continue;
                            foreach (Vec3 v in part.Vertices)
                            {
                                if (Math.Abs(v.Z - z) < 0.5f) vs.Add(v);
                            }
                        }
                        Assert.Greater(vs.Count, 0, at);

                        float low = float.MaxValue, high = float.MinValue;
                        foreach (Vec3 v in vs) { low = Math.Min(low, v.Y); high = Math.Max(high, v.Y); }
                        Assert.LessOrEqual(low + z * t, -0.85f, at + ": sunk into the snow");

                        // The same footprint along the line at its top and its foot: no lean
                        float mid = (low + high) * 0.5f;
                        float topMinZ = float.MaxValue, topMaxZ = float.MinValue, footMinZ = float.MaxValue, footMaxZ = float.MinValue;
                        foreach (Vec3 v in vs)
                        {
                            if (v.Y > mid) { topMinZ = Math.Min(topMinZ, v.Z); topMaxZ = Math.Max(topMaxZ, v.Z); }
                            else { footMinZ = Math.Min(footMinZ, v.Z); footMaxZ = Math.Max(footMaxZ, v.Z); }
                        }
                        Assert.AreEqual(footMinZ, topMinZ, 1e-3f, at + ": leans along the line");
                        Assert.AreEqual(footMaxZ, topMaxZ, 1e-3f, at + ": leans along the line");
                    }
                }
            }
        }

        [Test]
        public void TheRamp_StartsOnTheSnow()
        {
            foreach (RailKind kind in Kinds)
            {
                RailSpec spec = RailArt.Spec(kind);
                foreach (float pitch in Pitches)
                {
                    float t = Tan(pitch);
                    float top = float.MinValue;
                    foreach (ArtPart part in RailArt.Build(kind, pitch).Parts)
                    {
                        if (part.Name != "ramp") continue;
                        foreach (Vec3 v in part.Vertices)
                        {
                            if (v.Z < -spec.EntryRamp + 0.05f) top = Math.Max(top, v.Y);
                        }
                    }
                    Assert.AreEqual(spec.EntryRamp * t, top, 0.06f, kind + " at " + pitch);
                }
            }
        }

        [Test]
        public void Build_IsTheSameEveryTime()
        {
            foreach (RailKind kind in Kinds)
            {
                ArtModel a = RailArt.Build(kind, 13.5f);
                ArtModel b = RailArt.Build(kind, 13.5f);
                Assert.AreEqual(a.Parts.Count, b.Parts.Count);
                for (int p = 0; p < a.Parts.Count; p++)
                {
                    Assert.AreEqual(a.Parts[p].Name, b.Parts[p].Name);
                    Assert.AreEqual(a.Parts[p].Vertices.Count, b.Parts[p].Vertices.Count);
                    for (int i = 0; i < a.Parts[p].Vertices.Count; i++)
                    {
                        Assert.AreEqual(a.Parts[p].Vertices[i].X, b.Parts[p].Vertices[i].X);
                        Assert.AreEqual(a.Parts[p].Vertices[i].Y, b.Parts[p].Vertices[i].Y);
                        Assert.AreEqual(a.Parts[p].Vertices[i].Z, b.Parts[p].Vertices[i].Z);
                    }
                }
            }
        }

        [Test]
        public void Key_ChangesEveryHalfDegree_AndKindOfReadsThePrefabName()
        {
            Assert.AreNotEqual(RailArt.Key(RailKind.Fence, 13f), RailArt.Key(RailKind.Fence, 13.5f));
            Assert.AreEqual(RailArt.Key(RailKind.Fence, 13f), RailArt.Key(RailKind.Fence, 13.1f));
            Assert.AreNotEqual(RailArt.Key(RailKind.Fence, 13f), RailArt.Key(RailKind.Pipe, 13f));

            Assert.AreEqual(RailKind.Pipe, RailArt.KindOf("Rail_Pipe"));
            Assert.AreEqual(RailKind.Pipe, RailArt.KindOf("PipeRail_Procedural"));
            Assert.AreEqual(RailKind.Metal, RailArt.KindOf("Rail_Metal"));
            Assert.AreEqual(RailKind.Fence, RailArt.KindOf("Rail_Fence"));
            Assert.AreEqual(RailKind.Fence, RailArt.KindOf(null));
        }
    }
}
