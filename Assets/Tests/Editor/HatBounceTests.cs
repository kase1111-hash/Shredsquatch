using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using UnityEngine;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The hat's pom-pom and braids as they are really moved: children of a head that rides about.</summary>
    [TestFixture]
    public class HatBounceTests
    {
        private GameObject _head;
        private Transform _pom, _ties;
        private Vector3 _pomRest;
        private HatBounce _bounce;

        [SetUp]
        public void SetUp()
        {
            _head = new GameObject("Head");
            _pom = new GameObject("Pom").transform;
            _ties = new GameObject("Ties").transform;
            _pom.SetParent(_head.transform, false);
            _ties.SetParent(_head.transform, false);
            Vec3 pom = HatArt.PomAnchor(HatStyle.EarFlap), ties = HatArt.TiesAnchor(HatStyle.EarFlap);
            _pomRest = new Vector3(pom.X, pom.Y, pom.Z);
            _pom.localPosition = _pomRest;
            _ties.localPosition = new Vector3(ties.X, ties.Y, ties.Z);
            _bounce = new HatBounce(_pom, _ties);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_head);
        }

        private void Ride(int frames, Vector3 velocity)
        {
            for (int i = 0; i < frames; i++)
            {
                _head.transform.position += velocity / 60f;
                _bounce.Step(_head.transform, 1f / 60f);
            }
        }

        [Test]
        public void Landing_PressesThePomDownThenThrowsItUp()
        {
            Ride(30, new Vector3(0f, -6f, 12f));
            float lowest = 0f, highest = 0f;
            for (int i = 0; i < 40; i++)
            {
                Ride(1, new Vector3(0f, 0f, 12f));
                float off = _pom.localPosition.y - _pomRest.y;
                lowest = Mathf.Min(lowest, off);
                highest = Mathf.Max(highest, off);
            }
            Assert.Less(lowest, -0.006f);
            Assert.Greater(highest, 0.008f);
        }

        [Test]
        public void ATurn_SwingsThePomToTheOutside()
        {
            Ride(30, new Vector3(0f, 0f, 12f));
            Ride(6, new Vector3(4f, 0f, 11f));      // off to the right, so the ball is left behind on the left
            Assert.Less(_pom.localPosition.x, -0.01f);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, _pom.localRotation), 4f);

            // With the head turned about, left in the world is the head's right
            _bounce.Reset();
            _head.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Ride(30, new Vector3(0f, 0f, 12f));
            Ride(6, new Vector3(4f, 0f, 11f));
            Assert.Greater(_pom.localPosition.x, 0.01f);
        }

        [Test]
        public void Braids_StreamBackWithSpeedAndHangDownWhenTheHeadIsTipped()
        {
            Ride(120, new Vector3(0f, 0f, 20f));
            Vector3 end = _ties.localRotation * Vector3.down;
            Assert.Less(end.z, -0.4f, "behind the head");

            _bounce.Reset();
            _head.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            Ride(60, Vector3.zero);
            Assert.Less(Vector3.Angle(_ties.rotation * Vector3.down, Vector3.down), 2f);
        }

        [Test]
        public void NoTimeAndAWorldShift_MoveNothing()
        {
            Ride(60, new Vector3(0f, 0f, 10f));
            Vector3 before = _pom.localPosition;
            _head.transform.position += new Vector3(1f, 2f, 3f);
            _bounce.Step(_head.transform, 0f);
            Assert.AreEqual(before, _pom.localPosition);
            _head.transform.position -= new Vector3(1f, 2f, 3f);

            _head.transform.position -= new Vector3(0f, 0f, 1024f);
            Ride(1, new Vector3(0f, 0f, 10f));
            Assert.Less((_pom.localPosition - before).magnitude, 0.004f);
        }

        [Test]
        public void Kick_CanBeSeen_AndResetPutsAllBack()
        {
            Ride(5, Vector3.zero);
            _bounce.Kick(1f);
            Ride(5, Vector3.zero);
            Assert.Greater((_pom.localPosition - _pomRest).magnitude, 0.01f);

            _bounce.Reset();
            Assert.AreEqual(_pomRest, _pom.localPosition);
            Assert.AreEqual(Vector3.one, _pom.localScale);
            Assert.AreEqual(Quaternion.identity, _pom.localRotation);
            Assert.AreEqual(Quaternion.identity, _ties.localRotation);
        }

        [Test]
        public void PutDownAFewMetresOff_NothingSwings_OnceReset()
        {
            Ride(60, new Vector3(0f, 0f, 10f));
            _head.transform.position += new Vector3(3f, 0f, 2f);
            _bounce.Reset();
            Ride(1, Vector3.zero);
            Assert.Less((_pom.localPosition - _pomRest).magnitude, 0.001f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, _ties.localRotation), 1f);
        }

        [Test]
        public void AHatWithNothingLoose_IsLeftAlone()
        {
            var still = new HatBounce(null, null);
            Assert.IsFalse(still.Any);
            still.Kick(2f);
            still.Step(_head.transform, 1f / 60f);
            still.Reset();
            Assert.IsTrue(_bounce.Any);
        }
    }
}
