using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What stands in a canyon and on its walls, by its place on the strip (v metres down, u across): spurs of rock that make
    /// narrows of the bends, a split rock in the chamber, drifted logs to hop, bridges of rock overhead, falls of ice, lanterns and
    /// strings of flags. Everything a rider can meet leaves them more than RoomLeast to pass, and everything overhead hangs higher
    /// than anybody jumps from the floor.
    /// </summary>
    public static partial class CanyonShape
    {
        /// <summary>The narrowest a rider ever has it, between the solid walls (m).</summary>
        public const double RoomLeast = 5.5;

        /// <summary>The smooth solid stands this far (m) in front of the rock's line.</summary>
        public const double Guide = CouloirFaces.Guide;

        /// <summary>The split rock in the chamber: half its width and length, and how high (m).</summary>
        public const double IslandHalf = 1.9, IslandLong = 6.5, IslandHigh = 4.6;

        /// <summary>A log lies this high over the snow (m) with its drift this long up the hill of it.</summary>
        public const double LogHigh = 0.95, LogRamp = 6.5;

        /// <summary>A bridge: half its length down the slope, and how thick it is over the middle of the floor (m).</summary>
        public const double BridgeLong = 3.4, BridgeThick = 2.6;

        /// <summary>No bridge stands nearer the lip than this (v), where riders still fly; and its underside is this far over the floor at least.</summary>
        public const double BridgeFrom = 200, BridgeClear = 9;

        public const int Logs = 2, Bridges = 2, Falls = 6, Lamps = 8;

        private const double SpurReach = 15;        // half of a spur's length down the canyon

        // Metres a wall juts in at v: both walls at the first and the last bend
        private static double SpurAt(in Canyon c, int side, double v)
        {
            return Jut(in c, side, 0, v - c.V1) + Jut(in c, side, 1, v - c.V3);
        }

        private static double Jut(in Canyon c, int side, int k, double from)
        {
            double t = Math.Abs(from) / SpurReach;
            if (t >= 1) return 0;
            double far = 0.9 + 0.7 * TerrainFeatures.U01(c.Id, k, side, SaltCanyonRock);
            return far * 0.5 * (1 + Math.Cos(Math.PI * t));
        }

        private static double Dice(in Canyon c, int what, int k) => TerrainFeatures.U01(c.Id, what, k, SaltCanyonPlace);

        /// <summary>The split rock's middle.</summary>
        public static void Island(in Canyon c, out double u, out double v)
        {
            v = c.V2 + 2;
            u = MiddleAt(in c, v) + 1.2 * (Dice(in c, 0, 0) - 0.5);
        }

        /// <summary>Half the split rock's width (m) so far down from its middle, to its solid: a boat, its point up the hill.</summary>
        public static double IslandAt(double from)
        {
            double t = from / IslandLong;
            if (t <= -1 || t >= 1) return 0;
            return IslandHalf * (t < 0.2 ? (t + 1) / 1.2 : (1 - t) / 0.8);
        }

        /// <summary>Where log number k lies across the floor: the first at the first bend's start, the last where the floor begins to rise.</summary>
        public static double LogV(in Canyon c, int k) => k == 0 ? 142 + 6 * Dice(in c, 1, 0) : 416 + 8 * Dice(in c, 1, 1);

        /// <summary>Bridge number k, if the canyon has it: always one, two canyons in three both.</summary>
        public static bool TryBridge(in Canyon c, int k, out double v)
        {
            v = k == 0 ? 218 + 5 * Dice(in c, 2, 0) : 296 + 5 * Dice(in c, 2, 1);
            double which = Dice(in c, 2, 2);
            return which > 1.0 / 3 || (which < 1.0 / 6 ? k == 0 : k == 1);
        }

        /// <summary>Fall of ice number k, if there is one: which wall, how far down, and half its width.</summary>
        public static bool TryFall(in Canyon c, int k, out int side, out double v, out double half)
        {
            v = k == 0 ? 126 : k == 1 ? 166 : k == 2 ? 238 : k == 3 ? 276 : k == 4 ? 318 : 354;
            v += 6 * (Dice(in c, 3, k) - 0.5);
            side = Dice(in c, 4, k) < 0.5 ? -1 : 1;
            half = 2.2 + 2.2 * Dice(in c, 5, k);
            return Dice(in c, 6, k) < 0.72;
        }

        /// <summary>Lantern number k: by turns on either wall, all the way through.</summary>
        public static void Lamp(in Canyon c, int k, out int side, out double v)
        {
            side = (k & 1) == 0 ? -c.Side : c.Side;
            v = 104 + 43 * k + 6 * (Dice(in c, 7, k) - 0.5);
        }

        /// <summary>Strings of flags hang from wall to wall over the end of the way in and the start of the way out.</summary>
        public static double FlagsV(int k) => k == 0 ? 106 : 398;

        /// <summary>
        /// The coins on a canyon's floor, one after the other: number k's place, or false past the last. (The first metres of the strip
        /// have BigRideLayout's.) They show the way round every bend and past the split rock.
        /// </summary>
        public static bool TryCoin(in Canyon c, int k, out double u, out double v)
        {
            // Down onto the floor and round the first bend, past the rock, round the last bend, and out
            u = v = 0;
            if (k < 0 || k >= Coins) return false;
            v = k < 10 ? 100 + 9 * k : k < 17 ? c.V2 - 27 + 9 * (k - 10) : k < 23 ? c.V3 - 18 + 9 * (k - 17) : 420 + 10 * (k - 23);
            u = MiddleAt(in c, v);
            if (k >= 10 && k < 17) u += (Dice(in c, 8, 0) < 0.5 ? -1 : 1) * 5.2 * Smooth(1 - Math.Max(0, Math.Abs(v - c.V2) - 8) / 14);
            return true;
        }

        public const int Coins = 30;

        /// <summary>
        /// The place nearest to u where a rider can stand on the floor at v, margin metres clear of the rock and of the split rock. Beside
        /// the canyon, up on its rim, and where it has no walls, that is u itself.
        /// </summary>
        public static double NearestFloor(in Canyon c, double u, double v, double margin)
        {
            if (!HasRock(v)) return u;
            double middle = MiddleAt(in c, v);
            if (Math.Abs(u - middle) >= StepAt(in c, v) + Math.Max(CliffStep.Cell, Bank(v)) + 1) return u;
            double left = middle - RockAt(in c, -1, v) + Guide + margin, right = middle + RockAt(in c, 1, v) - Guide - margin;
            if (left > right) left = right = 0.5 * (left + right);
            double at = Math.Max(left, Math.Min(right, u));

            Island(in c, out double rockU, out double rockV);
            if (v <= rockV - IslandLong - 3 || v >= rockV + IslandLong + 1) return at;
            double clear = IslandHalf + margin, off = at - rockU;
            if (Math.Abs(off) >= clear) return at;
            double one = rockU - clear, other = rockU + clear;
            bool leftIs = off < 0 ? one >= left || other > right : other > right && one >= left;
            return leftIs ? Math.Max(left, one) : Math.Min(right, other);
        }

        /// <summary>True where walls stand to both sides, deep enough that the floor is the only way.</summary>
        public static bool InWalls(double v) => v > 60 && v < RockIn;

        /// <summary>True for a place down in the canyon, between its walls.</summary>
        public static bool OnFloor(in Canyon c, double u, double v)
        {
            return InWalls(v) && Math.Abs(u - MiddleAt(in c, v)) < HalfAt(in c, v);
        }
    }
}
