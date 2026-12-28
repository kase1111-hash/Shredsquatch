using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What a structure is. Saved nowhere, but keep it append-only like the other kinds.</summary>
    public enum StructureKind
    {
        Cabin = 0,  // a snowed-in A-frame whose uphill roof is a wind-packed drift: ridden as a ramp
        Lodge = 1   // a log ski lodge beside a groomed run: a landmark and a solid
    }

    /// <summary>
    /// One cabin or lodge. Like everything in TerrainFeatures it is a pure function of the seed,
    /// the settings and its cell, so every chunk agrees on it.
    /// Cabin: (X, Z) is the lip (the roof ridge) and Yaw the launch heading in degrees, turned
    /// from +Z (downhill) toward +X as Unity's Euler(0, Yaw, 0) turns +Z. The drift's entry is
    /// the lip minus CabinZLip along that heading (CabinEntry). A cabin belongs to the chunk that
    /// holds its entry, so the samples that seat the drift's entry are always in that chunk.
    /// Lodge: (X, Z) is the centre of its footprint (deck edge to far eave, LodgeHalfAcross each
    /// way, by LodgeHalfAlong up and down the slope). Yaw turns the model's +Z, the side with the
    /// deck and the big gable, to face the run: -90 when Side is +1 (the lodge stands on the
    /// run's +X side), +90 when Side is -1.
    /// </summary>
    public struct Structure
    {
        public StructureKind Kind;
        public double X;
        public double Z;
        public float Yaw;
        public int CellA;      // cabin: lane column i; lodge: run track
        public int CellB;      // cabin: cell row j; lodge: lodge cell along the track
        public int Side;       // lodge: +1 or -1, the side of the run it stands on; cabin: 0
        public int Variant;    // model variant, 0 to Variants - 1 (the art may use fewer)
    }

    /// <summary>
    /// Where the cabins and the ski lodges stand, as pure functions of the seed, the settings and
    /// world position, like TerrainFeatures: every chunk agrees on them, and a rebuilt chunk gets
    /// the same ones.
    ///
    /// Cabins sit in cells of their own on the chute lanes, from the first row that starts below
    /// CabinStartZ to the last whose landing ends by CabinEndZ: a few tries per cell for a spot
    /// where the drift's body keeps off the terrain's features and the runs, and its landing off
    /// the terrain's reserved ground and the tree runs. Lodges stand beside groomed runs, the deck
    /// LodgeNear from the run's centre line. Both keep off the terrain's own features through
    /// TerrainFeatures.IsReservedByTerrain and BlocksParkByTerrain (never the public IsReserved and
    /// BlocksPark, which fold the structures in and would recurse). Lodges win: no cabin's body or
    /// landing comes within LodgeCabinMargin of one. Where two cells could put structures too
    /// close, the odd one gives way to the even ones beside it (columns for cabins, cells along a
    /// track for lodges), so the spacing holds without any cell asking a cell that asks it back.
    ///
    /// Results are memoised per seed, settings and cell, and the structures that can reach each
    /// chunk-sized square are kept with it, so the per-point questions (IsReserved, BlocksPark,
    /// Blocks, ReliefKeep) cost a few comparisons once a square is known. Safe to call from any
    /// thread: the memo is locked, and a square, once built, never changes.
    /// </summary>
    public static class StructureLayout
    {
        // Cabin drift, by the kicker formulas (ParkFeatureBuilder.GetKickerDims) with a deeper
        // bottom so the drift never floats over a dip: zLip = L cos a, yLip = -0.1 + L sin a,
        // yBottom = -(0.45 zLip + 0.5), flare = (yLip - yBottom) / tan 30
        public const double CabinWidth = 8.0;           // deck width, the length of the ridge
        public const double CabinAngle = 22.0;          // deck angle in degrees
        public const double CabinSlopeLength = 10.0;
        public const double CabinEntryY = -0.10;        // the entry edge is buried this far
        public const double CabinZLip = 9.272;          // entry to lip along the heading
        public const double CabinYLip = 3.646;          // lip above the entry
        public const double CabinYBottom = -4.672;      // drift bottom below the entry
        public const double CabinSideSlope = 30.0;      // flare angle in degrees
        public const double CabinBodyHalfWidth = 18.4;  // to the buried flare corners
        public const double CabinAfter = 115;           // landing room past the lip: a full-charge flight off the roof at the 0.23 grade's top speed (about 107 m), and 8 m
        public const double CabinStartZ = 3000;         // no cabin row starts above this
        public const double CabinEndZ = 8800;           // every cabin's landing ends by here

        // The cabin's solids (walls, plinth) stand under its downhill roof: from the lip to the
        // downhill eave along the heading, within the roof's half width, below the roof plane.
        // Nothing solid stands past the eave, above the drift or above the roof inside this width.
        public const double CabinEave = 3.0;            // downhill eave past the lip
        public const double CabinRoofHalfWidth = 4.4;   // the roof's half width (the deck's is 4.0)

        // Lodge footprint: LodgeNear to LodgeFar from the run centre, 2 LodgeHalfAlong down the slope
        public const double LodgeNear = 22.0;           // deck edge
        public const double LodgeFar = 44.8;            // far eave
        public const double LodgeHalfAcross = 11.4;     // (LodgeFar - LodgeNear) / 2
        public const double LodgeHalfAlong = 6.8;
        public const double LodgeCentreOffset = 33.4;   // footprint centre from the run centre

        public const int Variants = 3;

        // ReliefKeep rises from 0 at a structure's reserved ground to 1 over these distances,
        // measured in world axes whatever the structure's yaw: KeepAcross in x, KeepAlong in z
        // (down the fall line, where a steeper ramp would push the slope's climb too far)
        public const double KeepAcross = 48;
        public const double KeepAlong = 96;

        // Salts 91-99 (claude.md, Deterministic Placement)
        public const int SaltCabinOn = 91, SaltCabinX = 92, SaltCabinZ = 93, SaltCabinYaw = 94,
                         SaltLodgeOn = 95, SaltLodgePick = 96, SaltLodgeZ = 97, SaltLodgeSide = 98,
                         SaltVariant = 99;

        // Cabin cells: column i is centred on chute lane i (x = 288 i), row j covers
        // z in [384 j, 384 j + 384), the rows of the run segments. Up to CabinTries spots are tried
        // in a cell that rolls a cabin (CabinChance); each try draws its own lip and yaw. Four
        // tries, not three: with three, the strip test left some rider lines with only two cabins
        // from 3 km to 8.8 km. No more than four, or a cell's draws would reach the next row's.
        public const double CabinCellX = TerrainFeatures.LanePitch;
        public const double CabinCellZ = RunLayout.SegmentLength;
        public const double CabinSpread = 100;          // the lip within this of the column's centre, across
        public const double CabinMaxYaw = 8;            // degrees either side of the fall line
        public const int CabinTries = 4;

        // The ground a cabin reserves: the body from CabinRunUp above the entry to the lip,
        // CabinBodyHalfWidth + CabinBodyMargin either side, and the landing fan from the lip,
        // CabinAfter long, CabinFanNearHalf either side at the lip widening by CabinFanSpread per
        // metre (as TryBuildKicker reserves a kicker's). Both stay CabinRowMargin inside the row
        // whatever the yaw, so nothing of a cabin reaches into the next row.
        public const double CabinRunUp = 8;
        public const double CabinBodyMargin = 2;
        public const double CabinFanNearHalf = CabinWidth / 2 + 3;
        public const double CabinFanSpread = 0.6;
        public const double CabinFanFarHalf = CabinFanNearHalf + CabinFanSpread * CabinAfter;
        public const double CabinRowMargin = 4;

        // The strip test samples the body to CabinStripMargin beyond CabinBodyHalfWidth either
        // side, and everything else (the body's ends, the landing strip of CabinBodyHalfWidth
        // either side) to CabinLandingMargin beyond it, so a feature that only grazes a corner
        // still reaches a sample
        public const double CabinStripMargin = 4;
        public const double CabinLandingMargin = 3;

        // The strip test's lattices, in intervals across by along: 5.6 by 4.7 m over the body,
        // 7.1 by 4 m over the landing, closer than the narrowest thing they look for (a tree run's
        // corridor, 13 m across)
        private const int BodyColumns = 8, BodyRows = 5;
        private const int LandingColumns = 6, LandingRows = 27;

        // No two cabins stand closer than this, lip to lip, and neither in the other's landing fan
        public const double CabinSpacing = 120;

        // Lodges: one candidate per run track per LodgeCellSegments segments (a lodge cell), on a
        // groomed one of them, LodgeTopGap to SegmentLength - LodgeBottomGap below its top (the
        // trail signs' rows end 70 m below it), LodgeZTries heights and the side picked by hash
        // before the other
        public const int LodgeCellSegments = 2;
        public const int LodgeZTries = 3;
        public const double LodgeTopGap = 96;
        public const double LodgeBottomGap = 40;
        public const double LodgeCellLength = LodgeCellSegments * RunLayout.SegmentLength;

        // IsReserved: the footprint and LodgeReserveMargin round it, except on the run's side,
        // where it stops at the deck edge (LodgeNear) so the run lining and the signs keep their
        // places. BlocksPark: the footprint and LodgeParkMargin all round.
        public const double LodgeReserveMargin = 6;
        public const double LodgeParkMargin = 12;

        // No cabin's body or landing fan comes this near a lodge's footprint
        public const double LodgeCabinMargin = 10;

        // No two lodges stand closer than this
        public const double LodgeSpacing = 140;

        // Nothing of any structure (its keep included) reaches uphill of this: no run, so no lodge,
        // starts before RunLayout.FirstZ, and cabins start far below
        private const double FirstReachZ = RunLayout.FirstZ + LodgeTopGap - LodgeHalfAlong - LodgeReserveMargin - KeepAlong;

        // Questions further than this from the start (a thousand kilometres) get nothing, so odd
        // input (infinities, huge numbers) never overflows a cell index
        private const double Far = 1e6;

        // A drop fan's polygon (MeetsDropFan), in shares of its reach (Landing + Runout): the arc's
        // tangent at 22.5 degrees off the fall line meets the 45-degree side this far along and out
        // (1 / (sin 22.5 + cos 22.5)), and the far edge this far out past the lip's end (tan 11.25).
        // Both rounded up, so the polygon holds the arc.
        private const double FanSide = 0.76537;
        private const double FanTop = 0.19892;

        // The lodge's sample lines (the ramps brief, 4.2): across, from the deck edge to the far
        // eave and just past the margin beyond it; along, the footprint's ends and the margin
        // beyond them
        private static readonly double[] LodgeAcrossSamples =
        {
            LodgeNear, 26.0, 31.0, 35.0, 40.0, LodgeFar, 51.0
        };
        private static readonly double[] LodgeAlongSamples =
        {
            -(LodgeHalfAlong + LodgeReserveMargin), -LodgeHalfAlong, 0.0, LodgeHalfAlong, LodgeHalfAlong + LodgeReserveMargin
        };

        // The memo: squares of AreaSize lined up with the chunks (a 256 m chunk is one square),
        // reaching AreaPad past their edges so the apron ring of a chunk's mesh stays in its square
        private const double AreaSize = 256;
        private const double AreaOffset = 128;
        private const double AreaPad = 8;
        private const int MemoLimit = 4096;     // cells and squares remembered before the memo starts over
        private const int SettingsLimit = 16;   // seeds and settings remembered at once

        private static readonly object Gate = new object();
        private static readonly Dictionary<Fingerprint, Memo> Memos = new Dictionary<Fingerprint, Memo>();
        private static readonly Site[] NoSites = new Site[0];
        private static int _entries;
        private static Memo _lastMemo;
        private static volatile Area _lastArea;

        /// <summary>True when the settings place structures at all.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Structures;

        /// <summary>The cabin of cabin cell (i, j), if it has one.</summary>
        public static bool TryGetCabin(int seed, TerrainFeatureSettings s, int i, int j, out Structure cabin)
        {
            cabin = default;
            if (!Enabled(s) || !CabinRowOpen(j) || !CabinRolled(seed, s, i, j)) return false;

            Fingerprint key = Fingerprint.Of(seed, s);
            lock (Gate)
            {
                Site site = CabinSite(MemoFor(key), seed, s, i, j);
                if (site == null) return false;
                cabin = site.Value;
                return true;
            }
        }

        /// <summary>The lodge of lodge cell (track, cell), if it has one.</summary>
        public static bool TryGetLodge(int seed, TerrainFeatureSettings s, int track, int cell, out Structure lodge)
        {
            lodge = default;
            if (!Enabled(s) || !LodgeRolled(seed, s, track, cell)) return false;

            Fingerprint key = Fingerprint.Of(seed, s);
            lock (Gate)
            {
                Site site = LodgeSite(MemoFor(key), seed, s, track, cell);
                if (site == null) return false;
                lodge = site.Value;
                return true;
            }
        }

        /// <summary>
        /// Every structure owned by [minX, maxX) x [minZ, maxZ), added to output: a lodge whose
        /// (X, Z) lies in it, a cabin whose entry (CabinEntry) lies in it. Half-open, so each
        /// structure belongs to exactly one chunk. Returns how many were added.
        /// </summary>
        public static int StructuresInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<Structure> output)
        {
            if (!Enabled(s) || output == null || !(maxX > minX) || !(maxZ > minZ)) return 0;
            minX = Math.Max(minX, -Far);
            maxX = Math.Min(maxX, Far);
            minZ = Math.Max(minZ, -Far);
            maxZ = Math.Min(maxZ, Far);
            if (!(maxX > minX) || !(maxZ > minZ)) return 0;

            int added = 0;
            Fingerprint key = Fingerprint.Of(seed, s);
            lock (Gate)
            {
                Memo memo = MemoFor(key);

                // A cabin's entry is within CabinSpread + CabinZLip of its column's centre across
                // the slope and inside its row
                double reach = CabinSpread + CabinZLip;
                int i0 = (int)Math.Floor((minX - reach) / CabinCellX);
                int i1 = (int)Math.Ceiling((maxX + reach) / CabinCellX);
                int j0 = Math.Max((int)Math.Floor(minZ / CabinCellZ), (int)Math.Floor(CabinStartZ / CabinCellZ));
                int j1 = Math.Min((int)Math.Floor(maxZ / CabinCellZ), (int)Math.Floor(CabinEndZ / CabinCellZ));
                for (int j = j0; j <= j1; j++)
                {
                    if (!CabinRowOpen(j)) continue;
                    for (int i = i0; i <= i1; i++)
                    {
                        if (!CabinRolled(seed, s, i, j)) continue;
                        Site site = CabinSite(memo, seed, s, i, j);
                        if (site == null) continue;

                        CabinEntry(in site.Value, out double x, out double z);
                        if (x < minX || x >= maxX || z < minZ || z >= maxZ) continue;
                        output.Add(site.Value);
                        added++;
                    }
                }

                // A lodge stands within the run's wander and LodgeCentreOffset of its track's line,
                // inside its lodge cell
                double lodgeReach = RunLayout.Meander + LodgeCentreOffset;
                int t0 = RunLayout.TrackOf(minX - lodgeReach);
                int t1 = RunLayout.TrackOf(maxX + lodgeReach);
                int c0 = Math.Max((int)Math.Floor(minZ / LodgeCellLength), (int)Math.Floor(RunLayout.FirstZ / LodgeCellLength));
                int c1 = (int)Math.Floor(maxZ / LodgeCellLength);
                for (int cell = c0; cell <= c1; cell++)
                {
                    for (int track = t0; track <= t1; track++)
                    {
                        if (!LodgeRolled(seed, s, track, cell)) continue;
                        Site site = LodgeSite(memo, seed, s, track, cell);
                        if (site == null) continue;

                        Structure lodge = site.Value;
                        if (lodge.X < minX || lodge.X >= maxX || lodge.Z < minZ || lodge.Z >= maxZ) continue;
                        output.Add(lodge);
                        added++;
                    }
                }
            }
            return added;
        }

        /// <summary>True on a structure's footprint, a cabin's run-up and its landing fan: nothing is scattered there.</summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s)) return false;
            Site[] sites = SitesAt(seed, s, x, z);
            for (int k = 0; k < sites.Length; k++)
            {
                if (sites[k].Reserves(x, z)) return true;
            }
            return false;
        }

        /// <summary>IsReserved with margins: park lines keep off.</summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s)) return false;
            Site[] sites = SitesAt(seed, s, x, z);
            for (int k = 0; k < sites.Length; k++)
            {
                if (sites[k].KeepsParkOff(x, z)) return true;
            }
            return false;
        }

        /// <summary>
        /// True inside the solid parts: a lodge's hall, deck and plinth; a cabin's walls and
        /// plinth, the box from the lip to CabinEave by CabinRoofHalfWidth each side. Coins and
        /// power-ups dodge them.
        /// </summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s)) return false;
            Site[] sites = SitesAt(seed, s, x, z);
            for (int k = 0; k < sites.Length; k++)
            {
                if (sites[k].IsSolid(x, z)) return true;
            }
            return false;
        }

        /// <summary>
        /// True when the convex polygon meets the solid parts of Blocks grown by margin on every
        /// side: a lodge's footprint, a cabin's box from the lip to CabinEave. The polygon is world
        /// corners (x0, z0, x1, z1, ...) in order, either way round. Park kickers test their whole
        /// landing fan with it, as a lodge can sit between the rows that BlocksPark samples.
        /// </summary>
        public static bool MeetsSolid(int seed, TerrainFeatureSettings s, double[] polygon, double margin)
        {
            if (!Enabled(s) || polygon == null || polygon.Length < 6 || polygon.Length % 2 != 0) return false;
            margin = margin > 0 ? margin : 0;

            // A solid grown by margin on every side reaches up to margin times root 2 past its own
            // bounds (a turned cabin's corners), so the polygon's bounds are grown by that: every
            // solid that can meet the polygon then has a point inside them
            Bounds(polygon, out double minX, out double minZ, out double maxX, out double maxZ);
            double reach = margin * Math.Sqrt(2);
            minX -= reach;
            minZ -= reach;
            maxX += reach;
            maxZ += reach;

            // Nothing reaches uphill of FirstReachZ, and odd input (NaN, infinities, beyond Far)
            // meets nothing, as in SitesAt
            if (!(maxZ >= FirstReachZ) || !(maxZ < Far) || !(minZ > -Far) || !(maxX < Far) || !(minX > -Far)) return false;

            // Overlap wants the corners counter-clockwise
            if (TwiceArea(polygon) < 0) polygon = Reversed(polygon);

            // Every square those bounds reach: a square lists each structure whose ground reaches
            // it, and the solids lie inside that ground
            int ax0 = (int)Math.Floor((minX + AreaOffset) / AreaSize);
            int ax1 = (int)Math.Floor((maxX + AreaOffset) / AreaSize);
            int az0 = (int)Math.Floor((Math.Max(minZ, FirstReachZ) + AreaOffset) / AreaSize);
            int az1 = (int)Math.Floor((maxZ + AreaOffset) / AreaSize);
            Fingerprint key = Fingerprint.Of(seed, s);
            for (int az = az0; az <= az1; az++)
            {
                for (int ax = ax0; ax <= ax1; ax++)
                {
                    Site[] sites;
                    lock (Gate)
                    {
                        sites = AreaAt(MemoFor(key), seed, s, ax, az).Sites;
                    }

                    for (int k = 0; k < sites.Length; k++)
                    {
                        if (sites[k].SolidMeets(polygon, minX, minZ, maxX, maxZ, margin)) return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// How much terrain relief may stand at (x, z), 0 to 1: 0 on a structure's footprint and on
        /// a cabin's run-up and landing, rising smoothly to 1 over KeepAcross in x and KeepAlong in
        /// z outside them. Exactly 1 everywhere when !Enabled(s).
        /// The distance is taken in world axes scaled by those two ramps, d = min over the reserved
        /// ground of hypot(dx / KeepAcross, dz / KeepAlong), and the keep is Smooth(0, 1, d): so it
        /// is continuous, and it changes by at most 1.5 / KeepAcross per metre across the slope and
        /// 1.5 / KeepAlong per metre down it, whatever the structures' yaws.
        /// </summary>
        public static double ReliefKeep(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!Enabled(s)) return 1;
            Site[] sites = SitesAt(seed, s, x, z);
            if (sites.Length == 0) return 1;

            double nearest = 1;
            double sx = x / KeepAcross;
            double sz = z / KeepAlong;
            for (int k = 0; k < sites.Length; k++)
            {
                Site site = sites[k];
                if (x < site.KeepMinX || x > site.KeepMaxX || z < site.KeepMinZ || z > site.KeepMaxZ) continue;
                if (site.Reserves(x, z)) return 0;

                double d = site.ScaledDistance(sx, sz);
                if (d < nearest) nearest = d;
            }
            return TerrainFeatures.Smooth(0, 1, nearest);
        }

        /// <summary>The drift's entry of a cabin: the lip moved CabinZLip back along the heading.</summary>
        public static void CabinEntry(in Structure cabin, out double x, out double z)
        {
            double yaw = cabin.Yaw * System.Math.PI / 180.0;
            x = cabin.X - CabinZLip * System.Math.Sin(yaw);
            z = cabin.Z - CabinZLip * System.Math.Cos(yaw);
        }

        #region Cabins

        // A row holds cabins when it starts below CabinStartZ and the furthest a landing in it can
        // reach (CabinRowMargin short of its bottom) is no further than CabinEndZ
        private static bool CabinRowOpen(int j)
        {
            double top = j * CabinCellZ;
            return top >= CabinStartZ && top + CabinCellZ - CabinRowMargin <= CabinEndZ;
        }

        private static bool CabinRolled(int seed, TerrainFeatureSettings s, int i, int j)
        {
            return TerrainFeatures.U01(seed, i, j, SaltCabinOn) < s.CabinChance;
        }

        private static Site CabinSite(Memo memo, int seed, TerrainFeatureSettings s, int i, int j)
        {
            if (!CabinRowOpen(j) || !CabinRolled(seed, s, i, j)) return null;

            long id = Pack(i, j);
            if (memo.Cabins.TryGetValue(id, out Site site)) return site;

            site = PlaceCabin(memo, seed, s, i, j);
            Remember(memo.Cabins, id, site);
            return site;
        }

        // Up to CabinTries spots, each with its own lip and yaw (b = 4 j + try, so each row has
        // draws of its own): the first whose strips are clear, that keeps clear of the lodges and,
        // in an odd column, of the cabins in the even columns either side
        private static Site PlaceCabin(Memo memo, int seed, TerrainFeatureSettings s, int i, int j)
        {
            double top = j * CabinCellZ;
            double bottom = top + CabinCellZ;

            for (int attempt = 0; attempt < CabinTries; attempt++)
            {
                int b = unchecked(j * 4 + attempt);
                float yaw = (float)((2 * TerrainFeatures.U01(seed, i, b, SaltCabinYaw) - 1) * CabinMaxYaw);

                // The run-up's uphill corners and the landing fan's far corners stay inside the row:
                // at yaw 0 the lip lies in [top + 21.3, bottom - 106]
                double radians = Math.Abs(yaw * Math.PI / 180.0);
                double cos = Math.Cos(radians);
                double sin = Math.Sin(radians);
                double zMin = top + CabinRowMargin + (CabinZLip + CabinRunUp) * cos + (CabinBodyHalfWidth + CabinBodyMargin) * sin;
                double zMax = bottom - CabinRowMargin - CabinAfter * cos - CabinFanFarHalf * sin;

                var cabin = new Structure
                {
                    Kind = StructureKind.Cabin,
                    X = i * CabinCellX + (2 * TerrainFeatures.U01(seed, i, b, SaltCabinX) - 1) * CabinSpread,
                    Z = zMin + TerrainFeatures.U01(seed, i, b, SaltCabinZ) * (zMax - zMin),
                    Yaw = yaw,
                    CellA = i,
                    CellB = j,
                    Side = 0,
                    Variant = PickVariant(seed, i, j)
                };

                Site site = Site.ForCabin(in cabin);
                if (!CabinStripClear(memo, seed, s, site)) continue;
                if (CabinMeetsLodge(memo, seed, s, site)) continue;
                if (!CabinSpaced(memo, seed, s, site)) continue;
                return site;
            }
            return null;
        }

        // The strip test of the ramps brief (4.2), on lattices closer than its samples so that
        // nothing as narrow as a tree run fits between them:
        //  - the body, from CabinRunUp above the entry to the lip, keeps off the terrain's reserved
        //    ground, its park keep-outs other than the rollers (chute bands, drops' margins, the
        //    glacier) and every run's cleared strip;
        //  - the landing strip, from the lip for CabinAfter and CabinBodyHalfWidth either side,
        //    keeps off the reserved ground and the tree runs' corridors (a groomed run may pass
        //    under a landing: its lining stops where the ground is reserved).
        // Drop and cliff fans are tested as the polygons they are, so a slanting fan edge cannot
        // slip between the samples.
        private static bool CabinStripClear(Memo memo, int seed, TerrainFeatureSettings s, Site site)
        {
            double bodyHalf = CabinBodyHalfWidth + CabinStripMargin;
            double bodyTop = -(CabinZLip + CabinRunUp + CabinLandingMargin);
            for (int row = 0; row <= BodyRows; row++)
            {
                double t = bodyTop + (CabinLandingMargin - bodyTop) * row / BodyRows;
                for (int column = 0; column <= BodyColumns; column++)
                {
                    site.World(bodyHalf * (2.0 * column / BodyColumns - 1), t, out double x, out double z);
                    if (TerrainFeatures.IsReservedByTerrain(seed, s, x, z)
                        || TerrainFeatures.BlocksParkByTerrain(seed, memo.NoRollers, x, z)
                        || RunLayout.ClearsTrees(seed, s, x, z))
                    {
                        return false;
                    }
                }
            }

            double landingHalf = CabinBodyHalfWidth + CabinLandingMargin;
            double landingSpan = CabinAfter + 2 * CabinLandingMargin;
            for (int row = 0; row <= LandingRows; row++)
            {
                double t = -CabinLandingMargin + landingSpan * row / LandingRows;
                for (int column = 0; column <= LandingColumns; column++)
                {
                    site.World(landingHalf * (2.0 * column / LandingColumns - 1), t, out double x, out double z);
                    if (TerrainFeatures.IsReservedByTerrain(seed, s, x, z) || OnTreeRun(seed, s, x, z)) return false;
                }
            }

            double[] body = site.LocalQuad(-bodyHalf, bodyHalf, -(CabinZLip + CabinRunUp), -bodyHalf, bodyHalf, 0);
            double[] landing = site.LocalQuad(-CabinBodyHalfWidth, CabinBodyHalfWidth, 0, -CabinBodyHalfWidth, CabinBodyHalfWidth, CabinAfter);
            return !MeetsDropFan(seed, s, body) && !MeetsDropFan(seed, s, landing) && !MeetsBigRide(seed, s, site);
        }

        // The landing fans out past the strip tested above: neither it nor the run-up lies on a canyon's or a mine shaft's strip
        private static bool MeetsBigRide(int seed, TerrainFeatureSettings s, Site site)
        {
            var rides = new List<BigRide>();
            const double above = BigRideLayout.RoomAbove, below = BigRideLayout.RoomBelow;
            BigRideLayout.InRect(seed, s, site.ReservedMinX, site.ReservedMinZ - below, site.ReservedMaxX, site.ReservedMaxZ + above, rides);
            foreach (BigRide r in rides)
            {
                double[] strip = Rect(r.X - r.HalfWidth, r.Z - above, r.X + r.HalfWidth, r.End + below);
                foreach (double[] part in site.Reserved)
                {
                    if (Overlap(strip, part)) return true;
                }
            }
            return false;
        }

        // On the cleared corridor of a tree run (its funnels included)
        private static bool OnTreeRun(int seed, TerrainFeatureSettings s, double x, double z)
        {
            return RunLayout.ClearsTrees(seed, s, x, z)
                && RunLayout.KindOf(seed, s, RunLayout.TrackOf(x), RunLayout.SegmentOf(z)) == RunKind.TreeRun;
        }

        // Lodges win: true when a lodge's footprint, grown by LodgeCabinMargin, meets the cabin's
        // reserved body or its landing fan
        private static bool CabinMeetsLodge(Memo memo, int seed, TerrainFeatureSettings s, Site cabin)
        {
            double reachX = RunLayout.Meander + LodgeFar + LodgeCabinMargin;
            double reachZ = LodgeHalfAlong + LodgeCabinMargin;
            int t0 = RunLayout.TrackOf(cabin.ReservedMinX - reachX);
            int t1 = RunLayout.TrackOf(cabin.ReservedMaxX + reachX);
            int c0 = (int)Math.Floor((cabin.ReservedMinZ - reachZ) / LodgeCellLength);
            int c1 = (int)Math.Floor((cabin.ReservedMaxZ + reachZ) / LodgeCellLength);

            for (int track = t0; track <= t1; track++)
            {
                for (int cell = c0; cell <= c1; cell++)
                {
                    Site lodge = LodgeSite(memo, seed, s, track, cell);
                    if (lodge == null) continue;

                    double[] grown = Rect(lodge.Value.X - LodgeHalfAcross - LodgeCabinMargin, lodge.Value.Z - LodgeHalfAlong - LodgeCabinMargin,
                        lodge.Value.X + LodgeHalfAcross + LodgeCabinMargin, lodge.Value.Z + LodgeHalfAlong + LodgeCabinMargin);
                    if (Overlap(grown, cabin.Reserved[0]) || Overlap(grown, cabin.Reserved[1])) return true;
                }
            }
            return false;
        }

        // A cabin in an odd column gives way to the cabins in the even columns either side of it
        // in its row (no closer than CabinSpacing, neither body in the other's landing fan). Cabins
        // in even columns never ask, and two even columns are 576 m apart, so this never recurses.
        // Rows need nothing: a cabin keeps inside its row, and lips in neighbouring rows are at
        // least 127 m apart down the slope.
        private static bool CabinSpaced(Memo memo, int seed, TerrainFeatureSettings s, Site cabin)
        {
            int i = cabin.Value.CellA;
            if ((i & 1) == 0) return true;

            for (int side = -1; side <= 1; side += 2)
            {
                Site other = CabinSite(memo, seed, s, i + side, cabin.Value.CellB);
                if (other == null) continue;

                double dx = other.Value.X - cabin.Value.X;
                double dz = other.Value.Z - cabin.Value.Z;
                if (dx * dx + dz * dz < CabinSpacing * CabinSpacing) return false;
                if (Overlap(cabin.Reserved[0], other.Reserved[1]) || Overlap(other.Reserved[0], cabin.Reserved[1])) return false;
            }
            return true;
        }

        #endregion

        #region Lodges

        private static bool LodgeRolled(int seed, TerrainFeatureSettings s, int track, int cell)
        {
            return TerrainFeatures.U01(seed, track, cell, SaltLodgeOn) < s.LodgeChance;
        }

        private static Site LodgeSite(Memo memo, int seed, TerrainFeatureSettings s, int track, int cell)
        {
            if (!RunLayout.Enabled(s) || !LodgeRolled(seed, s, track, cell)) return null;

            long id = Pack(track, cell);
            if (memo.Lodges.TryGetValue(id, out Site site)) return site;

            site = PlaceLodge(memo, seed, s, track, cell);
            Remember(memo.Lodges, id, site);
            return site;
        }

        // The segment picked by hash, else the other one, if groomed; on it LodgeZTries heights
        // (u, u + 1/3, u + 2/3 of the way down its middle), each on the side picked by hash first
        private static Site PlaceLodge(Memo memo, int seed, TerrainFeatureSettings s, int track, int cell)
        {
            int pick = (int)(TerrainFeatures.U01(seed, track, cell, SaltLodgePick) * LodgeCellSegments);
            int firstSide = TerrainFeatures.U01(seed, track, cell, SaltLodgeSide) < 0.5 ? -1 : 1;
            double u0 = TerrainFeatures.U01(seed, track, cell, SaltLodgeZ);
            double span = RunLayout.SegmentLength - LodgeTopGap - LodgeBottomGap;

            for (int k = 0; k < LodgeCellSegments; k++)
            {
                int segment = cell * LodgeCellSegments + (pick + k) % LodgeCellSegments;
                RunKind kind = RunLayout.KindOf(seed, s, track, segment);
                if (kind != RunKind.Open && kind != RunKind.Fenced && kind != RunKind.Lit) continue;

                double top = segment * RunLayout.SegmentLength;
                for (int zt = 0; zt < LodgeZTries; zt++)
                {
                    double u = u0 + zt / (double)LodgeZTries;
                    if (u >= 1) u -= 1;
                    double z = top + LodgeTopGap + u * span;
                    double centre = RunLayout.CentreX(seed, track, z);

                    for (int turn = 0; turn < 2; turn++)
                    {
                        int side = turn == 0 ? firstSide : -firstSide;
                        if (!LodgeClear(seed, s, centre, z, side)) continue;

                        var lodge = new Structure
                        {
                            Kind = StructureKind.Lodge,
                            X = centre + side * LodgeCentreOffset,
                            Z = z,
                            Yaw = side > 0 ? -90f : 90f,
                            CellA = track,
                            CellB = cell,
                            Side = side,
                            Variant = PickVariant(seed, track, -1 - cell)
                        };
                        if (!LodgeSpaced(memo, seed, s, in lodge)) continue;
                        return Site.ForLodge(in lodge);
                    }
                }
            }
            return null;
        }

        // The ramps brief's sample lines (4.2) on the given side of the run: off the terrain's
        // reserved ground, every run's cleared strip and the glacier's margin (rollers and the
        // chute bands are fine: the plinth absorbs them, and a lodge is no landing). Drop and cliff
        // fans are tested as polygons against the footprint.
        private static bool LodgeClear(int seed, TerrainFeatureSettings s, double centre, double z, int side)
        {
            for (int b = 0; b < LodgeAlongSamples.Length; b++)
            {
                double pz = z + LodgeAlongSamples[b];
                if (GlacierLayout.BlocksFeatures(s, pz)) return false;

                for (int a = 0; a < LodgeAcrossSamples.Length; a++)
                {
                    double px = centre + side * LodgeAcrossSamples[a];
                    if (TerrainFeatures.IsReservedByTerrain(seed, s, px, pz)) return false;
                    if (RunLayout.ClearsTrees(seed, s, px, pz)) return false;
                }
            }

            double near = centre + side * LodgeNear;
            double far = centre + side * LodgeFar;
            double[] footprint = Rect(Math.Min(near, far), z - LodgeHalfAlong, Math.Max(near, far), z + LodgeHalfAlong);
            return !MeetsDropFan(seed, s, footprint);
        }

        // A lodge in an odd cell keeps LodgeSpacing from the lodges of the even cells before and
        // after it on its track (the only ones that can come that close: tracks are 288 m apart).
        // Even cells never ask, so this never recurses.
        private static bool LodgeSpaced(Memo memo, int seed, TerrainFeatureSettings s, in Structure lodge)
        {
            if ((lodge.CellB & 1) == 0) return true;

            for (int step = -1; step <= 1; step += 2)
            {
                Site other = LodgeSite(memo, seed, s, lodge.CellA, lodge.CellB + step);
                if (other == null) continue;

                double dx = other.Value.X - lodge.X;
                double dz = other.Value.Z - lodge.Z;
                if (dx * dx + dz * dz < LodgeSpacing * LodgeSpacing) return false;
            }
            return true;
        }

        #endregion

        #region Shared rules

        private static int PickVariant(int seed, int a, int b)
        {
            return Math.Min(Variants - 1, (int)(TerrainFeatures.U01(seed, a, b, SaltVariant) * Variants));
        }

        // True when a drop's or a cliff's reserved ground (IsReservedByTerrain: the run-up and
        // table, Core + Shoulder either side, then the landing and runout fanning out at 45 degrees,
        // ending in arcs Landing + Runout out from the lip's ends) overlaps the convex polygon. That
        // ground is a strip with a fan below it, which is not convex where the two meet, so it is
        // tested as the two convex pieces; the fan as a polygon round it, each arc inside two
        // tangents (at 0 and 22.5 degrees off the fall line). Each drop's ground stays within its
        // own cell and the next ones (TerrainFeatures.IsReservedByTerrain relies on the same), so
        // these cells are all.
        private static bool MeetsDropFan(int seed, TerrainFeatureSettings s, double[] polygon)
        {
            if (s == null || !s.Enabled || !s.Drops) return false;

            Bounds(polygon, out double minX, out double minZ, out double maxX, out double maxZ);
            int i0 = (int)Math.Floor((minX - 224) / TerrainFeatures.DropCellX) - 1;
            int i1 = (int)Math.Floor((maxX + 224) / TerrainFeatures.DropCellX) + 1;
            int j0 = (int)Math.Floor((minZ - 2 * TerrainFeatures.DropCellZ) / TerrainFeatures.DropCellZ);
            int j1 = (int)Math.Floor(maxZ / TerrainFeatures.DropCellZ) + 1;

            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d)) continue;

                    double half = d.Core + d.Shoulder;
                    double top = d.LipZ - (d.RunUp + d.Table);
                    double end = d.Landing + d.Runout;
                    if (d.LipX + half + end < minX || d.LipX - half - end > maxX || top > maxZ || d.LipZ + end < minZ) continue;

                    double[] runUp = Rect(d.LipX - half, top, d.LipX + half, d.LipZ);
                    double corner = FanSide * end;
                    double edge = FanTop * end;
                    double[] fan =
                    {
                        d.LipX - half, d.LipZ,
                        d.LipX + half, d.LipZ,
                        d.LipX + half + corner, d.LipZ + corner,
                        d.LipX + half + edge, d.LipZ + end,
                        d.LipX - half - edge, d.LipZ + end,
                        d.LipX - half - corner, d.LipZ + corner
                    };
                    if (Overlap(runUp, polygon) || Overlap(fan, polygon)) return true;
                }
            }
            return false;
        }

        #endregion

        #region Geometry

        // Polygons are flat arrays of corners (x0, z0, x1, z1, ...), convex and counter-clockwise
        // in the x-z plane (x to the right, z up the page)

        private static double[] Rect(double minX, double minZ, double maxX, double maxZ)
        {
            return new[] { minX, minZ, maxX, minZ, maxX, maxZ, minX, maxZ };
        }

        private static void Bounds(double[] polygon, out double minX, out double minZ, out double maxX, out double maxZ)
        {
            minX = maxX = polygon[0];
            minZ = maxZ = polygon[1];
            for (int k = 2; k < polygon.Length; k += 2)
            {
                minX = Math.Min(minX, polygon[k]);
                maxX = Math.Max(maxX, polygon[k]);
                minZ = Math.Min(minZ, polygon[k + 1]);
                maxZ = Math.Max(maxZ, polygon[k + 1]);
            }
        }

        // Twice the polygon's signed area, positive when its corners run counter-clockwise; taken
        // from its first corner, so world coordinates lose no precision
        private static double TwiceArea(double[] polygon)
        {
            double x0 = polygon[0];
            double z0 = polygon[1];
            double sum = 0;
            for (int k = 2; k + 3 < polygon.Length; k += 2)
            {
                sum += (polygon[k] - x0) * (polygon[k + 3] - z0) - (polygon[k + 2] - x0) * (polygon[k + 1] - z0);
            }
            return sum;
        }

        // The same corners in the opposite order
        private static double[] Reversed(double[] polygon)
        {
            int n = polygon.Length / 2;
            var reversed = new double[polygon.Length];
            for (int k = 0; k < n; k++)
            {
                reversed[2 * k] = polygon[2 * (n - 1 - k)];
                reversed[2 * k + 1] = polygon[2 * (n - 1 - k) + 1];
            }
            return reversed;
        }

        // True when two convex polygons share any point (touching counts): neither has an edge
        // with the whole of the other strictly outside it
        private static bool Overlap(double[] a, double[] b)
        {
            return !SeparatedBy(a, b) && !SeparatedBy(b, a);
        }

        private static bool SeparatedBy(double[] a, double[] b)
        {
            int n = a.Length / 2;
            for (int k = 0; k < n; k++)
            {
                int next = (k + 1) % n;
                double x0 = a[2 * k];
                double z0 = a[2 * k + 1];
                double ex = a[2 * next] - x0;
                double ez = a[2 * next + 1] - z0;

                bool outside = true;
                for (int m = 0; m < b.Length && outside; m += 2)
                {
                    outside = ex * (b[m + 1] - z0) - ez * (b[m] - x0) < 0;
                }
                if (outside) return true;
            }
            return false;
        }

        // Distance from (x, z) to a convex polygon, 0 inside it
        private static double Distance(double[] polygon, double x, double z)
        {
            bool inside = true;
            double best = double.MaxValue;
            int n = polygon.Length / 2;
            for (int k = 0; k < n; k++)
            {
                int next = (k + 1) % n;
                double x0 = polygon[2 * k];
                double z0 = polygon[2 * k + 1];
                double ex = polygon[2 * next] - x0;
                double ez = polygon[2 * next + 1] - z0;
                double wx = x - x0;
                double wz = z - z0;
                if (ex * wz - ez * wx < 0) inside = false;

                double length = ex * ex + ez * ez;
                double f = length > 0 ? (wx * ex + wz * ez) / length : 0;
                f = f < 0 ? 0 : (f > 1 ? 1 : f);
                double dx = wx - f * ex;
                double dz = wz - f * ez;
                best = Math.Min(best, dx * dx + dz * dz);
            }
            return inside ? 0 : Math.Sqrt(best);
        }

        private static long Pack(int a, int b)
        {
            return ((long)a << 32) | (uint)b;
        }

        #endregion

        #region Memo

        // The structures whose ground (their relief keep included) reaches a chunk-sized square,
        // padded by AreaPad, so a per-point question only looks at those
        private static Site[] SitesAt(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (!(z >= FirstReachZ) || !(z < Far) || !(Math.Abs(x) < Far)) return NoSites;

            Fingerprint key = Fingerprint.Of(seed, s);
            Area area = _lastArea;
            if (area != null && area.Contains(x, z) && area.Key.Equals(key)) return area.Sites;

            int ax = (int)Math.Floor((x + AreaOffset) / AreaSize);
            int az = (int)Math.Floor((z + AreaOffset) / AreaSize);
            lock (Gate)
            {
                area = AreaAt(MemoFor(key), seed, s, ax, az);
                _lastArea = area;
                return area.Sites;
            }
        }

        // Square (ax, az), built the first time it is asked for. Call with Gate held.
        private static Area AreaAt(Memo memo, int seed, TerrainFeatureSettings s, int ax, int az)
        {
            long id = Pack(ax, az);
            if (!memo.Areas.TryGetValue(id, out Area area))
            {
                area = BuildArea(memo, seed, s, ax, az);
                Remember(memo.Areas, id, area);
            }
            return area;
        }

        private static Area BuildArea(Memo memo, int seed, TerrainFeatureSettings s, int ax, int az)
        {
            double minX = ax * AreaSize - AreaOffset - AreaPad;
            double maxX = (ax + 1) * AreaSize - AreaOffset + AreaPad;
            double minZ = az * AreaSize - AreaOffset - AreaPad;
            double maxZ = (az + 1) * AreaSize - AreaOffset + AreaPad;
            var found = new List<Site>();

            // A cabin's keep reaches at most its lip's spread, the landing fan's far corner and
            // KeepAcross from its column's centre, and KeepAlong past its row
            double cabinReach = CabinSpread + CabinFanFarHalf + CabinAfter + KeepAcross;
            int i0 = (int)Math.Floor((minX - cabinReach) / CabinCellX);
            int i1 = (int)Math.Ceiling((maxX + cabinReach) / CabinCellX);
            int j0 = (int)Math.Floor((minZ - KeepAlong) / CabinCellZ);
            int j1 = (int)Math.Floor((maxZ + KeepAlong) / CabinCellZ);
            for (int j = j0; j <= j1; j++)
            {
                if (!CabinRowOpen(j)) continue;
                for (int i = i0; i <= i1; i++)
                {
                    Site site = CabinSite(memo, seed, s, i, j);
                    if (site != null && site.Touches(minX, minZ, maxX, maxZ)) found.Add(site);
                }
            }

            // A lodge's keep reaches the run's wander, the far eave, the margin and KeepAcross from
            // its track's line, and the footprint's half length, the margin and KeepAlong from its z
            double lodgeReachX = RunLayout.Meander + LodgeFar + LodgeParkMargin + KeepAcross;
            double lodgeReachZ = LodgeHalfAlong + LodgeParkMargin + KeepAlong;
            int t0 = RunLayout.TrackOf(minX - lodgeReachX);
            int t1 = RunLayout.TrackOf(maxX + lodgeReachX);
            int c0 = (int)Math.Floor((minZ - lodgeReachZ) / LodgeCellLength);
            int c1 = (int)Math.Floor((maxZ + lodgeReachZ) / LodgeCellLength);
            for (int cell = c0; cell <= c1; cell++)
            {
                for (int track = t0; track <= t1; track++)
                {
                    Site site = LodgeSite(memo, seed, s, track, cell);
                    if (site != null && site.Touches(minX, minZ, maxX, maxZ)) found.Add(site);
                }
            }

            return new Area(memo.Key, minX, minZ, maxX, maxZ, found.Count == 0 ? NoSites : found.ToArray());
        }

        // Call with Gate held
        private static Memo MemoFor(in Fingerprint key)
        {
            Memo memo = _lastMemo;
            if (memo != null && memo.Key.Equals(key)) return memo;

            if (!Memos.TryGetValue(key, out memo))
            {
                if (Memos.Count >= SettingsLimit)
                {
                    Memos.Clear();
                    _entries = 0;
                }
                memo = new Memo(key);
                Memos.Add(key, memo);
            }
            _lastMemo = memo;
            return memo;
        }

        // Call with Gate held. Past MemoLimit entries everything is forgotten and worked out again
        // as it is asked for (the answers are the same: they are pure functions)
        private static void Remember<T>(Dictionary<long, T> map, long id, T value)
        {
            if (_entries >= MemoLimit)
            {
                foreach (Memo memo in Memos.Values)
                {
                    memo.Cabins.Clear();
                    memo.Lodges.Clear();
                    memo.Areas.Clear();
                }
                _entries = 0;
            }
            map[id] = value;
            _entries++;
        }

        // The seed and every field of the settings: placement reads most of them (the runs, the
        // chutes, drops, cliffs and glacier it keeps off, the two chances), so a change to any
        // field is a new memo. A field added to TerrainFeatureSettings belongs here too.
        private struct Fingerprint : IEquatable<Fingerprint>
        {
            public int Seed;
            public int Flags;
            public int ChuteLaneChance, DropChanceForest, DropChanceExtreme, CliffChanceForest,
                       CliffChanceExtreme, ParkLineChance, CabinChance, LodgeChance;

            public static Fingerprint Of(int seed, TerrainFeatureSettings s)
            {
                Fingerprint f;
                f.Seed = seed;
                f.Flags = (s.Enabled ? 1 : 0) | (s.Rollers ? 2 : 0) | (s.Chutes ? 4 : 0) | (s.Drops ? 8 : 0)
                    | (s.ParkLines ? 16 : 0) | (s.Cliffs ? 32 : 0) | (s.Runs ? 64 : 0) | (s.Glacier ? 128 : 0)
                    | (s.Structures ? 256 : 0) | (s.Relief ? 512 : 0) | (s.Sections ? 1024 : 0) | (s.RollerGrowth ? 2048 : 0)
                    | (s.BigRides ? 4096 : 0) | (s.Hills ? 8192 : 0);
                f.ChuteLaneChance = BitConverter.SingleToInt32Bits(s.ChuteLaneChance);
                f.DropChanceForest = BitConverter.SingleToInt32Bits(s.DropChanceForest);
                f.DropChanceExtreme = BitConverter.SingleToInt32Bits(s.DropChanceExtreme);
                f.CliffChanceForest = BitConverter.SingleToInt32Bits(s.CliffChanceForest);
                f.CliffChanceExtreme = BitConverter.SingleToInt32Bits(s.CliffChanceExtreme);
                f.ParkLineChance = BitConverter.SingleToInt32Bits(s.ParkLineChance);
                f.CabinChance = BitConverter.SingleToInt32Bits(s.CabinChance);
                f.LodgeChance = BitConverter.SingleToInt32Bits(s.LodgeChance);
                return f;
            }

            // The same settings, without the rollers: the cabins' strip test asks the terrain's
            // park keep-outs other than the rollers
            public TerrainFeatureSettings WithoutRollers()
            {
                return new TerrainFeatureSettings
                {
                    Enabled = (Flags & 1) != 0,
                    Rollers = false,
                    Chutes = (Flags & 4) != 0,
                    Drops = (Flags & 8) != 0,
                    ParkLines = (Flags & 16) != 0,
                    Cliffs = (Flags & 32) != 0,
                    Runs = (Flags & 64) != 0,
                    Glacier = (Flags & 128) != 0,
                    Structures = (Flags & 256) != 0,
                    Relief = (Flags & 512) != 0,
                    Sections = (Flags & 1024) != 0,
                    RollerGrowth = (Flags & 2048) != 0,
                    BigRides = (Flags & 4096) != 0,
                    Hills = (Flags & 8192) != 0,
                    ChuteLaneChance = BitConverter.Int32BitsToSingle(ChuteLaneChance),
                    DropChanceForest = BitConverter.Int32BitsToSingle(DropChanceForest),
                    DropChanceExtreme = BitConverter.Int32BitsToSingle(DropChanceExtreme),
                    CliffChanceForest = BitConverter.Int32BitsToSingle(CliffChanceForest),
                    CliffChanceExtreme = BitConverter.Int32BitsToSingle(CliffChanceExtreme),
                    ParkLineChance = BitConverter.Int32BitsToSingle(ParkLineChance),
                    CabinChance = BitConverter.Int32BitsToSingle(CabinChance),
                    LodgeChance = BitConverter.Int32BitsToSingle(LodgeChance)
                };
            }

            public bool Equals(Fingerprint o)
            {
                return Seed == o.Seed && Flags == o.Flags && ChuteLaneChance == o.ChuteLaneChance
                    && DropChanceForest == o.DropChanceForest && DropChanceExtreme == o.DropChanceExtreme
                    && CliffChanceForest == o.CliffChanceForest && CliffChanceExtreme == o.CliffChanceExtreme
                    && ParkLineChance == o.ParkLineChance && CabinChance == o.CabinChance && LodgeChance == o.LodgeChance;
            }

            public override bool Equals(object obj) => obj is Fingerprint o && Equals(o);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = Seed;
                    h = h * 397 ^ Flags;
                    h = h * 397 ^ ChuteLaneChance;
                    h = h * 397 ^ DropChanceForest;
                    h = h * 397 ^ DropChanceExtreme;
                    h = h * 397 ^ CliffChanceForest;
                    h = h * 397 ^ CliffChanceExtreme;
                    h = h * 397 ^ ParkLineChance;
                    h = h * 397 ^ CabinChance;
                    h = h * 397 ^ LodgeChance;
                    return h;
                }
            }
        }

        // Everything remembered for one seed and settings
        private sealed class Memo
        {
            public readonly Fingerprint Key;
            public readonly TerrainFeatureSettings NoRollers;
            public readonly Dictionary<long, Site> Cabins = new Dictionary<long, Site>();   // null: the cell has none
            public readonly Dictionary<long, Site> Lodges = new Dictionary<long, Site>();
            public readonly Dictionary<long, Area> Areas = new Dictionary<long, Area>();

            public Memo(Fingerprint key)
            {
                Key = key;
                NoRollers = key.WithoutRollers();
            }
        }

        // One square and the structures that reach it. Never changed once built.
        private sealed class Area
        {
            public readonly Fingerprint Key;
            public readonly double MinX, MinZ, MaxX, MaxZ;
            public readonly Site[] Sites;

            public Area(Fingerprint key, double minX, double minZ, double maxX, double maxZ, Site[] sites)
            {
                Key = key;
                MinX = minX;
                MinZ = minZ;
                MaxX = maxX;
                MaxZ = maxZ;
                Sites = sites;
            }

            public bool Contains(double x, double z) => x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ;
        }

        // A placed structure and its ground, worked out once: the reserved polygons (a cabin's body
        // and landing fan, a lodge's reserved box), the same in ReliefKeep's scaled axes, and
        // bounds for quick rejects. Never changed once built.
        private sealed class Site
        {
            public Structure Value;
            public double LipX, LipZ, Sin, Cos;                 // a cabin's frame: its lip and heading
            public double[][] Reserved;                         // CCW polygons, world
            public double[][] Scaled;                           // the same, x / KeepAcross and z / KeepAlong
            public double ReservedMinX, ReservedMinZ, ReservedMaxX, ReservedMaxZ;
            public double ParkMinX, ParkMinZ, ParkMaxX, ParkMaxZ;
            public double SolidMinX, SolidMinZ, SolidMaxX, SolidMaxZ;
            public double KeepMinX, KeepMinZ, KeepMaxX, KeepMaxZ;

            public static Site ForCabin(in Structure cabin)
            {
                double yaw = cabin.Yaw * Math.PI / 180.0;
                var site = new Site
                {
                    Value = cabin,
                    LipX = cabin.X,
                    LipZ = cabin.Z,
                    Sin = Math.Sin(yaw),
                    Cos = Math.Cos(yaw)
                };

                double body = CabinBodyHalfWidth + CabinBodyMargin;
                site.Reserved = new[]
                {
                    site.LocalQuad(-body, body, -(CabinZLip + CabinRunUp), -body, body, 0),
                    site.LocalQuad(-CabinFanNearHalf, CabinFanNearHalf, 0, -CabinFanFarHalf, CabinFanFarHalf, CabinAfter)
                };
                site.Finish();

                // The cabin's park keep-out is its reserved ground; its solids the box under the downhill roof
                site.ParkMinX = site.ReservedMinX;
                site.ParkMinZ = site.ReservedMinZ;
                site.ParkMaxX = site.ReservedMaxX;
                site.ParkMaxZ = site.ReservedMaxZ;
                double[] solid = site.LocalQuad(-CabinRoofHalfWidth, CabinRoofHalfWidth, 0, -CabinRoofHalfWidth, CabinRoofHalfWidth, CabinEave);
                Bounds(solid, out site.SolidMinX, out site.SolidMinZ, out site.SolidMaxX, out site.SolidMaxZ);
                Pad(ref site.SolidMinX, ref site.SolidMinZ, ref site.SolidMaxX, ref site.SolidMaxZ);
                return site;
            }

            public static Site ForLodge(in Structure lodge)
            {
                var site = new Site { Value = lodge };
                double x0 = lodge.X - LodgeHalfAcross;
                double x1 = lodge.X + LodgeHalfAcross;
                double z0 = lodge.Z - LodgeHalfAlong;
                double z1 = lodge.Z + LodgeHalfAlong;

                // Reserved: the margin all round but on the run's side (smaller x for Side +1)
                double reserveLeft = lodge.Side > 0 ? 0 : LodgeReserveMargin;
                double reserveRight = lodge.Side > 0 ? LodgeReserveMargin : 0;
                site.Reserved = new[]
                {
                    Rect(x0 - reserveLeft, z0 - LodgeReserveMargin, x1 + reserveRight, z1 + LodgeReserveMargin)
                };
                site.Finish();

                site.ParkMinX = x0 - LodgeParkMargin;
                site.ParkMinZ = z0 - LodgeParkMargin;
                site.ParkMaxX = x1 + LodgeParkMargin;
                site.ParkMaxZ = z1 + LodgeParkMargin;
                site.SolidMinX = x0;
                site.SolidMinZ = z0;
                site.SolidMaxX = x1;
                site.SolidMaxZ = z1;
                return site;
            }

            // Bounds of the reserved ground, its scaled copy and the keep's reach
            private void Finish()
            {
                Scaled = new double[Reserved.Length][];
                bool first = true;
                for (int p = 0; p < Reserved.Length; p++)
                {
                    double[] polygon = Reserved[p];
                    var scaled = new double[polygon.Length];
                    for (int k = 0; k < polygon.Length; k += 2)
                    {
                        scaled[k] = polygon[k] / KeepAcross;
                        scaled[k + 1] = polygon[k + 1] / KeepAlong;
                    }
                    Scaled[p] = scaled;

                    Bounds(polygon, out double minX, out double minZ, out double maxX, out double maxZ);
                    ReservedMinX = first ? minX : Math.Min(ReservedMinX, minX);
                    ReservedMinZ = first ? minZ : Math.Min(ReservedMinZ, minZ);
                    ReservedMaxX = first ? maxX : Math.Max(ReservedMaxX, maxX);
                    ReservedMaxZ = first ? maxZ : Math.Max(ReservedMaxZ, maxZ);
                    first = false;
                }
                Pad(ref ReservedMinX, ref ReservedMinZ, ref ReservedMaxX, ref ReservedMaxZ);

                KeepMinX = ReservedMinX - KeepAcross;
                KeepMinZ = ReservedMinZ - KeepAlong;
                KeepMaxX = ReservedMaxX + KeepAcross;
                KeepMaxZ = ReservedMaxZ + KeepAlong;
            }

            // A hair of slack so the quick rejects never disagree with the exact tests at an edge
            private static void Pad(ref double minX, ref double minZ, ref double maxX, ref double maxZ)
            {
                minX -= 1e-6;
                minZ -= 1e-6;
                maxX += 1e-6;
                maxZ += 1e-6;
            }

            // Everything this site answers for (its keep reaches furthest) against a box
            public bool Touches(double minX, double minZ, double maxX, double maxZ)
            {
                return KeepMaxX >= minX && KeepMinX <= maxX && KeepMaxZ >= minZ && KeepMinZ <= maxZ
                    || ParkMaxX >= minX && ParkMinX <= maxX && ParkMaxZ >= minZ && ParkMinZ <= maxZ;
            }

            // A cabin's local frame: t along the heading from the lip, a across it (to the right)
            public void World(double a, double t, out double x, out double z)
            {
                x = LipX + Sin * t + Cos * a;
                z = LipZ + Cos * t - Sin * a;
            }

            private void Local(double x, double z, out double a, out double t)
            {
                double ex = x - LipX;
                double ez = z - LipZ;
                t = ex * Sin + ez * Cos;
                a = ex * Cos - ez * Sin;
            }

            // A quad in the cabin's frame: a0..a1 across at t0, a2..a3 across at t1 (CCW in world)
            public double[] LocalQuad(double a0, double a1, double t0, double a2, double a3, double t1)
            {
                var quad = new double[8];
                World(a0, t0, out quad[0], out quad[1]);
                World(a1, t0, out quad[2], out quad[3]);
                World(a3, t1, out quad[4], out quad[5]);
                World(a2, t1, out quad[6], out quad[7]);
                return quad;
            }

            public bool Reserves(double x, double z)
            {
                if (x < ReservedMinX || x > ReservedMaxX || z < ReservedMinZ || z > ReservedMaxZ) return false;
                if (Value.Kind == StructureKind.Lodge) return true;

                Local(x, z, out double a, out double t);
                double across = Math.Abs(a);
                if (t >= -(CabinZLip + CabinRunUp) && t <= 0 && across <= CabinBodyHalfWidth + CabinBodyMargin) return true;
                return t >= 0 && t <= CabinAfter && across <= CabinFanNearHalf + CabinFanSpread * t;
            }

            public bool KeepsParkOff(double x, double z)
            {
                if (Value.Kind != StructureKind.Lodge) return Reserves(x, z);
                return x >= ParkMinX && x <= ParkMaxX && z >= ParkMinZ && z <= ParkMaxZ;
            }

            public bool IsSolid(double x, double z)
            {
                if (x < SolidMinX || x > SolidMaxX || z < SolidMinZ || z > SolidMaxZ) return false;
                if (Value.Kind == StructureKind.Lodge) return true;

                Local(x, z, out double a, out double t);
                return t >= 0 && t <= CabinEave && Math.Abs(a) <= CabinRoofHalfWidth;
            }

            // IsSolid's shape grown by margin on every side meets a convex, counter-clockwise
            // polygon. The bounds are the polygon's, grown by as far as the grown shape can reach
            // past the solid's own bounds (MeetsSolid).
            public bool SolidMeets(double[] polygon, double minX, double minZ, double maxX, double maxZ, double margin)
            {
                if (SolidMaxX < minX || SolidMinX > maxX || SolidMaxZ < minZ || SolidMinZ > maxZ) return false;

                double[] grown;
                if (Value.Kind == StructureKind.Lodge)
                {
                    grown = Rect(SolidMinX - margin, SolidMinZ - margin, SolidMaxX + margin, SolidMaxZ + margin);
                }
                else
                {
                    double half = CabinRoofHalfWidth + margin;
                    grown = LocalQuad(-half, half, -margin, -half, half, CabinEave + margin);
                }
                return Overlap(grown, polygon);
            }

            // The nearest reserved ground in ReliefKeep's scaled axes (sx = x / KeepAcross, sz = z / KeepAlong)
            public double ScaledDistance(double sx, double sz)
            {
                double best = double.MaxValue;
                for (int p = 0; p < Scaled.Length; p++)
                {
                    best = Math.Min(best, Distance(Scaled[p], sx, sz));
                }
                return best;
            }
        }

        #endregion
    }
}
