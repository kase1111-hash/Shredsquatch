using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A built long rail (RailLineBuilder): its grind surfaces chained in riding order under one line
    /// group and one cap, its decks where the plan is, its model drawn once and in nobody's way.
    /// </summary>
    [TestFixture]
    public class RailLineBuilderTests
    {
        private GameObject _parent;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("Parent") { layer = 8 };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_parent);
        }

        private static RailLineSpec Spec(RailLineLook look)
        {
            RailLineSpec spec = RailLineSpec.Along(look, 1200, 1304, z => 5 * Math.Sin(z / 30));
            spec.OriginZ = 1280;
            spec.Ground = (x, z) => -0.23 * (z - 1280) + 0.4 * Math.Sin(z / 5);
            return spec;
        }

        [Test]
        public void EveryLook_IsOneChainOfGrindSurfaces()
        {
            foreach (RailLineLook look in (RailLineLook[])Enum.GetValues(typeof(RailLineLook)))
            {
                GameObject root = RailLineBuilder.Build(_parent.transform, Spec(look));
                Assert.IsNotNull(root, look.ToString());
                Assert.AreSame(_parent.transform, root.transform.parent);

                GrindSurface[] pieces = root.GetComponentsInChildren<GrindSurface>(true);
                Assert.Greater(pieces.Length, 1);
                float length = 0f;
                for (int i = 0; i < pieces.Length; i++)
                {
                    GrindSurface piece = pieces[i];
                    Assert.IsTrue(piece.IsLine);
                    Assert.IsTrue(piece.IsLongLine, "it is ridden by the long lines' balance");
                    Assert.AreEqual(RailLineLooks.Type(look), piece.Type);
                    Assert.AreEqual(RailLineLooks.Name(look), piece.DisplayName);
                    Assert.AreEqual(RailLineLooks.Cap, piece.PointsCap, "one cap for the whole line");
                    Assert.AreEqual(pieces[0].LineGroup, piece.LineGroup);
                    Assert.AreNotEqual(0, piece.LineGroup);
                    Assert.AreSame(i + 1 < pieces.Length ? pieces[i + 1] : null, piece.Next);
                    Assert.IsFalse(piece.High);
                    length += piece.LineLength;
                }
                Assert.That(pieces[0].GroupLength, Is.InRange(80f, 120f));
                Assert.AreEqual(pieces[0].GroupLength, length, 5f);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Nothing_IsTagged_AndTheDecksAreGround_ClosedUntilRidden()
        {
            GameObject root = RailLineBuilder.Build(_parent.transform, Spec(RailLineLook.SplitRailFence));
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) Assert.AreEqual("Untagged", t.tag, t.name);
            Collider[] decks = root.GetComponentsInChildren<Collider>(true).Where(c => c.GetComponentInParent<BounceFence>(true) == null).ToArray();
            Assert.Greater(decks.Length, 0);
            foreach (Collider c in decks)
            {
                Assert.AreEqual(8, c.gameObject.layer, c.name);
                Assert.IsFalse(c.enabled, c.name + " is closed until the rider is on it");
            }
            Assert.IsNull(root.GetComponentInChildren<Light>(true));
        }

        [Test]
        public void ItsSide_IsSolid_OnTheObstaclesLayer_ButForItsRamp()
        {
            foreach (RailLineLook look in (RailLineLook[])Enum.GetValues(typeof(RailLineLook)))
            {
                RailLineSpec spec = Spec(look);
                GameObject root = RailLineBuilder.Build(_parent.transform, spec);
                BoxCollider[] sides = root.GetComponentsInChildren<BoxCollider>(true).Where(c => c.GetComponentInParent<BounceFence>(true) != null).ToArray();
                if (RailLineLooks.BodyHalf(look) <= 0f)
                {
                    Assert.IsEmpty(sides, look + " has a roof under it");
                    Object.DestroyImmediate(root);
                    continue;
                }
                Assert.That(sides.Length, Is.InRange(10, 30), look.ToString());
                foreach (BoxCollider side in sides)
                {
                    Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), side.gameObject.layer, look.ToString());
                    Assert.IsTrue(side.enabled && !side.isTrigger, look.ToString());
                    Assert.AreEqual(RailLineLooks.Material(look), side.GetComponentInParent<BounceFence>(true).Material);
                    Vector3 top = side.transform.TransformPoint(side.center + Vector3.up * side.size.y * 0.5f);
                    float over = top.y - (float)spec.Ground(top.x, top.z + spec.OriginZ);
                    Assert.That(over, Is.InRange(0.2f, 1.5f), look + ": a hop goes over it");
                    Assert.Greater(top.z, 1200 - 1280 + 1f, look + ": its foot is open");
                }
                Object.DestroyImmediate(root);
            }

            RailLineSpec high = Spec(RailLineLook.SteelCable);
            high.High = true;
            Assert.IsNull(RailLineBuilder.Build(_parent.transform, high).GetComponentInChildren<BounceFence>(true), "a high line is ridden under");
        }

        [Test]
        public void A250MetreLine_IsOneChain_InTwoHalves_WithMoreToWin()
        {
            RailLineSpec spec = RailLineSpec.Straight(RailLineLook.Pipe, 0, 1200, 10, 1450);
            spec.OriginZ = 1280;
            spec.Ground = (x, z) => -0.23 * (z - 1280) + 0.4 * Math.Sin(z / 5);
            LongRailSupers.Dress(ref spec, 3);
            var job = new RailLineBuilder.Job(_parent.transform, spec, null);
            int steps = 0;
            while (job.Step()) steps++;
            Assert.Greater(steps, 10, "a little every frame");
            GrindSurface[] pieces = job.Root.GetComponentsInChildren<GrindSurface>(true);
            Assert.That(pieces.Length, Is.InRange(7, 9));
            for (int i = 0; i < pieces.Length; i++)
            {
                Assert.AreSame(i + 1 < pieces.Length ? pieces[i + 1] : null, pieces[i].Next);
                Assert.AreEqual("Pipeline", pieces[i].DisplayName);
                Assert.That(pieces[i].PointsCap, Is.InRange(8000, 9200));
                Assert.Greater(pieces[i].GroupLength, 230f);
            }
            Assert.AreEqual(2, job.Root.GetComponentsInChildren<GroundDetail>(true).Length, "drawn in two halves");
        }

        [Test]
        public void TheSpecsOwnWords_AreKept()
        {
            RailLineSpec spec = Spec(RailLineLook.SplitRailFence);
            spec.High = true;
            spec.NoLeadIn = true;
            spec.PointsCap = 2500;
            spec.LineGroup = 77;
            spec.Name = "Drop-In Fence";
            GrindSurface[] pieces = RailLineBuilder.Build(_parent.transform, spec).GetComponentsInChildren<GrindSurface>(true);
            Assert.IsTrue(pieces.All(p => p.High && p.PointsCap == 2500 && p.LineGroup == 77 && p.DisplayName == "Drop-In Fence"));
        }

        [Test]
        public void ALine_WithNowhereToGo_BuildsNothing()
        {
            Assert.IsNull(RailLineBuilder.Build(_parent.transform, default));
            Assert.AreEqual(0, _parent.transform.childCount);
        }

        [Test]
        public void TheJob_StopsWhenItsParentGoes()
        {
            var job = new RailLineBuilder.Job(_parent.transform, Spec(RailLineLook.Pipe), null);
            for (int i = 0; i < 4; i++) Assert.IsTrue(job.Step());
            Object.DestroyImmediate(_parent);
            Assert.IsFalse(job.Step());
            Assert.IsFalse(job.Step());
        }
    }
}
