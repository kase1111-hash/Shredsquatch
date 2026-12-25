using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Throwing;
using Shredsquatch.Toys;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// What SecretCode changes: any outfit throws bananas and is back to its own when it goes off, one that
    /// lands on the mountain's snow leaves a peel and one on anything else does not, the Sasquatch loses its
    /// temper instead of its senses, and the board leaves glitter whatever was picked.
    /// </summary>
    [TestFixture]
    public class SecretThrowTests
    {
        private GameObject _gameManagerObj, _rider, _target, _beast;
        private RiderSkinType _savedSkin;
        private BoardTrailType _savedTrail;
        private int _peels;
        private Vector3 _peel;
        private int _landings;
        private bool _reacted;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            SecretCode.Set(false);
            _savedSkin = GameSettings.RiderSkin;
            _savedTrail = GameSettings.BoardTrail;
            GameSettings.RiderSkin = RiderSkinType.Classic;
            GameSettings.BoardTrail = BoardTrailType.None;
            _peels = _landings = 0;
            _reacted = false;
            ToyEvents.PeelDropped += CountPeel;
            ToyEvents.ShotLandedAt += CountLanding;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ToyEvents.PeelDropped -= CountPeel;
            ToyEvents.ShotLandedAt -= CountLanding;
            SecretCode.Set(false);
            if (_beast != null) Object.Destroy(_beast);
            if (_rider != null) Object.Destroy(_rider);
            if (_target != null) Object.Destroy(_target);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            GameSettings.RiderSkin = _savedSkin;
            GameSettings.BoardTrail = _savedTrail;
            yield return null;
        }

        private void CountPeel(Vector3 at)
        {
            _peels++;
            _peel = at;
        }

        private void CountLanding(ShotLanded landed)
        {
            _landings++;
            _reacted |= landed.HitTarget;
            Assert.AreEqual(AmmoKind.Banana, landed.Ammo);
        }

        private ProjectileThrower Thrower(Vector3 at)
        {
            _rider = new GameObject("Rider");
            _rider.transform.position = at;
            return _rider.AddComponent<ProjectileThrower>();
        }

        private IEnumerator Land()
        {
            for (float until = Time.time + 3f; _landings == 0 && Time.time < until;) yield return null;
            for (float until = Time.time + 0.2f; Time.time < until;) yield return null;
            Assert.AreEqual(1, _landings);
        }

        [UnityTest]
        public IEnumerator EveryOutfitThrowsThem_AndItsOwnAgainAfterwards()
        {
            GameSettings.RiderSkin = RiderSkinType.ToySoldier;
            ProjectileThrower thrower = Thrower(new Vector3(0f, 500f, 0f));
            yield return null;
            Assert.IsTrue(thrower.UsesPellets);
            Color plastic = thrower.AmmoColor;

            SecretCode.Set(true);
            yield return null;
            Assert.IsFalse(thrower.UsesPellets, "his rifle too");
            Assert.Greater(thrower.AmmoColor.r, 0.9f);
            Assert.Less(thrower.AmmoColor.b, 0.4f, "yellow");

            SecretCode.Set(false);
            yield return null;
            Assert.IsTrue(thrower.UsesPellets);
            Assert.AreEqual(plastic, thrower.AmmoColor);
        }

        [UnityTest]
        public IEnumerator ATargetIsHitByOne_AsByASnowball()
        {
            SecretCode.Set(true);
            var start = new Vector3(0f, 500f, 0f);
            ProjectileThrower thrower = Thrower(start);
            _target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _target.transform.position = start + new Vector3(0f, 1.4f, 14f);
            _target.transform.localScale = new Vector3(2f, 2f, 0.5f);
            var target = _target.AddComponent<ThrowProjectileTests.CountingTarget>();
            Physics.SyncTransforms();
            yield return null;

            Assert.IsTrue(thrower.ThrowAt(_target.transform.position));
            yield return Land();
            Assert.AreEqual(1, target.Hits);
            Assert.AreEqual(AmmoKind.Banana, target.Last.Ammo);
            Assert.IsTrue(_reacted);
            Assert.AreEqual(0, _peels);
        }

        [UnityTest]
        public IEnumerator OnTheMountainsSnow_ItLeavesAPeel_OnAnythingElseNone([Values(true, false)] bool snow)
        {
            SecretCode.Set(true);
            var start = new Vector3(0f, 500f, 0f);
            ProjectileThrower thrower = Thrower(start);
            _target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _target.transform.position = start + new Vector3(0f, -0.5f, 12f);
            _target.transform.localScale = new Vector3(20f, 1f, 40f);
            if (snow) _target.AddComponent<TerrainChunk>();
            Physics.SyncTransforms();
            yield return null;

            Assert.IsTrue(thrower.ThrowAt(start + new Vector3(0f, 0f, 10f)));
            yield return Land();
            Assert.IsFalse(_reacted);
            Assert.AreEqual(snow ? 1 : 0, _peels);
            if (snow) Assert.AreEqual(500f, _peel.y, 0.1f, "on the snow");
        }

        [UnityTest]
        public IEnumerator TheSasquatch_IsAngry_NotDazed_AndForgetsItWithTheRun()
        {
            _gameManagerObj = new GameObject("GameManager");
            var game = _gameManagerObj.AddComponent<GameManager>();
            _rider = new GameObject("Player") { tag = "Player" };
            var body = _rider.AddComponent<CharacterController>();
            _rider.AddComponent<PlayerInput>();
            _rider.AddComponent<SnowboardPhysics>();
            _beast = new GameObject("Sasquatch");
            var beast = _beast.AddComponent<SasquatchAI>();
            beast.SetPlayerReference(_rider.transform);
            yield return null;
            game.SetPlayerReference(_rider.transform);
            Assert.IsFalse(beast.Anger(), "nobody there to be angry");

            game.StartRun(GameMode.Standard);
            yield return null;
            body.enabled = false;
            _rider.transform.position += new Vector3(0f, 0f, (Constants.Sasquatch.SpawnDistance + 0.2f) * 1000f);
            body.enabled = true;
            yield return null;
            yield return null;
            Assert.IsTrue(beast.IsActive);
            Assert.IsFalse(beast.IsAngry);
            yield return null;
            float calm = beast.ChasePace;

            int roars = 0;
            beast.OnAngered += () => roars++;
            Assert.IsTrue(beast.Anger());
            Assert.IsTrue(beast.Anger(), "every one of them counts");
            Assert.AreEqual(1, roars, "one roar for the two");
            Assert.IsTrue(beast.IsAngry);
            Assert.IsFalse(beast.IsStunned);
            yield return null;
            Assert.GreaterOrEqual(beast.ChasePace, calm - 0.5f, "never slower for it");
            Assert.LessOrEqual(beast.ChasePace, ChaseRules.MaxPace);

            // Dazed by something else it can be angered all the same
            Assert.IsTrue(beast.Stun(1f));
            Assert.IsTrue(beast.Anger());
            Assert.IsTrue(beast.IsAngry && beast.IsStunned);

            game.ReturnToMenu();
            yield return null;
            Assert.IsFalse(beast.IsAngry);
        }

        [UnityTest]
        public IEnumerator TheBoardLeavesGlitter_AndThePickedTrailComesBack()
        {
            _rider = new GameObject("Rider");
            var trail = _rider.AddComponent<BoardTrail>();
            yield return null;
            Assert.AreEqual(BoardTrailType.None, trail.CurrentTrail);

            SecretCode.Set(true);
            Assert.AreEqual(GlitterTrail.Type, trail.CurrentTrail);
            Assert.IsNotNull(trail.Fx);
            Assert.AreEqual(BoardTrailType.None, GameSettings.BoardTrail, "the setting is left alone");
            yield return null;

            SecretCode.Set(false);
            Assert.AreEqual(BoardTrailType.None, trail.CurrentTrail);
        }
    }
}
