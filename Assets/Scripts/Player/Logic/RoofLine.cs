using System;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The arithmetic of a box with a roof that falls along the slope (IndoorZone), engine-free and in the box's own
    /// space: a box with a grade leans with it, floor and roof alike, so a short row of them follows a tunnel down the
    /// steepest part of the mountain without reaching over it or under it.
    /// </summary>
    public static class RoofLine
    {
        /// <summary>The roof's height at a z of the box's own space: at the box's middle ceiling, falling grade metres a metre, and carried on past its ends.</summary>
        public static float At(float ceiling, float grade, float middleZ, float z) => ceiling - grade * (z - middleZ);

        /// <summary>True when a point is in the box. x, y, z: from its middle. Half its size each way.</summary>
        public static bool Holds(float x, float y, float z, float halfX, float halfY, float halfZ, float grade)
        {
            return Math.Abs(x) <= halfX && Math.Abs(z) <= halfZ && Math.Abs(y + grade * z) <= halfY;
        }

        /// <summary>
        /// Metres across the ground from a point to the box along a way (any length but 0), 0 inside it and +infinity when the
        /// way passes it by. x, z from the box's middle.
        /// </summary>
        public static float Ahead(float x, float z, float wayX, float wayZ, float halfX, float halfZ)
        {
            float length = (float)Math.Sqrt(wayX * wayX + wayZ * wayZ);
            if (!(length > 1e-4f)) return Math.Abs(x) <= halfX && Math.Abs(z) <= halfZ ? 0f : float.PositiveInfinity;
            float from = 0f, to = float.PositiveInfinity;
            return Between(x, wayX / length, halfX, ref from, ref to) && Between(z, wayZ / length, halfZ, ref from, ref to) && from <= to
                ? from : float.PositiveInfinity;
        }

        // Narrows the stretch of the way that lies between two sides of the box
        private static bool Between(float at, float way, float half, ref float from, ref float to)
        {
            if (Math.Abs(way) < 1e-5f) return Math.Abs(at) <= half;
            float a = (-half - at) / way, b = (half - at) / way;
            from = Math.Max(from, Math.Min(a, b));
            to = Math.Min(to, Math.Max(a, b));
            return true;
        }
    }
}
