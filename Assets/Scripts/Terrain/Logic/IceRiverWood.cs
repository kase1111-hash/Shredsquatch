using System;
using System.Collections.Generic;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The wood on the ice river's banks: dark spruces from the snow beside the ice right across to the next lane's river, so
    /// that the river is the way through. It leaves open
    /// - the shoulder: nothing with a trunk nearer the river's middle than Shoulder, on either bank;
    /// - the head: the wood begins far down by the river and high up between two rivers, and so opens like a funnel on to the ice;
    /// - the chutes: slanted ways through it, every ChuteStep metres, that lead from between two rivers down to the banks;
    /// - and a line straight down between every two rows of trunks, for whoever rides in all the same: slow and narrow, but nobody is walled in.
    ///
    /// The trees stand in rows down the slope that sway gently, a whole number of them to a lane, each on its own side of the line
    /// between two lanes. Every place in a row holds one tree or none, worked out from nothing but its number, so a rectangle's trees are the same whoever
    /// asks, and nothing here allocates. They are tree-line trees (TreeLineArt draws them), all of them upright. The section's flags and
    /// IceRiverLayout.IsReserved say nothing of the wood: ask here.
    ///
    /// Pure in the seed, the settings and the place. Salts 672-677 of the ice river's. Engine-free.
    /// </summary>
    public static class IceRiverWood
    {
        /// <summary>No trunk stands nearer the river's middle than this (m): 21 m of open snow beside the ice, where the riders and the sleds pass.</summary>
        public const double Shoulder = 57;

        /// <summary>The wood's head (m into the section) on the line between two lanes, and how many metres further down it begins for each metre nearer the river.</summary>
        public const double HeadFrom = 60, HeadSlope = 1.2;

        /// <summary>The rows end between these (m into the section), each at a place of its own.</summary>
        public const double FootFrom = 2110, FootTo = 2165;

        /// <summary>How many rows of trees there are to a lane, and how far apart they stand (m).</summary>
        public const int Rows = 57;
        public const double RowWidth = IceRiverLayout.LanePitch / Rows;

        /// <summary>The rows swing this far either way (m) over waves this long (m).</summary>
        public const double Sway = 5, SwayWave = 620;

        /// <summary>The places of a row are this far apart (m). Every second one holds a tree, in turn from row to row; the ones between only at the wood's edges.</summary>
        public const double Station = 5;

        /// <summary>How far a tree may stray from its place (m): across, down, and down for those between.</summary>
        public const double JitterX = 1.2, JitterZ = 2, JitterBetween = 0.8;

        /// <summary>Among so many trees one is missing here and there.</summary>
        public const double Missing = 0.05;

        /// <summary>A chute's half width, square across it, how many metres it goes down for each metre toward the river, and how far apart they are (m).</summary>
        public const double ChuteHalf = 7, ChuteSlope = 1.6, ChuteStep = 230;

        /// <summary>The first chute leaves the line between two lanes here (m into the section), every one up to so much further down; and how many there are.</summary>
        public const double ChuteFrom = 150, ChuteShift = 24;
        public const int Chutes = 8;

        /// <summary>The wood's edge: the first trees behind the bank (m from the shoulder) and below the head (m down), closest together there.</summary>
        public const double EdgeBank = 9, EdgeHead = 12;

        /// <summary>How tall the trees of the edge are, those behind them, and the young ones between (m).</summary>
        public const double EdgeMin = 22, EdgeMax = 28, TallMin = 18, TallMax = 26, YoungMin = 10, YoungMax = 17;

        // Beside a chute the first trees stand this deep (m), and behind the bank's first the big ones thin out over as much again as EdgeBank
        private const double ChuteEdge = 4.5;

        private const float KeepEdge = 1f, KeepBetween = 0.9f, KeepYoung = 0.7f, KeepTall = 0.6f, KeepFar = 0.3f;

        public const int SaltIceRiverWoodX = 672, SaltIceRiverWoodZ = 673, SaltIceRiverWoodLook = 674, SaltIceRiverWoodKind = 675, SaltIceRiverWoodWay = 676, SaltIceRiverWoodEnd = 677;

        #region The trees

        /// <summary>
        /// Adds the trees whose foot lies in [minX, maxX) x [minZ, maxZ) to output (not cleared first), in a fixed order, and returns
        /// how many it added.
        /// </summary>
        public static int TreesInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<TreeLineTree> output)
        {
            if (output == null || !IceRiverLayout.On(s) || !(maxX > minX) || !(maxZ > minZ) || !(maxX - minX < 1e5) || !IceRiverLayout.Reaches(minZ, maxZ)) return 0;
            int added = 0;
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double start = IceRiverLayout.Start(cycle);
                Range(minX, minZ - start, maxX, maxZ - start, out int row0, out int row1, out int n0, out int n1);
                for (int row = row0; row <= row1; row++)
                {
                    for (int n = n0; n <= n1; n++)
                    {
                        if (!TryTree(seed, cycle, row, n, out TreeLineTree tree)) continue;
                        if (tree.X < minX || tree.X >= maxX || tree.Z < minZ || tree.Z >= maxZ) continue;
                        output.Add(tree);
                        added++;
                    }
                }
            }
            return added;
        }

        /// <summary>True when the foot of a trunk is nearer than reach metres to a course place.</summary>
        public static bool NearTrunk(int seed, TerrainFeatureSettings s, double x, double z, double reach)
        {
            if (!IceRiverLayout.On(s) || !IceRiverLayout.TryGetPlace(z, out int cycle, out double v)) return false;
            if (v + reach < HeadFrom || v - reach > FootTo) return false;
            Range(x - reach, v - reach, x + reach, v + reach, out int row0, out int row1, out int n0, out int n1);
            for (int row = row0; row <= row1; row++)
            {
                for (int n = n0; n <= n1; n++)
                {
                    if (!TryTree(seed, cycle, row, n, out TreeLineTree tree)) continue;
                    double dx = tree.X - x, dz = tree.Z - z;
                    if (dx * dx + dz * dz < reach * reach) return true;
                }
            }
            return false;
        }

        // The rows, and the places down them, that a tree in the rectangle may belong to (v metres into the section)
        private static void Range(double minX, double minV, double maxX, double maxV, out int row0, out int row1, out int n0, out int n1)
        {
            const double aside = Sway + JitterX;
            row0 = (int)Math.Floor((minX - aside) / RowWidth + 0.5 * Rows - 0.5);
            row1 = (int)Math.Ceiling((maxX + aside) / RowWidth + 0.5 * Rows - 0.5);
            n0 = (int)Math.Floor((Math.Max(HeadFrom, minV) - JitterZ) / Station);
            n1 = (int)Math.Ceiling((Math.Min(FootTo, maxV) + JitterZ) / Station);
        }

        // The tree at a row's n-th place, if one stands there
        private static bool TryTree(int seed, int cycle, int row, int n, out TreeLineTree tree)
        {
            tree = default;
            bool between = ((row + n) & 1) != 0;
            int key = cycle * 4096 + n;
            double v = n * Station + (2 * TerrainFeatures.U01(seed, row, key, SaltIceRiverWoodZ) - 1) * (between ? JitterBetween : JitterZ);
            double aside = (2 * TerrainFeatures.U01(seed, row, key, SaltIceRiverWoodX) - 1) * JitterX;

            // Across from the lane's middle, as the rows count it, and on the course
            int lane = (int)Math.Floor(row / (double)Rows);
            double across = (row - lane * Rows + 0.5) * RowWidth - 0.5 * IceRiverLayout.LanePitch + aside;
            double x = lane * IceRiverLayout.LanePitch + across + SwayAt(seed, cycle, v);

            if (!Stands(seed, cycle, lane, x, across, v, out double bank, out double head, out double chute)) return false;
            if (v > FootFrom + (FootTo - FootFrom) * TerrainFeatures.U01(seed, row, cycle, SaltIceRiverWoodEnd)) return false;

            uint kind = TerrainFeatures.Hash(seed, row, key, SaltIceRiverWoodKind);
            double roll = (kind & 0xFFFF) / 65536.0, second = (kind >> 16) / 65536.0;
            bool edge = bank < EdgeBank || head < EdgeHead;
            if (between && !edge) return false;
            if (roll < Missing && !edge) return false;

            uint look = TerrainFeatures.Hash(seed, row, key, SaltIceRiverWoodLook);
            double tall = (look >> 8 & 0xFF) / 255.0;
            tree.X = x;
            tree.Z = IceRiverLayout.Start(cycle) + v;
            tree.Variant = (int)(look & 7u);
            tree.Yaw = (look >> 16) * (360.0 / 65536.0);
            if (between) Dress(ref tree, TreeLineRole.Thicket, YoungMin, YoungMax, tall, KeepBetween);
            else if (edge || chute < ChuteEdge || (bank < 2 * EdgeBank && second < 0.5)) Dress(ref tree, TreeLineRole.Bank, EdgeMin, EdgeMax, tall, KeepEdge);
            else
            {
                // Inside, tall bare-trunked trees or young ones thick on the ground, one or the other in patches
                double young = 0.40 + 0.25 * Math.Sin(x / 31 + v / 67) * Math.Cos(v / 43 - x / 90);
                if (second < young) Dress(ref tree, TreeLineRole.Thicket, YoungMin, YoungMax, tall, KeepYoung);
                else if (second < young + 0.22) Dress(ref tree, TreeLineRole.Glade, TallMin, TallMax, tall, KeepTall);
                else Dress(ref tree, TreeLineRole.Filler, TallMin, TallMax, tall, KeepFar);
            }
            return true;
        }

        private static void Dress(ref TreeLineTree tree, TreeLineRole role, double min, double max, double tall, float keep)
        {
            tree.Role = role;
            tree.Height = min + (max - min) * tall;
            tree.Keep = keep;
        }

        #endregion

        #region Where the wood is

        // Whether a trunk may stand at x (across from the lane's middle as the rows count it, which leaves the sway out) and v, and how
        // deep in the wood that is: behind the bank, below the head and beside the nearest chute (m)
        private static bool Stands(int seed, int cycle, int lane, double x, double across, double v, out double bank, out double head, out double chute)
        {
            bank = head = chute = 0;
            double inland = 0.5 * IceRiverLayout.LanePitch - Math.Abs(across);      // metres from the line between two lanes
            head = v - HeadFrom - HeadSlope * inland;
            if (head < 0 || v > FootTo) return false;
            bank = Math.Abs(x - IceRiverLayout.CentreX(seed, cycle, lane, (float)v)) - Shoulder;
            if (bank < 0) return false;
            chute = FromChute(seed, cycle, inland, v) - ChuteHalf;
            return chute >= 0;
        }

        // Metres to the middle of the nearest chute, square across it
        private static double FromChute(int seed, int cycle, double inland, double v)
        {
            double from = v - ChuteSlope * inland, nearest = double.MaxValue;
            int guess = (int)Math.Floor((from - ChuteFrom) / ChuteStep);
            for (int i = Math.Max(0, guess - 1); i <= Math.Min(Chutes - 1, guess + 1); i++) nearest = Math.Min(nearest, Math.Abs(from - ChuteAt(seed, cycle, i)));
            return nearest / ChuteLength;
        }

        // How long a chute is for each metre toward the river
        private static readonly double ChuteLength = Math.Sqrt(1 + ChuteSlope * ChuteSlope);

        /// <summary>Where a cycle's i-th chute leaves the line between two lanes (m into the section): one to each side from there, for the lanes on both.</summary>
        public static double ChuteAt(int seed, int cycle, int i)
        {
            return ChuteFrom + i * ChuteStep + ChuteShift * TerrainFeatures.U01(seed, cycle, i, SaltIceRiverWoodWay);
        }

        /// <summary>How far the rows have swung to the right, v metres into the section (m).</summary>
        public static double SwayAt(int seed, int cycle, double v)
        {
            return Sway * Math.Sin(2 * Math.PI * (v / SwayWave + TerrainFeatures.U01(seed, cycle, -1, SaltIceRiverWoodWay)));
        }

        // How deep in the wood a course place is (m): the least of behind the bank, below the head, above the foot and beside a chute. Under 0 out of it
        private static double Depth(int seed, int cycle, double x, double v)
        {
            if (v < HeadFrom - EdgeHead || v > FootTo + EdgeHead) return double.MinValue;
            double plain = x - SwayAt(seed, cycle, v);
            int lane = IceRiverLayout.LaneOf(plain);
            double inland = 0.5 * IceRiverLayout.LanePitch - Math.Abs(plain - lane * IceRiverLayout.LanePitch);
            double head = (v - HeadFrom - HeadSlope * inland) / HeadLength;
            if (head < -EdgeHead) return head;
            double bank = Math.Abs(x - IceRiverLayout.CentreX(seed, cycle, lane, (float)v)) - Shoulder;
            if (bank < -EdgeHead) return bank;
            return Math.Min(Math.Min(head, bank), Math.Min(0.5 * (FootFrom + FootTo) - v, FromChute(seed, cycle, inland, v) - ChuteHalf));
        }

        private static readonly double HeadLength = Math.Sqrt(1 + HeadSlope * HeadSlope);

        /// <summary>True among the trees: not on the shoulder, in a chute, above the head or below the foot.</summary>
        public static bool Covers(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return IceRiverLayout.On(s) && IceRiverLayout.TryGetPlace(z, out int cycle, out double v) && Depth(seed, cycle, x, v) > 0;
        }

        /// <summary>How much of a wood's floor the snow at a course place is (0 to 1), as GroundTint draws it: shade and needles under the trees, a little out from them, and none in the chutes.</summary>
        public static double FloorShare(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!IceRiverLayout.On(s) || !IceRiverLayout.TryGetPlace(z, out int cycle, out double v)) return 0;
            return FloorMost * TerrainFeatures.Smooth(-3, 7, Depth(seed, cycle, x, v));
        }

        private const double FloorMost = 0.8;

        /// <summary>
        /// The course x nearest to x at z to ride straight on from: among the trees the line between two rows, in and round the river
        /// IceRiverLayout.NearestOpenX, and x itself where nothing stands. For OpenSnow and SnowAhead to look round first.
        /// </summary>
        public static double NearestOpenX(int seed, double x, double z)
        {
            if (!IceRiverLayout.TryGetPlace(z, out int cycle, out double v) || Depth(seed, cycle, x, v) < -RiderRelocation.TreeClear) return IceRiverLayout.NearestOpenX(seed, x, z);
            return NearestLine(seed, cycle, x, v);
        }

        // The line between two rows nearest to x: one of them runs along the line between two lanes
        private static double NearestLine(int seed, int cycle, double x, double v)
        {
            double sway = SwayAt(seed, cycle, v), half = 0.5 * IceRiverLayout.LanePitch;
            return Math.Round((x - sway + half) / RowWidth) * RowWidth - half + sway;
        }

        #endregion
    }
}
