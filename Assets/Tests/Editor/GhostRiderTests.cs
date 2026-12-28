using System.Collections.Generic;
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
                foreach (string property in new[] { "_BaseColor", "_RimColor", "_HiddenColor", "_Solid", "_MostFog", "_Flat", "_ZTest", "_ZWrite", "_ColorMask",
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

            // So are other gloves, on whoever takes them
            var gloves = new RiderExtras(GoggleStyle.None, GloveStyle.Gauntlets, HairStyle.Long);
            _ghost.Dress(RiderLook.LostHiker, HatStyle.Bobble, puffer, gloves);
            Mesh gloved = Skin().sharedMesh;
            Assert.AreNotSame(hiker, gloved);
            _ghost.Dress(RiderLook.LostHiker, HatStyle.Bobble, default, gloves);
            Assert.AreSame(gloved, Skin().sharedMesh);
        }

        [Test]
        public void ItsHair_HangsAsTheRidersDoes_AndIsGoneWithTheNextOutfit()
        {
            foreach (HairStyle hair in new[] { HairStyle.Long, HairStyle.Pigtails, HairStyle.OutfitsOwn })
            {
                _ghost.Dress(RiderLook.Classic, HatStyle.Bobble, default, new RiderExtras(default, default, hair));
                Transform[] bones = Skin().bones;
                IReadOnlyList<HairStrand> strands = HairArt.Strands(hair);
                for (int i = 0; i < HairArt.MostStrands; i++)
                {
                    Transform bone = bones[GhostFigure.HairBone + i];
                    bool used = i < strands.Count;
                    Transform parent = used && strands[i].Parent >= 0 ? bones[GhostFigure.HairBone + strands[i].Parent] : bones[(int)RiderSocket.Head];
                    Assert.AreSame(parent, bone.parent, hair + " " + i);
                    Vec3 at = used ? strands[i].Anchor : default;
                    Assert.Less(Vector3.Distance(new Vector3(at.X, at.Y, at.Z), bone.localPosition), 1e-4f, hair + " " + i);
                }
            }
        }

        [Test]
        public void Riding_ItStandsOnItsBoard_WhereItIsPut()
        {
            _ghost.Dress(RiderLook.Classic, HatStyle.OutfitsOwn);
            _ghost.SetVisible(true);
            var feet = new Vector3(4f, 7f, 90f);
            for (int i = 0; i < 120; i++) _ghost.Step(feet, Quaternion.identity, 1f, 60f, 0f, true, 1f / 60f);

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

            // Far off it is drawn larger than life, from the snow up
            for (int i = 0; i < 30; i++) _ghost.Step(feet, Quaternion.identity, 2f, 60f, 0f, true, 1f / 60f);
            Assert.AreEqual(2f * (head.y - feet.y), bones[(int)RiderSocket.Head].position.y - feet.y, 0.2f);
        }

        [Test]
        public void Beacon_IsAFewTriangles_OverItsHead_InTheSameShader()
        {
            GhostBeacon beacon = GhostBeacon.Create(_parent.transform);
            Assert.IsFalse(beacon.IsVisible);
            var feet = new Vector3(3f, -20f, 400f);
            beacon.Show(feet, 400.0, 1f);
            Assert.IsTrue(beacon.IsVisible);

            var renderer = beacon.Root.GetComponent<MeshRenderer>();
            Mesh mesh = beacon.Root.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(1, mesh.subMeshCount);
            Assert.AreEqual(12, (int)mesh.GetIndexCount(0) / 3);
            Assert.AreEqual(ShadowCastingMode.Off, renderer.shadowCastingMode);
            Assert.AreEqual(0, beacon.Root.GetComponentsInChildren<Collider>(true).Length);
            Assert.AreEqual(2, renderer.sharedMaterials.Length);
            foreach (Material material in renderer.sharedMaterials)
            {
                Assert.AreEqual("Shredsquatch/Ghost Rider", material.shader.name);
                Assert.AreEqual(0, material.shaderKeywords.Length);
                Assert.AreEqual(1f, material.GetFloat("_Solid"));
            }
            Assert.AreEqual((float)CompareFunction.Greater, renderer.sharedMaterials[0].GetFloat("_ZTest"));
            Assert.AreEqual((float)CompareFunction.LessEqual, renderer.sharedMaterials[1].GetFloat("_ZTest"));

            Bounds bounds = renderer.bounds;
            Assert.AreEqual(feet.y + GhostGap.BeaconLift(400.0), bounds.min.y, 0.05);
            Assert.AreEqual(GhostGap.BeaconHeight(400.0), bounds.size.y, 0.05);
            Assert.AreEqual(feet.x, bounds.center.x, 0.05f);
            Assert.AreEqual(feet.z, bounds.center.z, 0.05f);

            // Every face is turned outwards: the shader draws no back ones
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                Vector3 way = Vector3.Cross(b - a, c - a), outward = (a + b + c) / 3f;
                Assert.Greater(way.x * outward.x + way.z * outward.z, 0f, "face " + i / 3);
            }

            // In thick weather the view ends before it: nearer, and as much smaller
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.transform.SetParent(_parent.transform);
            eye.transform.position = feet + new Vector3(0f, 3f, -400f);
            eye.farClipPlane = 1000f;
            beacon.Show(feet, 400.0, 1f, eye);
            Vector3 at = beacon.Root.position, size = beacon.Root.localScale;
            Assert.AreEqual(feet.y + GhostGap.BeaconLift(400.0), at.y, 0.05, "in reach of the eye it stands where it is");
            eye.farClipPlane = 100f;
            beacon.Show(feet, 400.0, 1f, eye);
            Vector3 near = beacon.Root.position, from = eye.transform.position;
            Assert.Less((near - from).magnitude, 90f);
            Assert.Less(Vector3.Angle(near - from, at - from), 0.05f);
            Assert.AreEqual(size.y / (at - from).magnitude, beacon.Root.localScale.y / (near - from).magnitude, 1e-4f, "as big to the eye");

            beacon.Show(feet, 20.0, 1f);
            Assert.IsFalse(beacon.IsVisible, "near by the figure is enough");
            beacon.Show(feet, 400.0, 0f);
            Assert.IsFalse(beacon.IsVisible);
            beacon.Show(feet, 400.0, 1f);
            beacon.Hide();
            Assert.IsFalse(beacon.IsVisible);
        }

        private SkinnedMeshRenderer Skin() => _parent.GetComponentInChildren<SkinnedMeshRenderer>(true);
    }
}
