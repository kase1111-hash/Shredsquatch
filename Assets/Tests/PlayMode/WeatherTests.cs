using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The weather and the fog of the display page on a real camera: how far one sees, how far is drawn and how closed the
    /// sky is, in an ordinary run, in Storm Mode and at the title; the haze something else asks for on top; and the
    /// mountain's own weather, which a run that is ridden on has again. The player's settings and progress are put back.
    /// </summary>
    [TestFixture]
    public class WeatherTests
    {
        private const float Full = 1000f;

        private static readonly string[] Numbers = { "Weather", "FogLevel" };
        private static readonly string[] Texts = { "PlayerProgress", KeptRunStore.Key, KeptRunStore.BankedKey };

        private readonly Dictionary<string, int> _savedNumbers = new Dictionary<string, int>();
        private readonly Dictionary<string, string> _savedTexts = new Dictionary<string, string>();
        private readonly List<GameObject> _made = new List<GameObject>();
        private WeatherChoice _savedWeather;
        private FogChoice _savedFog;
        private bool _wasFog, _hadPage;
        private float _wasDensity;

        private GameManager _manager;
        private EnvironmentController _sky;
        private Camera _eye;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedWeather = GameSettings.Weather;
            _savedFog = GameSettings.Fog;
            _savedNumbers.Clear();
            foreach (string key in Numbers)
            {
                if (PlayerPrefs.HasKey(key)) _savedNumbers[key] = PlayerPrefs.GetInt(key);
            }
            _savedTexts.Clear();
            foreach (string key in Texts)
            {
                if (PlayerPrefs.HasKey(key)) _savedTexts[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            _wasFog = RenderSettings.fog;
            _wasDensity = RenderSettings.fogDensity;
            _hadPage = KeptRunStore.HasPage;
            KeptRunStore.HasPage = false;

            GameSettings.Weather = WeatherChoice.Clear;
            GameSettings.Fog = FogChoice.Natural;
            CourseOrigin.Reset();
            yield return Open();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            KeptRunStore.Enabled = false;
            yield return Close();
            KeptRunStore.HasPage = _hadPage;
            Time.timeScale = 1f;
            CourseOrigin.Reset();
            RenderSettings.fog = _wasFog;
            RenderSettings.fogDensity = _wasDensity;

            GameSettings.Weather = _savedWeather;
            GameSettings.Fog = _savedFog;
            foreach (string key in Numbers)
            {
                if (_savedNumbers.TryGetValue(key, out int kept)) PlayerPrefs.SetInt(key, kept);
                else PlayerPrefs.DeleteKey(key);
            }
            foreach (string key in Texts)
            {
                if (_savedTexts.TryGetValue(key, out string kept)) PlayerPrefs.SetString(key, kept);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        private IEnumerator Open()
        {
            _manager = Make("GameManager").AddComponent<GameManager>();
            GameObject eye = Make("MainCamera");
            eye.tag = "MainCamera";
            _eye = eye.AddComponent<Camera>();
            _eye.farClipPlane = Full;
            _sky = Make("Environment").AddComponent<EnvironmentController>();
            yield return null;
            yield return null;
        }

        private IEnumerator Close()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            yield return null;
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        // The weather that is asked for, without waiting for it to draw in
        private IEnumerator Settle()
        {
            _sky.SnapSky();
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Fog_ClosesTheView_AndLessIsDrawn_UntilItIsClearAgain()
        {
            _manager.StartRun(GameMode.Standard);
            yield return Settle();
            float clear = _sky.Visibility;
            Assert.Greater(clear, WeatherRules.LightFog, "a clear morning");
            Assert.AreEqual(Full, _eye.farClipPlane, "everything is drawn");
            Assert.AreEqual(0f, _sky.OvercastShare);

            float before = clear, drawnBefore = Full;
            foreach (FogChoice fog in new[] { FogChoice.Light, FogChoice.Thick, FogChoice.Dense })
            {
                GameSettings.Fog = fog;
                yield return Settle();
                Assert.AreEqual(WeatherRules.Cap(fog), _sky.Visibility, 0.5f, fog.ToString());
                Assert.Less(_sky.Visibility, before, fog.ToString());
                Assert.Less(_eye.farClipPlane, drawnBefore, fog + ": less is drawn");
                Assert.Greater(_eye.farClipPlane, _sky.Visibility * 2f, fog + ": and nothing one could see is left out");
                Assert.AreEqual(0f, _sky.StormShare, fog + " is no storm");
                before = _sky.Visibility;
                drawnBefore = _eye.farClipPlane;
            }

            GameSettings.Fog = FogChoice.Natural;
            yield return Settle();
            Assert.AreEqual(clear, _sky.Visibility, 0.5f);
            Assert.AreEqual(Full, _eye.farClipPlane, "and as far as ever again");
        }

        [UnityTest]
        public IEnumerator EveryWeather_ShowsItself()
        {
            _manager.StartRun(GameMode.Standard);
            GameSettings.Weather = WeatherChoice.Snowfall;
            yield return Settle();
            Assert.AreEqual(1f, _sky.SnowShare, 0.01f, "it snows harder");
            Assert.Greater(_sky.Visibility, WeatherRules.LightFog, "and one still sees far");
            Assert.AreEqual(0f, _sky.StormShare);

            GameSettings.Weather = WeatherChoice.Fog;
            yield return Settle();
            Assert.AreEqual(WeatherRules.FogWeather, _sky.Visibility, 0.5f);
            Assert.AreEqual(0f, _sky.SnowShare, 0.01f);

            GameSettings.Weather = WeatherChoice.Snowstorm;
            yield return Settle();
            Assert.AreEqual(WeatherRules.SnowstormWeather, _sky.Visibility, 0.5f);
            Assert.AreEqual(WeatherRules.SnowstormLook, _sky.StormShare, 0.01f, "less than Storm Mode's");
            Assert.AreEqual(WeatherRules.SnowstormDrift, Mathf.Abs(_sky.WindX), 0.01f, "its snow drifts");

            GameSettings.Weather = WeatherChoice.Clear;
            yield return Settle();
            Assert.AreEqual(0f, _sky.StormShare);
            Assert.AreEqual(0f, _sky.WindX);
            Assert.AreEqual(Full, _eye.farClipPlane);
        }

        [UnityTest]
        public IEnumerator StormMode_KeepsItsOwnWeather_AndTakesOnlyThickerFog()
        {
            GameSettings.Weather = WeatherChoice.Clear;
            _manager.StartRun(GameMode.Storm, Difficulty.Normal);
            yield return Settle();
            Assert.AreEqual(1f, _sky.StormShare, "a clear day is not to be had here");
            Assert.AreEqual(SkyModel.StormVisibility, _sky.Visibility, 0.5f);

            GameSettings.Fog = FogChoice.Light;
            yield return Settle();
            Assert.AreEqual(SkyModel.StormVisibility, _sky.Visibility, 0.5f, "nor a thinner one");

            GameSettings.Fog = FogChoice.Dense;
            yield return Settle();
            Assert.AreEqual(WeatherRules.DenseFog, _sky.Visibility, 0.5f);
        }

        [UnityTest]
        public IEnumerator TheTitle_HasNoWeather()
        {
            GameSettings.Weather = WeatherChoice.Snowstorm;
            GameSettings.Fog = FogChoice.Dense;
            yield return Settle();
            Assert.AreEqual(GameState.MainMenu, _manager.CurrentState);
            Assert.Greater(_sky.Visibility, WeatherRules.LightFog);
            Assert.AreEqual(0f, _sky.StormShare);
            Assert.AreEqual(Full, _eye.farClipPlane);
        }

        [UnityTest]
        public IEnumerator AHaze_CountsWhereItIsTheThicker_AndIsGoneOnceCleared()
        {
            _manager.StartRun(GameMode.Standard);
            yield return Settle();
            float clear = _sky.Visibility;

            _sky.SetHaze(30f, 0.7f, 0.5f);
            yield return Settle();
            Assert.AreEqual(30f, _sky.Visibility, 0.5f);
            Assert.AreEqual(0.7f, _sky.OvercastShare, 0.01f);
            Assert.AreEqual(0.5f, _sky.SnowShare, 0.01f);

            // Thinner than the player's fog
            _sky.SetHaze(90f, 0.2f, 0f);
            GameSettings.Fog = FogChoice.Dense;
            yield return Settle();
            Assert.AreEqual(WeatherRules.DenseFog, _sky.Visibility, 0.5f);
            Assert.AreEqual(1f, _sky.OvercastShare, 0.01f);

            _sky.ClearHaze();
            GameSettings.Fog = FogChoice.Natural;
            yield return Settle();
            Assert.AreEqual(clear, _sky.Visibility, 0.5f);
            Assert.AreEqual(0f, _sky.OvercastShare, 0.01f);
        }

        [UnityTest]
        public IEnumerator ARunRiddenOn_HasTheWeatherItHad()
        {
            GameSettings.Weather = WeatherChoice.Natural;
            KeptRunStore.Enabled = true;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            int seed = _sky.WeatherSeed;
            Assert.AreNotEqual(0, seed);
            _manager.CurrentRun.Distance = 2f;
            _manager.KeepRun();

            yield return Close();
            yield return Open();
            Assert.AreNotEqual(seed, _sky.WeatherSeed);
            Assert.IsNotNull(_manager.CutOffRun, "the title has it");
            Assert.IsTrue(_manager.ContinueRun());
            Assert.AreEqual(seed, _sky.WeatherSeed);
            KeptRunStore.Enabled = false;

            _manager.ReturnToMenu();
            yield return null;
            _manager.StartRun(GameMode.Standard);
            Assert.AreNotEqual(seed, _sky.WeatherSeed, "and the next run has another");
        }
    }
}
