using System;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The dust a board leaves hanging over the snow, as plain arithmetic: how many puffs a second (by
    /// speed, how hard it carves or brakes, and the snow), how many a landing or a fall throws up,
    /// how one opens and fades, and how much of the picture they may cover. The powder off the
    /// groomed runs gives the most; ice, rails and floors give none. Looks only: nothing here
    /// changes how the snow rides. DustCloud flies and draws them.
    /// </summary>
    public static class SnowDustRules
    {
        /// <summary>Puffs alive at most, and on a phone.</summary>
        public const int Capacity = 96;
        public const int LightCapacity = 56;

        /// <summary>km/h: a board running flat raises nothing below FlatFromKmh, a carving or braking one below CarveFromKmh; the full rates come at FullKmh.</summary>
        public const float FlatFromKmh = 18f;
        public const float CarveFromKmh = 15f;
        public const float FullKmh = 100f;

        /// <summary>Puffs a second in powder at FullKmh: running flat, and on top of that for a hard carve, a deep one, a brake.</summary>
        public const float FlatRate = 50f;
        public const float CarveRate = 28f;
        public const float DeepRate = 24f;
        public const float BrakeRate = 40f;

        /// <summary>A phone gets this share of every rate: with LightCapacity puffs, its plume is as long and half as thick.</summary>
        public const float LightRate = 0.55f;

        /// <summary>And this share while a board trail is being laid, so the dust veils it without hiding it.</summary>
        public const float TrailShare = 0.6f;

        /// <summary>A groomed run has this share of the powder's loose snow.</summary>
        public const float GroomedShare = 0.55f;

        /// <summary>Share of the board's speed a puff leaves with (or it would be out of the picture at once), what the air takes of it (1/s), how fast it sinks (m/s) and how much of the wind it takes.</summary>
        public const float Carry = 0.86f;
        public const float Drag = 2.4f;
        public const float Settle = 0.35f;
        public const float WindShare = 0.6f;

        /// <summary>Seconds a puff lives; metres across as it leaves the board and as it goes.</summary>
        public const float LifeMin = 0.7f;
        public const float LifeMax = 1.2f;
        public const float SizeStart = 0.34f;
        public const float SizeEnd = 1.35f;

        /// <summary>m/s away from the board, and up.</summary>
        public const float OutSpeed = 2.6f;
        public const float UpSpeed = 1.6f;

        /// <summary>How thick one puff is at its middle; seconds until it is; the metres over the snow in which it thins out to nothing.</summary>
        public const float Alpha = 0.72f;
        public const float FadeIn = 0.05f;
        public const float GroundFade = 0.3f;

        /// <summary>The most a board raises in one frame.</summary>
        public const int MaxPerFrame = 4;

        /// <summary>Shorter airs than this land without a sound, and without a puff.</summary>
        public const float LandingAir = 0.25f;
        public const float FullLandingAir = 1.5f;
        public const float LandingLife = 1.5f;

        /// <summary>A stomp's extra puffs; a graze's; those where a slide comes to rest.</summary>
        public const int StompPuffs = 4;
        public const int GrazePuffs = 5;
        public const int RestPuffs = 6;

        /// <summary>m/s: a body sliding this fast throws up the most, SlideFullRate a second.</summary>
        public const float SlideFullSpeed = 18f;
        public const float SlideFullRate = 34f;

        /// <summary>A sliding body's Strength.</summary>
        public const float SlideStrength = 0.7f;

        /// <summary>How much of a surface's loose snow there is, 0 to 1.</summary>
        public static float SurfaceShare(DustSurface surface)
        {
            switch (surface)
            {
                case DustSurface.Powder: return 1f;
                case DustSurface.Groomed: return GroomedShare;
                default: return 0f;
            }
        }

        /// <summary>
        /// Puffs a second for a board at kmh leaning leanDeg (either way), a deep carve's share deep
        /// (0 to 1), braking or not. A brake is a skid, never a carve.
        /// </summary>
        public static float Rate(float kmh, float leanDeg, float deep, bool braking, DustSurface surface)
        {
            float share = SurfaceShare(surface);
            if (!(share > 0f) || !(kmh > CarveFromKmh)) return 0f;

            float flat = FlatRate * MathF.Pow(Clamp01((kmh - FlatFromKmh) / (FullKmh - FlatFromKmh)), 0.55f);
            float hard = Clamp01((kmh - CarveFromKmh) / (FullKmh - CarveFromKmh));
            float work = braking
                ? BrakeRate * MathF.Sqrt(hard)
                : (CarveRate * TrackProfile.CarveFactor(leanDeg) + DeepRate * Clamp01(deep)) * hard;
            return (flat + work) * share;
        }

        /// <summary>
        /// How much of a throw it is, 0.35 (a low veil beside a board running flat) to 1 (a deep carve or
        /// a brake): how far out and how high the puffs go, and how big they open.
        /// </summary>
        public static float Strength(float kmh, float leanDeg, float deep, bool braking)
        {
            float work = braking ? 0.85f : MathF.Max(0.75f * TrackProfile.CarveFactor(leanDeg), Clamp01(deep));
            return (0.35f + 0.65f * work) * (0.6f + 0.4f * Clamp01(kmh / FullKmh));
        }

        /// <summary>The way a board leaning leanDeg throws it: to the outside of the turn (-1 left, 1 right), or to both sides (0) when it hardly leans.</summary>
        public static float Side(float leanDeg)
        {
            return TrackProfile.CarveFactor(leanDeg) > 0.1f ? CarveSprayRules.Side(leanDeg) : 0f;
        }

        /// <summary>Metres across at age01 of its life: opens fast, then ever more slowly.</summary>
        public static float SizeAt(float start, float end, float age01)
        {
            return start + (end - start) * MathF.Sqrt(Clamp01(age01));
        }

        /// <summary>0 to 1: in over FadeIn, whole for the first third of its life, and out to nothing.</summary>
        public static float AlphaAt(float age, float life)
        {
            if (!(life > 0f) || !(age > 0f) || age >= life) return 0f;
            float t = age / life;
            float fade = t <= 0.33f ? 0f : (t - 0.33f) / 0.67f;
            fade = 1f - fade * fade * (3f - 2f * fade);
            return Clamp01(age / FadeIn) * fade;
        }

        /// <summary>Puffs of a landing after airTime seconds; light on a phone.</summary>
        public static int LandingPuffs(float airTime, DustSurface surface, bool light)
        {
            if (!(SurfaceShare(surface) > 0f) || !(airTime >= LandingAir)) return 0;
            float t = Clamp01((airTime - LandingAir) / (FullLandingAir - LandingAir));
            float count = light ? 4f + 8f * t : 6f + 14f * t;
            return (int)MathF.Round(count);
        }

        /// <summary>Puffs where a rider goes down at kmh.</summary>
        public static int CrashPuffs(float kmh, bool light)
        {
            float t = Clamp01(kmh / FullKmh);
            return (int)MathF.Round((light ? 9f : 14f) * (0.6f + 0.4f * t));
        }

        /// <summary>Puffs a second for a body sliding over the snow at slideSpeed (m/s).</summary>
        public static float SlideRate(float slideSpeed, DustSurface surface)
        {
            return SlideFullRate * Clamp01(slideSpeed / SlideFullSpeed) * SurfaceShare(surface);
        }

        /// <summary>
        /// How many whole pictures a square size metres across fills: depth metres in front of a lens
        /// whose half angle's tangent is tanHalfFov, its middle right and up of the middle of the view. Only
        /// what is inside the picture counts, and nothing nearer than a metre: the drawing fades that out.
        /// </summary>
        public static float ScreenShare(float size, float depth, float right, float up, float tanHalfFov, float aspect)
        {
            if (!(depth > 1f) || !(tanHalfFov > 0f) || !(aspect > 0f)) return 0f;
            float high = 2f * depth * tanHalfFov;
            return Inside(up / high, size / high) * Inside(right / (high * aspect), size / (high * aspect));
        }

        // The part of a stretch, long and centred on middle, that lies between -0.5 and 0.5
        private static float Inside(float middle, float length)
        {
            float from = MathF.Max(-0.5f, middle - length * 0.5f), to = MathF.Min(0.5f, middle + length * 0.5f);
            return MathF.Max(0f, to - from);
        }

        /// <summary>The whole pictures the dust may cover at most: past this every puff is drawn smaller.</summary>
        public static float FillLimit(bool light) => light ? 0.45f : 0.8f;

        private static float Clamp01(float value) => value > 0f ? (value < 1f ? value : 1f) : 0f;
    }
}
