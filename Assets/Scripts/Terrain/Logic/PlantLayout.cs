using System;
using System.Collections.Generic;
using Shredsquatch.Props;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The small plants that fill the empty snow between the trees (PlantArt draws them), as pure functions of the
    /// seed and world position like ForestLayout: twelve kinds, always in patches and never strewn singly, each where
    /// it would grow. The ground decides: open slope, a grove and its edge, a crest or a hollow, the high country,
    /// the ice's islands of snow, the moguls' troughs, a creek's bank, the lake's shore, the tree line's walls. Every section of the
    /// course has its row in a table; the ones that are built up have none.
    ///
    /// A patch may stand in each 32 m cell, wholly inside it, so a cell's plants belong to the one chunk the cell is in
    /// (chunks are eight cells wide) and nothing depends on the order chunks are built in.
    ///
    /// All of them are soft, ridden straight through, but for a dwarf pine taller than SolidFrom: at most one to a
    /// patch, at its middle, off everything a forest tree keeps off. Where nothing may grow for other reasons is the caller's to say
    /// (blocked); Reserved is the mountain's part of that. Nothing in TerrainFeatures.IsReserved may ask this layout.
    /// </summary>
    public static class PlantLayout
    {
        #region Contract

        /// <summary>One patch at most stands in each cell this size (m), lined up with the chunks' edges.</summary>
        public const double Cell = 32;

        /// <summary>A patch's middle keeps this far inside its cell (m); no patch is wider than that, so it never crosses into the next.</summary>
        public const double Margin = 5;

        /// <summary>Spots a cell tries for its patch, so that one reserved corner does not leave it bare.</summary>
        public const int Spots = 4;

        /// <summary>How many shapes each kind comes in.</summary>
        public const int Variants = 3;

        public const float ScaleMin = 0.9f, ScaleMax = 1.25f;

        /// <summary>A dwarf pine taller than this has a trunk to hit (m).</summary>
        public const float SolidFrom = 1.3f;

        /// <summary>In the tree line soft plants leave this much open either side of the clear line through each lane (m).</summary>
        public const double LaneClear = 2.4;

        /// <summary>And this much from the trunks of the wood by the ice river, past their own reach (m).</summary>
        public const double WoodClear = 0.9;

        /// <summary>Among the moguls plants stand in the troughs and on the lower sides: below this share of a mogul's height.</summary>
        public const double MogulSide = 0.45;

        /// <summary>
        /// The banks: how near the lake's ice, and how near the bank's foot of a creek, a plant may stand (m). The
        /// scattered things and the animals keep LakeLayout.ShoreClear off; reeds are what a shore is for.
        /// </summary>
        public const double ShoreNear = 1.2;

        /// <summary>How far from the water's edge plants of the waterside still grow (m).</summary>
        public const double WaterFar = 22;

        /// <summary>Under the trees a cell's chance of a patch is this share of its section's: it is the empty snow that wants filling.</summary>
        public const double WoodShare = 0.5;

        public const int SaltOn = 510;
        public const int SaltSpot = 511;
        public const int SaltKind = 512;
        public const int SaltPatch = 513;
        public const int SaltPlace = 514;
        public const int SaltLook = 515;

        /// <summary>The kinds. Append only: PlantArt and the tables here are in this order.</summary>
        public enum Kind
        {
            Grass,          // a frosted clump
            SeedHeads,      // tall dry stalks with brown heads
            Dogwood,        // red twigs
            Willow,         // ochre brush
            Holly,          // dark green with red berries
            Juniper,        // a flat green mat
            Heather,        // a low purple mat
            SnowShrub,      // a round bush snowed over, twigs sticking out
            Birch,          // thin white saplings
            DwarfPine,      // bent by the wind: the only one with a trunk to hit
            Fern,           // rust-brown bracken
            Cattails        // by the water
        }

        /// <summary>What sort of ground a patch grows on.</summary>
        public enum Ground
        {
            None,           // nothing grows here
            Open,           // the open slope
            Edge,           // a grove's edge and the glades
            Wood,           // under the trees
            Crest,          // blown bare
            Hollow,         // sheltered and damp
            High,           // above 5 km: what the wind leaves
            Ice,            // the islands of snow in the glacier's ice
            Moguls,
            Water,          // a creek's bank or the lake's shore
            Boulders,       // between the boulders, away from the creeks
            TreeLine,
            Shelf,          // the cliffs' shelves
            Park            // the trick park's margins
        }

        /// <summary>One plant: world position of its foot.</summary>
        public struct Plant
        {
            public double X;
            public double Z;
            public Kind Kind;
            public int Variant;
            public float Scale;

            /// <summary>Turn about the upright, degrees.</summary>
            public float Yaw;

            /// <summary>Higher first: which plants a chunk keeps when it has more than it can draw. Solid ones are always kept, a patch's rim goes first.</summary>
            public float Keep;

            /// <summary>On a lake's bank, where feathers of frost grow on every twig (PlantArt.Frosted). It follows from the place alone.</summary>
            public bool Frosted;

            /// <summary>How tall it stands (m).</summary>
            public float Height => PlantLayout.Height(Kind, Variant) * Scale;

            /// <summary>True when it has a trunk to hit.</summary>
            public bool Solid => Kind == Kind.DwarfPine && Height > SolidFrom;
        }

        #endregion

        #region Tables

        // What one section grows: the chance of a patch in a cell, and what its ground is (Open: asked of the ground itself)
        private struct Row
        {
            public CourseSection Section;
            public double Chance;
            public Ground Ground;

            public Row(CourseSection section, double chance, Ground ground)
            {
                Section = section;
                Chance = chance;
                Ground = ground;
            }
        }

        // One row a section, by its number. A new section gets its own: none until somebody decides
        private static readonly Row[] Sections =
        {
            new Row(CourseSection.Mountain, 0.85, Ground.Open),
            new Row(CourseSection.Glacier, 0.60, Ground.Ice),
            new Row(CourseSection.Couloir, 0, Ground.None),
            new Row(CourseSection.TreeLine, 0.50, Ground.TreeLine),
            new Row(CourseSection.Moguls, 0.72, Ground.Moguls),
            new Row(CourseSection.Town, 0, Ground.None),
            new Row(CourseSection.Boulders, 0.80, Ground.Boulders),
            new Row(CourseSection.Cliffs, 0.70, Ground.Shelf),
            new Row(CourseSection.TrickPark, 0.45, Ground.Park),
            new Row(CourseSection.Lodge, 0, Ground.None),
            new Row(CourseSection.Lake, 0.85, Ground.Water),
            new Row(CourseSection.LightShow, 0, Ground.None),
            new Row(CourseSection.Resort, 0, Ground.None),
            // Its banks: nothing with a trunk, as everybody drifts across them to the river; in the wood on them what grows under tall trees (GroundAt)
            new Row(CourseSection.IceRiver, 0.60, Ground.Moguls)
        };

        // What each ground grows, in Kind's order: grass, seed heads, dogwood, willow, holly, juniper, heather, snow shrub, birch, dwarf pine, fern, cattails
        private static readonly byte[][] Mixes =
        {
            new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },          // None
            new byte[] { 4, 3, 2, 0, 2, 3, 4, 3, 1, 0, 0, 0 },          // Open
            new byte[] { 2, 2, 2, 0, 4, 1, 0, 2, 3, 0, 3, 0 },          // Edge
            new byte[] { 0, 0, 0, 0, 5, 0, 0, 2, 1, 0, 6, 0 },          // Wood
            new byte[] { 2, 1, 0, 0, 0, 4, 3, 1, 0, 3, 0, 0 },          // Crest
            new byte[] { 2, 1, 5, 3, 1, 0, 0, 3, 1, 0, 1, 0 },          // Hollow
            new byte[] { 3, 1, 0, 0, 0, 3, 4, 3, 0, 3, 0, 0 },          // High
            new byte[] { 4, 0, 0, 0, 0, 0, 4, 2, 0, 0, 0, 0 },          // Ice
            new byte[] { 4, 3, 0, 0, 0, 3, 4, 4, 0, 0, 0, 0 },          // Moguls: nothing with a trunk
            new byte[] { 1, 0, 4, 3, 0, 0, 0, 1, 0, 0, 0, 7 },          // Water
            new byte[] { 3, 1, 1, 1, 0, 2, 3, 2, 0, 0, 0, 0 },          // Boulders: enough there to hit already
            new byte[] { 0, 0, 0, 0, 4, 0, 0, 2, 0, 0, 7, 0 },          // TreeLine
            new byte[] { 2, 0, 0, 0, 0, 3, 3, 1, 0, 5, 0, 0 },          // Shelf
            new byte[] { 4, 3, 1, 0, 0, 2, 0, 3, 0, 0, 0, 0 }           // Park
        };

        // What a kind is like before its scale: how tall its lowest and tallest shape are, how far it reaches from its
        // foot, how many to a patch, how wide the patch, and who it likes to grow beside
        private struct Habit
        {
            public float Low, High;
            public double Reach;
            public int Fewest, Most;
            public double Spread;
            public Kind Friend;

            public Habit(float low, float high, double reach, int fewest, int most, double spread, Kind friend)
            {
                Low = low;
                High = high;
                Reach = reach;
                Fewest = fewest;
                Most = most;
                Spread = spread;
                Friend = friend;
            }
        }

        private static readonly Habit[] Habits =
        {
            new Habit(0.68f, 0.78f, 0.60, 5, 9, 4.0, Kind.SeedHeads),
            new Habit(1.04f, 1.18f, 0.60, 4, 7, 3.4, Kind.Grass),
            new Habit(1.14f, 1.28f, 0.85, 2, 5, 4.0, Kind.Willow),
            new Habit(1.18f, 1.28f, 0.85, 2, 4, 4.2, Kind.Dogwood),
            new Habit(0.98f, 1.12f, 0.80, 2, 4, 3.8, Kind.Fern),
            new Habit(0.42f, 0.50f, 1.60, 2, 4, 4.8, Kind.Heather),
            new Habit(0.36f, 0.42f, 1.15, 5, 9, 4.8, Kind.Grass),
            new Habit(0.92f, 1.12f, 0.95, 2, 5, 4.4, Kind.Grass),
            new Habit(1.95f, 2.10f, 0.70, 2, 4, 4.4, Kind.Grass),
            new Habit(1.15f, 1.36f, 1.10, 1, 2, 4.2, Kind.Juniper),
            new Habit(0.54f, 0.62f, 0.85, 4, 7, 4.0, Kind.Holly),
            new Habit(1.20f, 1.28f, 0.70, 5, 9, 3.4, Kind.Dogwood)
        };

        /// <summary>How many kinds there are.</summary>
        public static int KindCount => Habits.Length;

        /// <summary>How tall a kind's shape stands before its scale (m). PlantArt builds to it.</summary>
        public static float Height(Kind kind, int variant)
        {
            Habit h = Habits[(int)kind];
            return h.Low + (h.High - h.Low) * Wrap(variant) / (Variants - 1);
        }

        /// <summary>How far a kind reaches from its foot before its scale (m). PlantArt stays inside it.</summary>
        public static double Reach(Kind kind) => Habits[(int)kind].Reach;

        /// <summary>True for the mats, which lie along the slope they grow on.</summary>
        public static bool Lies(Kind kind) => kind == Kind.Juniper || kind == Kind.Heather;

        /// <summary>A variant number brought into 0 to Variants - 1.</summary>
        public static int Wrap(int variant) => ((variant % Variants) + Variants) % Variants;

        /// <summary>The chance that a cell of a section holds a patch, before what stands there: 0 where nothing grows. Throws for a section without a row.</summary>
        public static double Chance(CourseSection section)
        {
            return RowOf(section).Chance;
        }

        /// <summary>Whether a kind grows on a ground.</summary>
        public static bool Grows(Kind kind, Ground ground) => Mixes[(int)ground][(int)kind] > 0;

        /// <summary>How many sections have a row.</summary>
        public static int SectionRows => Sections.Length;

        private static Row RowOf(CourseSection section)
        {
            Row row = Sections[(int)section];
            if (row.Section != section) throw new InvalidOperationException("PlantLayout.Sections is out of order at " + section);
            return row;
        }

        #endregion

        #region Planning

        /// <summary>
        /// Adds the plants of every cell whose middle is in the world rectangle [minX, maxX) x [minZ, maxZ) to output (not
        /// cleared first) and returns how many it added. groveCover gives the groves' cover (0 to 1) at a world point;
        /// blocked (optional) says where nothing may stand, and is asked about each plant.
        /// </summary>
        public static int Plan(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            Func<double, double, double> groveCover, Func<double, double, bool> blocked, List<Plant> output)
        {
            if (output == null || groveCover == null || !(maxX > minX) || !(maxZ > minZ)) return 0;

            int before = output.Count;
            int i0 = (int)Math.Floor(minX / Cell + 0.5), i1 = (int)Math.Ceiling(maxX / Cell - 0.5);
            int j0 = (int)Math.Floor(minZ / Cell + 0.5), j1 = (int)Math.Ceiling(maxZ / Cell - 0.5);
            for (int j = j0; j < j1; j++)
            {
                for (int i = i0; i < i1; i++) AddPatch(seed, s, i, j, groveCover, blocked, output);
            }
            return output.Count - before;
        }

        // The patch of cell (i, j), if it holds one
        private static void AddPatch(int seed, TerrainFeatureSettings s, int i, int j, Func<double, double, double> groveCover,
            Func<double, double, bool> blocked, List<Plant> output)
        {
            CourseSection section = SectionAt(s, (j + 0.5) * Cell);
            Row row = RowOf(section);
            if (row.Ground == Ground.None || TerrainFeatures.U01(seed, i, j, SaltOn) >= row.Chance) return;
            if (!TryGetSpot(seed, s, i, j, section, row.Ground, blocked, out double x, out double z)) return;

            // Half as many under the trees as out on the empty snow: the same roll, held to a lower chance
            Ground ground = GroundAt(seed, s, row.Ground, x, z, groveCover);
            if (ground == Ground.Wood && TerrainFeatures.U01(seed, i, j, SaltOn) >= row.Chance * WoodShare) return;
            Kind main = Pick(ground, TerrainFeatures.U01(seed, i, j, SaltKind));

            // Six patches in ten are of one kind; the rest have a friend mixed in, where it grows at all
            uint roll = TerrainFeatures.Hash(seed, i, j, SaltPatch);
            Habit habit = Habits[(int)main];
            bool mixed = (roll & 0xFF) < 102 && Grows(habit.Friend, ground);
            int count = habit.Fewest + (int)((roll >> 8 & 0xFF) * (habit.Most - habit.Fewest + 1) >> 8);
            double turn = (roll >> 16 & 0xFF) * (Math.PI / 128);
            double spread = habit.Spread * (0.8 + 0.2 * ((roll >> 24) / 256.0));

            for (int n = 0; n < count; n++)
            {
                uint place = TerrainFeatures.Hash(seed, i, j * 16 + n, SaltPlace);
                uint look = TerrainFeatures.Hash(seed, i, j * 16 + n, SaltLook);

                // Round and out from the middle by the golden angle: a clump, closest in its heart, with none on top of another
                double out01 = n == 0 ? 0 : Math.Pow((n + 0.5 * (place & 0xFF) / 256.0) / count, 0.7);
                double a = turn + n * 2.39996 + 0.5 * ((place >> 8 & 0xFF) / 256.0);
                var plant = new Plant
                {
                    X = x + spread * out01 * Math.Cos(a),
                    Z = z + spread * out01 * Math.Sin(a),
                    Kind = mixed && n > 0 && (place >> 16 & 0xFF) < 90 ? habit.Friend : main,
                    Frosted = section == CourseSection.Lake,
                    Scale = ScaleMin + (ScaleMax - ScaleMin) * ((look & 0xFF) / 255f)
                };
                Dress(ref plant, look);
                // The patch's heart stays when the budget cuts, its rim goes
                plant.Keep = (n == 0 ? 1f : 0f) + (float)(1 - 0.5 * out01) * ((place >> 24) / 256f);

                if (plant.Solid)
                {
                    // One trunk to a patch, at its middle: what stands round it is always soft
                    if (n > 0) plant.Scale = Math.Min(plant.Scale, 0.95f * SolidFrom / Height(plant.Kind, plant.Variant));
                    else plant.Keep = 3f;
                }
                if (Stands(seed, s, plant, section, blocked)) output.Add(plant);
            }
        }

        // Which shape it takes and which way it is turned
        private static void Dress(ref Plant plant, uint look)
        {
            float turn = (look >> 24) / 256f;
            plant.Variant = (int)((look >> 8 & 0xFF) % Variants);
            plant.Yaw = 360f * turn;
            switch (plant.Kind)
            {
                case Kind.SnowShrub:
                    // The last shape has a face. One in eight, and it looks up the hill, at whoever is coming
                    bool face = (look >> 16 & 0xFF) < 32;
                    plant.Variant = face ? Variants - 1 : (int)((look >> 8 & 0xFF) % (Variants - 1));
                    if (face) plant.Yaw = 180f + 70f * (turn - 0.5f);
                    break;
                case Kind.DwarfPine:
                    // The same wind bent all of them
                    plant.Yaw = 60f * (turn - 0.5f);
                    break;
            }
        }

        // Where a cell's patch has its middle: the first of its spots where one can stand, or by the water the one nearest to it
        private static bool TryGetSpot(int seed, TerrainFeatureSettings s, int i, int j, CourseSection section, Ground ground,
            Func<double, double, bool> blocked, out double x, out double z)
        {
            bool wet = ground == Ground.Water || ground == Ground.Boulders;
            double nearest = double.MaxValue;
            bool found = false;
            x = z = 0;
            for (int k = 0; k < Spots; k++)
            {
                uint spot = TerrainFeatures.Hash(seed, i, j * Spots + k, SaltSpot);
                double sx = i * Cell + Margin + (Cell - 2 * Margin) * ((spot & 0xFFFF) / 65536.0);
                double sz = j * Cell + Margin + (Cell - 2 * Margin) * ((spot >> 16) / 65536.0);
                double water = wet ? FromWater(seed, s, sx, sz) : 0;
                if (water >= nearest || !Free(seed, s, sx, sz, 0.5, section, blocked)) continue;

                x = sx;
                z = sz;
                found = true;
                if (!wet) return true;
                nearest = water;
            }
            // Beyond the banks the lake's shore is left to its trees
            return found && (ground != Ground.Water || nearest < WaterFar);
        }

        // What the ground is at a patch's middle
        private static Ground GroundAt(int seed, TerrainFeatureSettings s, Ground of, double x, double z, Func<double, double, double> groveCover)
        {
            if (of == Ground.Boulders) return FromWater(seed, s, x, z) < BoulderCreeks.Bank + 6 ? Ground.Water : of;
            if (IceRiverWood.Covers(seed, s, x, z)) return Ground.TreeLine;
            if (of != Ground.Open) return of;

            double cover = groveCover(x, z);
            if (cover > 0.6) return Ground.Wood;
            if (cover > 0.3) return Ground.Edge;

            double bulge = GroundItemsLayout.Convexity(seed, s, x, z);
            if (bulge > GroundItemsLayout.CrestConvexity) return Ground.Crest;
            if (bulge < -GroundItemsLayout.CrestConvexity) return Ground.Hollow;
            return ForestLayout.ZoneOf(z) == 2 ? Ground.High : Ground.Open;
        }

        private static Kind Pick(Ground ground, double u)
        {
            byte[] mix = Mixes[(int)ground];
            int total = 0;
            for (int k = 0; k < mix.Length; k++) total += mix[k];
            double at = u * total;
            for (int k = 0; k < mix.Length; k++)
            {
                at -= mix[k];
                if (at < 0) return (Kind)k;
            }
            return Kind.Grass;
        }

        #endregion

        #region Where nothing may stand

        private static bool Stands(int seed, TerrainFeatureSettings s, in Plant plant, CourseSection section, Func<double, double, bool> blocked)
        {
            double reach = Reach(plant.Kind) * plant.Scale;
            if (!Free(seed, s, plant.X, plant.Z, reach, section, blocked)) return false;
            if (!plant.Solid) return true;

            // A trunk keeps off what the forest's trunks keep off
            if (ForestLayout.NearGroomedCentre(seed, s, plant.X, plant.Z, ForestLayout.RunClear) || RunLayout.ClearsTrees(seed, s, plant.X, plant.Z)) return false;
            return blocked == null || !(blocked(plant.X + 1.5, plant.Z) || blocked(plant.X - 1.5, plant.Z)
                || blocked(plant.X, plant.Z + 1.5) || blocked(plant.X, plant.Z - 1.5));
        }

        // Room for something reaching this far from (x, z), in the section its patch is of
        private static bool Free(int seed, TerrainFeatureSettings s, double x, double z, double reach, CourseSection section, Func<double, double, bool> blocked)
        {
            if (!ForestLayout.KeepsStartLane(x, z, reach) || SectionAt(s, z) != section) return false;
            if (GlacierLayout.IceAmount(seed, s, x, z) > 0) return false;
            if (ForestLayout.NearGroomedCentre(seed, s, x, z, RunLayout.HalfWidth + reach)) return false;
            if (section == CourseSection.Moguls && CourseMap.MogulShade(seed, x, z) > MogulSide) return false;
            if (section == CourseSection.IceRiver && IceRiverWood.NearTrunk(seed, s, x, z, WoodClear + reach)) return false;
            if (section == CourseSection.TreeLine && CourseMap.TryGetLane(seed, x, z, out TreeLineLane lane)
                && lane.Kind != TreeLineLaneKind.Clearing && Math.Abs(x - lane.ClearX) < LaneClear + reach)
            {
                return false;
            }

            if (blocked == null) return true;
            if (blocked(x, z)) return false;
            return reach < 0.6 || !(blocked(x - reach, z) || blocked(x + reach, z));
        }

        /// <summary>
        /// The mountain's own reserved ground, for a plant: TerrainFeatures.IsReserved, but that the strip a lake keeps
        /// clear round its ice and a creek along its banks is open to plants, which nobody can run into. What else is reserved
        /// there (signs, shacks, cabins, crags, rails, belts, ramps with their landings) stays so.
        /// </summary>
        public static bool Reserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!OnBank(seed, s, x, z)) return TerrainFeatures.IsReserved(seed, s, x, z);
            return TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || StructureLayout.IsReserved(seed, s, x, z)
                || LiftLayout.IsReserved(seed, s, x, z) || SlalomLayout.IsReserved(seed, s, x, z)
                || RailLineLayout.IsReserved(seed, s, x, z) || CragLayout.IsReserved(seed, s, x, z)
                || AFrameLayout.IsReserved(seed, s, x, z) || SnowBeltLayout.IsReserved(seed, s, x, z)
                || JumpGapLips.IsReserved(seed, s, x, z);
        }

        /// <summary>True on the open part of a bank: near the lake's ice or a creek's, and off all that is kept free or built there.</summary>
        public static bool OnBank(int seed, TerrainFeatureSettings s, double x, double z)
        {
            switch (SectionAt(s, z))
            {
                case CourseSection.Lake:
                    return LakeLayout.OpenShore(seed, s, x, z, ShoreNear);
                case CourseSection.Boulders:
                    int cycle = CourseMap.CycleOf(z);
                    double v = z - CourseMap.SectionStart(CourseSection.Boulders, cycle);
                    return v >= BoulderCreeks.OpenFrom && v < BoulderCreeks.CloseTo
                        && BoulderFieldLayout.Clear(seed, cycle, x, v, 0.3) && !BoulderFieldLayout.Blocks(seed, s, x, z);
                default:
                    return false;
            }
        }

        // Metres from the edge of the ice of the lake, or of the nearest creek
        private static double FromWater(int seed, TerrainFeatureSettings s, double x, double z)
        {
            CourseSection section = SectionAt(s, z);
            if (section == CourseSection.Lake) return LakeLayout.Shore(seed, x, z);
            if (section != CourseSection.Boulders) return double.MaxValue;
            int cycle = CourseMap.CycleOf(z);
            double v = z - CourseMap.SectionStart(CourseSection.Boulders, cycle);
            return v < BoulderCreeks.OpenTo || v > BoulderCreeks.CloseFrom ? 1000 : BoulderCreeks.BesideCreek(seed, cycle, x, v);
        }

        // The section at z; the plain mountain where the course's sections are switched off
        private static CourseSection SectionAt(TerrainFeatureSettings s, double z)
        {
            return s != null && s.Enabled && s.Sections ? CourseMap.SectionAt(z) : CourseSection.Mountain;
        }

        #endregion
    }
}
