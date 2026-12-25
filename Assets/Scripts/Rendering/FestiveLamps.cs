using UnityEngine;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The two lights that go with the rider through the light show (FestiveGlow). They reach a few metres, throw no
    /// shadows and leave the snow alone, which has the show's own pools of light and few lights to spare. Off, and not
    /// even made, anywhere else.
    /// </summary>
    public sealed class FestiveLamps
    {
        private const float Range = 13f, WarmIntensity = 26f, ColdIntensity = 15f;

        // From the rider: behind and above them on one side, before them on the other
        private static readonly Vector3 WarmAt = new Vector3(3.2f, 3.8f, -2.6f), ColdAt = new Vector3(-3.6f, 3f, 2.8f);

        private Light _warm, _cold;

        /// <summary>How bright they are, 0 (off) to 1.</summary>
        public float Share { get; private set; }

        /// <summary>Once a frame: where the rider is, and how much of the night it is there.</summary>
        public void Step(Transform parent, Vector3 rider, double courseZ, float night)
        {
            Share = FestiveGlow.ShareAt(courseZ) * Mathf.Clamp01(night);
            bool on = Share > 0.01f;
            if (_warm == null)
            {
                if (!on) return;
                _warm = Make(parent, "ShowGlowWarm");
                _cold = Make(parent, "ShowGlowCold");
            }

            if (_warm.enabled != on)
            {
                _warm.enabled = on;
                _cold.enabled = on;
            }
            if (!on) return;

            Put(_warm, rider + WarmAt, FestiveGlow.ColourAt(courseZ, true), WarmIntensity * Share);
            Put(_cold, rider + ColdAt, FestiveGlow.ColourAt(courseZ, false), ColdIntensity * Share);
        }

        private static void Put(Light light, Vector3 at, SkyColor colour, float intensity)
        {
            light.transform.position = at;
            // A light's colour is given as a screen shows it
            light.color = new Color(colour.R, colour.G, colour.B).gamma;
            light.intensity = intensity;
        }

        private static Light Make(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = Range;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.cullingMask = ~LayerMask.GetMask("Ground", "Terrain", "Water");
            return light;
        }
    }
}
