using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Grind lines as GrindLineBuilder builds them: a GrindSurface over closed deck colliders whose
    /// top faces lie on the line, and the line index that finds them near the rider.
    /// </summary>
    [TestFixture]
    public class GrindLineBuilderTests
    {
        private const int GroundLayer = 8;

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created)
            {
                if (o != null) Object.DestroyImmediate(o);
            }
            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        private static readonly Vector3[] FencePoints =
        {
            new Vector3(0f, 1f, 0f),
            new Vector3(0f, 1.05f, 2.5f),
            new Vector3(0f, -1.7f, 14.5f)
        };

        private GrindSurface BuildFence(Vector3[] points)
        {
            Transform parent = Track(new GameObject("TestParent")).transform;
            return GrindLineBuilder.Build(parent, new GrindLineSpec { Kind = RailType.FenceRail, Points = points });
        }

        // The middle of a box collider's top face, in world space
        private static Vector3 TopCentre(BoxCollider box)
        {
            return box.transform.TransformPoint(box.center + Vector3.up * (box.size.y * 0.5f));
        }

        [Test]
        public void Build_MakesClosedGroundDecksOnTheLine()
        {
            GrindSurface line = BuildFence(FencePoints);
            Assert.IsNotNull(line);
            Assert.AreEqual(1, line.GetComponentsInChildren<GrindSurface>(true).Length);
            Assert.IsTrue(line.IsLine);
            Assert.AreEqual(RailType.FenceRail, line.Type);
            Assert.AreEqual(0f, line.DeckStartZ, 1e-3f);
            Assert.AreEqual(14.5f, line.DeckEndZ, 1e-3f);
            Assert.AreEqual(14.5f, line.LineLength, 1e-3f);
            Assert.AreEqual(GrindLineRules.CaptureHalfWidth, line.DeckHalfWidth, 1e-4f, "HalfWidth 0 takes the capture width");
            Assert.AreEqual("GrindLine_FenceRail", line.name);
            Assert.AreEqual(3, line.LocalPoints.Length);

            BoxCollider[] decks = line.GetComponentsInChildren<BoxCollider>(true);
            Assert.AreEqual(2, decks.Length);
            CollectionAssert.AreEqual(decks, line.DeckColliders);
            Assert.IsFalse(line.DeckOpen);
            for (int i = 0; i < decks.Length; i++)
            {
                BoxCollider deck = decks[i];
                Assert.IsFalse(deck.enabled, deck.name + " starts closed");
                Assert.IsFalse(deck.isTrigger, deck.name);
                Assert.AreEqual(GroundLayer, deck.gameObject.layer, deck.name);
                Assert.AreEqual("Untagged", deck.tag, deck.name);
                Assert.AreEqual(2f * GrindLineRules.CaptureHalfWidth, deck.size.x, 1e-4f, deck.name);
                Assert.AreEqual(GrindLineRules.DeckThickness, deck.size.y, 1e-4f, deck.name);

                Vector3 mid = (FencePoints[i] + FencePoints[i + 1]) * 0.5f;
                Assert.Less(Vector3.Distance(mid, TopCentre(deck)), 0.01f, deck.name + "'s top face is on the line");
            }

            Assert.AreEqual(1f, line.LineHeightAt(new Vector3(0f, 5f, 0f)), 1e-3f);
            Assert.AreEqual(1.05f, line.LineHeightAt(new Vector3(0f, 5f, 2.5f)), 1e-3f);
            Assert.AreEqual(-0.325f, line.LineHeightAt(new Vector3(0.3f, 5f, 8.5f)), 1e-3f, "halfway down the second segment");
            Assert.AreEqual(-1.7f, line.LineHeightAt(new Vector3(0f, 5f, 14.5f)), 1e-3f);
        }

        [Test]
        public void SetDeckOpen_TogglesEveryDeck_OnlyOnAChange()
        {
            GrindSurface line = BuildFence(FencePoints);
            line.SetDeckOpen(true);
            Assert.IsTrue(line.DeckOpen);
            foreach (BoxCollider deck in line.DeckColliders) Assert.IsTrue(deck.enabled, deck.name);

            // A deck someone else closed stays closed while the line is already open
            line.DeckColliders[0].enabled = false;
            line.SetDeckOpen(true);
            Assert.IsFalse(line.DeckColliders[0].enabled, "no change, nothing touched");

            line.SetDeckOpen(false);
            Assert.IsFalse(line.DeckOpen);
            foreach (BoxCollider deck in line.DeckColliders) Assert.IsFalse(deck.enabled, deck.name);
        }

        [Test]
        public void PointsOffThePlanLine_AreProjectedOntoIt()
        {
            var points = new[]
            {
                new Vector3(0f, 1f, 0f),
                new Vector3(0.4f, 0.5f, 5f),
                new Vector3(0f, 0f, 10f)
            };
            GrindSurface line = BuildFence(points);
            Assert.AreEqual(3, line.LocalPoints.Length);
            Assert.AreEqual(0f, line.LocalPoints[1].x, 1e-4f);
            Assert.AreEqual(5f, line.LocalPoints[1].z, 0.02f);
            // The heights are kept: the middle point is 0.5 m below the first (the line runs downhill)
            Assert.AreEqual(-0.5f, line.LocalPoints[1].y - line.LocalPoints[0].y, 1e-4f);
        }

        [Test]
        public void APointThatDoesNotAdvance_IsDropped()
        {
            var points = new[]
            {
                new Vector3(0f, 1f, 0f),
                new Vector3(0f, 1f, 6f),
                new Vector3(0f, 2f, 5f),
                new Vector3(0f, 0f, 12f)
            };
            GrindSurface line = BuildFence(points);
            Assert.AreEqual(3, line.LocalPoints.Length);
            Assert.AreEqual(2, line.DeckColliders.Length);
            Assert.AreEqual(6f, line.LocalPoints[1].z, 1e-4f);
        }

        [Test]
        public void OnePoint_Throws()
        {
            Transform parent = Track(new GameObject("TestParent")).transform;
            Assert.Throws<System.ArgumentException>(() =>
                GrindLineBuilder.Build(parent, new GrindLineSpec { Kind = RailType.FenceRail, Points = new[] { Vector3.zero } }));
            Assert.Throws<System.ArgumentException>(() =>
                GrindLineBuilder.Build(parent, new GrindLineSpec { Kind = RailType.FenceRail, Points = null }));
        }

        [Test]
        public void AChunkParent_AdoptsTheLine()
        {
            GameObject go = Track(new GameObject("TestChunk"));
            go.AddComponent<MeshFilter>();
            TerrainChunk chunk = go.AddComponent<TerrainChunk>();
            chunk.Initialize(new Vector2Int(0, 1), 256f, null);

            GrindSurface line = GrindLineBuilder.Build(chunk.transform, new GrindLineSpec
            {
                Kind = RailType.Bench,
                Points = new[] { new Vector3(3f, 0.5f, 4f), new Vector3(3f, 0.5f, 7f) },
                HalfWidth = 0.4f,
                PointsCap = 1000,
                LineGroup = 7,
                Name = "TestBench"
            });

            Assert.AreEqual(chunk.transform, line.transform.parent);
            Assert.AreEqual(new Vector3(3f, 0.5f, 4f), line.transform.localPosition);
            Assert.AreEqual("TestBench", line.name);
            Assert.AreEqual(0.4f, line.DeckHalfWidth, 1e-4f);
            Assert.AreEqual(1000, line.PointsCap);
            Assert.AreEqual(7, line.LineGroup);
            Assert.AreEqual(0.8f, line.DeckColliders[0].size.x, 1e-4f);
        }

        [Test]
        public void CarriesOnTo_FollowsNextAndTheGroup()
        {
            GrindSurface a = BuildFence(FencePoints);
            GrindSurface b = BuildFence(FencePoints);
            GrindSurface c = BuildFence(FencePoints);
            Assert.IsFalse(a.CarriesOnTo(b));
            a.Next = b;
            Assert.IsTrue(a.CarriesOnTo(b));
            Assert.IsFalse(b.CarriesOnTo(a), "Next runs one way");
            Assert.IsFalse(a.CarriesOnTo(a));

            a.LineGroup = 3;
            c.LineGroup = 3;
            Assert.IsTrue(a.CarriesOnTo(c));
            Assert.IsTrue(c.CarriesOnTo(a));
            c.LineGroup = 4;
            Assert.IsFalse(a.CarriesOnTo(c));
        }

        [Test]
        public void TheIndex_FindsALineInEveryCellItCrosses_Once()
        {
            // 80 m along Z from z = 10: the line crosses three 32 m cells
            Transform parent = Track(new GameObject("TestParent")).transform;
            GrindSurface line = GrindLineBuilder.Build(parent, new GrindLineSpec
            {
                Kind = RailType.Cable,
                High = true,
                Points = new[] { new Vector3(1f, 8f, 10f), new Vector3(1f, 2f, 90f) }
            });
            int before = GrindLineIndex.Count;
            var found = new List<GrindSurface>();
            try
            {
                GrindLineIndex.Register(line);
                GrindLineIndex.Register(line);
                Assert.AreEqual(before + 1, GrindLineIndex.Count, "registering twice keeps one entry");

                foreach (float z in new[] { 11f, 50f, 89f })
                {
                    GrindLineIndex.Query(new Vector3(1f, 5f, z), 4f, found);
                    Assert.AreEqual(1, found.FindAll(s => s == line).Count, "at z " + z);
                }

                GrindLineIndex.Query(new Vector3(1f, 5f, 200f), 4f, found);
                Assert.IsFalse(found.Contains(line), "far past the end");

                GrindLineIndex.Unregister(line);
                Assert.AreEqual(before, GrindLineIndex.Count);
                foreach (float z in new[] { 11f, 50f, 89f })
                {
                    GrindLineIndex.Query(new Vector3(1f, 5f, z), 4f, found);
                    Assert.IsFalse(found.Contains(line), "unregistered, at z " + z);
                }

                // A destroyed line is never handed out
                GrindLineIndex.Register(line);
                Object.DestroyImmediate(line.gameObject);
                GrindLineIndex.Query(new Vector3(1f, 5f, 50f), 4f, found);
                foreach (GrindSurface s in found) Assert.IsTrue(s != null);
            }
            finally
            {
                // A destroyed line is still found by its reference
                GrindLineIndex.Unregister(line);
            }
        }
    }
}
