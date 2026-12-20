using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Throwing;
using Shredsquatch.Toys;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A landed shot says whether the target it hit paid points, so the crosshair's hit marker
    /// takes its colour from that target, never from something else that paid in the same frame
    /// (a prop the rider rode through, another shot).
    /// </summary>
    [TestFixture]
    public class ShotPaidTests
    {
        /// <summary>
        /// A target that reacts to a hit and pays points as it does (Pays: like the props and a
        /// stunned Sasquatch) or does not (like a rider who is hit). Every frame, before the
        /// thrower moves its shots, something else pays too, the way a prop the rider rides
        /// through does.
        /// </summary>
        [DefaultExecutionOrder(-1000)]
        public sealed class Target : MonoBehaviour, IShotTarget
        {
            public bool Pays;
            public int OtherPaidFrame = -1;

            public bool OnShot(ShotInfo shot)
            {
                if (!Pays) return true;
                GameManager game = GameManager.Instance;
                return game != null && game.ScoreTarget(ScoreTargetKind.Balloon, 10, transform.position, "POP!");
            }

            private void Update()
            {
                GameManager game = GameManager.Instance;
                if (game != null && game.ScoreTarget(ScoreTargetKind.Snowman, 50, transform.position + Vector3.right * 3f, "BONK!"))
                {
                    OtherPaidFrame = Time.frameCount;
                }
            }
        }

        private GameObject _gameManagerObj;
        private GameObject _rider;
        private GameObject _target;
        private Target _struck;
        private RiderSkinType _savedSkin;
        private float _savedTimeScale;
        private int _landings;
        private int _landingFrame;
        private ShotLanded _landed;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedTimeScale = Time.timeScale;
            _savedSkin = GameSettings.RiderSkin;
            GameSettings.RiderSkin = RiderSkinType.Classic;     // the classic outfit throws snowballs

            _gameManagerObj = new GameObject("GameManager");
            var game = _gameManagerObj.AddComponent<GameManager>();
            yield return null;
            game.StartRun(GameMode.Standard);

            _landings = 0;
            _landingFrame = -1;
            _landed = default;
            ToyEvents.ShotLandedAt += RecordLanding;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ToyEvents.ShotLandedAt -= RecordLanding;
            if (_rider != null) Object.Destroy(_rider);
            if (_target != null) Object.Destroy(_target);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);

            GameSettings.RiderSkin = _savedSkin;
            Time.timeScale = _savedTimeScale;
            yield return null;
        }

        private void RecordLanding(ShotLanded landed)
        {
            _landings++;
            _landingFrame = Time.frameCount;
            _landed = landed;
        }

        [UnityTest]
        public IEnumerator ShotAtATargetThatPays_IsReportedPaid()
        {
            yield return ThrowAtTarget(true);

            Assert.AreEqual(1, _landings, "landings reported");
            Assert.IsTrue(_landed.HitTarget, "it hit the target");
            Assert.AreEqual(_landingFrame, _struck.OtherPaidFrame, "something else paid that frame too");
            Assert.IsTrue(_landed.Paid, "the target it hit paid");
        }

        [UnityTest]
        public IEnumerator ShotAtATargetThatOnlyReacts_IsNotPaid_ThoughSomethingElsePaidThatFrame()
        {
            yield return ThrowAtTarget(false);

            Assert.AreEqual(1, _landings, "landings reported");
            Assert.IsTrue(_landed.HitTarget, "the target reacted");
            Assert.AreEqual(_landingFrame, _struck.OtherPaidFrame, "something else paid that frame");
            Assert.IsFalse(_landed.Paid, "another payout is not this shot's");
        }

        // A snowball at a board 14 m away, high above anything else in the scene
        private IEnumerator ThrowAtTarget(bool pays)
        {
            var start = new Vector3(0f, 500f, 0f);
            _rider = new GameObject("Rider");
            _rider.transform.position = start;
            var thrower = _rider.AddComponent<ProjectileThrower>();

            _target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _target.name = "Target";
            _target.transform.position = start + new Vector3(0f, 1.4f, 14f);
            _target.transform.localScale = new Vector3(2f, 2f, 0.5f);
            _struck = _target.AddComponent<Target>();
            _struck.Pays = pays;
            Physics.SyncTransforms();

            yield return null;      // the thrower dresses its pool in Start

            Assert.IsTrue(thrower.ThrowAt(_target.transform.position), "the throw left the hand");
            float deadline = Time.time + 2f;
            while (_landings == 0 && Time.time < deadline) yield return null;
        }
    }
}
