using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The skin and trail picked in Settings reach the Sasquatch and the board, and a choice the
    /// best distance has not unlocked shows as the default instead.
    /// </summary>
    [TestFixture]
    public class CosmeticsApplyTests
    {
        private GameObject _gameManagerObj;
        private GameObject _sasquatchObj;
        private GameObject _riderObj;
        private GameManager _gameManager;

        private SasquatchSkinType _savedSkin;
        private BoardTrailType _savedTrail;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // The settings are the player's own: put them back afterwards
            _savedSkin = GameSettings.SasquatchSkin;
            _savedTrail = GameSettings.BoardTrail;
            GameSettings.SasquatchSkin = SasquatchSkinType.Default;
            GameSettings.BoardTrail = BoardTrailType.None;

            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_sasquatchObj != null) Object.Destroy(_sasquatchObj);
            if (_riderObj != null) Object.Destroy(_riderObj);
            if (_gameManagerObj != null) Object.Destroy(_gameManagerObj);
            yield return null;

            GameSettings.SasquatchSkin = _savedSkin;
            GameSettings.BoardTrail = _savedTrail;
        }

        private SasquatchSkinManager CreateSasquatch()
        {
            _sasquatchObj = new GameObject("Sasquatch");
            _sasquatchObj.AddComponent<SasquatchAnimator>();
            return _sasquatchObj.AddComponent<SasquatchSkinManager>();
        }

        private Color FurColor()
        {
            Transform torso = _sasquatchObj.transform.Find("SasquatchModel/Torso");
            Assert.IsNotNull(torso, "the animated body should have been built");
            return torso.GetComponent<Renderer>().sharedMaterial.color;
        }

        private static void AssertSameColor(CosmeticColor expected, Color actual, string what)
        {
            Assert.AreEqual(expected.R, actual.r, 0.01f, what + " (red)");
            Assert.AreEqual(expected.G, actual.g, 0.01f, what + " (green)");
            Assert.AreEqual(expected.B, actual.b, 0.01f, what + " (blue)");
        }

        [UnityTest]
        public IEnumerator AnUnlockedSkin_RecoloursTheFur_AndTheOriginalComesBack()
        {
            _gameManager.Progress.BestDistance = 31f;
            SasquatchSkinManager skins = CreateSasquatch();
            yield return null;

            Assert.AreEqual(SasquatchSkinType.Default, skins.CurrentSkin);
            Color original = FurColor();

            GameSettings.SasquatchSkin = SasquatchSkinType.Golden;
            Assert.AreEqual(SasquatchSkinType.Golden, skins.CurrentSkin);
            AssertSameColor(Cosmetics.Skin(SasquatchSkinType.Golden).Fur, FurColor(), "golden fur");

            GameSettings.SasquatchSkin = SasquatchSkinType.ClassicYeti;
            Assert.AreEqual(SasquatchSkinType.ClassicYeti, skins.CurrentSkin);
            AssertSameColor(Cosmetics.Skin(SasquatchSkinType.ClassicYeti).Fur, FurColor(), "yeti fur");

            GameSettings.SasquatchSkin = SasquatchSkinType.Default;
            Assert.AreEqual(SasquatchSkinType.Default, skins.CurrentSkin);
            Assert.AreEqual(original, FurColor(), "the original fur should be back");
        }

        [UnityTest]
        public IEnumerator ALockedSkin_IsNotWorn()
        {
            _gameManager.Progress.BestDistance = 3f;
            SasquatchSkinManager skins = CreateSasquatch();
            yield return null;

            Color original = FurColor();

            GameSettings.SasquatchSkin = SasquatchSkinType.Abominable;
            Assert.AreEqual(SasquatchSkinType.Default, skins.CurrentSkin);
            Assert.AreEqual(original, FurColor());

            // Riding far enough is what makes the saved choice show: the next time it appears
            _gameManager.Progress.BestDistance = 6f;
            _sasquatchObj.SetActive(false);
            _sasquatchObj.SetActive(true);
            Assert.AreEqual(SasquatchSkinType.Abominable, skins.CurrentSkin);
            AssertSameColor(Cosmetics.Skin(SasquatchSkinType.Abominable).Fur, FurColor(), "abominable fur");
        }

        [UnityTest]
        public IEnumerator AnUnlockedTrail_IsBuilt_ButLaysNothingOutsideARun()
        {
            _gameManager.Progress.BestDistance = 26f;
            _riderObj = new GameObject("Rider");
            BoardTrail trail = _riderObj.AddComponent<BoardTrail>();
            yield return null;

            Assert.AreEqual(BoardTrailType.None, trail.CurrentTrail);
            Assert.AreEqual(0, _riderObj.GetComponentsInChildren<TrailRenderer>(true).Length, "no trail, no ribbons");

            GameSettings.BoardTrail = BoardTrailType.Lightning;
            Assert.AreEqual(BoardTrailType.Lightning, trail.CurrentTrail);

            TrailRenderer[] ribbons = _riderObj.GetComponentsInChildren<TrailRenderer>(true);
            Assert.AreEqual(2, ribbons.Length);
            yield return null;
            yield return null;

            // On the title screen the board leaves nothing
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            foreach (TrailRenderer ribbon in ribbons)
            {
                Assert.IsFalse(ribbon.emitting);
                Assert.AreEqual(Cosmetics.Trail(BoardTrailType.Lightning).Width, ribbon.widthMultiplier, 0.0001f);
                Assert.AreEqual(Cosmetics.Trail(BoardTrailType.Lightning).Seconds, ribbon.time, 0.0001f);
            }

            GameSettings.BoardTrail = BoardTrailType.None;
            Assert.AreEqual(BoardTrailType.None, trail.CurrentTrail);
        }

        [UnityTest]
        public IEnumerator ALockedTrail_IsNotShown()
        {
            _gameManager.Progress.BestDistance = 14f;
            _riderObj = new GameObject("Rider");
            BoardTrail trail = _riderObj.AddComponent<BoardTrail>();
            yield return null;

            GameSettings.BoardTrail = BoardTrailType.Fire;
            Assert.AreEqual(BoardTrailType.None, trail.CurrentTrail);
            Assert.AreEqual(0, _riderObj.GetComponentsInChildren<TrailRenderer>(true).Length);

            // A run that unlocked it: the saved choice shows from the next run start
            _gameManager.Progress.BestDistance = 15f;
            trail.Refresh();
            Assert.AreEqual(BoardTrailType.Fire, trail.CurrentTrail);
        }
    }
}
