using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Yukigassen
{
    /// <summary>One snow fort of a gauntlet, in the gauntlet's own measure.</summary>
    public struct YukigassenFort
    {
        /// <summary>Metres across from the river's middle, and down from the start line.</summary>
        public float U, W;
        /// <summary>-1 the red side (left as one rides), +1 the blue one.</summary>
        public int Side;
        /// <summary>Radians its wall is turned from square to the hill toward the lane.</summary>
        public float Yaw;
        /// <summary>Which of the few shapes a fort comes in.</summary>
        public int Shape;
    }

    /// <summary>Somebody who throws: where they stand, and who they are.</summary>
    public struct YukigassenSpot
    {
        public float U, W;
        public int Side, Fort;
        /// <summary>Those of the lowest ranks play when there are fewer players than places.</summary>
        public int Rank;
        /// <summary>0 to 1: whose clothes and voice they have.</summary>
        public double Look;
    }

    /// <summary>
    /// The snow gauntlet on top of the ice river: two teams behind snow forts, red on the left and blue on the right by
    /// turns, and a lane between them. In its own measure: u across from the river's middle, w down from the start
    /// line (IceRiverLayout.GauntletFrom), heights over the ice. The river runs straight there and falls evenly, so the
    /// whole of it is one flat, tilted place. Pure in the seed and the river.
    /// Salts 710-719. Engine-free.
    /// </summary>
    public sealed class YukigassenLayout
    {
        /// <summary>From the start line to the finish (m).</summary>
        public const float Length = IceRiverLayout.GauntletTo - IceRiverLayout.GauntletFrom;

        /// <summary>Forts, and places to stand behind them.</summary>
        public const int Forts = 16, Spots = 18;

        /// <summary>How many shapes of fort there are.</summary>
        public const int Shapes = 3;

        /// <summary>Nothing stands nearer to the middle than this but the two arches' cloth overhead (m).</summary>
        public const float LaneHalf = 6f;

        /// <summary>A fort's middle is this far out, give or take (m); its wall's half width, how high it is, and how far behind it they stand.</summary>
        public const float FortOut = 9.3f, FortOutJitter = 0.7f, WallHalf = 1.75f, WallHigh = 0.92f, StandBehind = 0.95f;

        private const float FirstFort = 38f, FortStep = 16.8f, FortJitter = 2.6f, PairApart = 0.8f;

        public const int SaltYukigassenPlace = 710, SaltYukigassenLook = 711, SaltYukigassenThrow = 712;

        public readonly int Seed, Cycle, Lane;
        public readonly YukigassenFort[] Fort = new YukigassenFort[Forts];
        public readonly YukigassenSpot[] Spot = new YukigassenSpot[Spots];

        // Who sits out first when there are fewer players: the two extra ones, then forts well apart, the first and the last never
        private static readonly int[] SitsOut = { 16, 17, 10, 5, 13, 2, 7, 11, 4, 9, 14, 1, 6, 12, 3, 8, 0, 15 };

        public YukigassenLayout(int seed, int cycle, int lane)
        {
            Seed = seed;
            Cycle = cycle;
            Lane = lane;
            int river = lane * 31 + cycle * 7, first = Roll(river, 90) < 0.5 ? -1 : 1, shape = (int)(Roll(river, 91) * Shapes);
            for (int i = 0; i < Forts; i++)
            {
                int side = i % 2 == 0 ? first : -first;
                float outward = FortOut + ((float)Roll(river, i) * 2f - 1f) * FortOutJitter;
                Fort[i] = new YukigassenFort
                {
                    Side = side, U = side * outward, W = FirstFort + i * FortStep + ((float)Roll(river, i + 20) * 2f - 1f) * FortJitter,
                    Shape = (i + shape) % Shapes, Yaw = Turned((i + shape) % Shapes, side)
                };
                Spot[i] = Stand(i, 0f, river, i);
            }
            // Two of the forts in the middle of it hold two, one on each side
            for (int extra = 0; extra < Spots - Forts; extra++)
            {
                int fort = 4 + extra * 5 + 2 * (int)(Roll(river, 80 + extra) * 2);
                Spot[fort] = Stand(fort, -PairApart, river, fort);
                Spot[Forts + extra] = Stand(fort, PairApart, river, Forts + extra);
            }
            for (int i = 0; i < Spots; i++) Spot[SitsOut[i]].Rank = Spots - 1 - i;
        }

        /// <summary>
        /// How far a shape of fort is turned to the lane on its side (radians). It goes with the shape, as a fort's model is turned and
        /// leaned with the hill once and for all.
        /// </summary>
        public static float Turned(int shape, int side) => side * (0.44f + 0.09f * shape);

        /// <summary>What the ice falls by there, metres a metre.</summary>
        public const float Fall = (float)CourseMap.IceRiverGrade;

        /// <summary>The number the river goes by for what has paid (YukigassenPay.River).</summary>
        public long River => YukigassenPay.River(Cycle, Lane);

        private double Roll(int river, int n) => TerrainFeatures.U01(Seed, river, n, SaltYukigassenPlace);

        private YukigassenSpot Stand(int fort, float aside, int river, int spot)
        {
            YukigassenFort f = Fort[fort];
            InFort(f, aside, StandBehind, out float u, out float w);
            return new YukigassenSpot { U = u, W = w, Side = f.Side, Fort = fort, Look = TerrainFeatures.U01(Seed, river, spot, SaltYukigassenLook) };
        }

        /// <summary>A place in a fort's own space (x along its wall, z from the wall to those behind it) in the gauntlet's.</summary>
        public static void InFort(in YukigassenFort f, float x, float z, out float u, out float w)
        {
            float cos = MathF.Cos(f.Yaw), sin = MathF.Sin(f.Yaw);
            u = f.U + x * cos + z * sin;
            w = f.W - x * sin + z * cos;
        }

        /// <summary>
        /// Which river's gauntlet is the next for somebody at course (x, z), and where they are in it: true from reach metres above its
        /// start line to past metres below its finish.
        /// </summary>
        public static bool TryNear(int seed, TerrainFeatureSettings s, float x, double z, float reach, float past, out RiverPlace place, out float w)
        {
            w = 0f;
            if (!IceRiverLayout.TryAt(seed, s, x, z, out place)) return false;
            w = place.V - IceRiverLayout.GauntletFrom;
            return w >= -reach && w <= Length + past;
        }
    }
}
