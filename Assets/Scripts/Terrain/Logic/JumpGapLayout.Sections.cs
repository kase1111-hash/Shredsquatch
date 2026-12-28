using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    // What each section has to jump
    public static partial class JumpGapLayout
    {
        /// <summary>A lane of the glacier and of the moguls: four columns of cells, four crests (m).</summary>
        public const double GlacierLane = 2 * GlacierLayout.ColumnQuads * GlacierLayout.Quad, MogulLane = 4 * CourseMap.MogulSpacing;

        private static void Find(int seed, TerrainFeatureSettings s, CourseSection section, int cycle, int lane, List<JumpGap> output)
        {
            double start = CourseMap.SectionStart(section, cycle);
            switch (section)
            {
                case CourseSection.Town: Town(seed, cycle, lane, start, output); break;
                case CourseSection.Glacier: Glacier(seed, s, start, CourseMap.SectionEnd(section, cycle), lane, output); break;
                case CourseSection.Boulders: Boulders(seed, cycle, lane, start, output); break;
                case CourseSection.IceRiver: IceRiver(seed, cycle, lane, start, output); break;
                case CourseSection.Cliffs:
                    Built(seed, s, section, cycle, lane, output);
                    Cliffs(seed, cycle, lane, output);
                    break;
                case CourseSection.TrickPark: TrickPark(lane, start, output); break;
                case CourseSection.Lodge: Lodge(seed, cycle, lane, start, output); break;
                case CourseSection.Resort: Resort(seed, cycle, lane, start, output); break;
                case CourseSection.Moguls: Moguls(seed, cycle, lane, start, output); break;
                default: Built(seed, s, section, cycle, lane, output); break;
            }
        }

        // The ramps that were built for it
        private static void Built(int seed, TerrainFeatureSettings s, CourseSection section, int cycle, int lane, List<JumpGap> output)
        {
            foreach (JumpGapLip lip in JumpGapLips.Of(seed, s, section, cycle, lane))
            {
                output.Add(new JumpGap
                {
                    X = lip.X, Z = lip.Z, DirX = lip.DirX, DirZ = lip.DirZ, HalfWidth = lip.HalfWidth, Length = lip.Gap, Over = lip.Rise, Look = lip.Look, Landing = lip.Landing,
                    Name = NameOf(section, lip.Index)
                });
            }
        }

        // The ends of the town's rows of roofs. The way up is every block's own ramp
        private static void Town(int seed, int cycle, int street, double start, List<JumpGap> output)
        {
            const double roofs = (TownLayout.TerraceOuter + TownLayout.ShopOuter) * 0.5;
            for (int block = 0; block <= TownLayout.FullBlocks; block++)
            {
                int side = TownLayout.RoofRampSide(cycle, street, block);
                if (side == 0) continue;
                double end = block < TownLayout.FullBlocks ? TownLayout.FirstBlock + block * TownLayout.BlockPitch + TownLayout.BlockLength : TownLayout.LastBlockEnd;
                output.Add(new JumpGap
                {
                    X = TownLayout.StreetCentreX(seed, cycle, street) + side * roofs, Z = start + end - TownLayout.ShopInset + TownLayout.ShopEave,
                    // Over a cross street to the next row, down to the plaza, and out over the end of the town
                    HalfWidth = 5, Length = TownLayout.RoofRampSide(cycle, street, block + 1) == 0 ? 18 : block == TownLayout.FullBlocks ? 20 : 24, Over = TownRoof
                });
            }
        }

        /// <summary>The town's roofs stand up to this far over the snow below their ends (m).</summary>
        public const double TownRoof = 12;

        // The short cracks across the slope, one below the other
        private static void Glacier(int seed, TerrainFeatureSettings s, double start, double end, int lane, List<JumpGap> output)
        {
            double middle = (lane + 0.5) * GlacierLane;
            var all = new List<Crevasse>();
            GlacierLayout.CrevassesInRect(seed, s, middle - 2.5 * GlacierLane, start, middle + 2.5 * GlacierLane, end, all);
            var rungs = new List<JumpGap>();
            foreach (Crevasse c in all)
            {
                if (c.Kind != CrevasseKind.Ladder) continue;
                double x = (Math.Floor((c.Left + c.Right) * 0.5) + 0.5) * GlacierLayout.Quad;
                if (!Chord(in c, x, 2, out double top, out double bottom) || bottom - top > 16) continue;
                rungs.Add(new JumpGap { X = x, Z = top, HalfWidth = 9, Length = bottom - top + 1, NeedsJump = true });
            }
            // On the lane's own ground if there are enough of them there, else from either side of it too
            for (double half = 0.5 * GlacierLane; half <= 2.5 * GlacierLane && output.Count < PerLane; half += 0.25 * GlacierLane)
            {
                output.Clear();
                var near = new List<JumpGap>();
                foreach (JumpGap rung in rungs) if (Math.Abs(rung.X - middle) <= half) near.Add(rung);
                Spread(near, output, half < 1.4 * GlacierLane ? 60 : 12);
            }
        }

        // The hole's first and last metre down the slope over quads to either side of x
        private static bool Chord(in Crevasse c, double x, int quads, out double top, out double bottom)
        {
            top = double.MaxValue;
            bottom = double.MinValue;
            int middle = (int)Math.Floor(x / GlacierLayout.Quad);
            for (int qb = c.Top; qb < c.Bottom; qb++)
            {
                for (int qa = middle - quads; qa <= middle + quads; qa++)
                {
                    if (!c.ContainsQuad(qa, qb)) continue;
                    top = Math.Min(top, qb * GlacierLayout.Quad);
                    bottom = Math.Max(bottom, (qb + 1) * GlacierLayout.Quad);
                }
            }
            return bottom > top;
        }

        // Five of the candidates as evenly down the hill as they allow, none closer below another than least. None when there are fewer
        private static void Spread(List<JumpGap> from, List<JumpGap> output, double least)
        {
            from.Sort(Downhill);
            for (double apart = 240; apart >= least; apart -= 12)
            {
                output.Clear();
                double last = double.MinValue;
                foreach (JumpGap gap in from)
                {
                    if (gap.Z - last < apart) continue;
                    output.Add(gap);
                    last = gap.Z;
                    if (output.Count == PerLane) return;
                }
            }
            output.Clear();
        }

        // The ramps between the creeks, and where the logs end
        private static void Boulders(int seed, int cycle, int lane, double start, List<JumpGap> output)
        {
            // Every gap between two creeks has one line of logs: one of the lane's two counts
            int flume = TerrainFeatures.U01(seed, lane, cycle, SaltSide) < 0.5 ? 0 : 1;
            BoulderCrossing logs = Logs(seed, cycle, 2 * lane + flume), others = Logs(seed, cycle, 2 * lane + 1 - flume);
            output.Add(OffTheLogs(seed, cycle, start, in logs, LogFlume));

            for (int place = 0; place < BoulderCreeks.CrossingsPerGap; place++)
            {
                // A ramp of its own, or the other line of logs, or the nearest ramp beside it
                for (int t = 0; t < BesideLane.Length; t++)
                {
                    if (t == 2 && others.Place == place && logs.Place != place)
                    {
                        output.Add(OffTheLogs(seed, cycle, start, in others, null));
                        break;
                    }
                    BoulderCrossing c = BoulderCreeks.Crossing(seed, cycle, 2 * lane + BesideLane[t], place);
                    if (c.Kind != BoulderCrossingKind.Ramp) continue;
                    output.Add(AtCrossing(seed, cycle, start, in c, BoulderCreeks.RampLip, 13, BoulderRamp.Rise, null));
                    break;
                }
            }
        }

        // A lane's own two gaps between creeks, then the ones to either side
        private static readonly int[] BesideLane = { 0, 1, 2, -1, 3, -2, 4, -3, 5, -4, 6, -5, 7, -6, 8, -7, 9, -8 };

        private static JumpGap OffTheLogs(int seed, int cycle, double start, in BoulderCrossing c, string name)
        {
            JumpGap gap = AtCrossing(seed, cycle, start, in c, BoulderCreeks.LogsTo, 12, 0.6, name);
            gap.FromRail = true;
            gap.HalfWidth = 2.5;
            return gap;
        }

        private static BoulderCrossing Logs(int seed, int cycle, int gap)
        {
            for (int place = 0; ; place++)
            {
                BoulderCrossing c = BoulderCreeks.Crossing(seed, cycle, gap, place);
                if (c.Kind == BoulderCrossingKind.Logs || place == BoulderCreeks.CrossingsPerGap - 1) return c;
            }
        }

        private static JumpGap AtCrossing(int seed, int cycle, double start, in BoulderCrossing c, double along, double length, double over, string name)
        {
            double v = c.Start + along, across = BoulderCreeks.CrossingX(seed, cycle, in c, v + 5) - BoulderCreeks.CrossingX(seed, cycle, in c, v - 5), run = Math.Sqrt(across * across + 100);
            return new JumpGap
            {
                X = BoulderCreeks.CrossingX(seed, cycle, in c, v), Z = start + v, DirX = across / run, DirZ = 10 / run,
                HalfWidth = 0.5 * BoulderCreeks.CrossingWidth, Length = length, Over = over, Name = name
            };
        }

        // Every other hole in the river's ice, and not one that has a way down into it
        private static void IceRiver(int seed, int cycle, int lane, double start, List<JumpGap> output)
        {
            int holes = IceRiverLayout.Holes(seed, cycle, lane), left = PerLane;
            for (int i = 0; i < holes && left > 0; i++)
            {
                // A hole with a slide is passed over as long as enough are left below it
                RiverHole hole = IceRiverLayout.Hole(seed, cycle, lane, i);
                if (hole.Slide >= 0 && holes - i > left) continue;
                bool skip = false;
                if ((output.Count > 0 || i > 0) && holes - i > left)
                {
                    int free = 0;
                    for (int k = i + 1; k < holes; k++) if (IceRiverLayout.Hole(seed, cycle, lane, k).Slide < 0) free++;
                    skip = free >= left && output.Count > 0 && start + hole.V - hole.HalfLong - output[output.Count - 1].Z < 240;
                }
                if (skip) continue;
                double v = hole.V - hole.HalfLong;
                output.Add(new JumpGap
                {
                    X = IceRiverLayout.CentreX(seed, cycle, lane, (float)v) + hole.U, Z = start + v, HalfWidth = hole.HalfWide - 1, Length = 2 * hole.HalfLong + 0.5, Zone = 6,
                    // The terrain is the bed; what is ridden is the ice over it
                    Over = IceRiverLayout.DepthAt((float)v)
                });
                left--;
            }
        }

        // The jump lanes of the four lips, each the nearest to where the lane began. The first gap is a ramp above them
        private static void Cliffs(int seed, int cycle, int lane, List<JumpGap> output)
        {
            double x = CliffTerraces.Way(seed, cycle, 0, 2 * lane + 1).X;
            for (int row = 0; row < CliffTerraces.Rows; row++)
            {
                int index = CliffTerraces.WayBefore(seed, cycle, row, x);
                CliffWay way = CliffTerraces.Way(seed, cycle, row, (index & 1) == 0 ? index + 1 : index);
                if ((index & 1) == 0 && x - CliffTerraces.Way(seed, cycle, row, index - 1).X < way.X - x) way = CliffTerraces.Way(seed, cycle, row, index - 1);
                bool jump = SkiJumpLayout.Is(seed, in way);
                output.Add(new JumpGap
                {
                    X = way.X, Z = way.LipZ, HalfWidth = jump ? SkiJumpLayout.TableHalf : 0.5 * CliffTerraces.LaneAtLip, Length = jump ? SkiJumpGap : TerraceGap,
                    Name = jump ? SkiJump : NameOf(CourseSection.Cliffs, row + 1),
                    // Looked for from above the table, which stands some 3 m over the snow at its lip
                    Over = jump ? 4 : 0
                });
            }
        }

        /// <summary>What has to be flown off a cliff's jump lane, where a board that only rolls off comes down at 44 m from 60 km/h, and off the ski jump (m).</summary>
        public const double TerraceGap = 60, SkiJumpGap = 90;

        // The tables of the park's jump line, but for the first and shortest
        private static void TrickPark(int lane, double start, List<JumpGap> output)
        {
            for (int i = TrickParkLayout.JumpCount - PerLane; i < TrickParkLayout.JumpCount; i++)
            {
                double v = TrickParkLayout.JumpLip(i, out int size);
                output.Add(new JumpGap { X = lane * CourseMap.LodgeLanePitch + TrickParkLayout.JumpX, Z = start + v, HalfWidth = 5, Length = TrickParkLayout.TableLength(size), Over = 4 });
            }
        }

        // The two kickers, the gaps in the two roofs, and the stairs on the way out
        private static void Lodge(int seed, int cycle, int lane, double start, List<JumpGap> output)
        {
            LodgePlan plan = LodgeLayout.PlanAt(seed, cycle, lane);
            LodgeFloor.Bank stairs = LodgeFloor.Banks[LodgeFloor.Banks.Length - 1];
            output.Add(new JumpGap { X = plan.CentreX, Z = start + stairs.V0, HalfWidth = 5, Length = stairs.V1 - stairs.V0 + 4, NeedsJump = true });
            foreach (LodgeSolid solid in plan.Solids)
            {
                double x = plan.CentreX + (solid.X0 + solid.X1) * 0.5, wide = (solid.X1 - solid.X0) * 0.5;
                if (solid.Kind == LodgeSolidKind.Kicker) output.Add(new JumpGap { X = x, Z = start + solid.V1, HalfWidth = wide, Length = 14, Over = 2 });
                else if (solid.Kind == LodgeSolidKind.GapFloor) output.Add(new JumpGap { X = x, Z = start + solid.V0, HalfWidth = wide - 0.5, Length = 8, Over = LodgePlan.RoofTop + 1, NeedsJump = true });
            }
        }

        // Over the roads across, off a planter behind the low houses and off the bathhouse's roof
        private static void Resort(int seed, int cycle, int street, double start, List<JumpGap> output)
        {
            double x = ResortLayout.StreetX(street);
            for (int i = 1; i < ResortLayout.BlockCount; i++)
            {
                double side = TerrainFeatures.U01(seed, street, cycle * 8 + i, SaltSide) < 0.5 ? -1 : 1;
                output.Add(new JumpGap
                {
                    X = x + side * 0.5 * (ResortLayout.KerbD + ResortLayout.HouseD), Z = start + ResortLayout.CrossingV(i) + 1, HalfWidth = 3,
                    Length = ResortLayout.CrosswalkTo, NeedsJump = true, Name = i == 1 ? UpperStreet : i == 2 ? CrossStreet : LowerStreet
                });
            }

            var items = new List<ResortItem>();
            // A street's own and the courts on either side of it
            ResortLayout.ItemsInRect(seed, x - 1.5 * ResortLayout.StreetPitch, start, x + 1.5 * ResortLayout.StreetPitch, start + CourseMap.ResortLength, items);
            JumpGap roof = default, planter = default, rail = default, second = default;
            foreach (ResortItem item in items)
            {
                bool own = item.Street == street;
                if (item.Kind == ResortItemKind.BathHouse && (own || item.Street == street - 1)) Best(ref roof, item.X, item.MaxZ, 3.5, 12, 4, BathHouse, output);
                else if (item.Kind == ResortItemKind.Kicker && own)
                {
                    if (planter.Name == null) Best(ref planter, item.X, item.MaxZ, 0.5 * ResortLayout.KickerWidth, 14, ResortLayout.KickerHeight, Planter, output);
                    else Best(ref second, item.X, item.MaxZ, 0.5 * ResortLayout.KickerWidth, 14, ResortLayout.KickerHeight, Planter, output);
                }
                else if (item.Kind == ResortItemKind.HandRail && own)
                {
                    Best(ref rail, item.X, item.MaxZ, 2, 10, 0.8, Handrail, output);
                    rail.FromRail = true;
                }
            }
            foreach (JumpGap gap in new[] { planter, roof, rail, second })
            {
                if (gap.Name != null && output.Count < PerLane) output.Add(gap);
            }
        }

        // Keeps the first of a kind that lies well apart from what is there already
        private static void Best(ref JumpGap kept, double x, double z, double half, double length, double over, string name, List<JumpGap> others)
        {
            if (kept.Name != null) return;
            foreach (JumpGap other in others) if (Math.Abs(other.Z - z) < 12) return;
            kept = new JumpGap { X = x, Z = z, HalfWidth = half, Length = length, Over = over, Name = name };
        }

        // Metres to fly, by the five of them: over one row of crests, over two, over three
        private static readonly double[] MogulLength = { 24, 24, 36, 36, 48 };
        private const double MogulFrom = 200;

        // From crest to crest
        private static void Moguls(int seed, int cycle, int lane, double start, List<JumpGap> output)
        {
            for (int i = 0; i < PerLane; i++)
            {
                CourseMap.NearestCrest(seed, cycle, (lane + 0.5) * MogulLane, start + MogulFrom * (i + 1), out double x, out double z);
                output.Add(new JumpGap { X = x, Z = z, HalfWidth = 5, Zone = 6, Length = MogulLength[i], NeedsJump = true });
            }
        }

        // Everything of the open mountain that throws a rider into the air: no five there, for it has no lanes
        private static void Mountain(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<JumpGap> output)
        {
            if (!(maxZ > minZ)) return;
            int i0 = (int)Math.Floor(minX / TerrainFeatures.DropCellX) - 1, i1 = (int)Math.Floor(maxX / TerrainFeatures.DropCellX) + 1;
            int j0 = (int)Math.Floor(minZ / TerrainFeatures.DropCellZ) - 1, j1 = (int)Math.Floor(maxZ / TerrainFeatures.DropCellZ) + 1;
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d)) continue;
                    Add(new JumpGap { X = d.LipX, Z = d.LipZ, DirZ = 1, HalfWidth = d.Core * 0.8, Length = d.IsCliff ? 30 : 18, Name = d.IsCliff ? Cliff : Ledge }, minX, minZ, maxX, maxZ, output);
                }
            }

            var cabins = new List<Structure>();
            StructureLayout.StructuresInRect(seed, s, minX - 24, minZ - 24, maxX + 24, maxZ + 24, cabins);
            foreach (Structure cabin in cabins)
            {
                if (cabin.Kind != StructureKind.Cabin) continue;
                double yaw = cabin.Yaw * Math.PI / 180;
                // (X, Z) is the ridge, where the drift ends and the roof begins to fall
                Add(new JumpGap
                {
                    X = cabin.X, Z = cabin.Z, DirX = Math.Sin(yaw), DirZ = Math.Cos(yaw), HalfWidth = StructureLayout.CabinWidth * 0.5, Length = 14, Over = 6, Name = Cabin
                }, minX, minZ, maxX, maxZ, output);
            }

            var rides = new List<BigRide>();
            BigRideLayout.InRect(seed, s, minX - 200, minZ - 200, maxX + 200, maxZ + 200, rides);
            foreach (BigRide ride in rides)
            {
                if (ride.Kind != BigRideKind.Canyon) continue;
                Add(new JumpGap { X = ride.X, Z = ride.Z + CanyonShape.LipV, DirZ = 1, HalfWidth = CanyonShape.LipHalf, Length = 30, Name = Canyon }, minX, minZ, maxX, maxZ, output);
            }
        }

        private static void Add(JumpGap gap, double minX, double minZ, double maxX, double maxZ, List<JumpGap> output)
        {
            if (gap.X < minX || gap.X >= maxX || gap.Z < minZ || gap.Z >= maxZ) return;
            gap.Cycle = -1;
            gap.Zone = Zone;
            output.Add(gap);
        }
    }
}
