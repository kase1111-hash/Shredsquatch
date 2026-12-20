using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The settings page's turntable is lit by its own stage, whatever the hour of the run:
    /// while its camera draws, the world's sun (here the moon) is off, the stage's key, a
    /// directional light every quality level draws, is on, and the run's ambient light and
    /// reflections are set aside. Around that draw the world's lighting is exactly as it was.
    /// </summary>
    [TestFixture]
    public class RiderPreviewLightingTests
    {
        // A night run: a dim blue moon, a dark blue ambient and the reflections turned down
        private static readonly Color NightAmbient = new Color(0.2f, 0.24f, 0.4f);
        private const float NightReflections = 0.1f;

        private GameObject _moonObj;
        private GameObject _previewObj;
        private Light _moon;
        private RiderPreview _preview;
        private Camera _previewCamera;
        private Light _key;

        private AmbientMode _savedMode;
        private Color _savedAmbient;
        private float _savedReflections;

        // What the world looked like while the preview's camera drew
        private int _previewDraws;
        private bool _moonOnInPreview;
        private bool _keyOffInPreview;
        private Color _ambientInPreview;
        private float _reflectionsInPreview;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedMode = RenderSettings.ambientMode;
            _savedAmbient = RenderSettings.ambientLight;
            _savedReflections = RenderSettings.reflectionIntensity;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = NightAmbient;
            RenderSettings.reflectionIntensity = NightReflections;

            _moonObj = new GameObject("Moon");
            _moon = _moonObj.AddComponent<Light>();
            _moon.type = LightType.Directional;
            _moon.color = new Color(0.6f, 0.72f, 1f);
            _moon.intensity = 0.42f;
            _moon.shadows = LightShadows.None;

            _previewDraws = 0;
            _moonOnInPreview = false;
            _keyOffInPreview = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            RenderPipelineManager.beginCameraRendering -= Watch;
            if (_preview != null) _preview.SetVisible(false);
            if (_previewObj != null) Object.Destroy(_previewObj);
            if (_moonObj != null) Object.Destroy(_moonObj);
            yield return null;

            RenderSettings.ambientMode = _savedMode;
            RenderSettings.ambientLight = _savedAmbient;
            RenderSettings.reflectionIntensity = _savedReflections;
        }

        // Subscribed after the preview, so it sees the lighting the preview set up for its draw
        private void Watch(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _previewCamera || _previewCamera == null) return;

            _previewDraws++;
            _moonOnInPreview |= _moon.enabled;
            _keyOffInPreview |= !_key.enabled;
            _ambientInPreview = RenderSettings.ambientLight;
            _reflectionsInPreview = RenderSettings.reflectionIntensity;
        }

        private static void AssertSameColor(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-4f, what + " (red)");
            Assert.AreEqual(expected.g, actual.g, 1e-4f, what + " (green)");
            Assert.AreEqual(expected.b, actual.b, 1e-4f, what + " (blue)");
        }

        [UnityTest]
        public IEnumerator AtNight_ThePreviewIsLitByItsStage_AndTheWorldGetsItsLightBack()
        {
            _previewObj = new GameObject("RiderPreview");
            _preview = _previewObj.AddComponent<RiderPreview>();
            _preview.SetVisible(true);

            Transform stage = _previewObj.transform.Find("RiderPreviewStage");
            Assert.IsNotNull(stage, "the stage was built");
            _previewCamera = stage.Find("PreviewCamera").GetComponent<Camera>();
            _key = stage.Find("KeyLight").GetComponent<Light>();
            Assert.AreEqual(LightType.Directional, _key.type, "the key is the kind of light every quality level draws");
            Assert.IsFalse(_key.enabled, "a directional light reaches the whole world: it is off outside the preview's draw");

            RenderPipelineManager.beginCameraRendering += Watch;
            for (int i = 0; i < 10 && _previewDraws == 0; i++) yield return null;
            if (_previewDraws == 0) Assert.Ignore("Nothing is drawn here (no graphics device or render pipeline), so there is no preview draw to look at");

            Assert.IsFalse(_moonOnInPreview, "the moon was off while the preview drew");
            Assert.IsFalse(_keyOffInPreview, "the stage's key was on");
            Assert.Greater(_ambientInPreview.grayscale, 0.4f, "a daylight fill, not the night's dark blue");
            Assert.Greater(_reflectionsInPreview, NightReflections, "and the daytime reflections");

            // Between its draws the world has its own lighting back, exactly
            Assert.IsTrue(_moon.enabled, "the moon is back on");
            Assert.IsFalse(_key.enabled, "the stage's key is off again");
            AssertSameColor(NightAmbient, RenderSettings.ambientLight, "the night's ambient");
            Assert.AreEqual(NightReflections, RenderSettings.reflectionIntensity, 1e-5f, "the night's reflections");

            // Closed, the preview draws no more and leaves the world's lighting alone
            _preview.SetVisible(false);
            int draws = _previewDraws;
            yield return null;
            yield return null;
            Assert.AreEqual(draws, _previewDraws, "no preview draws once the page is closed");
            Assert.IsTrue(_moon.enabled);
            Assert.IsFalse(_key.enabled);
            AssertSameColor(NightAmbient, RenderSettings.ambientLight, "the night's ambient");
        }
    }
}
