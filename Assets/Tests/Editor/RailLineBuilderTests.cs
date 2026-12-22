using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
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
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            Assert.Greater(colliders.Length, 0);
            foreach (Collider c in colliders)
            {
                Assert.AreEqual(8, c.gameObject.layer, c.name);
                Assert.IsFalse(c.enabled, c.name + " is closed until the rider is on it");
            }
            Assert.IsNull(root.GetComponentInChildren<Light>(true));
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
