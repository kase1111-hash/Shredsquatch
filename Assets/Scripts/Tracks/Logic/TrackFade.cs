namespace Shredsquatch.Tracks
{
    /// <summary>
    /// How marks fade without touching their vertices. Each vertex stores when it is gone in its
    /// U (seconds after the epoch, the last time everything was cleared). Once a frame the
    /// material's texture transform (_BaseMap_ST) is set so that the U the shader samples is the
    /// seconds left over FadeSeconds: 1 or more is full strength (the palette's last column),
    /// 0 or less is gone (its first column, alpha 0). The game clock stops while paused, and so
    /// does the fade.
    /// </summary>
    public static class TrackFade
    {
        /// <summary>A mark fades out over its last this many seconds.</summary>
        public const float FadeSeconds = 6f;

        /// <summary>Columns of the palette, from gone (0) to full strength (Columns - 1).</summary>
        public const int Columns = 32;

        /// <summary>A vertex's U: the moment it is gone, counted from the epoch.</summary>
        public static float Encode(float expiry, float epoch)
        {
            return expiry - epoch;
        }

        /// <summary>The texture scale and offset (U only) that turn a vertex's U into its share of the fade left at now.</summary>
        public static void Transform(float now, float epoch, out float scale, out float offset)
        {
            scale = 1f / FadeSeconds;
            offset = -(now - epoch) / FadeSeconds;
        }

        /// <summary>The U the shader samples for an encoded vertex at now: seconds left over FadeSeconds.</summary>
        public static float Left(float encoded, float now, float epoch)
        {
            Transform(now, epoch, out float scale, out float offset);
            return encoded * scale + offset;
        }

        /// <summary>The opacity a palette column holds: 0 in the first, 1 in the last, smooth between.</summary>
        public static float ColumnAlpha(int column)
        {
            if (column <= 0) return 0f;
            if (column >= Columns - 1) return 1f;
            float t = column / (float)(Columns - 1);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The opacity the sampler returns at U (bilinear between column centres, clamped at the
        /// ends as the palette's wrap mode is): 0 at and past the moment a mark is gone.
        /// </summary>
        public static float Alpha(float u)
        {
            float texel = u * Columns - 0.5f;
            if (texel <= 0f) return 0f;
            if (texel >= Columns - 1) return 1f;

            int column = (int)texel;
            float t = texel - column;
            float a = ColumnAlpha(column);
            return a + (ColumnAlpha(column + 1) - a) * t;
        }
    }
}
