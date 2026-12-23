using System;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The riders' body cache: the mugged business mogul is his own body without the skis, on
    /// the same shared materials, built once; an unknown archetype falls back to the first body,
    /// never to his; anyone can be had on foot; Clear destroys every mesh it made; and no pose leaves the
    /// bounds a rider is drawn by.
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

            // Anyone on foot is one more body, with neither poles nor skis
            Assert.IsTrue(_cache.TryGetOnFoot(NpcArchetype.BusinessMogul, null, out Mesh foot, out Material[] footMaterials));
            Assert.AreEqual("NpcBody BusinessMogul OnFoot", foot.name);
            Assert.AreEqual(foot.subMeshCount, footMaterials.Length);
            Assert.Less(Triangles(foot), Triangles(mugged), "no poles either");
            Assert.IsTrue(_cache.TryGetOnFoot(NpcArchetype.BusinessMogul, null, out Mesh footAgain, out _));
            Assert.AreSame(foot, footAgain);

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
            Assert.IsTrue(foot == null, "on foot too");
        }

        [Test]
        public void EveryBody_StaysInsideTheRidersRenderBounds()
        {
            Bounds bounds = NpcRider.BodyBounds;
            var pose = new NpcPose();
            for (int a = 0; a < NpcArchetypes.Count; a++)
            {
                var archetype = (NpcArchetype)a;
                NpcArchetypeInfo info = NpcArchetypes.Get(archetype);
                ArtModel[] riding = NpcArt.BuildBody(archetype), foot = NpcArt.BuildBody(archetype, NpcKit.OnFoot);
                foreach (NpcGesture gesture in new[] { NpcGesture.None, NpcGesture.Flail, NpcGesture.Cheer, NpcGesture.Wave })
                foreach (float lean in new[] { -0.8f, 0f, 0.8f })
                {
                    var input = new NpcPoseInput
                    {
                        Style = info.Style, Crouch = info.Crouch, Lean = lean, Wobble = info.Wobble,
                        Gesture = gesture, GestureWeight = 1f, GestureSide = lean < 0f ? -1f : 1f, Time = 0.4f + lean
                    };
                    pose.Solve(input);
                    AssertInside(bounds, pose, riding, $"{archetype} {gesture} lean {lean}");

                    pose.Solve(new NpcPoseInput
                    {
                        Style = NpcStyle.OnFoot, Lie = lean > 0f && NpcArt.LiesFlat(archetype) ? 1f : 0f, Sit = lean < 0f ? 1f : 0f, Walk = 1f, Stride = 1.2f, Gesture = gesture, GestureWeight = 1f, GestureSide = 1f
                    });
                    AssertInside(bounds, pose, foot, $"{archetype} on foot {gesture} {lean}");
                }
            }
        }

        private static void AssertInside(Bounds bounds, NpcPose pose, ArtModel[] body, string what)
        {
            for (int b = 0; b < body.Length; b++)
            {
                Vec3 y = pose.Axis[b], z = pose.Front[b], x = Vec3.Cross(y, z), p = pose.Position[b];
                foreach (ArtPart part in body[b].Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        Vec3 w = p + x * v.X + y * v.Y + z * v.Z;
                        if (!bounds.Contains(new Vector3(w.X, w.Y, w.Z))) Assert.Fail($"{what}: {(NpcBone)b} at {w.X:0.00}, {w.Y:0.00}, {w.Z:0.00}");
                    }
                }
            }
        }
    }
}
