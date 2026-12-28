namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The dice the sky's fixed shapes are thrown with: a number from two whole numbers, the same in every run on every
    /// machine. Nothing in the sky depends on a run's seed, so none of this is a placement salt.
    /// </summary>
    internal static class SkyHash
    {
        /// <summary>0 (inclusive) to 1 (exclusive).</summary>
        public static float Unit(int index, uint stream)
        {
            unchecked
            {
                uint h = (uint)index * 0x9E3779B1u ^ stream * 0x85EBCA77u;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return (h >> 8) * (1f / 16777216f);
            }
        }

        /// <summary>-1 (inclusive) to 1 (exclusive).</summary>
        public static float Signed(int index, uint stream) => 2f * Unit(index, stream) - 1f;

        /// <summary>Soft noise over a plane, 0-1: the dice at the whole numbers, blended between them.</summary>
        public static float Noise(float x, float y, uint stream)
        {
            int ix = (int)System.MathF.Floor(x), iy = (int)System.MathF.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Unit(ix + iy * 7919, stream), b = Unit(ix + 1 + iy * 7919, stream);
            float c = Unit(ix + (iy + 1) * 7919, stream), d = Unit(ix + 1 + (iy + 1) * 7919, stream);
            return a + (b - a) * fx + (c - a + (a - b - c + d) * fx) * fy;
        }

        /// <summary>Noise in a few sizes at once, 0-1, half as strong each time it gets finer.</summary>
        public static float Cloudy(float x, float y, int octaves, uint stream)
        {
            float sum = 0f, weight = 0f, w = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += w * Noise(x, y, stream + (uint)i);
                weight += w;
                w *= 0.55f;
                x = x * 2.03f + 13.7f;
                y = y * 2.03f - 7.1f;
            }
            return sum / weight;
        }
    }
}
