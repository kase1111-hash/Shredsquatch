using System;

namespace Shredsquatch.Terrain
{
    /// <summary>What one stretch of a mine shaft is (MineShaft.PartOf): open to the sky or under its roof.</summary>
    public enum MineShaftPart
    {
        /// <summary>The way in: rock rises either side of a cutting that narrows to the portal.</summary>
        Entry = 0,
        /// <summary>Under the roof.</summary>
        Tunnel = 1,
        /// <summary>The way out: the cutting widens again and the rock runs out.</summary>
        Exit = 2
    }

    /// <summary>
    /// The shape of a mine shaft (BigRideKind.MineShaft), the same for all of them: a timbered tunnel straight through the
    /// foot of a rocky mountain (MineMountain), low and narrow, and two rails side by side from before its portal to past its end.
    /// The snow is its floor. Whoever misses the way in slides along the rock beside it. Measured from the strip (BigRide): u
    /// metres across from the middle, v metres down. Engine-free.
    /// </summary>
    public static class MineShaftShape
    {
        /// <summary>The rock's first metre, the entry portal, the exit and the rock's last metre (v).</summary>
        public const double From = 24, Portal = 60, Exit = 276, To = 308;

        /// <summary>The tunnel's walls stand this far either side of the middle, and its roof this far over the highest snow between them (m).</summary>
        public const double HalfInside = 2.6, Headroom = 3.7;

        /// <summary>The cutting before the portal and after the exit widens to this toward its ends (m either side)...</summary>
        public const double HalfMouth = 7.8;

        /// <summary>...from the portal over this many metres; past them it goes on as wide as it is.</summary>
        public const double MouthLength = 32;

        /// <summary>The rails lie this far either side of the middle and are ridden this far over the snow (m).</summary>
        public const double RailAcross = 1.2, RailHeight = 0.45;

        /// <summary>The rails run from here, where their ramps begin, to here (v): out in the open at both ends.</summary>
        public const double RailFrom = 36, RailTo = 300;

        /// <summary>The timbers of the cuttings and the portals reach up to a line this high over the snow at most, level this far either side of the middle, and down to nothing this far out (m): Cover.</summary>
        public const double Height = 5.2, Crest = 3.6, Foot = 13.5;

        /// <summary>The walls of the cutting are this thick: the rock begins behind them (m).</summary>
        public const double WallThick = 0.35;

        /// <summary>
        /// The winding tower over the way in, before MineShaftArt lifts it onto the mountain's ledge: two trestles this far either side
        /// of the middle, their legs' feet this far up and down the slope from its own (TowerAt), and under its lowest beam there is TowerRoom (m).
        /// It is what is seen of a mine from far up the slope.
        /// </summary>
        public const double TowerAt = Portal + 4, TowerAcross = 4.3, TowerSpread = 2.4, TowerHeight = 7.6, TowerRoom = 4.6, TowerLeg = 0.34;

        /// <summary>An ore cart stands in either cutting, this far in from the rock's end and this far off the wall (m).</summary>
        public const double CartIn = 14, CartOut = 9, CartOffWall = 1.1;

        /// <summary>
        /// km/h straight into a wall of the tunnel that is a wipeout (LodgeWall.CrashKmh). Low: a rider who is not going slow and
        /// falls off a rail outward wrecks on it, and so does one who steers into it; a slow one scrapes along.
        /// </summary>
        public const float CrashKmh = 7f;

        /// <summary>The salts of what differs from shaft to shaft: planks left out, crystals and carts, and the mountain over it.</summary>
        public const int SaltMineShaft = 692, SaltMineMountain = 693;

        // The share of a rise at either end over which it eases in and out
        private const double Eased = 0.25;

        /// <summary>From 0 to 1 as t does, eased at both ends and even between: never steeper than 1.34 times straight.</summary>
        public static double Ease(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            const double steep = 1 / (1 - Eased);
            if (t < Eased) return steep * t * t / (2 * Eased);
            if (t > 1 - Eased) return 1 - steep * (1 - t) * (1 - t) / (2 * Eased);
            return steep * (t - 0.5 * Eased);
        }

        /// <summary>Metres from the middle to the wall at v: HalfInside in the tunnel, more in the cuttings.</summary>
        public static double Inner(double v)
        {
            double out_ = Math.Max(0, Math.Max(Portal - v, v - Exit)) / MouthLength;
            return HalfInside + (HalfMouth - HalfInside) * Math.Min(out_, 1.3);
        }

        /// <summary>How high the timbers' line runs over the snow at (u, v) (m), whatever is cut out of it.</summary>
        public static double Cover(double u, double v)
        {
            double along = v < Portal ? Ease((v - From) / (Portal - From)) : v > Exit ? Ease((To - v) / (To - Exit)) : 1;
            return along <= 0 ? 0 : Height * along * (1 - Ease((Math.Abs(u) - Crest) / (Foot - Crest)));
        }

        /// <summary>True where nothing is over (u, v) for the timbers' line to hold back: in the cuttings, and past its ends and sides.</summary>
        public static bool Open(double u, double v)
        {
            if (v <= From || v >= To || Math.Abs(u) >= Foot) return true;
            return (v < Portal || v > Exit) && Math.Abs(u) < Inner(v) + WallThick;
        }
    }
}
