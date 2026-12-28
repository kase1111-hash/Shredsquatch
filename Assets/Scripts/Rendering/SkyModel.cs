using System;
using Shredsquatch.Terrain;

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

        // The sun or the moon as it is seen. It stands where the light comes from, but it goes on down behind the
        // mountains, and comes up from behind them, where a light would shine from under the snow
        public float DiscElevation;     // degrees above eye level
        public float DiscShow;          // 0-1: 0 only while it changes from the one to the other, out of sight
        public float Moon;              // 1 while it is the moon, 0 while it is the sun
        public int MoonNight;           // which night's moon: 1 on the first (SkyMoon.Lit)
    }

    /// <summary>
    /// The day the mountain lives through as the rider descends (DayCycle): dawn at the top,
    /// midday from 3 km, dusk from 6 km, night from 10 km, and a new dawn every DayCycle.DayKm, the moon
    /// going down and the sun coming up again across the turn of the day. Pure functions of
    /// distance, so the curves can be tested and tuned without a scene. EnvironmentController
    /// applies the result.
    /// </summary>
    public static class SkyModel
    {
        public const float MiddayStartKm = DayCycle.MiddayStartKm;
        public const float DuskStartKm = DayCycle.DuskStartKm;
        public const float NightStartKm = DayCycle.NightStartKm;

        /// <summary>
        /// Where the sky starts to repeat: half a kilometre before the first nightfall. From here
        /// on each DayCycle.DayKm of descent shows the same sky, so the first day is the only one
        /// that starts with the start line's dawn; the others start with a sunrise.
        /// </summary>
        public const float RepeatFromKm = NightStartKm - BlendKm;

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
        /// The bunny slope's fall, metres down per metre forward (CourseMap's grade for the first
        /// 600 m). Every run starts on it and the title screen looks down it, so the sky's
        /// backdrop is built for it (SkyDome, SkyFoothills) and tilted from it to the grade ahead.
        /// </summary>
        public const float StartGrade = (float)CourseMap.BunnyGrade;

        /// <summary>
        /// The main slope's fall past the bunny slope (CourseMap's grade from 1500 m), where most
        /// of every run is ridden. The light is placed against it: see SlopeFacing.
        /// </summary>
        public const float MainGrade = (float)CourseMap.MainGrade;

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
        // on the main slope lands just inside white at midday and takes the sun's colour at
        // dawn and dusk; snow lit past white loses its shape. Between, through the morning and
        // the afternoon, the sun is only a little warm, so the snow reads as a warm white and not
        // as sand or peach. By day the sunlit slope gets at
        // least 2.5 times the light of its shade (green, in linear light), so a bump turned to
        // the sun stands clear of one turned away. The shade is the ambient colour, a clear sky
        // blue (blue at least 0.2 over red) set against the warm sun: a lavender shade under an
        // orange sun adds up to one pink over the whole frame. The haze never goes grey either:
        // blended straight from blue to orange it would pass through grey, so dawn hands over
        // to the morning, and the afternoon to dusk, through a lilac haze (the keys at 1 and
        // 6.25 km; their light and their ambient light are the midpoints of their neighbours, but for
        // the sun's colour, which is whiter than that). The sky and the haze are a good deal more
        // colourful than the snow: they fill half the frame, and pale ones made all of it look washed.
        //
        // The ambient light is three colours, one per direction (EnvironmentController writes
        // them into the ambient probe, AmbientGradient), on each key's second line. Ambient is
        // the light from above, the snow's shade. Equator, from the side, lights tree sides,
        // trunks and the rider: the mean of Ambient and a paler haze than is drawn, moved a third of the way to
        // a grey as bright, so an upright face is not washed sky blue. Ground, from below, is
        // the bounce off the sunlit snow, 0.8 of its colour; at sunset and under the moon it is
        // set by hand, a little darker than the light from above, so the night stays dark.
        // Midday's two keys share one set, and the lilac keys take the midpoints of their
        // neighbours for these too.
        private static readonly Key[] SunKeys =
        {
            new Key(0.0f, 24f, 85f, new SkyColor(1.00f, 0.74f, 0.32f), 2.15f, new SkyColor(0.43f, 0.49f, 0.69f), new SkyColor(0.96f, 0.66f, 0.50f), new SkyColor(0.22f, 0.36f, 0.78f),
                new SkyColor(0.66f, 0.60f, 0.64f), new SkyColor(0.74f, 0.62f, 0.58f)),
            // Dawn hands over to the morning through a lilac haze, not through grey
            new Key(1.0f, 29f, 88f, new SkyColor(1.00f, 0.86f, 0.60f), 1.83f, new SkyColor(0.47f, 0.54f, 0.74f), new SkyColor(0.88f, 0.67f, 0.86f), new SkyColor(0.22f, 0.41f, 0.84f),
                new SkyColor(0.66f, 0.66f, 0.73f), new SkyColor(0.75f, 0.67f, 0.65f)),
            new Key(2.0f, 34f, 90f, new SkyColor(1.00f, 0.90f, 0.68f), 1.50f, new SkyColor(0.50f, 0.58f, 0.79f), new SkyColor(0.70f, 0.80f, 0.95f), new SkyColor(0.21f, 0.47f, 0.88f),
                new SkyColor(0.66f, 0.71f, 0.81f), new SkyColor(0.76f, 0.72f, 0.71f)),
            new Key(3.5f, 40f, 95f, new SkyColor(1.00f, 0.93f, 0.70f), 1.10f, new SkyColor(0.54f, 0.64f, 0.84f), new SkyColor(0.62f, 0.78f, 0.95f), new SkyColor(0.16f, 0.42f, 0.88f),
                new SkyColor(0.65f, 0.73f, 0.84f), new SkyColor(0.73f, 0.75f, 0.78f)),
            new Key(5.5f, 40f, 110f, new SkyColor(1.00f, 0.93f, 0.70f), 1.10f, new SkyColor(0.54f, 0.64f, 0.84f), new SkyColor(0.62f, 0.78f, 0.95f), new SkyColor(0.16f, 0.42f, 0.88f),
                new SkyColor(0.65f, 0.73f, 0.84f), new SkyColor(0.73f, 0.75f, 0.78f)),
            // ...and the afternoon hands over to dusk the same way
            // (The dusk keys' light keeps sunlit snow inside white up to a grade of 0.36, and all but its red on the couloir's 0.46 drop-in)
            new Key(6.25f, 31f, 122.5f, new SkyColor(1.00f, 0.88f, 0.64f), 1.35f, new SkyColor(0.48f, 0.55f, 0.77f), new SkyColor(0.82f, 0.70f, 0.89f), new SkyColor(0.17f, 0.32f, 0.76f),
                new SkyColor(0.65f, 0.65f, 0.72f), new SkyColor(0.74f, 0.68f, 0.68f)),
            new Key(7.0f, 22f, 135f, new SkyColor(1.00f, 0.72f, 0.30f), 1.62f, new SkyColor(0.42f, 0.46f, 0.70f), new SkyColor(0.95f, 0.64f, 0.42f), new SkyColor(0.19f, 0.24f, 0.64f),
                new SkyColor(0.65f, 0.57f, 0.59f), new SkyColor(0.75f, 0.60f, 0.58f)),
            new Key(9.2f, 6f, 155f, new SkyColor(1.00f, 0.42f, 0.22f), 0.95f, new SkyColor(0.30f, 0.30f, 0.52f), new SkyColor(0.76f, 0.42f, 0.40f), new SkyColor(0.14f, 0.14f, 0.38f),
                new SkyColor(0.49f, 0.37f, 0.44f), new SkyColor(0.43f, 0.27f, 0.42f)),

            // Sunset: the light fades to nothing just before the moon takes over at NightStartKm
            new Key(NightStartKm, 3f, 160f, new SkyColor(0.80f, 0.40f, 0.40f), 0.02f, new SkyColor(0.24f, 0.25f, 0.40f), new SkyColor(0.20f, 0.14f, 0.24f), new SkyColor(0.06f, 0.07f, 0.18f),
                new SkyColor(0.22f, 0.20f, 0.28f), new SkyColor(0.18f, 0.19f, 0.31f))
        };

        // The night and the turn of the day, from the first sunset (NightStartKm) to a kilometre
        // into the next day, where the day's own keys take over again (the second of SunKeys,
        // a day later). The moon's rise is measured from the sunset and its setting back from the
        // dawn (DayCycle.DayKm), so a longer day only holds the moon longer. How high the moon stands is its own curve
        // (PlaceDisc), not the keys'. The light can only swing round while it is too dim to see it move: just
        // after sunset, to where the moon will show, and between the moonset and first light, to
        // where the sun will come up, ahead and to the left like the moon. Every other change is
        // slow enough that 10 m of riding moves nothing by more than SkyModelTests allows.
        private static readonly Key Sunset = SunKeys[SunKeys.Length - 1];

        // It stands low enough to be in the picture while riding, in a tall phone's too. So low it falls on the snow less
        // squarely than a high one would, and is the stronger for it: the slope is as bright as under a moon at 40 degrees
        private static readonly Key Moon = new Key(
            NightStartKm + 0.64f, 19f, 160f, new SkyColor(0.60f, 0.72f, 1.00f), 0.675f,
            new SkyColor(0.20f, 0.24f, 0.40f), new SkyColor(0.06f, 0.08f, 0.15f), new SkyColor(0.015f, 0.025f, 0.07f),
            new SkyColor(0.14f, 0.16f, 0.24f), new SkyColor(0.18f, 0.22f, 0.36f));

        private static readonly Key[] NightKeys =
        {
            Sunset,

            // In the dark the light swings the little way to the moon, keeping the sunset's colours
            new Key(NightStartKm + 0.08f, LowestLight, 158f, Sunset.Light, 0.045f, new SkyColor(0.26f, 0.27f, 0.42f), Sunset.Horizon, Sunset.Zenith,
                Sunset.Equator, Sunset.Ground),

            // The moon comes over the hills, and until it stands clear of them the last of the dusk lights the snow too
            new Key(NightStartKm + 0.28f, LowestLight, 158.5f, new SkyColor(0.80f, 0.62f, 0.65f), 0.305f, new SkyColor(0.32f, 0.33f, 0.52f), new SkyColor(0.15f, 0.12f, 0.22f), new SkyColor(0.045f, 0.055f, 0.14f),
                new SkyColor(0.25f, 0.24f, 0.36f), new SkyColor(0.28f, 0.29f, 0.45f)),
            new Key(NightStartKm + 0.51f, LowestLight, 159f, new SkyColor(0.62f, 0.72f, 0.94f), 0.605f, new SkyColor(0.29f, 0.325f, 0.53f), new SkyColor(0.10f, 0.10f, 0.18f), new SkyColor(0.025f, 0.035f, 0.10f),
                new SkyColor(0.215f, 0.23f, 0.35f), new SkyColor(0.26f, 0.295f, 0.475f)),

            // It shows, and drifts on across the sky ahead
            Moon,
            At(Moon, DayCycle.DayKm - 1.10f, 164.5f),

            // It goes down ahead of the rider and fades, slowly, with a grey light over the land in its place, and then comes
            // the darkest of the night
            new Key(DayCycle.DayKm - 0.98f, LowestLight, 165f, new SkyColor(0.60f, 0.72f, 0.99f), 0.52f, new SkyColor(0.265f, 0.31f, 0.485f), new SkyColor(0.065f, 0.085f, 0.158f), new SkyColor(0.017f, 0.028f, 0.075f),
                new SkyColor(0.19f, 0.215f, 0.315f), new SkyColor(0.24f, 0.28f, 0.44f)),
            new Key(DayCycle.DayKm - 0.80f, LowestLight, 165.5f, new SkyColor(0.63f, 0.70f, 0.94f), 0.29f, new SkyColor(0.265f, 0.305f, 0.478f), new SkyColor(0.065f, 0.08f, 0.155f), new SkyColor(0.016f, 0.026f, 0.072f),
                new SkyColor(0.19f, 0.21f, 0.315f), new SkyColor(0.24f, 0.275f, 0.435f)),
            new Key(DayCycle.DayKm - 0.6f, LowestLight, 166f, new SkyColor(0.70f, 0.66f, 0.80f), 0.04f, new SkyColor(0.17f, 0.20f, 0.36f), new SkyColor(0.07f, 0.07f, 0.15f), new SkyColor(0.014f, 0.022f, 0.065f),
                new SkyColor(0.12f, 0.13f, 0.21f), new SkyColor(0.15f, 0.18f, 0.31f)),

            // First light: a dim glow low ahead and to the left, the haze turning violet
            new Key(DayCycle.DayKm - 0.45f, 2f, 140f, new SkyColor(0.78f, 0.60f, 0.68f), 0.045f, new SkyColor(0.18f, 0.21f, 0.37f), new SkyColor(0.16f, 0.12f, 0.22f), new SkyColor(0.025f, 0.035f, 0.11f),
                new SkyColor(0.14f, 0.14f, 0.22f), new SkyColor(0.16f, 0.18f, 0.31f)),

            // Sunrise: a red sun climbing out of a rose haze
            new Key(DayCycle.DayKm + 0.2f, 8f, 128f, new SkyColor(1.00f, 0.55f, 0.30f), 0.85f, new SkyColor(0.34f, 0.38f, 0.58f), new SkyColor(0.90f, 0.58f, 0.52f), new SkyColor(0.18f, 0.24f, 0.56f),
                new SkyColor(0.58f, 0.48f, 0.53f), new SkyColor(0.56f, 0.42f, 0.44f)),

            // ...and into the morning, a day after the first
            At(SunKeys[1], DayCycle.DayKm + SunKeys[1].Km)
        };

        /// <summary>Where the night keys hand back to the day's: the morning key, a day on.</summary>
        private static readonly float NightKeysEndKm = NightKeys[NightKeys.Length - 1].Km;

        private static Key At(Key key, float km)
        {
            key.Km = km;
            return key;
        }

        private static Key At(Key key, float km, float azimuth)
        {
            key.Km = km;
            key.Azimuth = azimuth;
            return key;
        }

        #region The sun and the moon as they are seen

        /// <summary>
        /// Degrees the moon's light comes down at, at the least: while the moon itself is lower, its light rakes the snow
        /// from here, and there is little of it.
        /// </summary>
        public const float LowestLight = 4f;

        /// <summary>Degrees the moon stands at when it has risen and before it sets, and how much higher it gets between the two.</summary>
        public const float MoonHeight = 20f, MoonArc = 1.5f;

        // How far down the sun and the moon go: behind the hills ahead on any slope there is at that hour (degrees)
        private const float SunSunk = -12f, MoonSunk = -16f;

        // The sun leaves its light's height at the last dusk key and is gone just before the night. The moon comes up from
        // there on, goes down before the first light, and the sun joins its light again at the sunrise key
        private const float SunGoesKm = 9.2f, SunGoneKm = 9.92f;
        private const float MoonComesKm = NightStartKm + 0.02f, MoonUpKm = NightStartKm + 0.68f;
        private const float MoonGoesKm = DayCycle.DayKm - 0.98f, MoonGoneKm = DayCycle.DayKm - 0.56f;
        private const float SunComesKm = DayCycle.DayKm - 0.40f, SunUpKm = DayCycle.DayKm + 0.16f;

        /// <summary>Degrees the moon stands above eye level at a km of the timeline: up, slowly over, and down.</summary>
        private static float MoonElevation(float km)
        {
            float up = Smooth((km - MoonComesKm) / (MoonUpKm - MoonComesKm));
            float down = Smooth((km - MoonGoesKm) / (MoonGoneKm - MoonGoesKm));
            float over = Clamp01((km - MoonUpKm) / (MoonGoesKm - MoonUpKm));
            return MoonSunk + (MoonHeight - MoonSunk) * (up - down) + MoonArc * MathF.Sin(over * MathF.PI);
        }

        // Where the disc is and which it is. By day it is just where the light comes from
        private static void PlaceDisc(ref SkyState state, float km)
        {
            state.DiscElevation = state.LightElevation;
            state.DiscShow = 1f;

            float ofDay = km > NightKeysEndKm ? km - DayCycle.DayKm : km;
            if (ofDay > SunGoesKm && ofDay < NightStartKm)
            {
                state.DiscElevation += (SunSunk - state.LightElevation) * Smooth((ofDay - SunGoesKm) / (SunGoneKm - SunGoesKm));
                state.DiscShow = Smooth((NightStartKm - 0.01f - ofDay) / 0.04f);
            }
            else if (km >= NightStartKm && km < DayCycle.DayKm - 0.48f)
            {
                state.Moon = 1f;
                state.DiscElevation = MoonElevation(km);
                state.DiscShow = Smooth((km - NightStartKm - 0.045f) / 0.05f) * Smooth((DayCycle.DayKm - 0.575f - km) / 0.05f);

                // Its light comes from where it stands, and never from lower than LowestLight
                if (km > NightStartKm + 0.08f && km < DayCycle.DayKm - 0.6f) state.LightElevation = Math.Max(LowestLight, state.DiscElevation);
            }
            else if (km >= NightStartKm && km < SunUpKm)
            {
                state.DiscElevation += (SunSunk - state.LightElevation) * (1f - Smooth((km - SunComesKm) / (SunUpKm - SunComesKm)));
                state.DiscShow = Smooth((km - SunComesKm + 0.04f) / 0.05f);
            }
        }

        #endregion

        /// <summary>
        /// The sky at a distance down the mountain. headlamp widens what the rider can see at night.
        /// </summary>
        public static SkyState Evaluate(float distanceKm, bool headlamp)
        {
            float km = Timeline(distanceKm);

            SkyState state;
            if (km < NightStartKm) state = Blend(SunKeys, km);
            else if (km < NightKeysEndKm) state = Blend(NightKeys, km);
            else state = Blend(SunKeys, km - DayCycle.DayKm);

            state.Visibility = VisibilityOnTimeline(km, headlamp);
            state.Night = NightOnTimeline(km);
            PlaceDisc(ref state, km);
            state.MoonNight = DayCycle.DayAt(distanceKm);
            return state;
        }

        /// <summary>
        /// Where a distance falls on the sky's own timeline: the distance itself up to
        /// RepeatFromKm, then round and round the same day from there. A distance that is not a
        /// number, negative or infinite counts as the start line.
        /// </summary>
        public static float Timeline(float distanceKm)
        {
            if (!(distanceKm > 0f) || float.IsInfinity(distanceKm)) return 0f;
            if (distanceKm < RepeatFromKm) return distanceKm;
            return RepeatFromKm + (distanceKm - RepeatFromKm) % DayCycle.DayKm;
        }

        // 0 by day, 1 at night: in over the kilometre around nightfall, out over the one
        // around the new dawn
        private static float NightOnTimeline(float km)
        {
            return Edge(km, NightStartKm) - Edge(km, DayCycle.DayKm);
        }

        private static SkyState Blend(Key[] keys, float km)
        {
            int last = keys.Length - 1;
            int i = 0;
            while (i < last - 1 && km >= keys[i + 1].Km) i++;

            Key a = keys[i];
            Key b = keys[i + 1];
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
        /// How squarely a light meets the main slope (MainGrade): 0 when it skims along the snow
        /// or comes from behind the hill, 1 when it falls straight onto it. This is the factor
        /// the slope's direct light is multiplied by.
        /// </summary>
        public static float SlopeFacing(float elevationDegrees, float azimuthDegrees)
        {
            return SlopeFacing(elevationDegrees, azimuthDegrees, MainGrade);
        }

        /// <summary>The same for a slope of any grade (metres down per metre forward).</summary>
        public static float SlopeFacing(float elevationDegrees, float azimuthDegrees, float grade)
        {
            double elevation = elevationDegrees * Math.PI / 180.0;
            double azimuth = azimuthDegrees * Math.PI / 180.0;

            // The slope's normal is (0, 1, grade) normalised; the light travels along
            // (sin a cos e, -sin e, cos a cos e)
            double facing = (Math.Sin(elevation) - grade * Math.Cos(azimuth) * Math.Cos(elevation))
                / Math.Sqrt(1.0 + grade * grade);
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
        /// The light falling on the main slope in one colour channel, in linear light: the
        /// ambient plus the sun or moon where it faces them. 1 is as much as a white surface
        /// can show; the snow is a little under white, so slightly more than 1 still fits.
        /// </summary>
        public static float SlopeLight(SkyState sky, int channel)
        {
            return SlopeLight(sky, channel, MainGrade);
        }

        /// <summary>The same on a slope of any grade.</summary>
        public static float SlopeLight(SkyState sky, int channel, float grade)
        {
            float ambient = channel == 0 ? sky.Ambient.R : (channel == 1 ? sky.Ambient.G : sky.Ambient.B);
            float light = channel == 0 ? sky.LightColor.R : (channel == 1 ? sky.LightColor.G : sky.LightColor.B);
            return ToLinear(ambient) + sky.LightIntensity * SlopeFacing(sky.LightElevation, sky.LightAzimuth, grade) * ToLinear(light);
        }

        /// <summary>
        /// How far the rider can see (metres): the phase's value, blended across each boundary.
        /// </summary>
        public static float VisibilityAt(float distanceKm, bool headlamp)
        {
            return VisibilityOnTimeline(Timeline(distanceKm), headlamp);
        }

        private static float VisibilityOnTimeline(float km, bool headlamp)
        {
            float night = headlamp ? NightVisibility : NightVisibilityNoLamp;
            float day = DayCycle.DayKm;

            float v = DawnVisibility;
            v += (MiddayVisibility - DawnVisibility) * Edge(km, MiddayStartKm);
            v += (DuskVisibility - MiddayVisibility) * Edge(km, DuskStartKm);
            v += (night - DuskVisibility) * Edge(km, NightStartKm);

            // The next day, as far as the timeline reaches before it repeats
            v += (DawnVisibility - night) * Edge(km, day);
            v += (MiddayVisibility - DawnVisibility) * Edge(km, day + MiddayStartKm);
            v += (DuskVisibility - MiddayVisibility) * Edge(km, day + DuskStartKm);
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

        private static float Clamp01(float t)
        {
            return t < 0f ? 0f : (t > 1f ? 1f : t);
        }

        private static float Smooth(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t * t * (3f - 2f * t);
        }
    }
}
