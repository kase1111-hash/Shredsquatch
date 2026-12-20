using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What a structure is. Saved nowhere, but keep it append-only like the other kinds.</summary>
    public enum StructureKind
    {
        Cabin = 0,  // a snowed-in A-frame whose uphill roof is a wind-packed drift: ridden as a ramp
        Lodge = 1   // a log ski lodge beside a groomed run: a landmark and a solid
    }

    /// <summary>
    /// One cabin or lodge. Like everything in TerrainFeatures it is a pure function of the seed,
    /// the settings and its cell, so every chunk agrees on it.
    /// Cabin: (X, Z) is the lip (the roof ridge) and Yaw the launch heading in degrees, turned
    /// from +Z (downhill) toward +X as Unity's Euler(0, Yaw, 0) turns +Z. The drift's entry is
    /// the lip minus CabinZLip along that heading (CabinEntry). A cabin belongs to the chunk that
    /// holds its entry, so the samples that seat the drift's entry are always in that chunk.
    /// Lodge: (X, Z) is the centre of its footprint (deck edge to far eave, LodgeHalfAcross each
    /// way, by LodgeHalfAlong up and down the slope). Yaw turns the model's +Z, the side with the
    /// deck and the big gable, to face the run: -90 when Side is +1 (the lodge stands on the
    /// run's +X side), +90 when Side is -1.
    /// </summary>
    public struct Structure
    {
        public StructureKind Kind;
        public double X;
        public double Z;
        public float Yaw;
        public int CellA;      // cabin: lane column i; lodge: run track
        public int CellB;      // cabin: cell row j; lodge: lodge cell along the track
        public int Side;       // lodge: +1 or -1, the side of the run it stands on; cabin: 0
        public int Variant;    // model variant, 0 to Variants - 1 (the art may use fewer)
    }

    /// <summary>
    /// Where the cabins and the ski lodges stand. Cabins sit in cells of their own on the chute
    /// lanes from CabinStartZ; lodges stand beside groomed runs. Both keep off the terrain's own
    /// features through TerrainFeatures.IsReservedByTerrain and BlocksParkByTerrain (never the
    /// public IsReserved and BlocksPark, which fold the structures in and would recurse).
    /// SCAFFOLD: the bodies below are stubs until the structures workstream fills them in; the
    /// constants and signatures are the contract the builder, the art and the relief rely on.
    /// </summary>
    public static class StructureLayout
    {
        // Cabin drift, by the kicker formulas (ParkFeatureBuilder.GetKickerDims) with a deeper
        // bottom so the drift never floats over a dip: zLip = L cos a, yLip = -0.1 + L sin a,
        // yBottom = -(0.45 zLip + 0.5), flare = (yLip - yBottom) / tan 30
        public const double CabinWidth = 8.0;           // deck width, the length of the ridge
        public const double CabinAngle = 22.0;          // deck angle in degrees
        public const double CabinSlopeLength = 10.0;
        public const double CabinEntryY = -0.10;        // the entry edge is buried this far
        public const double CabinZLip = 9.272;          // entry to lip along the heading
        public const double CabinYLip = 3.646;          // lip above the entry
        public const double CabinYBottom = -4.672;      // drift bottom below the entry
        public const double CabinSideSlope = 30.0;      // flare angle in degrees
        public const double CabinBodyHalfWidth = 18.4;  // to the buried flare corners
        public const double CabinAfter = 102;           // landing room past the lip
        public const double CabinStartZ = 3000;         // no cabin row starts above this
        public const double CabinEndZ = 8800;           // every cabin's landing ends by here

        // The cabin's solids (walls, plinth) stand under its downhill roof: from the lip to the
        // downhill eave along the heading, within the roof's half width, below the roof plane.
        // Nothing solid stands past the eave, above the drift or above the roof inside this width.
        public const double CabinEave = 3.0;            // downhill eave past the lip
        public const double CabinRoofHalfWidth = 4.4;   // the roof's half width (the deck's is 4.0)

        // Lodge footprint: LodgeNear to LodgeFar from the run centre, 2 LodgeHalfAlong down the slope
        public const double LodgeNear = 22.0;           // deck edge
        public const double LodgeFar = 44.8;            // far eave
        public const double LodgeHalfAcross = 11.4;     // (LodgeFar - LodgeNear) / 2
        public const double LodgeHalfAlong = 6.8;
        public const double LodgeCentreOffset = 33.4;   // footprint centre from the run centre

        public const int Variants = 3;

        // ReliefKeep rises from 0 at a structure's reserved ground to 1 over these distances,
        // measured in world axes whatever the structure's yaw: KeepAcross in x, KeepAlong in z
        // (down the fall line, where a steeper ramp would push the slope's climb too far)
        public const double KeepAcross = 48;
        public const double KeepAlong = 96;

        // Salts 91-99 (claude.md, Deterministic Placement)
        public const int SaltCabinOn = 91, SaltCabinX = 92, SaltCabinZ = 93, SaltCabinYaw = 94,
                         SaltLodgeOn = 95, SaltLodgePick = 96, SaltLodgeZ = 97, SaltLodgeSide = 98,
                         SaltVariant = 99;

        /// <summary>True when the settings place structures at all.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Structures;

        /// <summary>The cabin of cabin cell (i, j), if it has one.</summary>
        public static bool TryGetCabin(int seed, TerrainFeatureSettings s, int i, int j, out Structure cabin)
        {
            cabin = default;
            return false;
        }

        /// <summary>The lodge of lodge cell (track, cell), if it has one.</summary>
        public static bool TryGetLodge(int seed, TerrainFeatureSettings s, int track, int cell, out Structure lodge)
        {
            lodge = default;
            return false;
        }

        /// <summary>
        /// Every structure owned by [minX, maxX) x [minZ, maxZ), added to output: a lodge whose
        /// (X, Z) lies in it, a cabin whose entry (CabinEntry) lies in it. Half-open, so each
        /// structure belongs to exactly one chunk. Returns how many were added.
        /// </summary>
        public static int StructuresInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<Structure> output)
        {
            return 0;
        }

        /// <summary>True on a structure's footprint, a cabin's run-up and its landing fan: nothing is scattered there.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => false;

        /// <summary>IsReserved with margins: park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z) => false;

        /// <summary>
        /// True inside the solid parts: a lodge's hall, deck and plinth; a cabin's walls and
        /// plinth, the box from the lip to CabinEave by CabinRoofHalfWidth each side. Coins and
        /// power-ups dodge them.
        /// </summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z) => false;

        /// <summary>
        /// How much terrain relief may stand at (x, z), 0 to 1: 0 on a structure's footprint and on
        /// a cabin's run-up and landing, rising smoothly to 1 over KeepAcross in x and KeepAlong in
        /// z outside them. Exactly 1 everywhere when !Enabled(s).
        /// </summary>
        public static double ReliefKeep(int seed, TerrainFeatureSettings s, double x, double z) => 1;

        /// <summary>The drift's entry of a cabin: the lip moved CabinZLip back along the heading.</summary>
        public static void CabinEntry(in Structure cabin, out double x, out double z)
        {
            double yaw = cabin.Yaw * System.Math.PI / 180.0;
            x = cabin.X - CabinZLip * System.Math.Sin(yaw);
            z = cabin.Z - CabinZLip * System.Math.Cos(yaw);
        }
    }
}
