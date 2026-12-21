using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Procedural;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The gold skis on the rider's back: crossed on the torso while the run holds them, only
    /// their shadow in first person, kept through a change of outfit and laid over its back gear,
    /// and gone once the run loses them. Once on a bare body and outfit, and once on a rider
    /// built the way the scene builds one, where RiderAnimator listens to PowerupManager.
    /// </summary>
    [TestFixture]
    public class RiderGoldSkisTests
    {
        // Far from anything else in the test scene
        private static readonly Vector3 Spot = new Vector3(-3000f, 900f, 0f);

        private const string SkisPath = "Socket_Torso/" + RiderOutfit.GoldSkisName;

        private GameObject _root;
        private bool _savedThirdPerson;
        private RiderSkinType _savedSkin;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // The settings are the player's own: put them back afterwards
            _savedThirdPerson = GameSettings.ThirdPerson;
            _savedSkin = GameSettings.RiderSkin;
            GameSettings.RiderSkin = RiderSkinType.Classic;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_root != null) Object.Destroy(_root);
            yield return null;

            GameSettings.ThirdPerson = _savedThirdPerson;
            GameSettings.RiderSkin = _savedSkin;

            // With no GameManager the view locks the cursor as if riding
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        [UnityTest]
        public IEnumerator Outfit_WearsTheSkisOnTheBack_ThroughAChangeOfOutfit_UntilTheyAreTakenOff()
        {
            _root = new GameObject("RiderRig");
            _root.transform.position = Spot;
            Transform rig = _root.transform;
            Transform board = ProceduralRig.CreatePart("Snowboard", PrimitiveType.Cube, rig, null);
            var body = new RiderBody(rig, board, null);
            var outfit = new RiderOutfit(body, null, false);

            // Won before anything is worn: kept for the first outfit
            outfit.ShowGoldSkis(true);
            Assert.IsFalse(outfit.GoldSkisShown, "nothing worn yet");
            Assert.IsNull(rig.Find(SkisPath));

            outfit.Wear(RiderLook.Classic, ArtColor.Black, ArtColor.Black);
            Assert.IsTrue(outfit.GoldSkisShown, "the first outfit wears them");
            float classicBack = AssertOnTheBack(rig, ShadowCastingMode.On, "classic, chase view");

            // First person: only their shadow, like everything else on the torso
            outfit.SetFirstPerson(true);
            AssertOnTheBack(rig, ShadowCastingMode.ShadowsOnly, "classic, first person");
            outfit.SetFirstPerson(false);
            AssertOnTheBack(rig, ShadowCastingMode.On, "classic, chase view again");

            // A new outfit: the skis go back on, over the hiker's pack
            outfit.Wear(RiderLook.LostHiker, ArtColor.Black, ArtColor.Black);
            yield return null;
            Assert.IsTrue(outfit.GoldSkisShown, "the new outfit wears them too");
            float hikerBack = AssertOnTheBack(rig, ShadowCastingMode.On, "hiker");
            Assert.Less(hikerBack, classicBack - 0.1f, "laid over the pack, further back than on the jacket");

            // Taken off: hidden at once, gone by the next frame, and not put back by a new outfit
            outfit.ShowGoldSkis(false);
            Assert.IsFalse(outfit.GoldSkisShown);
            Transform leaving = rig.Find(SkisPath);
            Assert.IsTrue(leaving == null || !leaving.gameObject.activeSelf, "hidden at once");
            yield return null;
            Assert.IsNull(rig.Find(SkisPath), "gone");

            outfit.Wear(RiderLook.Classic, ArtColor.Black, ArtColor.Black);
            Assert.IsFalse(outfit.GoldSkisShown);
            Assert.IsNull(rig.Find(SkisPath));
        }

        [UnityTest]
        public IEnumerator Rider_WearsTheSkisWhileTheRunHoldsThem()
        {
            GameSettings.ThirdPerson = false;

            _root = new GameObject("Rider");
            _root.transform.position = Spot;
            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_root.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera");
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            holder.AddComponent<FirstPersonCamera>();

            var powerups = _root.AddComponent<PowerupManager>();
            _root.AddComponent<RiderAnimator>();

            // Start, then a couple of frames for the view to settle
            for (int i = 0; i < 3; i++) yield return null;

            Transform rig = _root.transform.Find("RiderRig");
            Assert.IsNotNull(rig, "the rider's rig is built");
            Assert.IsNull(rig.Find(SkisPath), "no skis before the run wins them");

            Raise(powerups, true);
            yield return null;
            AssertOnTheBack(rig, ShadowCastingMode.ShadowsOnly, "first person");

            Raise(powerups, false);
            yield return null;
            Assert.IsNull(rig.Find(SkisPath), "the run lost them");
        }

        /// <summary>
        /// The skis are on the torso socket with their two parts drawn, every part behind the plain
        /// back. Returns how far forward the front of the gold reaches (torso socket z, metres).
        /// </summary>
        private static float AssertOnTheBack(Transform rig, ShadowCastingMode mode, string when)
        {
            Transform skis = rig.Find(SkisPath);
            Assert.IsNotNull(skis, "the skis are worn: " + when);
            Assert.IsTrue(skis.gameObject.activeInHierarchy, "and shown: " + when);

            float front = float.NegativeInfinity;
            foreach (string name in new[] { "Gold", "Binding" })
            {
                Transform part = skis.Find(name);
                Assert.IsNotNull(part, name + ": " + when);
                var renderer = part.GetComponent<MeshRenderer>();
                var filter = part.GetComponent<MeshFilter>();
                Assert.IsNotNull(renderer, name + " is drawn: " + when);
                Assert.IsTrue(renderer.enabled, name + " is drawn: " + when);
                Assert.AreEqual(mode, renderer.shadowCastingMode, name + ": " + when);

                Bounds bounds = filter.sharedMesh.bounds;
                Assert.Less(bounds.max.z, -RiderBodyArt.TorsoBackDepth, name + " lies behind the back: " + when);
                if (name == "Gold") front = bounds.max.z;
            }
            return front;
        }

        // PowerupManager raises OnGoldSkis when the run wins the skis or loses them (workstream D's
        // AwardGoldSkis and run reset). Raised directly here, so this needs nothing else of the run.
        private static void Raise(PowerupManager powerups, bool has)
        {
            FieldInfo field = typeof(PowerupManager).GetField("OnGoldSkis", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "OnGoldSkis is a field-like event");
            var handlers = field.GetValue(powerups) as System.Action<bool>;
            Assert.IsNotNull(handlers, "the rider listens to OnGoldSkis");
            handlers(has);
        }
    }
}
