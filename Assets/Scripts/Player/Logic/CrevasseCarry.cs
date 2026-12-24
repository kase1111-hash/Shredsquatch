using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Rolling over a gap in the ice too short to fall into. A board that comes off one lip is on the other within
    /// CarryTime, or it is not: fast enough it skims across (a ladder's 8 m rung from 90 km/h, straight down the slope),
    /// slower it has to be jumped. The whole way across along the board's line is what counts, so coming down
    /// in the last metres of a wide one is still a fall. Pure: the layout, the rider's place and velocity.
    /// </summary>
    public static class CrevasseCarry
    {
        /// <summary>Seconds from lip to lip at most: 8.9 m at 100 km/h.</summary>
        public const double CarryTime = 0.32;

        /// <summary>Metres the ice may stand above the glacier's own at either lip: nobody skims up to a raised one.</summary>
        public const double MostStep = 0.15;

        private const double Step = 0.1;

        /// <summary>
        /// True where a board over a crevasse at (x, z), moving at (velX, velZ) m/s over the ground, is carried
        /// across. False on solid ice.
        /// </summary>
        public static bool Carries(int seed, TerrainFeatureSettings s, double x, double z, double velX, double velZ)
        {
            double speed = Math.Sqrt(velX * velX + velZ * velZ);
            if (!(speed > 1) || !GlacierLayout.IsCrevasse(seed, s, x, z)) return false;

            double dirX = velX / speed, dirZ = velZ / speed, most = speed * CarryTime;
            double ahead = ToTheLip(seed, s, x, z, dirX, dirZ, most);
            if (ahead > most) return false;
            double behind = ToTheLip(seed, s, x, z, -dirX, -dirZ, most - ahead);
            if (ahead + behind > most) return false;
            return GlacierLayout.LipRise(seed, s, x + dirX * ahead, z + dirZ * ahead) <= MostStep
                && GlacierLayout.LipRise(seed, s, x - dirX * behind, z - dirZ * behind) <= MostStep;
        }

        // Metres to solid ice that way, or more than most when it is further
        private static double ToTheLip(int seed, TerrainFeatureSettings s, double x, double z, double dirX, double dirZ, double most)
        {
            double d = 0;
            while (d <= most && GlacierLayout.IsCrevasse(seed, s, x + dirX * d, z + dirZ * d)) d += Step;
            return d;
        }
    }
}
