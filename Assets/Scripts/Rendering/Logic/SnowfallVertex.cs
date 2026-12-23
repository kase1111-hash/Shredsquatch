using System.Runtime.InteropServices;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// One corner of one flake as the snowfall's mesh keeps it, 20 bytes: where in its box the flake
    /// belongs (0-1 along each side), and two sets of four bytes the shader reads as 0-1. Nothing in
    /// it ever changes: all the movement is the shader's.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SnowfallVertex
    {
        public float X, Y, Z;

        /// <summary>Which corner (0 or 255 each way), the picture in FlakeAtlas, and the SnowKind.</summary>
        public byte CornerX, CornerY, Cell, Kind;

        /// <summary>The flake's own dice: how big, where in its sway, how it turns, and how soon it is left out.</summary>
        public byte Size, Phase, Turn, Rank;

        public const int Stride = 20;
    }
}
