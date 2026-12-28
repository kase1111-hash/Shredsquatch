using System;
using System.Collections.Generic;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>What a solid of the Alpine Lodge is.</summary>
    public enum LodgeSolidKind
    {
        /// <summary>The rooms either side of the lobby.</summary>
        FrontRooms,
        /// <summary>A row of shops with a roof nobody rides.</summary>
        Shops,
        /// <summary>Rooms or shops whose roof is a line to ride.</summary>
        RoofLine,
        /// <summary>From the floor up to a roof line.</summary>
        RampUp,
        /// <summary>From a roof line back to the floor.</summary>
        RampDown,
        /// <summary>The dip of a roof gap, and the bank out of it on to the next roof.</summary>
        GapFloor,
        GapBank,
        /// <summary>A two-storey block of guest rooms.</summary>
        Cabins,
        /// <summary>The raised porch in front of one.</summary>
        Porch,
        /// <summary>A side of a shop to ride through.</summary>
        ShopSide,
        /// <summary>The roof over a shop to ride through, or over the coffee bar.</summary>
        Canopy,
        /// <summary>The rooms along the coffee court.</summary>
        CourtRooms,
        /// <summary>The coffee bar behind its counter.</summary>
        CoffeeBar,
        /// <summary>The raised beds in front of the doors.</summary>
        Bed,
        Chimney,
        FrontDesk,
        Planter,
        Ledge,
        Bench,
        /// <summary>A low deck to manual along, and the wedge up to it.</summary>
        Pad,
        PadWedge,
        /// <summary>A snow kicker's wedge.</summary>
        Kicker,
        FirePit,
        Post,
        Trunk,
        /// <summary>The long table to slide pucks down, in the lobby's corner (LodgeGamePlace), and the wall behind it. Its set draws it.</summary>
        GameTable
    }

    /// <summary>
    /// A box of the building: x from the lane's centre, v metres into the section, heights in the lodge's own
    /// frame (LodgeFloor.Height: 0 on the section's first row). Its top is flat across and runs straight from
    /// Top0 at V0 to Top1 at V1.
    /// </summary>
    public struct LodgeSolid
    {
        public LodgeSolidKind Kind;
        public double X0, X1, V0, V1, Top0, Top1;
        /// <summary>The underside of something overhead (at V0 and V1); NaN when the solid stands on the floor.</summary>
        public double Under0, Under1;
        /// <summary>The top is a deck to ride (Ground layer, SignedDeck).</summary>
        public bool Ride;

        public bool Overhead => !double.IsNaN(Under0);
        public double TopAt(double v) => Top0 + (Top1 - Top0) * (V1 > V0 ? (v - V0) / (V1 - V0) : 0);
        public double UnderAt(double v) => Under0 + (Under1 - Under0) * (V1 > V0 ? (v - V0) / (V1 - V0) : 0);
        public double MidX => (X0 + X1) * 0.5;
        public double MidV => (V0 + V1) * 0.5;
    }

    /// <summary>A straight upright wall between two points, standing on the floor.</summary>
    public struct LodgeFence
    {
        public double Ax, Av, Bx, Bv, Height, Thickness;
        /// <summary>A building's wall (the way into the coffee court), not a low stone one.</summary>
        public bool Building;

        /// <summary>How far it turns off the fall line (degrees, 0 to 90).</summary>
        public double Angle => Math.Atan2(Math.Abs(Bx - Ax), Math.Abs(Bv - Av)) * 180.0 / Math.PI;
    }

    /// <summary>A line to grind, downhill from its first point. V and Y are its points, X runs straight from X0 to X1.</summary>
    public struct LodgeLine
    {
        public RailType Kind;
        public double X0, X1;
        public double[] V, Y;
        public double HalfWidth;
        public string Name;
        /// <summary>Pieces of one line (0 = on its own), and how long the whole line is.</summary>
        public int Group;
        public double GroupLength;
        /// <summary>Up on a roof.</summary>
        public bool High;

        public double V0 => V[0];
        public double V1 => V[V.Length - 1];
    }

    /// <summary>A box under a roof (IndoorZone), heights in the lodge's frame.</summary>
    public struct LodgeZone
    {
        public IndoorKind Kind;
        public double X0, X1, V0, V1, Y0, Y1, Ceiling;
    }

    /// <summary>One shop front, or a doorway to ride in at.</summary>
    public struct LodgeShop
    {
        /// <summary>The front's plane: x of the wall (Out -1 or 1: the way it faces), or v of the doorway (Out 0: it faces up the hill).</summary>
        public double Face;
        public int Out;
        /// <summary>Along v for a front on the hall, along x for a doorway.</summary>
        public double From, To;
        /// <summary>The wall's top at its two ends (m, the lodge's frame).</summary>
        public double Top0, Top1;
        public int Name, Colour, Goods;
    }

    /// <summary>A guest room's front: its door, its number and its balcony or porch.</summary>
    public struct LodgeCabin
    {
        public double Face;
        public int Out;
        public double V0, V1;
        public double Top0, Top1;
        public int Number;
        public bool Upstairs;
    }

    /// <summary>A stretch of a bank drawn as steps.</summary>
    public struct LodgeSteps
    {
        public double X0, X1, V0, V1;
    }

    public enum LodgeFloorKind { Planks, Boardwalk, Paving, Tiles, Rug, Mat, OldRug }

    /// <summary>A floor covering lying on the snow.</summary>
    public struct LodgeCovering
    {
        public LodgeFloorKind Kind;
        public double X0, X1, V0, V1;
    }

    /// <summary>An evergreen. Solid when a rider can get to its trunk.</summary>
    public struct LodgeTree
    {
        public double X, V, Height;
        public bool Solid;
        public int Variant;
        /// <summary>It stands in something: this far over the floor.</summary>
        public double Lift;
    }

    public enum LodgePropKind { LampPost, SkiRack, Flag, HotTub, Firewood }

    /// <summary>Something small to look at.</summary>
    public struct LodgeProp
    {
        public LodgePropKind Kind;
        public double X, V;
        /// <summary>The way it faces: -1 or 1 along x, 0 up the hill.</summary>
        public int Out;
        public int Variant;
        public double Lift;
    }

    /// <summary>A coin, so far over the floor (or over the roof, when it is on one).</summary>
    public struct LodgeCoin
    {
        public double X, V, Lift;
        public bool OnRoof;
    }

    /// <summary>
    /// One Alpine Lodge: everything that stands in it, in its own frame. Three ways lead through it, side by
    /// side: the lobby and the shop hall behind it down the middle (open to the sky), a garden lane on one side
    /// and a lane past the guest rooms on the other. They meet in the courtyard, part again round the lower
    /// hall, and all come together in the second courtyard, the coffee yard, whose two long walls lead every
    /// rider down its steps to the coffee bar on the way out. The ramps lead up on to the roofs of the shops
    /// and rooms, and the roofs come down again at the head of the coffee yard.
    ///
    /// No pocket is closed downhill: whatever stands square to the hill and is wider than 6 m has a ramp or
    /// a splayed wall in front of it. Rooms that cannot be ridden into are solid.
    ///
    /// Some lodges are the mirror image of the others, and each has its shops in its own order. Pure
    /// functions of the seed, the cycle and the lane. Engine-free.
    /// </summary>
    public sealed class LodgePlan
    {
        public const int SaltMirror = 355, SaltShops = 356, SaltColours = 357, SaltTrees = 358;

        // The columns (m from the lane's centre)
        public const double HallHalf = 11, BlockOuter = 25, LaneOuter = 40, WingOuter = 52;
        /// <summary>The building's half width, walls included.</summary>
        public const double HalfWidth = 54;

        // Down the hill (m into the section)
        public const double DoorsV = 102, LobbyEnd = 152, HallEnd = 292, LowerHall = 354;
        /// <summary>The lower hall's roofs end here, and their ramps are down on the coffee yard's floor here.</summary>
        public const double LowerHallEnd = 446, RoofsEnd = 460;
        /// <summary>The same for the wings of rooms either side of it: higher up, for the yard's walls begin beside their ramps.</summary>
        public const double WingEnd = 400, WingDown = 414;
        public const double CourtV = 536, CourtEnd = 614, CourtHalf = 10;

        /// <summary>
        /// The coffee yard's walls: they begin at YardWallV and close in on the coffee court by YardWallSlope a
        /// metre, 19 degrees off the fall line. A board flat out down any lane, hall or roof (120 km/h) meets
        /// them at 39 km/h, short of a wipeout (WallRules.CrashKmh), and is turned along them.
        /// </summary>
        public const double YardWallV = 410, YardWallSlope = 0.3443;

        /// <summary>The middle of the coffee yard's walls, from the lane's centre, at v (m).</summary>
        public static double YardWall(double v) => CourtHalf + (CourtV - v) * YardWallSlope;

        /// <summary>
        /// The garden's and the forecourt's low walls stand this far from the lane's centre (their middles): their
        /// faces are in line with the guest rooms', and with the last of the park's fences.
        /// </summary>
        public const double LaneWall = LaneOuter + 0.3;
        public const double BarV0 = 562, BarV1 = 594;
        public const double ExitV = 598;

        /// <summary>The lobby's doorway, and the doorways of the shops to ride through (m wide).</summary>
        public const double DoorHalf = 9, ShopDoorHalf = 5;

        /// <summary>The mat along the coffee counter: standing on it, on the snow, buys a coffee.</summary>
        public const double MatV0 = 566, MatV1 = 590, MatInner = 4, MatOuter = 10, MatHeight = 2;

        /// <summary>
        /// The snow bike shop: a room of the court's far side, across from the coffee, and the mat before
        /// it (as high as the coffee's). 10 m of open floor lie between the two mats.
        /// </summary>
        public const double BikeShopV0 = 574, BikeShopV1 = 594;
        public const double OldRugX0 = -8.0, OldRugX1 = -5.5, OldRugV0 = 158, OldRugV1 = 161.8;     // Chris's, in the hall (DogStory)
        public const double BikeMatV0 = 566, BikeMatV1 = 590, BikeMatInner = -6, BikeMatOuter = -10;

        /// <summary>The coffee bar's roof reaches this near the lane's centre (m).</summary>
        public const double BarRoofInner = 3.2;

        /// <summary>
        /// The game table: it stands clear of the posts of the lobby's wall, and what is between it and the wall is
        /// solid too, so nobody gets in behind it. Its near end is just past the stairs.
        /// </summary>
        public const double TableInner = 9.4, TableOuter = 10.4, TableV0 = 128.5, TableV1 = 137.5, TableHeight = 0.9;

        public const double LobbyEaves = 7.5, LobbyRidge = 19.5;
        public const double ShopTop = 5.0, RoomCeiling = 3.8, CanopyDepth = 1.0;
        public const double GapDepth = 1.4;

        /// <summary>The hall's long handrail (LodgeLayout.RailLines).</summary>
        public const double RailV0 = 172, RailV1 = 276;

        /// <summary>The shops' names: made up, every one.</summary>
        public static readonly string[] Names =
        {
            "THE MITTEN", "WAX WORKS", "BOOT LOFT", "GOGGLES", "FUDGE HUT", "SLED SHED", "PINE KNITS",
            "TOY CHEST", "SNOW MAPS", "COCOA COVE", "BOARD BARN", "WARM SOCKS", "BIG SCARF", "HOT PIES"
        };

        public const int Awnings = 5;
        public const int GoodsKinds = 6;

        public readonly int Seed, Cycle, Lane;
        /// <summary>The lane's centre (course x) and the section's start (course z).</summary>
        public readonly double CentreX, StartZ;
        /// <summary>1, or -1 for a lodge that is the mirror image.</summary>
        public readonly int Side;

        public readonly List<LodgeSolid> Solids = new List<LodgeSolid>();
        public readonly List<LodgeFence> Fences = new List<LodgeFence>();
        public readonly List<LodgeLine> Lines = new List<LodgeLine>();
        public readonly List<LodgeZone> Zones = new List<LodgeZone>();
        public readonly List<LodgeShop> Shops = new List<LodgeShop>();
        public readonly List<LodgeCabin> CabinFronts = new List<LodgeCabin>();
        public readonly List<LodgeSteps> Steps = new List<LodgeSteps>();
        public readonly List<LodgeCovering> Coverings = new List<LodgeCovering>();
        public readonly List<LodgeTree> Trees = new List<LodgeTree>();
        public readonly List<LodgeProp> Props = new List<LodgeProp>();
        public readonly List<LodgeCoin> Coins = new List<LodgeCoin>();

        private int _shop, _group, _room = 101;
        private readonly int _nameFirst, _colourFirst;

        /// <summary>1, or -1 for the mirror image, without the rest of the plan.</summary>
        public static int SideOf(int seed, int cycle, int lane) => TerrainFeatures.U01(seed, cycle, lane, SaltMirror) < 0.5 ? 1 : -1;

        public LodgePlan(int seed, int cycle, int lane)
        {
            Seed = seed;
            Cycle = cycle;
            Lane = lane;
            CentreX = lane * CourseMap.LodgeLanePitch;
            StartZ = CourseMap.SectionStart(CourseSection.Lodge, cycle);
            Side = SideOf(seed, cycle, lane);
            _nameFirst = (int)(TerrainFeatures.U01(seed, cycle, lane, SaltShops) * Names.Length);
            _colourFirst = (int)(TerrainFeatures.U01(seed, cycle, lane, SaltColours) * Awnings);

            Forecourt();
            Lobby();
            UpperHall();
            GardenLane();
            GuestLane();
            Courtyard();
            LowerHalls();
            CoffeeYard();
            CoffeeCourt();
            WayOut();
            Outside();
            FindZones();
            PlaceCoins();
        }

        /// <summary>The floor at v (m, the lodge's frame).</summary>
        public static double F(double v) => LodgeFloor.Height(v);

        // ---- Adding, unmirrored: x is flipped here and nowhere else -------------------------

        private void Span(ref double x0, ref double x1)
        {
            if (Side > 0) return;
            double a = -x1;
            x1 = -x0;
            x0 = a;
        }

        private void Solid(LodgeSolidKind kind, double x0, double x1, double v0, double v1, double top0, double top1, bool ride = false)
        {
            Span(ref x0, ref x1);
            Solids.Add(new LodgeSolid
            {
                Kind = kind, X0 = x0, X1 = x1, V0 = v0, V1 = v1, Top0 = top0, Top1 = top1,
                Under0 = double.NaN, Under1 = double.NaN, Ride = ride
            });
        }

        // Something low that follows the floor under it
        private void Low(LodgeSolidKind kind, double x0, double x1, double v0, double v1, double height)
        {
            Solid(kind, x0, x1, v0, v1, F(v0) + height, F(v1) + height);
        }

        private void Overhead(double x0, double x1, double v0, double v1, double ceiling)
        {
            Span(ref x0, ref x1);
            Solids.Add(new LodgeSolid
            {
                Kind = LodgeSolidKind.Canopy, X0 = x0, X1 = x1, V0 = v0, V1 = v1,
                Top0 = F(v0) + ceiling + CanopyDepth, Top1 = F(v1) + ceiling + CanopyDepth,
                Under0 = F(v0) + ceiling, Under1 = F(v1) + ceiling
            });
        }

        private void Fence(double ax, double av, double bx, double bv, double height, double thickness, bool building = false)
        {
            Fences.Add(new LodgeFence
            {
                Ax = ax * Side, Av = av, Bx = bx * Side, Bv = bv, Height = height, Thickness = thickness, Building = building
            });
        }

        // A grind line at a height over the floor, with a point at every corner of the floor under it (the solids run
        // straight from end to end where the forecourt's slope eases, and so do their lines)
        private void Line(RailType kind, double x, double v0, double v1, double height, double halfWidth, string name, int group = 0, double groupLength = 0)
        {
            var v = new List<double> { v0 };
            for (int i = 0; i < LodgeFloor.Banks.Length; i++)
            {
                LodgeFloor.Bank bank = LodgeFloor.Banks[i];
                if (bank.V0 > v0 + 0.5 && bank.V0 < v1 - 0.5) v.Add(bank.V0);
                if (bank.V1 > v0 + 0.5 && bank.V1 < v1 - 0.5) v.Add(bank.V1);
            }
            v.Add(v1);
            var y = new double[v.Count];
            for (int i = 0; i < y.Length; i++) y[i] = F(v[i]) + height;
            Lines.Add(new LodgeLine
            {
                Kind = kind, X0 = x * Side, X1 = x * Side, V = v.ToArray(), Y = y, HalfWidth = halfWidth, Name = name,
                Group = group, GroupLength = groupLength
            });
        }

        private void RidgeLine(double x, double v0, double v1, in LodgeSolid roof, int group, double groupLength)
        {
            Lines.Add(new LodgeLine
            {
                Kind = RailType.CabinRidge, X0 = x * Side, X1 = x * Side, V = new[] { v0, v1 },
                Y = new[] { roof.TopAt(v0) + RidgeHeight, roof.TopAt(v1) + RidgeHeight }, HalfWidth = 0.6, Name = "Roof Ridge",
                Group = group, GroupLength = groupLength, High = true
            });
        }

        /// <summary>A roof's ridge beam over its deck (m).</summary>
        public const double RidgeHeight = 0.6;

        // A stone or timber ledge to grind: a solid, and a line along the middle of its top
        private void LedgeAt(double x, double width, double v0, double v1, double height, int group = 0, double groupLength = 0,
            LodgeSolidKind kind = LodgeSolidKind.Ledge)
        {
            Low(kind, x - width * 0.5, x + width * 0.5, v0, v1, height);
            Line(RailType.Ledge, x, v0, v1, height + 0.03, Math.Max(0.45, width * 0.5), "Ledge", group, groupLength);
        }

        /// <summary>The line along a planter runs this far in from the edge on the middle's side (m).</summary>
        public const double PlanterEdge = 0.25;

        // A long planter: bushes in the middle and an edge to grind on the side the rider passes
        private void PlanterAt(double x, double width, double v0, double v1, double height)
        {
            Low(LodgeSolidKind.Planter, x - width * 0.5, x + width * 0.5, v0, v1, height);
            Line(RailType.Ledge, x - Math.Sign(x) * (width * 0.5 - PlanterEdge), v0, v1, height + 0.03, 0.45, "Planter Ledge");
        }

        private void BenchAt(double x, double v0, double v1)
        {
            Low(LodgeSolidKind.Bench, x - 0.3, x + 0.3, v0, v1, 0.5);
            Line(RailType.Bench, x, v0, v1, 0.53, 0.45, "Bench");
        }

        // A deck to manual along, with a wedge up to it, so it never stops a board
        private void PadAt(double x0, double x1, double v0, double v1, double height)
        {
            const double wedge = 3;
            Solid(LodgeSolidKind.PadWedge, x0, x1, v0, v0 + wedge, F(v0) + 0.02, F(v0 + wedge) + height, true);
            Solid(LodgeSolidKind.Pad, x0, x1, v0 + wedge, v1, F(v0 + wedge) + height, F(v1) + height, true);
        }

        // Shops down one side of a hall, each under its own length of roof, which falls as the floor does so that
        // whoever lands on it rides on down it; the fronts have level parapets. faceX is the hall's side. The
        // roofs of a ride's shops are its own (RoofLine, RideThrough)
        private void ShopRow(LodgeSolidKind kind, double x0, double x1, double faceX, int outward, double v0, double v1, int count, bool ride = false)
        {
            double length = (v1 - v0) / count;
            for (int i = 0; i < count; i++)
            {
                double a = v0 + i * length, b = a + length;
                double top = F(a) + ShopTop;
                if (!ride) Solid(kind, x0, x1, a, b, top, F(b) + ShopTop, true);
                Front(faceX, outward, a, b, top, top);
            }
        }

        private void Front(double face, int outward, double from, double to, double top0, double top1)
        {
            Shops.Add(new LodgeShop
            {
                Face = outward == 0 ? face : face * Side, Out = outward * Side, From = from, To = to, Top0 = top0, Top1 = top1,
                Name = (_nameFirst + _shop) % Names.Length, Colour = (_colourFirst + _shop) % Awnings, Goods = (_nameFirst + _shop) % GoodsKinds
            });
            _shop++;
        }

        private void Doorway(double centre, double v, double top)
        {
            double a = centre - ShopDoorHalf, b = centre + ShopDoorHalf;
            Span(ref a, ref b);
            Shops.Add(new LodgeShop
            {
                Face = v, Out = 0, From = a, To = b, Top0 = top, Top1 = top,
                Name = (_nameFirst + _shop) % Names.Length, Colour = (_colourFirst + _shop) % Awnings, Goods = (_nameFirst + _shop) % GoodsKinds
            });
            _shop++;
        }

        // A shop to ride through: two thick sides, a roof, a doorway at each end
        private void RideThrough(double x0, double x1, double v0, double v1)
        {
            double centre = (x0 + x1) * 0.5;
            Low(LodgeSolidKind.ShopSide, x0, centre - ShopDoorHalf, v0, v1, RoomCeiling + CanopyDepth);
            Low(LodgeSolidKind.ShopSide, centre + ShopDoorHalf, x1, v0, v1, RoomCeiling + CanopyDepth);
            Overhead(centre - ShopDoorHalf, centre + ShopDoorHalf, v0, v1, RoomCeiling);
            Doorway(centre, v0, F(v0) + RoomCeiling + CanopyDepth);
            Cover(LodgeFloorKind.Planks, centre - ShopDoorHalf, centre + ShopDoorHalf, v0, v1);
        }

        // A ramp up, a roof with its gaps and a ramp down, x0 to x1 wide. gaps: where each begins
        private void RoofLine(double x0, double x1, double foot, double start, double end, double low, params double[] gaps)
        {
            const double dip = 5, bank = 3;
            double top0 = F(start) + RoofTop, top1 = F(end) + RoofTop;
            double At(double v) => top0 + (top1 - top0) * (v - start) / (end - start);

            Solid(LodgeSolidKind.RampUp, x0, x1, foot, start, F(foot), top0, true);
            double from = start;
            int group = ++_group;
            double ridges = 0;
            var pieces = new List<double>();
            for (int i = 0; i <= gaps.Length; i++)
            {
                double to = i < gaps.Length ? gaps[i] : end;
                Solid(LodgeSolidKind.RoofLine, x0, x1, from, to, At(from), At(to), true);
                if (to - from > 24)
                {
                    pieces.Add(from + 7);
                    pieces.Add(to - 6);
                    ridges += to - from - 13;
                }
                if (i < gaps.Length)
                {
                    Solid(LodgeSolidKind.GapFloor, x0, x1, to, to + dip, At(to) - GapDepth, At(to + dip) - GapDepth, true);
                    Solid(LodgeSolidKind.GapBank, x0, x1, to + dip, to + dip + bank, At(to + dip) - GapDepth, At(to + dip + bank), true);
                    from = to + dip + bank;
                }
            }
            Solid(LodgeSolidKind.RampDown, x0, x1, end, low, top1, F(low), true);

            var whole = new LodgeSolid { V0 = start, V1 = end, Top0 = top0, Top1 = top1 };
            double middle = (x0 + x1) * 0.5;
            for (int i = 0; i < pieces.Count; i += 2) RidgeLine(middle, pieces[i], pieces[i + 1], whole, group, ridges);
        }

        /// <summary>A roof line's deck over the floor at its two ends (m).</summary>
        public const double RoofTop = 4.7;

        private void Cover(LodgeFloorKind kind, double x0, double x1, double v0, double v1)
        {
            Span(ref x0, ref x1);
            Coverings.Add(new LodgeCovering { Kind = kind, X0 = x0, X1 = x1, V0 = v0, V1 = v1 });
        }

        private void StepsAt(int bank, double x0, double x1)
        {
            Span(ref x0, ref x1);
            Steps.Add(new LodgeSteps { X0 = x0, X1 = x1, V0 = LodgeFloor.Banks[bank].V0, V1 = LodgeFloor.Banks[bank].V1 });
        }

        private void Prop(LodgePropKind kind, double x, double v, int outward = 0, int variant = 0, double lift = 0)
        {
            Props.Add(new LodgeProp { Kind = kind, X = x * Side, V = v, Out = outward * Side, Variant = variant, Lift = lift });
        }

        private void TreeAt(double x, double v, double height, bool solid, double lift = 0)
        {
            Trees.Add(new LodgeTree { X = x * Side, V = v, Height = height, Solid = solid, Lift = lift, Variant = Trees.Count % 4 });
            if (solid) Solid(LodgeSolidKind.Trunk, x - 0.35, x + 0.35, v - 0.35, v + 0.35, F(v) + 3.5, F(v) + 3.5);
        }

        private void LampPost(double x, double v)
        {
            Prop(LodgePropKind.LampPost, x, v);
            Solid(LodgeSolidKind.Post, x - 0.2, x + 0.2, v - 0.2, v + 0.2, F(v) + 3.6, F(v) + 3.6);
        }

        // ---- In riding order ----------------------------------------------------------------

        private void Forecourt()
        {
            // The walls carry on from the park's, down to the outer sides of the two lanes. A board slides along the
            // park's to its last metre, so they begin a hand behind it: no corner stands in the way
            Fence(-LaneWall - 0.1, 0, -LaneWall, 272, 1.2, 0.6);
            Fence(LaneWall + 0.1, 0, LaneWall, 104, 1.2, 0.6);
            Fence(LaneWall, 84, WingOuter, 104, 1.2, 0.6);
            for (double v0 = 86; v0 < 104; v0 += 2)
            {
                double top = F(v0) + 1.1;
                Solid(LodgeSolidKind.Bed, LaneWall, LaneOuter + (v0 - 84) * 0.6, v0, v0 + 2, top, top);
            }

            // A bed splits the way in to the middle doors from each lane: two walls that lean off the fall line
            for (int side = -1; side <= 1; side += 2)
            {
                Fence(side * 17, 82, side * DoorHalf, DoorsV, 1.5, 0.6);
                Fence(side * 17, 82, side * BlockOuter, DoorsV, 1.5, 0.6);
                for (double v0 = 84; v0 < DoorsV; v0 += 2)
                {
                    double half = (v0 - 82) * 0.4, top = F(v0) + 1.4;
                    Solid(LodgeSolidKind.Bed, side * 17 - half, side * 17 + half, v0, v0 + 2, top, top);
                }
                TreeAt(side * 17, 90, 5.5, false, 1.3);
                TreeAt(side * 14.6, 97.5, 7.5, false, 1.3);
                TreeAt(side * 19.6, 97, 6.5, false, 1.3);

                // Something to grind on the way in
                LedgeAt(side * 7.5, 0.9, 40, 56, 0.6);
                LampPost(side * 13, 24);
                LampPost(side * 13, 66);
                LampPost(side * 33, 44);
                BenchAt(side * 27, 26, 36);
                Prop(LodgePropKind.Flag, side * 21, 12, 0, side > 0 ? 0 : 1);
                Prop(LodgePropKind.Flag, side * 37, 70, 0, side > 0 ? 2 : 3);
                Prop(LodgePropKind.SkiRack, side * 37.6, 88, -side);
            }
        }

        private void Lobby()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                double a = side < 0 ? -BlockOuter : DoorHalf, b = side < 0 ? -DoorHalf : BlockOuter;
                Solid(LodgeSolidKind.FrontRooms, a, b, DoorsV, DoorsV + 2, F(DoorsV) + LobbyEaves, F(DoorsV) + LobbyEaves);
                a = side < 0 ? -BlockOuter : HallHalf;
                b = side < 0 ? -HallHalf : BlockOuter;
                Solid(LodgeSolidKind.FrontRooms, a, b, DoorsV + 2, LobbyEnd, F(DoorsV) + LobbyEaves, F(DoorsV) + LobbyEaves);
                Line(RailType.PipeRail, side * 4.5, 121.5, 131, 0.9, 0, "Stair Rail");
                PlanterAt(side * 7, 1.4, 138, 148, 0.6);
            }

            // The desk along the left wall, the hearth on the right
            Low(LodgeSolidKind.FrontDesk, -8.2, -6.9, 109, 120, 1.05);
            Line(RailType.Ledge, -7.55, 109, 120, 1.08, 0.65, "Front Desk");
            Solid(LodgeSolidKind.Chimney, 9, HallHalf, 109, 117, F(109) + LobbyEaves + 6, F(109) + LobbyEaves + 6);
            BenchAt(5.6, 109, 117);
            Low(LodgeSolidKind.GameTable, TableInner, HallHalf, TableV0, TableV1, TableHeight);

            Cover(LodgeFloorKind.Planks, -HallHalf, HallHalf, DoorsV, LobbyEnd);
            Cover(LodgeFloorKind.Rug, -3, 3, 106, 120);
            StepsAt(0, -HallHalf, HallHalf);
            StepsAt(0, -LaneOuter, -BlockOuter);
            StepsAt(0, BlockOuter, LaneOuter);
        }

        private void UpperHall()
        {
            // Left: four shops, a gap through to the garden, then shops with a roof to ride
            ShopRow(LodgeSolidKind.Shops, -BlockOuter, -HallHalf, -HallHalf, 1, LobbyEnd, 212, 4);
            RoofLine(-BlockOuter, -HallHalf, 222, 236, 280, HallEnd);
            ShopRow(LodgeSolidKind.RoofLine, -BlockOuter, -HallHalf, -HallHalf, 1, 236, 280, 3, true);
            // Right: three shops, a gap through to the rooms, then two to ride through
            ShopRow(LodgeSolidKind.Shops, HallHalf, BlockOuter, HallHalf, -1, LobbyEnd, 200, 3);
            RideThrough(HallHalf, BlockOuter, 210, 246);
            ShopRow(LodgeSolidKind.ShopSide, HallHalf, BlockOuter, HallHalf, -1, 210, 246, 2, true);
            RideThrough(HallHalf, BlockOuter, 256, HallEnd);
            ShopRow(LodgeSolidKind.ShopSide, HallHalf, BlockOuter, HallHalf, -1, 256, HallEnd, 2, true);

            // Down the hall: planters either side of the long handrail, turn about, and a pad
            PlanterAt(-5.8, 1.6, 178, 190, 0.6);
            PlanterAt(5.8, 1.6, 184, 196, 0.6);
            PadAt(3.6, 7.6, 212, 226, 0.4);
            PlanterAt(-5.8, 1.6, 212, 224, 0.6);
            BenchAt(5.6, 233, 243);
            PlanterAt(-5.8, 1.6, 232, 244, 0.6);
            PlanterAt(5.8, 1.6, 258, 270, 0.6);
            PadAt(-7.6, -3.6, 258, 272, 0.4);

            for (int bank = 1; bank <= 3; bank++)
            {
                StepsAt(bank, -HallHalf, HallHalf);
                StepsAt(bank, -LaneOuter, -BlockOuter);
                StepsAt(bank, BlockOuter, LaneOuter - 1.4);
            }
            StepsAt(2, HallHalf, BlockOuter);
            StepsAt(3, HallHalf, BlockOuter);
            for (int side = -1; side <= 1; side += 2) Walk(side, HallHalf, LobbyEnd, HallEnd);
            // By the boardwalk where Chris stands
            Cover(LodgeFloorKind.OldRug, OldRugX0, OldRugX1, OldRugV0, OldRugV1);
        }

        // A boardwalk along the shop fronts, between the flights of steps
        private void Walk(int side, double face, double v0, double v1)
        {
            double a = side < 0 ? -face : face - 2.6, b = side < 0 ? -face + 2.6 : face;
            double from = v0;
            for (int i = 0; i < LodgeFloor.Banks.Length; i++)
            {
                LodgeFloor.Bank bank = LodgeFloor.Banks[i];
                if (bank.V1 <= v0 || bank.V0 >= v1) continue;
                Cover(LodgeFloorKind.Boardwalk, a, b, from, bank.V0);
                from = bank.V1;
            }
            if (from < v1) Cover(LodgeFloorKind.Boardwalk, a, b, from, v1);
        }

        private void GardenLane()
        {
            int gap = ++_group;
            LedgeAt(-32.5, 0.9, 134, 148, 0.6);
            PlanterAt(-37, 2, 112, 121, 0.7);
            PadAt(-37.5, -33.5, 172, 188, 0.4);
            BenchAt(-28.5, 176, 190);
            // Two walls in line with a gap to clear between them
            LedgeAt(-32.5, 0.9, 208, 222, 0.7, gap, 30);
            LedgeAt(-32.5, 0.9, 226, 242, 0.7, gap, 30);
            Kicker(-32.5, 5, 262, 6, 1.5);
            Prop(LodgePropKind.HotTub, -37.2, 155);
            Solid(LodgeSolidKind.Post, -38.6, -35.8, 153.6, 156.4, F(155) + 1.0, F(155) + 1.0);
            Prop(LodgePropKind.Firewood, -25, 131, -1);
            Prop(LodgePropKind.Firewood, -25, 180, -1);
            Line(RailType.PipeRail, -30, 197, 206.5, 0.9, 0, "Stair Rail");
            for (double v = 110; v < 270; v += 13) TreeAt(-44 - 2.5 * TreeRoll((int)v), v, 7 + 5 * TreeRoll((int)v + 500), false);
        }

        private double TreeRoll(int i) => TerrainFeatures.U01(Seed, Cycle * 64 + Lane, i, SaltTrees);

        // A snow kicker (its lip square to the hill, the slope's own snow behind it)
        private void Kicker(double x, double width, double lip, double length, double height)
        {
            Solid(LodgeSolidKind.Kicker, x - width * 0.5, x + width * 0.5, lip - length, lip, F(lip - length), F(lip) + height, true);
        }

        private void GuestLane()
        {
            // The rooms, two floors of them, each with a porch to grind along
            for (int i = 0; i < 11; i++)
            {
                double v0 = 104 + i * 16, v1 = v0 + 16, top = F(v0) + CabinTop;
                Solid(LodgeSolidKind.Cabins, LaneOuter, WingOuter, v0, v1, top, top);
                Room(LaneOuter, -1, v0, v1, top, top, true);
                double p0 = v0 + 1.5, p1 = v1 - 3.5;
                // None on the first: the forecourt's wall leads straight on to it
                if (i > 0 && i % 2 == 0 && ClearOfBanks(p0, p1)) LedgeAt(LaneOuter - 0.7, 1.4, p0, p1, 0.5, 0, 0, LodgeSolidKind.Porch);
            }
            LedgeAt(32, 0.9, 136, 150, 0.6);
            BenchAt(29, 112, 121);
            PadAt(29.5, 33.5, 172, 188, 0.4);
            PlanterAt(33, 1.6, 212, 224, 0.6);
            LedgeAt(31, 0.9, 256, 272, 0.6);
            Line(RailType.PipeRail, 32.5, 245, 254.5, 0.9, 0, "Stair Rail");
            Fence(WingOuter, 280, WingOuter, 346, 1.2, 0.6);
        }

        /// <summary>A two-storey room block's eaves over the floor at its uphill end (m).</summary>
        public const double CabinTop = 6.6;

        private static bool ClearOfBanks(double v0, double v1)
        {
            for (int i = 0; i < LodgeFloor.Banks.Length; i++)
            {
                if (LodgeFloor.Banks[i].V1 > v0 && LodgeFloor.Banks[i].V0 < v1) return false;
            }
            return true;
        }

        private void Room(double face, int outward, double v0, double v1, double top0, double top1, bool upstairs)
        {
            CabinFronts.Add(new LodgeCabin
            {
                Face = face * Side, Out = outward * Side, V0 = v0, V1 = v1, Top0 = top0, Top1 = top1, Number = _room++, Upstairs = upstairs
            });
        }

        private void Courtyard()
        {
            // The garden's wall opens out to the courtyard's full width
            Fence(-LaneWall, 272, -WingOuter, 292, 1.2, 0.6);
            Fence(-WingOuter, 292, -WingOuter, 346, 1.2, 0.6);

            StepsAt(4, -WingOuter, WingOuter);
            StepsAt(5, -WingOuter, WingOuter);
            Cover(LodgeFloorKind.Paving, -9, 9, 317, 331);

            // The fire, with benches round it
            Solid(LodgeSolidKind.FirePit, -1.3, 1.3, 322.7, 325.3, F(324) + 0.6, F(324) + 0.6);
            BenchAt(-4.6, 319, 329);
            BenchAt(4.6, 319, 329);

            for (int side = -1; side <= 1; side += 2)
            {
                Line(RailType.PipeRail, side * 7.5, 304, 319, 0.9, 0, "Stair Rail");
                Line(RailType.PipeRail, side * 32.5, 304, 319, 0.9, 0, "Stair Rail");
                LedgeAt(side * 18, 1.0, 296, 306, 0.6);
                LedgeAt(side * 46, 1.0, 318, 330, 0.6);
                PlanterAt(side * 26, 2.2, 318, 330, 0.7);
                TreeAt(side * 26, 321, 6, false, 0.6);
                TreeAt(side * 26, 327, 5, false, 0.6);
                LampPost(side * 13, 319);
                LampPost(side * 37, 324);
            }
            LedgeAt(-46, 1.0, 296, 306, 0.6);
        }

        private void LowerHalls()
        {
            // Left: a shop to ride through, a gap, then a roof line. Right: a roof line all the way
            RideThrough(-BlockOuter, -HallHalf, LowerHall, 384);
            ShopRow(LodgeSolidKind.ShopSide, -BlockOuter, -HallHalf, -HallHalf, 1, LowerHall, 384, 2, true);
            RoofLine(-BlockOuter, -HallHalf, 396, 410, LowerHallEnd, RoofsEnd);
            ShopRow(LodgeSolidKind.RoofLine, -BlockOuter, -HallHalf, -HallHalf, 1, 410, LowerHallEnd, 2, true);
            RoofLine(HallHalf, BlockOuter, 340, LowerHall, LowerHallEnd, RoofsEnd, 396);
            ShopRow(LodgeSolidKind.RoofLine, HallHalf, BlockOuter, HallHalf, -1, LowerHall, LowerHallEnd, 6, true);

            // The wings of rooms: a ridge to grind on one, a gap to clear on the other
            RoofLine(-WingOuter, -LaneOuter, 340, LowerHall, WingEnd, WingDown);
            RoofLine(LaneOuter, WingOuter, 340, LowerHall, WingEnd, WingDown, 374);

            for (int side = -1; side <= 1; side += 2)
            {
                const int rooms = 3;
                for (int i = 0; i < rooms; i++)
                {
                    double v0 = LowerHall + i * (WingEnd - LowerHall) / rooms, v1 = v0 + (WingEnd - LowerHall) / rooms, top = F(v0) + RoofTop;
                    Room(side * LaneOuter, -side, v0, v1, top, top, false);
                    double p0 = v0 + 2, p1 = v1 - 4;
                    if (i % 2 == (side < 0 ? 0 : 1) && ClearOfBanks(p0, p1)) LedgeAt(side * (LaneOuter - 0.7), 1.4, p0, p1, 0.5, 0, 0, LodgeSolidKind.Porch);
                }

                Line(RailType.PipeRail, side * 5.5, 384, 397, 0.9, 0, "Stair Rail");
                Line(RailType.PipeRail, side * 32.5, 432, 445, 0.9, 0, "Stair Rail");
                PlanterAt(side * 5.8, 1.6, 412, 424, 0.6);
                PlanterAt(side * 32.5, 1.6, 402, 414, 0.6);
                Walk(side, HallHalf, LowerHall, LowerHallEnd);
                StepsAt(6, side < 0 ? -LaneOuter : BlockOuter, side < 0 ? -BlockOuter : LaneOuter);
                StepsAt(7, side < 0 ? -YardWall(440) : BlockOuter, side < 0 ? -BlockOuter : YardWall(440));
                BenchAt(side * 29, 366, 378);
                LedgeAt(side * 33.5, 0.9, 364, 380, 0.6);
            }
            StepsAt(6, -HallHalf, HallHalf);
            StepsAt(7, -HallHalf, HallHalf);
            StepsAt(6, -BlockOuter, -HallHalf);

            // The middle of the hall: a pad, a ledge with a gap in it, and a kicker under the open sky
            PadAt(-2.2, 2.2, 360, 378, 0.4);
            int gap = ++_group;
            LedgeAt(0, 1.0, 402, 416, 0.6, gap, 30);
            LedgeAt(0, 1.0, 420, 434, 0.6, gap, 30);
            Kicker(0, 5, 462, 6, 1.5);
        }

        // The second courtyard: the lanes, the hall and the roofs all come down into it, and its walls lead on to the
        // coffee. The street line runs down its middle, 12 m wide, off the hall's kicker and down the steps; what there
        // is to sit on and slide stands close either side of that, inside the lines of the shops' roofs (HallHalf
        // out to BlockOuter): a rider straight off a ridge has nothing before them down to the coffee
        private void CoffeeYard()
        {
            Cover(LodgeFloorKind.Paving, -10.4, 10.4, 474, 499);
            StepsAt(8, -YardWall(505), YardWall(505));

            // Each side under its lamp: a fire and two benches below it on the bar's side, a tall tree in its bed and
            // a bench on the other. The benches come last, as a board slides off their ends
            LampPost(-9, 480.5);
            LampPost(9, 480.5);
            Solid(LodgeSolidKind.FirePit, 7.7, 10.3, 482, 484.6, F(483.3) + 0.6, F(483.3) + 0.6);
            BenchAt(8, 486.2, 493);
            BenchAt(10, 486.2, 493);
            PlanterAt(-8.9, 2.8, 481.6, 490, 0.6);
            TreeAt(-8.9, 486, 9, false, 0.6);
            BenchAt(-9, 491.5, 498);

            for (int side = -1; side <= 1; side += 2)
            {
                LedgeAt(side * 6.5, 1.0, 466, 478, 0.6);
                Line(RailType.PipeRail, side * 4, 497, 511, 0.9, 0, "Stair Rail");
            }
        }

        private void CoffeeCourt()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Fence(side * YardWall(YardWallV), YardWallV, side * CourtHalf, CourtV, 4.2, 0.8, true);

                // Behind the end of each, the corner against the court's rooms is filled in
                for (double v = 518; v < CourtV; v += 3)
                {
                    double inner = YardWall(v) + 0.4, top = F(v) + 3.9;
                    Solid(LodgeSolidKind.Bed, side < 0 ? -CourtHalf - 8 : inner, side < 0 ? -inner : CourtHalf + 8, v, v + 3, top, top);
                }
            }

            const double outer = CourtHalf + 8;
            double[] left = { CourtV, 555, BikeShopV0, BikeShopV1, CourtEnd };
            for (int i = 0; i + 1 < left.Length; i++)
            {
                double top = F(left[i]) + ShopTop + 0.4;
                Solid(LodgeSolidKind.CourtRooms, -outer, -CourtHalf, left[i], left[i + 1], top, top);
            }
            // Low enough above the bar for its sign to show over them
            double after = F(BarV1) + ShopTop + 0.4, split = (CourtV + BarV0) * 0.5;
            Solid(LodgeSolidKind.CourtRooms, CourtHalf, outer, CourtV, split, F(CourtV) + 3.6, F(CourtV) + 3.6);
            Solid(LodgeSolidKind.CourtRooms, CourtHalf, outer, split, BarV0, F(split) + 3.6, F(split) + 3.6);
            Low(LodgeSolidKind.CoffeeBar, CourtHalf, outer, BarV0, BarV1, RoomCeiling + CanopyDepth);
            Overhead(BarRoofInner, CourtHalf, BarV0, BarV1, RoomCeiling);
            Solid(LodgeSolidKind.CourtRooms, CourtHalf, outer, BarV1, CourtEnd, after, after);

            Cover(LodgeFloorKind.Tiles, BarRoofInner, CourtHalf, BarV0, BarV1);
            Cover(LodgeFloorKind.Mat, MatInner + 0.4, MatOuter - 0.4, MatV0, MatV1);
            Cover(LodgeFloorKind.Mat, BikeMatOuter + 0.4, BikeMatInner - 0.4, BikeMatV0, BikeMatV1);
        }

        private void WayOut()
        {
            StepsAt(9, -CourtHalf, CourtHalf);
            Line(RailType.PipeRail, -3.6, 601, 615, 0.9, 0, "Stair Rail");
            Line(RailType.PipeRail, 3.6, 601, 615, 0.9, 0, "Stair Rail");
            for (int side = -1; side <= 1; side += 2)
            {
                LedgeAt(side * 9, 1.0, 640, 656, 0.6);
                BenchAt(side * 18, 634, 646);
                LampPost(side * 14, 628);
                LampPost(side * 14, 668);
                Prop(LodgePropKind.Flag, side * 22, 660, 0, side > 0 ? 1 : 2);
                Prop(LodgePropKind.SkiRack, side * 24, 632, -side);
                TreeAt(side * 30, 640, 8, true);
                TreeAt(side * 36, 662, 10, true);
                TreeAt(side * 27, 684, 9, true);
            }
        }

        // Trees round the outside, so the walls stand in a wood
        private void Outside()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 42; i++)
                {
                    double v = 8 + i * 14.5;
                    double roll = TreeRoll(1000 + i + (side > 0 ? 200 : 0)), size = TreeRoll(2000 + i + (side > 0 ? 200 : 0));
                    double x = 60 + 16 * roll;
                    if (v > 424) x -= Math.Min(34, (v - 424) * 0.3);
                    if (v < 80) x -= 12;
                    TreeAt(side * x, v + 5 * size, 8 + 6 * size, true);
                }
            }
        }

        // ---- Zones and coins ------------------------------------------------------------------

        private const double ZoneSlice = 12;

        private void FindZones()
        {
            // The hall under the great roof, by slices: the floor falls 4 m through it
            Slices(IndoorKind.HighRoof, -HallHalf, HallHalf, DoorsV - 2, LobbyEnd, LobbyEaves + 3, 100, 152);
            Slices(IndoorKind.LowRoof, HallHalf + 2, BlockOuter - 2, 210 - LowBefore, 246 + LowAfter, RoomCeiling, 210, 246);
            Slices(IndoorKind.LowRoof, HallHalf + 2, BlockOuter - 2, 256 - LowBefore, HallEnd + LowAfter, RoomCeiling, 256, HallEnd);
            Slices(IndoorKind.LowRoof, -BlockOuter + 2, -HallHalf - 2, LowerHall - LowBefore, 384 + LowAfter, RoomCeiling, LowerHall, 384);
            Slices(IndoorKind.LowRoof, BarRoofInner, CourtHalf, BarV0 - LowBefore, BarV1 + LowAfter, RoomCeiling, BarV0, BarV1);
        }

        /// <summary>A low room's zone starts this far up the hill of its doorway and ends this far past its way out (m), so the view has changed by the door.</summary>
        public const double LowBefore = 6, LowAfter = 5;

        // The zone's box follows the falling floor in slices, each under its own bit of ceiling. The ceiling only runs
        // from roof0 to roof1; a slice that sticks out of the doorway takes the doorway's own height
        private void Slices(IndoorKind kind, double x0, double x1, double v0, double v1, double ceiling, double roof0, double roof1)
        {
            Span(ref x0, ref x1);
            int count = (int)Math.Ceiling((v1 - v0) / ZoneSlice);
            for (int i = 0; i < count; i++)
            {
                double a = v0 + (v1 - v0) * i / count, b = v0 + (v1 - v0) * (i + 1) / count;
                double under = Math.Max(roof0, Math.Min(roof1, b));
                double y = kind == IndoorKind.HighRoof ? F(DoorsV) + ceiling : F(under) + ceiling;
                double low = Math.Min(F(a), F(b)) - 1;
                Zones.Add(new LodgeZone { Kind = kind, X0 = x0, X1 = x1, V0 = a, V1 = b, Y0 = low, Y1 = y, Ceiling = y });
            }
        }

        /// <summary>
        /// The open air over the whole building between two v (a chunk's own share): from 5 m under the
        /// lowest floor to 25 m over the highest. False when the building has nothing there.
        /// </summary>
        public static bool OpenAir(double v0, double v1, out LodgeZone zone)
        {
            v0 = Math.Max(v0, ZonesFrom);
            v1 = Math.Min(v1, ZonesTo);
            zone = new LodgeZone { Kind = IndoorKind.OpenAir, X0 = -HalfWidth, X1 = HalfWidth, V0 = v0, V1 = v1 };
            if (!(v1 > v0)) return false;
            zone.Y0 = F(v1) - 5;
            zone.Y1 = F(v0) + 25;
            return true;
        }

        /// <summary>The zones cover the building from just above the doors to the way out.</summary>
        public const double ZonesFrom = 96, ZonesTo = 620;

        private void PlaceCoins()
        {
            void Row(double x, double v0, double step, int count, double lift, bool roof = false)
            {
                for (int i = 0; i < count; i++) Coins.Add(new LodgeCoin { X = x * Side, V = v0 + i * step, Lift = lift, OnRoof = roof });
            }

            Row(0, 86, 3, 5, 0);
            Row(3.2, 155, 3, 4, 0);
            Row(-32.5, 264, 2.5, 5, 2.2);           // off the garden's kicker
            Row(18, 214, 3, 8, 0);                  // through the shops
            Row(18, 262, 3, 8, 0);
            Row(-20.5, 244, 3, 8, 0, true);         // along the roofs
            Row(20.5, 362, 3, 8, 0, true);
            Row(18, 397, 2.5, 4, 2.0, true);        // over a roof gap
            Row(46, 375, 2.5, 4, 2.0, true);
            Row(-44, 364, 3, 6, 0, true);
            Row(-18, 360, 3, 7, 0);
            Row(29, 226, 3, 6, 0);
            Row(0, 464, 2.5, 5, 2.2);
            Row(-8, 566, 3, 6, 0);                  // along the bike shop's mat
            Row(0, 646, 2.5, 5, 0);                 // on to the belt
        }

        // ---- Asked by the tests, the builder and the art ------------------------------------

        /// <summary>The highest thing to ride at (x, v) up to a height: the floor, or a deck. NaN where a solid fills the spot.</summary>
        public double DeckAt(double x, double v)
        {
            double best = double.NaN;
            for (int i = 0; i < Solids.Count; i++)
            {
                LodgeSolid s = Solids[i];
                if (!s.Ride || x < s.X0 || x > s.X1 || v < s.V0 || v > s.V1) continue;
                double top = s.TopAt(v);
                if (double.IsNaN(best) || top > best) best = top;
            }
            return best;
        }

        /// <summary>True when something solid stands on the floor within r of (x, v): no floor to ride there. Ramps and pads count (their tops are decks).</summary>
        public bool FloorBlocked(double x, double v, double r)
        {
            for (int i = 0; i < Solids.Count; i++)
            {
                LodgeSolid s = Solids[i];
                if (s.Overhead) continue;
                double dx = Math.Max(0, Math.Max(s.X0 - x, x - s.X1)), dv = Math.Max(0, Math.Max(s.V0 - v, v - s.V1));
                if (dx * dx + dv * dv < r * r || (dx == 0 && dv == 0)) return true;
            }
            for (int i = 0; i < Fences.Count; i++)
            {
                if (FenceDistance(Fences[i], x, v) < r + Fences[i].Thickness * 0.5) return true;
            }
            return false;
        }

        /// <summary>How far (x, v) is from a fence's middle line (m).</summary>
        public static double FenceDistance(in LodgeFence f, double x, double v)
        {
            double dx = f.Bx - f.Ax, dv = f.Bv - f.Av;
            double t = ((x - f.Ax) * dx + (v - f.Av) * dv) / (dx * dx + dv * dv);
            t = Math.Max(0, Math.Min(1, t));
            double ex = f.Ax + dx * t - x, ev = f.Av + dv * t - v;
            return Math.Sqrt(ex * ex + ev * ev);
        }

        /// <summary>The mat's x span (the counter is at its outer edge), either way round.</summary>
        public void Mat(out double x0, out double x1)
        {
            x0 = MatInner;
            x1 = MatOuter;
            Span(ref x0, ref x1);
        }

        /// <summary>The bike shop's mat, the same.</summary>
        public void BikeMat(out double x0, out double x1)
        {
            x0 = BikeMatOuter;
            x1 = BikeMatInner;
            Span(ref x0, ref x1);
        }
    }
}
