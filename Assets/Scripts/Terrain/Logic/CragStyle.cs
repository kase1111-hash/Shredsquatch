namespace Shredsquatch.Terrain
{
    /// <summary>What a crag looks like (CragArt), and how many bodies it stands on (Crag.Legs). Append only.</summary>
    public enum CragStyle
    {
        /// <summary>A broken ridge of layered rock, tipped up on edge.</summary>
        Ridge = 0,
        /// <summary>A row of thin upright slabs that all lean the same way, like the plates on a dinosaur's back.</summary>
        Fins = 1,
        /// <summary>Banded columns with a flat cap stone on each, or one huge boulder balanced on a stem.</summary>
        Hoodoos = 2,
        /// <summary>A stone doorway to ride through.</summary>
        Arch = 3,
        /// <summary>A huge round boulder cracked down the middle, to ride through.</summary>
        Split = 4,
        /// <summary>Three slim spires, one much taller than the others.</summary>
        Needles = 5,
        /// <summary>A long flat rock to ride onto at its upper end and off at the lower, with lichen along its edges.</summary>
        Ledge = 6,
        /// <summary>A tilted plate that curves up to a lip: the mountain's own kicker.</summary>
        Slab = 7,
        /// <summary>A keyhole: a long hole right through a hump of rock, to ride through.</summary>
        Tunnel = 8,
        /// <summary>A bank of six-sided basalt columns, stepped like the pipes of an organ.</summary>
        Pipes = 9,
        /// <summary>Round boulders piled up in stacks, the top ones only just balanced.</summary>
        Tors = 10,
        /// <summary>Leaning blocks of blue ice with snow on them, on the glacier only.</summary>
        Serac = 11
    }
}
