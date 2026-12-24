using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What stands on a strip of town ground, from a street's centre line outwards.</summary>
    public enum TownStrip
    {
        /// <summary>Not in a town's built span.</summary>
        Outside = 0,
        /// <summary>A traffic lane (|d| &lt; LaneOuter): downhill on the +x side, uphill on the -x side.</summary>
        Lane = 1,
        /// <summary>The parked-car strip in the snowbank.</summary>
        Parking = 2,
        /// <summary>The kerb between the parking strip and the sidewalk (drawn, buried).</summary>
        Kerb = 3,
        /// <summary>The sidewalk, with lamps and bench rows on the line FurnitureD.</summary>
        Sidewalk = 4,
        /// <summary>The retaining wall under the coping ledge.</summary>
        Wall = 5,
        /// <summary>A raised garden terrace (rideable, landable).</summary>
        Terrace = 6,
        /// <summary>A shop's footprint (solid).</summary>
        Shop = 7,
        /// <summary>Open snow between two rows of shops.</summary>
        BackLane = 8,
        /// <summary>An open cross street between two blocks: a road with two lanes of traffic across it (InCrossRoad), snow the rest.</summary>
        CrossStreet = 9,
        /// <summary>The plaza block beside a street (open, rideable).</summary>
        Plaza = 10,
        /// <summary>The top of town above the first block: the roads and the welcome signs, no shops.</summary>
        Gate = 11,
        /// <summary>Below the last block: the roads run out into open snow.</summary>
        Tail = 12
    }

    /// <summary>The kinds of thing a town plans.</summary>
    public enum TownItemKind
    {
        /// <summary>A two-storey shop (solid).</summary>
        Shop = 0,
        /// <summary>The raised garden terrace in front of a shop (rideable).</summary>
        Terrace = 1,
        /// <summary>The coping on the terrace's retaining wall (a grind line).</summary>
        Ledge = 2,
        /// <summary>A parked car, nose downhill (solid; its roof is rideable).</summary>
        ParkedCar = 3,
        /// <summary>A parked van, nose downhill (solid; its roof is rideable).</summary>
        ParkedVan = 4,
        /// <summary>Three benches in a row on the sidewalk (one grind line).</summary>
        BenchRow = 5,
        /// <summary>A street lamp on the sidewalk (drawn only).</summary>
        Lamp = 6,
        /// <summary>Tables, parasols and planters on a terrace (drawn only).</summary>
        GardenSet = 7,
        /// <summary>A planter (drawn only).</summary>
        Planter = 8,
        /// <summary>The HOLLYPINE arch over a street at the gate (its posts are solid).</summary>
        Arch = 9,
        /// <summary>A WELCOME TO HOLLYPINE board beside a street at the gate (solid).</summary>
        WelcomeBoard = 10,
        /// <summary>The plaza's decorated tree (its trunk is solid).</summary>
        PlazaTree = 11,
        /// <summary>The plaza's bandstand (solid).</summary>
        Bandstand = 12,
        /// <summary>An inflatable snowman (drawn only).</summary>
        Snowman = 13,
        /// <summary>A lamp in a back lane (drawn only).</summary>
        BackLamp = 14,
        /// <summary>A snow ramp from a cross street up to the first shop's roof (rideable).</summary>
        RoofRamp = 15,

        // The back alleys' (TownAlley). Side: +1 against the alley's +x wall, -1 against its -x wall
        /// <summary>A dumpster (solid; its lid is ridden and springy). Ramp: with a snow kicker behind it.</summary>
        Dumpster = 16,
        /// <summary>A barrel with a fire in it (solid; its top throws a rider off).</summary>
        Barrel = 17,
        /// <summary>Wooden crates (solid; their tops are ridden).</summary>
        Crates = 18,
        /// <summary>A stack of pallets (solid; its top is ridden).</summary>
        Pallets = 19,
        /// <summary>A stack of old tyres (solid; its top is ridden and springy).</summary>
        Tyres = 20,
        /// <summary>Two bins (solid; their tops are ridden).</summary>
        Bins = 21,
        /// <summary>Cardboard boxes (drawn only).</summary>
        Boxes = 22,
        /// <summary>An old sofa by a fire (solid; its seat is ridden and springy).</summary>
        Sofa = 23,
        /// <summary>A snow plow parked for the night, nose downhill (solid; its load is ridden and springy).</summary>
        ParkedPlow = 24,
        /// <summary>A ramp of planks (rideable).</summary>
        PlankRamp = 25,
        /// <summary>A string of lights from wall to wall over the alley (drawn only).</summary>
        AlleyLights = 26,

        // At the crossings
        /// <summary>A traffic signal's post, its arm and its one head (drawn only; StreetSignalLamps lights it). Variant: which way in it is for (StreetSignalHead.Way).</summary>
        Signal = 27
    }

    /// <summary>One planned town item, in world metres. Long items run along z (down the street).</summary>
    public struct TownItem
    {
        /// <summary>What it is.</summary>
        public TownItemKind Kind;
        /// <summary>Its centre (world m).</summary>
        public double X, Z;
        /// <summary>Its size along z and across x (m).</summary>
        public double Length, Width;
        /// <summary>The street it belongs to (index k: centre x = Phase + 96 k).</summary>
        public int Street;
        /// <summary>+1 on the street's +x side, -1 on its -x side, 0 on the centre line or in the plaza.</summary>
        public int Side;
        /// <summary>Paint or look index: a car's paint (0-5), a shop's look (0-1023), a snowman's pose.</summary>
        public int Variant;
        /// <summary>The course cycle whose town it stands in.</summary>
        public int Cycle;
        /// <summary>A parked car or van with its snow drift behind it, a kicker up to the roof (only when the slot uphill is empty); in an alley, anything with a lip to take off from.</summary>
        public bool Ramp;
        /// <summary>
        /// Ledges only: the line group (RailLineLooks.GroupOf) of the block's long ledge this one is
        /// part of, or 0 for a ledge on its own; the long ledge's whole length (m); and whether the
        /// coping carries on over the gap to the next ledge down (TownLayout.Coping).
        /// </summary>
        public int RailGroup;
        public double RailLength;
        public bool RailOn;
        /// <summary>Roof ramps only: the frontage (m) of the shop whose eaves it meets.</summary>
        public double ShopLength;
    }

    /// <summary>A coin the town places: world x and z, and Lift metres above the ground (on top of Constants.Powerup.CoinLift).</summary>
    public struct TownCoin
    {
        /// <summary>World position (m).</summary>
        public double X, Z;
        /// <summary>Metres above the ground, on top of Constants.Powerup.CoinLift.</summary>
        public double Lift;
    }

    /// <summary>
    /// Hollypine, the ski town at the top of every course cycle (CourseSection.Town), as pure
    /// functions of the seed and the world position (no engine). Streets run straight down the fall
    /// line every StreetSpacing metres across x; each is mirrored about its centre line: two lanes,
    /// parked cars in the snowbanks, a kerb, a sidewalk with benches and lamps, a retaining wall
    /// with a coping ledge, a raised garden terrace and a row of shops; open back lanes lie between
    /// the rows, dressed by TownAlley. Blocks are BlockLength long with a cross street above each, which has a
    /// road across all the streets, traffic signals and painted walks (TownStreetPlan); block
    /// PlazaBlock is the plaza. v is the distance down from the town's start and d the distance
    /// across from a street's centre line. Seeded from salts 180-189 (190-199 kept for the town).
    /// </summary>
    public static class TownLayout
    {
        // ---- Salts (180-199 are the town's) -----------------------------------------------
        public const int SaltPhase = 180;
        public const int SaltShopWidth = 181;
        public const int SaltCarOn = 182;
        public const int SaltCarKind = 183;
        public const int SaltPaint = 184;
        public const int SaltBenchOn = 185;
        public const int SaltShopLook = 186;
        public const int SaltGarden = 187;
        public const int SaltCoins = 188;
        public const int SaltLot = 189;

        // ---- Along z (v, metres from the town's start) ---------------------------------------
        /// <summary>Where the gate ends and the first cross street begins.</summary>
        public const double GateEnd = 150;
        public const double CrossWidth = 27;
        public const double BlockLength = 141;
        public const double BlockPitch = BlockLength + CrossWidth;   // 168
        public const double FirstBlock = GateEnd + CrossWidth;       // 177
        /// <summary>Full blocks 0-4 (177 to 990); block 5 is the short last one, 1017 to 1100.</summary>
        public const int FullBlocks = 5;
        public const double LastBlockEnd = 1100;
        /// <summary>Where the lanes run out (50 m before the glacier's ice).</summary>
        public const double RoadEnd = 1150;
        public const int PlazaBlock = 2;                             // 513..654
        public const double ArchV = 90;
        public const double WelcomeV = 20;

        // ---- Down a cross street (metres below its top) ------------------------------------------
        /// <summary>One cross street above every block.</summary>
        public const int Crossings = FullBlocks + 1;
        /// <summary>Where a car on its way down waits with its nose, and one on its way up.</summary>
        public const double StopDown = 1.0, StopUp = 13.2;
        /// <summary>The road across: its two lanes, and the middle of the one for cars bound for +x and for -x (they keep to the right, as on the hill).</summary>
        public const double CrossRoadFrom = 2.5, CrossRoadTo = 9.5, CrossLanePlusX = 4.25, CrossLaneMinusX = 7.75;
        /// <summary>The signal posts stand on the furniture line, above the road and below it.</summary>
        public const double SignalAbove = 1.6, SignalBelow = 10.0;
        /// <summary>The painted walk over the hill street.</summary>
        public const double CrosswalkFrom = 10.2, CrosswalkTo = 12.4;

        // ---- Across x (d, metres from a street's centre line) --------------------------------
        public const double StreetSpacing = 96;
        public const double LaneOuter = 3.5;
        public const double LaneCentre = 1.75;
        public const double ParkingOuter = 7.0;
        public const double ParkingCentre = 5.25;
        public const double KerbOuter = 7.2;
        public const double SidewalkOuter = 11.2;
        /// <summary>The line the benches and lamps stand on.</summary>
        public const double FurnitureD = 7.95;
        public const double WallOuter = 11.7;
        /// <summary>The coping ledge's centre line.</summary>
        public const double LedgeD = 11.45;
        public const double TerraceOuter = 17.7;
        /// <summary>Shops are 14 m deep; the back lanes lie beyond, to the half spacing (48).</summary>
        public const double ShopOuter = 31.7;
        /// <summary>From here out to SidewalkOuter the sidewalk is always clear of furniture.</summary>
        public const double SidewalkClear = 8.7;

        // ---- Heights (m above the street) ---------------------------------------------------
        public const double TerraceHeight = 1.0;
        public const double LedgeHeight = 1.35;
        public const double BenchHeight = 0.48;

        // ---- Items ---------------------------------------------------------------------------
        public const double CarSlot = 6.5;
        public const double CarChance = 0.25;
        public const double VanShare = 0.25;
        public const int Paints = 6;
        public const double CarLength = 4.4, CarWidth = 1.8, VanLength = 5.0, VanWidth = 2.0;
        /// <summary>A ramp car's drift: this long behind its rear (m), rising to the lip.</summary>
        public const double DriftLength = 2.7;
        /// <summary>The drift's width (m), centred on the parking line: d 3.55 to 6.95.</summary>
        public const double DriftWidth = 3.4;
        public const double BaySpacing = 24;
        public const double BenchChance = 0.6;
        public const double BenchLength = 3.6;
        public const double BenchGap = 0.6;
        public const int BenchesPerRow = 3;
        public const double BenchRowLength = BenchesPerRow * BenchLength + (BenchesPerRow - 1) * BenchGap;   // 12
        public const double BenchWidth = 0.9;
        public const double MinFrontage = 12, MaxFrontage = 20;
        /// <summary>The gate and steps at the downhill end of each terrace: the ledge stops this short.</summary>
        public const double LedgeGap = 2.0;
        /// <summary>A long ledge takes in as many of a block's first shops as fit in this (m): it comes out some 75 to 118 m long.</summary>
        public const double LongLedgeMost = 120;
        /// <summary>Parked cars keep this far inside a block's ends.</summary>
        public const double BlockInset = 3.0;
        public const double GardenChance = 0.7;
        /// <summary>Back-lane lamps stand this far beside the lane's centre, every BackLampSpacing.</summary>
        public const double BackLampOffset = 8, BackLampSpacing = 36;
        public const double PlazaTreeClear = 5, BandstandClear = 6;

        // ---- The snow ramps up to the shop roofs ------------------------------------------------
        /// <summary>
        /// A roof ramp's run down the street, its deck's width and how far each side flares out under the
        /// lip (m). It starts 13 m into the cross street, below the road across, which stays open.
        /// </summary>
        public const double RoofRampLength = 14.6, RoofRampWidth = 7, RoofRampFlare = 3;
        /// <summary>The shops' roofs reach this far past their walls along the street (m): where the ramp's lip is.</summary>
        public const double ShopEave = 0.35;
        /// <summary>A block's shops start this far inside it (m).</summary>
        public const double ShopInset = 1.0;

        // ---- Coins ---------------------------------------------------------------------------
        public const int TrailCoins = 8;
        public const double TrailSpacing = 10, TrailFrom = 20;
        /// <summary>Share of the full blocks whose back lane has a coin trail.</summary>
        public const double TrailChance = 0.5;
        public const int BenchCoins = 4;
        public const double BenchCoinChance = 1.0 / 3.0;
        public const double BenchCoinLift = 1.0;

        // ---- Station lot (the gondola's bottom terminal) --------------------------------------
        public const double LotFromV = 30, LotToV = 110, LotHalfX = 14;

        /// <summary>A rider is put down no nearer than this to anything standing in a back lane (m).</summary>
        public const double AlleyClear = 0.6;

        // How far past a rect's x the plan of a street can place items (snowmen 15.6 m past the back lane's centre)
        private const double PlanReach = 70;

        /// <summary>True when z is in a town's built span [start, start + RoadEnd); cycle and v (m from the town's start). False (cycle -1, v 0) on the mountain.</summary>
        public static bool TryGetTown(double z, out int cycle, out double v)
        {
            cycle = -1;
            v = 0;
            if (z < CourseMap.HighCountryZ) return false;
            cycle = CourseMap.CycleOf(z);
            v = z - TownStart(cycle);
            return v >= 0 && v < RoadEnd;
        }

        /// <summary>World z where a cycle's town begins (CourseMap.SectionStart(Town, cycle)).</summary>
        public static double TownStart(int cycle)
        {
            return CourseMap.SectionStart(CourseSection.Town, cycle);
        }

        /// <summary>x of street 0's centre line in a cycle's town, in [0, StreetSpacing).</summary>
        public static double Phase(int seed, int cycle)
        {
            return TerrainFeatures.U01(seed, cycle, 0, SaltPhase) * StreetSpacing;
        }

        public static double StreetCentreX(int seed, int cycle, int street)
        {
            return Phase(seed, cycle) + street * StreetSpacing;
        }

        public static int NearestStreet(int seed, int cycle, double x)
        {
            return (int)Math.Floor((x - Phase(seed, cycle)) / StreetSpacing + 0.5);
        }

        /// <summary>Lane centre x: lane +1 is the downhill lane (+x side of the centre line), -1 the uphill lane.</summary>
        public static double LaneCentreX(int seed, int cycle, int street, int lane)
        {
            return StreetCentreX(seed, cycle, street) + lane * LaneCentre;
        }

        /// <summary>The block v is in (0 to FullBlocks, FullBlocks being the short last one) with its [start, end) in v, or -1 in the gate, a cross street or the tail.</summary>
        public static int BlockOf(double v, out double start, out double end)
        {
            start = end = 0;
            if (v < FirstBlock || v >= LastBlockEnd) return -1;
            int b = (int)Math.Floor((v - FirstBlock) / BlockPitch);
            if (b >= FullBlocks)
            {
                start = FirstBlock + FullBlocks * BlockPitch;
                end = LastBlockEnd;
                return FullBlocks;
            }
            start = FirstBlock + b * BlockPitch;
            end = start + BlockLength;
            return v < end ? b : -1;
        }

        /// <summary>The strip at (x, z), its street and side (+1 on the +x side of the centre line).</summary>
        public static TownStrip StripAt(int seed, double x, double z, out int street, out int side)
        {
            street = 0;
            side = 0;
            if (!TryGetTown(z, out int cycle, out double v)) return TownStrip.Outside;
            street = NearestStreet(seed, cycle, x);
            double dx = x - StreetCentreX(seed, cycle, street);
            side = dx >= 0 ? 1 : -1;
            return StripOf(v, Math.Abs(dx));
        }

        // The strip at v down the town and d across from a street's centre line
        private static TownStrip StripOf(double v, double d)
        {
            if (d < LaneOuter) return TownStrip.Lane;

            int block = BlockOf(v, out _, out _);
            if (block < 0)
            {
                if (v < GateEnd) return d < KerbOuter ? TownStrip.Parking : TownStrip.Gate;
                if (v >= LastBlockEnd) return TownStrip.Tail;
                return TownStrip.CrossStreet;
            }
            if (d < ParkingOuter) return TownStrip.Parking;
            if (d < KerbOuter) return TownStrip.Kerb;
            if (d < SidewalkOuter) return TownStrip.Sidewalk;
            if (block == PlazaBlock) return TownStrip.Plaza;
            if (d < WallOuter) return TownStrip.Wall;
            if (d < TerraceOuter) return TownStrip.Terrace;
            if (d < ShopOuter) return TownStrip.Shop;
            return TownStrip.BackLane;
        }

        /// <summary>
        /// True everywhere in a town's built span when s.Enabled and s.Sections: the town dresses
        /// itself, so trees, rocks, kickers, rails, props and coins keep off. O(1) outside a town.
        /// Part of TerrainFeatures.IsReserved; never calls back into it.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (s == null || !s.Enabled || !s.Sections) return false;
            return TryGetTown(z, out _, out _);
        }

        /// <summary>
        /// True where no pickup may go (PowerupSpawner): wherever a built town is not open ground
        /// (IsOpenGround): a lane, a shop, a terrace or its wall, a parked car with its drift, the
        /// sidewalk furniture, and the solid things at the gate and in the plaza; and the roads across.
        /// </summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!IsReserved(seed, s, x, z)) return false;
            return !IsOpenGround(seed, x, z) || InCrossRoad(z, 0.5);
        }

        /// <summary>
        /// True on a road across the town, or within margin m of it up or down the hill. Not part of
        /// IsOpenGround: NearestSafeX looks along the slope only, and such a road runs right across.
        /// Whoever puts a rider down asks this as well (OpenSnow) and goes on to another row.
        /// </summary>
        public static bool InCrossRoad(double z, double margin)
        {
            if (!TryGetTown(z, out _, out double v)) return false;
            int i = (int)Math.Floor((v - GateEnd + margin) / BlockPitch);
            if (i < 0 || i >= Crossings) return false;
            double down = v - CrossingV(i);
            return down > CrossRoadFrom - margin && down < CrossRoadTo + margin;
        }

        /// <summary>Where cross street i (0 to Crossings - 1) begins, in v: above block i.</summary>
        public static double CrossingV(int i) => GateEnd + i * BlockPitch;

        // By a signal's post, at v in a cross street and d across from the street's centre
        private static bool AtSignalPost(double v, double d)
        {
            if (Math.Abs(d - FurnitureD) >= 0.6) return false;
            double down = v - CrossingV((int)Math.Floor((v - GateEnd) / BlockPitch));
            return Math.Abs(down - SignalAbove) < 0.6 || Math.Abs(down - SignalBelow) < 0.6;
        }

        /// <summary>
        /// True on ground a rider may be put down on (a crash's get-up, a relocation): back lanes
        /// clear of what stands in them, cross streets off the lanes, the plaza clear of its tree and
        /// bandstand, the gate off the road and clear of its arch posts and boards, the tail, the kerbs,
        /// sidewalk cells clear of furniture and empty parking slots; true outside a town. Never a traffic
        /// lane.
        /// </summary>
        public static bool IsOpenGround(int seed, double x, double z)
        {
            if (!TryGetTown(z, out int cycle, out double v)) return true;
            int k = NearestStreet(seed, cycle, x);
            double cx = StreetCentreX(seed, cycle, k);
            double dx = x - cx;
            int side = dx >= 0 ? 1 : -1;
            double d = Math.Abs(dx);

            switch (StripOf(v, d))
            {
                case TownStrip.Lane:
                case TownStrip.Wall:
                case TownStrip.Terrace:
                case TownStrip.Shop:
                    return false;

                case TownStrip.Kerb:
                case TownStrip.Tail:
                    return true;

                case TownStrip.BackLane:
                    return !TownAlley.Blocks(seed, x, z, AlleyClear);

                case TownStrip.CrossStreet:
                    return !OnRoofRamp(cycle, k, side, v, d, 0.5) && !AtSignalPost(v, d);

                case TownStrip.Parking:
                    return v < GateEnd || !ParkedAt(seed, cycle, k, side, v);

                case TownStrip.Sidewalk:
                    return d >= SidewalkClear || !FurnitureAt(seed, cycle, k, side, v);

                case TownStrip.Gate:
                    if (Math.Abs(v - ArchV) < 1.5 && Math.Abs(d - KerbOuter) < 1.2) return false;
                    if (Math.Abs(v - WelcomeV) < 1.2 && Math.Abs(d - FurnitureD) < 3.0) return false;
                    return true;

                case TownStrip.Plaza:
                {
                    // The tree stands in the back lane on the street's +x side; its neighbour's from the -x side
                    BlockOf(v, out double b0, out _);
                    double px = cx + side * StreetSpacing * 0.5;
                    double pz = b0 + BlockLength * 0.5;
                    double tx = x - px, tz = v - pz, bz = v - (pz + 30);
                    if (tx * tx + tz * tz < PlazaTreeClear * PlazaTreeClear) return false;
                    if (tx * tx + bz * bz < BandstandClear * BandstandClear) return false;
                    return true;
                }

                default:
                    return true;
            }
        }

        /// <summary>
        /// The side of a street with a snow ramp up to the roofs at the top of a block (+1 or -1), or 0 for
        /// none (the plaza has no shops). The same side all the way to the plaza and the other below it, so
        /// that a rider coming off a block's last roof is in line with the next ramp; at the top and under
        /// the plaza, where the way onto it is open, it is the side without the long ledge.
        /// </summary>
        public static int RoofRampSide(int cycle, int street, int block)
        {
            if (block < 0 || block > FullBlocks || block == PlazaBlock) return 0;
            return -LongLedgeSide(cycle, street, block < PlazaBlock ? 0 : PlazaBlock + 1);
        }

        // On a roof ramp or within margin of it, at v in a cross street and d across from the street's centre
        private static bool OnRoofRamp(int cycle, int k, int side, double v, double d, double margin)
        {
            int below = (int)Math.Floor((v - GateEnd) / BlockPitch);      // the block under this cross street
            if (RoofRampSide(cycle, k, below) != side) return false;
            double lip = FirstBlock + below * BlockPitch + ShopInset - ShopEave;
            if (v < lip - RoofRampLength - margin) return false;
            return Math.Abs(d - (TerraceOuter + ShopOuter) * 0.5) < RoofRampWidth * 0.5 + RoofRampFlare + margin;
        }

        /// <summary>True within margin m of a traffic lane (|d| &lt; LaneOuter + margin) at v &lt; RoadEnd.</summary>
        public static bool InTrafficLane(int seed, double x, double z, double margin)
        {
            if (!TryGetTown(z, out int cycle, out _)) return false;
            int k = NearestStreet(seed, cycle, x);
            return Math.Abs(x - StreetCentreX(seed, cycle, k)) < LaneOuter + margin;
        }

        // Across a street, the lines worth trying for a rider's safe ground: just off the lanes, the
        // parking line, the kerb, the sidewalk clear of furniture and its middle, the back lane's
        // near edge, the open middle's edge, its centre and the same on its far side
        private static readonly double[] SafeLines =
        {
            4.0, ParkingCentre, 7.1, SidewalkClear + 0.1, 10.2, ShopOuter + 0.8, StreetSpacing * 0.5 - TownAlley.ClearHalf,
            StreetSpacing * 0.5, StreetSpacing * 0.5 + TownAlley.ClearHalf, StreetSpacing - ShopOuter - 0.8
        };

        /// <summary>
        /// The x nearest x where a rider may be put down at z (IsOpenGround): x itself when it is
        /// open, else the nearest open line beside it, usually the kerb or the sidewalk (a 3-8 m
        /// hop from a lane) or a back lane behind a shop; x itself outside a town.
        /// </summary>
        public static double NearestSafeX(int seed, double x, double z)
        {
            if (!TryGetTown(z, out int cycle, out double v)) return x;
            if (IsOpenGround(seed, x, z)) return x;

            int k = NearestStreet(seed, cycle, x);
            double best = double.NaN;
            double bestDistance = double.MaxValue;
            for (int street = k - 1; street <= k + 1; street++)
            {
                double cx = StreetCentreX(seed, cycle, street);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < SafeLines.Length; i++)
                    {
                        double candidate = cx + side * SafeLines[i];
                        double distance = Math.Abs(candidate - x);
                        if (distance >= bestDistance) continue;
                        if (!IsOpenGround(seed, candidate, z)) continue;
                        best = candidate;
                        bestDistance = distance;
                    }
                }
            }

            // Never in practice: the back lanes' centres are open everywhere but at a plaza tree
            return double.IsNaN(best) ? BackLaneCentreX(seed, cycle, x) + 6.0 : best;
        }

        // The centre of the back lane nearest x
        private static double BackLaneCentreX(int seed, int cycle, double x)
        {
            double phase = Phase(seed, cycle);
            return phase + (Math.Floor((x - phase) / StreetSpacing) + 0.5) * StreetSpacing;
        }

        /// <summary>How packed the snow is for GroundTint, 0 to 1: lanes, parking, kerbs, sidewalks and cross streets 1; plaza and gate 0.6; else (back lanes, under shops and terraces, the tail, outside a town) 0.</summary>
        public static double Packed(int seed, double x, double z)
        {
            switch (StripAt(seed, x, z, out _, out _))
            {
                case TownStrip.Lane:
                case TownStrip.Parking:
                case TownStrip.Kerb:
                case TownStrip.Sidewalk:
                case TownStrip.CrossStreet:
                    return 1;
                case TownStrip.Plaza:
                case TownStrip.Gate:
                    return 0.6;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// The station lot the gondola's bottom terminal may use in a cycle's town: the back lane
        /// nearest nearX, v LotFromV to LotToV (in the gate, where no shops stand), half size
        /// LotHalfX x 40 (world centre and half sizes in m). The town plans nothing there. False
        /// (all zero) for a cycle before the first.
        /// </summary>
        public static bool TryGetStationLot(int seed, int cycle, double nearX, out double centreX, out double centreZ, out double halfX, out double halfZ)
        {
            if (cycle < 0)
            {
                centreX = centreZ = halfX = halfZ = 0;
                return false;
            }
            centreX = BackLaneCentreX(seed, cycle, nearX);
            centreZ = TownStart(cycle) + (LotFromV + LotToV) * 0.5;
            halfX = LotHalfX;
            halfZ = (LotToV - LotFromV) * 0.5;
            return true;
        }

        #region Items

        /// <summary>Every item whose centre lies in [minX, maxX) x [minZ, maxZ), appended in a fixed order.</summary>
        public static void ItemsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TownItem> output)
        {
            if (maxZ <= CourseMap.HighCountryZ || output == null) return;
            int c0 = Math.Max(0, CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)));
            int c1 = CourseMap.CycleOf(maxZ);
            for (int c = c0; c <= c1; c++)
            {
                double start = TownStart(c);
                if (start + RoadEnd <= minZ || start >= maxZ) continue;
                double phase = Phase(seed, c);
                int k0 = (int)Math.Floor((minX - phase - PlanReach) / StreetSpacing);
                int k1 = (int)Math.Ceiling((maxX - phase + PlanReach) / StreetSpacing);
                for (int k = k0; k <= k1; k++)
                {
                    PlanStreet(seed, c, k, start, phase + k * StreetSpacing, minX, minZ, maxX, maxZ, output);
                }
            }
        }

        private static void Add(List<TownItem> output, in TownItem item, double minX, double minZ, double maxX, double maxZ)
        {
            if (item.X >= minX && item.X < maxX && item.Z >= minZ && item.Z < maxZ) output.Add(item);
        }

        // The key a block side's dice are rolled with
        internal static int SideKey(int cycle, int street, int block, int side)
        {
            return unchecked(street * 64 + cycle * 7919 + block * 2 + (side > 0 ? 1 : 0));
        }

        // A block's [start, end) in v
        internal static void BlockSpan(int b, out double b0, out double b1)
        {
            b0 = FirstBlock + b * BlockPitch;
            b1 = b < FullBlocks ? b0 + BlockLength : LastBlockEnd;
        }

        private static int Slots(double b0, double b1)
        {
            return (int)Math.Floor((b1 - b0 - 2 * BlockInset) / CarSlot);
        }

        private static bool CarOn(int seed, int key, int slot)
        {
            return TerrainFeatures.U01(seed, key, slot, SaltCarOn) < CarChance;
        }

        // A slot's parked car's centre v
        private static double CarV(double b0, int slot)
        {
            return b0 + BlockInset + (slot + 0.5) * CarSlot;
        }

        /// <summary>True when the parking strip at v on this street side has a car, a van or a ramp car's drift.</summary>
        private static bool ParkedAt(int seed, int cycle, int k, int side, double v)
        {
            int b = BlockOf(v, out double b0, out double b1);
            if (b < 0) return false;
            int key = SideKey(cycle, k, b, side);
            int slots = Slots(b0, b1);
            int slot = (int)Math.Floor((v - b0 - BlockInset) / CarSlot);

            // This slot's car, or the drift of the next slot's
            for (int i = slot; i <= slot + 1; i++)
            {
                if (i < 0 || i >= slots || !CarOn(seed, key, i)) continue;
                bool van = TerrainFeatures.U01(seed, key, i, SaltCarKind) < VanShare;
                double half = (van ? VanLength : CarLength) * 0.5;
                double centre = CarV(b0, i);
                bool ramp = i == 0 || !CarOn(seed, key, i - 1);
                double from = centre - half - (ramp ? DriftLength : 0) - 0.5;
                if (v >= from && v <= centre + half + 0.5) return true;
            }
            return false;
        }

        /// <summary>True when a lamp or a bench row on the sidewalk's furniture line covers v.</summary>
        private static bool FurnitureAt(int seed, int cycle, int k, int side, double v)
        {
            int b = BlockOf(v, out double b0, out double b1);
            if (b < 0) return false;
            int bays = (int)Math.Floor((b1 - b0) / BaySpacing);
            int bay = (int)Math.Floor((v - b0) / BaySpacing);
            if (bay < 0 || bay >= bays) return false;
            double bz = b0 + bay * BaySpacing;
            if (Math.Abs(v - (bz + 1.0)) < 0.8) return true;
            int key = SideKey(cycle, k, b, side);
            return TerrainFeatures.U01(seed, key, bay, SaltBenchOn) < BenchChance
                && v >= bz + 3 - 0.6 && v < bz + 3 + BenchRowLength + 0.6;
        }

        private static void PlanStreet(int seed, int c, int k, double start, double cx, double minX, double minZ, double maxX, double maxZ, List<TownItem> output)
        {
            // The gate: an arch over the street and a welcome board each side
            Add(output, new TownItem { Kind = TownItemKind.Arch, X = cx, Z = start + ArchV, Length = 0.6, Width = 2 * KerbOuter, Street = k, Cycle = c }, minX, minZ, maxX, maxZ);
            for (int side = -1; side <= 1; side += 2)
            {
                Add(output, new TownItem { Kind = TownItemKind.WelcomeBoard, X = cx + side * FurnitureD, Z = start + WelcomeV, Length = 0.3, Width = 4.8, Street = k, Side = side, Cycle = c }, minX, minZ, maxX, maxZ);
            }

            // The signals: four posts to a crossing, a head each
            for (int i = 0; i < Crossings; i++)
            {
                for (int way = 0; way < StreetSignalHead.Count; way++)
                {
                    StreetSignalHead.Post(way, out int side, out bool below);
                    Add(output, new TownItem { Kind = TownItemKind.Signal, X = cx + side * FurnitureD, Z = start + CrossingV(i) + (below ? SignalBelow : SignalAbove), Length = 0.3, Width = 0.3, Street = k, Side = side, Cycle = c, Variant = way }, minX, minZ, maxX, maxZ);
                }
            }

            for (int b = 0; b <= FullBlocks; b++)
            {
                BlockSpan(b, out double b0, out double b1);
                double z0 = start + b0, z1 = start + b1;
                if (z1 < minZ - 20 || z0 > maxZ + 20) continue;

                for (int side = -1; side <= 1; side += 2)
                {
                    int key = SideKey(c, k, b, side);

                    // Parked cars, nose downhill, in CarSlot slots; a car whose slot uphill is empty has its drift
                    int slots = Slots(b0, b1);
                    for (int i = 0; i < slots; i++)
                    {
                        if (!CarOn(seed, key, i)) continue;
                        bool van = TerrainFeatures.U01(seed, key, i, SaltCarKind) < VanShare;
                        Add(output, new TownItem
                        {
                            Kind = van ? TownItemKind.ParkedVan : TownItemKind.ParkedCar,
                            X = cx + side * ParkingCentre,
                            Z = start + CarV(b0, i),
                            Length = van ? VanLength : CarLength,
                            Width = van ? VanWidth : CarWidth,
                            Street = k,
                            Side = side,
                            Cycle = c,
                            Variant = Math.Min(Paints - 1, (int)(TerrainFeatures.U01(seed, key, i, SaltPaint) * Paints)),
                            Ramp = i == 0 || !CarOn(seed, key, i - 1)
                        }, minX, minZ, maxX, maxZ);
                    }

                    // Sidewalk bays: a lamp at each bay's top, a bench row in most
                    int bays = (int)Math.Floor((b1 - b0) / BaySpacing);
                    for (int i = 0; i < bays; i++)
                    {
                        double bz = z0 + i * BaySpacing;
                        Add(output, new TownItem { Kind = TownItemKind.Lamp, X = cx + side * FurnitureD, Z = bz + 1.0, Length = 0.3, Width = 0.3, Street = k, Side = side, Cycle = c }, minX, minZ, maxX, maxZ);
                        if (TerrainFeatures.U01(seed, key, i, SaltBenchOn) < BenchChance)
                        {
                            Add(output, new TownItem { Kind = TownItemKind.BenchRow, X = cx + side * FurnitureD, Z = bz + 3 + BenchRowLength * 0.5, Length = BenchRowLength, Width = BenchWidth, Street = k, Side = side, Cycle = c }, minX, minZ, maxX, maxZ);
                        }
                    }

                    if (b == PlazaBlock)
                    {
                        // The plaza: the tree in the back lane on the street's +x side, its bandstand, benches and snowmen
                        if (side > 0)
                        {
                            double px = cx + StreetSpacing * 0.5;
                            double pz = z0 + BlockLength * 0.5;
                            Add(output, new TownItem { Kind = TownItemKind.PlazaTree, X = px, Z = pz, Length = 7, Width = 7, Street = k, Cycle = c }, minX, minZ, maxX, maxZ);
                            Add(output, new TownItem { Kind = TownItemKind.Bandstand, X = px, Z = pz + 30, Length = 9, Width = 9, Street = k, Cycle = c }, minX, minZ, maxX, maxZ);
                            for (int j = 0; j < 4; j++)
                            {
                                double a = j * Math.PI * 0.5 + Math.PI * 0.25;
                                Add(output, new TownItem { Kind = TownItemKind.BenchRow, X = px + 12 * Math.Cos(a), Z = pz + 12 * Math.Sin(a), Length = BenchRowLength, Width = BenchWidth, Street = k, Side = 0, Cycle = c }, minX, minZ, maxX, maxZ);
                                Add(output, new TownItem { Kind = TownItemKind.Snowman, X = px + 22 * Math.Cos(a), Z = pz - 20 + 6 * j, Length = 1.4, Width = 1.4, Street = k, Cycle = c, Variant = j }, minX, minZ, maxX, maxZ);
                            }
                        }
                        continue;
                    }

                    // Shops, frontages MinFrontage to MaxFrontage, contiguous; the last takes what is left
                    double s0 = b0 + ShopInset;
                    int n = 0;

                    // On one side, a snow ramp from the cross street above up to the first shop's roof
                    if (side == RoofRampSide(c, k, b))
                    {
                        double lip = start + s0 - ShopEave;
                        Add(output, new TownItem { Kind = TownItemKind.RoofRamp, X = cx + side * (TerraceOuter + ShopOuter) * 0.5, Z = lip - RoofRampLength * 0.5, Length = RoofRampLength, Width = RoofRampWidth, Street = k, Side = side, Cycle = c, ShopLength = FrontageEnd(seed, key, 0, s0, b1 - 1) - s0 }, minX, minZ, maxX, maxZ);
                    }

                    // One side of the street, turn about, has its first shops' ledges joined into one
                    // long rail, as many whole shops as fit in LongLedgeMost
                    bool joined = side == LongLedgeSide(c, k, b);
                    double railEnd = joined ? s0 : 0;
                    for (int j = 0; joined; j++)
                    {
                        double next = FrontageEnd(seed, key, j, railEnd, b1 - 1);
                        if (next > s0 + LongLedgeMost || railEnd >= b1 - 1 - 1e-9) break;
                        railEnd = next;
                    }
                    double railLength = joined ? railEnd - s0 - LedgeGap : 0;
                    int railGroup = joined ? RailLineLooks.GroupOf(cx + side * LedgeD, start + s0) : 0;
                    while (s0 < b1 - 1 - 1e-9)
                    {
                        double s1 = FrontageEnd(seed, key, n, s0, b1 - 1);
                        bool inRail = joined && s1 <= railEnd + 1e-9;
                        double mid = start + (s0 + s1) * 0.5, len = s1 - s0;
                        int look = (int)(TerrainFeatures.U01(seed, key, n, SaltShopLook) * 1024);
                        Add(output, new TownItem { Kind = TownItemKind.Shop, X = cx + side * (TerraceOuter + ShopOuter) * 0.5, Z = mid, Length = len, Width = ShopOuter - TerraceOuter, Street = k, Side = side, Cycle = c, Variant = look }, minX, minZ, maxX, maxZ);
                        Add(output, new TownItem { Kind = TownItemKind.Terrace, X = cx + side * (WallOuter + TerraceOuter) * 0.5, Z = mid, Length = len, Width = TerraceOuter - WallOuter, Street = k, Side = side, Cycle = c, Variant = look }, minX, minZ, maxX, maxZ);
                        Add(output, new TownItem { Kind = TownItemKind.Ledge, X = cx + side * LedgeD, Z = mid - LedgeGap * 0.5, Length = len - LedgeGap, Width = WallOuter - SidewalkOuter, Street = k, Side = side, Cycle = c, RailGroup = inRail ? railGroup : 0, RailLength = inRail ? railLength : 0, RailOn = inRail && s1 < railEnd - 1e-9 }, minX, minZ, maxX, maxZ);
                        if (TerrainFeatures.U01(seed, key, n, SaltGarden) < GardenChance)
                        {
                            Add(output, new TownItem { Kind = TownItemKind.GardenSet, X = cx + side * (WallOuter + TerraceOuter) * 0.5, Z = mid, Length = len - 3, Width = 4, Street = k, Side = side, Cycle = c, Variant = look }, minX, minZ, maxX, maxZ);
                        }
                        s0 = s1;
                        n++;
                    }

                    // Back-lane lamps every BackLampSpacing, beside the lane's centre (planned from the +x side)
                    if (side > 0)
                    {
                        for (double bz = z0 + 9; bz < z1; bz += BackLampSpacing)
                        {
                            Add(output, new TownItem { Kind = TownItemKind.BackLamp, X = cx + StreetSpacing * 0.5 + BackLampOffset, Z = bz, Length = 0.3, Width = 0.3, Street = k, Cycle = c }, minX, minZ, maxX, maxZ);
                        }

                        // And all that stands in the lane, or hangs over it
                        TownAlley.PlanBlock(seed, c, k, b, cx + StreetSpacing * 0.5, minX, minZ, maxX, maxZ, output);
                    }
                }
            }
        }

        // Where the frontage that starts at s0 ends: its hashed width on, or at end when what would be left is too narrow for a shop
        private static double FrontageEnd(int seed, int key, int n, double s0, double end)
        {
            double s1 = s0 + MinFrontage + (MaxFrontage - MinFrontage) * TerrainFeatures.U01(seed, key, n, SaltShopWidth);
            return end - s1 < MinFrontage ? end : s1;
        }

        /// <summary>The side of a street whose ledges are joined into a long rail in this block: the other side from the block above and from the next street's.</summary>
        public static int LongLedgeSide(int cycle, int street, int block)
        {
            return ((cycle + street + block) & 1) == 0 ? 1 : -1;
        }

        /// <summary>
        /// A ledge as its coping is drawn and ridden: in a long ledge it reaches over the gap to the
        /// next one's start (RailOn), anywhere else it is the ledge itself.
        /// </summary>
        public static TownItem Coping(in TownItem ledge)
        {
            TownItem coping = ledge;
            if (!ledge.RailOn) return coping;
            coping.Z += LedgeGap * 0.5;
            coping.Length += LedgeGap;
            return coping;
        }

        /// <summary>
        /// The town's coins whose spot lies in [minX, maxX) x [minZ, maxZ), in a fixed order:
        /// TrailCoins-coin trails down the centre of the back lanes of about half the blocks
        /// (TrailSpacing apart from the block's start + TrailFrom; none in the plaza), and
        /// BenchCoins over a third of the bench rows beside the streets (BenchCoinLift up).
        /// </summary>
        public static void CoinsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TownCoin> output)
        {
            if (maxZ <= CourseMap.HighCountryZ || output == null) return;
            int c0 = Math.Max(0, CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)));
            int c1 = CourseMap.CycleOf(maxZ);
            for (int c = c0; c <= c1; c++)
            {
                double start = TownStart(c);
                if (start + RoadEnd <= minZ || start >= maxZ) continue;
                double phase = Phase(seed, c);
                int k0 = (int)Math.Floor((minX - phase - StreetSpacing) / StreetSpacing);
                int k1 = (int)Math.Ceiling((maxX - phase + StreetSpacing) / StreetSpacing);
                for (int k = k0; k <= k1; k++)
                {
                    double cx = phase + k * StreetSpacing;
                    for (int b = 0; b <= FullBlocks; b++)
                    {
                        BlockSpan(b, out double b0, out double b1);
                        if (start + b1 < minZ || start + b0 >= maxZ) continue;

                        // A trail down the back lane on the street's +x side
                        if (b < FullBlocks && b != PlazaBlock && TerrainFeatures.U01(seed, SideKey(c, k, b, 1), 0, SaltCoins) < TrailChance)
                        {
                            for (int i = 0; i < TrailCoins; i++)
                            {
                                AddCoin(output, cx + StreetSpacing * 0.5, start + b0 + TrailFrom + i * TrailSpacing, 0, minX, minZ, maxX, maxZ);
                            }
                        }

                        // Over a third of the bench rows on both sides
                        int bays = (int)Math.Floor((b1 - b0) / BaySpacing);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            int key = SideKey(c, k, b, side);
                            for (int i = 0; i < bays; i++)
                            {
                                if (TerrainFeatures.U01(seed, key, i, SaltBenchOn) >= BenchChance) continue;
                                if (TerrainFeatures.U01(seed, key, i, SaltCoins) >= BenchCoinChance) continue;
                                double rowStart = start + b0 + i * BaySpacing + 3;
                                for (int j = 0; j < BenchCoins; j++)
                                {
                                    AddCoin(output, cx + side * FurnitureD, rowStart + 1.5 + j * 3.0, BenchCoinLift, minX, minZ, maxX, maxZ);
                                }
                            }
                        }
                    }
                }
            }
        }

        private static void AddCoin(List<TownCoin> output, double x, double z, double lift, double minX, double minZ, double maxX, double maxZ)
        {
            if (x >= minX && x < maxX && z >= minZ && z < maxZ) output.Add(new TownCoin { X = x, Z = z, Lift = lift });
        }

        #endregion
    }
}
