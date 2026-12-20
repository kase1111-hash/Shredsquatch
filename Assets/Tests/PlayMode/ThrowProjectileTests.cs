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
    /// A throw in the real physics scene: a snowball thrown at a target flies there, the target
    /// hears about it exactly once, and the landing is reported once as a hit. A target moved by
    /// its transform, as the riders and the Sasquatch are, is met where it is, not where the
    /// last physics step left it.
    /// </summary>
    [TestFixture]
    public class ThrowProjectileTests
    {
        /// <summary>A target that only counts what reaches it.</summary>
        public sealed class CountingTarget : MonoBehaviour, IShotTarget
        {
            public int Hits;
            public ShotInfo Last;

            /// <summary>
            /// When set it stands in for a rider moved by its transform: each Update (before the
            /// thrower's) puts it Here, and LateUpdate takes it back Away, so every physics step
            /// finds it away and only a query that brings the physics scene up to date meets it.
            /// </summary>
            public bool Flits;
            public Vector3 Here;
            public Vector3 Away;

            private void Update()
            {
                if (Flits) transform.position = Here;
            }

            private void LateUpdate()
            {
                if (Flits) transform.position = Away;
            }

            public bool OnShot(ShotInfo shot)
            {
                Hits++;
                Last = shot;
                return true;
            }
        }

        private GameObject _rider;
        private GameObject _target;
        private RiderSkinType _savedSkin;
        private float _savedTimeScale;
        private int _landings;
        private bool _landedOnTarget;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 1f;

            _savedSkin = GameSettings.RiderSkin;
            GameSettings.RiderSkin = RiderSkinType.Classic;     // the classic outfit throws snowballs

            _landings = 0;
            _landedOnTarget = false;
            ToyEvents.ShotLandedAt += CountLanding;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ToyEvents.ShotLandedAt -= CountLanding;
            if (_rider != null) Object.Destroy(_rider);
            if (_target != null) Object.Destroy(_target);

            GameSettings.RiderSkin = _savedSkin;
            Time.timeScale = _savedTimeScale;
            yield return null;
        }

        private void CountLanding(ShotLanded landed)
        {
            _landings++;
            _landedOnTarget |= landed.HitTarget;
        }

        [UnityTest]
        public IEnumerator Snowball_ThrownAtTarget_CallsOnShotOnce()
        {
            // High above anything else in the scene
            var start = new Vector3(0f, 500f, 0f);
            _rider = new GameObject("Rider");
            _rider.transform.position = start;
            var thrower = _rider.AddComponent<ProjectileThrower>();

            // A board 14 m down the slope at hand height, its near face at z + 13.75
            _target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _target.name = "Target";
            _target.transform.position = start + new Vector3(0f, 1.4f, 14f);
            _target.transform.localScale = new Vector3(2f, 2f, 0.5f);
            var target = _target.AddComponent<CountingTarget>();
            Physics.SyncTransforms();

            yield return null;      // the thrower dresses its pool in Start

            Assert.IsFalse(thrower.UsesPellets, "the classic outfit throws snowballs");
            Assert.IsTrue(thrower.ThrowAt(_target.transform.position), "the throw left the hand");

            float deadline = Time.time + 2f;
            while (target.Hits == 0 && Time.time < deadline) yield return null;

            // Long enough for a second call or report to turn up if there were going to be one
            float settle = Time.time + 0.5f;
            while (Time.time < settle) yield return null;

            Assert.AreEqual(1, target.Hits, "OnShot calls");
            Assert.AreEqual(AmmoKind.Snowball, target.Last.Ammo);
            Assert.Less(Mathf.Abs(target.Last.Point.z - (start.z + 13.75f)), 0.3f, "it struck the near face");
            Assert.Greater(target.Last.Direction.z, 0.9f, "it was travelling at the target");
            Assert.Greater(target.Last.Speed, 30f, "it arrived at throwing speed");
            Assert.AreEqual(1, _landings, "landings reported");
            Assert.IsTrue(_landedOnTarget, "the landing was reported as a hit");
        }

        [UnityTest]
        public IEnumerator Snowball_MeetsAMovingTarget_WhereItIs_NotWhereTheLastPhysicsStepLeftIt()
        {
            var start = new Vector3(0f, 500f, 0f);
            _rider = new GameObject("Rider");
            _rider.transform.position = start;
            var thrower = _rider.AddComponent<ProjectileThrower>();

            // A board 14 m down the slope whenever the thrower looks, and 6 m off to the side
            // whenever the physics scene catches up by itself (its auto-sync is off)
            _target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _target.name = "Target";
            _target.transform.localScale = new Vector3(2f, 2f, 0.5f);
            var target = _target.AddComponent<CountingTarget>();
            target.Here = start + new Vector3(0f, 1.4f, 14f);
            target.Away = start + new Vector3(6f, 1.4f, 14f);
            _target.transform.position = target.Away;
            Physics.SyncTransforms();
            target.Flits = true;

            yield return null;      // the thrower dresses its pool in Start; the board is Here now

            Assert.IsTrue(thrower.ThrowAt(target.Here), "the throw left the hand");

            float deadline = Time.time + 2f;
            while (target.Hits == 0 && Time.time < deadline) yield return null;

            // Long enough for a second strike to turn up while the board keeps flitting
            float settle = Time.time + 0.5f;
            while (Time.time < settle) yield return null;

            Assert.AreEqual(1, target.Hits, "the throw met the board where it was when the throw got there");
            Assert.Less(Mathf.Abs(target.Last.Point.x - target.Here.x), 1.1f, "on the board as it stood, not 6 m off");
            Assert.Less(Mathf.Abs(target.Last.Point.z - (target.Here.z - 0.25f)), 0.3f, "on its near face");
        }
    }
}
