namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The resort's boulevards for the traffic (StreetPlan), from ResortLayout's constants: two lanes each way and
    /// a good deal more on them than in Hollypine. 128 m between streets and 26 s a turn make 9.8 m/s across the hill.
    /// </summary>
    public sealed class ResortStreetPlan : StreetPlan
    {
        private static readonly StreetSignalTiming Turn = new StreetSignalTiming(10, 2.5, 1.5, 8, 2.5, 1.5);

        private static readonly StreetRates Busy = new StreetRates
        {
            UpGapMin = 55f, UpGapMax = 115f, DownGapMin = 80f, DownGapMax = 160f, PlowShare = 0.08f, VanShare = 0.3f,
            MaxHill = 12, MaxCross = 10, LightMaxCross = 6, CrossFirst = 0.85f, CrossSecond = 0.6f
        };

        public override int Dice => 2;

        public override bool TryGet(double z, out int cycle)
        {
            if (!ResortLayout.TryGetPlace(z, out cycle, out double v) || v < ResortLayout.StreetFrom || v >= ResortLayout.StreetTo)
            {
                cycle = -1;
                return false;
            }
            return true;
        }

        public override double Start(int cycle) => ResortLayout.Start(cycle) + ResortLayout.StreetFrom;
        public override double RoadEnd => ResortLayout.StreetTo - ResortLayout.StreetFrom;

        public override double CentreX(int seed, int cycle, int street) => street * ResortLayout.StreetPitch;
        public override double StreetSpacing => ResortLayout.StreetPitch;
        public override double LaneWidth => ResortLayout.LaneWidth;
        public override int LanesEachWay => 2;

        public override int Crossings => ResortLayout.BlockCount;
        public override double CrossingV(int crossing) => ResortLayout.CrossingV(crossing) - ResortLayout.StreetFrom;
        public override StreetSignalTiming Signals => Turn;
        public override StreetRates Rates => Busy;

        public override StreetCrossing Crossing => new StreetCrossing
        {
            StopDown = 1.0,
            StopUp = 13.2,
            RoadFrom = ResortLayout.CrossRoadFrom,
            RoadTo = ResortLayout.CrossRoadTo,
            LanePlusX = 4.25,
            LaneMinusX = 7.75,
            PostAbove = 1.6,
            PostBelow = 10.0,
            PostD = ResortLayout.PostD
        };
    }
}
