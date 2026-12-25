using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Props
{
    /// <summary>
    /// The way-boards to the canyons and the mine shafts (BigRideLayout), so that they are found: some 250 to 400 m above each, where
    /// riders are most likely to come by. Straight up the hill from it, in its own lane (the start's, for the first of them), a board either
    /// side of the way says it is dead ahead; beside the runs to the left and right of it, and beside the chute that takes the
    /// middle of the start on some mountains, a board points the way over. PropLayout stands them up. Engine-free, course space.
    /// </summary>
    public static class BigRideSigns
    {
        public const string CanyonWord = "CANYON", MineWord = "MINE";

        /// <summary>The boards' styles (PropArt.InfoSign): the rock's red, and pit black with yellow letters.</summary>
        public const int CanyonStyle = 5, MineStyle = 6;

        /// <summary>How far above a strip they stand (m): never nearer than there is time to steer over, never so far that it is forgotten.</summary>
        public const double Least = 250, Most = 400;

        /// <summary>A place to stand a board: beside a line, this far from it to one side, further out in steps if the ground is taken.</summary>
        public struct Board
        {
            public string Text;
            public int Style, Side;
            public double CentreX, Offset, Z;
        }

        private const double AheadAt = 260, AcrossAt = 330;     // metres above the strip: the boards dead ahead, and those that point over
        private const double AheadHalf = 7;                     // between the two dead ahead and the middle of the way
        private const double Farthest = 300;                    // a board points no further over than this (m)

        /// <summary>What a board says, pointing to a side (-1 left, +1 right as the rider sees it) or straight on (0).</summary>
        public static string TextOf(BigRideKind kind, int side)
        {
            string word = kind == BigRideKind.Canyon ? CanyonWord : MineWord;
            return side < 0 ? PropArt.ArrowLeft + word : side > 0 ? word + PropArt.ArrowRight : PropArt.ArrowUp + " " + word + " " + PropArt.ArrowUp;
        }

        /// <summary>The style of one of these boards by its text; false for every other board.</summary>
        public static bool TryStyle(string text, out int style)
        {
            style = 0;
            if (!PropArt.IsWayBoard(text)) return false;
            style = text.Contains(CanyonWord) ? CanyonStyle : MineStyle;
            return true;
        }

        /// <summary>Adds the boards one big ride should have to output (not cleared first), with the first place each may stand.</summary>
        public static void For(int seed, TerrainFeatureSettings s, in BigRide ride, List<Board> output)
        {
            // Dead ahead: a gate of two in a start lane, where everybody comes by, one elsewhere
            bool start = BigRideLayout.IsStartLane(seed, s, ride.Lane);
            string ahead = TextOf(ride.Kind, 0);
            for (int side = -1; side <= 1; side += 2)
            {
                if (start || side == ride.Side) Add(output, ride.Kind, ahead, ride.X, AheadHalf, side, ride.Z - AheadAt);
            }

            // Beside the runs to its left and right, on the edge nearest to it
            double z = ride.Z - AcrossAt;
            for (int side = -1; side <= 1; side += 2)
            {
                double x = RunLayout.BaseX(RunLayout.TrackOf(ride.X + side * 0.5 * RunLayout.TrackPitch));
                RunKind kind = RunLayout.KindAt(seed, s, x, z, out _, out double centre);
                if (kind == RunKind.None && !start) continue;
                double edge = kind == RunKind.TreeRun ? RunLayout.TreeRunHalfWidth + 1.5 : RunLayout.HalfWidth + 2;
                Add(output, ride.Kind, TextOf(ride.Kind, -side), centre, edge, -side, z);
            }

            // A chute down the middle of the start: whoever rides it is told of the lane beside it
            if (start && ride.Lane != 0 && TerrainFeatures.TryGetChute(seed, s, 0, out double jitter, out double phase))
            {
                double centre = TerrainFeatures.ChuteCentre(0, z, jitter, phase);
                int over = Math.Sign(ride.X - centre);
                if (Math.Abs(ride.X - centre) <= Farthest) Add(output, ride.Kind, TextOf(ride.Kind, over), centre, TerrainFeatures.ChuteHalfWidth + 6, over, z);
            }
        }

        private static void Add(List<Board> output, BigRideKind kind, string text, double centre, double edge, int side, double z)
        {
            output.Add(new Board
            {
                Text = text, Style = kind == BigRideKind.Canyon ? CanyonStyle : MineStyle, Side = side,
                CentreX = centre, Offset = edge + PropArt.InfoSignWidth(text) * 0.5, Z = z
            });
        }
    }
}
