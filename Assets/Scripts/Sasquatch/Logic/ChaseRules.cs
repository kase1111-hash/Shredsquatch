using System;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The Sasquatch chase as plain arithmetic: how fast it runs, how it closes on or eases off the
    /// rider, when the rider has escaped it, when it gives up, and when and where the next one comes.
    /// Distances are the course gap (the rider's z minus its z, in metres, positive while it is
    /// behind); speeds are metres per second over the ground; times are seconds.
    /// </summary>
    public static class ChaseRules
    {
        /// <summary>km: the first Sasquatch comes at the first 0.1 km mark past this.</summary>
        public const float SpawnKm = 5f;

        /// <summary>m/s: its own pace at SpawnKm (92 km/h), before the band and the grade.</summary>
        public const float BaseAtSpawn = 25.5f;

        /// <summary>m/s gained per km the rider has come past SpawnKm.</summary>
        public const float BasePerKm = 0.3f;

        /// <summary>m/s: the most the distance lifts the first Sasquatch's pace to (reached at about 21.7 km).
        /// Chosen so a flawless tuck on every grade of the course stays outside the red zone.</summary>
        public const float BaseCap = 30.5f;

        /// <summary>Each Sasquatch after an escape or a give-up runs this much faster than the one before.</summary>
        public const float GenerationScale = 1.05f;

        /// <summary>m/s: it never runs faster than this (158 km/h), whatever the band, grade or generation.</summary>
        public const float MaxPace = 44f;

        /// <summary>Band knots (metres of course gap).</summary>
        public const float NearGap = 150f;
        public const float MatchGap = 300f;
        public const float FarStart = 650f;
        public const float FarEnd = 750f;
        public const float EscapeGap = 1000f;

        /// <summary>Band values: eased off close by, matched at MatchGap, hurrying from FarStart to FarEnd.</summary>
        public const float NearBand = 0.9f;
        public const float FarBand = 1.3f;

        /// <summary>
        /// m/s: past MatchGap the band never lifts its pace above this (or above its own Base, when
        /// that is higher). A flawless tuck on the gentlest grade of the course (0.20) is held at
        /// 32.05 m/s by this measure, so it can never pull clear; gold skis (34.6), or stomps with
        /// Nitro, can, and so escape. Without it the distance would lift the far band out of any
        /// rider's reach within a few kilometres.
        /// </summary>
        public const float FarPace = 32.25f;

        /// <summary>
        /// m/s: a later Sasquatch's far pace (FarPace, or its own Base if higher, times GenerationScale
        /// for each one before it) is never more than this. It sits under a gold-ski tuck on every
        /// grade of the course (33.0 m/s at 0.30, 34.6 at 0.20), so gold skis, or stomps with Nitro,
        /// can still pull clear of any generation.
        /// </summary>
        public const float FarPaceCap = 32.9f;

        /// <summary>While the rider is down (tumbling, settling or getting up) the band is at least this.</summary>
        public const float DownBand = 1.6f;

        /// <summary>m: inside this gap the HUD's bar pulses red and the give-up cannot happen.</summary>
        public const float RedZone = 300f;

        /// <summary>m: the give-up happens only with the gap between RedZone and this.</summary>
        public const float GiveUpGap = 600f;

        /// <summary>s: a Sasquatch that has hunted this long gives up the next time the gap is in the give-up window.</summary>
        public const float GiveUpSeconds = 600f;

        /// <summary>s: the next Sasquatch comes between these after one is lost.</summary>
        public const float RespawnMinSeconds = 60f;
        public const float RespawnMaxSeconds = 120f;

        /// <summary>m: the next Sasquatch starts between these behind the rider (course gap).</summary>
        public const float RespawnMinGap = 450f;
        public const float RespawnMaxGap = 600f;

        /// <summary>The first Sasquatch's starting gap (m): close enough that the chase is felt from the start.</summary>
        public const float FirstGap = 600f;

        /// <summary>Points for an escape: EscapePoints + EscapePointsPerEarlier for each Sasquatch lost before it.</summary>
        public const int EscapePoints = 3000;
        public const int EscapePointsPerEarlier = 1500;

        /// <summary>Points for a give-up: GiveUpPoints + GiveUpPointsPerEarlier for each Sasquatch lost before it.</summary>
        public const int GiveUpPoints = 2000;
        public const int GiveUpPointsPerEarlier = 1000;

        /// <summary>Salt for the respawn rolls (TerrainFeatures.Hash).</summary>
        public const int SaltRespawn = 220;

        /// <summary>
        /// Its own pace (m/s) for the rider's run distance (km) and the generation (0 for the first
        /// Sasquatch of the run, 1 for the one after the first escape or give-up, ...). NaN or
        /// negative distance reads as SpawnKm; a negative generation reads as 0.
        /// </summary>
        public static float Base(float km, int generation)
        {
            float past = km > SpawnKm ? km - SpawnKm : 0f;
            float b = BaseAtSpawn + BasePerKm * past;
            if (b > BaseCap) b = BaseCap;
            if (generation > 0) b *= MathF.Pow(GenerationScale, generation);
            return b;
        }

        /// <summary>
        /// The rubber band for a course gap (m): NearBand at NearGap or closer, easing to 1 at
        /// MatchGap, rising to FarBand at FarStart, held to FarEnd, easing back to 1 at EscapeGap and
        /// beyond (it has lost the scent). Each ramp is a smoothstep, so the band has no steps. While
        /// the rider is down it is at least DownBand. A NaN gap reads as MatchGap.
        /// </summary>
        public static float Band(float gap, bool riderDown)
        {
            float band;
            if (float.IsNaN(gap)) band = 1f;
            else if (gap <= NearGap) band = NearBand;
            else if (gap <= MatchGap) band = NearBand + (1f - NearBand) * Ease((gap - NearGap) / (MatchGap - NearGap));
            else if (gap <= FarStart) band = 1f + (FarBand - 1f) * Ease((gap - MatchGap) / (FarStart - MatchGap));
            else if (gap <= FarEnd) band = FarBand;
            else if (gap < EscapeGap) band = FarBand - (FarBand - 1f) * Ease((gap - FarEnd) / (EscapeGap - FarEnd));
            else band = 1f;
            if (riderDown && band < DownBand) band = DownBand;
            return band;
        }

        /// <summary>
        /// The pace it heads for (m/s), times BoardSpeed.ChasePace of the grade under it; never more
        /// than MaxPace and never below 0 (NaN gives 0). With the rider down: Base times Band. With the
        /// rider up: Base held to BaseCap, times Band, so a later, faster Sasquatch still lets a
        /// flawless tuck hold the red line on every grade; past MatchGap that is held to FarPace (or
        /// Base, if higher) times GenerationScale for each earlier Sasquatch, at most FarPaceCap, so a
        /// later one closes faster from far back while gold skis can still get away.
        /// </summary>
        public static float Pace(float km, int generation, float gap, bool riderDown, float grade)
        {
            float b = Base(km, generation);
            float run;
            if (riderDown)
            {
                run = b * Band(gap, true);
            }
            else
            {
                float near = b < BaseCap ? b : BaseCap;
                run = near * Band(gap, false);
                if (gap > MatchGap)
                {
                    float most = generation > 0 ? FarPace * MathF.Pow(GenerationScale, generation) : FarPace;
                    if (b > most) most = b;
                    if (most > FarPaceCap) most = FarPaceCap;
                    if (run > most) run = most;
                }
            }
            float p = run * BoardSpeed.ChasePace(grade);
            if (!(p > 0f)) return 0f;
            return p > MaxPace ? MaxPace : p;
        }

        /// <summary>Points for escaping the Sasquatch of this generation.</summary>
        public static int EscapeScore(int generation) => EscapePoints + EscapePointsPerEarlier * Math.Max(0, generation);

        /// <summary>Points for outlasting (a give-up of) the Sasquatch of this generation.</summary>
        public static int GiveUpScore(int generation) => GiveUpPoints + GiveUpPointsPerEarlier * Math.Max(0, generation);

        /// <summary>Seconds before the next Sasquatch, for the run's seed and the count of Sasquatches lost so far (1 for the first loss).</summary>
        public static float RespawnDelay(int seed, int lost)
            => RespawnMinSeconds + (RespawnMaxSeconds - RespawnMinSeconds) * Roll(seed, lost, 0);

        /// <summary>Metres behind the rider the next Sasquatch starts, for the seed and the count lost so far.</summary>
        public static float RespawnGap(int seed, int lost)
            => RespawnMinGap + (RespawnMaxGap - RespawnMinGap) * Roll(seed, lost, 1);

        /// <summary>A roll in [0, 1) from the seed, the count and a slot.</summary>
        private static float Roll(int seed, int lost, int slot)
            => (TerrainFeatures.Hash(seed, lost, slot, SaltRespawn) >> 8) / 16777216f;

        private static float Ease(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t);
        }
    }
}
