using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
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

        private Material Fur()
        {
            Transform torso = _sasquatchObj.transform.Find("SasquatchModel/Torso");
            Assert.IsNotNull(torso, "the animated body should have been built");
            return torso.GetComponent<Renderer>().sharedMaterial;
        }

        // A skin is a painted coat over the whole body, and nothing tints it while the Sasquatch is calm
        private void AssertWears(SasquatchSkinType skin)
        {
            Assert.IsNotNull(SasquatchLook.Coat(skin), skin.ToString());
            Assert.AreSame(SasquatchLook.Coat(skin), Fur().GetTexture("_BaseMap"), skin.ToString());
            Assert.AreEqual(1f, Fur().color.g, 0.01f, skin.ToString());
        }

        [UnityTest]
        public IEnumerator AnUnlockedSkin_RecoloursTheFur_AndTheOriginalComesBack()
        {
            _gameManager.Progress.BestDistance = 31f;
            SasquatchSkinManager skins = CreateSasquatch();
            yield return null;

            Assert.AreEqual(SasquatchSkinType.Default, skins.CurrentSkin);
            AssertWears(SasquatchSkinType.Default);

            GameSettings.SasquatchSkin = SasquatchSkinType.Golden;
            Assert.AreEqual(SasquatchSkinType.Golden, skins.CurrentSkin);
            AssertWears(SasquatchSkinType.Golden);

            GameSettings.SasquatchSkin = SasquatchSkinType.ClassicYeti;
            Assert.AreEqual(SasquatchSkinType.ClassicYeti, skins.CurrentSkin);
            AssertWears(SasquatchSkinType.ClassicYeti);

            GameSettings.SasquatchSkin = SasquatchSkinType.Default;
            Assert.AreEqual(SasquatchSkinType.Default, skins.CurrentSkin);
            AssertWears(SasquatchSkinType.Default);
        }

        [UnityTest]
        public IEnumerator TheBody_IsWhole_AndItsMouthOpens()
        {
            CreateSasquatch();
            yield return null;

            Transform model = _sasquatchObj.transform.Find("SasquatchModel");
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers.Length, Is.InRange(16, 25));
            foreach (Renderer renderer in renderers)
            {
                Assert.IsNotNull(renderer.GetComponent<MeshFilter>().sharedMesh, renderer.name);
                Assert.Greater(renderer.bounds.size.magnitude, 0.05f, renderer.name);
            }

            // Held by someone else's gait, as on the credits' stage
            var animator = _sasquatchObj.GetComponent<SasquatchAnimator>();
            animator.enabled = false;
            var gait = new SasquatchGait();
            Transform jaw = model.Find("Head/Jaw");
            animator.Hold(gait.Pose);
            Assert.Less(Quaternion.Angle(Quaternion.identity, jaw.localRotation), 1f);
            gait.Roar();
            for (int i = 0; i < 30; i++) gait.Step(0f, false, 1f / 60f);
            animator.Hold(gait.Pose);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, jaw.localRotation), 15f);
        }

        [UnityTest]
        public IEnumerator ALockedSkin_IsNotWorn()
        {
            _gameManager.Progress.BestDistance = 3f;
            SasquatchSkinManager skins = CreateSasquatch();
            yield return null;

            AssertWears(SasquatchSkinType.Default);

            GameSettings.SasquatchSkin = SasquatchSkinType.Abominable;
            Assert.AreEqual(SasquatchSkinType.Default, skins.CurrentSkin);
            AssertWears(SasquatchSkinType.Default);

            // Riding far enough is what makes the saved choice show: the next time it appears
            _gameManager.Progress.BestDistance = 6f;
            _sasquatchObj.SetActive(false);
            _sasquatchObj.SetActive(true);
            Assert.AreEqual(SasquatchSkinType.Abominable, skins.CurrentSkin);
            AssertWears(SasquatchSkinType.Abominable);
        }

        [UnityTest]
        public IEnumerator AnUnlockedTrail_IsBuilt_ButLaysNothingOutsideARun()
        {
            _gameManager.Progress.BestDistance = 26f;
            _riderObj = new GameObject("Rider");
            BoardTrail trail = _riderObj.AddComponent<BoardTrail>();
            yield return null;

            Assert.AreEqual(BoardTrailType.None, trail.CurrentTrail);
            Assert.IsNull(trail.Fx, "no trail, nothing made to draw one");

            GameSettings.BoardTrail = BoardTrailType.Lightning;
            Assert.AreEqual(BoardTrailType.Lightning, trail.CurrentTrail);
            Assert.IsNotNull(trail.Fx);

            // One mesh, drawn after the marks in the snow and before the falling snow
            MeshRenderer ribbon = TrailRenderers()[0];
            Assert.AreEqual(1, TrailRenderers().Length);
            Assert.AreEqual(SoftTrailMaterial.TrailQueue, ribbon.sharedMaterial.renderQueue);
            Assert.AreSame(SoftTrailMaterial.Atlas, ribbon.sharedMaterial.mainTexture);
            Assert.IsTrue(SoftTrailMaterial.HasAdd, "the trail's own shader is there");
            yield return null;
            yield return null;

            // On the title screen the board leaves nothing
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);
            Assert.IsFalse(trail.IsLaying);
            Assert.AreEqual(0, trail.Fx.Triangles);
            Assert.IsFalse(ribbon.enabled);

            // Another one is drawn by the same mesh
            GameSettings.BoardTrail = BoardTrailType.Rainbow;
            Assert.AreEqual(BoardTrailType.Rainbow, trail.CurrentTrail);
            Assert.AreEqual(1, TrailRenderers().Length);

            GameSettings.BoardTrail = BoardTrailType.None;
            Assert.AreEqual(BoardTrailType.None, trail.CurrentTrail);

            // And goes with the rider
            Object.Destroy(_riderObj);
            yield return null;
            yield return null;
            Assert.AreEqual(0, TrailRenderers().Length);
        }

        private static MeshRenderer[] TrailRenderers()
        {
            return System.Array.FindAll(Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                r => r.name == "BoardTrail");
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
            Assert.IsNull(trail.Fx);

            // A run that unlocked it: the saved choice shows from the next run start
            _gameManager.Progress.BestDistance = 15f;
            trail.Refresh();
            Assert.AreEqual(BoardTrailType.Fire, trail.CurrentTrail);
        }
    }
}
