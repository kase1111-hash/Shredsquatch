namespace Shredsquatch.Art
{
    /// <summary>A lump of snow that an avalanche throws: one metre in radius, a little out of round. One part. Engine-free.</summary>
    public static class SnowballArt
    {
        public const string Part = "TumblingSnow";

        /// <summary>Snow, and what it gives of its own so that it shows in fog and at night.</summary>
        public static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        public const float Glow = 0.10f;

        public static ArtModel Build()
        {
            var b = new ModelBuilder("Snowball");
            b.Paint(Part, Snow, Snow.Scaled(Glow), 0.1f).Soft(50f).Ball(1f, 1, 0.13f, 3);
            return b.Build();
        }
    }
}
