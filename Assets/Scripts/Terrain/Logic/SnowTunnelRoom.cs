using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A box of the inside of a snow tunnel: what tells the game that somebody is in there (IndoorZone). A vault is round and a box is not, and the
    /// hump over it is ridden too: so every stretch has two of them, a wide low one and a narrow high one, neither of which
    /// reaches a rider on top. Engine-free.
    /// </summary>
    public readonly struct SnowTunnelRoom
    {
        /// <summary>How long a box is at the most (m): shorter in the couloir, whose bends it has to follow.</summary>
        public const double Long = 16, LongInBends = 12;

        /// <summary>The boxes begin this far under the floor, and overlap by this much at each end (m).</summary>
        public const double Under = 1, Overlap = 0.9;

        private const int RiderSteps = 41, RiderRows = 6;
        private const double Slack = 0.25;

        /// <summary>The middle of a rider's body over the feet (IndoorWatcher.BodyMiddle), nearly.</summary>
        public const double Body = 0.9;

        /// <summary>The floor's middle at the box's middle: course x and z, and its height in the snow's own heights.</summary>
        public readonly double X, Z, Floor;

        /// <summary>Which way it points (degrees from downhill, + toward +x), and how much its right side is raised by the hill's slope (degrees).</summary>
        public readonly double Yaw, Roll;

        /// <summary>Metres the floor and the roof fall for every metre along it.</summary>
        public readonly double Grade;

        public readonly double Width, Length;

        /// <summary>How far over the floor the box ends, and the underside of the roof (m).</summary>
        public readonly double Top, Ceiling;

        /// <summary>How much of the tunnel's shade there is in it, 0-1.</summary>
        public readonly double Shade;

        /// <summary>The room of a tunnel between two course z, high: the narrow one under the top of the vault. snow: the drawn snow's height at a course (x, z).</summary>
        public SnowTunnelRoom(in SnowTunnel t, double from, double to, bool high, Func<double, double, double> snow)
        {
            Z = 0.5 * (from + to);
            X = t.CentreX(Z);
            double x0 = t.CentreX(from), x1 = t.CentreX(to), dx = x1 - x0, dz = to - from, length = Math.Sqrt(dx * dx + dz * dz);
            double top = snow(x0, from), foot = snow(x1, to), middle = snow(X, Z);
            Floor = (top + foot + middle) / 3;
            Yaw = Math.Atan2(dx, dz) * 180 / Math.PI;
            Grade = (top - foot) / length;
            Length = length + 2 * Overlap;

            // Straight across the way the hill falls too, where the way slants over it
            double right = snow(X + dz / length * 3, Z - dx / length * 3), left = snow(X - dz / length * 3, Z + dx / length * 3);
            Roll = Math.Atan((right - left) / 6) * 180 / Math.PI;

            SnowTunnelShape shape = t.Shape;
            Ceiling = shape.High;
            Shade = t.Dark(Z);

            // A box that is raised on one side leans over the other
            double lean = Math.Abs(Math.Sin(Roll * Math.PI / 180));
            double half = high ? 0.75 * shape.Half : shape.Half - 0.1 + 3 * lean, over = high ? shape.High - 0.2 : shape.HumpAt(half) + Body;

            // Smaller by and by until nobody who rides on the hump is in it: where they would be, in the box's own space
            var ax = new double[RiderRows * RiderSteps];
            var ay = new double[RiderRows * RiderSteps];
            for (int row = 0, n = 0; row < RiderRows; row++)
            {
                // A box that slants reaches a little past its ends at the corners
                double z = from - 3 + (to - from + 6) * row / (RiderRows - 1), x = t.CentreX(z), wide = SnowTunnel.Widen(t.Drift(z));
                for (int k = 0; k < RiderSteps; k++, n++)
                {
                    double u = (k / (RiderSteps - 1.0) * 2 - 1) * (shape.Half + 2);
                    ToBox(x + u * wide, snow(x + u * wide, z) + shape.HumpAt(u) + Body, z, X, Floor, Z, Yaw, Roll, Grade, out ax[n], out ay[n], out double along);
                    if (Math.Abs(along) > 0.5 * Length + 1) ay[n] = double.MaxValue;
                }
            }
            for (int n = 0; n < ax.Length; n++)
            {
                if (Math.Abs(ax[n]) > half + Slack || ay[n] > over + Slack) continue;
                if (high) half = Math.Max(1, Math.Abs(ax[n]) - Slack);
                else over = Math.Max(2.5, ay[n] - Slack);
            }
            Width = 2 * half;
            Top = over;
        }

        // Across, up (without the fall of the floor) and along, from the floor's middle in the box
        private static void ToBox(double x, double y, double z, double midX, double floor, double midZ, double yaw, double roll, double grade, out double across, out double up, out double along)
        {
            yaw *= Math.PI / 180;
            roll *= Math.PI / 180;
            double dx = x - midX, dy = y - floor, dz = z - midZ, side = dx * Math.Cos(yaw) - dz * Math.Sin(yaw);
            along = dx * Math.Sin(yaw) + dz * Math.Cos(yaw);
            across = side * Math.Cos(roll) + dy * Math.Sin(roll);
            up = -side * Math.Sin(roll) + dy * Math.Cos(roll) + grade * along;
        }

        /// <summary>The longest a box is there.</summary>
        public static double LongestAt(SnowTunnelPlace place) => place == SnowTunnelPlace.Couloir ? LongInBends : Long;
    }
}
