using System;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// How much of each kind of flake is falling: a few stars on a clear morning, a thick lazy flurry of
    /// clumps and stars as evening comes, a quieter night, and in a storm hard grains driving through it
    /// all. Shares of the flakes there are, 0-1. Engine-free.
    /// </summary>
    public readonly struct SnowfallMix
    {
        public readonly float Clump, Classic, Pellet;

        /// <summary>km to each side of a change in the weather that it takes.</summary>
        public const float BlendKm = 0.4f;

        public SnowfallMix(float clump, float classic, float pellet)
        {
            Clump = clump;
            Classic = classic;
            Pellet = pellet;
        }

        public static readonly SnowfallMix Clear = new SnowfallMix(0.26f, 0.38f, 0.18f);
        public static readonly SnowfallMix Flurry = new SnowfallMix(1.00f, 0.72f, 0.13f);
        public static readonly SnowfallMix Night = new SnowfallMix(0.40f, 0.58f, 0.22f);
        public static readonly SnowfallMix Storm = new SnowfallMix(0.60f, 0.26f, 1.00f);

        /// <summary>What a heavy snowfall brings, whatever the hour: clumps and stars, close together.</summary>
        public static readonly SnowfallMix Heavy = new SnowfallMix(1.00f, 0.95f, 0.50f);

        public float this[SnowKind kind] => kind == SnowKind.Clump ? Clump : kind == SnowKind.Classic ? Classic : Pellet;

        /// <summary>What falls so far down the mountain (km), with so much of a storm (0-1) over it.</summary>
        public static SnowfallMix At(float distanceKm, float storm)
        {
            float km = DayCycle.DayKmAt(distanceKm);

            // The night before runs into each dawn but the first
            SnowfallMix mix = DayCycle.DayAt(distanceKm) > 1 ? Lerp(Night, Clear, Over(km, 0f)) : Clear;
            mix = Lerp(mix, Flurry, Over(km, DayCycle.DuskStartKm));
            mix = Lerp(mix, Night, Over(km, DayCycle.NightStartKm));
            if (km > DayCycle.DayKm - BlendKm) mix = Lerp(mix, Clear, Over(km, DayCycle.DayKm));
            return Lerp(mix, Storm, Clamp01(storm));
        }

        // 0 to 1 from BlendKm before a place to BlendKm after it
        private static float Over(float km, float place) => Clamp01((km - place + BlendKm) / (2f * BlendKm));

        /// <summary>The same with so much of a heavy snowfall (0-1) on top. No kind of flake is ever fewer for it.</summary>
        public SnowfallMix With(float snow)
        {
            return Lerp(this, new SnowfallMix(Math.Max(Clump, Heavy.Clump), Math.Max(Classic, Heavy.Classic), Math.Max(Pellet, Heavy.Pellet)), Clamp01(snow));
        }

        private static SnowfallMix Lerp(SnowfallMix a, SnowfallMix b, float t)
        {
            t = t * t * (3f - 2f * t);
            return new SnowfallMix(a.Clump + (b.Clump - a.Clump) * t, a.Classic + (b.Classic - a.Classic) * t, a.Pellet + (b.Pellet - a.Pellet) * t);
        }

        private static float Clamp01(float t) => Math.Clamp(float.IsNaN(t) ? 0f : t, 0f, 1f);
    }
}
