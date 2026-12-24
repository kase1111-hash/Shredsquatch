using System.Collections.Generic;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// One piece of hair that swings. Its model hangs from its own origin down -Y at rest; Anchor is where that
    /// origin is, from the head's middle for a piece with no Parent, from its parent's origin otherwise.
    /// </summary>
    public sealed class HairStrand
    {
        public readonly string Name;            // of the transform; the ghost's bones are named after it
        public readonly ArtModel Model;
        public readonly Vec3 Anchor;
        public readonly int Parent;             // index in the list, always an earlier one; -1 for the head
        public readonly float Length;           // to where the next piece hangs, or its tip

        public HairStrand(string name, ArtModel model, Vec3 anchor, int parent, float length)
        {
            Name = name;
            Model = model;
            Anchor = anchor;
            Parent = parent;
            Length = length;
        }
    }

    /// <summary>
    /// The hair the player can pick, on the Head socket under any hat: what lies on the head, and the strands
    /// that swing (Player/HairSwing).
    /// </summary>
    public static partial class HairArt
    {
        /// <summary>The parts by name: the hair, and the band that ties it (in the hat trim's colour).</summary>
        public const string HairPart = "Hair", TiePart = "HairTie";

        /// <summary>Most triangles a head of hair may have, its strands included.</summary>
        public const int TriangleBudget = 640;

        /// <summary>Most strands a style may have: the ghost keeps a bone for each.</summary>
        public const int MostStrands = 6;

        /// <summary>What does not swing. OutfitsOwn is none of them: an empty model.</summary>
        public static ArtModel Build(HairStyle style)
        {
            return new ModelBuilder("Hair" + style).Build();
        }

        /// <summary>What swings, parents first; empty for a style with nothing loose. The same list every time.</summary>
        public static IReadOnlyList<HairStrand> Strands(HairStyle style)
        {
            return System.Array.Empty<HairStrand>();
        }
    }
}
