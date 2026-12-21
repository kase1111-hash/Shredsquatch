using System;

namespace Shredsquatch.Terrain
{
    public static partial class CourseMap
    {
        // ---- Moguls -------------------------------------------------------------------

        /// <summary>Crests stand this far apart along a row, across the slope (m).</summary>
        public const double MogulSpacing = 16;

        /// <summary>Rows are this far apart down the slope (m); every other row is shifted by half a spacing.</summary>
        public const double MogulRowPitch = 12;

        /// <summary>Trough to crest (m); each mogul's height wanders between the two over MogulSizeScale metres.</summary>
        public const double MogulHeightMin = 1.2;
        public const double MogulHeightMax = 1.6;
        public const double MogulSizeScale = 96;

        /// <summary>
        /// How peaked the moguls are: the lattice's bump (0 trough to 1 crest) is raised to this power,
        /// so crests are sharper and troughs broader, and the face just before a crest is steep enough
        /// to climb at the field's grade.
        /// </summary>
        public const double MogulSharpness = 2;

        /// <summary>The mean of the shaped bump over the lattice (so the field neither lifts nor sinks the slope).</summary>
        public const double MogulMean = 5.0 / 27.0;

        public const int SaltMogulX = 155;
        public const int SaltMogulZ = 156;
        public const int SaltMogulSize = 157;

        /// <summary>
        /// The mogul field's height at (x, z) in metres (zero mean: troughs below the plain slope, crests
        /// above it), faded in and out over the section's ramps. 0 outside the mogul sections. Crests and
        /// troughs fall on the world's 4 m vertex grid, so the terrain mesh draws their full height.
        /// </summary>
        public static double MogulHeight(int seed, double x, double z)
        {
            if (z < HighCountryZ) return 0;
            int cycle = CycleOf(z);
            double v = z - CycleStart(cycle) - MogulsOffset;
            if (v < 0 || v >= MogulsLength) return 0;
            return MogulAt(seed, cycle, x, z, v);
        }

        /// <summary>0 in a trough to 1 on a crest (times the field's presence), for tinting the snow. 0 outside the moguls.</summary>
        public static double MogulShade(int seed, double x, double z)
        {
            if (z < HighCountryZ) return 0;
            int cycle = CycleOf(z);
            double v = z - CycleStart(cycle) - MogulsOffset;
            if (v < 0 || v >= MogulsLength) return 0;
            double presence = PresenceOf(v, MogulsLength, MogulsEntry, MogulsExit);
            return presence * Bump(seed, cycle, x, z);
        }

        private static double MogulAt(int seed, int cycle, double x, double z, double v)
        {
            double presence = PresenceOf(v, MogulsLength, MogulsEntry, MogulsExit);
            if (presence <= 0) return 0;
            double size = MogulHeightMin + (MogulHeightMax - MogulHeightMin)
                * TerrainFeatures.ValueNoise(seed, x / MogulSizeScale, z / MogulSizeScale, SaltMogulSize);
            return presence * size * (Bump(seed, cycle, x, z) - MogulMean);
        }

        // The lattice's shaped bump, 0 in a trough to 1 on a crest
        private static double Bump(int seed, int cycle, double x, double z)
        {
            // Each cycle shifts the lattice by whole 4 m steps, so its crests stay on vertices
            double ox = 4 * Math.Floor(4 * TerrainFeatures.U01(seed, cycle, 0, SaltMogulX));
            double oz = 4 * Math.Floor(3 * TerrainFeatures.U01(seed, cycle, 0, SaltMogulZ));
            double lx = x - ox;
            double lz = z - oz;

            // Three waves along the lattice's reciprocal vectors: 3 on a crest, -1.5 in a trough
            double a = 2 * Math.PI * (lx / MogulSpacing - lz / (2 * MogulRowPitch));
            double b = 2 * Math.PI * lz / MogulRowPitch;
            double waves = Math.Cos(a) + Math.Cos(b) + Math.Cos(a + b);
            double bump = (waves + 1.5) / 4.5;
            bump = bump < 0 ? 0 : (bump > 1 ? 1 : bump);
            return bump * bump;
        }
    }
}
