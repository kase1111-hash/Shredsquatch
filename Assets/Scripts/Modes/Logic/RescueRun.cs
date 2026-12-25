using System;

namespace Shredsquatch.Modes
{
    /// <summary>What a rescue run is doing.</summary>
    public enum RescueState
    {
        Searching,  // on the way to the next injured skier
        Towing,     // the skier is on the sled
        Hurt        // the rider wrecked with a skier on the sled: the run is over
    }

    /// <summary>What has just happened in it.</summary>
    public enum RescueMoment
    {
        None,
        Placed,     // the next skier has a spot on the snow
        Missed,     // ridden past: the same skier again further on, or the next one (SameSkier)
        PickedUp,
        Delivered,
        Hurt
    }

    /// <summary>
    /// The rules of a ski rescue. Ride within PickupReach of the injured skier, at any speed, and the sled
    /// is hooked on; bring it over the drop line, anywhere across the hill, and it is on to the next one.
    /// A wreck with the sled on ends it. Goes by the rider's course x and z alone. Engine-free.
    /// </summary>
    public sealed class RescueRun
    {
        /// <summary>This near to the skier hooks the sled on (m, over the ground).</summary>
        public const double PickupReach = 6;

        /// <summary>This far past the skier counts as missed.</summary>
        public const double MissedAfter = 12;

        /// <summary>A skier is given a spot when their place is this near ahead (m)...</summary>
        public const double PlaceWithin = 480;

        /// <summary>...and when no spot has been found by this near, their place moves on.</summary>
        public const double TooLateToPlace = 90;

        /// <summary>Points for a skier brought in, and the most for one who was not.</summary>
        public const int PointsPerSkier = 1000;

        private double _wantedZ;
        private double _towedFrom;
        private double _riderX, _riderZ;
        private int _keptPoints;    // of the tow a kept run gave up

        public RescueState State { get; private set; }

        /// <summary>The rescue under way: its drop line is DropZ.</summary>
        public RescueLeg Leg { get; private set; }

        /// <summary>The skier has a spot on the snow, SiteX and SiteZ, and is waiting there.</summary>
        public bool Placed { get; private set; }

        public double SiteX { get; private set; }
        public double SiteZ { get; private set; }

        /// <summary>Skiers brought in so far.</summary>
        public int Delivered { get; private set; }

        /// <summary>After Missed: it is the same skier who waits further on, not the next one.</summary>
        public bool SameSkier { get; private set; }

        /// <summary>The course z to look for a spot round (Spot, RescuePlan.Spot).</summary>
        public double WantedZ => _wantedZ;

        /// <summary>The rider is near enough for the next skier to be given a spot.</summary>
        public bool WantsSpot => State == RescueState.Searching && !Placed && _wantedZ - _riderZ <= PlaceWithin;

        /// <summary>
        /// Metres to go to the lodge with a skier on the sled, stopped where the rider wrecked. Down the
        /// course, as the drop line reaches right across it. 0 with nobody on the sled.
        /// </summary>
        public double MetresToGo { get; private set; }

        /// <summary>How much of the tow has been ridden, 0 to 1.</summary>
        public double TowShare
        {
            get
            {
                double length = Leg.DropZ - _towedFrom;
                if (State == RescueState.Searching || length <= 0.0) return 0.0;
                return Math.Max(0.0, Math.Min(1.0, 1.0 - MetresToGo / length));
            }
        }

        /// <summary>A thousand for every skier brought in, and up to a thousand for how far the last one got.</summary>
        public int Score => Delivered * PointsPerSkier + Math.Max(_keptPoints, (int)(TowShare * PointsPerSkier));

        public RescueRun()
        {
            Reset();
        }

        /// <summary>From the top of the mountain.</summary>
        public void Reset()
        {
            Delivered = 0;
            SameSkier = false;
            _riderX = _riderZ = 0.0;
            _keptPoints = 0;
            Take(RescuePlan.Leg(0));
        }

        /// <summary>
        /// A kept run is ridden on from course x and z, with the skiers it brought in and the score it had. One who
        /// was on the sled is off it, and waits further on if enough of the tow is left; the points for how far they
        /// had come stand until a tow is worth more, so nobody is paid for twice.
        /// </summary>
        public void Restore(int delivered, int leg, int score, double x, double z)
        {
            Reset();
            Delivered = Math.Max(0, delivered);
            _keptPoints = Math.Max(0, Math.Min(PointsPerSkier, score - Delivered * PointsPerSkier));
            _riderX = x;
            _riderZ = z;
            Take(RescuePlan.Leg(leg));
            CatchUp();
        }

