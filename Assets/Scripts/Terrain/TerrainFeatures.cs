using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Which terrain features TerrainGenerator shapes into the mountain. Geometry is fixed in
    /// TerrainFeatures (the slope limits depend on it); only presence and frequency are tunable.
    /// </summary>
    [Serializable]
    public class TerrainFeatureSettings
    {
        public bool Enabled = true;
        public bool Rollers = true;
        public bool Chutes = true;
        public bool Drops = true;
        public bool ParkLines = true;
        public bool Cliffs = true;      // cliff jumps: bigger drops with rock faces (in drop cells that hold no drop)
        public bool Runs = true;        // groomed runs and tree runs (RunLayout)
        public bool Glacier = true;     // ice fields and crevasses late in the run (GlacierLayout)
        public bool Structures = true;  // snowed-in A-frame cabins (ridden as ramps) and ski lodges (StructureLayout)
        public bool Relief = true;      // fall-line spurs, gullies and knolls where the rollers are not (Relief)

        /// <summary>The course's own shapes (CourseMap.SectionHeight: couloir walls, moguls and the rest), what its sections build, and the rollers' room round them.</summary>
        public bool Sections = true;

        /// <summary>The rollers grow with the mountain's grade (RollerGrowth), so their backs still climb on the 0.23 slope.</summary>
        public bool RollerGrowth = true;

        /// <summary>Chairlifts beside the groomed runs and gondolas above each town (LiftLayout).</summary>
        public bool Lifts = true;

        /// <summary>Slalom courses on groomed run segments (SlalomLayout).</summary>
        public bool Slalom = true;

        /// <summary>The long rails, 80 to 120 m and about 250 (RailLineLayout).</summary>
        public bool RailLines = true;

        /// <summary>Tall rock beside the way down, in six styles (CragLayout).</summary>
        public bool Crags = true;

        /// <summary>The few very big rocks in the bare country, placed before the crags (GreatRockLayout).</summary>
        public bool GreatRocks = true;

        /// <summary>The little A-frame cabins among the trees and on the lake's points (AFrameLayout).</summary>
        public bool AFrames = true;

        /// <summary>The moving walkways that bring riders up to speed (SnowBeltLayout).</summary>
        public bool SnowBelts = true;

        /// <summary>The marked places to jump from, and the small ramps built for them where there is nothing else (JumpGapLayout, JumpGapLips).</summary>
        public bool JumpGaps = true;

        /// <summary>The canyons cut into the open mountain and the mine shafts with rails through them (BigRideLayout).</summary>
        public bool BigRides = true;

        /// <summary>The snow tunnels on the glacier, between the couloir's gullies and in the tree line (SnowTunnelLayout).</summary>
        public bool SnowTunnels = true;

        /// <summary>The names in the snow (SnowWriting): a secret.</summary>
        public bool SnowWriting = true;

        // The huts, the lift and the people at the start, both sides of the first snow belt (SummitLayout)
        public bool Summit = true;

        // The bank of stones across the slope where the glacier ends (MoraineLayout)
        public bool Moraine = true;

        /// <summary>The small and medium hills of the open ground (HillLayout).</summary>
        public bool Hills = true;

        public float ChuteLaneChance = 0.55f;
        public float DropChanceForest = 0.35f;
        public float DropChanceExtreme = 0.5f;
        public float CliffChanceForest = 0.25f;
        public float CliffChanceExtreme = 0.35f;
        public float ParkLineChance = 0.7f;
        public float CabinChance = 0.75f;   // per cabin cell (StructureLayout)
        public float LodgeChance = 0.85f;   // per lodge cell (StructureLayout)

        /// <summary>The same settings in an object of their own, for a layout that keeps them.</summary>
        public TerrainFeatureSettings Copy() => (TerrainFeatureSettings)MemberwiseClone();
    }

    /// <summary>
    /// A cornice drop: run-up, flat table, and at the lip a vertical step (CliffStep) with a face of
    /// rock. A cliff jump is the same shape, bigger (IsCliff).
    /// </summary>
    public struct DropFeature
    {
        public double LipX;
        public double LipZ;
        public double Height;
        public double RunUp;
        public double Table;
        public double Landing;

        /// <summary>Half width of the full-height part across the slope (DropCore for a drop).</summary>
        public double Core;

        /// <summary>Width of the rounded shoulder either side of the core (DropShoulder for a drop).</summary>
        public double Shoulder;

        /// <summary>
        /// How far past the landing's foot the ground stays clear for the rider to come down on
        /// (TerrainFeatures.DropClearEnd or CliffClearEnd less Landing; at most DropRunout).
        /// </summary>
        public double Runout;

        /// <summary>The share of Height that falls in the vertical step at the lip (CliffStep); the landing's slope is the rest.</summary>
        public double StepShare;

        public bool IsCliff;
    }

    /// <summary>
    /// Terrain shape features as pure functions of world XZ (plus seed and settings), so every
    /// chunk computes identical heights along shared edges and regenerated chunks match exactly.
    /// No UnityEngine dependency: nothing here reads chunk indices, RNG state or scene objects.
    ///
    /// Features:
    ///  - Rollers: ~1 m whoops across the fall line in noise-selected fields.
    ///  - Chutes: meandering halfpipe channels in some 288 m lanes, 4.5-6.5 m deep.
    ///  - Drops: cornice tables (2 km+) that end in a vertical step (CliffStep) and a landing below it.
    /// Everything fades in between StartZ and FullZ, so the spawn area is untouched.
    /// Cliff jumps (TerrainFeatures.Cliffs.cs) come out of TryGetDrop as drops with IsCliff set.
    /// Above the glacier (GlacierLayout) chutes fill in and no drops or park lines are built.
    /// In the high country the course's sections (CourseMap) add the couloir's walls and the
    /// moguls, and the rollers make room for them; the rollers grow with the grade (RollerGrowth).
    /// The open ground between the rollers rises and falls in small and medium hills (HillLayout).
    /// </summary>
    public static partial class TerrainFeatures
    {
        // Fade-in from the spawn
        public const double StartZ = 320;
        public const double FullZ = 512;

        // Rollers
        public const double RollerWavelength = 60;
        public const double RollerNoiseScale = 420;
        public const double RollerBend = 12;
        public const double RollerBendWavelength = 230;

        // Chutes
        public const double LanePitch = 288;
        public const double ChuteHalfWidth = 16;
        public const double ChuteMeander = 10;
        public const double ChuteMeanderWavelength = 640;
        public const double ChuteJitter = 90;
        public const double ChutePresenceScale = 448;
        public const double ChuteZoneOffset = 11;

        // Drops
        public const double DropCellX = 224;
        public const double DropCellZ = 320;
        public const double DropCore = 12;
        public const double DropShoulder = 22;
        // How far past the lip a drop's and a cliff's landing and run-out keep the ground clear down
        // the fall line (DropFeature.Runout is this less the landing). A full-charge launch at the
        // gold skis' top speed on the 0.23 slope (136 km/h) flies 153 m past a 5 m drop's lip and
        // 156 m past a 7 m drop's, 172 m past a 10 m cliff's and 175 m past a 13 m cliff's: each
        // kind's ground ends at its longest flight. A launch off the fall line flies less far.
        public const double DropClearEnd = 156;
        public const double CliffClearEnd = 175;

        // The longest run-out past a landing's foot (a 10 m cliff's, 175 less its 40 m landing): how
        // far the drops' reserved ground can reach into the next row. No longer: the relief's keep
        // round the fan would then reach past the cells either side, and ReliefDropKeep looks no
        // further.
        public const double DropRunout = 135;

        // Hash salts
        public const int SaltRoller = 0xB0;
        public const int SaltLaneOn = 21;
        public const int SaltLaneJitter = 22;
        public const int SaltLanePhase = 23;
        public const int SaltLanePresence = 24;
        public const int SaltDropOn = 31;
        public const int SaltDropX = 32;
        public const int SaltDropZ = 33;
        public const int SaltPark = 0x5A17;

        private const double ForestStartZ = 2000;
        private const double ExtremeStartZ = 5000;

        public static uint Hash(int seed, int a, int b, int salt)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)a * 0x85EBCA77u;
                h = ((h << 13) | (h >> 19)) * 0xC2B2AE3Du;
                h ^= (uint)b * 0x27D4EB2Fu;
                h = ((h << 13) | (h >> 19)) * 0x165667B1u;
                h ^= (uint)salt * 0x9E3779B1u;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }

        /// <summary>Uniform value in [0, 1) from the hash.</summary>
        public static double U01(int seed, int a, int b, int salt)
        {
            return (Hash(seed, a, b, salt) >> 8) * (1.0 / 16777216.0);
        }

        public static double Smooth(double e0, double e1, double t)
        {
            double k = (t - e0) / (e1 - e0);
            k = k < 0 ? 0 : (k > 1 ? 1 : k);
            return k * k * (3 - 2 * k);
        }

        /// <summary>Smoothstep-interpolated value noise, C1, in [0, 1).</summary>
        public static double ValueNoise(int seed, double x, double z, int salt)
        {
            int ix = (int)Math.Floor(x);
            int iz = (int)Math.Floor(z);
            double fx = x - ix;
            double fz = z - iz;
            double sx = fx * fx * (3 - 2 * fx);
            double sz = fz * fz * (3 - 2 * fz);

            double a = U01(seed, ix, iz, salt);
            double b = U01(seed, ix + 1, iz, salt);
            double c = U01(seed, ix, iz + 1, salt);
            double d = U01(seed, ix + 1, iz + 1, salt);

            double near = a + (b - a) * sx;
            double far = c + (d - c) * sx;
            return near + (far - near) * sz;
        }

        public static double Fade(double z)
        {
            return Smooth(StartZ, FullZ, z);
        }

        private static double ForestBlend(double z)
        {
            return Smooth(1800, 2200, z);
        }

        private static double ExtremeBlend(double z)
        {
            return Smooth(4800, 5200, z);
        }

        public static int LaneOf(double wx)
        {
            return (int)Math.Floor((wx + LanePitch * 0.5) / LanePitch);
        }

        public static bool TryGetChute(int seed, TerrainFeatureSettings s, int lane, out double jitter, out double phase)
        {
            jitter = (2 * U01(seed, lane, 0, SaltLaneJitter) - 1) * ChuteJitter;
            phase = 2 * Math.PI * U01(seed, lane, 0, SaltLanePhase);
            return s != null && s.Enabled && s.Chutes && U01(seed, lane, 0, SaltLaneOn) < s.ChuteLaneChance;
        }

        public static double ChuteCentre(int lane, double wz, double jitter, double phase)
        {
            return lane * LanePitch + jitter + ChuteMeander * Math.Sin(2 * Math.PI * wz / ChuteMeanderWavelength + phase);
        }

        /// <summary>d(ChuteCentre)/dz: the chute's sideways drift per metre downhill.</summary>
        public static double ChuteCentreSlope(double wz, double phase)
        {
            return ChuteMeander * 2 * Math.PI / ChuteMeanderWavelength * Math.Cos(2 * Math.PI * wz / ChuteMeanderWavelength + phase);
        }

        /// <summary>How strongly the lane's chute exists at this Z (0-1, includes the spawn fade).</summary>
        public static double ChutePresence(int seed, int lane, double wz)
        {
            double t = wz / ChutePresenceScale;
            int k = (int)Math.Floor(t);
            double v0 = U01(seed, lane, k, SaltLanePresence);
            double v1 = U01(seed, lane, k + 1, SaltLanePresence);
            return Fade(wz) * Smooth(0.35, 0.65, v0 + (v1 - v0) * Smooth(0, 1, t - k));
        }

        /// <summary>ChutePresence, filled in above the glacier (use this one wherever settings are at hand).</summary>
        public static double ChutePresence(int seed, TerrainFeatureSettings s, int lane, double wz)
        {
            return ChutePresence(seed, lane, wz) * GlacierLayout.ChuteFade(s, wz);
        }

        public static double RollerWeight(int seed, double wx, double wz)
        {
            return Fade(wz) * Smooth(0.55, 0.72, ValueNoise(seed, wx / RollerNoiseScale + 0.37, wz / RollerNoiseScale + 0.61, SaltRoller));
        }

        /// <summary>
        /// How much the rollers grow with the mountain's grade at (wx, wz): 1 on the bunny slope, rising with
        /// CourseMap.MountainGrade to MountainGrade / BunnyGrade (1.533 on the 0.23 slope) where nothing else shapes
        /// the snow, so a roller's back climbs about as it did on the old 0.15 slope. The growth fades out on and beside
        /// the drops and cliffs (ReliefDropKeep) and the cabins and lodges (StructureLayout.ReliefKeep), whose shapes and
        /// landings were made for the rollers as they were. 1 when s.RollerGrowth is off. Continuous.
        /// </summary>
        public static double RollerGrowth(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (s == null || !s.RollerGrowth) return 1;
            double extra = CourseMap.MountainGrade(wz) / CourseMap.BunnyGrade - 1;
            if (extra <= 0) return 1;
            double keep = s.Drops ? ReliefDropKeep(seed, s, wx, wz) : 1;
            if (keep > 0) keep *= StructureLayout.ReliefKeep(seed, s, wx, wz);
            return 1 + extra * keep;
        }

        /// <summary>
        /// The drop owned by cell (i, j), if any: a cornice drop, or else a cliff jump (IsCliff).
        /// Its whole footprint (and mask) lies inside the cell.
        /// </summary>
        public static bool TryGetDrop(int seed, TerrainFeatureSettings s, int i, int j, out DropFeature d)
        {
            d = default;
            if (s == null || !s.Enabled || !s.Drops) return false;

            // Nothing raised near the glacier: its ice fields keep the slope plain
            if (GlacierLayout.BlocksFeatures(s, (j + 1) * DropCellZ + DropRunout)) return false;

            double cz = (j + 0.5) * DropCellZ;
            double p = cz < ForestStartZ ? 0 : (cz < ExtremeStartZ ? s.DropChanceForest : s.DropChanceExtreme);
            if (p <= 0 || U01(seed, i, j, SaltDropOn) >= p) return TryGetCliff(seed, s, i, j, out d);

            bool big = cz >= ExtremeStartZ;
            d.Height = big ? 7 : 5;
            d.RunUp = big ? 100 : 72;
            d.Table = 10;
            d.Landing = big ? 28 : 22;
            d.Runout = DropClearEnd - d.Landing;
            d.Core = DropCore;
            d.Shoulder = DropShoulder;
            d.StepShare = CliffStep.DropShare;

            d.LipX = i * DropCellX + DropCellX * 0.5 + (2 * U01(seed, i, j, SaltDropX) - 1) * 70;

            double zMin = j * DropCellZ + 8 + d.RunUp + d.Table + 16;
            double zMax = (j + 1) * DropCellZ - 8 - d.Landing - 16;
            d.LipZ = OnGrid(zMin + U01(seed, i, j, SaltDropZ) * (zMax - zMin), zMin, zMax);

            if (d.LipZ - d.RunUp - d.Table < FullZ) return false;

            // Keep drops clear of chutes in either neighbouring lane
            for (int side = -1; side <= 1; side += 2)
            {
                int lane = LaneOf(d.LipX + side * 60);
                if (TryGetChute(seed, s, lane, out double jitter, out _)
                    && Math.Abs(d.LipX - (lane * LanePitch + jitter)) < 84)
                {
                    return false;
                }
            }

            // Nor a landing in a canyon or on a mine shaft
            return !BigRideLayout.MeetsDrop(seed, s, in d);
        }

        // A lip stands on a row of the snow's 4 m grid (the nearest between min and max), so that the drawn
        // edge is where the launch zone, the signs and the rock face take it to be
        private static double OnGrid(double z, double min, double max)
        {
            double row = Math.Floor(z / CliffStep.Cell + 0.5) * CliffStep.Cell;
            if (row < min) row += CliffStep.Cell;
            if (row > max) row -= CliffStep.Cell;
            return row;
        }

        /// <summary>
        /// Feature height in metres to add to the base terrain at world (wx, wz), plus the course's
        /// sections (CourseMap.SectionHeight: the couloir's walls and the moguls) when s.Sections, and
        /// the higher lips of the glacier's crevasses (GlacierLayout.LipRise).
        /// </summary>
        public static double HeightOffset(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (s == null || !s.Enabled) return 0;
            double g = Fade(wz);
            if (g <= 0) return 0;

            double chute = 0;
            double chuteMask = 0;
            if (s.Chutes)
            {
                int lane = LaneOf(wx);
                if (TryGetChute(seed, s, lane, out double jitter, out double phase))
                {
                    double d = Math.Abs(wx - ChuteCentre(lane, wz, jitter, phase));
                    double presence = ChutePresence(seed, s, lane, wz);
                    if (presence > 0)
                    {
                        double depth = 4.5 + 1.5 * ForestBlend(wz) + 0.5 * ExtremeBlend(wz);
                        double profile = d < ChuteHalfWidth ? 0.5 * (1 + Math.Cos(Math.PI * d / ChuteHalfWidth)) : 0;
                        chute = -depth * presence * profile;
                        chuteMask = presence * (1 - Smooth(ChuteHalfWidth, 2 * ChuteHalfWidth, d));
                    }
                }
            }

            double drop = 0;
            double dropMask = 0;
            if (s.Drops)
            {
                int i = (int)Math.Floor(wx / DropCellX);
                int j = (int)Math.Floor(wz / DropCellZ);
                if (TryGetDrop(seed, s, i, j, out DropFeature f))
                {
                    double u = wz - f.LipZ;
                    double across = CliffStep.Across(in f, wx - f.LipX);

                    drop = CliffStep.Profile(seed, in f, wx, wz);
                    dropMask = across
                        * Smooth(-(f.RunUp + f.Table + 16), -(f.RunUp + f.Table), u)
                        * (1 - Smooth(f.Landing, f.Landing + 16, u));
                }
            }

            double roll = 0;
            if (s.Rollers)
            {
                double amplitude = 1.0 + 0.25 * ForestBlend(wz) + 0.35 * ExtremeBlend(wz);
                double weight = Smooth(0.55, 0.72, ValueNoise(seed, wx / RollerNoiseScale + 0.37, wz / RollerNoiseScale + 0.61, SaltRoller));
                double room = (s.Sections ? CourseMap.RollerRoom(wz) : 1) * GlacierLayout.RollerRoom(s, wz) * MoraineLayout.RollerRoom(seed, s, wz);
                if (weight > 0 && room > 0) room *= BigRideLayout.GroundKeep(seed, s, wx, wz);
                double growth = weight > 0 && room > 0 ? RollerGrowth(seed, s, wx, wz) : 1;
                double phaseZ = wz + RollerBend * Math.Sin(2 * Math.PI * wx / RollerBendWavelength);
                roll = amplitude * growth * room * g * weight * (1 - chuteMask) * (1 - dropMask) * Math.Sin(2 * Math.PI * phaseZ / RollerWavelength);
            }

            double hills = s.Hills ? HillLayout.HeightAt(seed, s, wx, wz) : 0;
            double relief = s.Relief ? Relief(seed, s, wx, wz) : 0;
            double section = s.Sections ? CourseMap.SectionHeight(seed, wx, wz) : 0;
            // A tunnel through a ridge has its floor cut out of the snow (its roof is built over it)
            if (section > 0 && s.SnowTunnels && SnowTunnelThrough.InSlot(seed, wx, wz)) section = 0;
            double lip = s.Glacier ? GlacierLayout.LipRise(seed, s, wx, wz) + MoraineLayout.RiseAt(seed, s, wx, wz) : 0;
            double ride = s.BigRides ? BigRideLayout.HeightAt(seed, s, wx, wz) : 0;
            return roll + chute + drop + hills + relief + section + lip + ride;
        }

        /// <summary>
        /// True where scattered obstacles (trees, rocks, coins, rails) must not spawn:
        /// chute floors, drop and cliff run-ups/landings, the ice around crevasses, the canyons and mine shafts
        /// (BigRideLayout), the couloir's walls, the cabins and lodges with their landings (StructureLayout), the towns
        /// (TownLayout), the lift lines with their stations and kickers (LiftLayout), the slalom
        /// courses (SlalomLayout), what the course's sections build (SectionLayouts), the long rails
        /// (RailLineLayout), the crags (CragLayout), the A-frame cabins (AFrameLayout), the snow belts
        /// (SnowBeltLayout), the ramps of the jump gaps (JumpGapLips) and what is written in the snow (SnowWriting). None of those layouts calls back into this.
        /// </summary>
        public static bool IsReserved(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            return IsReservedApartFromGaps(seed, s, wx, wz) || JumpGapLips.IsReserved(seed, s, wx, wz) || SnowWriting.IsReserved(seed, s, wx, wz);
        }

        /// <summary>IsReserved but for the ramps of the jump gaps, whose run-ins and landings are open snow: for the coin trails (KeepsTrailOff).</summary>
        public static bool IsReservedApartFromGaps(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (s == null || !s.Enabled) return false;
            return IsReservedByTerrain(seed, s, wx, wz) || StructureLayout.IsReserved(seed, s, wx, wz)
                || TownLayout.IsReserved(seed, s, wx, wz) || LiftLayout.IsReserved(seed, s, wx, wz)
                || SlalomLayout.IsReserved(seed, s, wx, wz) || SectionLayouts.IsReserved(seed, s, wx, wz)
                || RailLineLayout.IsReserved(seed, s, wx, wz) || CragLayout.IsReserved(seed, s, wx, wz)
                || AFrameLayout.IsReserved(seed, s, wx, wz) || SnowBeltLayout.IsReserved(seed, s, wx, wz)
                || SummitLayout.IsReserved(seed, s, wx, wz);
        }

        /// <summary>
        /// IsReserved apart from the couloir's walls: the course's own sign rows check this (and the
        /// wall's height themselves), as their signs may stand on a wall's lowest slopes.
        /// </summary>
        public static bool IsReservedApartFromWalls(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (s == null || !s.Enabled) return false;
            return IsReservedByFeatures(seed, s, wx, wz) || StructureLayout.IsReserved(seed, s, wx, wz)
                || TownLayout.IsReserved(seed, s, wx, wz) || LiftLayout.IsReserved(seed, s, wx, wz)
                || SlalomLayout.IsReserved(seed, s, wx, wz) || SectionLayouts.IsReserved(seed, s, wx, wz)
                || RailLineLayout.IsReserved(seed, s, wx, wz) || CragLayout.IsReserved(seed, s, wx, wz)
                || AFrameLayout.IsReserved(seed, s, wx, wz) || SnowBeltLayout.IsReserved(seed, s, wx, wz)
                || JumpGapLips.IsReserved(seed, s, wx, wz) || SummitLayout.IsReserved(seed, s, wx, wz);
        }

        /// <summary>Metres of couloir wall above the gully floor from which the ground is reserved (IsReservedByTerrain).</summary>
        public const double CouloirWallReserve = 0.5;

        /// <summary>
        /// IsReserved for the terrain's own features only: chute floors, drop and cliff
        /// run-ups/landings, the ice around crevasses, the canyons and mine shafts and the couloir's walls. StructureLayout
        /// places the cabins and lodges with this, never with IsReserved, which includes them.
        /// </summary>
        public static bool IsReservedByTerrain(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (s == null || !s.Enabled) return false;

            // The couloir's walls: nothing stands on them (the rock and boulders are the course's own)
            if (s.Sections && CourseMap.CouloirWall(seed, wx, wz) > CouloirWallReserve) return true;

            return IsReservedByFeatures(seed, s, wx, wz);
        }

        // IsReservedByTerrain apart from the couloir's walls: chute floors, drop and cliff
        // run-ups/landings, the ice around crevasses, the canyons and the mine shafts
        private static bool IsReservedByFeatures(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            int lane = LaneOf(wx);
            if (TryGetChute(seed, s, lane, out double jitter, out double phase)
                && ChutePresence(seed, s, lane, wz) > 0.05
                && Math.Abs(wx - ChuteCentre(lane, wz, jitter, phase)) < ChuteHalfWidth + 4)
            {
                return true;
            }

            if (GlacierLayout.NearCrevasse(seed, s, wx, wz, GlacierLayout.KeepOut)) return true;
            if (BigRideLayout.IsReserved(seed, s, wx, wz)) return true;
            if (MoraineLayout.IsReserved(seed, s, wx, wz)) return true;

            // Drops auto-launch up to 45 degrees off-axis, so the cleared landing fans out at 45 degrees;
            // that reaches into the neighbouring cells across the slope, and the runout into the next row.
            // A launch off the fall line flies no further than one straight down it (the snow falls away
            // more slowly across the slope), so past the lip's ends the fan stops Landing + Runout out:
            // its far corners, which no launch reaches, are left to the scatter.
            int i = (int)Math.Floor(wx / DropCellX);
            int j = (int)Math.Floor(wz / DropCellZ);
            for (int ii = i - 1; ii <= i + 1; ii++)
            {
                for (int jj = j; jj >= j - 1; jj--)
                {
                    if (!TryGetDrop(seed, s, ii, jj, out DropFeature f)) continue;
                    double u = wz - f.LipZ;
                    double end = f.Landing + f.Runout;
                    if (u < -(f.RunUp + f.Table) || u > end) continue;
                    double past = Math.Abs(wx - f.LipX) - (f.Core + f.Shoulder);
                    if (past < Math.Max(0, u) && (past <= 0 || past * past + u * u <= end * end))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// True where park lines must not go: rollers, chutes, drops and cliffs (with margins),
        /// from GlacierLayout.FeatureMargin above the glacier on, the canyons and mine shafts, the cabins and lodges
        /// (StructureLayout), the towns (TownLayout), the lift stations and kickers (LiftLayout),
        /// the slalom courses (SlalomLayout), what the course's sections build (SectionLayouts),
        /// the long rails (RailLineLayout), the crags (CragLayout), the A-frame cabins (AFrameLayout), the snow belts
        /// (SnowBeltLayout), the ramps of the jump gaps (JumpGapLips) and the writing in the snow (SnowWriting). None of those layouts calls back into this.
        /// </summary>
        public static bool BlocksPark(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (s == null || !s.Enabled) return false;
            return BlocksParkByTerrain(seed, s, wx, wz) || StructureLayout.BlocksPark(seed, s, wx, wz)
                || TownLayout.IsReserved(seed, s, wx, wz) || LiftLayout.BlocksPark(seed, s, wx, wz)
                || SlalomLayout.BlocksPark(seed, s, wx, wz) || SectionLayouts.BlocksPark(seed, s, wx, wz)
                || RailLineLayout.BlocksPark(seed, s, wx, wz) || CragLayout.BlocksPark(seed, s, wx, wz)
                || AFrameLayout.BlocksPark(seed, s, wx, wz) || SnowBeltLayout.BlocksPark(seed, s, wx, wz)
                || JumpGapLips.BlocksPark(seed, s, wx, wz) || SnowWriting.IsReserved(seed, s, wx, wz)
                || SummitLayout.BlocksPark(seed, s, wx, wz);
        }

        /// <summary>
        /// BlocksPark for the terrain's own features only. StructureLayout places the cabins and
        /// lodges with this, never with BlocksPark, which includes them.
        /// </summary>
        public static bool BlocksParkByTerrain(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (s == null || !s.Enabled) return false;

            if (GlacierLayout.BlocksFeatures(s, wz)) return true;
            if (BigRideLayout.BlocksPark(seed, s, wx, wz)) return true;

            if (s.Rollers && RollerWeight(seed, wx, wz) > 0.05) return true;

            int lane = LaneOf(wx);
            if (TryGetChute(seed, s, lane, out double jitter, out double phase)
                && ChutePresence(seed, s, lane, wz) > 0.05
                && Math.Abs(wx - ChuteCentre(lane, wz, jitter, phase)) < ChuteHalfWidth + 24)
            {
                return true;
            }

            int i = (int)Math.Floor(wx / DropCellX);
            int j = (int)Math.Floor(wz / DropCellZ);
            for (int jj = j; jj >= j - 1; jj--)
            {
                if (!TryGetDrop(seed, s, i, jj, out DropFeature f)) continue;
                double u = wz - f.LipZ;
                double dx = Math.Abs(wx - f.LipX);
                if (dx < f.Core + f.Shoulder + 8 && u > -(f.RunUp + f.Table + 16) && u < f.Landing + f.Runout)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
