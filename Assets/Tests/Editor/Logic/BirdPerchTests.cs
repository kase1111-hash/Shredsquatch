using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the birds sit: out on the crown of the very tree the Art kit builds (on a pine's
    /// snowy tiers, a birch's branches, a snag's limbs), never floating off it nor buried in it,
    /// spaced apart, more of them on the side the rider comes from, the same every time.
    /// </summary>
    [TestFixture]
    public class BirdPerchTests
    {
        private static readonly ArtKind[] Trees = { ArtKind.Pine, ArtKind.Birch, ArtKind.DeadTree };

        [Test]
        public void APinesHeight_IsTheArtKitsOwn()
        {
            for (int variant = 0; variant < ArtLibrary.VariantCount(ArtKind.Pine); variant++)
            {
                ArtModel pine = ArtLibrary.Build(ArtKind.Pine, variant);
                Assert.IsTrue(pine.Bounds(out _, out Vec3 max));
                Assert.AreEqual(max.Y, BirdPerch.PineHeight(variant), 0.05f, "pine " + variant);
                Assert.AreEqual(BirdPerch.PineHeight(variant), BirdPerch.TreeHeight(ArtKind.Pine, variant));
            }
        }

        [Test]
        public void APinesTiers_AreWhereTheArtKitPutsThem()
        {
            // Every corner of every tier's rim, worked out here from the tiers' numbers, is a
            // corner of that tier's skirt of boughs in the model (the blue spruce and the ponderosa,
            // the two variants after them, are not built of such tiers)
            for (int variant = 0; variant < ArtLibrary.TieredPines; variant++)
            {
                ArtModel pine = ArtLibrary.Build(ArtKind.Pine, variant);
                List<Vec3> needles = Part(pine, "needles").Vertices;
                int sides = BirdPerch.PineSides(variant);
                float lean = BirdPerch.PineLean(variant);

                for (int tier = 0; tier < BirdPerch.PineTiers(variant); tier++)
                {
                    BirdPerch.PineTier(variant, tier, out float baseY, out float radius, out _, out float turn, out float tilt);
                    for (int k = 0; k < sides; k++)
                    {
                        float angle = 2f * MathF.PI * k / sides;
                        Vec3 corner = Place(new Vec3(MathF.Sin(angle) * radius, 0f, MathF.Cos(angle) * radius), baseY, turn,
                            tilt, lean);
                        Assert.Less(Nearest(needles, corner), 2e-3f, "pine " + variant + " tier " + tier + " corner " + k);
                    }
                }
            }
        }

        [Test]
        public void EveryTreeKind_OffersPlentyOfPerches_InTheMiddleOfItsCrown()
        {
            var spots = new BirdPerchSpot[BirdPerch.MaxCandidates];
            foreach (ArtKind kind in Trees)
            {
                for (int variant = 0; variant < ArtLibrary.VariantCount(kind); variant++)
                {
                    int count = BirdPerch.Candidates(kind, variant, 0f, spots);
                    Assert.GreaterOrEqual(count, 2 * BirdRules.MaxFlock, kind + " " + variant);

                    Assert.IsTrue(ArtLibrary.Build(kind, variant).Bounds(out _, out Vec3 max));
                    for (int i = 0; i < count; i++)
                    {
                        Assert.That(spots[i].Y, Is.InRange(max.Y * 0.3f, max.Y + BirdRig.PerchHeight),
                            kind + " " + variant + " spot " + i);
                    }
                }
            }
        }

        [Test]
        public void EveryPerch_SitsOnTheTree_NeitherFloatingNorBuried()
        {
            var spots = new BirdPerchSpot[BirdPerch.MaxCandidates];
            foreach (ArtKind kind in Trees)
            {
                for (int variant = 0; variant < ArtLibrary.VariantCount(kind); variant++)
                {
                    ArtModel model = ArtLibrary.Build(kind, variant);
                    int count = BirdPerch.Candidates(kind, variant, 0f, spots);
                    for (int i = 0; i < count; i++)
                    {
                        var at = new Vec3(spots[i].X, spots[i].Y, spots[i].Z);
                        float gap = Distance(model, at);
                        string what = kind + " " + variant + " spot " + i;
                        Assert.Less(gap, 0.2f, what + " floats");
                        Assert.Greater(gap, 0.02f, what + " is buried");
                    }
                }
            }
        }

        [Test]
        public void OnALimb_ABirdSitsAcrossIt()
        {
            // As a bird grips a branch: sat on a face that runs along a birch's branch or a snag's
            // limb, it looks square to the limb (before its flock's own give or take)
            var spots = new BirdPerchSpot[BirdPerch.MaxCandidates];
            foreach (ArtKind kind in new[] { ArtKind.Birch, ArtKind.DeadTree })
            {
                for (int variant = 0; variant < ArtLibrary.VariantCount(kind); variant++)
                {
                    ArtModel model = ArtLibrary.Build(kind, variant);
                    int count = BirdPerch.Candidates(kind, variant, 0f, spots);
                    int onLimbs = 0;
                    for (int i = 0; i < count; i++)
                    {
                        var seat = new Vec3(spots[i].X, spots[i].Y - BirdRig.PerchHeight, spots[i].Z);
                        Assert.IsTrue(FaceUnder(model, seat, out Vec3 along), kind + " " + variant + " spot " + i + " sits on nothing");
                        float flat = MathF.Sqrt(along.X * along.X + along.Z * along.Z);
                        if (along.Length < 0.2f || flat < 1e-3f) continue;

                        float across = (MathF.Sin(spots[i].Yaw) * along.X + MathF.Cos(spots[i].Yaw) * along.Z) / flat;
                        Assert.Less(MathF.Abs(across), 0.05f, kind + " " + variant + " spot " + i);
                        onLimbs++;
                    }
                    Assert.GreaterOrEqual(onLimbs, count / 4, kind + " " + variant + ": seats along its limbs");
                }
            }
        }

        [Test]
        public void ATreesHeight_MatchesItsModel()
        {
            foreach (ArtKind kind in Trees)
            {
                for (int variant = 0; variant < ArtLibrary.VariantCount(kind); variant++)
                {
                    Assert.IsTrue(ArtLibrary.Build(kind, variant).Bounds(out _, out Vec3 max));
                    Assert.AreEqual(max.Y, BirdPerch.TreeHeight(kind, variant), 0.6f, kind + " " + variant);
                }
            }
            Assert.AreEqual(0f, BirdPerch.TreeHeight(ArtKind.Rock, 0));
        }

        [Test]
        public void AFlock_SitsApart_TheSameEveryTime()
        {
            var crowns = new BirdCrowns();
            var a = new BirdPerchSpot[BirdRig.MaxBirds];
            var b = new BirdPerchSpot[BirdRig.MaxBirds];
            foreach (ArtKind kind in Trees)
            {
                for (int variant = 0; variant < ArtLibrary.VariantCount(kind); variant++)
                {
                    for (int seed = 0; seed < 20; seed++)
                    {
                        int count = crowns.Perch(kind, variant, BirdRules.MaxFlock, seed * 7919, 0f, -1f, a);
                        Assert.AreEqual(BirdRules.MaxFlock, count, kind + " " + variant);
                        Assert.AreEqual(count, crowns.Perch(kind, variant, BirdRules.MaxFlock, seed * 7919, 0f, -1f, b));

                        for (int i = 0; i < count; i++)
                        {
                            Assert.AreEqual(a[i].X, b[i].X);
                            Assert.AreEqual(a[i].Y, b[i].Y);
                            Assert.AreEqual(a[i].Z, b[i].Z);
                            Assert.AreEqual(a[i].Yaw, b[i].Yaw);

                            for (int j = 0; j < i; j++)
                            {
                                float dx = a[i].X - a[j].X;
                                float dy = a[i].Y - a[j].Y;
                                float dz = a[i].Z - a[j].Z;
                                Assert.GreaterOrEqual(MathF.Sqrt(dx * dx + dy * dy + dz * dz), BirdPerch.MinSpacing - 1e-4f,
                                    kind + " " + variant + " birds " + i + " and " + j);
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void MoreBirds_SitOnTheSideTheRiderComesFrom()
        {
            var crowns = new BirdCrowns();
            var spots = new BirdPerchSpot[BirdRig.MaxBirds];
            foreach (ArtKind kind in Trees)
            {
                float toward = 0f;
                int birds = 0;
                for (int seed = 0; seed < 50; seed++)
                {
                    int count = crowns.Perch(kind, seed % ArtLibrary.VariantCount(kind), BirdRules.MinFlock, seed, 1f, 0f, spots);
                    for (int i = 0; i < count; i++)
                    {
                        float reach = MathF.Sqrt(spots[i].X * spots[i].X + spots[i].Z * spots[i].Z);
                        if (reach < 1e-3f) continue;
                        toward += spots[i].X / reach;
                        birds++;
                    }
                }
                Assert.Greater(toward / birds, 0.2f, kind.ToString());
            }
        }

        [Test]
        public void ABird_FacesOutFromTheTree_GiveOrTake()
        {
            var crowns = new BirdCrowns();
            var spots = new BirdPerchSpot[BirdRig.MaxBirds];
            int count = crowns.Perch(ArtKind.Pine, 2, BirdRules.MaxFlock, 5, 0f, 1f, spots);
            for (int i = 0; i < count; i++)
            {
                float outward = MathF.Atan2(spots[i].X, spots[i].Z);
                float turn = MathF.Abs(Wrap(spots[i].Yaw - outward));
                Assert.Less(turn, 0.75f, "bird " + i);
            }
        }

        [Test]
        public void AnyOtherTree_IsSatOnAsACone()
        {
            var crowns = new BirdCrowns();
            var spots = new BirdPerchSpot[BirdRig.MaxBirds];
            int count = crowns.PerchCone(6f, 6, 3, 0f, -1f, spots);
            Assert.AreEqual(6, count);
            for (int i = 0; i < count; i++)
            {
                Assert.That(spots[i].Y, Is.InRange(0.3f * 6f, 6f));
                float reach = MathF.Sqrt(spots[i].X * spots[i].X + spots[i].Z * spots[i].Z);
                Assert.That(reach, Is.InRange(0.1f, 2f));
            }
        }

        [Test]
        public void TheCrowns_AreWorkedOutAheadOfTime_OneAtATime()
        {
            var crowns = new BirdCrowns();
            int expected = 0;
            foreach (ArtKind kind in Trees) expected += ArtLibrary.VariantCount(kind);
            Assert.AreEqual(expected, crowns.CrownCount);

            int calls = 0;
            while (!crowns.WarmOne())
            {
                calls++;
                Assert.Less(calls, expected, "one crown a call");
            }
            Assert.AreEqual(expected - 1, calls);
            Assert.IsTrue(crowns.WarmOne(), "nothing left to do");

            Assert.IsTrue(BirdCrowns.IsTree(ArtKind.Pine));
            Assert.IsTrue(BirdCrowns.IsTree(ArtKind.Birch));
            Assert.IsTrue(BirdCrowns.IsTree(ArtKind.DeadTree));
            Assert.IsFalse(BirdCrowns.IsTree(ArtKind.FallenLog));
            Assert.IsFalse(BirdCrowns.IsTree(ArtKind.Rock));
        }

        #region Geometry

        private static ArtPart Part(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) return part;
            }
            Assert.Fail(model.Name + " has no " + name);
            return null;
        }

        // A tier's own point as ArtLibrary places it: tilted about Z, turned about Y, raised,
        // and the tree leant about its foot
        private static Vec3 Place(Vec3 p, float baseY, float turn, float tilt, float lean)
        {
            p = AboutZ(p, tilt);
            float a = turn * MathF.PI / 180f;
            p = new Vec3(MathF.Cos(a) * p.X + MathF.Sin(a) * p.Z, p.Y, MathF.Cos(a) * p.Z - MathF.Sin(a) * p.X);
            p.Y += baseY;
            return AboutZ(p, lean);
        }

        private static Vec3 AboutZ(Vec3 p, float degrees)
        {
            float a = degrees * MathF.PI / 180f;
            return new Vec3(MathF.Cos(a) * p.X - MathF.Sin(a) * p.Y, MathF.Sin(a) * p.X + MathF.Cos(a) * p.Y, p.Z);
        }

        private static float Nearest(List<Vec3> points, Vec3 at)
        {
            float best = float.MaxValue;
            foreach (Vec3 p in points) best = MathF.Min(best, (p - at).Length);
            return best;
        }

        // The upward face of model that point at lies on, and that face's longest edge
        private static bool FaceUnder(ArtModel model, Vec3 at, out Vec3 longest)
        {
            foreach (ArtPart part in model.Parts)
            {
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                    if (part.Normals[i].Y < 0.5f || (ClosestOnTriangle(at, a, b, c) - at).Length > 1e-3f) continue;

                    longest = b - a;
                    if ((c - b).Length > longest.Length) longest = c - b;
                    if ((a - c).Length > longest.Length) longest = a - c;
                    return true;
                }
            }
            longest = Vec3.Zero;
            return false;
        }

        private static float Distance(ArtModel model, Vec3 at)
        {
            float best = float.MaxValue;
            foreach (ArtPart part in model.Parts)
            {
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    Vec3 closest = ClosestOnTriangle(at, part.Vertices[i], part.Vertices[i + 1], part.Vertices[i + 2]);
                    best = MathF.Min(best, (closest - at).Length);
                }
            }
            return best;
        }

        // The point of triangle abc closest to p (Ericson, Real-Time Collision Detection 5.1.5)
        private static Vec3 ClosestOnTriangle(Vec3 p, Vec3 a, Vec3 b, Vec3 c)
        {
            Vec3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vec3.Dot(ab, ap), d2 = Vec3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;

            Vec3 bp = p - b;
            float d3 = Vec3.Dot(ab, bp), d4 = Vec3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;

            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));

            Vec3 cp = p - c;
            float d5 = Vec3.Dot(ab, cp), d6 = Vec3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;

            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));

            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6));

            float denominator = 1f / (va + vb + vc);
            return a + ab * (vb * denominator) + ac * (vc * denominator);
        }

        private static float Wrap(float radians)
        {
            while (radians > MathF.PI) radians -= 2f * MathF.PI;
            while (radians < -MathF.PI) radians += 2f * MathF.PI;
            return radians;
        }

        #endregion
    }
}
