using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Props
{
    /// <summary>The kinds of prop on the slope.</summary>
    public enum PropKind
    {
        Snowman,
        Balloons,       // a bunch of 3-5 balloons tied to a stake
        ChristmasTree,
        TrailSign,      // a run's difficulty symbol and kind, at the top of the run
        WarningSign,    // a caution diamond over a word: DROP, CLIFF, SLOW, GLACIER, CREVASSE
        InfoSign        // a lettered board: TRAIL MAP, HOT COCOA, HALFPIPE...
    }

    /// <summary>One prop to build: what it is, where it stands and which way it faces.</summary>
    public struct PropPlan
    {
        public PropKind Kind;
        public double X;
        public double Z;

        /// <summary>Turn about +Y in degrees; 0 faces uphill (-Z), at the rider coming down.</summary>
        public float Yaw;

        /// <summary>Snowman look, trail sign difficulty (RunDifficulty) or info board style.</summary>
        public int Variant;

        /// <summary>Balloons in the bunch (1 for everything else).</summary>
        public int Count;

        /// <summary>Seeds the details: the balloons' colours and heights, when a tree's lights twinkle.</summary>
        public int Seed;

        /// <summary>What a sign says (null for the rest).</summary>
        public string Text;
    }

    /// <summary>
    /// Where the props stand, as a pure function of the seed and world position (like
    /// TerrainFeatures), so every chunk agrees and a rebuilt chunk gets the same ones.
    ///
    /// Scattered props: each 64 m cell (16 to a chunk, lined up with the chunk edges) may hold
    /// one spot: a snowman or a group of two or three, a bunch of balloons, a decorated
    /// Christmas tree or an info board. They keep off reserved ground (chutes, drops, cliffs,
    /// crevasses), off the runs and the strip cleared beside them, off the ice and away from
    /// the spawn. Signs go where they mean something: a trail sign at the top of every run, a
    /// warning beside the run-up of every drop and cliff, a HALFPIPE board where a chute opens,
    /// a row of GLACIER warnings above each ice field, a CREVASSE warning beside the top of
    /// every crevasse, a row of signs before each of the course's sections (THE COULOIR, TREE
    /// LINE, MOGULS), the way-boards to the canyons and mine shafts (BigRideSigns) and two friendly signs at the start. Nothing is scattered in the couloir or
    /// the tree line, which the course dresses itself.
    /// </summary>
    public static class PropLayout
    {
        public const double Cell = 64;
        public const double CellMargin = 6;

        /// <summary>Nothing is scattered uphill of this (the spawn and the first push).</summary>
        public const double SpawnZ = 120;

        /// <summary>The straight line down from the spawn (the onboarding park line) is kept clear this far.</summary>
        public const double StartLaneZ = 400;
        public const double StartLaneHalfWidth = 16;

        /// <summary>Scattered props keep this far from any sign.</summary>
        public const double SignKeepOut = 10;

        /// <summary>No sign comes nearer a crevasse than this.</summary>
        public const double CrevasseClear = 4;

        /// <summary>The GLACIER warnings stand this far above the first ice of a field, one every GlacierSignSpacing across.</summary>
        public const double GlacierWarning = 150;
        public const double GlacierSignSpacing = 96;

        /// <summary>
        /// From the second cycle on, the GLACIER row stands this far above the field: in the exit
        /// ramp of the moguls before it, where the bumps fade out.
        /// </summary>
        public const double GlacierWarningLater = 40;

        // The rows of signs before the course's sections (SectionRowZ), spaced as the GLACIER rows
        public const double TownSignBefore = 60;       // HOLLYPINE row: this far above the town's first street
        public const double LightShowSignBefore = 60;  // LIGHT SHOW row: on the glacier's snow tail, past the end of its ice
        public const double BouldersSignBefore = 30;   // BOULDER FIELD row: on the light show's last, open snow
        public const double IceRiverSignBefore = 30;   // ICE RIVER row: on the boulder field's open snow, below the last of its creeks
        public const double LakeSignBefore = 30;       // FROZEN LAKE row: below the ice river's foot, where its bed is level with the banks again
        public const double CouloirWarning = 60;       // THE COULOIR row: on the lake's far bank
        public const double TreeLineSignBefore = 30;   // TREE LINE row: on the couloir's last, lowest walls
        public const double CliffsSignAfter = 10;      // THE CLIFFS row: just below the tree line's last trunks, well above the first lip
        public const double TrickParkSignBefore = 30;  // TRICK PARK row: where the cliff section runs out
        public const double LodgeSignBefore = 30;      // ALPINE LODGE row: at the park's foot
        public const double ResortSignAfter = 10;      // THE RESORT row: before the first street, past the lodge's terrace
        public const double MogulsSignAfter = 10;      // MOGULS row: where the first bumps are 4 % high
        public const double SignWallLimit = 2;         // m of couloir wall a sign may stand on
        public const double SignTrunkClear = 4;        // m from any tree-line trunk

        // Salts (TerrainFeatures.Hash/U01): 71-79 are the props'
        public const int SaltOn = 71;
        public const int SaltKind = 72;
        public const int SaltX = 73;
        public const int SaltZ = 74;
        public const int SaltYaw = 75;
        public const int SaltVariant = 76;
        public const int SaltCount = 77;
        public const int SaltSide = 78;
        public const int SaltJitter = 79;
        public const int SaltCell = 0x5A18;     // seeds a cell's own generator for the small details

        public const string DropWord = "DROP";
        public const string CliffWord = "CLIFF";
        public const string SlowWord = "SLOW";
        public const string GlacierWord = "GLACIER";
        public const string CrevasseWord = "CREVASSE";
        public const string HalfpipeText = "HALFPIPE";
        public const int HalfpipeStyle = 4;     // park orange
        public const string BunnyHillText = "BUNNY HILL";

        private const int SpotAttempts = 4;
        private const double ForestZ = 2000;
        private const double ExtremeZ = 5000;
        private const double ChuteEntryStep = 16;

        // Where a trail sign may stand when a drop or chute has taken the ground at the top of
        // its run: out to TrailSignReach from the centre line, in rows down to
        // (TrailSignRows - 1) * TrailSignRowStep below the first
        private const double TrailSignReach = 40;
        private const double TrailSignStep = 4;
        private const int TrailSignRows = 5;
        private const double TrailSignRowStep = 16;
        private const double ChuteEntryPresence = 0.3;

        private static readonly string[] InfoTextTable =
        {
            "TRAIL MAP", "LODGE 2KM", "SKI PATROL", "NO YETIS", "SLOW ZONE", "HOT COCOA", "YETI XING", "BIG AIR", BunnyHillText
        };

        // Board style per text: 0 lodge green, 1 timber, 2 patrol red, 3 sky blue, 4 park orange
        private static readonly int[] InfoTextStyles = { 0, 1, 2, 3, 3, 1, 0, 4, 3 };

        /// <summary>What the info boards scattered over the slope can say.</summary>
        public static IReadOnlyList<string> InfoTexts => InfoTextTable;

        /// <summary>The board style an info text is painted in.</summary>
        public static int InfoStyle(string text)
        {
            if (text == HalfpipeText) return HalfpipeStyle;
            if (BigRideSigns.TryStyle(text, out int style)) return style;
            int index = Array.IndexOf(InfoTextTable, text);
            return index >= 0 ? InfoTextStyles[index] : 0;
        }

        /// <summary>The word under a trail sign's symbol: what kind of run starts there.</summary>
        public static string TrailWord(RunKind kind)
        {
            switch (kind)
            {
                case RunKind.Fenced: return "GROOMED";
                case RunKind.Lit: return "NIGHT RUN";
                case RunKind.TreeRun: return "TREE RUN";
                default: return "CRUISER";
            }
        }

        /// <summary>
        /// Adds the props that stand in the world rectangle [minX, maxX) x [minZ, maxZ) to output
        /// (not cleared first) and returns how many it added. A prop belongs to the rectangle its
        /// position is in, so neighbouring chunks never both build it. cover gives how thickly the
        /// trees stand at a point (0 open glade to 1 dense grove; null: in between) and blocked
        /// marks ground the caller has already used (park features); either may be null.
        /// </summary>
        public static int Plan(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            Func<double, double, double> cover, Func<double, double, bool> blocked, List<PropPlan> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ)) return 0;
            int before = output.Count;

            // Signs first, over a margin, so scattered props keep clear of signs just over the
            // edge too. blocked only drops a sign at the end: where a sign stands never depends
            // on the caller, so the keep-outs agree from chunk to chunk.
            var signs = new List<PropPlan>();
            double pad = SignKeepOut + 2;
            AddSigns(seed, s, minX - pad, minZ - pad, maxX + pad, maxZ + pad, signs);

            for (int i = 0; i < signs.Count; i++)
            {
                PropPlan sign = signs[i];
                if (!Inside(sign, minX, minZ, maxX, maxZ)) continue;
                if (blocked != null && blocked(sign.X, sign.Z)) continue;
                output.Add(sign);
            }

            int cx0 = (int)Math.Floor(minX / Cell);
            int cx1 = (int)Math.Ceiling(maxX / Cell) - 1;
            int cz0 = (int)Math.Floor(minZ / Cell);
            int cz1 = (int)Math.Ceiling(maxZ / Cell) - 1;
            var segments = new List<RunSegment>();

            for (int cz = cz0; cz <= cz1; cz++)
            {
                for (int cx = cx0; cx <= cx1; cx++)
                {
                    PlanCell(seed, s, cx, cz, minX, minZ, maxX, maxZ, cover, blocked, signs, segments, output);
                }
            }

            return output.Count - before;
        }

        #region Scattered props

        /// <summary>The chance that a cell holds a spot, by where it is on the mountain (none in the sections that keep props off, SectionFlags.NoProps).</summary>
        public static double CellChance(double z)
        {
            if (NoScatter(z)) return 0;
            if (z < ForestZ) return 0.28;
            if (z < ExtremeZ) return 0.25;      // the forest has drops (and their warnings) too
            if (z < GlacierLayout.StartZ) return 0.24;
            return 0.22;    // the snow between the ice fields (spots on the ice itself are refused)
        }

        // Walls, trunks, lips and buildings leave no room for scattered props
        private static bool NoScatter(double z)
        {
            return CourseMap.HasFlagAt(z, SectionFlags.NoProps);
        }

        private static void PlanCell(int seed, TerrainFeatureSettings s, int cx, int cz,
            double minX, double minZ, double maxX, double maxZ,
            Func<double, double, double> cover, Func<double, double, bool> blocked,
            List<PropPlan> signs, List<RunSegment> segments, List<PropPlan> output)
        {
            double left = cx * Cell;
            double top = cz * Cell;
            double midX = left + Cell * 0.5;
            double midZ = top + Cell * 0.5;
            if (top + Cell <= SpawnZ) return;
            if (TerrainFeatures.U01(seed, cx, cz, SaltOn) >= CellChance(midZ)) return;

            bool nearStart = NearRunStart(seed, s, midX, midZ, segments);
            double shade = cover != null ? cover(midX, midZ) : 0.5;
            PropKind kind = PickKind(TerrainFeatures.U01(seed, cx, cz, SaltKind), midZ, nearStart, shade);
            double radius = ScatterRadius(kind);

            double x = 0, z = 0;
            bool found = false;
            for (int attempt = 0; attempt < SpotAttempts && !found; attempt++)
            {
                int a = unchecked(cx * SpotAttempts + attempt);
                x = left + CellMargin + TerrainFeatures.U01(seed, a, cz, SaltX) * (Cell - 2 * CellMargin);
                z = top + CellMargin + TerrainFeatures.U01(seed, a, cz, SaltZ) * (Cell - 2 * CellMargin);
                found = ScatterClear(seed, s, x, z, radius, signs, blocked);
            }
            if (!found) return;

            double count = TerrainFeatures.U01(seed, cx, cz, SaltCount);
            double turn = TerrainFeatures.U01(seed, cx, cz, SaltYaw) * 2 - 1;
            int detail = unchecked((int)TerrainFeatures.Hash(seed, cx, cz, SaltVariant));
            var plan = new PropPlan { Kind = kind, X = x, Z = z, Count = 1, Seed = detail };

            switch (kind)
            {
                case PropKind.Snowman:
                    AddSnowmen(seed, s, cx, cz, plan, count, (float)(turn * 35), signs, blocked, minX, minZ, maxX, maxZ, output);
                    return;

                case PropKind.Balloons:
                    plan.Yaw = (float)(turn * 180);
                    plan.Count = 3 + Math.Min(2, (int)(count * 3));
                    break;

                case PropKind.ChristmasTree:
                    plan.Yaw = (float)(turn * 180);
                    break;

                default:
                    int index = Math.Min(InfoTextTable.Length - 1, (int)(count * InfoTextTable.Length));
                    string text = InfoTextTable[index];
                    if (text == BunnyHillText && z >= CourseMap.BunnyEndZ) text = InfoTextTable[0];
                    plan.Text = text;
                    plan.Variant = InfoStyle(text);
                    plan.Yaw = (float)(turn * 15);
                    break;
            }

            if (Inside(plan, minX, minZ, maxX, maxZ)) output.Add(plan);
        }

        // A lone snowman, or a little group of them gathered round the first
        private static void AddSnowmen(int seed, TerrainFeatureSettings s, int cx, int cz, PropPlan lead, double count, float yaw,
            List<PropPlan> signs, Func<double, double, bool> blocked,
            double minX, double minZ, double maxX, double maxZ, List<PropPlan> output)
        {
            int members = count < 0.5 ? 1 : (count < 0.82 ? 2 : 3);
            int look = (int)((uint)lead.Seed % (uint)PropArt.SnowmanLooks);
            var rng = new ArtRandom(unchecked((int)TerrainFeatures.Hash(seed, cx, cz, SaltCell)));

            lead.Variant = look;
            lead.Yaw = yaw;
            if (Inside(lead, minX, minZ, maxX, maxZ)) output.Add(lead);

            double placedX1 = double.NaN, placedZ1 = double.NaN;
            double around = rng.Range(0f, (float)(Math.PI * 2));
            for (int m = 1; m < members; m++)
            {
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    double angle = around + m * 2.1 + rng.Range(-0.5f, 0.5f);
                    double distance = rng.Range(2.2f, 3.4f);
                    double x = lead.X + distance * Math.Cos(angle);
                    double z = lead.Z + distance * Math.Sin(angle);

                    if (!double.IsNaN(placedX1) && Sq(x - placedX1) + Sq(z - placedZ1) < 1.8 * 1.8) continue;
                    if (!ScatterClear(seed, s, x, z, ScatterRadius(PropKind.Snowman), signs, blocked)) continue;

                    var member = lead;
                    member.X = x;
                    member.Z = z;
                    member.Variant = (look + m) % PropArt.SnowmanLooks;
                    member.Yaw = yaw + rng.Range(-20f, 20f);
                    member.Seed = unchecked(lead.Seed + m * 7919);
                    if (Inside(member, minX, minZ, maxX, maxZ)) output.Add(member);

                    placedX1 = x;
                    placedZ1 = z;
                    break;
                }
            }
        }

        private static PropKind PickKind(double u, double z, bool nearRunStart, double shade)
        {
            double snowman, balloons, tree, info;
            if (z < ForestZ)
            {
                snowman = 0.42; balloons = 0.26; tree = 0.12; info = 0.20;
            }
            else if (z < ExtremeZ)
            {
                snowman = 0.36; balloons = 0.20; tree = 0.28; info = 0.16;
            }
            else
            {
                snowman = 0.36; balloons = 0.26; tree = 0.22; info = 0.16;
            }

            // Balloons gather at the tops of the runs; decorated trees and snowmen in the glades
            if (nearRunStart) balloons *= 3;
            if (shade < 0.3)
            {
                tree *= 2.5;
                snowman *= 1.3;
            }
            else if (shade > 0.8)
            {
                balloons *= 0.5;
            }

            u *= snowman + balloons + tree + info;
            if (u < snowman) return PropKind.Snowman;
            u -= snowman;
            if (u < balloons) return PropKind.Balloons;
            u -= balloons;
            return u < tree ? PropKind.ChristmasTree : PropKind.InfoSign;
        }

        // True near the top of a run (its first ~130 m and a little above, either side of it)
        private static bool NearRunStart(int seed, TerrainFeatureSettings s, double x, double z, List<RunSegment> segments)
        {
            segments.Clear();
            if (RunLayout.SegmentsInRect(seed, s, x - 90, z - 130, x + 90, z + 60, segments) == 0) return false;

            for (int i = 0; i < segments.Count; i++)
            {
                RunSegment segment = segments[i];
                if (!segment.StartsRun) continue;

                double along = z - segment.StartZ;
                if (along < -60 || along > 130) continue;

                double centre = segment.Kind == RunKind.TreeRun
                    ? RunLayout.TreeRunCentreX(seed, segment.Track, segment.StartZ)
                    : RunLayout.CentreX(seed, segment.Track, segment.StartZ);
                if (Math.Abs(x - centre) < 90) return true;
            }
            return false;
        }

        /// <summary>
        /// True where a scattered prop of this radius may stand: past the spawn and off the start
        /// lane, off reserved ground, runs and the strip cleared beside them, off the ice, out of
        /// the sections that keep props off, off the caller's ground and clear of every sign.
        /// </summary>
        private static bool ScatterClear(int seed, TerrainFeatureSettings s, double x, double z, double r,
            List<PropPlan> signs, Func<double, double, bool> blocked)
        {
            if (z - r < SpawnZ) return false;
            if (z - r < StartLaneZ && Math.Abs(x) < StartLaneHalfWidth + r) return false;
            if (GlacierLayout.IceAmount(seed, s, x, z - r) > 0 || GlacierLayout.IceAmount(seed, s, x, z + r) > 0) return false;
            if (NoScatter(z - r) || NoScatter(z + r)) return false;

            for (int k = 0; k < 5; k++)
            {
                double px = x + (k == 1 ? r : (k == 2 ? -r : 0));
                double pz = z + (k == 3 ? r : (k == 4 ? -r : 0));
                if (TerrainFeatures.IsReserved(seed, s, px, pz)) return false;
                if (RunLayout.ClearsTrees(seed, s, px, pz)) return false;
                if (blocked != null && blocked(px, pz)) return false;
            }

            double keepOut = SignKeepOut + r;
            for (int i = 0; i < signs.Count; i++)
            {
                if (Sq(signs[i].X - x) + Sq(signs[i].Z - z) < keepOut * keepOut) return false;
            }
            return true;
        }

        private static double ScatterRadius(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.Snowman: return 1.2;
                case PropKind.Balloons: return 1.4;
                case PropKind.ChristmasTree: return 1.6;
                default: return PropArt.InfoSignWidth("SKI PATROL") * 0.5 + 0.4;   // the widest board
            }
        }

        #endregion

        #region Signs

        private static void AddSigns(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<PropPlan> signs)
        {
            AddStartSigns(minX, minZ, maxX, maxZ, signs);
            AddTrailSigns(seed, s, minX, minZ, maxX, maxZ, signs);
            AddDropSigns(seed, s, minX, minZ, maxX, maxZ, signs);
            AddChuteSigns(seed, s, minX, minZ, maxX, maxZ, signs);
            AddGlacierSigns(seed, s, minX, minZ, maxX, maxZ, signs);
            AddCrevasseSigns(seed, s, minX, minZ, maxX, maxZ, signs);
            AddSectionSigns(seed, s, minX, minZ, maxX, maxZ, signs);
            AddBigRideSigns(seed, s, minX, minZ, maxX, maxZ, signs);
        }

        // Two friendly signs where every run begins, either side of the way down
        private static void AddStartSigns(double minX, double minZ, double maxX, double maxZ, List<PropPlan> signs)
        {
            var bunny = new PropPlan
            {
                Kind = PropKind.InfoSign, X = -14, Z = 52, Yaw = -14f, Count = 1,
                Text = BunnyHillText, Variant = InfoStyle(BunnyHillText)
            };
            var slow = new PropPlan { Kind = PropKind.WarningSign, X = 15, Z = 96, Yaw = 14f, Count = 1, Text = SlowWord };

            if (Inside(bunny, minX, minZ, maxX, maxZ)) signs.Add(bunny);
            if (Inside(slow, minX, minZ, maxX, maxZ)) signs.Add(slow);
        }

        // The difficulty and kind of every run, where it starts: both edges of a groomed run,
        // one side of a tree run
        private static void AddTrailSigns(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<PropPlan> signs)
        {
            if (!RunLayout.Enabled(s)) return;

            var segments = new List<RunSegment>();
            RunLayout.SegmentsInRect(seed, s, minX - 40, minZ - 20, maxX + 40, maxZ + 20, segments);

            for (int i = 0; i < segments.Count; i++)
            {
                RunSegment segment = segments[i];
                if (!segment.StartsRun) continue;

                bool treeRun = segment.Kind == RunKind.TreeRun;
                string word = TrailWord(segment.Kind);
                double half = PropArt.TrailSignWidth(word) * 0.5;
                double edge = treeRun ? RunLayout.TreeRunHalfWidth + 1.0 : RunLayout.HalfWidth + 1.5;

                // A drop or chute at the top of a run keeps the ground beside it clear: then the
                // sign stands further out (up to TrailSignReach from the centre line), or a
                // little way down the run, below that ground
                int tries = 1 + (int)Math.Ceiling((TrailSignReach - edge - half) / TrailSignStep);
                var sign = new PropPlan
                {
                    Kind = PropKind.TrailSign, Count = 1, Text = word, Variant = (int)segment.Difficulty,
                    Seed = segment.Track * 1000 + segment.Index
                };

                if (treeRun)
                {
                    int side = TerrainFeatures.U01(seed, segment.Track, segment.Index, SaltSide) < 0.5 ? -1 : 1;
                    bool placed = false;
                    for (int row = 0; row < TrailSignRows && !placed; row++)
                    {
                        sign.Z = segment.StartZ + 6 + row * TrailSignRowStep;
                        double centre = RunLayout.TreeRunCentreX(seed, segment.Track, sign.Z);
                        placed = PlaceBeside(seed, s, sign, centre, edge + half, side, TrailSignStep, tries, minX, minZ, maxX, maxZ, signs)
                            || PlaceBeside(seed, s, sign, centre, edge + half, -side, TrailSignStep, tries, minX, minZ, maxX, maxZ, signs);
                    }
                }
                else
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        bool placed = false;
                        for (int row = 0; row < TrailSignRows && !placed; row++)
                        {
                            sign.Z = segment.StartZ + 6 + row * TrailSignRowStep;
                            double centre = RunLayout.CentreX(seed, segment.Track, sign.Z);
                            placed = PlaceBeside(seed, s, sign, centre, edge + half, side, TrailSignStep, tries, minX, minZ, maxX, maxZ, signs);
                        }
                    }
                }
            }
        }

        // A DROP or CLIFF warning either side of where the run-up to every drop and cliff begins
        private static void AddDropSigns(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<PropPlan> signs)
        {
            int i0 = (int)Math.Floor((minX - 150) / TerrainFeatures.DropCellX);
            int i1 = (int)Math.Floor((maxX + 150) / TerrainFeatures.DropCellX);
            int j0 = (int)Math.Floor((minZ - 40) / TerrainFeatures.DropCellZ);
            int j1 = (int)Math.Floor((maxZ + 40) / TerrainFeatures.DropCellZ);

            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature drop)) continue;

                    string word = drop.IsCliff ? CliffWord : DropWord;
                    double half = PropArt.WarningSignWidth(word) * 0.5;
                    var sign = new PropPlan
                    {
                        Kind = PropKind.WarningSign, Z = drop.LipZ - drop.RunUp - drop.Table - 6, Count = 1, Text = word
                    };

                    PlaceBeside(seed, s, sign, drop.LipX, drop.Core + 4 + half, -1, 5, 3, minX, minZ, maxX, maxZ, signs);
                    PlaceBeside(seed, s, sign, drop.LipX, drop.Core + 4 + half, 1, 5, 3, minX, minZ, maxX, maxZ, signs);
                }
            }
        }

        // A HALFPIPE board just above where each chute opens up
        private static void AddChuteSigns(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<PropPlan> signs)
        {
            if (s == null || !s.Enabled || !s.Chutes) return;

            double half = PropArt.InfoSignWidth(HalfpipeText) * 0.5;
            int lane0 = TerrainFeatures.LaneOf(minX - 60);
            int lane1 = TerrainFeatures.LaneOf(maxX + 60);

            // Entries are looked for on a fixed world grid, so every chunk finds the same ones
            long k0 = (long)Math.Floor((minZ - 20) / ChuteEntryStep);
            long k1 = (long)Math.Ceiling((maxZ + 20) / ChuteEntryStep);

            for (int lane = lane0; lane <= lane1; lane++)
            {
                if (!TerrainFeatures.TryGetChute(seed, s, lane, out double jitter, out double phase)) continue;

                double previous = TerrainFeatures.ChutePresence(seed, s, lane, (k0 - 1) * ChuteEntryStep);
                for (long k = k0; k <= k1; k++)
                {
                    double zg = k * ChuteEntryStep;
                    double presence = TerrainFeatures.ChutePresence(seed, s, lane, zg);
                    bool opens = previous < ChuteEntryPresence && presence >= ChuteEntryPresence;
                    previous = presence;
                    if (!opens) continue;

                    double z = zg - 10;
                    double centre = TerrainFeatures.ChuteCentre(lane, z, jitter, phase);
                    var sign = new PropPlan
                    {
                        Kind = PropKind.InfoSign, Z = z, Count = 1, Text = HalfpipeText, Variant = HalfpipeStyle
                    };

                    int side = TerrainFeatures.U01(seed, lane, unchecked((int)k), SaltSide) < 0.5 ? -1 : 1;
                    double offset = TerrainFeatures.ChuteHalfWidth + 6 + half;
                    if (!PlaceBeside(seed, s, sign, centre, offset, side, 5, 3, minX, minZ, maxX, maxZ, signs))
                    {
                        PlaceBeside(seed, s, sign, centre, offset, -side, 5, 3, minX, minZ, maxX, maxZ, signs);
                    }
                }
            }
        }

        // The way-boards above every canyon and mine shaft (BigRideSigns): where the ground is taken, further out, and then further up or down the hill
        private static void AddBigRideSigns(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<PropPlan> signs)
        {
            if (!BigRideLayout.Enabled(s)) return;

            var rides = new List<BigRide>();
            BigRideLayout.InRect(seed, s, minX - TerrainFeatures.LanePitch, minZ + BigRideSigns.Least, maxX + TerrainFeatures.LanePitch, maxZ + BigRideSigns.Most, rides);
            var boards = new List<BigRideSigns.Board>();
            for (int i = 0; i < rides.Count; i++)
            {
                boards.Clear();
                BigRideSigns.For(seed, s, rides[i], boards);
                for (int k = 0; k < boards.Count; k++)
                {
                    BigRideSigns.Board board = boards[k];
                    var sign = new PropPlan { Kind = PropKind.InfoSign, Count = 1, Text = board.Text, Variant = board.Style };
                    bool placed = false;
                    for (int row = 0; row < 14 && !placed; row++)
                    {
                        // 0, 10 up, 10 down, 20 up...
                        sign.Z = board.Z + ((row & 1) == 0 ? 1 : -1) * 10 * ((row + 1) / 2);
                        double above = rides[i].Z - sign.Z;
                        if (above < BigRideSigns.Least || above > BigRideSigns.Most) continue;
                        placed = PlaceBeside(seed, s, sign, board.CentreX, board.Offset, board.Side, 4, 8, minX, minZ, maxX, maxZ, signs);
                    }
                }
            }
        }

        // A row of GLACIER warnings across the slope above each ice field, on the snow before it
        private static void AddGlacierSigns(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<PropPlan> signs)
        {
            if (!GlacierLayout.Enabled(s)) return;

            int band0 = Math.Max(0, GlacierLayout.BandOf(minZ) - 1);
            int band1 = Math.Max(0, GlacierLayout.BandOf(maxZ + GlacierWarning + 50)) + 1;
            double half = PropArt.WarningSignWidth(GlacierWord) * 0.5;

            for (int band = band0; band <= band1; band++)
            {
                double z = GlacierRowZ(seed, band);
                if (z + 20 < minZ || z - 20 >= maxZ) continue;

                int k0 = (int)Math.Floor((minX - 60) / GlacierSignSpacing);
                int k1 = (int)Math.Floor((maxX + 60) / GlacierSignSpacing);
                for (int k = k0; k <= k1; k++)
                {
                    var sign = new PropPlan
                    {
                        Kind = PropKind.WarningSign, Count = 1, Text = GlacierWord,
                        X = (k + 0.5) * GlacierSignSpacing + (TerrainFeatures.U01(seed, k, band, SaltSide) - 0.5) * 40,
                        Z = z + (TerrainFeatures.U01(seed, k, band, SaltJitter) - 0.5) * 16,
                        Yaw = (float)((TerrainFeatures.U01(seed, k, band, SaltYaw) - 0.5) * 20)
                    };

                    if (Inside(sign, minX, minZ, maxX, maxZ) && SignClear(seed, s, sign.X, sign.Z, sign.Yaw, half))
                    {
                        signs.Add(sign);
                    }
                }
            }
        }

        /// <summary>
        /// The z of band b's row of GLACIER warnings: GlacierWarningLater above its ice, in the snow
        /// at the foot of the town before it, past the end of its streets.
        /// </summary>
        public static double GlacierRowZ(int seed, int band)
        {
            return GlacierLayout.FieldStart(band) - GlacierWarningLater;
        }

        // A row of signs across the slope before each of the course's sections that is announced
        // (SectionFlags.Banner; SectionRowZ says where), spaced and jittered as the GLACIER rows:
        // HOLLYPINE above the town, BOULDER FIELD on the glacier's snow tail, TREE LINE on the
        // couloir's last, lowest walls, MOGULS where the first bumps rise and so on. A sign keeps off
        // the higher walls and away from the tree line's trunks.
        private static void AddSectionSigns(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<PropPlan> signs)
        {
            if (maxZ + 200 < CourseMap.HighCountryZ) return;

            List<TreeLineTree> trunks = null;
            int c0 = Math.Max(0, CourseMap.CycleOf(minZ - 200));
            int c1 = CourseMap.CycleOf(maxZ + 200);
            int k0 = (int)Math.Floor((minX - 60) / GlacierSignSpacing);
            int k1 = (int)Math.Floor((maxX + 60) / GlacierSignSpacing);

            for (int c = c0; c <= c1; c++)
            {
                for (int order = 0; order < CourseMap.SectionsPerCycle; order++)
                {
                    CourseSection section = CourseMap.SectionInOrder(order);
                    if (!CourseMap.HasFlag(section, SectionFlags.Banner)) continue;

                    double z = SectionRowZ(seed, section, c);
                    if (z + 20 < minZ || z - 20 >= maxZ) continue;

                    string text = CourseMap.Title(section);
                    double half = PropArt.WarningSignWidth(text) * 0.5;

                    // One row number to every section of every cycle (the section's number is under 16);
                    // the first town keeps the row it has always had
                    int row = unchecked(4096 + c * 16 + (int)section);
                    for (int k = k0; k <= k1; k++)
                    {
                        var sign = new PropPlan
                        {
                            Kind = PropKind.WarningSign, Count = 1, Text = text,
                            X = (k + 0.5) * GlacierSignSpacing + (TerrainFeatures.U01(seed, k, row, SaltSide) - 0.5) * 40,
                            Z = z + (TerrainFeatures.U01(seed, k, row, SaltJitter) - 0.5) * 16,
                            Yaw = (float)((TerrainFeatures.U01(seed, k, row, SaltYaw) - 0.5) * 20)
                        };

                        if (!Inside(sign, minX, minZ, maxX, maxZ) || !SignClear(seed, s, sign.X, sign.Z, sign.Yaw, half, true)) continue;

                        if (trunks == null) trunks = new List<TreeLineTree>();
                        if (CourseMap.NearestTree(seed, sign.X, sign.Z, SignTrunkClear, trunks) < SignTrunkClear) continue;
                        signs.Add(sign);
                    }
                }
            }
        }

        /// <summary>World z of the row of signs of a section of a cycle, for the sections with SectionFlags.Banner.</summary>
        public static double SectionRowZ(int seed, CourseSection section, int cycle)
        {
            switch (section)
            {
                case CourseSection.Town:
                    return CourseMap.SectionStart(section, cycle) - TownSignBefore;
                case CourseSection.LightShow:
                    return Math.Max(CourseMap.SectionStart(section, cycle) - LightShowSignBefore, GlacierLayout.FieldEnd(seed, cycle) + 16);
                case CourseSection.Boulders:
                    return CourseMap.SectionStart(section, cycle) - BouldersSignBefore;
                case CourseSection.IceRiver:
                    return CourseMap.SectionStart(section, cycle) - IceRiverSignBefore;
                case CourseSection.Lake:
                    return CourseMap.SectionStart(section, cycle) - LakeSignBefore;
                case CourseSection.Couloir:
                    return CourseMap.SectionStart(section, cycle) - CouloirWarning;
                case CourseSection.TreeLine:
                    return CourseMap.SectionStart(section, cycle) - TreeLineSignBefore;
                case CourseSection.Cliffs:
                    return CourseMap.SectionStart(section, cycle) + CliffsSignAfter;
                case CourseSection.TrickPark:
                    return CourseMap.SectionStart(section, cycle) - TrickParkSignBefore;
                case CourseSection.Lodge:
                    return CourseMap.SectionStart(section, cycle) - LodgeSignBefore;
                case CourseSection.Resort:
                    return CourseMap.SectionStart(section, cycle) + ResortSignAfter;
                case CourseSection.Moguls:
                    return CourseMap.SectionStart(section, cycle) + MogulsSignAfter;
                default:
                    throw new ArgumentOutOfRangeException(nameof(section));
            }
        }

        // A CREVASSE warning on the ice beside the top of every crevasse; one for all the holes of a cell, by its first
        private static void AddCrevasseSigns(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ,
            List<PropPlan> signs)
        {
            if (!GlacierLayout.Enabled(s)) return;

            var crevasses = new List<Crevasse>();
            if (GlacierLayout.CrevassesInRect(seed, s, minX - 30, minZ - 30, maxX + 30, maxZ + 30, crevasses) == 0) return;

            double half = PropArt.WarningSignWidth(CrevasseWord) * 0.5;
            for (int i = 0; i < crevasses.Count; i++)
            {
                Crevasse c = crevasses[i];
                if (i > 0 && crevasses[i - 1].Column == c.Column && crevasses[i - 1].Row == c.Row) continue;
                Crevasse[] cell = GlacierLayout.PiecesOf(seed, s, c.Column, c.Row);
                int first = TerrainFeatures.U01(seed, c.Column, c.Row, SaltSide) < 0.5 ? -1 : 1;

                // A rung leaves the ice open on one side of it: the board stands on the other
                if (c.Kind == CrevasseKind.Ladder)
                    first = cell[0].MinX + cell[0].MaxX < (2 * c.Column + 1) * GlacierLayout.ColumnQuads * GlacierLayout.Quad ? -1 : 1;
                bool placed = false;

                for (int turn = 0; turn < 2 && !placed; turn++)
                {
                    int side = turn == 0 ? first : -first;
                    for (int step = 0; step < 2 && !placed; step++)
                    {
                        // Out from the edge beside the board, not from the widest place of a hole that wanders
                        double reach = 7 + half + step * 4, z = cell[0].MinZ + 6;
                        var sign = new PropPlan
                        {
                            Kind = PropKind.WarningSign, Count = 1, Text = CrevasseWord,
                            X = CrevasseEdge(cell, side, z, 12) + side * reach,
                            Z = z,
                            Yaw = side * 8f
                        };

                        if (!SignClear(seed, s, sign.X, sign.Z, sign.Yaw, half)) continue;
                        placed = true;
                        if (Inside(sign, minX, minZ, maxX, maxZ)) signs.Add(sign);
                    }
                }
            }
        }

        // The edge furthest out to that side of whichever of a cell's holes lie within reach metres of z
        private static double CrevasseEdge(Crevasse[] cell, int side, double z, double reach)
        {
            double edge = cell[0].EdgeX(side, z, reach);
            for (int k = 1; k < cell.Length; k++)
            {
                if (cell[k].MinZ > z + reach || cell[k].MaxZ < z - reach) continue;
                double other = cell[k].EdgeX(side, z, reach);
                edge = side < 0 ? Math.Min(edge, other) : Math.Max(edge, other);
            }
            return edge;
        }

        /// <summary>
        /// Stand a sign beside a line: offset metres to one side of centreX (side -1 left, +1
        /// right), turned a little toward the line. If the ground there is taken, try further out
        /// in steps. True when it found a spot (whether or not it is in the rectangle).
        /// </summary>
        private static bool PlaceBeside(int seed, TerrainFeatureSettings s, PropPlan sign, double centreX, double offset,
            int side, double step, int tries, double minX, double minZ, double maxX, double maxZ, List<PropPlan> signs)
        {
            double half = SignHalfWidth(sign.Kind, sign.Text);
            sign.Yaw = side * 12f;

            for (int k = 0; k < tries; k++)
            {
                sign.X = centreX + side * (offset + k * step);
                if (!SignClear(seed, s, sign.X, sign.Z, sign.Yaw, half)) continue;

                if (Inside(sign, minX, minZ, maxX, maxZ)) signs.Add(sign);
                return true;
            }
            return false;
        }

        /// <summary>
        /// True where a sign of this half width may stand: past the spawn and off the start lane,
        /// not on reserved ground, not on a run's snow (its edge is fine) and clear of crevasses.
        /// Signs are the one thing that may stand on the ice. With onWalls (the course's sign rows)
        /// a sign may stand on up to SignWallLimit of couloir wall, end to end, where IsReserved
        /// keeps the scatter off from TerrainFeatures.CouloirWallReserve up.
        /// </summary>
        private static bool SignClear(int seed, TerrainFeatureSettings s, double x, double z, float yaw, double half,
            bool onWalls = false)
        {
            if (z < SpawnZ) return false;
            if (z < StartLaneZ && Math.Abs(x) < StartLaneHalfWidth + half) return false;

            // Along the board (its local x after the turn), end to end
            double radians = yaw * Math.PI / 180;
            double ax = Math.Cos(radians);
            double az = -Math.Sin(radians);
            for (int k = -2; k <= 2; k++)
            {
                double t = k * 0.5 * half;
                double px = x + ax * t;
                double pz = z + az * t;
                if (onWalls)
                {
                    if (CourseMap.CouloirWall(seed, px, pz) > SignWallLimit) return false;
                    if (TerrainFeatures.IsReservedApartFromWalls(seed, s, px, pz)) return false;
                }
                else if (TerrainFeatures.IsReserved(seed, s, px, pz))
                {
                    return false;
                }
                if (RunLayout.IsOnRun(seed, s, px, pz)) return false;
                if (GlacierLayout.NearCrevasse(seed, s, px, pz, CrevasseClear)) return false;
            }
            return true;
        }

        #endregion

        #region Sizes and details

        /// <summary>Half the width of a sign's board (or diamond) for its kind and text.</summary>
        public static double SignHalfWidth(PropKind kind, string text)
        {
            switch (kind)
            {
                case PropKind.TrailSign: return PropArt.TrailSignWidth(text) * 0.5;
                case PropKind.WarningSign: return PropArt.WarningSignWidth(text) * 0.5;
                case PropKind.InfoSign: return PropArt.InfoSignWidth(text) * 0.5;
                default: return 0;
            }
        }

        /// <summary>
        /// Half the side of the square of ground a prop keeps for itself, so that the trees,
        /// rocks, coins and rails spawned after it keep clear.
        /// </summary>
        public static float ReserveRadius(PropPlan plan)
        {
            switch (plan.Kind)
            {
                case PropKind.Snowman: return 2.4f;
                case PropKind.Balloons: return 2.4f;
                case PropKind.ChristmasTree: return 3.4f;
                default: return (float)SignHalfWidth(plan.Kind, plan.Text) + 1.8f;
            }
        }

        /// <summary>The colours of a bunch's balloons: all different (up to six).</summary>
        public static void BalloonColours(int seed, int count, int[] colours)
        {
            if (colours == null) return;

            int n = PropArt.BalloonColourCount;
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;

            var rng = new ArtRandom(seed);
            for (int i = n - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                int swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }

            for (int i = 0; i < count && i < colours.Length; i++) colours[i] = order[i % n];
        }

        /// <summary>How high a bunch's balloon floats: 0 low to 2 high.</summary>
        public static int BalloonHeight(int seed, int index)
        {
            return Math.Min(PropArt.BalloonHeights - 1, (int)(TerrainFeatures.U01(seed, index, 0, SaltVariant) * PropArt.BalloonHeights));
        }

        /// <summary>
        /// Which way a bunch's balloon leans from the stake (heading, degrees about +Y) and how far
        /// (tilt, degrees from upright): they fan out evenly round the stake.
        /// </summary>
        public static void BalloonLean(int seed, int index, int count, out float heading, out float tilt)
        {
            count = Math.Max(1, count);
            heading = (float)(index * 360.0 / count + (TerrainFeatures.U01(seed, index, 1, SaltVariant) - 0.5) * 40);
            tilt = (float)(7 + TerrainFeatures.U01(seed, index, 2, SaltVariant) * 7);
        }

        #endregion

        private static bool Inside(PropPlan plan, double minX, double minZ, double maxX, double maxZ)
        {
            return plan.X >= minX && plan.X < maxX && plan.Z >= minZ && plan.Z < maxZ;
        }

        private static double Sq(double v)
        {
            return v * v;
        }
    }
}
