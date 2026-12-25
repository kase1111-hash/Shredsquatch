using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The canyons of the course for whoever is in one or near one: which canyon a place is in, where its floor runs, and the coins on
    /// it. BigRideLayout says where the canyons lie, CanyonShape how they are made. Engine-free, course space, any thread.
    /// </summary>
    public static class CanyonLayout
    {
        /// <summary>The canyon whose strip, or the margin above and below it, holds (x, z).</summary>
        public static bool TryAt(int seed, TerrainFeatureSettings s, double x, double z, double along, out BigRide ride)
        {
            return BigRideLayout.TryNear(seed, s, x, z, along, out ride) && ride.Kind == BigRideKind.Canyon && Math.Abs(ride.U(x)) < ride.HalfWidth;
        }

        /// <summary>True for a place down on a canyon's floor, between its walls.</summary>
        public static bool OnFloor(int seed, TerrainFeatureSettings s, double x, double z, out BigRide ride)
        {
            if (!TryAt(seed, s, x, z, 0, out ride)) return false;
            CanyonShape.Canyon c = CanyonShape.Of(in ride);
            return CanyonShape.OnFloor(in c, ride.U(x), ride.V(z));
        }

        /// <summary>The x on a canyon's floor nearest to x at z, margin metres clear of the rock (CanyonShape.NearestFloor); x itself up beside a canyon and away from them all.</summary>
        public static double NearestFloorX(int seed, TerrainFeatureSettings s, double x, double z, double margin)
        {
            if (!TryAt(seed, s, x, z, 0, out BigRide ride)) return x;
            CanyonShape.Canyon c = CanyonShape.Of(in ride);
            return ride.X + CanyonShape.NearestFloor(in c, ride.U(x), ride.V(z), margin);
        }

        /// <summary>
        /// Where a place on the floor at (x, fromZ) comes to at z when it follows the canyon's bends, as far from the middle as it was. x itself
        /// for a place that is not on a canyon's floor.
        /// </summary>
        public static double Along(int seed, TerrainFeatureSettings s, double x, double fromZ, double z)
        {
            if (!OnFloor(seed, s, x, fromZ, out BigRide ride)) return x;
            CanyonShape.Canyon c = CanyonShape.Of(in ride);
            return x + CanyonShape.MiddleAt(in c, ride.V(z)) - CanyonShape.MiddleAt(in c, ride.V(fromZ));
        }

        /// <summary>Adds the coins on the canyon's floor that lie in the course rectangle [minX, maxX) x [minZ, maxZ) to output.</summary>
        public static void CoinsInRect(in BigRide ride, double minX, double minZ, double maxX, double maxZ, List<TerrainFeatures.TrailCoin> output)
        {
            CanyonShape.Canyon c = CanyonShape.Of(in ride);
            for (int k = 0; CanyonShape.TryCoin(in c, k, out double u, out double v); k++)
            {
                double x = ride.X + u, z = ride.Z + v;
                if (x >= minX && x < maxX && z >= minZ && z < maxZ) output.Add(new TerrainFeatures.TrailCoin { X = x, Z = z });
            }
        }
    }
}
