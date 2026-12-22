namespace Shredsquatch.Art
{
    /// <summary>
    /// The snowboard boot every outfit wears but the toy soldier, in the Foot socket's space: the ankle,
    /// +Z from heel to toe, the sole 8 cm down. The parts wear GearLook's materials. Nothing is modelled
    /// yet.
    /// </summary>
    public static class BootArt
    {
        /// <summary>The parts by name.</summary>
        public const string BootPart = "Boot", TrimPart = "BootTrim";

        /// <summary>One boot; the right one is the left one's mirror image.</summary>
        public static ArtModel Build(bool left)
        {
            var b = new ModelBuilder(left ? "BootLeft" : "BootRight");
            b.Paint(BootPart, new ArtColor(0.2f, 0.16f, 0.12f), 0.3f);
            b.Paint(TrimPart, new ArtColor(0.45f, 0.42f, 0.38f), 0.25f);
            return b.Build();
        }
    }
}