        private void Take(in RescueLeg leg)
        {
            Leg = leg;
            _wantedZ = leg.PickupZ;
            State = RescueState.Searching;
            Placed = false;
            MetresToGo = 0.0;
        }

        /// <summary>The skier lies here. Only while one is being looked for.</summary>
        public RescueMoment SiteAt(double x, double z)
        {
            if (State != RescueState.Searching || Placed) return RescueMoment.None;
            SiteX = x;
            SiteZ = z;
            Placed = true;
            return RescueMoment.Placed;
        }

        /// <summary>
        /// The rider went from one place to the other. The whole way between them counts, so a slow phone
        /// at a hundred and more km/h rides past nobody.
        /// </summary>
        public RescueMoment Step(double x0, double z0, double x1, double z1)
        {
            _riderX = x1;
            _riderZ = z1;
            switch (State)
            {
                case RescueState.Towing:
                    if (z1 >= Leg.DropZ)
                    {
                        Delivered++;
                        _keptPoints = 0;
                        Take(RescuePlan.Leg(Leg.Index + 1));
                        CatchUp();
                        return RescueMoment.Delivered;
                    }
                    MetresToGo = Leg.DropZ - z1;
                    return RescueMoment.None;

                case RescueState.Searching:
                    if (!Placed)
                    {
                        if (_wantedZ - z1 < TooLateToPlace) CatchUp();
                        return RescueMoment.None;
                    }
                    if (Distance(x0, z0, x1, z1, SiteX, SiteZ) <= PickupReach)
                    {
                        State = RescueState.Towing;
                        Placed = false;
                        _towedFrom = Math.Min(z1, Leg.DropZ - 1.0);
                        MetresToGo = Leg.DropZ - _towedFrom;
                        return RescueMoment.PickedUp;
                    }
                    if (z1 - SiteZ > MissedAfter)
                    {
                        Again(SiteZ);
                        CatchUp();
                        return RescueMoment.Missed;
                    }
                    return RescueMoment.None;

                default:
                    return RescueMoment.None;
            }
        }

        /// <summary>The rider went down at a course z. With nobody on the sled that costs time and no more.</summary>
        public RescueMoment Wreck(double z)
        {
            if (State != RescueState.Towing) return RescueMoment.None;
            MetresToGo = Math.Max(0.0, Leg.DropZ - z);
            State = RescueState.Hurt;
            return RescueMoment.Hurt;
        }

        /// <summary>Metres over the ground from the rider to the skier (to their place, before they have a spot).</summary>
        public double MetresToSkier
        {
            get
            {
                if (!Placed) return Math.Max(0.0, _wantedZ - _riderZ);
                double dx = SiteX - _riderX, dz = SiteZ - _riderZ;
                return Math.Sqrt(dx * dx + dz * dz);
            }
        }

        // The same skier further on, or the next one
        private void Again(double z)
        {
            SameSkier = RescuePlan.TryAgain(Leg, z, out double pickup);
            if (SameSkier)
            {
                _wantedZ = pickup;
                Placed = false;
            }
            else
            {
                Take(RescuePlan.Leg(Leg.Index + 1));
            }
        }

        // A place the rider is already at (no spot was found in time, or the rider was moved far down) moves on
        private void CatchUp()
        {
            for (int i = 0; i < 1000 && _wantedZ - _riderZ < TooLateToPlace; i++) Again(_wantedZ);
        }

        /// <summary>The nearest a straight way from a to b comes to a point, in the plane.</summary>
        public static double Distance(double ax, double az, double bx, double bz, double px, double pz)
        {
            double dx = bx - ax, dz = bz - az;
            double length = dx * dx + dz * dz;
            double t = length > 1e-12 ? ((px - ax) * dx + (pz - az) * dz) / length : 0.0;
            t = Math.Max(0.0, Math.Min(1.0, t));
            double ex = ax + dx * t - px, ez = az + dz * t - pz;
            return Math.Sqrt(ex * ex + ez * ez);
        }
    }
}
