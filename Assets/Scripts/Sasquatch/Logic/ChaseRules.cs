using System;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The Sasquatch chase as plain arithmetic: how fast it runs, how it closes on or eases off the
    /// rider, when the rider has escaped it, when it gives up, and when and where the next one comes.
    /// Distances are the course gap (the rider's z minus its z, in metres, positive while it is
    /// behind); speeds are metres per second over the ground; times are seconds. The numbers here are
    /// Normal's: a ChaseTuning has what the other difficulties change, and without one a rule is Normal's.
    /// </summary>
    public static class ChaseRules
    {
        /// <summary>km: the first Sasquatch comes at the first 0.1 km mark past this (sooner on Extreme: ChaseTuning.SpawnKm).</summary>
        public const float SpawnKm = 5f;

        /// <summary>m/s: its own pace at SpawnKm (92 km/h), before the band and the grade.</summary>
        public const float BaseAtSpawn = 25.5f;

        /// <summary>m/s gained per km the rider has come past SpawnKm.</summary>
        public const float BasePerKm = 0.3f;

        /// <summary>
        /// m/s: the most the ramp per km lifts the pace to, and before the first step the most it
        /// hunts a rider who is up with (times the band). From there the steps carry on.
        /// </summary>
        public const float BaseCap = 30.5f;

        /// <summary>
        /// km of the run to a step: every ten of them it finds another gear, and the rider is paid
        /// for it (SweatPointsPerStep).
        /// </summary>
        public const float KmPerStep = 10f;

        /// <summary>m/s: what the steps multiply, the ramp's own pace at the first of them (10 km).</summary>
        public const float StepBase = 27f;

        /// <summary>
        /// Each step makes its own pace this much faster, never slower than the ramp. All of it is
        /// felt by a rider who is down; one who is up feels the ceilings' steps below.
        /// </summary>
        public const float StepScale = 1.07f;

        /// <summary>
        /// Each step raises the ceiling on its pace behind a rider who is up (BaseCap at first) by
        /// this. A flawless tuck has only about a tenth to spare over ten steps, so this is small:
        /// it hunts from closer every step, and at NearGap never out-runs that tuck to 100 km.
        /// </summary>
        public const float CeilingStep = 1.005f;

        /// <summary>Each step raises the pace it is held to far behind (FarPace and FarPaceCap) by this.</summary>
        public const float FarStep = 1.01f;

        /// <summary>
        /// The slope the paces are tuned on (the main grade, 0.23). A rider on steeper snow covers
        /// less course per metre of slope, so behind a rider who is up it slows by the same share.
        /// </summary>
        public const float SlopeGrade = 0.23f;

        /// <summary>
        /// Its feet slip on the frozen lake's ice: it runs at this share of its pace there. The lake is nearly flat,
        /// so a rider has only their speed in hand on it, and this keeps the chase as fair as on the rest of the course.
        /// </summary>
        public const float IceScale = 0.9f;

        /// <summary>Points for each step passed (ScoreSource.Sweat), whether a Sasquatch is about or not.</summary>
        public const int SweatPointsPerStep = 2000;

        /// <summary>Each Sasquatch after an escape or a give-up runs this much faster than the one before.</summary>
        public const float GenerationScale = 1.05f;

        /// <summary>m/s: before the first step it never runs faster than this (158 km/h), whatever the band, grade or generation.</summary>
        public const float FirstTopPace = 44f;

        /// <summary>Each step raises that top pace by this, so a fall costs more the further the run goes.</summary>
        public const float TopPaceStep = 1.05f;

        /// <summary>
        /// m/s: it never runs faster than this (209 km/h), however far the run goes. Under the
        /// 60 m/s past which SasquatchAnimator takes a move for a teleport.
        /// </summary>
        public const float MaxPace = 58f;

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
        /// that is higher), times FarStep for each step. A flawless tuck on the main grade is held at
        /// 31.66 m/s by this measure, so it can never pull clear; gold skis (34.2) can for the first
        /// part of a run, and stomps with Nitro after it. Without it the distance would lift the far
        /// band out of any rider's reach within a few kilometres.
        /// </summary>
        public const float FarPace = 32.25f;

        /// <summary>
        /// m/s: a later Sasquatch's far pace (FarPace, or its own Base if higher, times GenerationScale
        /// for each one before it) is never more than this, times FarStep for each step. It starts
        /// under a gold-ski tuck on every grade of the course, so gold skis alone pull clear of any
        /// generation for the first 40 km; past that they need stomps or Nitro as well.
        /// </summary>
        public const float FarPaceCap = 32.9f;

        /// <summary>m/s: the most the steps lift FarPaceCap to.</summary>
        public const float FarPaceMost = 36f;

        /// <summary>While the rider is down (tumbling, settling or getting up) the band is at least this.</summary>
        public const float DownBand = 1.6f;

        /// <summary>m: inside this gap the HUD's bar pulses red and the give-up cannot happen.</summary>
        public const float RedZone = 300f;

        /// <summary>m: the give-up happens only with the gap between RedZone and this.</summary>
        public const float GiveUpGap = 600f;

        /// <summary>s: a Sasquatch that has hunted this long gives up the next time the gap is in the give-up window.</summary>
        public const float GiveUpSeconds = 600f;

        /// <summary>s: the break after a give-up, before the next Sasquatch comes. Always this long.</summary>
        public const float GiveUpRestSeconds = 60f;

        /// <summary>s: the next Sasquatch comes between these after an escape.</summary>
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
        /// The steps passed at this run distance (km): one every KmPerStep. 0 for a negative or NaN
        /// distance.
        /// </summary>
        public static int Step(float km) => km > 0f ? (int)MathF.Floor(km / KmPerStep) : 0;

        /// <summary>
        /// Its own pace (m/s) for the rider's run distance (km) and the generation (0 for the first
        /// Sasquatch of the run, 1 for the one after the first escape or give-up, ...): the ramp to
        /// the first step, then StepScale faster at each step, and never slower than the ramp. NaN or
        /// negative distance reads as SpawnKm; a negative generation reads as 0.
        /// </summary>
        public static float Base(float km, int generation) => Base(km, generation, ChaseTuning.Normal);

        public static float Base(float km, int generation, ChaseTuning tuning)
        {
            float past = km > SpawnKm ? km - SpawnKm : 0f;
            float b = BaseAtSpawn + BasePerKm * past;
            if (b > BaseCap) b = BaseCap;
            int step = Step(km);
            if (step > 0)
            {
                float stepped = StepBase * MathF.Pow(StepScale, step);
                if (stepped > b) b = stepped;
            }
            if (generation > 0) b *= MathF.Pow(GenerationScale, generation);
            return b * tuning.PaceScale;
        }

        /// <summary>The most it hunts a rider who is up with (m/s, before the band and the grade) at this run distance.</summary>
        public static float Ceiling(float km) => Ceiling(km, ChaseTuning.Normal);

        public static float Ceiling(float km, ChaseTuning tuning)
            => BaseCap * MathF.Pow(tuning.CeilingStep, Step(km)) * tuning.CeilingScale;

        /// <summary>The fastest it runs at all (m/s) at this run distance: FirstTopPace, higher every step, at most MaxPace.</summary>
        public static float TopPace(float km)
        {
            float top = FirstTopPace * MathF.Pow(TopPaceStep, Step(km));
            return top < MaxPace ? top : MaxPace;
        }

        /// <summary>
        /// The most it closes from far behind with (m/s, before the grade): its own pace or FarPace,
        /// whichever is more, held to the far cap. Each grows with the steps.
        /// </summary>
        public static float FarLimit(float km, int generation) => FarLimit(km, generation, ChaseTuning.Normal);

        /// <summary>...times the tuning's FarScale, which is what holds a slower or a faster one to its difficulty.</summary>
        public static float FarLimit(float km, int generation, ChaseTuning tuning)
        {
            float grown = MathF.Pow(FarStep, Step(km));
            float most = FarPace * grown;
            if (generation > 0) most *= MathF.Pow(GenerationScale, generation);
            float own = Base(km, generation);
            if (own > most) most = own;
            float cap = FarPaceCap * grown;
            if (cap > FarPaceMost) cap = FarPaceMost;
            return (most < cap ? most : cap) * tuning.FarScale;
        }

        /// <summary>
        /// The share of its pace it keeps on a grade behind a rider who is up: 1 up to SlopeGrade,
        /// less on steeper snow, as a rider's speed down the course falls there. A NaN grade gives 1.
        /// </summary>
        public static float SlopeShare(float grade)
        {
            float share = (1f + SlopeGrade * SlopeGrade) / (1f + grade * grade);
            return share < 1f ? share : 1f;
        }

        /// <summary>
        /// The rubber band for a course gap (m): NearBand at NearGap or closer, easing to 1 at
        /// MatchGap, rising to FarBand at FarStart, held to FarEnd, easing back to 1 at EscapeGap and
        /// beyond (it has lost the scent). Each ramp is a smoothstep, so the band has no steps. While
        /// the rider is down it is at least DownBand. A NaN gap reads as MatchGap.
        /// </summary>
        public static float Band(float gap, bool riderDown) => Band(gap, riderDown, ChaseTuning.Normal);

        public static float Band(float gap, bool riderDown, ChaseTuning tuning)
        {
            float nearGap = tuning.NearGap, matchGap = tuning.MatchGap;
            float farStart = tuning.FarStart, farEnd = tuning.FarEnd, nearBand = tuning.NearBand;
            float band;
            if (float.IsNaN(gap)) band = 1f;
            else if (gap <= nearGap) band = nearBand;
            else if (gap <= matchGap) band = nearBand + (1f - nearBand) * Ease((gap - nearGap) / (matchGap - nearGap));
            else if (gap <= farStart) band = 1f + (FarBand - 1f) * Ease((gap - matchGap) / (farStart - matchGap));
            else if (gap <= farEnd) band = FarBand;
            else if (gap < EscapeGap) band = FarBand - (FarBand - 1f) * Ease((gap - farEnd) / (EscapeGap - farEnd));
            else band = 1f;
            if (riderDown && band < tuning.DownBand) band = tuning.DownBand;
            return band;
        }

        /// <summary>
        /// The pace it heads for (m/s), times BoardSpeed.ChasePace of the grade under it; never more
        /// than TopPace and never below 0 (NaN gives 0). With the rider down: Base times Band. With the
        /// rider up: Base held to Ceiling, times Band and SlopeShare, so even a later, faster
        /// Sasquatch at NearGap lets a flawless tuck hold it off on every grade; past MatchGap that is
        /// held to FarLimit, so a later one closes faster from far back but can still be left behind.
        /// </summary>
        public static float Pace(float km, int generation, float gap, bool riderDown, float grade)
            => Pace(km, generation, gap, riderDown, grade, ChaseTuning.Normal);

        /// <summary>
        /// The same with a difficulty's numbers. A tuning's DownPaceMost holds its run at a rider who is
        /// down, but never to less than it would run at one who is up: a fall gains the rider nothing.
        /// </summary>
        public static float Pace(float km, int generation, float gap, bool riderDown, float grade, ChaseTuning tuning)
        {
            float b = Base(km, generation, tuning);
            float run;
            if (riderDown)
            {
                run = b * Band(gap, true, tuning);
            }
            else
            {
                float ceiling = Ceiling(km, tuning);
                run = (b < ceiling ? b : ceiling) * Band(gap, false, tuning);
                if (gap > tuning.MatchGap)
                {
                    float most = FarLimit(km, generation, tuning);
                    if (run > most) run = most;
                }
                run *= SlopeShare(grade);
            }
            float p = run * BoardSpeed.ChasePace(grade);
            if (!(p > 0f)) return 0f;
            float top = TopPace(km);
            if (p > top) p = top;
            if (!riderDown || p <= tuning.DownPaceMost) return p;
            float up = Pace(km, generation, gap, false, grade, tuning);
            return up > tuning.DownPaceMost ? up : tuning.DownPaceMost;
        }

        /// <summary>
        /// The leash (ChaseTuning.LeashGap): it surges to LeashNear metres behind the rider and falls back to LeashFar,
        /// once every LeashSeconds, so the meter goes from red to amber and back.
        /// </summary>
        public const float LeashNear = 60f, LeashFar = 340f, LeashSeconds = 150f;

        /// <summary>m/s down the course: a slower rider crawls, and the leash does not hold for one.</summary>
        public const float RidingPace = 8f;

        // m/s for each metre it is off the place it holds, the share of the rider's pace it falls back to at the least,
        // and the seconds into the hunt of its first surge: it has just come up from where it appeared
        private const float LeashPull = 0.08f, LeashSlowest = 0.6f, FirstSurge = 60f;

        /// <summary>How far behind the rider (m) the leash lets it come, this many seconds into the hunt.</summary>
        public static float LeashHolds(float seconds)
        {
            float turn = MathF.Cos((seconds - FirstSurge) * (2f * MathF.PI / LeashSeconds));
            return (LeashFar + LeashNear) * 0.5f - (LeashFar - LeashNear) * 0.5f * turn;
        }

        /// <summary>
        /// Its pace (m/s) on a leash, on a difficulty that has one: near a rider who is up, not braking and going at least
        /// RidingPace (riderPace: m/s down the course) it runs only as fast as takes it to where LeashHolds has it.
        /// Never faster than it would run without, and just that pace for any other rider and difficulty.
        /// </summary>
        public static float Leashed(float pace, float gap, float riderPace, bool riderDown, bool braking, float seconds, ChaseTuning tuning)
        {
            if (!(tuning.LeashGap > 0f) || !(gap < tuning.LeashGap) || riderDown || braking || !(riderPace >= RidingPace)) return pace;
            float held = riderPace + LeashPull * (gap - LeashHolds(seconds));
            float least = riderPace * LeashSlowest;
            if (held < least) held = least;
            return held < pace ? held : pace;
        }

        /// <summary>
        /// What its pace is times where it stands: IceScale on the frozen lake's ice, thin or thick (it is too
        /// light on its feet to fall in), 1 on any snow and on the glacier.
        /// </summary>
        public static float Footing(int seed, TerrainFeatureSettings s, double x, double courseZ)
        {
            return CourseMap.SectionAt(courseZ) == CourseSection.Lake && GlacierLayout.IceAmount(seed, s, x, courseZ) > 0 ? IceScale : 1f;
        }

        /// <summary>Points for escaping the Sasquatch of this generation.</summary>
        public static int EscapeScore(int generation) => EscapePoints + EscapePointsPerEarlier * Math.Max(0, generation);

        /// <summary>Points for outlasting (a give-up of) the Sasquatch of this generation.</summary>
        public static int GiveUpScore(int generation) => GiveUpPoints + GiveUpPointsPerEarlier * Math.Max(0, generation);

        /// <summary>Seconds before the next Sasquatch after an escape, for the run's seed and the count of Sasquatches lost so far (1 for the first loss).</summary>
        public static float RespawnDelay(int seed, int lost) => RespawnDelay(seed, lost, ChaseTuning.Normal);

        public static float RespawnDelay(int seed, int lost, ChaseTuning tuning)
            => tuning.RespawnMinSeconds + (tuning.RespawnMaxSeconds - tuning.RespawnMinSeconds) * Roll(seed, lost, 0);

        /// <summary>Metres behind the rider the next Sasquatch starts, for the seed and the count lost so far.</summary>
        public static float RespawnGap(int seed, int lost) => RespawnGap(seed, lost, ChaseTuning.Normal);

        public static float RespawnGap(int seed, int lost, ChaseTuning tuning)
            => tuning.RespawnMinGap + (tuning.RespawnMaxGap - tuning.RespawnMinGap) * Roll(seed, lost, 1);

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
