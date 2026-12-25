using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// What the preview shows for each of its views: the rider or the board alone, the side that is
    /// asked for, and the player's gear even while he is the toy soldier.
    /// </summary>
    [TestFixture]
    public class RiderPreviewViewsTests
    {
        private GameObject _root;
        private RiderPreview _preview;
        private Transform _stage;
        private Camera _camera;
        private RiderSkinType _savedSkin;
        private HatStyle _savedHat;
        private JacketStyle _savedJacket;
        private GoggleStyle _savedGoggles;
        private GloveStyle _savedGloves;
        private HairStyle _savedHair;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // The settings are the player's own: put them back afterwards
            _savedSkin = GameSettings.RiderSkin;
            _savedHat = GearSettings.Hat;
            _savedJacket = GearSettings.Jacket;
            _savedGoggles = GearSettings.Goggles;
            _savedGloves = GearSettings.Gloves;
            _savedHair = GearSettings.Hair;
            GearSettings.Goggles = GoggleStyle.OutfitsOwn;
            GearSettings.Gloves = GloveStyle.OutfitsOwn;
            GearSettings.Hair = HairStyle.OutfitsOwn;
            GearSettings.Jacket = JacketStyle.Classic;
            GameSettings.RiderSkin = RiderSkinType.Classic;
            GearSettings.Hat = HatStyle.OutfitsOwn;

            _root = new GameObject("RiderPreview");
            _preview = _root.AddComponent<RiderPreview>();
            _preview.SetVisible(true);
            _stage = _root.transform.Find("RiderPreviewStage");
            Assert.IsNotNull(_stage, "the stage was built");
            _camera = _stage.Find("PreviewCamera").GetComponent<Camera>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_preview != null) _preview.SetVisible(false);
            if (_root != null) Object.Destroy(_root);
            yield return null;
            GameSettings.RiderSkin = _savedSkin;
            GearSettings.Hat = _savedHat;
            GearSettings.Jacket = _savedJacket;
            GearSettings.Goggles = _savedGoggles;
            GearSettings.Gloves = _savedGloves;
            GearSettings.Hair = _savedHair;
        }

        private bool RiderShown => _stage.Find("Turntable").gameObject.activeInHierarchy;
        private Transform Board => _stage.Find("Board");

        // Whether something is inside the picture, in front of the camera
        private void AssertInPicture(Vector3 point, string what)
        {
            Vector3 at = _camera.WorldToViewportPoint(point);
            Assert.That(at.x, Is.InRange(0f, 1f), what);
            Assert.That(at.y, Is.InRange(0f, 1f), what);
            Assert.Greater(at.z, _camera.nearClipPlane, what);
        }

        [UnityTest]
        public IEnumerator TheBikesView_PutsTheRiderOnIt_AndNoOtherDoes()
        {
            Assert.IsNull(Bike());
            _preview.Show(PreviewView.Bike, true);
            yield return null;
            Assert.IsTrue(RiderShown);
            Transform bike = Bike();
            Assert.IsNotNull(bike, "bought or not, it may be looked at");
            AssertInPicture(bike.position, "the bike");
            AssertInPicture(bike.position + 1.1f * Vector3.up, "its bars");

            _preview.Show(PreviewView.Rider, true);
            yield return null;
            Assert.IsNull(Bike());
        }

        private Transform Bike()
        {
            foreach (Transform part in _stage.GetComponentsInChildren<Transform>(false))
            {
                if (part.name.StartsWith(BikeRig.Name)) return part;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator EachView_ShowsItsOwn()
        {
            Assert.IsTrue(RiderShown);
            Assert.IsFalse(Board.gameObject.activeInHierarchy);
            Assert.AreEqual(0f, _camera.backgroundColor.a, "the rider stands on the page itself");

            foreach (PreviewView view in new[] { PreviewView.Board, PreviewView.Face })
            {
                _preview.Show(view, true);
                yield return null;
                Assert.IsFalse(RiderShown, view.ToString());
                Assert.IsTrue(Board.gameObject.activeInHierarchy, view.ToString());
                Assert.AreEqual(1f, _camera.backgroundColor.a, view.ToString());
                AssertInPicture(Board.TransformPoint(new Vector3(0f, 0f, 0.75f)), view + ": the nose");
                AssertInPicture(Board.TransformPoint(new Vector3(0f, 0f, -0.75f)), view + ": the tail");
                AssertInPicture(Board.TransformPoint(new Vector3(0.15f, 0f, 0f)), view + ": the edge");
            }

            foreach (PreviewView view in new[] { PreviewView.Feet, PreviewView.Head })
            {
                _preview.Show(view, true);
                yield return null;
                Assert.IsTrue(RiderShown, view.ToString());
                Assert.IsFalse(Board.gameObject.activeInHierarchy, view.ToString());
                Transform rig = _stage.Find("Turntable/RiderRig");
                AssertInPicture(rig.Find(view == PreviewView.Head ? "Socket_Head" : "Socket_FootLeft").position, view.ToString());
            }

            _preview.Show(PreviewView.Clothes, true);
            yield return null;
            Assert.IsTrue(RiderShown);
            Transform dressed = _stage.Find("Turntable/RiderRig");
            foreach (string piece in new[] { "Torso", "Forearm_L", "Forearm_R", "Thigh_L", "Shin_R", "Boot_L" })
            {
                AssertInPicture(dressed.Find(piece).position, "the clothes: " + piece);
            }

            _preview.Show(PreviewView.Rider, true);
            yield return null;
            Assert.IsTrue(RiderShown);
            Assert.IsFalse(_camera.orthographic);
            Assert.AreEqual(0f, _camera.backgroundColor.a);
        }

        [UnityTest]
        public IEnumerator TheHands_AreHeldUpInFront_AndStayThere()
        {
            _preview.Show(PreviewView.Hands, true);
            Transform rig = _stage.Find("Turntable/RiderRig");
            for (int i = 0; i < 3; i++)
            {
                yield return i == 0 ? null : new WaitForSecondsRealtime(0.8f);
                Vector3 left = rig.Find("Socket_HandLeft").position, right = rig.Find("Socket_HandRight").position;
                AssertInPicture(left, "his left hand");
                AssertInPicture(right, "his right hand");
                Assert.Greater(Vector3.Distance(left, right), 0.15f, "side by side");

                // Nothing of him is before them
                float hands = _camera.WorldToViewportPoint(left).z;
                Assert.Less(hands, _camera.WorldToViewportPoint(rig.Find("Torso").position).z);
                Assert.Less(hands, _camera.WorldToViewportPoint(rig.Find("Head").position).z);
            }

            GearSettings.Gloves = GloveStyle.Gauntlets;
            Assert.IsFalse(rig.Find("Glove_L").GetComponent<Renderer>().enabled, "another pair is on at once");
        }

        [UnityTest]
        public IEnumerator TheFace_IsSeenFromInFront_AndStaysThere()
        {
            _preview.Show(PreviewView.Skin, true);
            Transform head = _stage.Find("Turntable/RiderRig/Socket_Head");
            for (int i = 0; i < 3; i++)
            {
                yield return i == 0 ? null : new WaitForSecondsRealtime(0.8f);
                AssertInPicture(head.position + 0.12f * Vector3.up, "his forehead");
                AssertInPicture(head.position + 0.12f * Vector3.down, "his chin");
                Vector3 nose = head.position + 0.125f * head.forward;
                AssertInPicture(nose, "his nose");
                Assert.Less(_camera.WorldToViewportPoint(nose).z, _camera.WorldToViewportPoint(head.position).z, "he looks this way");
            }
            Assert.IsTrue(Wears(head, GearSurface.Skin), "in the tone being chosen");
        }

        [UnityTest]
        public IEnumerator TheHairsView_HasRoomForLongHair()
        {
            _preview.Show(PreviewView.Hair, true);
            GearSettings.Hair = HairStyle.Long;
            yield return null;
            Vector3 head = _stage.Find("Turntable/RiderRig/Socket_Head").position;
            AssertInPicture(head + 0.25f * Vector3.up, "the top of a hat");
            AssertInPicture(head + 0.45f * Vector3.down, "the ends of the hair");
        }

        [UnityTest]
        public IEnumerator TheBoard_ComesRoundToTheSideAskedFor()
        {
            _preview.Show(PreviewView.Board, true);
            yield return null;
            Vector3 toCamera = (_camera.transform.position - Board.position).normalized;
            Assert.Greater(Vector3.Dot(Board.up, toCamera), 0.8f, "the top");
            Assert.Greater(Vector3.Dot(Board.forward, Vector3.up), 0.99f, "nose up");

            _preview.Show(PreviewView.Board, false);
            yield return null;
            Assert.Greater(Vector3.Dot(Board.up, toCamera), 0.5f, "it turns, it does not jump");
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.Less(Vector3.Dot(Board.up, toCamera), -0.8f, "the base");

            // Flat for a picture to be laid on it, at once and for good
            _preview.Show(PreviewView.Face, false);
            yield return null;
            Assert.Less(Vector3.Dot(Board.up, toCamera), -0.999f);
            Quaternion still = Board.rotation;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.Less(Quaternion.Angle(still, Board.rotation), 0.01f);
        }

        [UnityTest]
        public IEnumerator TheToySoldier_MakesWayForTheGear()
        {
            GameSettings.RiderSkin = RiderSkinType.ToySoldier;
            _preview.Show(PreviewView.Feet, true);
            yield return null;
            Transform deck = _stage.Find("Turntable/RiderRig/Snowboard/Socket_Board");
            Assert.IsTrue(Wears(deck, GearSurface.Bindings), "the bindings that are being chosen");

            _preview.Show(PreviewView.Rider, true);
            yield return null;
            Assert.IsFalse(Wears(deck, GearSurface.Bindings), "and he himself again");
        }

        [UnityTest]
        public IEnumerator AHatChosen_IsOnAtOnce()
        {
            _preview.Show(PreviewView.Head, true);
            GearSettings.Hat = HatStyle.Bobble;
            Assert.IsTrue(Wears(_stage.Find("Turntable/RiderRig/Socket_Head"), GearSurface.Hat));
            yield return null;
        }

        [UnityTest]
        public IEnumerator AJacketChosen_IsOnAtOnce_WhateverTheOutfit()
        {
            GameSettings.RiderSkin = RiderSkinType.ToySoldier;
            _preview.Show(PreviewView.Clothes, true);
            yield return null;
            var torso = _stage.Find("Turntable/RiderRig/Torso").GetComponent<MeshFilter>();
            Mesh plain = torso.sharedMesh;
            Assert.AreSame(GearLook.For(GearSurface.Jacket), torso.GetComponent<Renderer>().sharedMaterial, "the outfit that wears them");
            GearSettings.Jacket = JacketStyle.Puffer;
            Assert.AreNotSame(plain, torso.sharedMesh);

            _preview.Show(PreviewView.Rider, true);
            yield return null;
            Assert.AreSame(plain, torso.sharedMesh, "and he himself again");
        }

        private static bool Wears(Transform under, GearSurface surface)
        {
            foreach (Renderer renderer in under.GetComponentsInChildren<Renderer>(false))
            {
                if (renderer.sharedMaterial == GearLook.For(surface)) return true;
            }
            return false;
        }
    }
}
