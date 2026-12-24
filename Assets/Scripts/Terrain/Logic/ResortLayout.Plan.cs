using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    // Where everything of the resort stands
    public static partial class ResortLayout
    {
        #region Salts

        /// <summary>Whether the low houses or the apartments stand uphill in a block.</summary>
        private const int SaltOrder = 560;
        /// <summary>The first look of a resort's apartment houses.</summary>
        private const int SaltLook = 561;
        /// <summary>Where a resort's list of shop names starts.</summary>
        private const int SaltShop = 562;
        /// <summary>Folding signs: is one out, which row, how far down its stretch, how crooked.</summary>
        private const int SaltSign = 563, SaltSignRow = 564, SaltSignPlace = 565, SaltSignYaw = 566;
        /// <summary>Where a pavement's folding signs start in the list of messages.</summary>
        private const int SaltMessage = 567;
        /// <summary>A court's bathhouse: is there one, on which side.</summary>
        private const int SaltBath = 568, SaltBathSide = 569;

        #endregion

        #region Measures

        /// <summary>The built-up stretch (m into the section): the gate's square, four crossings with a block below each, and a way out.</summary>
        public const double StreetFrom = 24, StreetTo = 688;

        /// <summary>From one boulevard's middle to the next (m). One runs down x = 0.</summary>
        public const double StreetPitch = 128;

        /// <summary>Blocks down a boulevard, each with a crossing above it.</summary>
        public const int BlockCount = 4;

        /// <summary>The first crossing (m into the section), a crossing's width down the slope, a block's length, and from one to the next.</summary>
        public const double FirstCrossing = 73, CrossWidth = 27, BlockLength = 120, BlockPitch = CrossWidth + BlockLength;

        /// <summary>The road across, from the top of its crossing (m).</summary>
        public const double CrossRoadFrom = 2.5, CrossRoadTo = 9.5;

        /// <summary>The walk painted across a boulevard, from the top of the crossing (m).</summary>
        public const double CrosswalkFrom = 10.4, CrosswalkTo = 12.6;

        // Out from a boulevard's middle (m)
        public const double LaneWidth = 3.3, LaneOuter = 2 * LaneWidth, KerbD = 7.0, PostD = 7.7;
        /// <summary>Where the pavement ends and the houses' fronts stand.</summary>
        public const double HouseD = 15;
        /// <summary>The middle of the breezeways, which is one straight line down the resort.</summary>
        public const double CourtD = 32;
        /// <summary>The breezeway's half width: the walls either side of the court and of the passage under the bar.</summary>
        public const double PassHalf = 5;
        /// <summary>The apartments' far wall.</summary>
        public const double HouseOuterD = 49;
        /// <summary>The back wall of the low houses.</summary>
        public const double ChaletOuterD = 26;

        /// <summary>An apartment house down the slope (m): both wings all of it, in WingSteps steps of the same length; the bar is its middle.</summary>
        public const double HouseLength = 62, BarLength = 14, BarFrom = (HouseLength - BarLength) * 0.5;
        public const int WingSteps = 4;

        /// <summary>The lowest anything hangs over the snow in a breezeway (m).</summary>
        public const double PassHeight = 7.6;

        /// <summary>A row of low houses (m), in ChaletShops steps.</summary>
        public const double ChaletLength = 39;
        public const int ChaletShops = 3;

        /// <summary>How many kinds of apartment house there are.</summary>
        public const int Looks = 4;

        // Down a block (m): the first house and the second
        private const double RowInset = 3, RowGap = 13;

        /// <summary>The halfway line between two boulevards, where the springs are, from either.</summary>
        public const double SpringD = StreetPitch * 0.5;

        /// <summary>
        /// The changing rooms (m), dug into the slope: a snow bank up to the eaves, which are BathLow over the snow
        /// there, then the house under a level roof, whose far end is so much further over it. Its middle stands BathOff
        /// from the middle of the court.
        /// </summary>
        public const double BathWidth = 8, BathRamp = 13, BathBody = 15, BathOff = 5.8, BathLow = 1.2;
        private const double BathChance = 0.55, BathFrom = 6;

        /// <summary>A planter kicker (m).</summary>
        public const double KickerWidth = 4.4, KickerLength = 7, KickerHeight = 1.15;

        /// <summary>A short handrail (m), straight at a breezeway.</summary>
        public const double RailLength = 18, RailOff = 1.6;

        /// <summary>A fire pit's stone ring (m across).</summary>
        public const double FirePitSize = 2.0;

        /// <summary>How far from its middle a post, a pole or a trunk is solid (m).</summary>
        public const double PoleHalf = 0.3;

        /// <summary>The gate's posts, from the middle of the street, and how far into the section it stands (m).</summary>
        public const double GateD = 7.9, GateV = 31;

        #endregion

        #region Streets

        /// <summary>The course x of boulevard number street.</summary>
        public static double StreetX(int street) => street * StreetPitch;

        /// <summary>The number of the boulevard nearest to x.</summary>
        public static int StreetOf(double x) => (int)Math.Floor(x / StreetPitch + 0.5);

        /// <summary>The top of crossing i (m into the section); block i is the CrossWidth below it.</summary>
        public static double CrossingV(int i) => FirstCrossing + i * BlockPitch;

        public static double BlockV(int i) => CrossingV(i) + CrossWidth;

        /// <summary>Is v (m into the section) in a crossing's strip, from its top to the first houses?</summary>
        public static bool InCrossing(double v)
        {
            double u = v - FirstCrossing;
            if (u < 0 || u >= BlockCount * BlockPitch) return false;
            return u - Math.Floor(u / BlockPitch) * BlockPitch < CrossWidth;
        }

        private static double Roll(int seed, int a, int b, int salt) => TerrainFeatures.U01(seed, a, b, salt);

        // One number for a side of a boulevard, and one for a block of one cycle's resort
        private static int SideKey(int street, int side) => street * 2 + (side > 0 ? 1 : 0);
        private static int BlockKey(int cycle, int block) => cycle * 16 + block;

        /// <summary>Do the apartments stand uphill of the low houses in this block?</summary>
        public static bool ApartmentsFirst(int seed, int cycle, int street, int side, int block)
        {
            return Roll(seed, SideKey(street, side), BlockKey(cycle, block), SaltOrder) < 0.42;
        }

        /// <summary>How far down a block the apartments begin and the low houses do (m).</summary>
        public static void RowsOf(bool apartmentsFirst, out double house, out double low)
        {
            house = RowInset + (apartmentsFirst ? 0 : ChaletLength + RowGap);
            low = RowInset + (apartmentsFirst ? HouseLength + RowGap : 0);
        }

        // Neighbours across the street, down it and over the springs never look the same
        public static int LookOf(int seed, int cycle, int street, int side, int block)
        {
            int first = (int)(Roll(seed, cycle, 0, SaltLook) * Looks);
            return (((first + block + SideKey(street, side)) % Looks) + Looks) % Looks;
        }

        /// <summary>
        /// The number of a shop's name (ResortWords.Shop takes it round its list): the shops of one boulevard follow
        /// each other through the list, so none comes twice on a ride down it.
        /// </summary>
        public static int ShopOf(int seed, int cycle, int street, int side, int block, bool chalet, int step)
        {
            int first = (int)(Roll(seed, street, cycle, SaltShop) * 1024);
            return first + (block * 2 + (side > 0 ? 1 : 0)) * ShopsPerSide + (chalet ? 2 + step : step / 2);
        }

        /// <summary>Shops with a name on one side of one block: two under the apartments and one in each low house.</summary>
        public const int ShopsPerSide = 2 + ChaletShops;

        /// <summary>What an item's shop on this step is called (ShopOf); Item is a Chalet or Apartments.</summary>
        public static int ShopOf(int seed, in ResortItem item, int step)
        {
            return ShopOf(seed, item.Cycle, item.Street, item.Side, item.Block, item.Kind == ResortItemKind.Chalet, step);
        }

        #endregion

        #region What is built

        private struct Area
        {
            public double MinX, MinZ, MaxX, MaxZ;
            public List<ResortItem> Output;

            public void Add(in ResortItem o)
            {
                if (o.X >= MinX && o.X < MaxX && o.Z >= MinZ && o.Z < MaxZ) Output.Add(o);
            }
        }

        /// <summary>Everything built whose middle is in [minX, maxX) x [minZ, maxZ), the springs too, added to output.</summary>
        public static void ItemsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<ResortItem> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || !(maxX - minX < 1e5) || !Reaches(minZ, maxZ)) return;
            var area = new Area { MinX = minX, MinZ = minZ, MaxX = maxX, MaxZ = maxZ, Output = output };
            int first = Math.Max(0, CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ))), last = CourseMap.CycleOf(maxZ);
            int k0 = (int)Math.Floor((minX - HouseOuterD) / StreetPitch) - 1, k1 = (int)Math.Ceiling((maxX + HouseOuterD) / StreetPitch);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double start = Start(cycle);
                if (start + StreetFrom >= maxZ || start + StreetTo <= minZ) continue;
                for (int k = k0; k <= k1; k++)
                {
                    if (minZ < start + FirstCrossing + 10) Square(area, seed, cycle, k, start);
                    for (int b = 0; b < BlockCount; b++)
                    {
                        double z = start + CrossingV(b);
                        if (z - 2 >= maxZ || z + BlockPitch <= minZ) continue;
                        Block(area, seed, cycle, k, b, z);
                    }
                }
            }
        }

        // The square at the top: the gate over the street, flags, a fire and a lit tree either side
        private static void Square(in Area area, int seed, int cycle, int k, double start)
        {
            double cx = StreetX(k);
            area.Add(new ResortItem { Kind = ResortItemKind.Gate, X = cx, Z = start + GateV, Width = GateD * 2, Length = 1, Cycle = cycle, Street = k, Block = -1 });
            for (int side = -1; side <= 1; side += 2)
            {
                var o = new ResortItem { Side = side, Cycle = cycle, Street = k, Block = -1 };
                area.Add(Put(o, ResortItemKind.Flags, cx + side * 19.5, start + 40, 8, 0.4, SideKey(k, side) & 3));
                area.Add(Put(o, ResortItemKind.Tree, cx + side * 43, start + 39, 1, 1, 0));
                area.Add(Put(o, ResortItemKind.FirePit, cx + side * 41, start + 58, FirePitSize, FirePitSize, 0));
                area.Add(Put(o, ResortItemKind.Tree, cx + side * 20, start + 60, 1, 1, 1));
            }
        }

        private static ResortItem Put(ResortItem o, ResortItemKind kind, double x, double z, double width, double length, int look)
        {
            o.Kind = kind;
            o.X = x;
            o.Z = z;
            o.Width = width;
            o.Length = length;
            o.Look = look;
            return o;
        }

        // The crossing at z and the block below it: both sides of boulevard k, and the court on its +x side
        private static void Block(in Area area, int seed, int cycle, int k, int b, double z)
        {
            double cx = StreetX(k), top = z + CrossWidth;
            var o = new ResortItem { Cycle = cycle, Street = k, Block = b };
            area.Add(Put(o, ResortItemKind.Street, cx, z + BlockPitch * 0.5, HouseD * 2, BlockPitch, 0));
            for (int way = 0; way < StreetSignalHead.Count; way++)
            {
                StreetSignalHead head = StreetPlans.Resort.Head(seed, cycle, k, b, way);
                area.Add(Put(o, ResortItemKind.Signal, head.PostX, head.Z, 0.4, 0.4, way));
            }

            for (int side = -1; side <= 1; side += 2)
            {
                o.Side = side;
                bool high = ApartmentsFirst(seed, cycle, k, side, b);
                RowsOf(high, out double house, out double low);
                house += top;
                low += top;
                area.Add(Put(o, ResortItemKind.Apartments, cx + side * CourtD, house + HouseLength * 0.5, HouseOuterD - HouseD, HouseLength, LookOf(seed, cycle, k, side, b)));
                area.Add(Put(o, ResortItemKind.Chalet, cx + side * (HouseD + ChaletOuterD) * 0.5, low + ChaletLength * 0.5, ChaletOuterD - HouseD, ChaletLength, LookOf(seed, cycle, k, side, b)));

                // Between the two houses: a tree by the pavement
                double gap = (high ? house + HouseLength : low + ChaletLength) + RowGap * 0.5;
                area.Add(Put(o, ResortItemKind.Tree, cx + side * 19, gap, 1, 1, 1));

                // Behind the low houses: a rail straight at the breezeway below, or a kicker where nothing
                // tall stands within a long jump below it
                if (!high) area.Add(Put(o, ResortItemKind.HandRail, cx + side * (CourtD - RailOff), low + 12 + RailLength * 0.5, 0.2, RailLength, 0));
                else if (b == BlockCount - 1 || !ApartmentsFirst(seed, cycle, k, side, b + 1))
                {
                    area.Add(Put(o, ResortItemKind.Kicker, cx + side * CourtD, low + 9 + KickerLength * 0.5, KickerWidth, KickerLength, 0));
                }
            }

            o.Side = 0;
            Court(area, seed, o, top);
        }

        // The court halfway to the next boulevard: the springs, their changing rooms, and a fire
        private static void Court(in Area area, int seed, ResortItem o, double top)
        {
            double cx = StreetX(o.Street) + SpringD;
            CourtOf(seed, o.Cycle, o.Street, o.Block, out bool bath, out int side);
            if (bath)
            {
                double length = BathRamp + BathBody;
                area.Add(Put(o, ResortItemKind.BathHouse, cx + side * BathOff, top + BathFrom + length * 0.5, BathWidth, length, side));
            }
            for (int i = 0; i < HotSpringLayout.PerCourt; i++)
            {
                if (!HotSpringLayout.TryPlace(seed, o.Cycle, o.Street, o.Block, i, bath, side, out double off, out double v)) continue;
                ResortItem pool = Put(o, ResortItemKind.Pool, cx + off, top + v, HotSpringLayout.Width, HotSpringLayout.Length, (o.Street * 3 + o.Block + i) & 3);
                pool.Index = i;
                area.Add(pool);
            }
            // Level with the last spring but over by the other wall
            HotSpringLayout.TryPlace(seed, o.Cycle, o.Street, o.Block, HotSpringLayout.PerCourt - 1, bath, side, out double last, out double lastV);
            area.Add(Put(o, ResortItemKind.FirePit, cx - Math.Sign(last) * 9.4, top + lastV + 3, FirePitSize, FirePitSize, 0));
        }

        /// <summary>The court on the +x side of a boulevard by one block: has it a bathhouse, and on which side is that (or the first spring)?</summary>
        public static void CourtOf(int seed, int cycle, int street, int block, out bool bath, out int side)
        {
            bath = Roll(seed, street, BlockKey(cycle, block), SaltBath) < BathChance;
            side = Roll(seed, street, BlockKey(cycle, block), SaltBathSide) < 0.5 ? -1 : 1;
        }

        #endregion

        #region What is solid

        private static readonly List<ResortItem> _items = new List<ResortItem>();

        /// <summary>Every solid thing that reaches into the rectangle, from the ground up, added to output. The breezeways are open.</summary>
        public static void SolidsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<ResortSolid> output)
        {
            if (output == null || !Reaches(minZ - HouseLength, maxZ + HouseLength)) return;
            _items.Clear();
            ItemsInRect(seed, minX - 18, minZ - HouseLength * 0.5 - 1, maxX + 18, maxZ + HouseLength * 0.5 + 1, _items);
            for (int i = 0; i < _items.Count; i++)
            {
                ResortItem o = _items[i];
                double half = o.Width * 0.5;
                switch (o.Kind)
                {
                    case ResortItemKind.Apartments:
                        Solid(output, o.Kind, o.X - half, o.X - PassHalf, o.MinZ, o.MaxZ, minX, minZ, maxX, maxZ);
                        Solid(output, o.Kind, o.X + PassHalf, o.X + half, o.MinZ, o.MaxZ, minX, minZ, maxX, maxZ);
                        break;
                    case ResortItemKind.Chalet:
                    case ResortItemKind.BathHouse:
                    case ResortItemKind.FirePit:
                        Solid(output, o.Kind, o.X - half, o.X + half, o.MinZ, o.MaxZ, minX, minZ, maxX, maxZ);
                        break;
                    case ResortItemKind.Tree:
                    case ResortItemKind.Signal:
                        Solid(output, o.Kind, o.X - PoleHalf, o.X + PoleHalf, o.Z - PoleHalf, o.Z + PoleHalf, minX, minZ, maxX, maxZ);
                        break;
                    case ResortItemKind.Gate:
                        for (int side = -1; side <= 1; side += 2)
                        {
                            double x = o.X + side * GateD;
                            Solid(output, o.Kind, x - 0.5, x + 0.5, o.Z - 0.5, o.Z + 0.5, minX, minZ, maxX, maxZ);
                        }
                        break;
                    case ResortItemKind.Flags:
                        for (int p = 0; p < FlagPoles; p++)
                        {
                            double x = o.X + (p - (FlagPoles - 1) * 0.5) * o.Width / (FlagPoles - 1);
                            Solid(output, o.Kind, x - PoleHalf, x + PoleHalf, o.Z - PoleHalf, o.Z + PoleHalf, minX, minZ, maxX, maxZ);
                        }
                        break;
                }
            }
        }

        /// <summary>Poles in a row of flags.</summary>
        public const int FlagPoles = 3;

        private static void Solid(List<ResortSolid> output, ResortItemKind kind, double x0, double x1, double z0, double z1,
            double minX, double minZ, double maxX, double maxZ)
        {
            if (x1 <= minX || x0 >= maxX || z1 <= minZ || z0 >= maxZ) return;
            output.Add(new ResortSolid { X0 = x0, X1 = x1, Z0 = z0, Z1 = z1, Kind = kind });
        }

        #endregion

        #region The folding signs

        /// <summary>Down a pavement there is at most one folding sign to a stretch this long (m), and never two within SignApart of each other.</summary>
        public const double SignStretch = 15, SignApart = 9;

        /// <summary>A folding sign (m): its board's half width.</summary>
        public const double SignHalf = 0.45;

        /// <summary>The two rows they stand in, out from the street's middle (m): by the kerb or in front of the shop.</summary>
        public const double SignNearFrom = 8.9, SignNearTo = 10.0, SignFarFrom = 12.4, SignFarTo = 13.4;

        private const double SignChance = 0.8;
        private const int SignsPerSide = (int)(BlockLength / SignStretch);

        /// <summary>
        /// The folding signs in [minX, maxX) x [minZ, maxZ), added to output: one to a stretch of pavement at
        /// most, on one of two rows, so the rest of the pavement's width is free beside every one.
        /// </summary>
        public static void SignsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<ResortSign> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || !(maxX - minX < 1e5) || !Reaches(minZ, maxZ)) return;
            int first = Math.Max(0, CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ))), last = CourseMap.CycleOf(maxZ);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double start = Start(cycle);
                for (int k = StreetOf(minX - HouseD); k <= StreetOf(maxX + HouseD); k++)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double cx = StreetX(k);
                        if (cx + side * SignNearFrom < minX && cx + side * SignFarTo < minX || cx + side * SignNearFrom >= maxX && cx + side * SignFarTo >= maxX) continue;
                        for (int b = 0; b < BlockCount; b++)
                        {
                            double top = start + BlockV(b);
                            if (top >= maxZ || top + BlockLength <= minZ) continue;
                            for (int i = 0; i < SignsPerSide; i++)
                            {
                                if (!TrySign(seed, cycle, k, side, b, i, top, out ResortSign sign)) continue;
                                if (sign.X >= minX && sign.X < maxX && sign.Z >= minZ && sign.Z < maxZ) output.Add(sign);
                            }
                        }
                    }
                }
            }
        }

        private static bool TrySign(int seed, int cycle, int k, int side, int b, int i, double top, out ResortSign sign)
        {
            sign = default;
            double z0 = top + i * SignStretch;
            int a = SideKey(k, side), at = BlockKey(cycle, b) * 16 + i;
            if (Roll(seed, a, at, SaltSign) >= SignChance) return false;
            double row = Roll(seed, a, at, SaltSignRow);
            double d = row < 0.5 ? SignNearFrom + (SignNearTo - SignNearFrom) * row * 2 : SignFarFrom + (SignFarTo - SignFarFrom) * (row - 0.5) * 2;
            int first = (int)(Roll(seed, a, cycle, SaltMessage) * 1024);
            sign = new ResortSign
            {
                X = StreetX(k) + side * d,
                Z = z0 + SignApart * 0.5 + (SignStretch - SignApart) * Roll(seed, a, at, SaltSignPlace),
                Message = first + b * SignsPerSide + i,
                Yaw = (float)(Roll(seed, a, at, SaltSignYaw) - 0.5) * 24f,
                Key = unchecked((((cycle * 512 + (a & 511)) * 4 + b) * SignsPerSide) + i)
            };
            return true;
        }

        private static readonly List<ResortSign> _signs = new List<ResortSign>();

        /// <summary>Is a folding sign within aside m to the side of (x, z) and up to below m further down the slope (or 1 m back up it)?</summary>
        public static bool NearSign(int seed, double x, double z, double aside, double below)
        {
            _signs.Clear();
            SignsInRect(seed, x - aside, z - 1, x + aside, z + below, _signs);
            return _signs.Count > 0;
        }

        #endregion

        #region Coins

        private const double CoinStep = TerrainFeatures.CoinTrailSpacing;

        // The line down a pavement between its two rows of signs, how far its coins swing off it, and how many there are
        private const double PavementMiddle = 11.2, CoinSwing = 0.6;
        private const int CoinsPerPavement = (int)(BlockLength / CoinStep);

        /// <summary>
        /// The coins laid in [minX, maxX) x [minZ, maxZ), added to output: a row through every other breezeway, two
        /// weaving down a pavement of each block, and one down the free side of every other court.
        /// </summary>
        public static void CoinsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TerrainFeatures.TrailCoin> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || !(maxX - minX < 1e5) || !Reaches(minZ, maxZ)) return;
            int first = Math.Max(0, CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ))), last = CourseMap.CycleOf(maxZ);
            for (int cycle = first; cycle <= last; cycle++)
            {
                double start = Start(cycle);
                for (int k = StreetOf(minX - StreetPitch); k <= StreetOf(maxX + StreetPitch); k++)
                {
                    double cx = StreetX(k);
                    for (int b = 0; b < BlockCount; b++)
                    {
                        double top = start + BlockV(b);
                        if (top >= maxZ || top + BlockLength <= minZ) continue;
                        int turn = b + k + cycle;
                        int side = (turn & 1) == 0 ? 1 : -1;
                        bool high = ApartmentsFirst(seed, cycle, k, side, b);
                        RowsOf(high, out double house, out _);
                        house += top;
                        for (int i = 0; i < 6; i++) Coin(cx + side * CourtD, house + 5 + i * CoinStep, minX, minZ, maxX, maxZ, output);

                        // Down the other pavement between its two rows of signs, swinging away from the one beside each coin: two rows
                        for (int i = 0; i < CoinsPerPavement; i++)
                        {
                            if (i == CoinsPerPavement / 2) continue;
                            double down = (i + 0.5) * CoinStep, d = PavementMiddle;
                            if (TrySign(seed, cycle, k, -side, b, (int)(down / SignStretch), top, out ResortSign sign)) d += Math.Abs(sign.X - cx) < d ? CoinSwing : -CoinSwing;
                            Coin(cx - side * d, top + down, minX, minZ, maxX, maxZ, output);
                        }

                        if ((turn & 2) != 0) continue;
                        CourtOf(seed, cycle, k, b, out bool bath, out int s);
                        for (int i = 0; i < HotSpringLayout.PerCourt; i++)
                        {
                            if (!HotSpringLayout.TryPlace(seed, cycle, k, b, i, bath, s, out double off, out double v)) continue;
                            for (int c = -1; c <= 1; c++) Coin(cx + SpringD - Math.Sign(off) * 3.5, top + v + c * CoinStep, minX, minZ, maxX, maxZ, output);
                        }
                    }
                }
            }
        }

        private static void Coin(double x, double z, double minX, double minZ, double maxX, double maxZ, List<TerrainFeatures.TrailCoin> output)
        {
            if (x >= minX && x < maxX && z >= minZ && z < maxZ) output.Add(new TerrainFeatures.TrailCoin { X = x, Z = z });
        }

        #endregion
    }
}
