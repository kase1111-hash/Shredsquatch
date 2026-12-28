using System;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The weather over the mountain: the one the player asks for on the display page, or the mountain's own, which
    /// comes and goes in spells along the way down, another each run. It changes how far the rider sees, how closed the
    /// sky is and how heavily it snows, and never lets anyone see further than the hour does (SkyModel). The flakes that
    /// always fall go on falling in all of it, and none of it pushes the rider: that is Storm Mode's wind alone
    /// (StormDirector). Pure functions of the run's seed and place; EnvironmentController applies them.
    /// </summary>
    public static class WeatherRules
    {
        #region What each looks like

        /// <summary>No weather, and no fog that is asked for, ever takes the rider's sight below this (m): as dark as a night without the headlamp.</summary>
        public const float LeastVisibility = 40f;

        /// <summary>How far one sees (m) in each fog on the FOG row, and in the weathers that bring some of their own.</summary>
        public const float LightFog = 110f, ThickFog = 70f, DenseFog = 45f;
        public const float FogWeather = 80f, SnowstormWeather = 60f, SnowfallWeather = 150f;

        /// <summary>How closed the sky is: hills and sun still show through light fog, nothing does through dense.</summary>
        public const float LightOvercast = 0.8f, ThickOvercast = 0.95f, DenseOvercast = 1f;
        public const float FogOvercast = 0.92f, SnowstormOvercast = 0.95f, SnowfallOvercast = 0.45f;

        /// <summary>A snowstorm has this much of Storm Mode's look, and its snow drifts by this much (m/s).</summary>
        public const float SnowstormLook = 0.85f, SnowstormDrift = 2.5f;

        /// <summary>The snowstorm's grains and the bigger flakes among them.</summary>
        private const float SnowstormSnow = 0.6f;

        /// <summary>
        /// The weather over a place: metres down the run, at courseZ, where the hour (and the clear air over the light show and
        /// the ice river) lets the rider see sight metres. A weather and a fog that are asked for are there everywhere; the
        /// natural one leaves the light show and the river their clear air.
        /// </summary>
        public static WeatherNow At(WeatherChoice weather, FogChoice fog, int seed, double metres, double courseZ, float sight)
        {
            WeatherNow now;
            switch (weather)
            {
                case WeatherChoice.Clear:
                    now = Clear(sight);
                    break;
                case WeatherChoice.Snowfall:
                    now = Of(weather, sight, SnowfallWeather, 1f, seed);
                    break;
                case WeatherChoice.Fog:
                    // The FOG row says how thick this one is, where it says anything
                    now = Of(weather, sight, fog == FogChoice.Natural ? FogWeather : Cap(fog), 1f, seed);
                    break;
                case WeatherChoice.Snowstorm:
                    now = Of(weather, sight, SnowstormWeather, 1f, seed);
                    break;
                default:
                    now = Natural(seed, metres, courseZ, sight);
                    break;
            }
            now.Visibility = Thicken(fog, now.Visibility);
            now.Overcast = Math.Max(now.Overcast, OvercastOf(fog));
            return now;
        }

        /// <summary>How far one sees through a fog on the FOG row (m), as far as you like for the natural one.</summary>
        public static float Cap(FogChoice fog)
        {
            switch (fog)
            {
                case FogChoice.Light: return LightFog;
                case FogChoice.Thick: return ThickFog;
                case FogChoice.Dense: return DenseFog;
                default: return float.MaxValue;
            }
        }

        public static float OvercastOf(FogChoice fog)
        {
            switch (fog)
            {
                case FogChoice.Light: return LightOvercast;
                case FogChoice.Thick: return ThickOvercast;
                case FogChoice.Dense: return DenseOvercast;
                default: return 0f;
            }
        }

        /// <summary>How far one sees (m) where it was sight, with that fog as well: only ever nearer. All that Storm Mode takes from the two rows.</summary>
        public static float Thicken(FogChoice fog, float sight) => Math.Min(sight, Cap(fog));

        private static WeatherNow Clear(float sight) => new WeatherNow { Visibility = sight };

        // So much (0-1) of a weather, in which one sees cap metres at its thickest
        private static WeatherNow Of(WeatherChoice weather, float sight, float cap, float share, int seed)
        {
            WeatherNow now = Clear(sight);
            now.Visibility = sight + (Math.Min(sight, Math.Max(LeastVisibility, cap)) - sight) * share;
            switch (weather)
            {
                case WeatherChoice.Snowfall:
                    now.Overcast = SnowfallOvercast * share;
                    now.Snow = share;
                    break;
                case WeatherChoice.Fog:
                    now.Overcast = FogOvercast * share;
                    break;
                case WeatherChoice.Snowstorm:
                    now.Overcast = SnowstormOvercast * share;
                    now.Storm = SnowstormLook * share;
                    now.Snow = SnowstormSnow * share;
                    now.Drift = SnowstormDrift * share * ((seed & 2) != 0 ? 1f : -1f);
                    break;
            }
            return now;
        }

        #endregion

        #region The mountain's own

        /// <summary>The first metres of every run are clear.</summary>
        public const double ClearFrom = 1000;

        /// <summary>One spell of weather to the next (m), each beginning up to SpellJitter sooner or later than that.</summary>
        public const double SpellLength = 1300, SpellJitter = 300;

        /// <summary>A spell comes and goes over this much (m).</summary>
        public const double SpellBlend = 220;

        /// <summary>A snowstorm is no longer than this (m), and none comes before a run is this far on.</summary>
        public const double LongestSnowstorm = 650, NoSnowstormBefore = 4000;

        /// <summary>The nearest one ever sees by day in the mountain's own weather (m).</summary>
        public const float NaturalLeast = 80f;

        /// <summary>How often a spell is each kind of weather; the rest are clear.</summary>
        public const double SnowfallShare = 0.26, FogShare = 0.22, SnowstormShare = 0.07;

        private const int SaltWeatherKind = 470, SaltWeatherStart = 471, SaltWeatherStrength = 472;

        /// <summary>
        /// The mountain's own weather metres down a run with this seed: most of the way it is clear. It goes by the way ridden and
        /// not by the clock, so a run that is paused, or taken up again, has the weather it had.
        /// </summary>
        public static WeatherNow Natural(int seed, double metres, double courseZ, float sight)
        {
            WeatherChoice kind = SpellAt(seed, metres, out double share, out double strength);
            if (kind == WeatherChoice.Clear || share <= 0.0) return Clear(sight);

            share *= (1.0 - LightShowSight.ShareAt(courseZ)) * (1.0 - IceRiverSight.ShareAt(courseZ));
            switch (kind)
            {
                case WeatherChoice.Snowfall:
                    return Of(kind, sight, SnowfallWeather, (float)(share * (0.6 + 0.4 * strength)), seed);
                case WeatherChoice.Fog:
                    return Of(kind, sight, (float)(LightFog + (NaturalLeast - LightFog) * strength), (float)share, seed);
                default:
                    return Of(kind, sight, NaturalLeast, (float)(share * (0.75 + 0.25 * strength)), seed);
            }
        }

        /// <summary>
        /// The spell a run with this seed is in metres down it: its kind (Clear, Snowfall, Fog or Snowstorm), how much of it there is just
        /// here (0-1, coming and going at its ends) and how strong it is (0-1).
        /// </summary>
        public static WeatherChoice SpellAt(int seed, double metres, out double share, out double strength)
        {
            share = strength = 0.0;
            if (!(metres > ClearFrom) || double.IsInfinity(metres)) return WeatherChoice.Clear;

            int spell = (int)Math.Min(int.MaxValue - 2, metres / SpellLength);
            if (metres < SpellStart(seed, spell)) spell--;
            else if (metres >= SpellStart(seed, spell + 1)) spell++;

            WeatherChoice kind = KindOf(seed, spell);
            if (kind == WeatherChoice.Clear) return kind;

            double from = SpellStart(seed, spell), to = SpellStart(seed, spell + 1);
            if (kind == WeatherChoice.Snowstorm && to - from > LongestSnowstorm)
            {
                double middle = (from + to) * 0.5;
                from = middle - LongestSnowstorm * 0.5;
                to = middle + LongestSnowstorm * 0.5;
            }
            share = TerrainFeatures.Smooth(from, from + SpellBlend, metres) * (1.0 - TerrainFeatures.Smooth(to - SpellBlend, to, metres));
            strength = Roll(seed, spell, SaltWeatherStrength);
            return kind;
        }

        /// <summary>Where a run's spell begins (m down the run); the first is the clear start.</summary>
        public static double SpellStart(int seed, int spell)
        {
            if (spell <= 0) return 0.0;
            return spell * SpellLength + (Roll(seed, spell, SaltWeatherStart) * 2.0 - 1.0) * SpellJitter;
        }

        private static WeatherChoice KindOf(int seed, int spell)
        {
            WeatherChoice kind = Rolled(seed, spell);

            // The same twice running would be one that never ends
            return kind != WeatherChoice.Clear && kind == Rolled(seed, spell - 1) ? WeatherChoice.Clear : kind;
        }

        private static WeatherChoice Rolled(int seed, int spell)
        {
            if (spell <= 0) return WeatherChoice.Clear;
            double roll = Roll(seed, spell, SaltWeatherKind);
            if (roll < SnowfallShare) return WeatherChoice.Snowfall;
            if (roll < SnowfallShare + FogShare) return WeatherChoice.Fog;
            if (roll >= SnowfallShare + FogShare + SnowstormShare) return WeatherChoice.Clear;
            return SpellStart(seed, spell) < NoSnowstormBefore ? WeatherChoice.Snowfall : WeatherChoice.Snowstorm;
        }

        // 0 to 1, less than 1
        private static double Roll(int seed, int spell, int salt) => (TerrainFeatures.Hash(seed, spell, 0, salt) >> 8) * (1.0 / 16777216.0);

        #endregion

        #region How far is drawn

        /// <summary>Of anything this many times the visibility away the fog has left less than a hundredth part.</summary>
        public const float DrawnPerSight = 2.6f;

        /// <summary>The nearest the end of what is drawn ever comes (m): clear of the shadows' own reach.</summary>
        public const float LeastDrawn = 105f;

        // The sky is closed enough to end the picture in from here, and wholly there: under an open one a hill that has gone
        // the colour of the haze still stands out against the blue
        private const float OpenSky = 0.35f, ClosedSky = 0.8f;

        /// <summary>
        /// How far the camera draws (m) where the rider sees sight metres under a sky this closed (0-1): full in clear weather, and only
        /// as far as there is anything to see in fog. It saves the drawing of everything beyond. Never nearer than least.
        /// </summary>
        public static float DrawnTo(float sight, float overcast, float full, float least = LeastDrawn)
        {
            if (!(sight > 0f)) return full;
            float near = Math.Min(full, Math.Max(least, sight * DrawnPerSight));
            return full + (near - full) * (float)TerrainFeatures.Smooth(OpenSky, ClosedSky, overcast);
        }

        #endregion
    }
}
