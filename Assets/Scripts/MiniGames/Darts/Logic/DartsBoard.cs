using System;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The lodge's dartboard. Rings only, each with its number on it, so that nearer the middle is always better and
    /// nobody has to know the twenty numbers of a pub's board. Positions are metres from its middle, x to the
    /// thrower's right and y up. DartsArt draws these same rings. Engine-free.
    /// </summary>
    public static class DartsBoard
    {
        /// <summary>From the oche to the board's face, and from the floor up to its middle (m).</summary>
        public const float Distance = 2.37f, MiddleY = 1.73f, FaceZ = Distance - FaceOut;

        /// <summary>The board's face stands this far out from the wall it hangs on (m).</summary>
        public const float FaceOut = 0.11f;

        /// <summary>The rings from the middle out: how far each reaches (m), and what a dart in it is worth.</summary>
        private static readonly float[] Reaches = { 0.021f, 0.056f, 0.102f, 0.150f, 0.200f };
        private static readonly int[] Points = { 50, 25, 15, 10, 5 };

        /// <summary>The round board itself, its black edge included.</summary>
        public const float Radius = 0.236f;

        /// <summary>The most one dart can make.</summary>
        public const int Bullseye = 50;

        public static int Rings => Points.Length;
        public static float ReachOf(int ring) => Reaches[ring];
        public static int PointsOf(int ring) => Points[ring];

        /// <summary>What a dart here is worth: 0 off the rings.</summary>
        public static int Score(float x, float y)
        {
            float away = MathF.Sqrt(x * x + y * y);
            for (int i = 0; i < Reaches.Length; i++)
            {
                if (away <= Reaches[i]) return Points[i];
            }
            return 0;
        }
    }
}
