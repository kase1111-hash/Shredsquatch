using System;

namespace Shredsquatch.Art
{
    /// <summary>What a snow tunnel is made of, apart from the wall itself.</summary>
    public enum SnowTunnelPaint { Ice, Rim, Iron, Lamp }

    /// <summary>
    /// The colours of a snow tunnel's inside as one small picture and one of the light they give, so that wall, ribs, lanterns
    /// and icicles are one mesh in one draw. The lower half is the wall: across it from deep blue shade to daylight, and up it
    /// more and more of the lanterns' amber, all of it blended, so that a corner of the mesh can be any shade between. The upper
    /// half is the other things, a band each, across it from dark to light. No engine.
    /// </summary>
    public static class SnowTunnelPalette
    {
        public const int Size = 32, Cells = Size * Size;
        private const int WallRows = 16, Band = 4;

        /// <summary>One finish for all of it: packed snow, polished a little.</summary>
        public const float Smoothness = 0.32f;

        /// <summary>The wall: tone 0 (the deepest shade) to 1 (daylight), and how much of a lantern's light falls on it, 0-1.</summary>
        public static Vec2 Wall(float tone, float lamp) => new Vec2((0.5f + Clamp(tone) * (Size - 1)) / Size, (0.5f + Clamp(lamp) * (WallRows - 1)) / Size);

        /// <summary>One of the other things, tone 0 (dark) to 1 (light).</summary>
        public static Vec2 Of(SnowTunnelPaint paint, float tone) => new Vec2((0.5f + Clamp(tone) * (Size - 1)) / Size, (WallRows + ((int)paint + 0.5f) * Band) / Size);

        private static readonly ArtColor Deep = new ArtColor(0.20f, 0.45f, 0.74f), Shade = new ArtColor(0.48f, 0.72f, 0.94f), Day = new ArtColor(0.93f, 0.97f, 1.00f);
        private static readonly ArtColor Amber = new ArtColor(1.00f, 0.80f, 0.52f);

        /// <summary>A square's colour.</summary>
        public static ArtColor Color(int cell)
        {
            float tone = cell % Size / (Size - 1f);
            int row = cell / Size;
            if (row < WallRows)
            {
                ArtColor wall = tone < 0.5f ? ArtColor.Lerp(Deep, Shade, tone * 2f) : ArtColor.Lerp(Shade, Day, tone * 2f - 1f);
                return ArtColor.Lerp(wall, Amber, 0.6f * row / (WallRows - 1f));
            }
            switch ((SnowTunnelPaint)((row - WallRows) / Band))
            {
                case SnowTunnelPaint.Ice: return ArtColor.Lerp(new ArtColor(0.14f, 0.48f, 0.74f), new ArtColor(0.66f, 0.93f, 1.00f), tone);
                case SnowTunnelPaint.Rim: return ArtColor.Lerp(new ArtColor(0.36f, 0.70f, 0.92f), new ArtColor(0.88f, 0.98f, 1.00f), tone);
                case SnowTunnelPaint.Iron: return ArtColor.Lerp(new ArtColor(0.10f, 0.10f, 0.12f), new ArtColor(0.34f, 0.30f, 0.27f), tone);
                default: return new ArtColor(1.00f, 0.84f, 0.50f);
            }
        }

        /// <summary>The light it gives, as it is written into the picture of the lights (linear, day and night alike: it is always dusk in there).</summary>
        public static ArtColor Light(int cell)
        {
            float tone = cell % Size / (Size - 1f);
            int row = cell / Size;
            if (row < WallRows)
            {
                // Light seeps through the snow, most where it is thin; and round a lantern
                float lamp = row / (WallRows - 1f), seep = 0.35f + 0.65f * tone;
                lamp *= MathF.Sqrt(lamp);
                return new ArtColor(0.012f * seep + 0.46f * lamp, 0.050f * seep + 0.21f * lamp, 0.105f * seep + 0.045f * lamp);
            }
            switch ((SnowTunnelPaint)((row - WallRows) / Band))
            {
                case SnowTunnelPaint.Ice: return new ArtColor(0.02f + 0.05f * tone, 0.13f + 0.20f * tone, 0.26f + 0.26f * tone);
                case SnowTunnelPaint.Rim: return new ArtColor(0.02f + 0.03f * tone, 0.08f + 0.09f * tone, 0.15f + 0.10f * tone);
                case SnowTunnelPaint.Iron: return ArtColor.Black;
                default: return new ArtColor(1.00f, 0.56f, 0.17f);
            }
        }

        private static float Clamp(float v) => MathF.Max(0f, MathF.Min(1f, v));
    }
}
