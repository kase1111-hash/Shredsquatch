using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// A place with streets, as the traffic needs to know it: where it lies, its streets straight down the
    /// fall line, the roads that cross them all, the signals there and how much drives. TrafficSim,
    /// CrossTraffic, TownTraffic and StreetSignalLamps know a place only through this, and
    /// ask StreetPlans which one the rider is in; so one fleet serves them all.
    ///
    /// To give another place traffic (a mountain resort, say):
    /// 1. write its plan: a sealed class here in Terrain/Logic that fills in the abstract members from the
    ///    place's own layout constants, and overrides Rates and Signals where Hollypine's do not suit;
    /// 2. put it in StreetPlans.All;
    /// 3. draw its posts where Head says (StreetSignalArt.Add), and its roads.
    /// Nothing else changes. StreetPlanTests runs every plan in StreetPlans.All through the same checks.
    ///
    /// The measures. v is metres down the hill from Start; every crossing has the same shape (Crossing,
    /// measured from its top); x runs across, street k's centre line is at CentreX(k), StreetSpacing apart
    /// and without end. Lanes are numbered outwards from the centre line: +1, +2 downhill on the +x side,
    /// -1, -2 uphill on the -x side. What crosses keeps to the right too: bound for +x above, for -x below.
    ///
    /// The green wave. A car that crosses at Signals.CrossSpeed(StreetSpacing) covers one street spacing in
    /// half a turn of the lights, and neighbouring streets are half a turn apart: so it meets green at every
    /// street, both ways. Down the hill the same holds for a car at CrossingPitch / Signals.Period when all
    /// the crossings of a street are in step (CrossingLag 0). Choose the spacing and the period so that
    /// 2 * StreetSpacing / Period is a speed for a town street: 96 m and 20 s, or 120 m and 25 s, are 9.6 m/s.
    ///
    /// Everything is a pure function of the seed, the place and the run's clock.
    /// </summary>
    public abstract class StreetPlan
    {
        private static readonly StreetRates DefaultRates = new StreetRates();

        /// <summary>A number of its own among the plans: its cars are dealt apart from any other place's.</summary>
        public abstract int Dice { get; }

        /// <summary>True when the terrain is built with this place on it.</summary>
        public virtual bool IsOn(TerrainFeatureSettings s) => s == null || (s.Enabled && s.Sections);

        /// <summary>True when course z is among its streets, [Start, Start + RoadEnd); and which lap's (cycle). Must be cheap: it is asked every frame, everywhere.</summary>
        public abstract bool TryGet(double z, out int cycle);

        /// <summary>The course z where a lap's streets begin (v 0), and the v where they end.</summary>
        public abstract double Start(int cycle);
        public abstract double RoadEnd { get; }

        // ---- Across the slope -------------------------------------------------------------------
        /// <summary>x of a street's centre line.</summary>
        public abstract double CentreX(int seed, int cycle, int street);
        /// <summary>Metres from one street to the next.</summary>
        public abstract double StreetSpacing { get; }
        /// <summary>Lanes each way, and the width of one (m).</summary>
        public virtual int LanesEachWay => 1;
        public abstract double LaneWidth { get; }

        /// <summary>How far out from the centre line the lanes reach (m).</summary>
        public double LaneOuter => LanesEachWay * LaneWidth;

        /// <summary>A lane's middle, from the street's centre line: lane +1, +2 (downhill) or -1, -2 (uphill).</summary>
        public double LaneOffset(int lane) => Math.Sign(lane) * (Math.Abs(lane) - 0.5) * LaneWidth;

        public int NearestStreet(int seed, int cycle, double x)
        {
            return (int)Math.Floor((x - CentreX(seed, cycle, 0)) / StreetSpacing + 0.5);
        }

        /// <summary>Streets whose centre is within this of the rider's x carry traffic (m): one, or two from midway between them.</summary>
        public virtual double LiveReach => StreetSpacing * 0.625;

        // ---- The crossings ----------------------------------------------------------------------
        /// <summary>How many roads cross the streets, and the v of the top of each, in order down the hill.</summary>
        public abstract int Crossings { get; }
        public abstract double CrossingV(int crossing);
        /// <summary>What lies where down a crossing.</summary>
        public abstract StreetCrossing Crossing { get; }
        /// <summary>The lights' turn.</summary>
        public abstract StreetSignalTiming Signals { get; }
        /// <summary>Seconds a crossing's lights run behind the one above it, for a wave down the hill at another pace than CrossingPitch / Period.</summary>
        public virtual double CrossingLag => 0;

        /// <summary>How much drives, and how.</summary>
        public virtual StreetRates Rates => DefaultRates;

        /// <summary>Seconds into its turn a street's signal at a crossing is, at a time on the run's clock: [0, Signals.Period).</summary>
        public double Phase(double runSeconds, int street, int crossing)
        {
            double period = Signals.Period;
            double at = runSeconds + ((street & 1) != 0 ? period * 0.5 : 0) - crossing * CrossingLag;
            at -= Math.Floor(at / period) * period;
            return at < period ? at : 0;
        }

        /// <summary>The head for one way in (StreetSignalHead: 0 to 3) at a street's crossing.</summary>
        public StreetSignalHead Head(int seed, int cycle, int street, int crossing, int way)
        {
            StreetCrossing c = Crossing;
            StreetSignalHead.Post(way, out int side, out bool below);
            StreetSignalHead.Facing(way, out int faceX, out int faceZ);
            return new StreetSignalHead
            {
                Way = way,
                PostX = CentreX(seed, cycle, street) + side * c.PostD,
                Z = Start(cycle) + CrossingV(crossing) + (below ? c.PostBelow : c.PostAbove),
                Side = side,
                FaceX = faceX,
                FaceZ = faceZ
            };
        }

        /// <summary>The crossing whose road course z is on, or within margin m of up or down the hill; -1 for none. z must be among the plan's streets (TryGet).</summary>
        public int CrossRoadAt(int cycle, double z, double margin)
        {
            double v = z - Start(cycle);
            StreetCrossing c = Crossing;
            for (int i = 0; i < Crossings; i++)
            {
                double down = v - CrossingV(i);
                if (down > c.RoadFrom - margin && down < c.RoadTo + margin) return i;
            }
            return -1;
        }
    }

    /// <summary>What lies where down a crossing, in metres below its top; and its posts.</summary>
    public struct StreetCrossing
    {
        /// <summary>Where a car on its way down waits with its nose, and one on its way up.</summary>
        public double StopDown, StopUp;
        /// <summary>The road across, and the middle of its lane for cars bound for +x and for -x.</summary>
        public double RoadFrom, RoadTo, LanePlusX, LaneMinusX;
        /// <summary>The signal posts above the road and below it, and how far from the street's centre line they stand.</summary>
        public double PostAbove, PostBelow, PostD;
    }

    /// <summary>How much drives in a place and how, Hollypine's unless a plan says otherwise. Speeds in m/s, gaps in m.</summary>
    public sealed class StreetRates
    {
        /// <summary>Gaps between cars that come up a lane, and those that go down one (the rider overtakes all of these).</summary>
        public float UpGapMin = 70f, UpGapMax = 150f, DownGapMin = 110f, DownGapMax = 220f;
        public float UpMin = 8f, UpMax = 12f, DownMin = 9f, DownMax = 13f, PlowMin = 5.5f, PlowMax = 6.5f;
        /// <summary>Shares of the downhill cars that are plows (one a street at the most) and of all cars that are vans.</summary>
        public float PlowShare = 0.15f, VanShare = 0.25f;
        /// <summary>The most vehicles on the hill streets at once, and on the roads across; and those on a phone.</summary>
        public int MaxHill = 8, MaxCross = 8, LightMaxCross = 5;
        /// <summary>What crosses comes in pairs, two street spacings apart each way: the share of the first places taken and of the second, and how far the second is behind.</summary>
        public float CrossFirst = 0.7f, CrossSecond = 0.45f, CrossGap = 14f;
    }

    /// <summary>The places with streets. The next one goes in All, and that is all the traffic needs.</summary>
    public static class StreetPlans
    {
        public static readonly StreetPlan Town = new TownStreetPlan();
        public static readonly StreetPlan Resort = new ResortStreetPlan();

        /// <summary>Every plan. No two may share a stretch of the course.</summary>
        public static readonly IReadOnlyList<StreetPlan> All = new[] { Town, Resort };

        /// <summary>The place whose streets course z is among, and which lap's; false on the open mountain, or when the terrain is built without it.</summary>
        public static bool TryAt(TerrainFeatureSettings s, double z, out StreetPlan plan, out int cycle)
        {
            for (int i = 0; i < All.Count; i++)
            {
                plan = All[i];
                if (plan.TryGet(z, out cycle) && plan.IsOn(s)) return true;
            }
            plan = null;
            cycle = -1;
            return false;
        }

        /// <summary>How far above a place its signals are lit and its cross traffic runs (m).</summary>
        public const double Approach = 150;

        /// <summary>TryAt, and also for a rider who comes down to a place and is within Approach of its first street.</summary>
        public static bool TryNear(TerrainFeatureSettings s, double z, out StreetPlan plan, out int cycle)
        {
            return TryAt(s, z, out plan, out cycle) || TryAt(s, z + Approach, out plan, out cycle);
        }

        /// <summary>True on a road across the slope anywhere on the course, or within margin m of one up or down the hill.</summary>
        public static bool OnCrossRoad(TerrainFeatureSettings s, double z, double margin)
        {
            return TryAt(s, z, out StreetPlan plan, out int cycle) && plan.CrossRoadAt(cycle, z, margin) >= 0;
        }
    }
}
