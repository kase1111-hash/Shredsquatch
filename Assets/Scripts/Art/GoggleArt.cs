using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>The goggles the player can pick, on the Head socket, over a face with eyes in it (RiderGearArt).</summary>
    public static partial class GoggleArt
    {
        /// <summary>The parts by name: the frame with the strap, and the glass.</summary>
        public const string FramePart = "GoggleFrame", LensPart = "GoggleLens";

        /// <summary>Most triangles a pair may have.</summary>
        public const int TriangleBudget = 320;

        /// <summary>The pair. OutfitsOwn and None are none of them: an empty model.</summary>
        public static ArtModel Build(GoggleStyle style)
        {
            return new ModelBuilder("Goggles" + style).Build();
        }
    }
}
