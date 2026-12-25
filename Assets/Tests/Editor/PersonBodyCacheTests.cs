using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Lake;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The town's and the lodge's bodies: one submesh and one material each, the mesh shared by all of a shape,
    /// every triangle on its own colour of the look's row of the palette; nothing left behind; and nobody's pose
    /// leaves the bounds they are drawn by.
    /// </summary>
    [TestFixture]
    public class PersonBodyCacheTests
    {
        private PersonBodyCache _cache;

        [SetUp]
        public void SetUp()
        {
            _cache = new PersonBodyCache();
        }

        [TearDown]
        public void TearDown()
        {
            _cache.Clear();
        }

        [Test]
        public void EveryLook_IsOneDraw_InItsOwnColours()
        {
            Assert.LessOrEqual(PersonLooks.ToneCount, PersonBodyCache.PaletteWidth);
            Assert.LessOrEqual(PersonLooks.Count, PersonBodyCache.PaletteHeight);
            Texture palette = null;
            for (int look = 0; look < PersonLooks.Count; look++)
            {
                Assert.IsTrue(_cache.TryGet(look, null, out Mesh mesh, out Material material), "look " + look);
                Assert.AreEqual(1, mesh.subMeshCount);
                Assert.AreEqual(NpcRig.BoneCount, mesh.bindposes.Length);
                Assert.AreEqual(mesh.vertexCount, mesh.boneWeights.Length);
                Assert.AreEqual(mesh.vertexCount, mesh.uv.Length);

                string slot = material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                Texture texture = material.GetTexture(slot);
                palette = palette ?? texture;
                Assert.AreSame(palette, texture, "one palette for all");
                Assert.AreEqual(FilterMode.Point, texture.filterMode);
                Assert.AreEqual((float)look / PersonBodyCache.PaletteHeight, material.GetTextureOffset(slot).y, 1e-5f, "a row of its own");
                foreach (Vector2 uv in mesh.uv)
                {
                    Assert.That(uv.x * PersonBodyCache.PaletteWidth, Is.InRange(0.4f, PersonLooks.ToneCount - 0.4f));
                    Assert.AreEqual(0.5f, uv.y * PersonBodyCache.PaletteHeight, 1e-3f);
                }

                // The same again for the next one to wear it, and the mesh for all of the shape
                Assert.IsTrue(_cache.TryGet(look, null, out Mesh again, out Material same));
                Assert.AreSame(mesh, again);
                Assert.AreSame(material, same);

                // Only Santa and his elves have some light of their own, in their own colours
                Assert.AreEqual(PersonLooks.IsLampLit(look), material.IsKeywordEnabled("_EMISSION"), "look " + look);
                if (PersonLooks.IsLampLit(look)) Assert.AreSame(palette, material.GetTexture("_EmissionMap"));
            }
            Assert.IsTrue(PersonLooks.IsLampLit(PersonLooks.Santa) && !PersonLooks.IsLampLit(PersonLooks.Santa - 1));
            Assert.AreEqual((int)PersonTone.Skin, PersonBodyCache.ToneOf("Skin"));

            Assert.IsTrue(_cache.TryGet(0, null, out Mesh first, out Material worn));
            _cache.Clear();
            Assert.IsTrue(first == null && worn == null && palette == null, "nothing left behind");
        }

        [Test]
        public void TheSkatersAndThePlayers_AreDrawnTheSameWay_InTheirOwnColours()
        {
            var skaters = new PersonBodyCache("Skater", RinkLooks.ShapeCount, RinkLooks.Count, look => (int)RinkLooks.Get(look).Shape,
                (look, tone) => RinkLooks.Get(look).Tone(tone), shape => NpcArt.BuildSkater((RinkShape)shape));
            try
            {
                Assert.LessOrEqual(RinkLooks.Count, PersonBodyCache.PaletteHeight);
                for (int look = 0; look < RinkLooks.Count; look++)
                {
                    Assert.IsTrue(skaters.TryGet(look, null, out Mesh mesh, out Material material), "look " + look);
                    Assert.AreEqual(1, mesh.subMeshCount);
                    Assert.AreEqual(NpcRig.BoneCount, mesh.bindposes.Length);
                    string slot = material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                    Assert.AreEqual((float)look / PersonBodyCache.PaletteHeight, material.GetTextureOffset(slot).y, 1e-5f, "a row of its own");
                }
            }
            finally
            {
                skaters.Clear();
            }
        }

        [Test]
        public void EveryPose_StaysInsideTheBoundsTheyAreDrawnBy()
        {
            Bounds bounds = NpcRider.BodyBounds;
            var pose = new NpcPose();
            for (int s = 0; s < PersonLooks.ShapeCount; s++)
            {
                ArtModel[] body = NpcArt.BuildPerson((PersonShape)s);
                foreach (NpcGesture gesture in new[] { NpcGesture.None, NpcGesture.Wave, NpcGesture.Cheer, NpcGesture.Flail, NpcGesture.Warm, NpcGesture.Talk, NpcGesture.Throw })
                foreach (float sit in new[] { 0f, 1f })
                foreach (float down in new[] { 0f, 1f })
                foreach (float crouch in new[] { 0f, 1f })
                {
                    pose.Solve(new NpcPoseInput
                    {
                        Style = NpcStyle.OnFoot, Sit = sit, SeatHeight = 0.5f, Down = down, Walk = 1f - sit, Stride = 1.2f, Gesture = gesture, GestureWeight = 1f, GestureSide = 1f, Crouch = crouch, Time = 0.7f, Throw = NpcPose.ThrowOver
                    });
                    for (int b = 0; b < body.Length; b++)
                    {
                        Vec3 y = pose.Axis[b], z = pose.Front[b], x = Vec3.Cross(y, z), p = pose.Position[b];
                        foreach (ArtPart part in body[b].Parts)
                        {
                            foreach (Vec3 v in part.Vertices)
                            {
                                Vec3 w = p + x * v.X + y * v.Y + z * v.Z;
                                if (!bounds.Contains(new Vector3(w.X, w.Y, w.Z))) Assert.Fail($"{(PersonShape)s} {gesture} sit {sit} down {down} crouch {crouch}: {(NpcBone)b} at {w.X:0.00}, {w.Y:0.00}, {w.Z:0.00}");
                            }
                        }
                    }
                }
            }
        }
    }
}
