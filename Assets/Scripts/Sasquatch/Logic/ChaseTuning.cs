using Shredsquatch.Core;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// The numbers of the chase that a difficulty changes, for ChaseRules, ChaseCycle, LodgeVisit and
    /// StuckWatch. Normal is ChaseRules' own numbers and nothing else. What is not here (the ramp, the
    /// steps, the generations, how far is an escape) is the same on all of them.
    /// Never changed once made.
    /// </summary>
    public sealed class ChaseTuning
    {
        /// <summary>The chase as ChaseRules describes it.</summary>
        public static readonly ChaseTuning Normal = new ChaseTuning();

        /// <summary>
        /// Close all the way down, and it never tires: it settles about 200 m behind a fast rider, inside
        /// the fog's edge, where Normal's settles at some 450. It is no quicker right on the rider's heels
        /// (slower, in fact), and its run at a fallen rider is held down, so one wreck is a fright and
        /// not the end; a second one soon after is.
        /// </summary>
        public static readonly ChaseTuning Hard = new ChaseTuning
        {
            NearGap = 40f, MatchGap = 170f, FarStart = 260f, FarEnd = 700f,
            NearBand = 0.82f,
            FarScale = 1.12f,
            CeilingStep = 1.0015f,
            DownPaceMost = 38f,
            GiveUpSeconds = float.PositiveInfinity,
            FirstGap = 400f, RespawnMinGap = 300f, RespawnMaxGap = 400f,
            RespawnMinSeconds = 30f, RespawnMaxSeconds = 60f,
            LodgeMinGap = 250f, LodgeMaxGap = 300f,
            PutBackGap = 150f
        };

        /// <summary>
        /// Past Hard: it comes sooner, settles some 130 m behind a flawless tuck and shakes a snowball off
        /// quickly. A tuck still holds it off for as long as it lasts, and one fall in the first ten kilometres
        /// can be ridden away from; past twenty the first fall is as a rule the last.
        /// </summary>
        public static readonly ChaseTuning Extreme = new ChaseTuning
        {
            NearGap = 30f, MatchGap = 110f, FarStart = 180f, FarEnd = 800f,
            NearBand = 0.84f,
            FarScale = 1.18f,
            CeilingStep = 1.0015f,
            DownPaceMost = 36f,
            GiveUpSeconds = float.PositiveInfinity,
            SpawnKm = 3f,
            FirstGap = 300f, RespawnMinGap = 220f, RespawnMaxGap = 300f,
            RespawnMinSeconds = 15f, RespawnMaxSeconds = 30f,
            LodgeMinGap = 160f, LodgeMaxGap = 220f,
            PutBackGap = 110f,
            StunSeconds = 0.6f, StunRest = 5f
        };

        /// <summary>
        /// A tenth slower at everything, in no hurry to reach a rider who is down, and on a leash close behind one
        /// who rides on (ChaseRules.Leashed): only a rider who falls, stands, brakes or crawls is caught.
        /// </summary>
        public static readonly ChaseTuning Easy = new ChaseTuning
        {
            PaceScale = 0.9f, CeilingScale = 0.9f, FarScale = 0.9f,
            DownBand = 1.3f,
            DownPaceMost = 38f,
            LeashGap = 450f
        };

        /// <summary>Made here only: what an instance does not say is Normal's.</summary>
        private ChaseTuning() { }

        /// <summary>The chase of a difficulty.</summary>
        public static ChaseTuning For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Easy;
                case Difficulty.Hard: return Hard;
                case Difficulty.Extreme: return Extreme;
                default: return Normal;
            }
        }

        /// <summary>m: the knots of the band (ChaseRules.Band).</summary>
        public float NearGap { get; private set; } = ChaseRules.NearGap;
        public float MatchGap { get; private set; } = ChaseRules.MatchGap;
        public float FarStart { get; private set; } = ChaseRules.FarStart;
        public float FarEnd { get; private set; } = ChaseRules.FarEnd;

        /// <summary>The band close by, and at least this while the rider is down.</summary>
        public float NearBand { get; private set; } = ChaseRules.NearBand;
        public float DownBand { get; private set; } = ChaseRules.DownBand;

        /// <summary>What its own pace, the ceiling on it and the far limit are multiplied by.</summary>
        public float PaceScale { get; private set; } = 1f;
        public float CeilingScale { get; private set; } = 1f;
        public float FarScale { get; private set; } = 1f;

        /// <summary>How much each step raises the ceiling.</summary>
        public float CeilingStep { get; private set; } = ChaseRules.CeilingStep;

        /// <summary>
        /// m/s: the most it runs at a rider who is down, unless it would run faster at one who is up.
        /// Infinite on Normal, where only the top pace holds it.
        /// </summary>
        public float DownPaceMost { get; private set; } = float.PositiveInfinity;

        /// <summary>m: nearer than this it is on the leash behind a rider who rides on (ChaseRules.Leashed). 0: there is none.</summary>
        public float LeashGap { get; private set; }

        /// <summary>s of hunting before it may give up. Infinite: it never does.</summary>
        public float GiveUpSeconds { get; private set; } = ChaseRules.GiveUpSeconds;

        /// <summary>s from a give-up to the next one.</summary>
        public float GiveUpRest { get; private set; } = ChaseRules.GiveUpRestSeconds;

        /// <summary>km: the run's first one comes at the first 0.1 km mark past this. Its pace goes by ChaseRules.SpawnKm all the same.</summary>
        public float SpawnKm { get; private set; } = ChaseRules.SpawnKm;

        /// <summary>m behind the rider the run's first one starts, and between which the later ones do...</summary>
        public float FirstGap { get; private set; } = ChaseRules.FirstGap;
        public float RespawnMinGap { get; private set; } = ChaseRules.RespawnMinGap;
        public float RespawnMaxGap { get; private set; } = ChaseRules.RespawnMaxGap;

        /// <summary>...and s after an escape from the last.</summary>
        public float RespawnMinSeconds { get; private set; } = ChaseRules.RespawnMinSeconds;
        public float RespawnMaxSeconds { get; private set; } = ChaseRules.RespawnMaxSeconds;

        /// <summary>m: the gap at the lodge's door is held between these as the hunt goes on after it.</summary>
        public float LodgeMinGap { get; private set; } = ChaseRules.RespawnMinGap;
        public float LodgeMaxGap { get; private set; } = ChaseRules.RespawnMaxGap;

        /// <summary>m: one that stuck fast is never put back closer to the rider than this.</summary>
        public float PutBackGap { get; private set; } = StuckWatch.MinPutBackGap;

        /// <summary>s: a snowball that hits it stops it for this long, and for so long after that hits only thud.</summary>
        public float StunSeconds { get; private set; } = Constants.Targets.StunSeconds;
        public float StunRest { get; private set; } = Constants.Targets.StunImmunitySeconds;
    }
}
