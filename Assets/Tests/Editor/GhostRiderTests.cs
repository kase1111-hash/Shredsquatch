using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The ghost's figure as Unity draws it: one skinned mesh of one part, three materials of one shader, nothing to bump into.</summary>
    [TestFixture]
    public class GhostRiderTests
    {
        private GameObject _parent;
        private GhostRider _ghost;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("GhostParent");
            _ghost = GhostRider.Create(_parent.transform);
            Assert.IsNotNull(_ghost, "its shader is there");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_parent);
        }

        [Test]
        public void Figure_IsOneSkin_WithThreeMaterialsOfOneShader()
        {
            _ghost.Dress(RiderLook.Classic, HatStyle.Bobble);
            SkinnedMeshRenderer skin = Skin();
            Assert.AreEqual(1, skin.sharedMesh.subMeshCount);
            Assert.AreEqual(_ghost.Triangles, (int)skin.sharedMesh.GetIndexCount(0) / 3);
            Assert.AreEqual(GhostFigure.BoneCount, skin.bones.Length);
            Assert.AreEqual(GhostFigure.BoneCount, skin.sharedMesh.bindposes.Length);
            foreach (Transform bone in skin.bones) Assert.IsNotNull(bone);
            Assert.AreEqual(ShadowCastingMode.Off, skin.shadowCastingMode);

            Material[] materials = skin.sharedMaterials;
            Assert.AreEqual(3, materials.Length);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual("Shredsquatch/Ghost Rider", materials[i].shader.name);
                Assert.AreEqual(2996 + i, materials[i].renderQueue, "behind things, its depth, its colours");
                Assert.AreEqual(0, materials[i].shaderKeywords.Length);
                foreach (string property in new[] { "_BaseColor", "_RimColor", "_HiddenColor", "_Solid", "_Flat", "_ZTest", "_ZWrite", "_ColorMask",
                    "_StencilComp", "_StencilPass" })
                {
                    Assert.IsTrue(materials[i].HasProperty(property), property);
                }
            }
            Assert.AreEqual((float)CompareFunction.Greater, materials[0].GetFloat("_ZTest"));
            Assert.AreEqual(0f, materials[1].GetFloat("_ColorMask"));
            Assert.AreEqual(1f, materials[1].GetFloat("_ZWrite"));
            Assert.AreEqual((float)CompareFunction.LessEqual, materials[2].GetFloat("_ZTest"));
        }

        [Test]
        public void NothingCanTouchIt_AndNothingElseOfItIsDrawn()
        {
            _ghost.Dress(RiderLook.LostHiker, HatStyle.OutfitsOwn);
            Assert.AreEqual(0, _parent.GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(0, _parent.GetComponentsInChildren<Light>(true).Length);
            foreach (Renderer renderer in _parent.GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreEqual(renderer is SkinnedMeshRenderer, renderer.enabled, renderer.name);
            }
        }

        [Test]
        public void Dressing_IsDoneOnce_ForEachOutfitAndHat()
        {
            _ghost.Dress(RiderLook.Classic, HatStyle.Bobble);
            Mesh first = Skin().sharedMesh;
            _ghost.Dress(RiderLook.Classic, HatStyle.Bobble);
            Assert.AreSame(first, Skin().sharedMesh);

            // Another jacket is another figure, but not on a costume, which has none to change
            var puffer = new RiderClothes(JacketStyle.Puffer, PantsStyle.Classic);
            _ghost.Dress(RiderLook.Classic, HatStyle.Bobble, puffer);
            Mesh second = Skin().sharedMesh;
            Assert.AreNotSame(first, second);
            _ghost.Dress(RiderLook.Classic, HatStyle.Bobble, puffer);
            Assert.AreSame(second, Skin().sharedMesh);
            _ghost.Dress(RiderLook.LostHiker, HatStyle.Bobble, puffer);
            Mesh hiker = Skin().sharedMesh;
            _ghost.Dress(RiderLook.LostHiker, HatStyle.Bobble);
            Assert.AreSame(hiker, Skin().sharedMesh);
        }

        [Test]
        public void Riding_ItStandsOnItsBoard_WhereItIsPut()
        {
            _ghost.Dress(RiderLook.Classic, HatStyle.OutfitsOwn);
            _ghost.SetVisible(true);
            var feet = new Vector3(4f, 7f, 90f);
            for (int i = 0; i < 120; i++) _ghost.Step(feet, Quaternion.identity, 60f, 0f, true, 1f / 60f);

            Transform[] bones = Skin().bones;
            Vector3 head = bones[(int)RiderSocket.Head].position, board = bones[(int)RiderSocket.Board].position;
            Assert.AreEqual(feet.x, board.x, 0.3f);
            Assert.AreEqual(feet.y, board.y, 0.25f);
            Assert.AreEqual(feet.z, board.z, 0.3f);
            Assert.That(head.y - feet.y, Is.InRange(1f, 2f));

            // The board's models are in metres: its bone is not squashed to the block they stand on
            Vector3 scale = bones[(int)RiderSocket.Board].lossyScale;
            Assert.AreEqual(1f, scale.x, 0.01f);
            Assert.AreEqual(1f, scale.y, 0.01f);
            Assert.AreEqual(1f, scale.z, 0.01f);
        }

        private SkinnedMeshRenderer Skin() => _parent.GetComponentInChildren<SkinnedMeshRenderer>(true);
    }
}
