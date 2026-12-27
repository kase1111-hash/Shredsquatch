using System;

namespace Shredsquatch.Terrain
{
    /// <summary>What stands at the busy top of the mountain. Append only.</summary>
    public enum SummitThing
    {
        /// <summary>The big wooden hut with a serving window, and the terrace with tables beside it.</summary>
        WarmingHut, Terrace,
        PatrolHut, SchoolHut,
        FingerPost, SkiRack, Bench, Flag,
        /// <summary>The ski patrol's sled, leaning on their hut.</summary>
        Sled,
        /// <summary>Where skis are lent out.</summary>
        RentalHut,
        /// <summary>A board with the runs drawn on it.</summary>
        TrailMap,
        /// <summary>Some who stand about and talk, and those in line for the lift between two ropes: part of it all, they never move.</summary>
        Crowd, LiftQueue
    }

    /// <summary>One of those things: its middle on the course, half its sizes, and whether it is something to run into (m).</summary>
    public readonly struct SummitPlace
    {
        public readonly SummitThing Thing;
        public readonly double X, Z, HalfX, HalfZ;
        public readonly bool Solid;

        public SummitPlace(SummitThing thing, double x, double z, double halfX, double halfZ, bool solid = true)
        {
            Thing = thing;
            X = x;
            Z = z;
            HalfX = halfX;
            HalfZ = halfZ;
            Solid = solid;
        }

        /// <summary>Whether (x, z) is within room metres of it.</summary>
        public bool Meets(double x, double z, double room) => SummitLayout.Near(x - X, z - Z, HalfX, HalfZ, room);
    }

    /// <summary>
    /// The busy top of the mountain: the huts, the lift's top station and its line, and the ground they have to themselves on
    /// both sides of the first snow belt. Course metres, the same on every mountain. Nothing here may ask TerrainFeatures.IsReserved
    /// or BlocksPark, which ask it.
    /// </summary>
    public static class SummitLayout
    {
        /// <summary>From here to here down the course (m); nothing solid stands above SolidFrom.</summary>
        public const double From = -6, To = 316, SolidFrom = 16;

        /// <summary>
        /// The lift's line, and the z of its top and its bottom station. Its chairs pass between the ski school and the roofs of the
        /// A-frames on that side (AFrameLayout), with the width of a rider to spare on either side.
        /// </summary>
        public const double LiftX = 28, LiftTop = 48, LiftBottom = 300;

        // The ground beside the belt that is kept free, how far down it goes, and that under the lift below it
        private const double LaneHalf = 8, SideTo = 42, SideDown = 112, LiftUphillOf = 8, LiftBeyond = 6, LiftDown = 314;

        // The ski class
        private const double ClassFrom = 8, ClassTo = 14, ClassZ = 160, ClassDown = 170;

        // Ramps and rails keep this much further off
        private const double ParkMore = 4;

        /// <summary>Everything that stands there, but for the lift (Lift).</summary>
        public static readonly SummitPlace[] Places =
        {
            new SummitPlace(SummitThing.WarmingHut, -24.5, 39.5, 4.5, 3.5),
            new SummitPlace(SummitThing.Terrace, -18, 39.5, 2, 3.5),
            new SummitPlace(SummitThing.PatrolHut, -21.5, 77.5, 3.5, 3.5),
            new SummitPlace(SummitThing.SchoolHut, 20, 69.5, 3.5, 3.5),
            new SummitPlace(SummitThing.FingerPost, 17, 34, 0.15, 0.15),
            new SummitPlace(SummitThing.SkiRack, -17.5, 23.6, 0.3, 1.1),
            new SummitPlace(SummitThing.SkiRack, -17.5, 27, 0.3, 1.1),
            new SummitPlace(SummitThing.SkiRack, 17.5, 60, 0.3, 1.1),
            new SummitPlace(SummitThing.Bench, 16.6, 28, 0.3, 0.9),
            new SummitPlace(SummitThing.Bench, -16.6, 58, 0.3, 0.9),
            new SummitPlace(SummitThing.Flag, -13, 18, 0.05, 0.05, false),
            new SummitPlace(SummitThing.Flag, 13, 18, 0.05, 0.05, false),
            new SummitPlace(SummitThing.Flag, -13, 44, 0.05, 0.05, false),
            new SummitPlace(SummitThing.Flag, 13, 44, 0.05, 0.05, false),
            new SummitPlace(SummitThing.Flag, -13, 70, 0.05, 0.05, false),
            new SummitPlace(SummitThing.Flag, 13, 70, 0.05, 0.05, false),
            new SummitPlace(SummitThing.Flag, -13, 104, 0.05, 0.05, false),
            new SummitPlace(SummitThing.Flag, 13, 104, 0.05, 0.05, false),
            new SummitPlace(SummitThing.Sled, -23.9, 73.65, 0.35, 0.2, false),
            new SummitPlace(SummitThing.RentalHut, 24.5, 22, 3.5, 3.5),
            new SummitPlace(SummitThing.TrailMap, -17.4, 18.4, 1, 0.15),
            new SummitPlace(SummitThing.LiftQueue, 30, 41, 0.95, 2.9),
            new SummitPlace(SummitThing.Crowd, -21.6, 21.4, 1, 0.9),
            new SummitPlace(SummitThing.Crowd, 17.8, 21, 1, 0.9),
            new SummitPlace(SummitThing.Crowd, -25.5, 28.6, 1, 0.9),
            new SummitPlace(SummitThing.Crowd, 18, 44, 1, 0.9),
            new SummitPlace(SummitThing.Crowd, -17.6, 66, 1, 0.9),
            new SummitPlace(SummitThing.Crowd, 20.6, 81, 1, 0.9),
            new SummitPlace(SummitThing.SkiRack, 19.4, 26.8, 0.3, 1.1)
        };

