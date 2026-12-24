using Shredsquatch.Core;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// How hard Storm Mode's wind blows on each difficulty, for WindModel. The wind does two things to
    /// a board: it carries it sideways (m/s), and it turns its nose downwind, at a share of the turn the
    /// board has at full steer, so that a rider who wants to go straight has to hold the stick against
    /// it, and always has the rest of the steering left. All of it is for a rider standing up,
    /// FullStrengthKm down the mountain. Never changed once made.
    /// </summary>
    public sealed class WindTuning
    {
        /// <summary>The wind blows harder further down the mountain: this share of it at the start line, all of it from FullStrengthKm on.</summary>
        public const float StartShare = 0.75f;
        public const float FullStrengthKm = 8f;

        /// <summary>A wind to lean on: let go and the board wanders off, and a light hand holds it.</summary>
        public static readonly WindTuning Easy = new WindTuning(1.2f, 4f, 0.10f, 0.22f, 20f);

        /// <summary>A fight: nobody rides straight with the stick let go.</summary>
        public static readonly WindTuning Normal = new WindTuning(2.5f, 8f, 0.22f, 0.46f, 40f);

        /// <summary>A gale: more than half the steering goes on it at the height of a gust.</summary>
        public static readonly WindTuning Hard = new WindTuning(3.5f, 10f, 0.30f, 0.60f, 50f);

        /// <summary>The worst there is that a board can still be steered round a tree in, either way.</summary>
        public static readonly WindTuning Extreme = new WindTuning(4.2f, 11.5f, 0.32f, 0.64f, 58f);

        /// <summary>m/s sideways of the wind that never stops, and at the height of the strongest gust.</summary>
        public readonly float SteadyPush;
        public readonly float GustPush;

        /// <summary>The same two as a turn: shares of the board's turn at full steer.</summary>
        public readonly float SteadyTurn;
        public readonly float GustTurn;

        /// <summary>Degrees from straight downhill the wind alone turns a board to, and no further.</summary>
        public readonly float NoseLimit;

        /// <summary>Made here only.</summary>
        private WindTuning(float steadyPush, float gustPush, float steadyTurn, float gustTurn, float noseLimit)
        {
            SteadyPush = steadyPush;
            GustPush = gustPush;
            SteadyTurn = steadyTurn;
            GustTurn = gustTurn;
            NoseLimit = noseLimit;
        }

        /// <summary>The wind of a difficulty.</summary>
        public static WindTuning For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Easy;
                case Difficulty.Hard: return Hard;
                case Difficulty.Extreme: return Extreme;
                default: return Normal;
            }
        }

        /// <summary>The wind's share this far down the mountain (km).</summary>
        public static float Share(float distanceKm)
        {
            float t = distanceKm / FullStrengthKm;
            t = t > 0f ? (t < 1f ? t : 1f) : 0f;
            return StartShare + (1f - StartShare) * t;
        }

        /// <summary>m/s sideways at the height of the strongest gust there is this far down.</summary>
        public float PeakPush(float distanceKm) => GustPush * Share(distanceKm);
    }
}
