using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The chase view on a rider built the way the scene builds one (camera holder at eye height,
    /// the camera under it, RiderAnimator around them): its boom pulls in in front of a solid
    /// trunk on Default but not for a trigger or the rider's own collider, and the rider's head
    /// and torso hide exactly while the camera is at the head, all the way through each glide
    /// between first person and the chase view.
    /// </summary>
    [TestFixture]
    public class ChaseViewTests
    {
        // Far from anything else in the test scene
        private static readonly Vector3 Spot = new Vector3(3000f, 900f, 0f);

        // The trunk stands this far behind the rider, across the boom; its near side is 0.3 m closer
        private const float TrunkBack = 2.5f;
        private const float TrunkRadius = 0.3f;

        private GameObject _rider;
        private Transform _eyes;
        private Transform _camera;
        private GameObject _thing;
        private bool _savedThirdPerson;
        private RiderSkinType _savedSkin;
        private float _savedTimeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 1f;

            // The settings are the player's own: put them back afterwards
            _savedThirdPerson = GameSettings.ThirdPerson;
            _savedSkin = GameSettings.RiderSkin;
            GameSettings.RiderSkin = RiderSkinType.Classic;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_thing != null) Object.Destroy(_thing);
            if (_rider != null) Object.Destroy(_rider);
            yield return null;

            GameSettings.ThirdPerson = _savedThirdPerson;
            GameSettings.RiderSkin = _savedSkin;
            Time.timeScale = _savedTimeScale;

            // With no GameManager the view locks the cursor as if riding
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private IEnumerator BuildRider(bool chaseView)
        {
            GameSettings.ThirdPerson = chaseView;

            _rider = new GameObject("Rider");
            _rider.transform.position = Spot;

            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            _eyes = holder.transform;

            var eye = new GameObject("MainCamera");
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            _camera = eye.transform;

            holder.AddComponent<FirstPersonCamera>();
            _rider.AddComponent<RiderAnimator>();

            // Start, then a couple of frames for the view to settle
            for (int i = 0; i < 3; i++) yield return null;
        }

        /// <summary>A trunk standing straight behind the rider, across the chase boom, on Default.</summary>
        private GameObject Trunk(string name, bool trigger, Transform parent)
        {
            var go = new GameObject(name);
            go.layer = 0;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = Spot + new Vector3(0f, 2f, -TrunkBack);

            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.radius = TrunkRadius;
            capsule.height = 8f;
            capsule.isTrigger = trigger;
            Physics.SyncTransforms();
            return go;
        }

        /// <summary>How far behind the rider the camera is.</summary>
        private float CameraBehind()
        {
            return Spot.z - _camera.position.z;
        }

        private IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private IEnumerator Remove(GameObject go)
        {
            Object.Destroy(go);
            yield return null;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator ChaseBoom_PullsInFrontOfATrunkOnDefault_NotForTriggersOrTheRider()
        {
            yield return BuildRider(true);
            Assert.Greater(CameraBehind(), 4f, "nothing behind the rider: the boom is at full length");

            // A coin, a target's hit volume or another rider: a trigger on Default across the boom
            _thing = Trunk("Trigger", true, null);
            yield return Frames(3);
            Assert.Greater(CameraBehind(), 4f, "a trigger does not pull the boom in");
            yield return Remove(_thing);

            // A solid collider that is part of the rider (the fallback rider is on Default)
            _thing = Trunk("RidersOwn", false, _rider.transform);
            yield return Frames(3);
            Assert.Greater(CameraBehind(), 4f, "the rider's own collider does not pull the boom in");
            yield return Remove(_thing);

            // A trunk on Default, as the birch, the dead tree and one of the pines are
            _thing = Trunk("Birch", false, null);
            yield return Frames(3);
            Assert.Less(CameraBehind(), TrunkBack - TrunkRadius, "the camera is pulled in in front of the trunk");
            Assert.Greater(CameraBehind(), 0.5f, "and is still behind the rider");
        }

        [UnityTest]
        public IEnumerator TheView_SaysWhereItIs_OnTheBoom_AndOverTheShoulder()
        {
            yield return BuildRider(true);
            FirstPersonCamera view = _eyes.GetComponent<FirstPersonCamera>();
            Assert.AreEqual(CameraBehind(), view.ChaseBehind, 0.01f);
            Assert.AreEqual(0f, view.ChaseAside, 0.01f);

            view.SetAimZoom(true);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(2.2f, view.ChaseBehind, 0.05f);
            Assert.AreEqual(0.7f, view.ChaseAside, 0.05f);
            Assert.AreEqual(_camera.position.x - Spot.x, view.ChaseAside, 0.01f);

            // Along and across the way the view looks, whichever way that is
            _rider.transform.rotation = Quaternion.Euler(0f, 70f, 0f);
            yield return Frames(20);
            Assert.AreEqual(2.2f, view.ChaseBehind, 0.05f);
            Assert.AreEqual(0.7f, view.ChaseAside, 0.05f);
        }

        [UnityTest]
        public IEnumerator HeadAndTorso_HideOnlyWhileTheCameraIsAtTheHead()
        {
            yield return BuildRider(false);

            Renderer head = Part("RiderRig/Head");
            Renderer torso = Part("RiderRig/Torso");
            AssertHidden(head, torso, true, "in first person");

            // Out to the chase view: hidden until the camera has left the head, then shown
            GameSettings.ThirdPerson = true;
            yield return FollowGlide(head, torso);
            Assert.Greater(Vector3.Distance(_camera.position, _eyes.position), 3f, "the camera rides behind");
            AssertHidden(head, torso, false, "in the chase view");

            // Back again: shown until the camera is nearly in the head
            GameSettings.ThirdPerson = false;
            yield return FollowGlide(head, torso);
            Assert.Less(Vector3.Distance(_camera.position, _eyes.position), 0.01f, "the camera is back at the eyes");
            AssertHidden(head, torso, true, "back in first person");
        }

        /// <summary>
        /// Every frame of a view glide (0.3 s) and a little after: whatever the frame rate, the head
        /// and torso are hidden while the camera is in the head and shown once it is well clear.
        /// </summary>
        private IEnumerator FollowGlide(Renderer head, Renderer torso)
        {
            float end = Time.realtimeSinceStartup + 0.8f;
            int frames = 0;
            while (frames < 5 || Time.realtimeSinceStartup < end)
            {
                yield return null;
                frames++;

                float distance = Vector3.Distance(_camera.position, _eyes.position);
                string when = "with the camera " + distance.ToString("0.00") + " m from the eyes";
                if (distance < 0.3f) AssertHidden(head, torso, true, when);
                else if (distance > 1f) AssertHidden(head, torso, false, when);
            }
        }

        private Renderer Part(string path)
        {
            Transform part = _rider.transform.Find(path);
            Assert.IsNotNull(part, path + " should have been built");
            var renderer = part.GetComponent<Renderer>();
            Assert.IsNotNull(renderer, path + " should be drawn");
            return renderer;
        }

        private static void AssertHidden(Renderer head, Renderer torso, bool hidden, string when)
        {
            ShadowCastingMode expected = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            Assert.AreEqual(expected, head.shadowCastingMode, "head " + when);
            Assert.AreEqual(expected, torso.shadowCastingMode, "torso " + when);
        }
    }
}
