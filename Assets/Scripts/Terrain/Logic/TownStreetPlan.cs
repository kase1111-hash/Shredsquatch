namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Hollypine's streets for the traffic (StreetPlan), from TownLayout's constants. 96 m between streets
    /// and 20 s a turn make 9.6 m/s across the hill; 168 m between crossings make 8.4 m/s along it.
    /// </summary>
    public sealed class TownStreetPlan : StreetPlan
    {
        private static readonly StreetSignalTiming Turn = new StreetSignalTiming(7.5, 2.5, 1.5, 4.5, 2.5, 1.5);

        public override int Dice => 1;

        public override bool TryGet(double z, out int cycle) => TownLayout.TryGetTown(z, out cycle, out _);

        public override double Start(int cycle) => TownLayout.TownStart(cycle);
        public override double RoadEnd => TownLayout.RoadEnd;

        public override double CentreX(int seed, int cycle, int street) => TownLayout.StreetCentreX(seed, cycle, street);
        public override double StreetSpacing => TownLayout.StreetSpacing;
        public override double LaneWidth => TownLayout.LaneOuter;

        public override int Crossings => TownLayout.Crossings;
        public override double CrossingV(int crossing) => TownLayout.CrossingV(crossing);
        public override StreetSignalTiming Signals => Turn;

        public override StreetCrossing Crossing => new StreetCrossing
        {
            StopDown = TownLayout.StopDown,
            StopUp = TownLayout.StopUp,
            RoadFrom = TownLayout.CrossRoadFrom,
            RoadTo = TownLayout.CrossRoadTo,
            LanePlusX = TownLayout.CrossLanePlusX,
            LaneMinusX = TownLayout.CrossLaneMinusX,
            PostAbove = TownLayout.SignalAbove,
            PostBelow = TownLayout.SignalBelow,
            PostD = TownLayout.FurnitureD
        };
    }
}
