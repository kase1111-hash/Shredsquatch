using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The moraine: the long bank of stones across the slope below the end of each glacier's ice. A low bump, gentler above than below, all the way
    /// across: its crest wanders up and down the slope and rises and sinks, and at speed it pops a board off its back. The rollers stop for it, or
    /// some of it would climb. Course metres, pure in the seed.
    /// Nothing here may ask TerrainFeatures.IsReserved or BlocksPark, which ask it.
    /// </summary>
    public static class MoraineLayout
    {
        public const int SaltMoraine = 305;

        /// <summary>Metres below the ice's end: its middle line and how far that wanders; its foot above and below; how high it is.</summary>
        public const double Middle = 46, Sway = 6, Above = 18, Below = 12, Least = 1.0, Most = 2.6;
        public const double From = Middle - Sway - Above, To = Middle + Sway + Below;

        /// <summary>There are no rollers this far either side of the middle of the band, and all of them again another so many metres on (m).</summary>
        public const double RollersOff = 30, RollersEase = 40;

        // Its crest wanders over the first of these distances across the slope and rises and sinks over the second; the stones lie in patches of the third (m)
        private const double SwayAcross = 110, HeightAcross = 62, Patch = 7;

        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections && s.Glacier && s.Moraine;

        /// <summary>The course z of its highest line at x.</summary>
        public static double Crest(int seed, int band, double x)
        {
            return GlacierLayout.FieldEnd(seed, band) + Middle + Sway * (2 * TerrainFeatures.ValueNoise(seed, x / SwayAcross, band, SaltMoraine) - 1);
        }

        /// <summary>How high it stands at x (m).</summary>
        public static double Height(int seed, int band, double x)
        {
            return Least + (Most - Least) * TerrainFeatures.Smooth(0.25, 0.7, TerrainFeatures.ValueNoise(seed, x / HeightAcross, band * 4 + 1, SaltMoraine));
        }

        // The band of the course z is in, where z is on the moraine at all
        private static bool TryBand(int seed, TerrainFeatureSettings s, double z, out int band)
        {
            band = -1;
            if (!Enabled(s) || z < GlacierLayout.StartZ) return false;
            band = GlacierLayout.BandOf(z);
            if (band < 0) return false;
            double v = z - GlacierLayout.FieldEnd(seed, band);
            return v > From && v < To;
        }

        /// <summary>How much it lifts the snow at (x, z) (m).</summary>
        public static double RiseAt(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return TryBand(seed, s, z, out int band) ? Height(seed, band, x) * Share(z - Crest(seed, band, x)) : 0;
        }

        // How much of its height is there u metres below its crest
        private static double Share(double u) => u <= 0 ? TerrainFeatures.Smooth(-Above, 0, u) : 1 - TerrainFeatures.Smooth(0, Below, u);

        /// <summary>How much of the rollers is left at z: 1 away from the moraine.</summary>
        public static double RollerRoom(int seed, TerrainFeatureSettings s, double z)
        {
            if (!Enabled(s) || z < GlacierLayout.StartZ) return 1;
            int band = GlacierLayout.BandOf(z);
            if (band < 0) return 1;
            double off = Math.Abs(z - GlacierLayout.FieldEnd(seed, band) - 0.5 * (From + To));
            return off >= RollersOff + RollersEase ? 1 : TerrainFeatures.Smooth(RollersOff, RollersOff + RollersEase, off);
        }

        /// <summary>How much earth and stone shows through the snow, 0 to 1: most along the crest, in patches.</summary>
        public static double Stoniness(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!TryBand(seed, s, z, out int band)) return 0;
            double patch = TerrainFeatures.Smooth(0.15, 0.6, TerrainFeatures.ValueNoise(seed, x / Patch, z / Patch + 0.5, SaltMoraine));
            return Share(z - Crest(seed, band, x)) * (0.45 + 0.55 * patch);
        }

        /// <summary>The band it can lie in, all the way across: nothing else is built there.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z) => TryBand(seed, s, z, out _);
    }
}
