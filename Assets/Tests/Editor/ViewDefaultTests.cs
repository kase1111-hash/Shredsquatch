using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The view for a player who has not picked one is never saved and never outweighs a choice; picking the view
    /// that is shown already is a choice too.
    /// </summary>
    [TestFixture]
    public class ViewDefaultTests
    {
        private const string Key = "CameraView";
        private int _saved;
        private bool _savedDefault;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            _saved = PlayerPrefs.GetInt(Key, -1);
            _savedDefault = GameSettings.DefaultThirdPerson;
            PlayerPrefs.DeleteKey(Key);
            GameSettings.Reload();
            GameSettings.DefaultThirdPerson = false;
            _changes = 0;
            GameSettings.Changed += Count;
        }

        [TearDown]
        public void TearDown()
        {
            GameSettings.Changed -= Count;
            if (_saved >= 0) PlayerPrefs.SetInt(Key, _saved);
            else PlayerPrefs.DeleteKey(Key);
            GameSettings.DefaultThirdPerson = _savedDefault;
            GameSettings.Reload();
        }

        private void Count() => _changes++;

        [Test]
        public void TheDefault_ShowsUntilAViewIsPicked_AndIsNotSaved()
        {
            Assert.IsFalse(GameSettings.ThirdPerson, "through the rider's eyes");
            GameSettings.DefaultThirdPerson = true;
            Assert.IsTrue(GameSettings.ThirdPerson);
            Assert.IsFalse(GameSettings.ViewChosen);
            Assert.IsFalse(PlayerPrefs.HasKey(Key));
            Assert.AreEqual(1, _changes, "the camera hears of it");

            GameSettings.DefaultThirdPerson = true;
            Assert.AreEqual(1, _changes, "once");
        }

        [Test]
        public void AChoice_OutweighsTheDefault_AndIsKept()
        {
            GameSettings.DefaultThirdPerson = true;
            GameSettings.ThirdPerson = false;
            Assert.IsTrue(GameSettings.ViewChosen);
            Assert.AreEqual(0, PlayerPrefs.GetInt(Key, -1));
            Assert.IsFalse(GameSettings.ThirdPerson);

            GameSettings.DefaultThirdPerson = false;
            GameSettings.DefaultThirdPerson = true;
            GameSettings.Reload();
            Assert.IsFalse(GameSettings.ThirdPerson, "and on the next visit");
        }

        [Test]
        public void PickingWhatIsShownAlready_CountsAsHavingChosen()
        {
            GameSettings.DefaultThirdPerson = true;
            _changes = 0;
            GameSettings.ThirdPerson = true;
            Assert.IsTrue(GameSettings.ViewChosen);
            Assert.AreEqual(0, _changes, "nothing on the screen changed");
            GameSettings.DefaultThirdPerson = false;
            Assert.IsTrue(GameSettings.ThirdPerson);
        }
    }
}
