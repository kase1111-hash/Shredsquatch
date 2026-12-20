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
        public SkyColor Ambient;        // the sky's light from above: what lights the snow's shade
        public SkyColor Equator;        // the ambient light from the side: tree sides, trunks, the rider
        public SkyColor Ground;         // the ambient light from below: the bounce off the snow
        public SkyColor Horizon;        // fog colour, and the sky where it meets the land
        public SkyColor Zenith;         // the sky overhead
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
            public SkyColor Zenith;
            public SkyColor Equator;
            public SkyColor Ground;

            public Key(float km, float elevation, float azimuth, SkyColor light, float intensity, SkyColor ambient, SkyColor horizon, SkyColor zenith,
                SkyColor equator, SkyColor ground)
            {
                Km = km;
                Elevation = elevation;
                Azimuth = azimuth;
                Light = light;
                Intensity = intensity;
                Ambient = ambient;
                Horizon = horizon;
                Zenith = zenith;
                Equator = equator;
                Ground = ground;
            }
        }

        // The sun comes up square across the run, so even a low dawn sun rakes the slope and
        // throws shadows over it, climbs, and sets ahead of the rider. It never starts behind
        // them: the slope faces downhill, and a low sun up the hill would not reach it at all.
        //
        // Levels are worked out in linear light, which is what the project renders in (colours
        // here are display values and are converted on the way in; see ToLinear). Sunlit snow
        // on the mean slope lands just inside white at midday and takes the sun's colour at
        // dawn and dusk; snow lit past white loses its shape. Between, through the morning and
        // the afternoon, the sun is only a little warm, so the snow reads as a warm white and not
        // as sand or peach. By day the sunlit slope gets at
        // least 2.5 times the light of its shade (green, in linear light), so a bump turned to
        // the sun stands clear of one turned away. The shade is the ambient colour, a clear sky
        // blue (blue at least 0.2 over red) set against the warm sun: a lavender shade under an
        // orange sun adds up to one pink over the whole frame. The haze never goes grey either:
        // blended straight from blue to orange it would pass through grey, so dawn hands over
        // to the morning, and the afternoon to dusk, through a lilac haze (the keys at 1 and
        // 6.25 km; their other values are the midpoints of their neighbours, but for the sun's
        // colour, which is whiter than that).
        //
        // The ambient light is three colours, one per direction (EnvironmentController writes
        // them into the ambient probe, AmbientGradient), on each key's second line. Ambient is
        // the light from above, the snow's shade. Equator, from the side, lights tree sides,
        // trunks and the rider: the mean of Ambient and the haze, moved a third of the way to
        // a grey as bright, so an upright face is not washed sky blue. Ground, from below, is
        // the bounce off the sunlit snow, 0.8 of its colour; at sunset and under the moon it is
        // set by hand, a little darker than the light from above, so the night stays dark.
        // Midday's two keys share one set, and the lilac keys take the midpoints of their
        // neighbours for these too.
        private static readonly Key[] SunKeys =
        {
            new Key(0.0f, 24f, 85f, new SkyColor(1.00f, 0.74f, 0.32f), 2.15f, new SkyColor(0.43f, 0.49f, 0.69f), new SkyColor(0.93f, 0.70f, 0.60f), new SkyColor(0.32f, 0.42f, 0.78f),
                new SkyColor(0.66f, 0.60f, 0.64f), new SkyColor(0.74f, 0.62f, 0.58f)),
            // Dawn hands over to the morning through a lilac haze, not through grey
            new Key(1.0f, 29f, 88f, new SkyColor(1.00f, 0.86f, 0.60f), 1.83f, new SkyColor(0.47f, 0.54f, 0.74f), new SkyColor(0.86f, 0.74f, 0.84f), new SkyColor(0.31f, 0.47f, 0.83f),
                new SkyColor(0.66f, 0.66f, 0.73f), new SkyColor(0.75f, 0.67f, 0.65f)),
            new Key(2.0f, 34f, 90f, new SkyColor(1.00f, 0.90f, 0.68f), 1.50f, new SkyColor(0.50f, 0.58f, 0.79f), new SkyColor(0.78f, 0.84f, 0.93f), new SkyColor(0.30f, 0.52f, 0.88f),
                new SkyColor(0.66f, 0.71f, 0.81f), new SkyColor(0.76f, 0.72f, 0.71f)),
            new Key(3.5f, 40f, 95f, new SkyColor(1.00f, 0.93f, 0.70f), 1.10f, new SkyColor(0.54f, 0.64f, 0.84f), new SkyColor(0.70f, 0.82f, 0.95f), new SkyColor(0.20f, 0.46f, 0.88f),
                new SkyColor(0.65f, 0.73f, 0.84f), new SkyColor(0.73f, 0.75f, 0.78f)),
            new Key(5.5f, 40f, 110f, new SkyColor(1.00f, 0.93f, 0.70f), 1.10f, new SkyColor(0.54f, 0.64f, 0.84f), new SkyColor(0.70f, 0.82f, 0.95f), new SkyColor(0.20f, 0.46f, 0.88f),
                new SkyColor(0.65f, 0.73f, 0.84f), new SkyColor(0.73f, 0.75f, 0.78f)),
            // ...and the afternoon hands over to dusk the same way
            new Key(6.25f, 31f, 122.5f, new SkyColor(1.00f, 0.88f, 0.64f), 1.48f, new SkyColor(0.48f, 0.55f, 0.77f), new SkyColor(0.82f, 0.76f, 0.88f), new SkyColor(0.23f, 0.38f, 0.76f),
                new SkyColor(0.65f, 0.65f, 0.72f), new SkyColor(0.74f, 0.68f, 0.68f)),
            new Key(7.0f, 22f, 135f, new SkyColor(1.00f, 0.72f, 0.30f), 1.85f, new SkyColor(0.42f, 0.46f, 0.70f), new SkyColor(0.94f, 0.66f, 0.48f), new SkyColor(0.26f, 0.30f, 0.64f),
                new SkyColor(0.65f, 0.57f, 0.59f), new SkyColor(0.75f, 0.60f, 0.58f)),
            new Key(9.2f, 6f, 155f, new SkyColor(1.00f, 0.42f, 0.22f), 0.95f, new SkyColor(0.30f, 0.30f, 0.52f), new SkyColor(0.76f, 0.42f, 0.40f), new SkyColor(0.14f, 0.14f, 0.38f),
                new SkyColor(0.49f, 0.37f, 0.44f), new SkyColor(0.43f, 0.27f, 0.42f)),

            // Sunset: the light fades to nothing just before the moon takes over at NightStartKm
            new Key(NightStartKm, 3f, 160f, new SkyColor(0.80f, 0.40f, 0.40f), 0.02f, new SkyColor(0.24f, 0.25f, 0.40f), new SkyColor(0.20f, 0.14f, 0.24f), new SkyColor(0.06f, 0.07f, 0.18f),
                new SkyColor(0.22f, 0.20f, 0.28f), new SkyColor(0.18f, 0.19f, 0.31f))
        };

        private static readonly Key Moon = new Key(
            NightStartKm + BlendKm, 40f, 150f, new SkyColor(0.60f, 0.72f, 1.00f), 0.42f,
            new SkyColor(0.20f, 0.24f, 0.40f), new SkyColor(0.06f, 0.08f, 0.15f), new SkyColor(0.015f, 0.025f, 0.07f),
            new SkyColor(0.14f, 0.16f, 0.24f), new SkyColor(0.18f, 0.22f, 0.36f));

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
                    Equator = SkyColor.Lerp(sunset.Equator, Moon.Equator, t),
                    Ground = SkyColor.Lerp(sunset.Ground, Moon.Ground, t),
                    Horizon = SkyColor.Lerp(sunset.Horizon, Moon.Horizon, t),
                    Zenith = SkyColor.Lerp(sunset.Zenith, Moon.Zenith, t)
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
                Equator = SkyColor.Lerp(a.Equator, b.Equator, t),
                Ground = SkyColor.Lerp(a.Ground, b.Ground, t),
                Horizon = SkyColor.Lerp(a.Horizon, b.Horizon, t),
                Zenith = SkyColor.Lerp(a.Zenith, b.Zenith, t)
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
        /// A display (sRGB) colour component as the amount of light it stands for. The project
        /// renders in linear light, so this is what the lighting sums are done in.
        /// </summary>
        public static float ToLinear(float display)
        {
            if (display <= 0f) return 0f;
            return display <= 0.04045f ? display / 12.92f : MathF.Pow((display + 0.055f) / 1.055f, 2.4f);
        }

        /// <summary>
        /// The light falling on the mean slope in one colour channel, in linear light: the
        /// ambient plus the sun or moon where it faces them. 1 is as much as a white surface
        /// can show; the snow is a little under white, so slightly more than 1 still fits.
        /// </summary>
        public static float SlopeLight(SkyState sky, int channel)
        {
            float ambient = channel == 0 ? sky.Ambient.R : (channel == 1 ? sky.Ambient.G : sky.Ambient.B);
            float light = channel == 0 ? sky.LightColor.R : (channel == 1 ? sky.LightColor.G : sky.LightColor.B);
            return ToLinear(ambient) + sky.LightIntensity * SlopeFacing(sky.LightElevation, sky.LightAzimuth) * ToLinear(light);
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
