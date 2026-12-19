namespace Shredsquatch.Terrain
{
    public static partial class TerrainFeatures
    {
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
        /// </summary>
        private static bool TryGetCliff(int seed, TerrainFeatureSettings s, int i, int j, out DropFeature d)
        {
            d = default;
            return false;
        }
    }
}
