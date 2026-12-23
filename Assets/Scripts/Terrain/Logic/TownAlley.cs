using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What stands in Hollypine's back alleys, as pure functions of the seed and the world position (no
    /// engine). The back lanes of two streets make one alley, 32.6 m from shop wall to shop wall; alley k
    /// runs between streets k and k + 1. u is the distance across from its centre line, w its size without
    /// the sign. The middle is always open (w up to ClearHalf). Against each wall runs a strip with one
    /// group of things to a slot (dumpsters, barrels with a fire in them, crates, pallets, tyres, bins),
    /// and between the strip and the open middle, now and then, something to ride: a dumpster with a
    /// snow kicker, a ramp of planks. Every block has its own mix. The blocks of shops only: nothing in the
    /// plaza, the cross streets or the gate, where the lift's station lot is. TownLayout.ItemsInRect
    /// plans all of it with the rest of the town. Seeded from salts 191-195.
    /// </summary>
    public static class TownAlley
    {
        // ---- Salts (190-199 are for the town's other types; the traffic has 190) ---------------
        private const int SaltAlleyBlock = 191;
        private const int SaltAlleySlot = 192;
        private const int SaltAlleyBeside = 193;
        private const int SaltAlleyPlace = 194;
        private const int SaltAlleyMiddle = 195;

        // ---- Across the alley (m from its centre line) ------------------------------------------
        /// <summary>The shops' back walls.</summary>
        public const double WallU = TownLayout.StreetSpacing * 0.5 - TownLayout.ShopOuter;   // 16.3
        /// <summary>Nothing ever stands nearer the centre than this: a lane 13 m wide, and the coin trail.</summary>
        public const double ClearHalf = 6.5;
        /// <summary>The strip along each wall, and the one inside it for the things to ride.</summary>
        public const double StripFrom = 12.6, StripTo = 16.2;
        public const double MiddleFrom = 8.6, MiddleTo = 12.6;

        // ---- Along it -----------------------------------------------------------------------------
        /// <summary>Nothing stands nearer a block's end than this (m).</summary>
        public const double EndClear = 3.0;
        private const double EndInset = 4.0;
        /// <summary>One group to a slot of at least this on each side, one thing to ride to a cell of at least this (m).</summary>
        public const double SlotLength = 9, CellLength = 20;
        public const double SlotJitter = 0.4, CellJitter = 2.0;

        // ---- The things: length along the alley, width across it, heights (m) -----------------------
        public const double DumpsterLength = 3.0, DumpsterWidth = 1.7;
        /// <summary>A dumpster's lid falls from its uphill edge to its downhill one.</summary>
        public const float DumpsterRear = 1.5f, DumpsterFront = 1.2f;
        /// <summary>The snow kicker behind some of them: its length, its deck's width and how far its sides flare.</summary>
        public const double KickerLength = 3.6, KickerWidth = 2.4, KickerFlare = 0.35;
        public const double BarrelWidth = 0.8;
        public const float BarrelHeight = 1.1f;
        /// <summary>Nothing but the snow is nearer a barrel's middle than this (m): room to stand round it.</summary>
        public const double BarrelRoom = 1.7;
        public const double CrateSize = 1.1, BigCrate = 1.5;
        public const double PalletLength = 1.6, PalletWidth = 1.4;
        public const float PalletHeight = 0.2f;
        public const double TyreWidth = 1.1;
        public const float TyreHeight = 0.3f;
        public const double BinsLength = 1.9, BinsWidth = 0.9;
        public const float BinHeight = 1.2f;
        public const double BoxesLength = 2.0, BoxesWidth = 1.4;
        public const double SofaLength = 2.4, SofaWidth = 1.0;
        public const float SofaSeat = 0.5f, SofaBack = 1.0f;
        /// <summary>The parked plow with its blade; its body's middle is PlowBack uphill of the whole's.</summary>
        public const double PlowLength = 7.0, PlowWidth = 3.2, PlowBack = 0.6;
        /// <summary>The ramp of planks: up to PlankRise over the snow at its lip.</summary>
        public const double PlankLength = 3.0, PlankWidth = 2.2;
        public const float PlankRise = 0.9f;
        /// <summary>The strings of lights, from wall to wall every LightsSpacing between the lamps: this high at the walls, sagging by LightsSag.</summary>
        public const double LightsFrom = 27, LightsSpacing = 36, LightsChance = 0.85;
        public const float LightsHeight = 6.2f, LightsSag = 0.7f;

        public const double PlowChance = 0.35;
        /// <summary>Share of the slots with something beside what stands there.</summary>
        public const double BesideChance = 0.5;
        /// <summary>Share of the barrels in the strips with an old sofa behind them.</summary>
        public const double SofaChance = 0.3;

        /// <summary>Kinds of block, by what most of the things in it are.</summary>
        public const int Themes = 4;

        // Shares of the slots, by theme: dumpster, barrel, crates, pallets, tyres, bins; the rest stay empty
        private static readonly double[,] Mix =
        {
            { 0.26, 0.10, 0.28, 0.16, 0.04, 0.10 },    // deliveries
            { 0.20, 0.28, 0.10, 0.08, 0.14, 0.12 },    // round the fires
            { 0.18, 0.14, 0.06, 0.08, 0.34, 0.12 },    // a garage
            { 0.32, 0.10, 0.14, 0.04, 0.04, 0.28 }     // kitchens
        };
        private static readonly TownItemKind[] MixKinds =
        {
            TownItemKind.Dumpster, TownItemKind.Barrel, TownItemKind.Crates, TownItemKind.Pallets, TownItemKind.Tyres, TownItemKind.Bins
        };

        // No kind: an empty slot
        private const TownItemKind Nothing = (TownItemKind)(-1);

        // One block of one alley
        private struct Block
        {
            public int Seed, Cycle, Street;
            public double X, Z0, Z1;         // the centre line, and where the block runs (world m)
            public int Key;                  // the dice of its -x side; its +x side's is one more
            public int Slots;
            public double Pitch;             // one slot's length
            public int Theme;

            public double U(int side, int index, int salt) => TerrainFeatures.U01(Seed, Key + (side > 0 ? 1 : 0), index, salt);
        }

        private static Block BlockAt(int seed, int cycle, int street, int block, double centreX)
        {
            TownLayout.BlockSpan(block, out double b0, out double b1);
            double start = TownLayout.TownStart(cycle);
            double span = b1 - b0 - 2 * EndInset;
            int slots = (int)Math.Floor(span / SlotLength);
            return new Block
            {
                Seed = seed,
                Cycle = cycle,
                Street = street,
                X = centreX,
                Z0 = start + b0,
                Z1 = start + b1,
                Key = TownLayout.SideKey(cycle, street, block, -1),
                Slots = slots,
                Pitch = span / slots,
                Theme = ThemeOf(seed, cycle, street, block)
            };
        }

        /// <summary>The kind of a block's mix (0 to Themes - 1): deliveries, round the fires, a garage, kitchens. Never the same as the block uphill of it.</summary>
        public static int ThemeOf(int seed, int cycle, int street, int block)
        {
            int theme = (int)(TerrainFeatures.U01(seed, TownLayout.SideKey(cycle, street, 0, -1), 0, SaltAlleyBlock) * Themes);
            for (int b = 1; b <= block; b++)
            {
                theme += 1 + (int)(TerrainFeatures.U01(seed, TownLayout.SideKey(cycle, street, b, -1), 0, SaltAlleyBlock) * (Themes - 1));
            }
            return theme % Themes;
        }

        #region What stands where

        // The first of a slot's things: each side of a block has at least a barrel and a dumpster, a plow
        // is parked in some blocks, and the rest are the block's mix
        private static TownItemKind KindIn(in Block a, int side, int slot)
        {
            int barrel = (int)(a.U(side, 1, SaltAlleyBlock) * a.Slots);
            if (slot == barrel) return TownItemKind.Barrel;
            int dumpster = (barrel + 3 + (int)(a.U(side, 2, SaltAlleyBlock) * (a.Slots - 5))) % a.Slots;
            if (slot == dumpster) return TownItemKind.Dumpster;
            if (slot == (barrel + 2) % a.Slots && a.U(-1, 3, SaltAlleyBlock) < PlowChance
                && a.U(-1, 4, SaltAlleyBlock) < 0.5 == side < 0) return TownItemKind.ParkedPlow;

            double roll = a.U(side, slot, SaltAlleySlot);
            for (int i = 0; i < MixKinds.Length; i++)
            {
                roll -= Mix[a.Theme, i];
                if (roll < 0) return MixKinds[i];
            }
            return Nothing;
        }

        // What goes beside a kind: never a second fire, nor anything longer than there is room for
        private static TownItemKind BesideOf(TownItemKind kind, double roll)
        {
            switch (kind)
            {
                case TownItemKind.Dumpster:
                    return roll < 0.3 ? TownItemKind.Dumpster : roll < 0.65 ? TownItemKind.Boxes : roll < 0.85 ? TownItemKind.Bins : TownItemKind.Pallets;
                case TownItemKind.Barrel:
                    return roll < 0.5 ? TownItemKind.Tyres : roll < 0.8 ? TownItemKind.Pallets : TownItemKind.Boxes;
                case TownItemKind.Crates:
                    return roll < 0.5 ? TownItemKind.Pallets : roll < 0.85 ? TownItemKind.Boxes : TownItemKind.Bins;
                case TownItemKind.Pallets:
                    return roll < 0.6 ? TownItemKind.Crates : TownItemKind.Tyres;
                case TownItemKind.Tyres:
                    return roll < 0.75 ? TownItemKind.Tyres : TownItemKind.Bins;
                case TownItemKind.Bins:
                    return roll < 0.75 ? TownItemKind.Boxes : TownItemKind.Bins;
                default:
                    return Nothing;
            }
        }

        // A thing in the strip along a wall, its middle at z, its back near the wall
        private static TownItem InStrip(in Block a, TownItemKind kind, int side, double z, int variant)
        {
            var item = new TownItem { Kind = kind, Z = z, Street = a.Street, Side = side, Cycle = a.Cycle, Variant = variant };
            SizeOf(ref item);

            // A barrel stands out from the wall, with room behind it; the rest are hands off the bricks
            double w = kind == TownItemKind.Barrel ? 13.25 : StripTo - 0.2 - item.Width * 0.5;
            item.X = a.X + side * w;
            return item;
        }

        private static void SizeOf(ref TownItem item)
        {
            switch (item.Kind)
            {
                case TownItemKind.Dumpster: item.Length = DumpsterLength; item.Width = DumpsterWidth; break;
                case TownItemKind.Barrel: item.Length = item.Width = BarrelWidth; break;
                case TownItemKind.Crates:
                    item.Length = CrateRows(item) * CrateSize;
                    item.Width = CrateSize;
                    if (CrateRows(item) == 1) item.Length = item.Width = BigCrate;
                    break;
                case TownItemKind.Pallets: item.Length = PalletLength; item.Width = PalletWidth; break;
                case TownItemKind.Tyres: item.Length = item.Width = TyreWidth; break;
                case TownItemKind.Bins: item.Length = BinsLength; item.Width = BinsWidth; break;
                case TownItemKind.Boxes: item.Length = BoxesLength; item.Width = BoxesWidth; break;
                case TownItemKind.Sofa: item.Length = SofaLength; item.Width = SofaWidth; break;
                case TownItemKind.ParkedPlow: item.Length = PlowLength; item.Width = PlowWidth; break;
                case TownItemKind.PlankRamp: item.Length = PlankLength; item.Width = PlankWidth; break;
            }
        }

        /// <summary>Crates: one big one (1), or a row of two (2), of which some have another on the uphill one (CrateOnTop).</summary>
        public static int CrateRows(in TownItem crates) => crates.Variant % 3 == 0 ? 1 : 2;
        public static bool CrateOnTop(in TownItem crates) => crates.Variant % 3 == 1;
        /// <summary>How many pallets (2 to 4) or tyres (2 to 4) are in a stack.</summary>
        public static int StackOf(in TownItem stack) => 2 + stack.Variant % 3;

        // Everything in a slot against a wall
        private static void SlotItems(in Block a, int side, int slot, List<TownItem> into)
        {
            TownItemKind kind = KindIn(a, side, slot);
            if (kind == Nothing) return;

            double z = a.Z0 + EndInset + (slot + 0.5) * a.Pitch + (a.U(side, slot * 4, SaltAlleyPlace) - 0.5) * 2 * SlotJitter;
            int variant = (int)(a.U(side, slot * 4 + 1, SaltAlleyPlace) * 1024);
            into.Add(InStrip(a, kind, side, z, variant));
            if (kind == TownItemKind.ParkedPlow) return;

            if (kind == TownItemKind.Barrel && a.U(side, slot * 4 + 2, SaltAlleyPlace) < SofaChance)
            {
                into.Add(InStrip(a, TownItemKind.Sofa, side, z, variant));
                return;
            }

            double roll = a.U(side, slot, SaltAlleyBeside);
            if (roll >= BesideChance) return;
            TownItemKind other = BesideOf(kind, roll / BesideChance);
            if (other == Nothing) return;

            // Uphill or downhill of it, a hand's breadth between them; a barrel's further off
            TownItem beside = InStrip(a, other, side, z, (variant * 7 + 3) % 1024);
            double gap = kind == TownItemKind.Barrel ? 1.1 : 0.25;
            double way = (variant & 1) == 0 ? 1 : -1;
            TownItem first = into[into.Count - 1];
            beside.Z = z + way * ((first.Length + beside.Length) * 0.5 + gap);
            if (kind != TownItemKind.Barrel)
            {
                // The pair has the slot's middle
                double back = way * (beside.Length + gap) * 0.5;
                first.Z -= back;
                beside.Z -= back;
                into[into.Count - 1] = first;
            }
            into.Add(beside);
        }

        // The thing to ride in a cell, on one side of the open middle or the other
        private static void CellItems(in Block a, int cell, int cells, List<TownItem> into)
        {
            double roll = a.U(-1, cell * 8, SaltAlleyMiddle);
            TownItemKind kind = roll < 0.45 ? TownItemKind.Dumpster
                : roll < 0.65 ? TownItemKind.PlankRamp
                : roll < 0.8 ? TownItemKind.Barrel : Nothing;
            if (kind == Nothing) return;

            double pitch = (a.Z1 - a.Z0 - 2 * EndInset) / cells;
            var item = new TownItem
            {
                Kind = kind,
                Z = a.Z0 + EndInset + (cell + 0.5) * pitch + (a.U(-1, cell * 8 + 1, SaltAlleyMiddle) - 0.5) * 2 * CellJitter,
                Street = a.Street,
                Cycle = a.Cycle,
                Side = a.U(-1, cell * 8 + 2, SaltAlleyMiddle) < 0.5 ? -1 : 1,
                Variant = (int)(a.U(-1, cell * 8 + 3, SaltAlleyMiddle) * 1024),
                Ramp = kind != TownItemKind.Barrel
            };
            SizeOf(ref item);

            // Not beside a fire at the wall: folk stand round those
            if (NearWallBarrel(a, item))
            {
                item.Side = -item.Side;
                if (NearWallBarrel(a, item)) return;
            }
            item.X = a.X + item.Side * (kind == TownItemKind.Dumpster ? 11.0 : 10.4);
            into.Add(item);
        }

        private static bool NearWallBarrel(in Block a, in TownItem item)
        {
            Footprint(item, out _, out _, out double z0, out double z1);
            double reach = BarrelRoom + SlotJitter + 0.5;
            int from = SlotAt(a, z0 - reach), to = SlotAt(a, z1 + reach);
            for (int slot = Math.Max(0, from); slot <= Math.Min(a.Slots - 1, to); slot++)
            {
                double z = a.Z0 + EndInset + (slot + 0.5) * a.Pitch;
                if (z > z0 - reach && z < z1 + reach && KindIn(a, item.Side, slot) == TownItemKind.Barrel) return true;
            }
            return false;
        }

        private static int SlotAt(in Block a, double z) => (int)Math.Floor((z - a.Z0 - EndInset) / a.Pitch);

        private static int CellsOf(in Block a) => (int)Math.Floor((a.Z1 - a.Z0 - 2 * EndInset) / CellLength);

        #endregion

        /// <summary>
        /// The ground a thing takes up (world m), its snow kicker with it: from x0 to x1 and z0 to z1. What
        /// hangs over the alley (AlleyLights) takes none, and has a footprint all the same.
        /// </summary>
        public static void Footprint(in TownItem item, out double x0, out double x1, out double z0, out double z1)
        {
            bool kicker = item.Ramp && item.Kind == TownItemKind.Dumpster;
            double half = kicker ? Math.Max(item.Width * 0.5, KickerWidth * 0.5 + KickerFlare) : item.Width * 0.5;
            x0 = item.X - half;
            x1 = item.X + half;
            z0 = item.Z - item.Length * 0.5 - (kicker ? KickerLength : 0);
            z1 = item.Z + item.Length * 0.5;
        }

        /// <summary>True for the kinds this plans.</summary>
        public static bool IsAlley(TownItemKind kind) => kind >= TownItemKind.Dumpster && kind <= TownItemKind.AlleyLights;

        /// <summary>True for the kinds a rider cannot go through (the barrels, the dumpsters and so on; not the cardboard boxes or the lights).</summary>
        public static bool IsSolid(TownItemKind kind) => IsAlley(kind) && kind != TownItemKind.Boxes && kind != TownItemKind.AlleyLights;

        // The things of one block of alley, slot by slot, then those to ride, then the strings of lights
        internal static void PlanBlock(int seed, int cycle, int street, int block, double centreX, double minX, double minZ, double maxX, double maxZ, List<TownItem> output)
        {
            if (block == TownLayout.PlazaBlock || centreX + WallU < minX || centreX - WallU >= maxX) return;
            Block a = BlockAt(seed, cycle, street, block, centreX);
            if (a.Z1 < minZ || a.Z0 >= maxZ) return;

            List<TownItem> some = Scratch;
            some.Clear();
            for (int side = -1; side <= 1; side += 2)
            {
                for (int slot = 0; slot < a.Slots; slot++) SlotItems(a, side, slot, some);
            }
            int cells = CellsOf(a);
            for (int cell = 0; cell < cells; cell++) CellItems(a, cell, cells, some);
            for (int i = 0; a.Z0 + LightsFrom + i * LightsSpacing < a.Z1 - EndClear; i++)
            {
                double u = a.U(1, i, SaltAlleyMiddle);
                if (u >= LightsChance) continue;
                some.Add(new TownItem
                {
                    Kind = TownItemKind.AlleyLights, X = centreX, Z = a.Z0 + LightsFrom + i * LightsSpacing, Length = 0.3, Width = 2 * WallU,
                    Street = street, Cycle = cycle, Variant = (int)(u * 1024)
                });
            }

            for (int i = 0; i < some.Count; i++)
            {
                TownItem item = some[i];
                if (item.X >= minX && item.X < maxX && item.Z >= minZ && item.Z < maxZ) output.Add(item);
            }
        }

        // Filled and emptied inside one call
        [ThreadStatic] private static List<TownItem> s_scratch;
        private static List<TownItem> Scratch => s_scratch ?? (s_scratch = new List<TownItem>(64));

        /// <summary>The alleys' things alone, those whose centre lies in [minX, maxX) x [minZ, maxZ), appended in a fixed order.</summary>
        public static void ItemsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TownItem> output)
        {
            if (maxZ <= CourseMap.HighCountryZ || output == null) return;
            int c0 = Math.Max(0, CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ)));
            int c1 = CourseMap.CycleOf(maxZ);
            for (int c = c0; c <= c1; c++)
            {
                double start = TownLayout.TownStart(c);
                if (start + TownLayout.RoadEnd <= minZ || start >= maxZ) continue;
                int k0 = AlleyAt(seed, c, minX), k1 = AlleyAt(seed, c, maxX);
                for (int k = k0; k <= k1; k++)
                {
                    double centre = CentreX(seed, c, k);
                    for (int b = 0; b <= TownLayout.FullBlocks; b++) PlanBlock(seed, c, k, b, centre, minX, minZ, maxX, maxZ, output);
                }
            }
        }

        /// <summary>
        /// The flaming barrels whose middle lies in [minX, maxX) x [minZ, maxZ) (world m), appended in a
        /// fixed order. Side says which wall is behind one: +1 the alley's +x wall, -1 its -x wall.
        /// Nothing else stands within BarrelRoom of a barrel's middle; for some, an old sofa faces it from the wall.
        /// </summary>
        public static void BarrelsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<TownItem> output)
        {
            if (output == null) return;
            int from = output.Count;
            ItemsInRect(seed, minX, minZ, maxX, maxZ, output);
            int kept = from;
            for (int i = from; i < output.Count; i++)
            {
                if (output[i].Kind == TownItemKind.Barrel) output[kept++] = output[i];
            }
            output.RemoveRange(kept, output.Count - kept);
        }

        /// <summary>The alley x is in or beside: k, between streets k and k + 1.</summary>
        public static int AlleyAt(int seed, int cycle, double x)
        {
            return (int)Math.Floor((x - TownLayout.Phase(seed, cycle)) / TownLayout.StreetSpacing);
        }

        /// <summary>x of alley k's centre line.</summary>
        public static double CentreX(int seed, int cycle, int alley)
        {
            return TownLayout.StreetCentreX(seed, cycle, alley) + TownLayout.StreetSpacing * 0.5;
        }

        /// <summary>True on something that stands in an alley, or within margin m of it. Nothing hanging over it counts. False anywhere else.</summary>
        public static bool Blocks(int seed, double x, double z, double margin)
        {
            if (!TownLayout.TryGetTown(z, out int cycle, out double v)) return false;
            int block = TownLayout.BlockOf(v, out _, out _);
            if (block < 0 || block == TownLayout.PlazaBlock) return false;
            int street = AlleyAt(seed, cycle, x);
            double centre = CentreX(seed, cycle, street);
            double w = Math.Abs(x - centre);
            if (w < MiddleFrom - margin || w > WallU) return false;

            // Only the slots and the cells z may be in the reach of
            Block a = BlockAt(seed, cycle, street, block, centre);
            int side = x >= centre ? 1 : -1;
            List<TownItem> near = Scratch;
            near.Clear();
            int s0 = Math.Max(0, SlotAt(a, z - margin)), s1 = Math.Min(a.Slots - 1, SlotAt(a, z + margin));
            for (int slot = s0; slot <= s1; slot++) SlotItems(a, side, slot, near);
            int cells = CellsOf(a);
            double pitch = (a.Z1 - a.Z0 - 2 * EndInset) / cells;
            int c0 = Math.Max(0, (int)Math.Floor((z - margin - a.Z0 - EndInset) / pitch));
            int c1 = Math.Min(cells - 1, (int)Math.Floor((z + margin - a.Z0 - EndInset) / pitch));
            for (int cell = c0; cell <= c1; cell++) CellItems(a, cell, cells, near);

            for (int i = 0; i < near.Count; i++)
            {
                TownItem item = near[i];
                Footprint(item, out double x0, out double x1, out double z0, out double z1);
                if (x > x0 - margin && x < x1 + margin && z > z0 - margin && z < z1 + margin) return true;
            }
            return false;
        }
    }
}
