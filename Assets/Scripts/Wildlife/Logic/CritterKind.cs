namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The four-legged animals on the mountain, each a body on the shared quadruped rig. Not
    /// saved anywhere, but tables are indexed by it: add new kinds at the end.
    /// </summary>
    public enum CritterKind
    {
        ElkBull,    // antlers and a dark shaggy mane; leads the herd
        ElkCow,     // no antlers, a little smaller
        Bear,       // the brown bear the rider chases
        Fox,        // the white snow fox that lies down and hides
        Reindeer,   // a smaller, stockier elk with a pale ruff: only ever before a sleigh
        Moose,      // the biggest of them, dark and humped: a bull with palmate antlers or a cow without
        Dog         // somebody's, sandy and white, floppy ears: only ever beside the writing in the snow (SnowWriting), a secret
    }
}
