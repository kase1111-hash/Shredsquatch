namespace Shredsquatch.Terrain
{
    /// <summary>The parts of the course that have crags (CragLayout). Append only.</summary>
    public enum CragPlace
    {
        Mountain = 0,
        Glacier = 1,
        Boulders = 2,
        Moguls = 3,
        TrickPark = 4,
        Lodge = 5,
        /// <summary>Between two of its tunnels, where nobody rides (CragLayout).</summary>
        TreeLine = 6,
        /// <summary>On the frozen lake's banks and points (LakeAreaKind.Rocks), never on the ice.</summary>
        Lake = 7
    }
}
