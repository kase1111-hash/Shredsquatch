using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Shredsquatch.Player;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The settings page's turntable is lit by its own stage, whatever the hour of the run:
    /// while its camera draws, the world's sun (here the moon) is off, the stage's key, a
    /// directional light every quality level draws, is on, and the run's ambient light and
    /// reflections are set aside. Around that draw the world's lighting is exactly as it was.
    /// The run's ambient is a probe written from three colours (EnvironmentController) or,
    /// switched back, one flat colour, and a scene may be set to a trilight: all three are
    /// covered.
    /// </summary>
    [TestFixture]
    public class RiderPreviewLightingTests
    {
        // A night run: a dim blue moon, a dark blue ambient and the reflections turned down
        private static readonly Color NightAmbient = new Color(0.2f, 0.24f, 0.4f);
        private const float NightReflections = 0.1f;

        // The same night as a trilight: the dark blue from above, a duller blue from the side
        // and the moonlit snow's dim bounce from below
        private static readonly Color NightEquator = new Color(0.14f, 0.16f, 0.24f);
        private static readonly Color NightGround = new Color(0.18f, 0.22f, 0.36f);

        private GameObject _moonObj;
        private GameObject _previewObj;
        private Light _moon;
        private RiderPreview _preview;
        private Camera _previewCamera;
        private Light _key;

        private AmbientMode _savedMode;
        private Color _savedAmbient;
        private Color _savedSky;
        private Color _savedEquator;
        private Color _savedGround;
        private SphericalHarmonicsL2 _savedProbe;
        private float _savedReflections;

        // What the world looked like while the preview's camera drew
        private int _previewDraws;
        private bool _moonOnInPreview;
        private bool _keyOffInPreview;
        private AmbientMode _modeInPreview;
        private Color _ambientInPreview;
        private Color _skyInPreview;
        private Color _equatorInPreview;
        private Color _groundInPreview;
        private SphericalHarmonicsL2 _probeInPreview;
        private float _reflectionsInPreview;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedMode = RenderSettings.ambientMode;
            _savedAmbient = RenderSettings.ambientLight;
            _savedSky = RenderSettings.ambientSkyColor;
            _savedEquator = RenderSettings.ambientEquatorColor;
            _savedGround = RenderSettings.ambientGroundColor;
            _savedProbe = RenderSettings.ambientProbe;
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
            RenderSettings.ambientSkyColor = _savedSky;
            RenderSettings.ambientEquatorColor = _savedEquator;
            RenderSettings.ambientGroundColor = _savedGround;
            RenderSettings.ambientProbe = _savedProbe;
            RenderSettings.reflectionIntensity = _savedReflections;
        }

        // Subscribed after the preview, so it sees the lighting the preview set up for its draw
        private void Watch(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _previewCamera || _previewCamera == null) return;

            _previewDraws++;
            _moonOnInPreview |= _moon.enabled;
            _keyOffInPreview |= !_key.enabled;
            _modeInPreview = RenderSettings.ambientMode;
            _ambientInPreview = RenderSettings.ambientLight;
            _skyInPreview = RenderSettings.ambientSkyColor;
            _equatorInPreview = RenderSettings.ambientEquatorColor;
            _groundInPreview = RenderSettings.ambientGroundColor;
            _probeInPreview = RenderSettings.ambientProbe;
            _reflectionsInPreview = RenderSettings.reflectionIntensity;
        }

        private static void AssertSameColor(Color expected, Color actual, string what)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-4f, what + " (red)");
            Assert.AreEqual(expected.g, actual.g, 1e-4f, what + " (green)");
            Assert.AreEqual(expected.b, actual.b, 1e-4f, what + " (blue)");
        }

        private static Color Sample(SphericalHarmonicsL2 probe, Vector3 direction)
        {
            var results = new Color[1];
            probe.Evaluate(new[] { direction }, results);
            return results[0];
        }

        private static void AssertSameProbe(SphericalHarmonicsL2 expected, SphericalHarmonicsL2 actual, string what)
        {
            for (int channel = 0; channel < 3; channel++)
            {
                for (int i = 0; i < 9; i++)
                {
                    Assert.AreEqual(expected[channel, i], actual[channel, i], 1e-6f, $"{what}: channel {channel}, coefficient {i}");
                }
            }
        }

        /// <summary>Opens the settings page's preview and finds its camera and key light.</summary>
        private void OpenPreview()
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
        }

        [UnityTest]
        public IEnumerator AtNight_ThePreviewIsLitByItsStage_AndTheWorldGetsItsLightBack()
        {
            OpenPreview();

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

        [UnityTest]
        public IEnumerator UnderATrilightAmbient_ThePreviewIsFilledFromEverySide_AndTheWorldGetsAllThreeColoursBack()
        {
            // The game's own ambient: three colours, from above, from the side and from below
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = NightAmbient;
            RenderSettings.ambientEquatorColor = NightEquator;
            RenderSettings.ambientGroundColor = NightGround;

            OpenPreview();

            RenderPipelineManager.beginCameraRendering += Watch;
            for (int i = 0; i < 10 && _previewDraws == 0; i++) yield return null;
            if (_previewDraws == 0) Assert.Ignore("Nothing is drawn here (no graphics device or render pipeline), so there is no preview draw to look at");

            Assert.IsFalse(_moonOnInPreview, "the moon was off while the preview drew");
            Assert.IsFalse(_keyOffInPreview, "the stage's key was on");
            Assert.AreEqual(AmbientMode.Trilight, _modeInPreview, "the ambient keeps its mode");
            Assert.Greater(_skyInPreview.grayscale, 0.4f, "a daylight fill from above, not the night's dark blue");
            AssertSameColor(_skyInPreview, _equatorInPreview, "the same fill from the side");
            AssertSameColor(_skyInPreview, _groundInPreview, "and from below");
            Assert.Greater(_reflectionsInPreview, NightReflections, "and the daytime reflections");

            // Between its draws the world has all three of its own colours back, exactly
            Assert.IsTrue(_moon.enabled, "the moon is back on");
            Assert.IsFalse(_key.enabled, "the stage's key is off again");
            Assert.AreEqual(AmbientMode.Trilight, RenderSettings.ambientMode, "still a trilight");
            AssertSameColor(NightAmbient, RenderSettings.ambientSkyColor, "the night's light from above");
            AssertSameColor(NightEquator, RenderSettings.ambientEquatorColor, "the night's light from the side");
            AssertSameColor(NightGround, RenderSettings.ambientGroundColor, "the night's light from below");
            Assert.AreEqual(NightReflections, RenderSettings.reflectionIntensity, 1e-5f, "the night's reflections");

            // Closed, the preview draws no more and leaves the world's lighting alone
            _preview.SetVisible(false);
            int draws = _previewDraws;
            yield return null;
            yield return null;
            Assert.AreEqual(draws, _previewDraws, "no preview draws once the page is closed");
            Assert.IsTrue(_moon.enabled);
            Assert.IsFalse(_key.enabled);
            AssertSameColor(NightAmbient, RenderSettings.ambientSkyColor, "the night's light from above");
            AssertSameColor(NightEquator, RenderSettings.ambientEquatorColor, "the night's light from the side");
            AssertSameColor(NightGround, RenderSettings.ambientGroundColor, "the night's light from below");
        }

        [UnityTest]
        public IEnumerator UnderTheRunsProbe_ThePreviewIsFilledFromEverySide_AndTheWorldGetsItsProbeBack()
        {
            // The game's own ambient: a probe written from three colours, from above, from the
            // side and from below
            RenderSettings.ambientMode = AmbientMode.Custom;
            SphericalHarmonicsL2 night = EnvironmentController.GradientProbe(NightAmbient, NightEquator, NightGround);
            RenderSettings.ambientProbe = night;
            Assert.Less(Sample(night, Vector3.up).grayscale, 0.1f, "the night is dark from above");

            OpenPreview();

            RenderPipelineManager.beginCameraRendering += Watch;
            for (int i = 0; i < 10 && _previewDraws == 0; i++) yield return null;
            if (_previewDraws == 0) Assert.Ignore("Nothing is drawn here (no graphics device or render pipeline), so there is no preview draw to look at");

            Assert.IsFalse(_moonOnInPreview, "the moon was off while the preview drew");
            Assert.IsFalse(_keyOffInPreview, "the stage's key was on");
            Assert.AreEqual(AmbientMode.Custom, _modeInPreview, "the ambient keeps its mode");
            Color above = Sample(_probeInPreview, Vector3.up);
            Assert.Greater(above.grayscale, 0.15f, "a daylight fill from above, not the night's dark blue");
            AssertSameColor(above, Sample(_probeInPreview, Vector3.right), "the same fill from the side");
            AssertSameColor(above, Sample(_probeInPreview, Vector3.down), "and from below");
            Assert.Greater(_reflectionsInPreview, NightReflections, "and the daytime reflections");

            // Between its draws the world has its own probe back, exactly
            Assert.IsTrue(_moon.enabled, "the moon is back on");
            Assert.IsFalse(_key.enabled, "the stage's key is off again");
            Assert.AreEqual(AmbientMode.Custom, RenderSettings.ambientMode, "still the probe");
            AssertSameProbe(night, RenderSettings.ambientProbe, "the night's probe");
            Assert.AreEqual(NightReflections, RenderSettings.reflectionIntensity, 1e-5f, "the night's reflections");

            // Closed, the preview draws no more and leaves the world's lighting alone
            _preview.SetVisible(false);
            int draws = _previewDraws;
            yield return null;
            yield return null;
            Assert.AreEqual(draws, _previewDraws, "no preview draws once the page is closed");
            Assert.IsTrue(_moon.enabled);
            Assert.IsFalse(_key.enabled);
            AssertSameProbe(night, RenderSettings.ambientProbe, "the night's probe");
        }
    }
}
