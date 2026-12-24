using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The resort's hot springs: warm pools in the courts between the apartment houses, steps of level water let into
    /// the slope inside a ring of stones. Each stands to one side of its court, so there is always open snow
    /// beside it. HotSpringRules is what the water does to a board. Pure in the seed; course metres.
    /// </summary>
    public static class HotSpringLayout
    {
        /// <summary>How far to its side of the court a spring stands, and how far up or down from its place.</summary>
        private const int SaltAside = 590, SaltAlong = 591;

        /// <summary>Springs by one block.</summary>
        public const int PerCourt = 3;

        /// <summary>The water (m): across and down the slope, and the steps it comes down in.</summary>
        public const double Width = 10, Length = 12;
        public const int Steps = 4;
        public const double StepLength = Length / Steps;

        /// <summary>The ring of stones round the water (m).</summary>
        public const double Rim = 0.9;

        // Their middles down a block (m): the second one lies where a rider off the changing rooms' roof comes down
        private static readonly double[] Down = { 18, 58, 100 };

        /// <summary>
        /// Spring i by one block: how far its middle stands off the court's (off) and below the block's top (v). False
        /// when the changing rooms stand there instead.
        /// </summary>
        public static bool TryPlace(int seed, int cycle, int street, int block, int i, bool bath, int side, out double off, out double v)
        {
            int at = (cycle * 16 + block) * 4 + i;
            // With changing rooms: two below them, on their side and then across. Without: left, right, left
            int s = bath ? (i == 2 ? -side : side) : (i == 1 ? -side : side);
            off = s * ((i == 1 && bath ? 6.2 : 8) + 0.8 * TerrainFeatures.U01(seed, street, at, SaltAside));
            v = Down[i] + (i == 1 && bath ? 0 : 6 * (TerrainFeatures.U01(seed, street, at, SaltAlong) - 0.5));
            return i != 0 || !bath;
        }

        /// <summary>Is (x, z) in the water? spring is which one.</summary>
        public static bool At(int seed, double x, double z, out ResortItem spring) => Find(seed, x, z, 0, out spring);

        /// <summary>Is there water within margin m of (x, z)?</summary>
        public static bool Near(int seed, double x, double z, double margin) => Find(seed, x, z, margin, out _);

        private static readonly List<ResortItem> _found = new List<ResortItem>();

        private static bool Find(int seed, double x, double z, double margin, out ResortItem spring)
        {
            spring = default;
            if (!ResortLayout.TryGetPlace(z, out _, out _)) return false;
            _found.Clear();
            ResortLayout.ItemsInRect(seed, x - Width * 0.5 - margin, z - Length * 0.5 - margin, x + Width * 0.5 + margin, z + Length * 0.5 + margin, _found);
            for (int i = 0; i < _found.Count; i++)
            {
                if (_found[i].Kind != ResortItemKind.Pool || !Inside(_found[i], x, z, margin)) continue;
                spring = _found[i];
                return true;
            }
            return false;
        }

        /// <summary>Is (x, z) within margin m of this spring's water? Its corners are cut.</summary>
        public static bool Inside(in ResortItem spring, double x, double z, double margin)
        {
            double dx = Math.Abs(x - spring.X) - Width * 0.5, dz = Math.Abs(z - spring.Z) - Length * 0.5;
            return dx < margin && dz < margin && dx + dz < margin * 1.41 - Corner;
        }

        /// <summary>How much is cut off each corner (m).</summary>
        public const double Corner = 2;

        /// <summary>Which step of a spring z is on, from the top.</summary>
        public static int StepAt(in ResortItem spring, double z)
        {
            return Math.Max(0, Math.Min(Steps - 1, (int)Math.Floor((z - spring.MinZ) / StepLength)));
        }

        /// <summary>The course z of the uphill edge of a step: the water of it stands WaterLift over the snow there.</summary>
        public static double StepTop(in ResortItem spring, int step) => spring.MinZ + step * StepLength;

        /// <summary>The water's level over the snow at the uphill edge of its step (m).</summary>
        public const double WaterLift = 0.16;
    }
}
