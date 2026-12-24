using System;
using System.Collections.Generic;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The trick park above the Alpine Lodge (CourseSection.TrickPark), one to every lane
    /// (CourseMap.LodgeLane): its lines, its features and the fences that lead every rider to the
    /// lodge. The same park in every lane of every cycle, laid out once in lane metres (x from the
    /// lane's centre) and v, the metres into the section:
    /// - the entry arch at v 48, and at v 112 the gates of the three lines;
    /// - the jumps down the middle, six kickers with a table and a steeper landing each (CourseMap's
    ///   ParkLandings), spaced so that a rider at 60 to 100 km/h lands every one with the snow to
    ///   set up the next;
    /// - rails and boxes on the left, ending in a 100 m steel pipe; three more long rails beside them;
    /// - the half pipe on the right, then a spine and two wallrides, and a long rail beside it;
    /// - outside both, down either edge, a short line of its own: a stair rail, a rail that climbs and a box
    ///   on the left, forty metres of box and a parked snow cat on the right;
    /// - padded barrels to tap in the air beside the jumps and between two long rails;
    /// - a fence down each side from the line between two lanes to 40 m from the lane's centre, where
    ///   the lodge's own go on. No solid in between stands square to a rider coming straight down;
    /// - behind the fences, where two lanes' parks part, a field of tree stumps and snags: over the fence is
    ///   allowed, but it is a slow way round the park.
    /// Pure functions of the seed, the settings and the course position (metres, doubles), so
    /// every chunk agrees and a rebuilt chunk gets the same ones. Every question is asked for the whole
    /// mountain, so each turns away what is outside the section by z first, and answers for nothing
    /// when the settings are missing or switch the course's sections off.
    ///
    /// SectionLayouts asks all of these layouts at once and is part of TerrainFeatures.IsReserved
    /// and BlocksPark and of LiftLayout's own clear test: nothing here may ask any of those, nor
    /// the long rails' layout. The terrain's own rules (TerrainFeatures.IsReservedByTerrain), StructureLayout
    /// and TownLayout may be asked.
    /// </summary>
    public static class TrickParkLayout
    {
        /// <summary>The park's name, on its arch.</summary>
        public const string ParkName = "LOOSE ANTLER";

        /// <summary>Salts of this layout (TerrainFeatures.U01): 340 to 354 are the trick park's.</summary>
        public const int SaltFlag = 340;
        private const int SaltStumpX = 341, SaltStumpV = 342, SaltStumpWide = 343, SaltStumpHigh = 344;

        // ---- The fences ----------------------------------------------------------------------

        /// <summary>The fences stand this far from the lane's centre at the park's first metre and its last (m).</summary>
        public const double FenceTop = CourseMap.LodgeLanePitch * 0.5;
        public const double FenceFoot = 40;

        /// <summary>A fence's solid stands outward from that line and is this thick (m).</summary>
        public const double FenceThickness = 0.5;

        /// <summary>One panel of fence runs this far down the slope (m).</summary>
        public const double FencePanel = 8;

        /// <summary>The fences close in this much a metre (15 degrees).</summary>
        public const double FenceSlope = (FenceTop - FenceFoot) / CourseMap.TrickParkLength;

        // ---- The lines -----------------------------------------------------------------------

        /// <summary>The lines' centres, from the lane's (m): the jumps, the rails, the half pipe.</summary>
        public const double JumpX = 0;
        public const double RailX = -60;
        public const double SecondRailX = -82;
        public const double PipeX = 72;

        public const double ArchV = 48;
        public const double ArchHalf = 22;
        public const double GateV = 112;
        public const double GateHalf = 8;

        /// <summary>The board with arrows stands this far behind the point where two lanes' fences meet (m).</summary>
        public const double ArrowsV = 7;

        // The jump line: each kicker's lip and its size (0 small, 1 medium, 2 large)
        private static readonly double[] LipV = { 148, 236, 339, 443, 565, 687 };
        private static readonly int[] LipSize = { 0, 1, 1, 2, 2, 1 };

        // By size: how far the table below the lip runs to its knuckle, how high it stands over the
        // slope there, and how far the landing runs from the knuckle back to the slope
        private static readonly double[] TableRun = { 14, 22, 30 };
        private static readonly double[] TableRise = { 1.0, 2.0, 2.8 };
        private static readonly double[] LandingRun = { 30, 40, 50 };

        /// <summary>A landing is whole this far either side of the jump line, and gone at LandingReach (m).</summary>
        public const double LandingCore = 12;
        public const double LandingReach = 24;

        // ---- The half pipe -------------------------------------------------------------------

        /// <summary>The half pipe's first and last metre, and how far it takes to reach its full depth at each end (m).</summary>
        public const double PipeTop = 200;
        public const double PipeBottom = 440;
        public const double PipeRamp = 40;

        /// <summary>Across it, from its middle: the level floor, the lips, the edge of the deck beside each and the foot of the bank (m).</summary>
        public const double PipeFloor = 4;
        public const double PipeLip = 16;
        public const double PipeDeck = 22;
        public const double PipeReach = 38;

        /// <summary>From the floor to the lips, and how much of that is cut into the slope (m).</summary>
        public const double PipeDepth = 5.5;
        public const double PipeCut = 2.5;

        /// <summary>The takeoffs along the lips come in lengths of this (m).</summary>
        public const double PipeSlice = 32;

        // ---- The banks -----------------------------------------------------------------------

        /// <summary>A wallride's, and one side of a spine's, breadth in plan and its height (m); the last two thirds stand at 38 degrees.</summary>
        public const double BankWidth = 4.8;
        public const double BankHeight = 3.0;

        /// <summary>A bank rises out of the snow, and a spine goes back into it, over this many metres.</summary>
        public const double BankTwist = 9;

        // ---- The long rails ------------------------------------------------------------------

        /// <summary>One of the park's long rails, straight from its uphill end to its last metre, in lane metres.</summary>
        public readonly struct LongRail
        {
            public readonly RailLineLook Look;
            public readonly TrickParkLine Line;
            public readonly double X0, V0, X1, V1;

            public LongRail(RailLineLook look, TrickParkLine line, double x0, double v0, double x1, double v1)
            {
                Look = look;
                Line = line;
                X0 = x0;
                V0 = v0;
                X1 = x1;
                V1 = v1;
            }

            /// <summary>The square of the distance from (dx, v) to it.</summary>
            public double Distance2(double dx, double v)
            {
                double rx = X1 - X0, rv = V1 - V0;
                double t = Math.Max(0, Math.Min(1, ((dx - X0) * rx + (v - V0) * rv) / (rx * rx + rv * rv)));
                double ox = dx - X0 - t * rx, ov = v - V0 - t * rv;
                return ox * ox + ov * ov;
            }
        }

        // First the 100 m steel pipe the rail line ends in. The fence and the cable follow each other with 30 m
        // to hop from one to the next, and the logs go on from there beside the steel pipe
        private static readonly LongRail[] Longs =
        {
            new LongRail(RailLineLook.Pipe, TrickParkLine.Rails, -58, 530, -46, 629),
            new LongRail(RailLineLook.SplitRailFence, TrickParkLine.Rails, -112, 250, -112, 350),
            new LongRail(RailLineLook.SteelCable, TrickParkLine.Rails, -112, 380, -100, 500),
            new LongRail(RailLineLook.BoulderLogs, TrickParkLine.Rails, -88, 520, -68, 610),
            new LongRail(RailLineLook.Pipe, TrickParkLine.Pipe, 124, 235, 118, 345)
        };

        /// <summary>The number of long rails in a park, and rail i of them.</summary>
        public static int LongRailCount => Longs.Length;
        public static LongRail LongRailAt(int i) => Longs[i];

        // The rail line's own dashes run on down to the steel pipe and along it
        private static double RailLineX(double v)
        {
            LongRail steel = Longs[0];
            return v < steel.V0 ? RailX : RailX + (v - steel.V0) * (steel.X1 - steel.X0) / (steel.V1 - steel.V0);
        }

        // ---- The outer lines -----------------------------------------------------------------

        /// <summary>
        /// The short lines down the park's edges, outside the long rails (m from the lane's centre). The side
        /// kickers throw their riders in above them.
        /// </summary>
        public const double OuterLeftX = -136;
        public const double OuterRightX = 140;

        // ---- Behind the fences ---------------------------------------------------------------

        /// <summary>
        /// The stumps stand in rows across the wedge between two lanes' fences. StumpRows of them from
        /// StumpTop down, StumpRow apart, are the field: a quarter of a stump's place, half and three quarters
        /// shift them against each other, so that hardly a straight line comes through, and between any two in a row
        /// stay more than four metres. Whoever threads it at 30 km/h all but always comes through, at 100 km/h
        /// one good rider in three. Below it a thinner row every ThinRow as far as ThinBottom, where the crest's
        /// trees begin and the crags have their room.
        /// </summary>
        public const double StumpTop = 26;
        public const double StumpRow = 9;
        public const int StumpRows = 19;
        public const double StumpPitch = 7;
        public const double ThinRow = 50;
        public const double ThinPitch = 19;
        public const double ThinBottom = 400;

        /// <summary>
        /// Whoever comes down right behind a fence has this much free snow (m), but for a snag close to it in every
        /// third row: along the fence is no way through either.
        /// </summary>
        public const double StumpClear = 3.5;
        public const double SnagClear = 1.9;

        // By row, the share of a place it is shifted
        private static readonly double[] StumpShift = { 0, 0.5, 0.25, 0.75 };

        /// <summary>The first lamps down each fence, all along the field, carry a board that says what is behind it.</summary>
        public const int StumpSigns = 4;

        /// <summary>The widest a stump is (its radius, m).</summary>
        public const double StumpWidest = 0.8;

        /// <summary>One stump by where it is in the wedge between two lanes: w metres right of the line halfway between them.</summary>
        private readonly struct Standing
        {
            public readonly double W, V, Radius;

            public Standing(double w, double v, double radius)
            {
                W = w;
                V = v;
                Radius = radius;
            }
        }

        // The whole park once, x from the lane's centre and z from the section's first metre
        private static readonly TrickParkItem[] Plan = Lay();

        // What keeps a pickup away: x0, x1, v0, v1 of each feature with its run-up and landing
        private static readonly double[][] Taken = Rooms();

        // What a rider cannot stand in or on: x0, x1, v0, v1 of each solid
        private static readonly double[][] Solid = Solids();

        // Both lanes' stumps, on either side of the line between them
        private static readonly Standing[] Field = Stumps();

        // Its coins, in lane metres
        private static readonly TrickParkCoin[] CoinPlan = LayCoins();

        /// <summary>How far the fences stand from the lane's centre, v metres into the park (m).</summary>
        public static double FenceHalf(double v)
        {
            return FenceTop - FenceSlope * v;
        }

        /// <summary>The number of kickers in the jump line.</summary>
        public static int JumpCount => LipV.Length;

        /// <summary>Kicker i's lip, in metres into the park, and its size.</summary>
        public static double JumpLip(int i, out int size)
        {
            size = LipSize[i];
            return LipV[i];
        }

        /// <summary>How far the table runs from a kicker's lip to its knuckle, by the kicker's size (m).</summary>
        public static double TableLength(int size) => TableRun[size];

        /// <summary>How far the landing runs from the knuckle back to the slope, by the kicker's size (m).</summary>
        public static double LandingLength(int size) => LandingRun[size];

        /// <summary>How high the tables and landings of the jump line stand over the slope, v metres into the park (m).</summary>
        public static double LandingAt(double v)
        {
            for (int i = 0; i < LipV.Length; i++)
            {
                double u = v - LipV[i];
                if (u <= 0) return 0;
                int size = LipSize[i];
                double table = TableRun[size], landing = LandingRun[size];
                if (u >= table + landing) continue;
                return TableRise[size] * (u < table
                    ? TerrainFeatures.Smooth(0, table, u)
                    : 1 - TerrainFeatures.Smooth(table, table + landing, u));
            }
            return 0;
        }

        /// <summary>The half pipe's height over the slope, u metres from its middle, where it is at its full depth (m).</summary>
        public static double PipeProfile(double u)
        {
            u = Math.Abs(u);
            if (u <= PipeFloor) return -PipeCut;
            if (u < PipeLip)
            {
                double t = (u - PipeFloor) / (PipeLip - PipeFloor);
                return -PipeCut + PipeDepth * t * t;
            }
            if (u <= PipeDeck) return PipeDepth - PipeCut;
            return (PipeDepth - PipeCut) * (1 - TerrainFeatures.Smooth(PipeDeck, PipeReach, u));
        }

        // ---- What stands where ---------------------------------------------------------------

        /// <summary>Whether the settings have the course's sections, and so the park.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Sections;

        /// <summary>
        /// Adds everything of the park whose anchor lies in the course rectangle [minX, maxX) x
        /// [minZ, maxZ) to output (not cleared first), in a fixed order; returns how many.
        /// </summary>
        public static int ItemsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<TrickParkItem> output)
        {
            if (!Enabled(s) || output == null || !(maxX > minX) || !(maxZ > minZ) || maxZ <= CourseMap.HighCountryZ) return 0;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return 0;

            int before = output.Count;
            int c0 = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)), c1 = CourseMap.CycleOf(maxZ);
            for (int c = c0; c <= c1; c++)
            {
                double start = CourseMap.SectionStart(CourseSection.TrickPark, c);
                if (maxZ <= start || minZ >= start + CourseMap.TrickParkLength) continue;

                int k0 = (int)Math.Floor(minX / CourseMap.LodgeLanePitch + 0.5), k1 = (int)Math.Floor(maxX / CourseMap.LodgeLanePitch + 0.5);
                for (int k = k0; k <= k1; k++)
                {
                    double centre = k * CourseMap.LodgeLanePitch;
                    for (int i = 0; i < Plan.Length; i++)
                    {
                        TrickParkItem item = Plan[i];
                        item.X += centre;
                        item.Z += start;
                        if (item.X < minX || item.X >= maxX || item.Z < minZ || item.Z >= maxZ) continue;
                        output.Add(item);
                    }
                }
            }
            return output.Count - before;
        }

        /// <summary>
        /// Adds the park's coins in [minX, maxX) x [minZ, maxZ) to output (not cleared first): an arc over
        /// each kicker's table, along the way a rider who pops at 80 km/h flies, a line that swings from
        /// wall to wall down the half pipe, a trail to each outer line and on over it, and a few along every long
        /// rail but the steel pipe. Returns how many.
        /// </summary>
        public static int CoinsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<TrickParkCoin> output)
        {
            if (!Enabled(s) || output == null || !(maxX > minX) || !(maxZ > minZ) || maxZ <= CourseMap.HighCountryZ) return 0;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return 0;

            int before = output.Count;
            int c0 = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)), c1 = CourseMap.CycleOf(maxZ);
            for (int c = c0; c <= c1; c++)
            {
                double start = CourseMap.SectionStart(CourseSection.TrickPark, c);
                if (maxZ <= start || minZ >= start + CourseMap.TrickParkLength) continue;

                int k0 = (int)Math.Floor(minX / CourseMap.LodgeLanePitch + 0.5), k1 = (int)Math.Floor(maxX / CourseMap.LodgeLanePitch + 0.5);
                for (int k = k0; k <= k1; k++)
                {
                    double centre = k * CourseMap.LodgeLanePitch;
                    for (int i = 0; i < CoinPlan.Length; i++)
                    {
                        TrickParkCoin coin = CoinPlan[i];
                        coin.X += centre;
                        coin.Z += start;
                        if (coin.X < minX || coin.X >= maxX || coin.Z < minZ || coin.Z >= maxZ) continue;
                        output.Add(coin);
                    }
                }
            }
            return output.Count - before;
        }

        private static TrickParkCoin[] LayCoins()
        {
            var coins = new List<TrickParkCoin>();
            for (int i = 0; i < LipV.Length; i++)
            {
                for (int n = 1; n <= ArcCoins; n++)
                {
                    double u = TableRun[LipSize[i]] * n / ArcCoins;
                    AddCoin(coins, JumpX, LipV[i] + u, ArcLift(LipSize[i], u) - LandingAt(LipV[i] + u));
                }
            }
            for (double v = PipeTop + PipeRamp; v <= PipeBottom - PipeRamp; v += PipeCoinStep)
            {
                double swing = Math.Sin((v - PipeTop - PipeRamp) / PipeCoinSwing * 2 * Math.PI);
                AddCoin(coins, PipeX + swing * (PipeLip - 3), v, 0);
            }

            // From where the side kickers throw their riders to the head of each outer line, and from piece to
            // piece of it: off the climbing rail's end along the way down, and over the snow cat's roof
            for (int i = 0; i < 4; i++)
            {
                AddCoin(coins, OuterLeftX - 0.9 * (3 - i), 208 + 11 * i, 0);
                AddCoin(coins, OuterRightX - 0.6 * (3 - i), 208 + 11 * i, 0);
            }
            AddCoin(coins, OuterLeftX, 290, 0);
            AddCoin(coins, OuterLeftX, 302, 0);
            AddCoin(coins, OuterLeftX, 336, 2.4);
            AddCoin(coins, OuterLeftX, 342, 1.6);
            AddCoin(coins, OuterRightX, 299, 0);
            AddCoin(coins, OuterRightX, 311, 0);
            AddCoin(coins, OuterRightX, CatV + 7, 1.6);
            AddCoin(coins, OuterRightX, CatV + 10, 1.6);

            // Along the long rails at a rider's height on them, and across the gap between the fence and the cable
            for (int i = 1; i < Longs.Length; i++)
            {
                LongRail rail = Longs[i];
                for (int n = 1; n <= LongRailCoins; n++)
                {
                    double t = n / (LongRailCoins + 1.0);
                    AddCoin(coins, rail.X0 + (rail.X1 - rail.X0) * t, rail.V0 + (rail.V1 - rail.V0) * t, RailLineLooks.Height(rail.Look));
                }
            }
            AddCoin(coins, Longs[1].X1, Longs[1].V1 + 6, 1.6);
            AddCoin(coins, Longs[2].X0, Longs[2].V0 - 10, 0.6);
            return coins.ToArray();
        }

        /// <summary>Coins along each long rail but the steel pipe.</summary>
        public const int LongRailCoins = 4;

        /// <summary>Coins over each kicker's table, and the metres between the half pipe's and from wall to wall and back.</summary>
        public const int ArcCoins = 5;
        public const double PipeCoinStep = 8;
        public const double PipeCoinSwing = 80;

        // How high a rider who pops off a lip at 80 km/h is over the bare slope, u metres past it: the
        // pop's height by the kicker's size (its 2 m and the ramp's 1, 2 or 4), gravity 20
        private static double ArcLift(int size, double u)
        {
            double speed = 80 / 3.6 + (size == 0 ? 0 : size == 1 ? 10 / 3.6 : 20 / 3.6);
            double up = Math.Sqrt(40 * (size == 0 ? 3 : size == 1 ? 4 : 6));
            double t = u / speed;
            return TrickParkShapes.LipOverSnow(size) + (up + CourseMap.TrickParkGrade * speed) * t - 10 * t * t;
        }

        private static void AddCoin(List<TrickParkCoin> coins, double x, double v, double lift)
        {
            coins.Add(new TrickParkCoin { X = x, Z = v, Lift = Math.Max(0, lift) });
        }

        /// <summary>
        /// How packed the park's groomed snow is at course (x, z), 0 to 1 (GroundTint): all of it between
        /// the fences, easing in below the arch and out over the last metres.
        /// </summary>
        public static double Packed(double x, double z)
        {
            if (!Within(x, z, out double dx, out double v)) return 0;
            return TerrainFeatures.Smooth(0, 60, v) * (1 - TerrainFeatures.Smooth(CourseMap.TrickParkLength - 30, CourseMap.TrickParkLength, v))
                * (1 - TerrainFeatures.Smooth(FenceHalf(v) - 6, FenceHalf(v), Math.Abs(dx)));
        }

        // ---- What keeps off ------------------------------------------------------------------

        /// <summary>
        /// True where scattered things must not stand: everywhere between the park's fences and on them, in the field
        /// of stumps behind them and close to each one below it. Part of TerrainFeatures.IsReserved.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || !Within(x, z, out double dx, out double v)) return false;
            return Math.Abs(dx) < FenceHalf(v) + 3 || AmongStumps(dx, v);
        }

        // Behind the fences: anywhere in the field, and by a stump of a row below it
        private static bool AmongStumps(double dx, double v)
        {
            const double room = 2, reach = StumpJitterV + StumpWidest + room;
            double last = StumpTop + (StumpRows - 1) * StumpRow;
            if (v < last + reach) return v > StumpTop - reach;
            double row = Math.Round((v - last) / ThinRow);
            return Math.Abs(v - last - row * ThinRow) < reach && last + row * ThinRow <= ThinBottom && OnStump(dx, v, room);
        }

        /// <summary>
        /// True where something this wide (its radius, m) on the snow at course (x, z) touches a stump or a snag behind
        /// the fences: the avalanche's boulders break there.
        /// </summary>
        public static bool BlocksStump(int seed, TerrainFeatureSettings s, double x, double z, double radius)
        {
            if (!Enabled(s) || !Within(x, z, out double dx, out double v)) return false;
            if (Math.Abs(dx) + radius < FenceHalf(v)) return false;
            return OnStump(dx, v, radius);
        }

        private static bool OnStump(double dx, double v, double radius)
        {
            return Among(OffLine(dx), v, radius);
        }

        private static bool Among(double w, double v, double radius)
        {
            for (int i = 0; i < Field.Length; i++)
            {
                double ow = Field[i].W - w, ov = Field[i].V - v, reach = Field[i].Radius + radius;
                if (ow * ow + ov * ov < reach * reach) return true;
            }
            return false;
        }

        // Metres right of the line halfway between the lane dx is measured in and its neighbour on that side
        private static double OffLine(double dx) => dx < 0 ? dx + FenceTop : dx - FenceTop;

        /// <summary>
        /// Something runs from (fromX, fromZ) for (toX, toZ) and a stump stands on the straight line, less than 30 m
        /// ahead: true with a place beside it to run for first, on the side the line passes on already. False when the
        /// way is free, and for who runs for somebody at that stump. CragLayout.TryWayRound for the park.
        /// </summary>
        public static bool TryWayRound(int seed, TerrainFeatureSettings s, double fromX, double fromZ, double toX, double toZ, out double x, out double z)
        {
            const double lookAhead = 30, wayClear = 1.8, brush = 1;
            x = toX;
            z = toZ;
            double dx = toX - fromX, dz = toZ - fromZ, far = Math.Sqrt(dx * dx + dz * dz);
            if (!Enabled(s) || !(far > 1) || !(far < 1e6) || !Within(fromX, fromZ, out double lane, out double v)) return false;
            if (Math.Abs(lane) + lookAhead < FenceHalf(v)) return false;
            dx /= far;
            dz /= far;

            // The field's own frame, moved out to course metres
            double line = fromX - OffLine(lane), start = fromZ - v;
            double nearest = Math.Min(far, lookAhead);
            bool found = false;
            for (int i = 0; i < Field.Length; i++)
            {
                double sx = line + Field[i].W, sz = start + Field[i].V, reach = Field[i].Radius + brush;
                double along = (sx - fromX) * dx + (sz - fromZ) * dz, off = (sx - fromX) * dz - (sz - fromZ) * dx;
                if (along <= 0 || along >= nearest || Math.Abs(off) >= reach) continue;
                if ((sx - toX) * (sx - toX) + (sz - toZ) * (sz - toZ) < reach * reach) continue;
                nearest = along;
                found = true;
                double way = off > 0 ? -1 : 1;
                double aside = Field[i].Radius + wayClear;
                // A snag close to the fence may have its neighbour on that side: then round the other
                if (Among(OffLine(lane) + sx + way * dz * aside - fromX, sz - way * dx * aside - start, brush)) way = -way;
                x = sx + way * dz * aside;
                z = sz - way * dx * aside;
            }
            return found;
        }

        /// <summary>IsReserved with room round it: the mountain's own park lines keep off, from their landings above the park to behind its fences.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || z < CourseMap.HighCountryZ) return false;
            if (IsReserved(seed, s, x, z)) return true;
            return Within(x, z + 40, out _, out _) || (Within(x, z, out double dx, out double v) && Math.Abs(dx) < FenceHalf(v) + 14);
        }

        /// <summary>
        /// True where no pickup may go: inside or on a feature or a fence, in its run-up or on its landing.
        /// </summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || !Within(x, z, out double dx, out double v)) return false;
            double inside = FenceHalf(v) - Math.Abs(dx);
            if (inside < 5) return true;

            for (int i = 0; i < Taken.Length; i++)
            {
                double[] room = Taken[i];
                if (dx > room[0] && dx < room[1] && v > room[2] && v < room[3]) return true;
            }
            return false;
        }

        /// <summary>
        /// True where a rider may not be put down on the snow: within RiderRelocation.Reach of something solid
        /// (a fence, a post's pad, a kicker, a box, a rail, a bank, a snow cat, a stump). The half pipe, the landings and
        /// the snow between the stumps are open; where the pipe's walls are too steep to stand on is the snow's own business
        /// (RiderRelocation.MinSnowUp).
        /// </summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || !Within(x, z, out double dx, out double v)) return false;

            const double room = RiderRelocation.Reach;
            double inside = (FenceHalf(v) - Math.Abs(dx)) / Math.Sqrt(1 + FenceSlope * FenceSlope);
            if (inside < room && inside > -FenceThickness - room) return true;
            if (inside < 0 && OnStump(dx, v, room)) return true;

            for (int i = 0; i < Solid.Length; i++)
            {
                double[] box = Solid[i];
                double ox = Math.Max(0, Math.Max(box[0] - dx, dx - box[1])), ov = Math.Max(0, Math.Max(box[2] - v, v - box[3]));
                if (ox * ox + ov * ov < room * room) return true;
            }

            for (int i = 0; i < Longs.Length; i++)
            {
                if (Longs[i].Distance2(dx, v) < (room + 0.35) * (room + 0.35)) return true;
            }
            return false;
        }

        /// <summary>
        /// Adds the park's long grind lines (LongRailAt) to output (not cleared first): those whose top end stands in
        /// the course rectangle [minX, maxX) x [minZ, maxZ), so neighbouring chunks never both have one.
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            if (!Enabled(s) || output == null || !(maxX > minX) || !(maxZ > minZ) || maxZ <= CourseMap.HighCountryZ) return;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return;

            int c0 = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)), c1 = CourseMap.CycleOf(maxZ);
            for (int c = c0; c <= c1; c++)
            {
                double start = CourseMap.SectionStart(CourseSection.TrickPark, c);
                for (int i = 0; i < Longs.Length; i++)
                {
                    LongRail rail = Longs[i];
                    double z = start + rail.V0;
                    if (z < minZ || z >= maxZ) continue;

                    int k0 = (int)Math.Floor((minX - rail.X0) / CourseMap.LodgeLanePitch), k1 = (int)Math.Ceiling((maxX - rail.X0) / CourseMap.LodgeLanePitch);
                    for (int k = k0; k <= k1; k++)
                    {
                        double centre = k * CourseMap.LodgeLanePitch;
                        if (centre + rail.X0 < minX || centre + rail.X0 >= maxX) continue;
                        output.Add(RailLineSpec.Straight(rail.Look, centre + rail.X0, z, centre + rail.X1, start + rail.V1));
                    }
                }
            }
        }

        // Where course (x, z) is in its park: x from the lane's centre and metres into the section
        private static bool Within(double x, double z, out double dx, out double v)
        {
            dx = v = 0;
            if (!(z >= CourseMap.HighCountryZ) || z > 1e7 || double.IsNaN(x) || Math.Abs(x) > 1e7) return false;
            v = z - CourseMap.SectionStart(CourseSection.TrickPark, CourseMap.CycleOf(z));
            if (v < 0 || v >= CourseMap.TrickParkLength) return false;
            dx = x - CourseMap.LodgeLane(x);
            return true;
        }

        // ---- The plan ------------------------------------------------------------------------

        private static TrickParkItem[] Lay()
        {
            var plan = new List<TrickParkItem>();

            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Arch, X = 0, Z = ArchV, Half = ArchHalf });
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Gate, Line = TrickParkLine.Jumps, X = JumpX, Z = GateV, Half = GateHalf });
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Gate, Line = TrickParkLine.Rails, X = RailX, Z = GateV, Half = GateHalf });
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Gate, Line = TrickParkLine.Pipe, X = PipeX, Z = GateV, Half = GateHalf });

            // The jumps, and a small kicker each side that throws riders from the park's edges in toward the lines
            for (int i = 0; i < LipV.Length; i++) AddKicker(plan, JumpX, LipV[i], 0, LipSize[i]);
            AddKicker(plan, -152, 136, 12, 0);
            AddKicker(plan, 152, 136, -12, 0);

            // The rails and boxes: a line of six and a second of three beside it
            AddBox(plan, TrickParkLine.Rails, RailX, 150, TrickParkShapes.FunBox);
            AddRail(plan, RailX, 202, TrickParkShapes.DownRail);
            AddBox(plan, TrickParkLine.Rails, RailX, 264, TrickParkShapes.LongBox);
            AddRail(plan, RailX, 330, TrickParkShapes.KinkRail);
            AddBox(plan, TrickParkLine.Rails, RailX, 402, TrickParkShapes.DownBox);
            AddRail(plan, RailX, 464, TrickParkShapes.RainbowRail);
            AddRail(plan, SecondRailX, 234, TrickParkShapes.RainbowRail);
            AddBox(plan, TrickParkLine.Rails, SecondRailX, 306, TrickParkShapes.FunBox);
            AddRail(plan, SecondRailX, 372, TrickParkShapes.DownRail);
            AddBox(plan, TrickParkLine.Rails, SecondRailX, 426, TrickParkShapes.CakeBox);

            // The outer lines, down either edge
            AddRail(plan, OuterLeftX, 250, TrickParkShapes.StairRail);
            AddRail(plan, OuterLeftX, 312, TrickParkShapes.UpRail);
            AddBox(plan, TrickParkLine.Rails, OuterLeftX, 362, TrickParkShapes.FunBox);
            AddBox(plan, TrickParkLine.Pipe, OuterRightX, 250, TrickParkShapes.FlatBox);
            plan.Add(new TrickParkItem
            {
                Kind = TrickParkItemKind.SnowCat, Line = TrickParkLine.Jumps, X = OuterRightX, Z = CatV,
                Size = TrickParkShapes.CatDeck, Length = TrickParkShapes.BoxLength(TrickParkShapes.CatDeck)
            });

            // The barrels: a pair on the table of every second jump, off the way of whoever pops and under whoever
            // rolls off the lip, and one after each of two long rails
            for (int i = 1; i < LipV.Length; i += 2)
            {
                double v = LipV[i] + TableRun[LipSize[i]] * 0.55;
                AddBonk(plan, TrickParkLine.Jumps, JumpX - BonkAside, v);
                AddBonk(plan, TrickParkLine.Jumps, JumpX + BonkAside, v);
            }
            AddBonk(plan, TrickParkLine.Rails, Longs[1].X1, Longs[1].V1 + 13);
            AddBonk(plan, TrickParkLine.Pipe, Longs[4].X1, Longs[4].V1 + 12);

            // The half pipe's line: a box to start on, the pipe's lips, then the spine and the wallrides
            AddBox(plan, TrickParkLine.Pipe, PipeX, 148, TrickParkShapes.LongBox);
            int slices = (int)Math.Floor((PipeBottom - PipeTop - PipeRamp) / PipeSlice + 0.5);
            double first = (PipeTop + PipeBottom - slices * PipeSlice) * 0.5;
            for (int i = 0; i < slices; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    plan.Add(new TrickParkItem
                    {
                        Kind = TrickParkItemKind.PipeLip, Line = TrickParkLine.Pipe, Side = side, Length = PipeSlice,
                        X = PipeX + side * PipeLip, Z = first + (i + 0.5) * PipeSlice
                    });
                }
            }
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Spine, Line = TrickParkLine.Pipe, X = 62, Z = 478, Length = 32, Side = 1 });
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Wallride, Line = TrickParkLine.Pipe, X = 58, Z = 552, Length = 26, Side = 1 });
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Wallride, Line = TrickParkLine.Pipe, X = 44, Z = 630, Length = 26, Side = 1 });

            // The fences, and the lamps behind them
            int panels = (int)Math.Round(CourseMap.TrickParkLength / FencePanel);
            double lean = Math.Atan(FenceSlope) * 180 / Math.PI;
            for (int i = 0; i < panels; i++)
            {
                double v = (i + 0.5) * FencePanel;
                for (int side = -1; side <= 1; side += 2)
                {
                    plan.Add(new TrickParkItem
                    {
                        Kind = TrickParkItemKind.Fence, X = side * FenceHalf(v), Z = v, Side = side, Yaw = -side * lean,
                        Length = FencePanel, Size = i, Line = LineOf(i / 4)
                    });
                }
            }
            for (int i = 0; i < 12; i++)
            {
                double v = 28 + i * 64;
                for (int side = -1; side <= 1; side += 2)
                {
                    plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Lamp, X = side * (FenceHalf(v) + 1.2), Z = v, Side = side, Size = i < StumpSigns ? 1 : 0 });
                }
            }
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Arrows, X = -FenceTop, Z = ArrowsV, Side = 1 });

            LayStumps(plan);
            LayFlags(plan);

            // Dashes down both sides of each line wherever nothing else of it stands
            LayDashes(plan, TrickParkLine.Jumps, v => JumpX, 8, GateV + 10, LipV[LipV.Length - 1] + 80);
            LayDashes(plan, TrickParkLine.Rails, RailLineX, 5.5, GateV + 10, Longs[0].V0 - 16);
            LayDashes(plan, TrickParkLine.Pipe, PipeLineX, 7, GateV + 10, 720);
            LayDashes(plan, TrickParkLine.Rails, v => OuterLeftX, 5, 214, 360);
            LayDashes(plan, TrickParkLine.Pipe, v => OuterRightX, 5, 214, 320);
            return plan.ToArray();
        }

        /// <summary>The snow cat's first metre, down the right outer line.</summary>
        public const double CatV = 324;

        // The barrels on the tables stand this far either side of the jumps' middle
        private const double BonkAside = 4.2;

        private static void AddBonk(List<TrickParkItem> plan, TrickParkLine line, double x, double v)
        {
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Bonk, Line = line, X = x, Z = v });
        }

        // How far a stump stands off its place in the row, across and along
        private const double StumpJitterX = 0.6, StumpJitterV = 1.4;

        // The stumps of the whole wedge between two lanes, each laid by the lane whose side of the middle line it is on:
        // w is metres right of that line, so the lane left of it has the negative ones at its own right edge
        private static void LayStumps(List<TrickParkItem> plan)
        {
            double last = StumpTop + (StumpRows - 1) * StumpRow;
            for (int row = 0; row < StumpRows; row++) LayStumpRow(plan, row, StumpTop + row * StumpRow, StumpPitch);
            for (int row = StumpRows; last + (row - StumpRows + 1) * ThinRow <= ThinBottom; row++)
            {
                LayStumpRow(plan, row, last + (row - StumpRows + 1) * ThinRow, ThinPitch);
            }
        }

        private static void LayStumpRow(List<TrickParkItem> plan, int row, double middle, double pitch)
        {
            bool thin = row >= StumpRows;
            for (int k = -40; k <= 40; k++)
            {
                double w = (k + StumpShift[row & 3]) * pitch + (TerrainFeatures.U01(0, row, k, SaltStumpX) * 2 - 1) * StumpJitterX;
                double v = middle + (TerrainFeatures.U01(0, row, k, SaltStumpV) * 2 - 1) * StumpJitterV;
                if (Math.Abs(w) > FenceTop - FenceHalf(v) - StumpClear) continue;
                AddStump(plan, row, k, w, v, ((k + 2 * row) & 3) == 0);
            }
            if (thin || row % 3 != 1) return;
            for (int side = -1; side <= 1; side += 2) AddStump(plan, row, 100 * side, side * (FenceTop - FenceHalf(middle) - SnagClear), middle, true);
        }

        private static void AddStump(List<TrickParkItem> plan, int row, int k, double w, double v, bool snag)
        {
            double wide = TerrainFeatures.U01(0, row, k, SaltStumpWide), high = TerrainFeatures.U01(0, row, k, SaltStumpHigh);
            plan.Add(new TrickParkItem
            {
                Kind = TrickParkItemKind.Stump,
                X = w < 0 ? FenceTop + w : w - FenceTop,
                Z = v,
                Side = w < 0 ? 1 : -1,
                Size = snag ? 1 : 0,
                Half = snag ? 0.42 + 0.16 * wide : 0.5 + (StumpWidest - 0.5) * wide,
                // A snag's top shows over the fence from inside the park
                Height = snag ? 3.8 + 1.8 * high : 0.65 + 0.45 * high,
                Yaw = 360 * high
            });
        }

        private static Standing[] Stumps()
        {
            var field = new List<Standing>();
            for (int i = 0; i < Plan.Length; i++)
            {
                if (Plan[i].Kind == TrickParkItemKind.Stump) field.Add(new Standing(OffLine(Plan[i].X), Plan[i].Z, Plan[i].Half));
            }
            return field.ToArray();
        }

        /// <summary>The middle of the half pipe's line v metres into the park: straight down the pipe, then in past the spine and the wallrides.</summary>
        public static double PipeLineX(double v)
        {
            return PipeX + (RunOutX - PipeX) * TerrainFeatures.Smooth(PipeBottom - 20, 720, v);
        }

        /// <summary>Where the half pipe's line comes out at the park's foot, from the lane's centre (m).</summary>
        public const double RunOutX = 30;

        /// <summary>The dashes along the lines: how long each is, and how far from the start of one to the next (m).</summary>
        public const double DashLength = 6;
        public const double DashStep = 14;

        private static void LayDashes(List<TrickParkItem> plan, TrickParkLine line, Func<double, double> middle, double half, double from, double until)
        {
            for (double v = from; v < until; v += DashStep)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    double x = middle(v) + side * half;
                    if (Crowded(plan, x, v)) continue;
                    plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Dash, Line = line, X = x, Z = v, Length = DashLength, Side = side });
                }
            }
        }

        // Whether a dash at (x, v) would run up against a feature, a landing's own lines or the half pipe
        private static bool Crowded(List<TrickParkItem> plan, double x, double v)
        {
            const double ends = DashLength * 0.5 + 1;
            if (Math.Abs(x - PipeX) < PipeReach && v > PipeTop - 4 && v < PipeBottom + 4) return true;
            for (int i = 0; i < plan.Count; i++)
            {
                TrickParkItem t = plan[i];
                double above = 0, below = t.Length, half = 0;
                switch (t.Kind)
                {
                    case TrickParkItemKind.Kicker:
                        above = TrickParkShapes.DeckRun(t.Size);
                        below = t.Yaw == 0 ? TableRun[t.Size] + LandingRun[t.Size] : 0;
                        half = LandingCore;
                        break;
                    case TrickParkItemKind.Box: half = 4; break;
                    case TrickParkItemKind.SnowCat: half = 6; break;
                    case TrickParkItemKind.Rail: half = 1.5; break;
                    case TrickParkItemKind.Spine: half = BankWidth + 1; break;
                    case TrickParkItemKind.Wallride: half = BankWidth + 2; break;
                    default: continue;
                }
                if (Math.Abs(x - t.X) < half && v > t.Z - above - ends && v < t.Z + below + ends) return true;
            }
            return false;
        }

        private static void LayFlags(List<TrickParkItem> plan)
        {
            // Pairs leading in to the arch and on from it
            for (int i = 0; i < 4; i++)
            {
                double v = i < 2 ? 10 + 16 * i : 66 + 16 * (i - 2);
                AddFlags(plan, LineOf(i), 0, v, 24 + (i < 2 ? 4 * (1 - i) : 0));
            }

            // Beside each lip, and at each knuckle
            for (int i = 0; i < LipV.Length; i++)
            {
                double body = TrickParkShapes.KickerWidth(LipSize[i]) * 0.5 + TrickParkShapes.LipOverSnow(LipSize[i]) * TrickParkShapes.FlareRun;
                AddFlags(plan, TrickParkLine.Jumps, JumpX, LipV[i] - 1, body + 1.2);
                AddFlags(plan, TrickParkLine.Jumps, JumpX, LipV[i] + TableRun[LipSize[i]], LandingCore + 2);
            }

            // Along the half pipe's decks, and where its line goes on
            for (double v = PipeTop + 24; v < PipeBottom; v += PipeSlice) AddFlags(plan, TrickParkLine.Pipe, PipeX, v, PipeDeck - 1.5);
            AddFlags(plan, TrickParkLine.Pipe, 62, 474, 7);
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Flag, Line = TrickParkLine.Pipe, X = 65, Z = 551, Side = 1 });
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Flag, Line = TrickParkLine.Pipe, X = 51, Z = 629, Side = 1 });

            // At the head of each long rail, and beside the snow cat's nose
            for (int i = 0; i < Longs.Length; i++) AddFlags(plan, Longs[i].Line, Longs[i].X0, Longs[i].V0 - 12, 4);
            AddFlags(plan, TrickParkLine.Jumps, OuterRightX, CatV + 1, 5.4);
        }

        private static TrickParkLine LineOf(int i) => (TrickParkLine)(((i % 3) + 3) % 3);

        private static void AddFlags(List<TrickParkItem> plan, TrickParkLine line, double x, double v, double half)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Flag, Line = line, X = x + side * half, Z = v, Side = side });
            }
        }

        private static void AddKicker(List<TrickParkItem> plan, double x, double lip, double yaw, int size)
        {
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Kicker, Line = TrickParkLine.Jumps, X = x, Z = lip, Yaw = yaw, Size = size });
        }

        private static void AddBox(List<TrickParkItem> plan, TrickParkLine line, double x, double v, int shape)
        {
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Box, Line = line, X = x, Z = v, Size = shape, Length = TrickParkShapes.BoxLength(shape) });
        }

        private static void AddRail(List<TrickParkItem> plan, double x, double v, int shape)
        {
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Rail, Line = TrickParkLine.Rails, X = x, Z = v, Size = shape, Length = TrickParkShapes.RailLength(shape) });
        }

        private static double[][] Rooms()
        {
            var rooms = new List<double[]>();
            for (int i = 0; i < Plan.Length; i++)
            {
                TrickParkItem t = Plan[i];
                switch (t.Kind)
                {
                    case TrickParkItemKind.Arch:
                    case TrickParkItemKind.Gate:
                        rooms.Add(new[] { t.X - t.Half - 4, t.X + t.Half + 4, t.Z - 8, t.Z + 8 });
                        break;
                    case TrickParkItemKind.Kicker:
                        double flight = TableRun[t.Size] + LandingRun[t.Size];
                        rooms.Add(new[] { t.X - LandingCore, t.X + LandingCore, t.Z - 24, t.Z + flight });
                        break;
                    case TrickParkItemKind.Box:
                    case TrickParkItemKind.SnowCat:
                        double beside = TrickParkShapes.BoxFoot(t.Size) + 1.6;
                        rooms.Add(new[] { t.X - beside, t.X + beside, t.Z - 12, t.Z + t.Length + 12 });
                        break;
                    case TrickParkItemKind.Rail:
                        rooms.Add(new[] { t.X - 4, t.X + 4, t.Z - 12, t.Z + t.Length + 12 });
                        break;
                    case TrickParkItemKind.Bonk:
                        rooms.Add(new[] { t.X - 3, t.X + 3, t.Z - 6, t.Z + 6 });
                        break;
                    case TrickParkItemKind.Spine:
                    case TrickParkItemKind.Wallride:
                        rooms.Add(new[] { t.X - 12, t.X + 12, t.Z - 12, t.Z + t.Length + 14 });
                        break;
                }
            }
            rooms.Add(new[] { PipeX - PipeReach, PipeX + PipeReach, PipeTop, PipeBottom });
            foreach (LongRail rail in Longs)
            {
                rooms.Add(new[] { Math.Min(rail.X0, rail.X1) - 4, Math.Max(rail.X0, rail.X1) + 4, rail.V0 - 14, rail.V1 + 14 });
            }
            return rooms.ToArray();
        }

        private static double[][] Solids()
        {
            var solids = new List<double[]>();
            double[] px = new double[2], pz = new double[2];
            for (int i = 0; i < Plan.Length; i++)
            {
                TrickParkItem t = Plan[i];
                for (int pad = TrickParkShapes.Pads(t, px, pz) - 1; pad >= 0; pad--)
                {
                    double v0 = pz[pad] - TrickParkShapes.PadReach, v1 = pz[pad] + TrickParkShapes.PadBack;
                    solids.Add(new[] { px[pad] - TrickParkShapes.PadHalf, px[pad] + TrickParkShapes.PadHalf, v0, v1 });
                    // The arrows stand on the line between two lanes, so the lane on the other side has them too
                    if (t.Kind == TrickParkItemKind.Arrows) solids.Add(new[] { -px[pad] - TrickParkShapes.PadHalf, -px[pad] + TrickParkShapes.PadHalf, v0, v1 });
                }
                switch (t.Kind)
                {
                    case TrickParkItemKind.Kicker:
                        double run = TrickParkShapes.DeckRun(t.Size), turned = Math.Abs(Math.Sin(t.Yaw * Math.PI / 180));
                        double body = TrickParkShapes.KickerWidth(t.Size) * 0.5 + TrickParkShapes.LipOverSnow(t.Size) * TrickParkShapes.FlareRun;
                        solids.Add(new[] { t.X - body - run * turned, t.X + body + run * turned, t.Z - run - body * turned, t.Z + body * turned });
                        break;
                    case TrickParkItemKind.Box:
                    case TrickParkItemKind.SnowCat:
                        // Its deck, and the wings down from it to the snow
                        double foot = TrickParkShapes.BoxFoot(t.Size);
                        solids.Add(new[] { t.X - foot, t.X + foot, t.Z, t.Z + t.Length });
                        break;
                    case TrickParkItemKind.Rail:
                        solids.Add(new[] { t.X - 0.3, t.X + 0.3, t.Z, t.Z + t.Length });
                        break;
                    case TrickParkItemKind.Spine:
                        solids.Add(new[] { t.X - BankWidth, t.X + BankWidth, t.Z, t.Z + t.Length });
                        break;
                    case TrickParkItemKind.Wallride:
                        solids.Add(new[] { t.X - (t.Side < 0 ? BankWidth : 0), t.X + (t.Side > 0 ? BankWidth : 0), t.Z, t.Z + t.Length });
                        break;
                }
            }
            return solids.ToArray();
        }
    }
}
