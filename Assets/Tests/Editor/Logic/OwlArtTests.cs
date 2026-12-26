using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The two owls as toys: a model for every bone, a few flat surfaces that do not glow, big
    /// yellow eyes with lids that cover them, tufts on the brown one only, a white one that is
    /// marked enough to be seen on the snow; and their pose, sitting and flying.
    /// </summary>
    [TestFixture]
    public class OwlArtTests
    {
        private static readonly OwlKind[] Kinds = { OwlKind.Brown, OwlKind.Snow };

        private static float Reach(ArtModel model, Func<Vec3, float> along, string part = null)
        {
            float most = float.MinValue;
            foreach (ArtPart p in model.Parts)
            {
                if (part != null && p.Name != part) continue;
                foreach (Vec3 v in p.Vertices) most = Math.Max(most, along(v));
            }
            return most;
        }

        // Every corner of the posed owl, in its own space
        private static IEnumerable<Vec3> Posed(OwlKind kind, OwlMotion motion, OwlBone? only = null)
        {
            var pose = new OwlPose();
            pose.Set(motion);
            ArtModel[] body = OwlArt.BuildBody(kind);
            for (int b = 0; b < body.Length; b++)
            {
                if (only != null && (int)only != b) continue;
                float stretch = b == (int)OwlBone.WingLeft || b == (int)OwlBone.WingRight ? pose.WingStretch : 1f;
                Vec3 right = Vec3.Cross(pose.Axis[b], pose.Front[b]);
                foreach (ArtPart part in body[b].Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        yield return pose.Position[b] + right * v.X + pose.Axis[b] * (v.Y * stretch) + pose.Front[b] * v.Z;
                    }
                }
            }
        }

        [Test]
        public void BothAreWithinTheirBudget_WithAModelForEveryBone()
        {
            foreach (OwlKind kind in Kinds)
            {
                ArtModel[] body = OwlArt.BuildBody(kind);
                Assert.AreEqual(OwlRig.BoneCount, body.Length);
                Assert.AreEqual(OwlRig.BoneCount, Enum.GetValues(typeof(OwlBone)).Length);
                Assert.AreEqual(OwlRig.BoneCount, OwlRig.BoneNames().Length);
                int triangles = 0;
                foreach (ArtModel model in body)
                {
                    Assert.Greater(model.TriangleCount, 0, model.Name);
                    triangles += model.TriangleCount;
                }
                Assert.LessOrEqual(triangles, OwlArt.MaxTriangles, kind.ToString());
                Assert.AreEqual(4, CritterSkin.Build(body).Surfaces.Count, "four draws an owl");
                foreach (ArtPart surface in CritterSkin.Build(body).Surfaces) Assert.IsTrue(surface.Emission.IsBlack, "no glow");
            }
        }

        [Test]
        public void TheBrownOwlHasTufts_AndTheSnowOwlARoundHead()
        {
            float brown = Reach(OwlArt.BuildBone(OwlKind.Brown, OwlBone.Head), v => v.Y, OwlArt.FeatherPart);
            float snow = Reach(OwlArt.BuildBone(OwlKind.Snow, OwlBone.Head), v => v.Y, OwlArt.FeatherPart);
            Assert.Greater(brown, snow + 0.03f);
        }

        [Test]
        public void ABlinkBringsTheLidsOverTheEyes_AndTheyAreHiddenOtherwise()
        {
            foreach (OwlKind kind in Kinds)
            {
                float eyes = Reach(OwlArt.BuildBone(kind, OwlBone.Head), v => v.Z, OwlArt.EyePart);
                float lids = Reach(OwlArt.BuildBone(kind, OwlBone.Lids), v => v.Z);
                Assert.Less(lids, eyes, "open: inside the head");
                Assert.Greater(lids + OwlRig.LidsOut, eyes + 0.01f, "shut: over the eye and the black of it");
            }
        }

        [Test]
        public void Sitting_ItsFeetAreOnItsSeat_AndItsWingsAreFolded()
        {
            foreach (OwlKind kind in Kinds)
            {
                float low = float.MaxValue, high = float.MinValue, wide = 0f;
                foreach (Vec3 v in Posed(kind, default))
                {
                    low = Math.Min(low, v.Y);
                    high = Math.Max(high, v.Y);
                    wide = Math.Max(wide, Math.Abs(v.X));
                }
                Assert.That(low, Is.InRange(-0.06f, 0.02f), kind + ": it stands on its seat, neither over it nor in it");
                Assert.That(high, Is.InRange(OwlRig.Height - 0.06f, OwlRig.Height + 0.14f), kind.ToString());
                Assert.Less(wide, 0.24f, kind + ": wings along its sides");
            }
        }

        [Test]
        public void Flying_ItsWingsAreWide_ItsBodyLiesLevel_AndItsFaceLooksAhead()
        {
            var pose = new OwlPose();
            pose.Set(new OwlMotion { Fly = 1f });
            Assert.Greater(pose.Axis[(int)OwlBone.Body].Z, 0.95f, "lying along the way it goes");
            Assert.Greater(pose.Front[(int)OwlBone.Head].Z, 0.95f);
            Assert.Greater(pose.Axis[(int)OwlBone.Head].Y, 0.95f, "its head level");
            Assert.AreEqual(1f, pose.WingStretch, 1e-4f);

            float wide = 0f;
            foreach (Vec3 v in Posed(OwlKind.Brown, new OwlMotion { Fly = 1f })) wide = Math.Max(wide, Math.Abs(v.X));
            Assert.Greater(wide, 0.8f);

            // Up on the upstroke, both alike
            pose.Set(new OwlMotion { Fly = 1f, Wing = 0.7f });
            Assert.Greater(pose.Axis[(int)OwlBone.WingLeft].Y, 0.5f);
            Assert.AreEqual(pose.Axis[(int)OwlBone.WingLeft].Y, pose.Axis[(int)OwlBone.WingRight].Y, 1e-4f);
            Assert.AreEqual(-pose.Axis[(int)OwlBone.WingLeft].X, pose.Axis[(int)OwlBone.WingRight].X, 1e-4f);
        }

        [Test]
        public void ItsHeadTurnsWithoutItsBody()
        {
            var pose = new OwlPose();
            pose.Set(new OwlMotion { LookYaw = 2f });
            Assert.AreEqual(Math.Sin(2.0), pose.Front[(int)OwlBone.Head].X, 1e-3);
            Assert.AreEqual(0f, pose.Front[(int)OwlBone.Body].X, 1e-4f);
        }

        [Test]
        public void EveryBoneStaysSquare_InEveryPose()
        {
            var pose = new OwlPose();
            for (int i = 0; i < 400; i++)
            {
                pose.Set(new OwlMotion
                {
                    Fly = i % 11 / 10f, LookYaw = i % 7 - 3, LookTilt = i % 3 * 0.3f, LookPitch = i % 5 * 0.2f - 0.4f,
                    Wing = i % 13 * 0.1f - 0.6f, Climb = i % 9 * 0.1f - 0.4f, Bank = i % 4 * 0.2f - 0.3f, Crouch = i % 2, Blink = i % 6 / 5f
                });
                for (int b = 0; b < OwlRig.BoneCount; b++)
                {
                    Assert.AreEqual(1f, pose.Axis[b].Length, 1e-3f, i + " " + (OwlBone)b);
                    Assert.AreEqual(1f, pose.Front[b].Length, 1e-3f, i + " " + (OwlBone)b);
                    Assert.AreEqual(0f, Vec3.Dot(pose.Axis[b], pose.Front[b]), 1e-3f, i + " " + (OwlBone)b);
                }
            }
        }

        [Test]
        public void TheMound_IsAsHighAsItsOwlSits_AndRunsIntoTheSnow()
        {
            ArtModel mound = OwlArt.Mound();
            Assert.IsTrue(mound.Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(OwlRules.MoundHeight, max.Y, 1e-3f);
            Assert.Less(min.Y, -0.3f);
            foreach (ArtPart part in mound.Parts) foreach (Vec3 normal in part.Normals) Assert.Greater(normal.Y, 0f, "every face to the sky");
        }

        [Test]
        public void EveryTreeOfTheKit_HasASeatForAnOwl_WithRoomForIt()
        {
            var crowns = new BirdCrowns();
            for (int i = 0; i < crowns.CrownCount && !crowns.WarmOne(true); i++) { }
            foreach (ArtKind kind in new[] { ArtKind.Pine, ArtKind.Birch, ArtKind.DeadTree })
            {
                for (int variant = 0; variant < ArtLibrary.VariantCount(kind); variant++)
                {
                    Assert.IsTrue(crowns.PerchOwl(kind, variant, 5, 0f, 1f, out BirdPerchSpot seat), kind + " " + variant);
                    Assert.IsTrue(crowns.PerchOwl(kind, variant, 5, 0f, 1f, out BirdPerchSpot again));
                    Assert.AreEqual(seat.Y, again.Y, "the same seat every time");
                    float height = BirdPerch.TreeHeight(kind, variant);
                    Assert.That(seat.Y, Is.InRange(0.45f * height, height + 0.4f), kind + " " + variant + ": high up");
                }
            }
            Assert.IsFalse(crowns.PerchOwl(ArtKind.Rock, 0, 1, 0f, 1f, out _));
        }
    }
}
