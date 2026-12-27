using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The signs a run gives of the Sasquatch before it comes: two roars, each once, none where nothing hunts the
    /// rider, with a line for a rider who has never met it and none for one who has; and the footprints across
    /// the snow in front of the rider.
    /// </summary>
    [TestFixture]
    public class FirstSignsTests
    {
        private const string ProgressKey = "PlayerProgress";
        private readonly List<GameObject> _made = new List<GameObject>();
        private string _savedProgress;
        private int _savedMet;
        private GameManager _manager;
        private HUDController _hud;
        private FirstSigns _signs;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            _savedMet = PlayerPrefs.GetInt(FirstSigns.MetKey, 0);
            PlayerPrefs.DeleteKey(ProgressKey);
            PlayerPrefs.DeleteKey(FirstSigns.MetKey);
            ControlScheme.SetTouch(false);

            _manager = Make<GameManager>("GameManager");
            yield return null;

            // Past the first runs: the tutorial's own steps are not in the way
            _manager.Progress.TotalRuns = 10;
            _hud = Make<HUDController>("HUD");
            var prompts = Make<TutorialPrompts>("TutorialPrompts");
            _signs = Make<FirstSigns>("FirstSigns");
            _signs.SetPrompts(prompts);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            if (_savedProgress != null) PlayerPrefs.SetString(ProgressKey, _savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            if (_savedMet != 0) PlayerPrefs.SetInt(FirstSigns.MetKey, _savedMet);
            else PlayerPrefs.DeleteKey(FirstSigns.MetKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BothComeOnce_AndAnewInTheNextRun()
        {
            // With no player the run's distance is what the test says it is
            _manager.StartRun(GameMode.Standard);
            yield return new WaitForSeconds(1.7f);
            yield return At(0.95f, 0);
            yield return At(1.01f, 1);
            Assert.IsTrue(_hud.IsPromptVisible);
            Assert.AreEqual(ChaseText.FarSign, _hud.PromptWords);
            yield return At(2.95f, 1);
            yield return At(3.01f, 2);
            yield return At(4.9f, 2);
            Assert.AreNotEqual(ChaseText.NearSign, _hud.PromptWords, "there is no snow here, so there are no tracks to speak of");

            _manager.StartRun(GameMode.Standard);
            yield return null;
            yield return At(0.5f, 0);
            yield return At(1.01f, 1);
        }

        [UnityTest]
        public IEnumerator WhereNothingHunts_ThereAreNone()
        {
            _manager.StartRun(GameMode.Rescue, Difficulty.Normal);
            yield return new WaitForSeconds(1.7f);
            yield return At(1.01f, 0);
            yield return At(3.01f, 0);
            Assert.AreNotEqual(ChaseText.FarSign, _hud.PromptWords);
        }

        [UnityTest]
        public IEnumerator WhoHasMetIt_HearsIt_AndReadsNothing()
        {
            PlayerPrefs.SetInt(FirstSigns.MetKey, 1);
            _manager.StartRun(GameMode.Standard);
            yield return new WaitForSeconds(1.7f);
            yield return At(1.01f, 1);
            yield return At(3.01f, 2);
            Assert.IsFalse(_hud.IsPromptVisible);
        }

        [UnityTest]
        public IEnumerator TheFootprints_LieInTheSnowInFrontOfTheRider_Once()
        {
            const float startZ = 900f;
            var rider = new GameObject("Player") { tag = "Player" };
            _made.Add(rider);
            rider.transform.position = new Vector3(0f, 0f, startZ);

            var terrain = Make<TerrainGenerator>("TerrainGenerator");
            terrain.Features.Enabled = false;
            terrain.SetPlayerReference(rider.transform);
            terrain.GenerateInitialChunks();
            Assert.IsTrue(terrain.TryGetSurfaceHeight(0f, startZ, out float ground), "the start should be on loaded snow");
            rider.transform.position = new Vector3(0f, ground + 0.05f, startZ);

            var controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            rider.AddComponent<JumpController>();
            rider.AddComponent<CrashHandler>();
            rider.AddComponent<PlayerController>();
            var tracks = Make<SnowTrackSystem>("SnowTracks");
            tracks.SetTerrain(terrain);
            _signs.SetPlayer(rider);
            yield return null;

            _manager.StartRun(GameMode.Standard);
            physics.ApplyBoost(12f);
            yield return Hold(0.8f, 0.4f);
            Assert.AreEqual(0, tracks.CountOf(TrackKind.GiantPrint), "not yet");

            yield return Hold(0.9f, 0.6f);
            Assert.AreEqual(1, _signs.Lines);
            int prints = tracks.CountOf(TrackKind.GiantPrint);
            Assert.GreaterOrEqual(prints, SignPrints.LeastOpen);

            yield return Hold(0.95f, 0.6f);
            Assert.AreEqual(1, _signs.Lines, "one line of them for a sign");
            Assert.AreEqual(prints, tracks.CountOf(TrackKind.GiantPrint));

            // The next sign's are laid at its own place, and a rider who has not met it reads about them
            yield return Hold(2.9f, 0.6f);
            Assert.AreEqual(2, _signs.Lines);
        }

        /// <summary>The run's distance kept at km for a while: the rider writes their own into it every frame.</summary>
        private IEnumerator Hold(float km, float seconds)
        {
            for (float until = Time.time + seconds; Time.time < until;)
            {
                _manager.CurrentRun.Distance = km;
                yield return null;
            }
        }

        private IEnumerator At(float km, int roars)
        {
            _manager.CurrentRun.Distance = km;
            for (int i = 0; i < 3; i++) yield return null;
            Assert.AreEqual(roars, _signs.Roars, "at " + km + " km");
        }

        private T Make<T>(string name) where T : Component
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made.AddComponent<T>();
        }
    }
}
