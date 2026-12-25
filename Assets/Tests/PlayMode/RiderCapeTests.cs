using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The cape on a body that really moves: it streams out behind, hangs again when he stops, lies still
    /// where he is put down, and makes room for the gold skis; and a whole rider gets one with the outfit.
    /// </summary>
    [TestFixture]
    public class RiderCapeTests
    {
        private static readonly Vector3 Spot = new Vector3(-3000f, 1100f, 0f);
        private const string CapePath = "Socket_Torso/" + RiderCape.Name;
        private const float Dt = 1f / 60f;

        private GameObject _root;
        private bool _savedThirdPerson;
        private RiderSkinType _savedSkin;

        [SetUp]
        public void SetUp()
        {
            _savedThirdPerson = GameSettings.ThirdPerson;
            _savedSkin = GameSettings.RiderSkin;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_root != null) Object.Destroy(_root);
            yield return null;
            GameSettings.ThirdPerson = _savedThirdPerson;
            GameSettings.RiderSkin = _savedSkin;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        [UnityTest]
        public IEnumerator ItStreamsBehind_HangsAgain_AndMakesRoomForTheSkis()
        {
            _root = new GameObject("RiderRig");
            _root.transform.position = Spot;
            Transform rig = _root.transform;
            Transform board = ProceduralRig.CreatePart("Snowboard", PrimitiveType.Cube, rig, null);
            var outfit = new RiderOutfit(new RiderBody(rig, board, null), null, false);
            outfit.Wear(RiderLook.Scrooge, ArtColor.Black, ArtColor.Black);
            Transform cape = rig.Find(CapePath);
            Assert.IsNotNull(cape);
            Transform last = cape.Find("Joint" + (CapeArt.Joints - 1));
            Transform torso = rig.Find("Socket_Torso");

            Move(outfit, Vector3.zero, 2f);
            float still = Behind(torso, last);
            yield return null;

            Move(outfit, torso.forward * 20f, 2f);
            Assert.Less(Behind(torso, last), still - 0.2f, "out behind him at 72 km/h");
            Move(outfit, Vector3.zero, 3f);
            Assert.AreEqual(still, Behind(torso, last), 0.05f, "and down again");

            // Put down elsewhere: no wind from that
            _root.transform.position += torso.forward * 500f;
            Move(outfit, Vector3.zero, 0.1f);
            Assert.AreEqual(still, Behind(torso, last), 0.05f);

            outfit.ShowGoldSkis(true);
            Assert.IsFalse(cape.gameObject.activeSelf, "folded away");
            outfit.ShowGoldSkis(false);
            Assert.IsTrue(cape.gameObject.activeSelf);

            outfit.Wear(RiderLook.Classic, ArtColor.Black, ArtColor.Black);
            yield return null;
            Assert.IsNull(rig.Find(CapePath));
        }

        [UnityTest]
        public IEnumerator ARider_PutsItOnWithTheOutfit()
        {
            GameSettings.ThirdPerson = true;
            GameSettings.RiderSkin = RiderSkinType.Scrooge;
            _root = new GameObject("Rider");
            _root.transform.position = Spot;
            _root.AddComponent<RiderAnimator>();
            for (int i = 0; i < 5; i++) yield return null;

            Transform cape = _root.transform.Find("RiderRig/" + CapePath);
            Assert.IsNotNull(cape);
            foreach (Transform joint in cape.GetComponentsInChildren<Transform>(true))
            {
                Vector3 at = joint.position - _root.transform.position;
                Assert.IsFalse(float.IsNaN(at.x + at.y + at.z), joint.name);
                Assert.Less(at.magnitude, 3f, joint.name);
            }
        }

        private void Move(RiderOutfit outfit, Vector3 speed, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                _root.transform.position += speed * Dt;
                outfit.StepHat(Dt);
            }
        }

        // How far ahead of the hips the last joint is: less than nothing behind him
        private static float Behind(Transform torso, Transform joint) => torso.InverseTransformPoint(joint.position).z;
    }
}