        // LiftDirector knows a line again by its instance, so there is only the one
        private static readonly LiftLine TheLift = new LiftLine(LiftKind.Chairlift, 0, LiftLine.SummitKey, 1, LiftX,
            new double[] { LiftTop, 111, 174, 237, LiftBottom }, new int[0], 0.25, 0);

        // Half of what stands under a station, under a tower, and the operator's hut beside a station (LiftArt.Terminal)
        private const double StationHalfX = 3.2, StationHalfZ = 1.8, MastHalf = 0.4, HutOff = 5.1, HutHalfX = 1.4, HutHalfZ = 1.5;

        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Summit;

        public static bool Reaches(double fromZ, double toZ) => toZ > From && fromZ < To;

        /// <summary>The lift, one and the same every time; null without lifts or without the summit.</summary>
        public static LiftLine Lift(TerrainFeatureSettings s) => Enabled(s) && s.Lifts ? TheLift : null;

        /// <summary>Ground that is the summit's own: no trees, rocks, plants or coins there. The lane down the middle is not.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return z >= From && z <= To && Enabled(s) && Keeps(s, x, z, 0);
        }

        /// <summary>The same for ramps, rails and boxes, which keep further off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return z >= From && z <= To && Enabled(s) && Keeps(s, x, z, ParkMore);
        }

        // more: this much further out and down, but no nearer the lane
        private static bool Keeps(TerrainFeatureSettings s, double x, double z, double more)
        {
            double off = Math.Abs(x);
            if (off < LaneHalf) return false;
            if (z <= SideDown + more && off <= SideTo + more) return true;
            if (z <= LiftDown + more && z >= SideDown && s.Lifts && x >= LiftX - LiftUphillOf && x <= LiftX + LiftBeyond + more) return true;
            return z >= ClassZ && z <= ClassDown + more && x >= ClassFrom && x <= ClassTo + more;
        }

        /// <summary>Whether (x, z) is within room metres of something solid there, the lift's towers and stations too.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, double room)
        {
            if (z < From || z > To || !Enabled(s)) return false;
            for (int i = 0; i < Places.Length; i++)
            {
                if (Places[i].Solid && Places[i].Meets(x, z, room)) return true;
            }
            if (!s.Lifts) return false;

            var supports = TheLift.SupportZ;
            for (int i = 0; i < supports.Count; i++)
            {
                double dx = x - LiftX, dz = z - supports[i];
                bool station = i == 0 || i == supports.Count - 1;
                if (!station && Near(dx, dz, MastHalf, MastHalf, room)) return true;
                if (station && (Near(dx, dz, StationHalfX, StationHalfZ, room) || Near(dx - HutOff, dz, HutHalfX, HutHalfZ, room))) return true;
            }
            return false;
        }

        internal static bool Near(double dx, double dz, double halfX, double halfZ, double room)
        {
            double outX = Math.Max(0, Math.Abs(dx) - halfX), outZ = Math.Max(0, Math.Abs(dz) - halfZ);
            return outX * outX + outZ * outZ <= room * room;
        }
    }
}
