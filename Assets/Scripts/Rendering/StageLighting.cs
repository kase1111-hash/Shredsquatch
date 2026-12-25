using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// Light for a small stage far under the world whose own camera draws a figure into a picture (the
    /// settings page's rider, the credits' cast): a key, a rim light and a daylight fill, the same
    /// whatever the hour, weather and quality of the run. While that camera draws, the world's sun or
    /// moon is off and its ambient light and reflections are set aside; around the draw the world's
    /// lighting is exactly as it was.
    /// </summary>
    public sealed class StageLighting
    {
        // The key shines from up here, front and to the side the figure's chest is turned to
        // (screen right: world -X), at the middle of the figure. Facing the camera, plastic under
        // the key and the fill shows about its own colour.
        private static readonly Vector3 KeyLightPosition = new Vector3(-1.4f, 2.4f, 2.1f);
        private static readonly Color KeyLightColor = new Color(1f, 0.97f, 0.93f);
        private const float KeyLightIntensity = 1.1f;
        private static readonly Vector3 RimLightPosition = new Vector3(1.7f, 1.9f, -1.6f);
        private static readonly Color RimLightColor = new Color(0.68f, 0.8f, 1f);
        private const float RimLightIntensity = 5f;
        private const float LightRange = 6f;

        // In place of the run's ambient light and reflections while the stage draws: a plain
        // daylight fill (the run's own at night is a dim blue) and the daytime reflections
        private static readonly Color StageAmbient = new Color(0.58f, 0.59f, 0.61f);
        private const float StageReflections = 0.6f;

        private readonly Transform _stage;
        private readonly Camera _camera;

        // The stage's key, and the world's directional lights (sun, moon) it stands in for while
        // the stage draws: found when it opens, and those switched off for this picture
        private readonly Light _key;
        private readonly List<Light> _worldLights = new List<Light>();
        private readonly List<Light> _dimmed = new List<Light>();
        private bool _hooked;
        private bool _lit;

        // The world's ambient light, set aside while the stage's fill stands in for it: the probe
        // the run writes from three colours, one flat colour, or the three of a trilight (from
        // above, from the side, from below)
        private bool _probeSwapped;
        private bool _flatSwapped;
        private bool _trilightSwapped;
        private SphericalHarmonicsL2 _worldProbe;
        private Color _worldAmbient;
        private Color _worldEquator;
        private Color _worldGround;
        private float _worldReflections;

        /// <summary>Hang the stage's lights under it, aimed at target (in the stage's space), for this camera's draws.</summary>
        public StageLighting(Transform stage, Camera camera, Vector3 target)
        {
            _stage = stage;
            _camera = camera;

            // A directional light reaches the whole world: it waits switched off until the
            // stage's camera draws (see On)
            _key = AddLight("KeyLight", KeyLightPosition, KeyLightColor, KeyLightIntensity, LightType.Directional);
            _key.transform.localRotation = Quaternion.LookRotation(target - KeyLightPosition, Vector3.up);
            _key.enabled = false;

            AddLight("RimLight", RimLightPosition, RimLightColor, RimLightIntensity, LightType.Point);
        }

        private Light AddLight(string name, Vector3 position, Color color, float intensity, LightType type)
        {
            Transform t = new GameObject(name).transform;
            t.gameObject.layer = _stage.gameObject.layer;
            t.SetParent(_stage, false);
            t.localPosition = position;

            // A point light gets a short reach, so nothing of the world is lit by it (it is
            // kilometres away anyway). No shadows: no shadow map is drawn for the stage.
            Light light = t.gameObject.AddComponent<Light>();
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = LightRange;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            return light;
        }

        /// <summary>The world's directional lights: its sun, which is its moon at night.</summary>
        public void FindWorldLights()
        {
            _worldLights.Clear();
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light light = lights[i];
                if (light.type == LightType.Directional && !light.transform.IsChildOf(_stage)) _worldLights.Add(light);
            }
        }

        /// <summary>Light the stage camera's own draws (only while there are any).</summary>
        public void Hook(bool on)
        {
            if (on == _hooked) return;
            _hooked = on;

            if (on)
            {
                RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
                RenderPipelineManager.endCameraRendering += HandleEndCameraRendering;
            }
            else
            {
                RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
                RenderPipelineManager.endCameraRendering -= HandleEndCameraRendering;
                Off();
            }
        }

        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            // Every other camera draws the world as it is, even if the stage's end went missing
            if (camera == _camera && _camera != null) On();
            else Off();
        }

        private void HandleEndCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera == _camera) Off();
        }

        /// <summary>
        /// Just before the stage's camera culls: the stage's key on and the world's sun or moon
        /// off, so the key is the one main light (the only light Low quality draws), and the
        /// run's ambient light and reflections swapped for the stage's.
        /// </summary>
        private void On()
        {
            if (_lit) return;
            _lit = true;

            for (int i = 0; i < _worldLights.Count; i++)
            {
                Light light = _worldLights[i];
                if (light == null || !light.isActiveAndEnabled) continue;
                light.enabled = false;
                _dimmed.Add(light);
            }
            if (_key != null) _key.enabled = true;

            // The game keeps its ambient light as a probe written from three colours
            // (EnvironmentController) or as one flat colour, and a scene may be set to a trilight;
            // any other kind is the scene's own and stays. The probe and the trilight keep their
            // mode and take the stage's fill from every side (above, the side and below), so the
            // figure is filled evenly, as by the flat fill, and not with the run's dusk or night.
            AmbientMode mode = RenderSettings.ambientMode;
            _probeSwapped = mode == AmbientMode.Custom;
            _trilightSwapped = mode == AmbientMode.Trilight;
            _flatSwapped = mode == AmbientMode.Flat;
            if (_probeSwapped)
            {
                _worldProbe = RenderSettings.ambientProbe;
                RenderSettings.ambientProbe = EnvironmentController.FlatProbe(StageAmbient);
            }
            else if (_trilightSwapped)
            {
                _worldAmbient = RenderSettings.ambientSkyColor;
                _worldEquator = RenderSettings.ambientEquatorColor;
                _worldGround = RenderSettings.ambientGroundColor;
                RenderSettings.ambientSkyColor = StageAmbient;
                RenderSettings.ambientEquatorColor = StageAmbient;
                RenderSettings.ambientGroundColor = StageAmbient;
            }
            else if (_flatSwapped)
            {
                _worldAmbient = RenderSettings.ambientLight;
                RenderSettings.ambientLight = StageAmbient;
            }
            _worldReflections = RenderSettings.reflectionIntensity;
            RenderSettings.reflectionIntensity = StageReflections;
        }

        /// <summary>Just after the stage is drawn: the world's lighting exactly as it was. Safe to call any time.</summary>
        public void Off()
        {
            if (!_lit) return;
            _lit = false;

            if (_key != null) _key.enabled = false;
            for (int i = 0; i < _dimmed.Count; i++)
            {
                if (_dimmed[i] != null) _dimmed[i].enabled = true;
            }
            _dimmed.Clear();

            if (_probeSwapped)
            {
                RenderSettings.ambientProbe = _worldProbe;
            }
            else if (_trilightSwapped)
            {
                RenderSettings.ambientSkyColor = _worldAmbient;
                RenderSettings.ambientEquatorColor = _worldEquator;
                RenderSettings.ambientGroundColor = _worldGround;
            }
            else if (_flatSwapped)
            {
                RenderSettings.ambientLight = _worldAmbient;
            }
            _probeSwapped = false;
            _trilightSwapped = false;
            _flatSwapped = false;
            RenderSettings.reflectionIntensity = _worldReflections;
        }
    }
}
