using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The gloves the player can pick: a whole hand each, on the HandLeft and HandRight sockets, in place of the
    /// body's own mittens. What shows of the skin is in it too.
    /// </summary>
    public static partial class GloveArt
    {
        /// <summary>The parts by name: the glove, its cuff or strap, and bare fingertips.</summary>
        public const string GlovePart = "Glove", CuffPart = "GloveCuff", SkinPart = "HandSkin";

        /// <summary>Most triangles one hand may have.</summary>
        public const int TriangleBudget = 420;

        /// <summary>One hand. OutfitsOwn is none of them: an empty model.</summary>
        public static ArtModel Build(GloveStyle style, bool left)
        {
            return new ModelBuilder("Glove" + style + (left ? "L" : "R")).Build();
        }
    }
}
