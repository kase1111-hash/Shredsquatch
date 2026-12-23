using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The A-frame cabins on a real chunk: sides to run into, roofs and decks to land on, smoke from every stovepipe, and
    /// all of it gone with the chunk. A generator that builds only the chunk it is asked for.
    /// </summary>
    [TestFixture]
    public class AFrameTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private TerrainGenerator _terrain;

        [TearDown]
        public void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            CourseOrigin.Reset();
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private static MethodInfo Hidden(string name, params System.Type[] takes)
        {
            MethodInfo method = typeof(TerrainGenerator).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, takes, null);
            Assert.IsNotNull(method, "TerrainGenerator." + name);
            return method;
        }

        // A chunk with one cabin in it at least, none of them over its edge, and which
        private static Vector2Int OneChunk(out List<AFrameCabin> cabins)
        {
            for (int cz = 3; cz < 24; cz++)
            {
                for (int cx = -2; cx <= 2; cx++)
                {
                    cabins = new List<AFrameCabin>();
                    AFrameLayout.InRect(Seed, new TerrainFeatureSettings(), (cx - 0.5) * ChunkSize, (cz - 0.5) * ChunkSize, (cx + 0.5) * ChunkSize, (cz + 0.5) * ChunkSize, cabins);
                    bool inside = cabins.Count > 0;
                    foreach (AFrameCabin c in cabins) inside &= System.Math.Abs(c.X - cx * ChunkSize) < 116 && System.Math.Abs(c.Z - cz * ChunkSize) < 116;
                    if (inside) return new Vector2Int(cx, cz);
                }
            }
            cabins = null;
            Assert.Fail("no A-frame to test on");
            return default;
        }

        private IEnumerator Build(Vector2Int coord)
        {
            if (_terrain == null)
            {
                _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
                _terrain.SetSeed(Seed);
                yield return null;
            }
            Hidden("GenerateChunk", typeof(Vector2Int)).Invoke(_terrain, new object[] { coord });
            MethodInfo carryOn = Hidden("AFrames_Continue");
            for (int i = 0; i < 4; i++) carryOn.Invoke(_terrain, null);
            yield return null;
            Physics.SyncTransforms();
        }

        // The chunks stand in a container of their own, not under the generator
        private static AFrameSolid[] Solids() => Object.FindObjectsByType<AFrameSolid>(FindObjectsSortMode.None);

        private static AFrameSolid Solid(string name)
        {
            foreach (AFrameSolid solid in Solids()) if (solid.name == name) return solid;
            return null;
        }

        private static Transform Drawn()
        {
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "AFrames") return t;
            return null;
        }

        [UnityTest]
        public IEnumerator TheCabins_HaveSidesToMeet_RoofsToLandOn_AndGoWithTheirChunk()
        {
            Vector2Int coord = OneChunk(out List<AFrameCabin> cabins);
            yield return Build(coord);

            AFrameSolid walls = Solid(AFrameSolid.WallsName), roofs = Solid(AFrameSolid.RoofsName);
            Assert.IsNotNull(walls);
            Assert.IsNotNull(roofs);
            Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), walls.gameObject.layer);
            Assert.IsTrue(walls.CompareTag("Rock"));
            Assert.IsNotNull(walls.GetComponent<LodgeWall>(), "judged by the speed into it");
            Assert.IsNotNull(walls.GetComponent<RidableTop>());
            Assert.AreEqual(LayerMask.NameToLayer("Ground"), roofs.gameObject.layer);
            Assert.IsNotNull(roofs.GetComponent<RoofDeck>(), "what looks for the snow looks through it");
            Assert.AreEqual(2, Solids().Length, "two colliders for all of a chunk's");

            foreach (AFrameCabin c in cabins)
            {
                // From above, beside the ridge: the roof; level with the floor from the side: the wall
                c.At(0.5, 0, out double x, out double z);
                Assert.IsTrue(Physics.Raycast(new Vector3((float)x, 5000f, (float)z), Vector3.down, out RaycastHit top, 20000f, LayerMask.GetMask("Ground"), QueryTriggerInteraction.Ignore));
                Assert.AreEqual(AFrameSolid.RoofsName, top.collider.name);
                Assert.IsTrue(WallRules.IsTop(top.normal.y));
                Assert.IsTrue(_terrain.TryGetGroundHeight((float)x, (float)z, out float snow));
                Assert.Greater(top.point.y, snow + 2f);

                c.At(0.5 * c.Width + 4, 0, out double besideX, out double besideZ);
                var from = new Vector3((float)besideX, snow + 0.4f, (float)besideZ);
                Vector3 to = new Vector3((float)c.X, snow + 0.4f, (float)c.Z) - from;
                Assert.IsTrue(Physics.Raycast(from, to.normalized, out RaycastHit side, 8f, LayerMask.GetMask("Obstacles"), QueryTriggerInteraction.Ignore));
                Assert.AreEqual(AFrameSolid.WallsName, side.collider.name);
                Assert.Less(Mathf.Abs(side.normal.y), 0.1f, "upright");
            }

            Assert.IsNotNull(Drawn());
            Assert.That(Drawn().GetComponentsInChildren<MeshRenderer>(true).Length, Is.InRange(3, 10));
            var smoke = _terrain.GetComponentInChildren<ChimneySmoke>();
            Assert.IsNotNull(smoke);
            Assert.AreEqual(cabins.Count, smoke.Count);

            Mesh mesh = walls.GetComponent<MeshCollider>().sharedMesh;
            Hidden("UnloadChunk", typeof(Vector2Int)).Invoke(_terrain, new object[] { coord });
            yield return null;
            yield return null;
            Assert.IsTrue(walls == null && roofs == null && Drawn() == null, "they go with their chunk");
            Assert.IsTrue(mesh == null, "and so do the colliders' meshes");
            Assert.AreEqual(0, smoke.Count, "and the smoke");

            yield return Build(coord);
            Assert.IsNotNull(Solid(AFrameSolid.WallsName), "and stand there again with it");
            Assert.AreEqual(cabins.Count, smoke.Count);
        }

        [UnityTest]
        public IEnumerator TheSmoke_RisesOverAStovepipeNearTheCamera_AndIsNotDrawnFromAfar()
        {
            Vector2Int coord = OneChunk(out List<AFrameCabin> cabins);
            yield return Build(coord);
            var smoke = _terrain.GetComponentInChildren<ChimneySmoke>();
            AFrameCabin c = cabins[0];
            Assert.IsTrue(_terrain.TryGetGroundHeight((float)c.X, (float)c.Z, out float y));

            GameObject eye = Make("Camera");
            eye.tag = "MainCamera";
            eye.AddComponent<Camera>();
            eye.transform.position = new Vector3((float)c.X, y + 6f, (float)c.Z - 30f);
            yield return null;
            yield return null;
            Assert.IsTrue(smoke.Renderer != null && smoke.Renderer.enabled && smoke.Renderer.gameObject.activeInHierarchy);

            // Its bounds are the whole world's (never culled), so its points themselves
            Mesh mesh = smoke.Renderer.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] points = mesh.vertices;
            float top = float.MinValue, nearest = float.MaxValue;
            for (int i = 0; i < mesh.GetSubMesh(0).vertexCount; i++)
            {
                top = Mathf.Max(top, points[i].y);
                nearest = Mathf.Min(nearest, Vector2.Distance(new Vector2(points[i].x, points[i].z), new Vector2((float)c.X, (float)c.Z)));
            }
            Assert.Less(nearest, 6f, "over this cabin");
            Assert.Greater(top, y + 5f);

            // The camera far off: nothing is drawn
            eye.transform.position += new Vector3(0f, 0f, -900f);
            yield return null;
            yield return null;
            Assert.IsFalse(smoke.Renderer.enabled && smoke.Renderer.gameObject.activeInHierarchy);
        }
    }
}
