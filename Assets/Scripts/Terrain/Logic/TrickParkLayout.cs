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
    /// - rails and boxes on the left, ending in a 100 m steel pipe;
    /// - the half pipe on the right, then a spine and two wallrides;
    /// - a fence down each side from the line between two lanes to 40 m from the lane's centre, where
    ///   the lodge's own go on. No solid in between stands square to a rider coming straight down.
    /// Pure functions of the seed, the settings and the course position (metres, doubles), so
    /// every chunk agrees and a rebuilt chunk gets the same ones. Every question is asked for the whole
    /// mountain, so each turns away what is outside the section by z first, and answers for nothing
    /// when the settings are missing or switch the course's sections off.
    ///
    /// SectionLayouts asks all four of these layouts at once and is part of TerrainFeatures.IsReserved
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

        // ---- The long pipe -------------------------------------------------------------------

        /// <summary>The 100 m steel pipe at the end of the rail line, from its uphill end to its last metre.</summary>
        public const double SteelTopX = -58;
        public const double SteelTopV = 530;
        public const double SteelEndX = -46;
        public const double SteelEndV = 629;

        // The whole park once, x from the lane's centre and z from the section's first metre
        private static readonly TrickParkItem[] Plan = Lay();

        // What keeps a pickup away: x0, x1, v0, v1 of each feature with its run-up and landing
        private static readonly double[][] Taken = Rooms();

        // What a rider cannot stand in or on: x0, x1, v0, v1 of each solid
        private static readonly double[][] Solid = Solids();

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
        /// each kicker's table, along the way a rider who pops at 80 km/h flies, and a line that swings from
        /// wall to wall down the half pipe. Returns how many.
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
                    for (int i = 0; i < LipV.Length; i++)
                    {
                        for (int n = 1; n <= ArcCoins; n++)
                        {
                            double u = TableRun[LipSize[i]] * n / ArcCoins;
                            AddCoin(centre + JumpX, start + LipV[i] + u, ArcLift(LipSize[i], u) - LandingAt(LipV[i] + u),
                                minX, minZ, maxX, maxZ, output);
                        }
                    }
                    for (double v = PipeTop + PipeRamp; v <= PipeBottom - PipeRamp; v += PipeCoinStep)
                    {
                        double swing = Math.Sin((v - PipeTop - PipeRamp) / PipeCoinSwing * 2 * Math.PI);
                        AddCoin(centre + PipeX + swing * (PipeLip - 3), start + v, 0, minX, minZ, maxX, maxZ, output);
                    }
                }
            }
            return output.Count - before;
        }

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

        private static void AddCoin(double x, double z, double lift, double minX, double minZ, double maxX, double maxZ, List<TrickParkCoin> output)
        {
            if (x < minX || x >= maxX || z < minZ || z >= maxZ) return;
            output.Add(new TrickParkCoin { X = x, Z = z, Lift = Math.Max(0, lift) });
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

        /// <summary>True where scattered things must not stand: everywhere between the park's fences and on them. Part of TerrainFeatures.IsReserved.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return Enabled(s) && Within(x, z, out double dx, out double v) && Math.Abs(dx) < FenceHalf(v) + 3;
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
        /// (a fence, a post's pad, a kicker, a box, a rail, a bank). The half pipe, the landings and the snow behind
        /// the fences are open; where the pipe's walls are too steep to stand on is the snow's own business
        /// (RiderRelocation.MinSnowUp).
        /// </summary>
        public static bool BlocksRider(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s) || !Within(x, z, out double dx, out double v)) return false;

            const double room = RiderRelocation.Reach;
            double inside = (FenceHalf(v) - Math.Abs(dx)) / Math.Sqrt(1 + FenceSlope * FenceSlope);
            if (inside < room && inside > -FenceThickness - room) return true;

            for (int i = 0; i < Solid.Length; i++)
            {
                double[] box = Solid[i];
                double ox = Math.Max(0, Math.Max(box[0] - dx, dx - box[1])), ov = Math.Max(0, Math.Max(box[2] - v, v - box[3]));
                if (ox * ox + ov * ov < room * room) return true;
            }

            double t = Math.Max(0, Math.Min(1, (v - SteelTopV) / (SteelEndV - SteelTopV)));
            double sx = dx - SteelTopX - t * (SteelEndX - SteelTopX), sv = v - SteelTopV - t * (SteelEndV - SteelTopV);
            return sx * sx + sv * sv < (room + 0.3) * (room + 0.3);
        }

        /// <summary>
        /// Adds the park's long grind lines (a steel pipe) to output
        /// (not cleared first): those whose top end stands in the course rectangle [minX, maxX) x
        /// [minZ, maxZ), so neighbouring chunks never both have one.
        /// </summary>
        public static void RailLines(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<RailLineSpec> output)
        {
            if (!Enabled(s) || output == null || !(maxX > minX) || !(maxZ > minZ) || maxZ <= CourseMap.HighCountryZ) return;
            if (maxX - minX > 1e5 || maxZ - minZ > 1e5 || Math.Abs(minX) > 1e7 || Math.Abs(minZ) > 1e7) return;

            int c0 = CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)), c1 = CourseMap.CycleOf(maxZ);
            for (int c = c0; c <= c1; c++)
            {
                double z = CourseMap.SectionStart(CourseSection.TrickPark, c) + SteelTopV;
                if (z < minZ || z >= maxZ) continue;

                int k0 = (int)Math.Floor((minX - SteelTopX) / CourseMap.LodgeLanePitch), k1 = (int)Math.Ceiling((maxX - SteelTopX) / CourseMap.LodgeLanePitch);
                for (int k = k0; k <= k1; k++)
                {
                    double centre = k * CourseMap.LodgeLanePitch;
                    if (centre + SteelTopX < minX || centre + SteelTopX >= maxX) continue;
                    output.Add(RailLineSpec.Straight(RailLineLook.Pipe, centre + SteelTopX, z, centre + SteelEndX, z + SteelEndV - SteelTopV));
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
                    plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Lamp, X = side * (FenceHalf(v) + 1.2), Z = v, Side = side });
                }
            }
            plan.Add(new TrickParkItem { Kind = TrickParkItemKind.Arrows, X = -FenceTop, Z = ArrowsV, Side = 1 });

            LayFlags(plan);

            // Dashes down both sides of each line wherever nothing else of it stands
            LayDashes(plan, TrickParkLine.Jumps, v => JumpX, 8, LipV[LipV.Length - 1] + 80);
            LayDashes(plan, TrickParkLine.Rails, v => v < SteelTopV ? RailX : RailX + (v - SteelTopV) * (SteelEndX - SteelTopX) / (SteelEndV - SteelTopV), 5.5, SteelTopV - 16);
            LayDashes(plan, TrickParkLine.Pipe, PipeLineX, 7, 720);
            return plan.ToArray();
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

        private static void LayDashes(List<TrickParkItem> plan, TrickParkLine line, Func<double, double> middle, double half, double until)
        {
            for (double v = GateV + 10; v < until; v += DashStep)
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

            // At the head of the steel pipe
            AddFlags(plan, TrickParkLine.Rails, SteelTopX, SteelTopV - 12, 4);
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
                    case TrickParkItemKind.Rail:
                        rooms.Add(new[] { t.X - 4, t.X + 4, t.Z - 12, t.Z + t.Length + 12 });
                        break;
                    case TrickParkItemKind.Spine:
                    case TrickParkItemKind.Wallride:
                        rooms.Add(new[] { t.X - 12, t.X + 12, t.Z - 12, t.Z + t.Length + 14 });
                        break;
                }
            }
            rooms.Add(new[] { PipeX - PipeReach, PipeX + PipeReach, PipeTop, PipeBottom });
            rooms.Add(new[] { Math.Min(SteelTopX, SteelEndX) - 4, Math.Max(SteelTopX, SteelEndX) + 4, SteelTopV - 14, SteelEndV + 14 });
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
                        // Its deck, and the wings down from it to the snow
                        solids.Add(new[] { t.X - 2.4, t.X + 2.4, t.Z, t.Z + t.Length });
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
