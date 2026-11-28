using System;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// An RGB colour in 0-1 components, as UnityEngine.Color takes them for a light, the ambient
    /// light or the fog (engine-free stand-in for it).
    /// </summary>
    public struct SkyColor
    {
        public float R, G, B;

        public SkyColor(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static SkyColor Lerp(SkyColor a, SkyColor b, float t)
        {
            return new SkyColor(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }
    }

    /// <summary>Everything the scene's lighting and fog need for one moment of the descent.</summary>
    public struct SkyState
    {
        public float LightElevation;    // degrees the sun (or moon) light points below the horizon line
        public float LightAzimuth;      // degrees; 0 = the light travels straight downhill (+Z)
        public SkyColor LightColor;
        public float LightIntensity;
        public SkyColor Ambient;
        public SkyColor Horizon;        // fog colour, and the sky behind it
        public float Visibility;        // metres at which fog hides half of what is there
        public float Night;             // 0 by day, 1 at night (headlamp, glow effects)
    }

    /// <summary>
    /// The day the mountain lives through as the rider descends: dawn at the top, midday from 3 km,
    /// dusk from 6 km, night from 10 km. Pure functions of distance, so the curves can be tested
    /// and tuned without a scene. EnvironmentController applies the result.
    /// </summary>
    public static class SkyModel
    {
        public const float MiddayStartKm = 3f;
        public const float DuskStartKm = 6f;
        public const float NightStartKm = 10f;

        /// <summary>Half the width of the blend between two phases' visibility, in km.</summary>
        public const float BlendKm = 0.5f;

        // Visibility by phase (metres), as documented for the day/night cycle
        public const float DawnVisibility = 150f;
        public const float MiddayVisibility = 200f;
        public const float DuskVisibility = 120f;
        public const float NightVisibility = 80f;           // with the headlamp
        public const float NightVisibilityNoLamp = 40f;
        public const float StormVisibility = 50f;

        /// <summary>
        /// The mountain's mean fall, metres down per metre forward (TerrainGenerator's slope bias).
        /// The light is placed against it: see SlopeFacing.
        /// </summary>
        public const float SlopeGrade = 0.15f;

        // exp(-(d * k)^2) = 0.5 at d = visibility
        private const float HalfFogFactor = 0.8326f;

        private struct Key
        {
            public float Km;
            public float Elevation;
            public float Azimuth;
            public SkyColor Light;
            public float Intensity;
            public SkyColor Ambient;
            public SkyColor Horizon;

            public Key(float km, float elevation, float azimuth, SkyColor light, float intensity, SkyColor ambient, SkyColor horizon)
            {
                Km = km;
                Elevation = elevation;
                Azimuth = azimuth;
                Light = light;
                Intensity = intensity;
                Ambient = ambient;
                Horizon = horizon;
            }
        }

        // The sun comes up square across the run, so even a low dawn sun rakes the slope and
        // throws shadows over it, climbs, and sets ahead of the rider. It never starts behind
        // them: the slope faces downhill, and a low sun up the hill would not reach it at all.
        //
        // Levels are set so the slope's sunlit side stays just inside full white (ambient plus
        // sun times SlopeFacing, at most about 1.1 before the snow's own colour) and its shaded
        // side stays clearly darker. Snow lit past white loses all its shape.
        private static readonly Key[] SunKeys =
        {
            new Key(0.0f, 12f, 85f, new SkyColor(1.00f, 0.62f, 0.45f), 1.20f, new SkyColor(0.50f, 0.46f, 0.56f), new SkyColor(0.95f, 0.76f, 0.72f)),
            new Key(2.0f, 26f, 90f, new SkyColor(1.00f, 0.84f, 0.68f), 1.00f, new SkyColor(0.52f, 0.54f, 0.62f), new SkyColor(0.90f, 0.86f, 0.88f)),
            new Key(3.5f, 50f, 95f, new SkyColor(1.00f, 0.97f, 0.92f), 0.78f, new SkyColor(0.44f, 0.48f, 0.53f), new SkyColor(0.78f, 0.87f, 0.96f)),
            new Key(5.5f, 50f, 110f, new SkyColor(1.00f, 0.97f, 0.92f), 0.78f, new SkyColor(0.44f, 0.48f, 0.53f), new SkyColor(0.78f, 0.87f, 0.96f)),
            new Key(7.0f, 20f, 135f, new SkyColor(1.00f, 0.72f, 0.42f), 1.00f, new SkyColor(0.56f, 0.50f, 0.54f), new SkyColor(0.96f, 0.74f, 0.56f)),
            new Key(9.4f, 5f, 155f, new SkyColor(1.00f, 0.45f, 0.30f), 0.50f, new SkyColor(0.40f, 0.34f, 0.46f), new SkyColor(0.72f, 0.42f, 0.44f)),

            // Sunset: the light fades to nothing just before the moon takes over at NightStartKm
            new Key(NightStartKm, 3f, 160f, new SkyColor(0.80f, 0.40f, 0.40f), 0.02f, new SkyColor(0.22f, 0.22f, 0.34f), new SkyColor(0.20f, 0.14f, 0.24f))
        };

        private static readonly Key Moon = new Key(
            NightStartKm + BlendKm, 40f, 150f, new SkyColor(0.60f, 0.70f, 1.00f), 0.24f,
            new SkyColor(0.17f, 0.21f, 0.33f), new SkyColor(0.06f, 0.08f, 0.15f));

        /// <summary>
        /// The sky at a distance down the mountain. headlamp widens what the rider can see at night.
        /// </summary>
        public static SkyState Evaluate(float distanceKm, bool headlamp)
        {
            if (float.IsNaN(distanceKm) || distanceKm < 0f) distanceKm = 0f;

            SkyState state;
            if (distanceKm < NightStartKm)
            {
                state = Blend(distanceKm);
            }
            else
            {
                // The sun's last key and the moon share no direction: the light is all but out at
                // the switch, so only its colour and strength blend
                Key sunset = SunKeys[SunKeys.Length - 1];
                float t = Smooth((distanceKm - NightStartKm) / BlendKm);
                state = new SkyState
                {
                    LightElevation = Moon.Elevation,
                    LightAzimuth = Moon.Azimuth,
                    LightColor = SkyColor.Lerp(sunset.Light, Moon.Light, t),
                    LightIntensity = sunset.Intensity + (Moon.Intensity - sunset.Intensity) * t,
                    Ambient = SkyColor.Lerp(sunset.Ambient, Moon.Ambient, t),
                    Horizon = SkyColor.Lerp(sunset.Horizon, Moon.Horizon, t)
                };
            }

            state.Visibility = VisibilityAt(distanceKm, headlamp);
            state.Night = Smooth((distanceKm - (NightStartKm - BlendKm)) / (2f * BlendKm));
            return state;
        }

        private static SkyState Blend(float km)
        {
            int last = SunKeys.Length - 1;
            int i = 0;
            while (i < last - 1 && km >= SunKeys[i + 1].Km) i++;

            Key a = SunKeys[i];
            Key b = SunKeys[i + 1];
            float t = Smooth((km - a.Km) / (b.Km - a.Km));

            return new SkyState
            {
                LightElevation = a.Elevation + (b.Elevation - a.Elevation) * t,
                LightAzimuth = a.Azimuth + (b.Azimuth - a.Azimuth) * t,
                LightColor = SkyColor.Lerp(a.Light, b.Light, t),
                LightIntensity = a.Intensity + (b.Intensity - a.Intensity) * t,
                Ambient = SkyColor.Lerp(a.Ambient, b.Ambient, t),
                Horizon = SkyColor.Lerp(a.Horizon, b.Horizon, t)
            };
        }

        /// <summary>
        /// How squarely a light meets the mountain's mean slope: 0 when it skims along the snow
        /// or comes from behind the hill, 1 when it falls straight onto it. This is the factor
        /// the slope's direct light is multiplied by.
        /// </summary>
        public static float SlopeFacing(float elevationDegrees, float azimuthDegrees)
        {
            double elevation = elevationDegrees * Math.PI / 180.0;
            double azimuth = azimuthDegrees * Math.PI / 180.0;

            // The slope's normal is (0, 1, grade) normalised; the light travels along
            // (sin a cos e, -sin e, cos a cos e)
            double facing = (Math.Sin(elevation) - SlopeGrade * Math.Cos(azimuth) * Math.Cos(elevation))
                / Math.Sqrt(1.0 + SlopeGrade * SlopeGrade);
            return facing < 0.0 ? 0f : (float)facing;
        }

        /// <summary>
        /// How far the rider can see (metres): the phase's value, blended across each boundary.
        /// </summary>
        public static float VisibilityAt(float distanceKm, bool headlamp)
        {
            float night = headlamp ? NightVisibility : NightVisibilityNoLamp;

            float v = DawnVisibility;
            v += (MiddayVisibility - DawnVisibility) * Edge(distanceKm, MiddayStartKm);
            v += (DuskVisibility - MiddayVisibility) * Edge(distanceKm, DuskStartKm);
            v += (night - DuskVisibility) * Edge(distanceKm, NightStartKm);
            return v;
        }

        /// <summary>0 before a phase boundary, 1 after it, smooth across BlendKm either side.</summary>
        private static float Edge(float km, float boundary)
        {
            return Smooth((km - (boundary - BlendKm)) / (2f * BlendKm));
        }

        /// <summary>
        /// Exponential-squared fog density that hides half of an object at the given distance
        /// (and about 94% at twice that).
        /// </summary>
        public static float FogDensity(float visibility)
        {
            return HalfFogFactor / Math.Max(1f, visibility);
        }

        /// <summary>
        /// The fraction of an object's colour that survives exponential-squared fog of this density.
        /// </summary>
        public static float FogTransmittance(float density, float distance)
        {
            double x = density * distance;
            return (float)Math.Exp(-x * x);
        }

        private static float Smooth(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t * t * (3f - 2f * t);
        }
    }
}
