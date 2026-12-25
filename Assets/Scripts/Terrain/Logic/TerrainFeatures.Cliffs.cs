using System;

namespace Shredsquatch.Terrain
{
    public static partial class TerrainFeatures
    {
        // Cliff jumps: the drop's shape, bigger, falling most of its height down a vertical face of rock (CliffStep)
        public const double CliffCore = 14;
        public const double CliffShoulder = 32;
        public const double CliffTable = 12;

        /// <summary>
        /// The 13 m cliffs' shoulders are a little wider than the 10 m ones', so the snow beside
        /// the lip stays under the 0.75 slope limit with the rollers fading in across it.
        /// </summary>
        public const double CliffShoulderExtreme = 34;

        /// <summary>How far the lip may sit from its cell's centre line across the slope.</summary>
        public const double CliffSpreadX = 56;

        /// <summary>No chute centre line comes closer than this to a cliff's lip (across the slope).</summary>
        public const double CliffChuteClearance = 96;

        // Hash salts (41-49 are the cliffs')
        public const int SaltCliffOn = 41;
        public const int SaltCliffX = 42;
        public const int SaltCliffZ = 43;

        /// <summary>
        /// The cliff jump owned by drop cell (i, j), if any. TryGetDrop asks for one only when the
        /// cell's drop roll failed, so a cell holds a drop or a cliff, never both.
        ///
        /// Contract (HeightOffset reads only the cell a point is in, so the shape must stay inside it):
        ///  - IsCliff = true; Core and Shoulder set (Core + Shoulder + 8 at most 56 m short of the cell centre's reach,
        ///    so |LipX - (i + 0.5) DropCellX| + Core + Shoulder + 8 &lt;= DropCellX / 2);
        ///  - LipZ - RunUp - Table - 24 &gt;= j DropCellZ and LipZ + Landing + 24 &lt;= (j + 1) DropCellZ;
        ///  - LipZ - RunUp - Table &gt;= FullZ, and kept clear of chutes as TryGetDrop does;
        ///  - none where GlacierLayout.BlocksFeatures (TryGetDrop has already checked this).
        ///
        /// Forest cliffs (from 2 km) stand 10 m, Extreme ones (from 5 km) 13 m on wider shoulders.
        /// The run-up is long enough (more than 7 times the height) that it never climbs more than
        /// 3% against the mountain's grade, and nothing beside the lip passes 0.72 but the step itself:
        /// CliffStep.CliffShare of the height falls in the one 4 m cell below the lip row, behind the rock
        /// face, and the rest is the landing's gentle slope. LipZ is a grid row (a multiple of 4 m).
        /// </summary>
        private static bool TryGetCliff(int seed, TerrainFeatureSettings s, int i, int j, out DropFeature d)
        {
            d = default;
            if (s == null || !s.Enabled || !s.Cliffs) return false;

            double cz = (j + 0.5) * DropCellZ;
            if (cz < ForestStartZ) return false;

            bool big = cz >= ExtremeStartZ;
            double p = big ? s.CliffChanceExtreme : s.CliffChanceForest;
            if (!(p > 0) || U01(seed, i, j, SaltCliffOn) >= p) return false;

            d.IsCliff = true;
            d.Height = big ? 13 : 10;
            d.RunUp = big ? 110 : 90;
            d.Table = CliffTable;
            d.Landing = big ? 48 : 40;
            d.Runout = CliffClearEnd - d.Landing;
            d.Core = CliffCore;
            d.Shoulder = big ? CliffShoulderExtreme : CliffShoulder;
            d.StepShare = CliffStep.CliffShare;

            d.LipX = (i + 0.5) * DropCellX + (2 * U01(seed, i, j, SaltCliffX) - 1) * CliffSpreadX;

            // The same placement down the cell as a drop's
            double zMin = j * DropCellZ + 8 + d.RunUp + d.Table + 16;
            double zMax = (j + 1) * DropCellZ - 8 - d.Landing - 16;
            d.LipZ = OnGrid(zMin + U01(seed, i, j, SaltCliffZ) * (zMax - zMin), zMin, zMax);

            if (d.LipZ - d.RunUp - d.Table < FullZ) return false;

            // Keep clear of the chutes in every lane the clearance reaches
            int laneMin = LaneOf(d.LipX - CliffChuteClearance);
            int laneMax = LaneOf(d.LipX + CliffChuteClearance);
            for (int lane = laneMin; lane <= laneMax; lane++)
            {
                if (TryGetChute(seed, s, lane, out double jitter, out _)
                    && Math.Abs(d.LipX - (lane * LanePitch + jitter)) < CliffChuteClearance)
                {
                    return false;
                }
            }

            return !BigRideLayout.MeetsDrop(seed, s, in d);
        }
    }
}
