using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Where a chunk's drawn plants stand, sorted by PlantLayout's cells, for the one question a board asks as it
    /// goes: which plant did it just run through. A patch never leaves its cell, so only one cell's few plants are
    /// looked at. Chunk-local metres throughout. No colliders are asked and nobody is slowed.
    /// </summary>
    public sealed class PlantSpots
    {
        /// <summary>Half the width of a board and the boots on it (m): what brushes a plant.</summary>
        public const float BoardHalf = 0.35f;

        /// <summary>A board this share of a plant's height above its foot, or higher, flies over it.</summary>
        public const float Over = 0.8f;

        /// <summary>Slower than this nothing rustles (m/s): a rider standing in a bush is just standing there.</summary>
        public const float SlowestRustle = 2.5f;

        /// <summary>Further than this in one frame is no riding but a rider put down somewhere else (m).</summary>
        public const float LongestStep = 5f;

        /// <summary>At least this long between two rustles (s), so a heather bed is a flurry and not a buzz.</summary>
        public const float Gap = 0.12f;

        /// <summary>A plant that was run through is quiet this long (s), however long the board stays in it.</summary>
        public const float Quiet = 1.5f;

        private struct Spot
        {
            public float X, Y, Z, Reach, Top, QuietUntil;
        }

        private readonly Spot[] _spots;
        private readonly int[] _first;      // cell by cell, where its plants begin; one more at the end
        private readonly int _columns;
        private readonly float _half;

        /// <summary>
        /// plants: a chunk's, in world metres (PlantArt's Drawn). The chunk is size metres square, centred on
        /// (originX, originZ); groundHeight gives its snow's height at a chunk-local point.
        /// </summary>
        public PlantSpots(List<PlantLayout.Plant> plants, double originX, double originZ, float size, Func<float, float, float> groundHeight)
        {
            _half = size * 0.5f;
            _columns = Math.Max(1, (int)Math.Ceiling(size / PlantLayout.Cell));
            _first = new int[_columns * _columns + 1];
            _spots = new Spot[plants.Count];

            foreach (PlantLayout.Plant p in plants) _first[CellOf((float)(p.X - originX), (float)(p.Z - originZ)) + 1]++;
            for (int c = 1; c < _first.Length; c++) _first[c] += _first[c - 1];

            var next = new int[_columns * _columns];
            foreach (PlantLayout.Plant p in plants)
            {
                float x = (float)(p.X - originX), z = (float)(p.Z - originZ);
                int cell = CellOf(x, z);
                _spots[_first[cell] + next[cell]++] = new Spot
                {
                    X = x,
                    Y = groundHeight(x, z),
                    Z = z,
                    // The tips of the outermost twigs brush nothing
                    Reach = (float)PlantLayout.Reach(p.Kind) * p.Scale * 0.75f + BoardHalf,
                    Top = p.Height * Over
                };
            }
        }

        public int Count => _spots.Length;

        /// <summary>
        /// The plant a board ran through on its way from one place to the next (chunk-local, height its own), or -1.
        /// It is then quiet for a while. at: its foot, where the snow comes off it. now: any clock, in seconds.
        /// </summary>
        public int Through(float fromX, float fromZ, float toX, float toY, float toZ, float now, out float atX, out float atY, out float atZ)
        {
            atX = atY = atZ = 0f;
            if (!(Math.Abs(toX) <= _half) || !(Math.Abs(toZ) <= _half)) return -1;

            int cell = CellOf(toX, toZ);
            float dx = toX - fromX, dz = toZ - fromZ, length = dx * dx + dz * dz;
            for (int i = _first[cell]; i < _first[cell + 1]; i++)
            {
                Spot s = _spots[i];
                if (s.QuietUntil > now) continue;
                float t = length > 1e-6f ? Math.Clamp(((s.X - fromX) * dx + (s.Z - fromZ) * dz) / length, 0f, 1f) : 1f;
                float ox = fromX + dx * t - s.X, oz = fromZ + dz * t - s.Z;
                if (ox * ox + oz * oz > s.Reach * s.Reach || toY - s.Y > s.Top || toY - s.Y < -1.5f) continue;

                _spots[i].QuietUntil = now + Quiet;
                atX = s.X;
                atY = s.Y;
                atZ = s.Z;
                return i;
            }
            return -1;
        }

        private int CellOf(float x, float z)
        {
            int i = Math.Clamp((int)((x + _half) / PlantLayout.Cell), 0, _columns - 1);
            int j = Math.Clamp((int)((z + _half) / PlantLayout.Cell), 0, _columns - 1);
            return j * _columns + i;
        }
    }
}
