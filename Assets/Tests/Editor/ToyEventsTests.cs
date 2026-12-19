using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using Shredsquatch.Toys;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The toy-box events: every listener hears each event even when one before it throws, a
    /// listener that unsubscribed hears no more, and raising them makes no garbage (on WebGL a
    /// collection stalls the frame, and in a pellet burst a shot lands every 0.16 s).
    /// </summary>
    [TestFixture]
    public class ToyEventsTests
    {
        private int _first;
        private int _second;
        private int _shouts;
        private ShotLanded _heard;
        private GameObject _speaker;

        [SetUp]
        public void SetUp()
        {
            _first = 0;
            _second = 0;
            _shouts = 0;
            _heard = default;
        }

        [TearDown]
        public void TearDown()
        {
            ToyEvents.ShotLandedAt -= First;
            ToyEvents.ShotLandedAt -= Broken;
            ToyEvents.ShotLandedAt -= Second;
            ToyEvents.Shouted -= Heard;
            if (_speaker != null) Object.DestroyImmediate(_speaker);
        }

        private void First(ShotLanded shot)
        {
            _first++;
            _heard = shot;
        }

        private void Second(ShotLanded shot)
        {
            _second++;
        }

        private static void Broken(ShotLanded shot)
        {
            throw new InvalidOperationException("broken listener");
        }

        private void Heard(ShoutInfo shout)
        {
            _shouts++;
        }

        [Test]
        public void EveryListener_HearsTheShot_EvenWhenOneBeforeItThrows()
        {
            ToyEvents.ShotLandedAt += First;
            ToyEvents.ShotLandedAt += Broken;
            ToyEvents.ShotLandedAt += Second;

            LogAssert.Expect(LogType.Warning, new Regex("a listener failed: broken listener"));
            ToyEvents.ReportShot(new ShotLanded(AmmoKind.Pellet, new Vector3(1f, 2f, 3f), true, true));

            Assert.AreEqual(1, _first);
            Assert.AreEqual(1, _second, "the listener after the broken one still hears the shot");
            Assert.AreEqual(AmmoKind.Pellet, _heard.Ammo);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), _heard.Point);
            Assert.IsTrue(_heard.HitTarget);
            Assert.IsTrue(_heard.Paid);
        }

        [Test]
        public void AListenerThatUnsubscribed_HearsNoMore()
        {
            ToyEvents.ShotLandedAt += First;
            ToyEvents.ShotLandedAt += Second;
            ToyEvents.ReportShot(new ShotLanded(AmmoKind.Snowball, Vector3.zero, false));

            ToyEvents.ShotLandedAt -= First;
            ToyEvents.ReportShot(new ShotLanded(AmmoKind.Snowball, Vector3.zero, false));

            Assert.AreEqual(1, _first);
            Assert.AreEqual(2, _second);
            Assert.IsFalse(_heard.Paid, "a landing is unpaid unless the thrower says so");
        }

        [Test]
        public void RaisingTheEvents_MakesNoGarbage()
        {
            ToyEvents.ShotLandedAt += First;
            ToyEvents.ShotLandedAt += Second;
            ToyEvents.Shouted += Heard;
            _speaker = new GameObject("Speaker");
            var shot = new ShotLanded(AmmoKind.Pellet, Vector3.one, true, true);
            var shout = new ShoutInfo(_speaker.transform, "COMING THROUGH!", ShoutMood.Chatter, Color.white, 2.2f, 2f);

            // Once first (the first calls compile and set up), then count what a burst allocates
            ToyEvents.ReportShot(shot);
            ToyEvents.Shout(shout);

            Recorder garbage = Recorder.Get("GC.Alloc");
            garbage.enabled = false;
            garbage.FilterToCurrentThread();
            garbage.enabled = true;
            for (int i = 0; i < 100; i++)
            {
                ToyEvents.ReportShot(shot);
                ToyEvents.Shout(shout);
            }
            garbage.enabled = false;
            garbage.CollectFromAllThreads();

            Assert.AreEqual(0, garbage.sampleBlockCount, "allocations while raising the events");
            Assert.AreEqual(101, _first);
            Assert.AreEqual(101, _second);
            Assert.AreEqual(101, _shouts);
        }
    }
}
