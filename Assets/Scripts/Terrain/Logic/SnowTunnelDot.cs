using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A secret, after the oldest one there is a name to: one small grey dot on the wall of every tunnel through the glacier's
    /// snow, under one of its lanterns, just over the edge of the bank. Whoever rides up and touches it lights a name further
    /// on. Nothing a player reads tells of it (SecretsSecrecyTests). Where it is follows from the tunnel. No engine.
    /// </summary>
    public readonly struct SnowTunnelDot
    {
        /// <summary>The name it lights, the upper line first.</summary>
        public const string First = "WARREN", Last = "ROBINETT";

        /// <summary>The dot's size, and how near the middle of a rider has to come (m).</summary>
        public const float Radius = 0.14f, Reach = 1.75f;

        /// <summary>Up the hollow's line, in its points: a hand's breadth over the last of the bank.</summary>
        public const double Along = SnowTunnelShape.BankTop + 0.35;

        /// <summary>The name hangs this far on from the dot at least (m), and no nearer to the way out than the last.</summary>
        public const double Ahead = 30, FromEnd = 26;

        public readonly double Z, NameZ;

        /// <summary>The side it is on: 0 left, 1 right, as SnowTunnelArt counts them.</summary>
        public readonly int Side;

        private SnowTunnelDot(double z, int side, double nameZ)
        {
            Z = z;
            Side = side;
            NameZ = nameZ;
        }

        /// <summary>The dot of a tunnel; false in one that has none.</summary>
        public static bool TryGet(in SnowTunnel tunnel, double lampFirst, double lampEvery, out SnowTunnelDot dot)
        {
            dot = default;
            if (tunnel.Place != SnowTunnelPlace.Glacier || tunnel.Holes < 4) return false;

            // Under a lantern somewhere in the middle of the way
            int lamps = (int)((tunnel.EndZ - tunnel.StartZ - lampFirst - 120) / lampEvery);
            if (lamps < 3) return false;
            int n = 2 + (int)(TerrainFeatures.U01(tunnel.Seed, tunnel.Key, 1, SnowTunnelLayout.SaltSnowTunnelDot) * (lamps - 2));
            double z = tunnel.StartZ + lampFirst + n * lampEvery;

            // The name between two holes, where it is darkest
            for (int k = 0; k + 1 < tunnel.Holes; k++)
            {
                double middle = 0.5 * (tunnel.HoleAt(k).Z + tunnel.HoleAt(k + 1).Z);
                if (middle < z + Ahead) continue;
                if (middle > tunnel.EndZ - FromEnd) return false;
                dot = new SnowTunnelDot(z, n & 1, middle);
                return true;
            }
            return false;
        }

        /// <summary>True when somebody who went from a to b since the last frame passed the dot at o within reach.</summary>
        public static bool Touches(float ax, float ay, float az, float bx, float by, float bz, float ox, float oy, float oz)
        {
            float dx = bx - ax, dy = by - ay, dz = bz - az, length = dx * dx + dy * dy + dz * dz;
            float t = length > 1e-9f ? Math.Clamp(((ox - ax) * dx + (oy - ay) * dy + (oz - az) * dz) / length, 0f, 1f) : 0f;
            float x = ax + dx * t - ox, y = ay + dy * t - oy, z = az + dz * t - oz;
            return x * x + y * y + z * z <= Reach * Reach;
        }
    }
}
