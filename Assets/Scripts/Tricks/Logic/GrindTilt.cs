using System;
using Shredsquatch.Core;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Staying on a rail on Normal and Hard (Easy keeps GrindBalance as it always was). The rider tilts, and
    /// a tilt feeds itself: small and early it takes a tap to put right, late it takes everything there is.
    /// A slow wobble that is never the same twice starts it, faster rails and tired legs feed it more, and
    /// bends in the rail throw the rider outward. A hop on the rail settles the board and rests the legs.
    /// The signs are GrindBalance's: + leans to the left, and steering right (+) brings it back.
    /// Stepped at most StepSeconds at a time, so it comes out the same at any frame rate. Engine-free.
    /// </summary>
    public sealed class GrindTilt
    {
        /// <summary>What one difficulty asks of the rider. All rates are shares of a fall, a second.</summary>
        public readonly struct Feel
        {
            /// <summary>How fast a tilt grows of itself, fresh (Fresh) and after TiredSeconds on the rail (Tired).</summary>
            public readonly float Fresh, Tired;
            /// <summary>The wobble that starts a tilt.</summary>
            public readonly float Wobble;
            /// <summary>What full steering takes off it.</summary>
            public readonly float Steer;
            /// <summary>What a 10 degree bend in the rail throws the rider by.</summary>
            public readonly float Kink;
            /// <summary>The most a crooked landing starts with.</summary>
            public readonly float MostStart;

            public Feel(float fresh, float tired, float wobble, float steer, float kink, float mostStart)
            {
                Fresh = fresh;
                Tired = tired;
                Wobble = wobble;
                Steer = steer;
                Kink = kink;
                MostStart = mostStart;
            }
        }

        // ---- The knobs, all in one place ---------------------------------------------------------
        /// <summary>Normal: a decent player holds a 120 m rail about two times in three, a good one nearly always.</summary>
        public static readonly Feel Normal = new Feel(1.0f, 1.8f, 0.80f, 2.4f, 0.25f, 0.35f);
        /// <summary>Hard: a decent player holds a 120 m rail about one time in five, a good one three in four.</summary>
        public static readonly Feel Hard = new Feel(1.2f, 2.3f, 1.05f, 2.8f, 0.32f, 0.50f);
        /// <summary>Boxes, benches and ledges are broad: they grow and wobble this much as fast.</summary>
        public const float BoxScale = 0.5f;
        /// <summary>A lift cable, long and slow to swing, and a roof's ridge.</summary>
        public const float CableScale = 0.75f;
        /// <summary>A grab held on the rail wobbles this much more.</summary>
        public const float GrabWobble = 1.25f;
        /// <summary>On a snow bike a tilt grows this much as fast, steering does this much, and a crooked landing starts it this much further over.</summary>
        public const float BikeGrowth = 0.9f, BikeSteer = 0.8f, BikeStart = 1.2f;
        /// <summary>What a full gust across the rail pushes (WindLean 1).</summary>
        public const float Wind = 0.5f;
        /// <summary>A hop landed back on the rail leaves this share of the tilt, and of the tiredness.</summary>
        public const float HopTilt = 0.5f, HopRest = 0.4f;
        // ------------------------------------------------------------------------------------------

        /// <summary>Seconds after which the legs are as tired as they get.</summary>
        public const float TiredSeconds = 8f;
        /// <summary>The first moments on a rail are calmer: everything grows to its full strength over this (s).</summary>
        public const float SettleSeconds = 0.6f;
        /// <summary>Seconds steering takes to bite.</summary>
        public const float SteerLag = 0.1f;
        /// <summary>The longest single step (s), and the longest frame that counts.</summary>
        public const float StepSeconds = 1f / 60f, LongestFrame = 0.25f;
        /// <summary>The meter starts to redden at this much tilt.</summary>
        public const float WarnFrom = 0.4f;
        /// <summary>From this much tilt the meter shows which way to push, and the arms go round.</summary>
        public const float HelpFrom = 0.55f;
        /// <summary>A crooked landing: this much for landing at the edge of the rail, this much for landing turned MaxEntryAngle off it, this much for spinning onto it.</summary>
        public const float StartAcross = 0.25f, StartTurned = 0.25f, StartSpun = 0.15f;

        private Feel _feel = Normal;
        private float _scale = 1f;
        private float _time;
        private float _a, _b, _c;

        /// <summary>-1 to 1: how far over the rider is, + to the left. They come off at either end, to that side.</summary>
        public float Value { get; private set; }

        /// <summary>The steering as it bites (-1 to 1, + right).</summary>
        public float Steering { get; private set; }

        /// <summary>Seconds on the rail before a hop is worth all it can be (Landed).</summary>
        public const float HopEarned = 3f;

        private float _ridden;      // seconds on the rail since it was landed on, or hopped on

        /// <summary>Seconds of tiredness, at most TiredSeconds.</summary>
        public float Tiredness { get; private set; }

        /// <summary>0 in balance, 1 at a fall.</summary>
        public float Risk => Clamp01((Math.Abs(Value) - WarnFrom) / (1f - WarnFrom));

        /// <summary>Whether a difficulty rides rails by this at all: Easy does not.</summary>
        public static bool Applies(Difficulty difficulty) => difficulty != Difficulty.Easy;

        /// <summary>How strongly a type of rail tilts: broad ones half as much, cables and ridges three quarters.</summary>
        public static float ScaleOf(RailType type, bool high)
        {
            if (GrindLineRules.BoxLike(type)) return BoxScale;
            return high || type == RailType.CabinRidge ? CableScale : 1f;
        }

        /// <summary>
        /// The tilt a landing starts with, + to the left: from where across the rail the board came down
        /// (m, + right of it), how far it was turned off it (degrees, + clockwise) and whether it was spun on.
        /// Over the way the board went: too far right leans right.
        /// </summary>
        public static float StartTilt(float across, float turned, bool spun, bool bike, in Feel feel)
        {
            float half = GrindLineRules.CaptureHalfWidth, angle = GrindLineRules.MaxEntryAngle;
            float tilt = -StartAcross * Clamp(across / half) - StartTurned * Clamp(FoldSigned(turned) / angle);
            if (spun) tilt += tilt < 0f ? -StartSpun : StartSpun;
            if (bike) tilt *= BikeStart;
            return Math.Max(-feel.MostStart, Math.Min(feel.MostStart, tilt));
        }

        /// <summary>What a difficulty asks (Normal's for Easy, which never rides by it).</summary>
        public static Feel FeelOf(Difficulty difficulty) => difficulty == Difficulty.Hard ? Hard : Normal;

        /// <summary>A new grind. scale: ScaleOf. start: StartTilt. roll: any three numbers from 0 to 1, new for every grind.</summary>
        public void Start(in Feel feel, float scale, float start, float rollA, float rollB, float rollC)
        {
            const float Turn = (float)(2.0 * Math.PI);
            _feel = feel;
            _scale = scale;
            _time = 0f;
            _ridden = 0f;
            _a = rollA * Turn;
            _b = rollB * Turn;
            _c = rollC * Turn;
            Value = start;
            Steering = 0f;
            Tiredness = 0f;
        }

        /// <summary>The line ridden on to is another kind of rail (a chain of pieces keeps its own).</summary>
        public void Rescale(float scale) => _scale = scale;

        /// <summary>
        /// One frame. steer: -1 to 1, + right. wind: WindLean, + pushes to the right. True when the rider
        /// is off, to the side of Value.
        /// </summary>
        public bool Step(float steer, float kmh, float dt, bool grabbing, bool bike, float wind)
        {
            float left = Math.Min(dt, LongestFrame);
            while (left > 1e-6f)
            {
                float h = Math.Min(left, StepSeconds);
                left -= h;
                if (StepOnce(Clamp(steer), kmh, h, grabbing, bike, Clamp(wind))) return true;
            }
            return Math.Abs(Value) >= 1f;
        }

        private bool StepOnce(float steer, float kmh, float dt, bool grabbing, bool bike, float wind)
        {
            Steering += (steer - Steering) * Math.Min(1f, dt / SteerLag);
            float speed = (float)Math.Sqrt(Math.Max(20f, Math.Min(120f, kmh)) / 80f);
            float ramp = Math.Min(1f, _time / SettleSeconds);
            float tired = Math.Min(1f, Tiredness / TiredSeconds);

            float growth = (_feel.Fresh + (_feel.Tired - _feel.Fresh) * tired) * speed * ramp * _scale * (bike ? BikeGrowth : 1f);
            float wobble = _feel.Wobble * speed * ramp * _scale * (grabbing ? GrabWobble : 1f) * Noise(_time);
            float hold = _feel.Steer * (bike ? BikeSteer : 1f) * Steering;

            Value += dt * (growth * Value + wobble - Wind * wind - hold);
            _time += dt;
            _ridden += dt;
            Tiredness = Math.Min(TiredSeconds, Tiredness + dt);
            if (Math.Abs(Value) < 1f) return false;
            Value = Value > 0f ? 1f : -1f;
            return true;
        }

        /// <summary>
        /// A knot of the rail passed under the board. turn: degrees the rail bends there, + to the right
        /// (which throws the rider left); dip: degrees it bends up or down, which throws them the way the
        /// wobble is going.
        /// </summary>
        public void Kink(float turn, float dip)
        {
            float throwBy = _feel.Kink * _scale * 0.1f;
            float value = Value + throwBy * turn + throwBy * Math.Abs(dip) * (Noise(_time) >= 0f ? 1f : -1f);
            Value = Math.Max(-1f, Math.Min(1f, value));
        }

        /// <summary>
        /// A hop has come down on the rail again: the board is settled and the legs have had a rest. All of
        /// it after HopEarned seconds of riding since the last one, less the sooner it comes: hopping on and
        /// on is no way to stay up.
        /// </summary>
        public void Landed()
        {
            float share = Math.Min(1f, _ridden / HopEarned);
            Value *= 1f + (HopTilt - 1f) * share;
            Tiredness *= 1f + (HopRest - 1f) * share;
            _ridden = 0f;
        }

        // Three slow swings that never line up twice, about -1 to 1
        private float Noise(float t)
        {
            const double Turn = 2.0 * Math.PI;
            return (float)(0.50 * Math.Sin(Turn * 0.23 * t + _a) + 0.35 * Math.Sin(Turn * 0.41 * t + _b) + 0.30 * Math.Sin(Turn * 0.67 * t + _c));
        }

        // A heading off the rail folded to the nearer way along it, -90 to 90: riding it switch is along it
        private static float FoldSigned(float degrees)
        {
            float d = degrees % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            if (d > 90f) d -= 180f;
            if (d < -90f) d += 180f;
            return d;
        }

        private static float Clamp(float v) => v < -1f ? -1f : v > 1f ? 1f : v;

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>
    /// What coming off a rail does: on Easy and Normal the rider always just slips off to the side they
    /// leaned; on Hard only one who was fighting it, and not flat out, does, and anyone else wrecks.
    /// </summary>
    public static class GrindFallRules
    {
        /// <summary>On Hard steering this hard the right way at the moment of the fall makes it a slip...</summary>
        public const float FightingSteer = 0.3f;
        /// <summary>...under this speed (km/h).</summary>
        public const float SlipKmh = 95f;
        /// <summary>Sideways off a rail, and off a lift cable (m/s).</summary>
        public const float SlipPush = 3f, HighSlipPush = 2f;
        /// <summary>A slip keeps this share of the speed, and turns the board this far off the rail (degrees).</summary>
        public const float SlipSpeed = 0.85f, SlipTurn = 8f;
        /// <summary>Slower than this (km/h) nobody wrecks.</summary>
        public const float GentleKmh = 25f;

        /// <summary>True when the fall is a wreck. tilt: the side fallen to (GrindTilt.Value). steering: GrindTilt.Steering.</summary>
        public static bool Wrecks(Difficulty difficulty, float tilt, float steering, float kmh)
        {
            if (difficulty != Difficulty.Hard) return false;
            if (kmh < GentleKmh) return false;
            bool fighting = steering * (tilt < 0f ? -1f : 1f) > FightingSteer;
            return !fighting || kmh >= SlipKmh;
        }

        /// <summary>+1 off to the right, -1 to the left.</summary>
        public static int Side(float tilt) => tilt > 0f ? -1 : 1;
    }
}
