using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The vertical step at the lip of a drop or a cliff jump. The snow stands at full height down to
    /// the lip row and falls nearly all of it in one 4 m cell of the grid, and the row itself jogs a
    /// cell or two up and down the slope beside the lane, so the edge has notches and buttresses. The
    /// step's own slope is never seen or ridden: a cap of snow (RockFaceArt) carries the table out over
    /// it to a square edge, and a face of rock hangs from that edge in front of it.
    ///
    /// Everything here is a pure function of the seed, the drop and the position, for every chunk that
    /// asks. Rows and columns are the world's 4 m grid lines, whatever the grid a chunk is built on.
    /// </summary>
    public static class CliffStep
    {
        /// <summary>Metres between the snow's grid lines, and so how far down the slope the step reaches.</summary>
        public const double Cell = 4;

        /// <summary>The share of a cliff's height that falls in the step; the rest is the landing's slope.</summary>
        public const double CliffShare = 0.88;

        /// <summary>A drop falls all of its height in the step: a smaller one would be a slope, not an edge.</summary>
        public const double DropShare = 1;

        /// <summary>Metres: the rock face and the cap run out as far as the step is this high. Lower than this it is only snow.</summary>
        public const double LowestFace = 1.2;

        /// <summary>
        /// The lip row stays on the lip's own line this far (m) past the core: under the launch zone and the
        /// poles, and with room for the first buttress's side to swell without coming into the lane.
        /// </summary>
        public const double StraightMargin = 7.5;

        /// <summary>Rock stands above the lip no nearer the core than this (m): outside the launch zone and past the poles.</summary>
        public const double HornMargin = 3;

        /// <summary>The furthest the lip row jogs, in cells: up the slope (a notch) and down it (a buttress).</summary>
        public const int MostUp = 2;
        public const int MostDown = 1;

        public const int SaltLipJog = 260;
        public const int SaltLipHold = 261;

        /// <summary>The grid column (x = 4 k) whose lip row a position across the slope belongs to.</summary>
        public static int ColumnOf(double x)
        {
            return (int)Math.Floor(x / Cell + 0.5);
        }

        /// <summary>How much of the drop's height stands at this distance across the slope from its lip's middle, 0 to 1.</summary>
        public static double Across(in DropFeature d, double fromLip)
        {
            double dx = Math.Abs(fromLip);
            if (dx <= d.Core) return 1;
            if (dx < d.Core + d.Shoulder) return 0.5 * (1 + Math.Cos(Math.PI * (dx - d.Core) / d.Shoulder));
            return 0;
        }

        /// <summary>How high the step is at x, metres.</summary>
        public static double Height(in DropFeature d, double x)
        {
            return d.Height * d.StepShare * Across(in d, x - d.LipX);
        }

        /// <summary>How far down the slope (m, negative up it) the lip row of grid column k stands from the lip's own line.</summary>
        public static double Jog(int seed, in DropFeature d, int column)
        {
            double fromLip = column * Cell - d.LipX;
            double past = Math.Abs(fromLip) - (d.Core + StraightMargin);
            if (past <= 0 || Height(in d, column * Cell) < LowestFace) return 0;

            // Pairs of columns jog together, so no notch or buttress is narrower than 8 m
            int pair = (int)Math.Floor(past / (2 * Cell));
            int side = fromLip < 0 ? 0 : 1;
            int a = (int)Math.Floor(d.LipX);
            int b = (int)Math.Round(d.LipZ / Cell);
            if (pair > 0 && TerrainFeatures.U01(seed, a, b + 4096 * (2 * pair + side), SaltLipHold) < 0.25) pair--;

            double pick = TerrainFeatures.U01(seed, a, b + 4096 * (2 * pair + side), SaltLipJog);
            int cells = pick < 0.22 ? -MostUp : pick < 0.45 ? -1 : pick < 0.6 ? 0 : MostDown;
            return cells * Cell;
        }

        /// <summary>The world z of the lip row at x: the last grid row that stands at full height.</summary>
        public static double LipRow(int seed, in DropFeature d, double x)
        {
            return d.LipZ + Jog(seed, in d, ColumnOf(x));
        }

        /// <summary>
        /// The drop's height at (x, z): up over the run-up, level over the table, down StepShare of the
        /// way in the cell below the lip row and the rest of the way over the landing.
        /// </summary>
        public static double Profile(int seed, in DropFeature d, double x, double z)
        {
            double across = Across(in d, x - d.LipX);
            if (across <= 0) return 0;

            double u = z - d.LipZ;
            double along;
            if (u < -(d.RunUp + d.Table)) return 0;
            if (u < -d.Table) along = TerrainFeatures.Smooth(0, 1, (u + d.RunUp + d.Table) / d.RunUp);
            else
            {
                double below = z - LipRow(seed, in d, x);
                double foot = 1 - d.StepShare;
                if (below <= 0) along = 1;
                else if (below < Cell) along = 1 - d.StepShare * below / Cell;
                else if (u < d.Landing) along = foot * (1 - TerrainFeatures.Smooth(0, 1, (below - Cell) / (d.Landing - u + below - Cell)));
                else along = 0;
            }

            return d.Height * along * across;
        }

        /// <summary>
        /// True where (x, z) is in the step's own cell, or within margin metres of it up or down the slope:
        /// ground hidden under the cap and behind the rock, whose slope means nothing to a rider.
        /// </summary>
        public static bool InStep(int seed, in DropFeature d, double x, double z, double margin)
        {
            double u = z - d.LipZ;
            if (u < -MostUp * Cell - margin || u > (MostDown + 1) * Cell + margin) return false;
            if (Math.Abs(x - d.LipX) >= d.Core + d.Shoulder) return false;

            // Beside a jog the step runs along the column too
            double low = double.MaxValue, high = double.MinValue;
            int first = ColumnOf(x - margin - 0.5 * Cell), last = ColumnOf(x + margin + 0.5 * Cell);
            for (int k = first; k <= last; k++)
            {
                double row = d.LipZ + Jog(seed, in d, k);
                low = Math.Min(low, row);
                high = Math.Max(high, row);
            }
            return z >= low - margin && z <= high + Cell + margin;
        }

        /// <summary>InStep for whichever drop owns the cell (x, z) lies in; false where there is none.</summary>
        public static bool InStep(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            int i = (int)Math.Floor(x / TerrainFeatures.DropCellX);
            int j = (int)Math.Floor(z / TerrainFeatures.DropCellZ);
            return TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d) && InStep(seed, in d, x, z, margin);
        }

        /// <summary>The grid columns the rock face runs between (both ends have a step of LowestFace or more).</summary>
        public static void Columns(in DropFeature d, out int first, out int last)
        {
            first = last = ColumnOf(d.LipX);
            while (Height(in d, (first - 1) * Cell) >= LowestFace) first--;
            while (Height(in d, (last + 1) * Cell) >= LowestFace) last++;
        }

        /// <summary>
        /// The drop's rock face, ready for RockFaceArt.Build, in the space whose origin stands at world
        /// (originX, originZ). snow is the drawn snow's height at a world position, and must know the
        /// ground past any chunk's edge: one chunk builds the whole face. Rock rises above the lip only
        /// beside the lane, and never on a run or the strip kept clear beside it (RunLayout.ClearsTrees).
        /// onChunk is how many faces the chunk owns: two share its triangles, in wider blocks.
        /// </summary>
        public static RockFaceSpec Face(int seed, TerrainFeatureSettings s, in DropFeature d, Func<double, double, double> snow,
            double originX, double originZ, bool light, int onChunk = 1)
        {
            var spec = new RockFaceSpec
            {
                Seed = seed,
                OriginX = originX,
                OriginZ = originZ,
                BandHeight = d.IsCliff ? 3.1f : 2.3f,
                BlockWidth = onChunk > 1 ? 4f : 2f,
                Relief = d.IsCliff ? 1.9f : 1.1f,
                Light = light,
                ClosedStart = true,
                ClosedEnd = true
            };

            Columns(in d, out int first, out int last);
            DropFeature drop = d;
            StepOutline.Build(spec, StepOutline.Facing.DownSlope, first, last, first, last, 1, k => ColumnAt(seed, s, in drop, k), snow);
            return spec;
        }

        private static StepOutline.Column ColumnAt(int seed, TerrainFeatureSettings s, in DropFeature d, int k)
        {
            double x = k * Cell;
            double lip = LipRow(seed, in d, x);
            bool run = RunLayout.ClearsTrees(seed, s, x, lip) || RunLayout.ClearsTrees(seed, s, x - Cell, lip)
                || RunLayout.ClearsTrees(seed, s, x + Cell, lip);
            bool lane = Math.Abs(x - d.LipX) < d.Core + HornMargin;

            // The rock beside the lane stands highest where the snow's own height is going, so the
            // skyline breaks up instead of bowing down to the sides
            double sag = 1 - Across(in d, x - d.LipX);
            double crest = d.IsCliff ? 2.6 + 2.4 * sag : 1.4 + 1.2 * sag;
            return new StepOutline.Column { Lip = lip, Crest = lane || run ? 0 : (float)crest, Clear = lane || run };
        }

        /// <summary>Adds the drops and cliffs whose lip's middle stands in [minX, maxX) x [minZ, maxZ) to output: the faces one chunk owns.</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<DropFeature> output)
        {
            if (output == null || s == null || !s.Enabled || !s.Drops) return;
            int i1 = (int)Math.Floor(maxX / TerrainFeatures.DropCellX), j1 = (int)Math.Floor(maxZ / TerrainFeatures.DropCellZ);
            for (int i = (int)Math.Floor(minX / TerrainFeatures.DropCellX); i <= i1; i++)
            {
                for (int j = (int)Math.Floor(minZ / TerrainFeatures.DropCellZ); j <= j1; j++)
                {
                    if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d)) continue;
                    if (d.LipX >= minX && d.LipX < maxX && d.LipZ >= minZ && d.LipZ < maxZ) output.Add(d);
                }
            }
        }
    }
}
