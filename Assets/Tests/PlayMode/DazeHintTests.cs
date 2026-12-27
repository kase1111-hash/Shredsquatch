using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Throwing;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// How to daze the Sasquatch is said when it is as near behind as a held throw reaches, not as it appears, and
    /// counts as seen only once it has been up long enough to read: taken down before that, it comes again.
    /// </summary>
    [TestFixture]
    public class DazeHintTests
    {
        private static readonly string[] Keys = { ToyHints.ThrowSeenKey, ToyHints.StunSeenKey, FirstSigns.MetKey };
        private readonly int[] _saved = new int[Keys.Length];

        private GameObject _gameManagerObj;
        private GameObject _playerObj;
        private GameObject _sasquatchObj;
        private GameObject _floorObj;
        private GameObject _hudObj;
        private GameObject _promptsObj;
        private GameManager _gameManager;
        private SasquatchAI _sasquatch;
        private SnowboardPhysics _physics;
        private HUDController _hud;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            for (int i = 0; i < Keys.Length; i++) _saved[i] = PlayerPrefs.GetInt(Keys[i], 0);
            PlayerPrefs.SetInt(ToyHints.ThrowSeenKey, 1);       // the other hint is not in the way
            PlayerPrefs.DeleteKey(ToyHints.StunSeenKey);
            ControlScheme.SetTouch(false);

            _gameManagerObj = new GameObject("GameManager");
            _gameManager = _gameManagerObj.AddComponent<GameManager>();
            yield return null;
            _gameManager.Progress.TotalRuns = 10;

            _playerObj = new GameObject("Player");
            _playerObj.tag = "Player";
            _playerObj.AddComponent<CharacterController>();
            _playerObj.AddComponent<PlayerInput>();
            _physics = _playerObj.AddComponent<SnowboardPhysics>();
            _playerObj.AddComponent<ProjectileThrower>();
            _playerObj.transform.position = new Vector3(0f, 1.1f, 0f);

            _sasquatchObj = new GameObject("Sasquatch");
            _sasquatch = _sasquatchObj.AddComponent<SasquatchAI>();
            _sasquatch.SetPlayerReference(_playerObj.transform);

            // Something to ride on, all the way to where it comes
            _floorObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _floorObj.transform.position = new Vector3(0f, -5f, 3000f);
            _floorObj.transform.localScale = new Vector3(200f, 10f, 8000f);

            _hudObj = new GameObject("HUD");
            _hud = _hudObj.AddComponent<HUDController>();
            _promptsObj = new GameObject("TutorialPrompts");
            var prompts = _promptsObj.AddComponent<TutorialPrompts>();
            prompts.SetPlayer(_playerObj);
            prompts.SetSasquatch(_sasquatch);
            yield return null;

            _gameManager.SetPlayerReference(_playerObj.transform);
            _gameManager.StartRun(GameMode.Standard);
            yield return null;

            var controller = _playerObj.GetComponent<CharacterController>();
            controller.enabled = false;
            _playerObj.transform.position += new Vector3(0f, 0f, (Constants.Sasquatch.SpawnDistance + 0.2f) * 1000f);
            controller.enabled = true;
            yield return null;
            yield return null;
            Assert.IsTrue(_sasquatch.IsActive, "The Sasquatch should have appeared past its spawn distance");
            _physics.ApplyBoost(20f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            foreach (GameObject made in new[] { _promptsObj, _hudObj, _sasquatchObj, _playerObj, _floorObj, _gameManagerObj })
            {
                if (made != null) Object.Destroy(made);
            }
            for (int i = 0; i < Keys.Length; i++)
            {
                if (_saved[i] != 0) PlayerPrefs.SetInt(Keys[i], _saved[i]);
                else PlayerPrefs.DeleteKey(Keys[i]);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ItComes_WhenAThrowReachesIt_AndIsSeenOnceItCouldBeRead()
        {
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(_hud.IsPromptVisible, "600 m off there is nothing to throw at");

            ComeNear();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(_hud.IsPromptVisible);
            Assert.AreEqual(ToyHints.Stun, _hud.PromptWords);
            Assert.AreEqual(0, PlayerPrefs.GetInt(ToyHints.StunSeenKey, 0), "put up is not read");

            // Something else takes its place: it was not read, and comes again
            _hud.ShowPrompt("Something else", 0.3f);
            yield return null;
            ComeNear();
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(ToyHints.Stun, _hud.PromptWords);
            Assert.AreEqual(0, PlayerPrefs.GetInt(ToyHints.StunSeenKey, 0));

            for (float left = ToyHints.StunHintRead + 0.3f; left > 0f; left -= 0.5f)
            {
                ComeNear();
                yield return new WaitForSeconds(0.5f);
            }
            Assert.AreEqual(1, PlayerPrefs.GetInt(ToyHints.StunSeenKey, 0));
        }

        // 100 m behind the rider, wherever they have got to
        private void ComeNear()
        {
            _sasquatchObj.transform.position = _playerObj.transform.position - Vector3.forward * 100f;
        }
    }
}
