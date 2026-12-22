namespace Shredsquatch.Core
{
    /// <summary>What the first bytes of a picture file say about it.</summary>
    public struct PictureInfo
    {
        public PictureKind Kind;
        public int Width, Height;       // as stored, before Orientation

        /// <summary>1 to 8, as a camera writes it: which way up the stored picture goes. 1 is as it is.</summary>
        public int Orientation;
    }
}
