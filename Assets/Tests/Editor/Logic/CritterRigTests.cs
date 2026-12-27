using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The shared four-legged rig: a bone for every name, legs that reach the snow from their
    /// sockets, gait numbers in order, sizes that match what the game prints and hits, and
    /// every body skinned into one mesh with each vertex bound to the bone it was built on,
    /// inside each kind's triangle budget.
    /// </summary>
    [TestFixture]
    public class CritterRigTests
    {
        private static readonly CritterKind[] Kinds = { CritterKind.ElkBull, CritterKind.ElkCow, CritterKind.Bear, CritterKind.Fox, CritterKind.Reindeer, CritterKind.Moose, CritterKind.Dog };

        [Test]
        public void TheRig_HasABoneForEveryName_AndEveryLegItsOwnBones()
        {
            Assert.AreEqual(Enum.GetValues(typeof(CritterBone)).Length, CritterRig.BoneCount);

            var used = new HashSet<CritterBone>();
            for (int leg = 0; leg < CritterRig.LegCount; leg++)
            {
                Assert.IsTrue(used.Add(CritterRig.Upper(leg)), "upper " + leg);
                Assert.IsTrue(used.Add(CritterRig.Lower(leg)), "lower " + leg);
                Assert.IsTrue(used.Add(CritterRig.Paw(leg)), "paw " + leg);
                Assert.AreEqual(leg < 2, CritterRig.IsFront(leg), "leg " + leg);
                Assert.AreEqual(leg % 2 == 0 ? -1f : 1f, CritterRig.Side(leg), "leg " + leg);

                // Legs are numbered front left, front right, hind left, hind right
                string end = leg < 2 ? "Front" : "Hind";
                string side = leg % 2 == 0 ? "L" : "R";
                Assert.AreEqual(end + "Upper" + side, CritterRig.Upper(leg).ToString());
                Assert.AreEqual(end + "Lower" + side, CritterRig.Lower(leg).ToString());
                Assert.AreEqual(end + "Paw" + side, CritterRig.Paw(leg).ToString());
            }
            for (int i = 0; i < CritterRig.TailBones; i++)
            {
                Assert.IsTrue(used.Add(CritterRig.Tail(i)), "tail " + i);
            }
            Assert.AreEqual(CritterBone.TailBase, CritterRig.Tail(0));
            Assert.AreEqual(CritterBone.TailTip, CritterRig.Tail(2));
        }

        [Test]
        public void EveryShape_StandsOnItsLegs_NearlyStraight()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                Assert.AreEqual(kind, s.Kind);

                for (int leg = 0; leg < CritterRig.LegCount; leg++)
                {
                    string what = kind + " leg " + leg;
                    Vec3 socket = s.Socket(leg);
                    float height = s.SpineHeight + socket.Y;
                    float reach = s.Upper(leg) + s.Lower(leg);
                    Assert.That(height, Is.InRange(0.85f * reach, reach), what + " reaches the snow");
                    Assert.AreEqual(CritterRig.Side(leg) > 0f, socket.X > 0f, what + ": its side");
                    Assert.AreEqual(CritterRig.IsFront(leg), socket.Z > 0f, what + ": its end");
                    Assert.AreEqual(1f, Math.Abs(s.Knee(leg)), 1e-6f, what + ": the knee bends one way or the other");
                }

                Assert.That(s.Belly, Is.InRange(0.2f * s.SpineHeight, 0.7f * s.SpineHeight), kind + ": the belly clears the snow");
                Assert.Greater(s.NeckLength, 0f, kind.ToString());
                Assert.Greater(s.HeadTop, 0f, kind.ToString());
                Assert.Greater(s.TailBase, 0f, kind.ToString());
                Assert.Greater(s.TailRadius, 0f, kind.ToString());
                Assert.Greater(s.PawToe, s.PawHeel, kind + ": a paw reaches forward of its joint");
                Assert.Greater(s.PawWidth, 0f, kind.ToString());
            }

            // Only the fox has a tail long enough to bend
            Assert.Greater(CritterRig.Shape(CritterKind.Fox).TailTip, 0f);
            Assert.AreEqual(0f, CritterRig.Shape(CritterKind.Bear).TailMid);
            Assert.AreEqual(0f, CritterRig.Shape(CritterKind.ElkBull).TailTip);
        }

        [Test]
        public void Gaits_RunInOrder_EachLonger_AndQuickerThanTheLast()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                string what = kind.ToString();
                Assert.Greater(s.WalkTop, 0f, what);
                Assert.Less(s.WalkTop, s.TrotFrom, what);
                Assert.LessOrEqual(s.TrotFrom, s.TrotTop, what);
                Assert.Less(s.TrotTop, s.GallopFrom, what);

                for (int g = 0; g < 3; g++)
                {
                    Assert.That(s.Duty[g], Is.InRange(0.25f, 0.75f), what + " duty");
                    Assert.Greater(s.Sweep[g], 0f, what);
                    Assert.Greater(s.Rate[g], 0f, what);
                    Assert.Greater(s.Lift[g], 0f, what);
                    Assert.GreaterOrEqual(s.Bob[g], 0f, what);
                    Assert.LessOrEqual(s.Rate[g], s.MaxRate, what + ": the slowest rate is under the cap");
                    if (g == 0) continue;
                    Assert.Less(s.Duty[g], s.Duty[g - 1], what + ": faster gaits spend less time on each foot");
                    Assert.Greater(s.Sweep[g], s.Sweep[g - 1], what + ": and take longer strides");
                    Assert.Greater(s.Lift[g], s.Lift[g - 1], what + ": lifting the feet higher");
                }

                // A stride fits under the animal, and the cap keeps the legs from flickering at 60 fps
                Assert.Less(s.Sweep[2], 1.2f * (s.FrontLeg + s.HindLeg), what);
                Assert.LessOrEqual(s.MaxRate, 6f, what);
                for (int leg = 0; leg < CritterRig.LegCount; leg++)
                {
                    Assert.That(s.GallopOffset[leg], Is.InRange(0f, 1f), what);
                }
            }
        }

        [Test]
        public void TheCow_IsASmallerBull_WithoutAntlers()
        {
            CritterShape bull = CritterRig.Shape(CritterKind.ElkBull);
            CritterShape cow = CritterRig.Shape(CritterKind.ElkCow);
            float k = CritterRig.CowScale;

            Assert.AreEqual(k, cow.Scale / bull.Scale, 1e-5f);
            Assert.AreEqual(bull.SpineHeight * k, cow.SpineHeight, 1e-4f);
            Assert.AreEqual(bull.FrontLeg * k, cow.FrontLeg, 1e-4f);
            Assert.AreEqual(bull.HindLeg * k, cow.HindLeg, 1e-4f);
            Assert.AreEqual(bull.NeckLength * k, cow.NeckLength, 1e-4f);
            Assert.AreEqual(bull.Sweep[2] * k, cow.Sweep[2], 1e-4f);
            Assert.AreEqual(bull.NeckPitch, cow.NeckPitch, 1e-4f, "angles stay");
            Assert.AreEqual(bull.Duty[1], cow.Duty[1], 1e-4f, "so do the gaits' rhythms");
            Assert.Less(cow.HeadTop, 0.4f * bull.HeadTop, "her head tops out at her ears");
        }

        [Test]
        public void Shapes_MatchThePrintsAndSizesTheGameUses()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                CritterSize size = CritterSize.Of(kind);
                string what = kind.ToString();

                // Prints are pressed where the feet come down, about the size of a paw
                Assert.AreEqual(size.PrintSpread, s.FrontSocket.X, 0.06f, what + ": the front feet's spread");
                Assert.AreEqual(size.PrintSpread, s.HindSocket.X, 0.06f, what + ": the hind feet's spread");
                Assert.AreEqual(size.PrintLength, s.PawToe + s.PawHeel, 0.05f, what + ": a print's length");
                Assert.AreEqual(size.PrintWidth, s.PawWidth, 0.05f, what + ": a print's width");

                // The hit capsule covers the trunk
                Assert.That(s.SpineHeight, Is.InRange(size.HitCentreY - size.HitRadius, size.HitCentreY + size.HitRadius), what);
                Assert.Less(s.FrontSocket.Z - s.HindSocket.Z, size.HitLength, what);
            }
        }

        [Test]
        public void EveryBody_IsOneSkin_EachVertexBoundToTheBoneItWasBuiltOn()
        {
            foreach (CritterKind kind in Kinds)
            {
                for (int variant = 0; variant < WildlifeArt.VariantCount(kind); variant++)
                {
                    string what = kind + " look " + variant;
                    ArtModel[] body = WildlifeArt.BuildBody(kind, variant);
                    CritterSkin skin = CritterSkin.Build(body);

                    Assert.AreEqual(CritterRig.BoneCount, skin.BoneCount, what);
                    Assert.AreEqual(skin.VertexCount, skin.Normals.Length, what);
                    Assert.AreEqual(skin.VertexCount, skin.Bones.Length, what);
                    Assert.AreEqual(0, skin.VertexCount % 3, what);
                    Assert.AreEqual(skin.VertexCount / 3, skin.TriangleCount, what);

                    // Each bone holds exactly the vertices of its own model
                    var perBone = new int[skin.BoneCount];
                    foreach (int bone in skin.Bones)
                    {
                        Assert.That(bone, Is.InRange(0, skin.BoneCount - 1), what);
                        perBone[bone]++;
                    }
                    for (int b = 0; b < body.Length; b++)
                    {
                        Assert.AreEqual(body[b].TriangleCount * 3, perBone[b], what + " " + (CritterBone)b);
                    }

                    // One run per surface, back to back, each surface named once, holding its
                    // parts' vertices bone by bone, every one bound to its bone with weight 1
                    var names = new HashSet<string>();
                    int next = 0;
                    int wrong = 0;
                    for (int i = 0; i < skin.Surfaces.Count; i++)
                    {
                        string name = skin.Surfaces[i].Name;
                        Assert.IsTrue(names.Add(name), what + ": " + name + " twice");
                        Assert.AreEqual(next, skin.SurfaceStart[i], what + " " + name);
                        Assert.Greater(skin.SurfaceCount[i], 0, what + " " + name);
                        Assert.AreEqual(i, skin.SurfaceIndex(name), what);

                        int at = skin.SurfaceStart[i];
                        for (int b = 0; b < body.Length; b++)
                        {
                            foreach (ArtPart part in body[b].Parts)
                            {
                                if (part.Name != name) continue;
                                for (int v = 0; v < part.Vertices.Count; v++, at++)
                                {
                                    Vec3 p = part.Vertices[v];
                                    Vec3 q = skin.Positions[at];
                                    if (skin.Bones[at] != b || p.X != q.X || p.Y != q.Y || p.Z != q.Z) wrong++;
                                }
                            }
                        }
                        Assert.AreEqual(skin.SurfaceStart[i] + skin.SurfaceCount[i], at, what + " " + name);
                        next += skin.SurfaceCount[i];
                    }
                    Assert.AreEqual(0, wrong, what + ": vertices out of place or on the wrong bone");
                    Assert.AreEqual(skin.VertexCount, next, what);
                    Assert.AreEqual(-1, skin.SurfaceIndex("Nothing"), what);
                    Assert.That(skin.Surfaces.Count, Is.InRange(2, WildlifeArt.MaxParts), what + ": one material per surface");
                    Assert.GreaterOrEqual(skin.SurfaceIndex(WildlifeArt.CoatPart(kind)), 0, what + ": has a coat");
                }
            }
        }

        [Test]
        public void OnlyTheMoose_HasEarsOnBonesOfTheirOwn_AndTheyAreTailBonesItDoesNotUse()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                Assert.AreEqual(kind == CritterKind.Moose, s.EarLength > 0f, kind.ToString());
                if (s.EarLength <= 0f) continue;
                Assert.AreEqual(0f, s.TailLength(1), "its tail is one bone");
                Assert.AreEqual(0f, s.TailLength(2), "its tail is one bone");
                Assert.AreEqual(CritterRig.Tail(1), CritterRig.Ear(-1));
                Assert.AreEqual(CritterRig.Tail(2), CritterRig.Ear(1));
            }
        }

        [Test]
        public void TheMoose_IsBiggerThanAnElk_AndSmallEnoughToBeJumped()
        {
            CritterSize moose = CritterSize.Of(CritterKind.Moose), elk = CritterSize.Of(CritterKind.ElkBull);
            Assert.Greater(moose.Shoulder, 1.2f * elk.Shoulder);
            Assert.Greater(moose.Length, elk.Length);
            Assert.Greater(moose.Shoulder, MooseRules.JumpOver, "a jump counts from its back down, not from its antlers");
        }

        [Test]
        public void Bodies_StayInsideTheirTriangleBudgets()
        {
            AssertBudget(CritterKind.ElkBull, 1400);
            AssertBudget(CritterKind.ElkCow, 1400);
            AssertBudget(CritterKind.Bear, 1300);
            AssertBudget(CritterKind.Fox, 1100);
            // Up to four of them and their harness go out in one skin
            AssertBudget(CritterKind.Reindeer, 850);
            // One at a time, close by
            AssertBudget(CritterKind.Moose, 1100);
            AssertBudget(CritterKind.Dog, 1100);
        }

        private static void AssertBudget(CritterKind kind, int most)
        {
            for (int variant = 0; variant < WildlifeArt.VariantCount(kind); variant++)
            {
                int triangles = CritterSkin.Build(WildlifeArt.BuildBody(kind, variant)).TriangleCount;
                Assert.That(triangles, Is.InRange(300, most), kind + " look " + variant);
            }
        }
    }
}
