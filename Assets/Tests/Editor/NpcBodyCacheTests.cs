using System;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The riders' body cache: the mugged business mogul is his own body without the skis, on
    /// the same shared materials, built once; an unknown archetype falls back to the first body,
    /// never to his; and Clear destroys every mesh it made.
    /// </summary>
    [TestFixture]
    public class NpcBodyCacheTests
    {
        private NpcBodyCache _cache;

        [SetUp]
        public void SetUp()
        {
            _cache = new NpcBodyCache();
        }

        [TearDown]
        public void TearDown()
        {
            _cache.Clear();
        }

        private static int Triangles(Mesh mesh)
        {
            long indices = 0;
            for (int s = 0; s < mesh.subMeshCount; s++) indices += mesh.GetIndexCount(s);
            return (int)(indices / 3);
        }

        [Test]
        public void TheMuggedMogul_IsHisBodyWithoutSkis_OnTheSameMaterials()
        {
            Assert.IsTrue(_cache.TryGet(NpcArchetype.BusinessMogul, null, out Mesh full, out Material[] fullMaterials));
            Assert.IsTrue(_cache.TryGetMugged(null, out Mesh mugged, out Material[] muggedMaterials));
            Assert.AreNotSame(full, mugged);
            Assert.AreEqual("NpcBody BusinessMogul", full.name);
            Assert.AreEqual("NpcBody BusinessMogul NoSkis", mugged.name);

            // The skis are 72 triangles (36 a foot); everything else is the same body
            Assert.AreEqual(1086, Triangles(full));
            Assert.AreEqual(1014, Triangles(mugged));

            // One submesh a surface, each on the material the full body uses for it (the cache is shared);
            // the gold stays, on his poles and the briefcase's clasps
            Assert.AreEqual(full.subMeshCount, fullMaterials.Length);
            Assert.AreEqual(mugged.subMeshCount, muggedMaterials.Length);
            Assert.AreEqual(fullMaterials.Length, muggedMaterials.Length);
            foreach (Material material in muggedMaterials)
            {
                Assert.IsTrue(material != null);
                Assert.Greater(Array.IndexOf(fullMaterials, material), -1, material.name + " is the full body's own");
            }

            // Built once
            Assert.IsTrue(_cache.TryGetMugged(null, out Mesh again, out Material[] againMaterials));
            Assert.AreSame(mugged, again);
            Assert.AreSame(muggedMaterials, againMaterials);

            // An unknown archetype falls back to the first body, never to the mugged slot
            Assert.IsTrue(_cache.TryGet((NpcArchetype)NpcArchetypes.Count, null, out Mesh fallback, out _));
            Assert.IsTrue(_cache.TryGet((NpcArchetype)0, null, out Mesh first, out _));
            Assert.AreSame(first, fallback);
            Assert.AreNotSame(mugged, fallback);

            // Clear destroys every mesh it made, the mugged one too
            _cache.Clear();
            Assert.IsTrue(full == null, "the full body is destroyed");
            Assert.IsTrue(mugged == null, "the mugged body is destroyed");
            Assert.IsTrue(first == null, "and the others");
        }
    }
}
