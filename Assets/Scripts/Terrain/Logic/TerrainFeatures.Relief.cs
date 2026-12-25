using System;

namespace Shredsquatch.Terrain
{
    public static partial class TerrainFeatures
    {
        // Relief starts below the spawn's onboarding park line (chunk (0, 1)), which keeps the ground
        // it has always had, and reaches full strength by ReliefFullZ
        public const double ReliefStartZ = 512;
        public const double ReliefFullZ = 900;

        // Spurs and gullies down the fall line: a sine across the slope that wanders a little from
        // side to side, its height varied by noise. 5 m is the ceiling with these masks: 6 m spurs
        // broke the climb limit.
        public const double ReliefSpurHeight = 5;
        public const double ReliefSpurSpacing = 176;     // metres from spur to spur across the slope
        public const double ReliefSpurNoiseX = 600;      // the spurs' height varies over this much across the slope...
        public const double ReliefSpurNoiseZ = 900;      // ...and this much down it
        public const double ReliefWander = 24;           // metres the gullies wander either way...
        public const double ReliefWanderLength = 1400;   // ...over this much of the slope

        // Knolls on top: value noise, this high either way, its nodes this far apart
        public const double ReliefKnollHeight = 2;
        public const double ReliefKnollScale = 150;

        // Where the roller noise rises from ReliefStyleLow to ReliefStyleHigh the relief gives way, so
        // it is gone before the rollers start (0.55): the two styles never meet, which keeps the climb
        // where the rollers' back sides already put it
        public const double ReliefStyleLow = 0.25;
        public const double ReliefStyleHigh = 0.50;

        // The relief comes back over these distances beside what it keeps off
        public const double ReliefChuteFade = 40;        // beyond a chute's half width
        public const double ReliefRunFade = 30;          // beyond a run's cleared verge...
        public const double ReliefRunEndFade = 64;       // ...and past its top and bottom

        // Beside a drop's or a cliff's footprint (run-up to runout, with the landing's 45 degree fan),
        // and above and below it. The fan's edge sweeps sideways as it goes down the slope, so the
        // margin across acts along the fall line too: in the probe 24 m broke the climb limit and
        // 48 m kept it.
        public const double ReliefDropAcross = 48;
        public const double ReliefDropAlong = 64;

        // Hash salts (0xB1-0xB3, beside SaltRoller)
        public const int SaltReliefSpur = 0xB1;
        public const int SaltReliefWander = 0xB2;
        public const int SaltReliefKnoll = 0xB3;

        /// <summary>
        /// Relief, the third terrain style: fall-line spurs and gullies with knolls, only where
        /// the rollers are not, kept off runs, chutes, drops, cliffs, structures, the spawn and the
        /// glacier. Metres to add at world (wx, wz); 0 unless s.Enabled and s.Relief. HeightOffset
        /// adds it last, so with relief off the other features are exactly what they were.
        /// The runs keep their snow level: they end up in a cut or on a shelf, with banks of up to
        /// about 5 m beside them.
        /// </summary>
        public static double Relief(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            double weight = ReliefWeight(seed, s, wx, wz);
            return weight > 0 ? weight * ReliefShape(seed, wx, wz) : 0;
        }

        /// <summary>
        /// How much of the relief stands at (wx, wz), 0 to 1: the share the rollers leave it
        /// (ReliefStyle) times the room the masks leave it (ReliefRoom). Both are continuous, so
        /// the relief is too.
        /// </summary>
        public static double ReliefWeight(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            double style = ReliefStyle(seed, s, wx, wz);
            return style > 0 ? style * ReliefRoom(seed, s, wx, wz) : 0;
        }

        /// <summary>
        /// 1 where the ground takes relief rather than rollers, 0 where the rollers take it, from
        /// the same noise as RollerWeight: half the slope rolls instead. 0 unless s.Enabled and
        /// s.Relief.
        /// </summary>
        public static double ReliefStyle(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (s == null || !s.Enabled || !s.Relief) return 0;
            if (!s.Rollers) return 1;
            double rollers = ValueNoise(seed, wx / RollerNoiseScale + 0.37, wz / RollerNoiseScale + 0.61, SaltRoller);
            return 1 - Smooth(ReliefStyleLow, ReliefStyleHigh, rollers);
        }

        /// <summary>
        /// The room every mask leaves the relief at (wx, wz), 0 to 1: none on the spawn's ground or
        /// where the chutes fill in above the glacier, nor on the chutes, runs, drops, cliffs, big rides and
        /// structures, each fading back in beside them. The cheapest masks come first, and the
        /// first that rules the point out ends the work.
        /// </summary>
        public static double ReliefRoom(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            if (s == null || !s.Enabled || !s.Relief) return 0;

            double room = Fade(wz) * Smooth(ReliefStartZ, ReliefFullZ, wz) * GlacierLayout.ChuteFade(s, wz);
            if (room <= 0) return 0;

            if (s.Chutes)
            {
                room *= ReliefChuteKeep(seed, s, wx, wz);
                if (room <= 0) return 0;
            }

            if (RunLayout.Enabled(s))
            {
                room *= ReliefRunKeep(seed, s, wx, wz);
                if (room <= 0) return 0;
            }

            if (s.Drops)
            {
                room *= ReliefDropKeep(seed, s, wx, wz);
                if (room <= 0) return 0;
            }

            // So do a canyon's strip and a mine shaft's
            room *= BigRideLayout.GroundKeep(seed, s, wx, wz);
            if (room <= 0) return 0;

            // The cabins and lodges (and a cabin's run-up and landing) keep their ground too
            double keep = StructureLayout.ReliefKeep(seed, s, wx, wz);
            if (!(keep > 0)) return 0;
            return keep < 1 ? room * keep : room;
        }

        /// <summary>The relief at full strength, before any mask: spurs and gullies plus knolls, metres.</summary>
        public static double ReliefShape(int seed, double wx, double wz)
        {
            double wander = 2 * Math.PI * U01(seed, 0, 0, SaltReliefWander);
            double offset = 2 * Math.PI * U01(seed, 1, 0, SaltReliefWander);

            double height = 0.55 + 0.45 * ValueNoise(seed, wx / ReliefSpurNoiseX, wz / ReliefSpurNoiseZ, SaltReliefSpur);
            double across = wx + ReliefWander * Math.Sin(2 * Math.PI * wz / ReliefWanderLength + wander);
            double spur = ReliefSpurHeight * height * Math.Sin(2 * Math.PI * across / ReliefSpurSpacing + offset);

            double knoll = (ValueNoise(seed, wx / ReliefKnollScale + 0.5, wz / ReliefKnollScale + 0.5, SaltReliefKnoll) - 0.5)
                * 2 * ReliefKnollHeight;
            return spur + knoll;
        }

        /// <summary>
        /// 0 on the floor of any chute lane whose chute is on, back to 1 ReliefChuteFade metres
        /// beyond its edge. The whole lane counts, whatever the chute's presence: a mask that
        /// followed the presence would ramp the relief in along the fall line where a chute fades
        /// out, and every such ramp adds to the climb. The fade reaches across the boundary into
        /// the next lane (a chute's centre can stand 44 m from it), so the nearer neighbour counts.
        /// </summary>
        public static double ReliefChuteKeep(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            int lane = LaneOf(wx);
            int beside = wx < lane * LanePitch ? lane - 1 : lane + 1;
            return Math.Min(ReliefLaneKeep(seed, s, lane, wx, wz), ReliefLaneKeep(seed, s, beside, wx, wz));
        }

        private static double ReliefLaneKeep(int seed, TerrainFeatureSettings s, int lane, double wx, double wz)
        {
            if (!TryGetChute(seed, s, lane, out double jitter, out double phase)) return 1;
            double fromChute = Math.Abs(wx - ChuteCentre(lane, wz, jitter, phase));
            return Smooth(ChuteHalfWidth, ChuteHalfWidth + ReliefChuteFade, fromChute);
        }

        /// <summary>
        /// 0 on a run's snow and its cleared verge for the run's whole length, back to 1
        /// ReliefRunFade metres beside the verge and ReliefRunEndFade metres past the run's top and
        /// bottom. The run's own segment and the ones above and below it each say how much of the
        /// ground is theirs, and the most of the three counts, so the mask is continuous where one
        /// segment hands over to the next.
        /// </summary>
        public static double ReliefRunKeep(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            int track = RunLayout.TrackOf(wx);
            int segment = RunLayout.SegmentOf(wz);
            double share = 0;
            for (int k = segment - 1; k <= segment + 1; k++)
            {
                double top = k * RunLayout.SegmentLength;
                double outside = wz < top ? top - wz : Math.Max(0, wz - (top + RunLayout.SegmentLength));
                if (outside >= ReliefRunEndFade) continue;

                RunKind kind = RunLayout.KindOf(seed, s, track, k);
                if (kind == RunKind.None) continue;

                bool treeRun = kind == RunKind.TreeRun;
                double centre = treeRun ? RunLayout.TreeRunCentreX(seed, track, wz) : RunLayout.CentreX(seed, track, wz);
                double verge = treeRun
                    ? RunLayout.TreeRunHalfWidth + RunLayout.TreeRunClearance + RunLayout.TreeRunApronFlare
                    : RunLayout.HalfWidth + RunLayout.TreeClearance;

                double along = 1 - Smooth(0, ReliefRunEndFade, outside);
                double lane = 1 - Smooth(verge, verge + ReliefRunFade, Math.Abs(wx - centre));
                share = Math.Max(share, along * lane);
            }
            return 1 - share;
        }

        /// <summary>
        /// The least of ReliefDropKeepOf over every drop and cliff that can reach (wx, wz). A
        /// feature stays inside its cell (Drops_StayInsideTheirCell, Cliffs_StayInsideTheirCell), so
        /// its keep reaches at most ReliefDropAlong above its cell's top and DropRunout plus
        /// ReliefDropAlong below its bottom: the row below this one only counts near this row's
        /// bottom, and the row above only near its top. Across the slope the landing fan reaches
        /// into the cells either side, never further.
        /// </summary>
        public static double ReliefDropKeep(int seed, TerrainFeatureSettings s, double wx, double wz)
        {
            int i = (int)Math.Floor(wx / DropCellX);
            int j = (int)Math.Floor(wz / DropCellZ);
            bool below = wz > (j + 1) * DropCellZ - ReliefDropAlong;
            bool above = wz < j * DropCellZ + DropRunout + ReliefDropAlong;

            double keep = 1;
            for (int jj = j - 1; jj <= j + 1; jj++)
            {
                if ((jj < j && !above) || (jj > j && !below)) continue;
                for (int ii = i - 1; ii <= i + 1; ii++)
                {
                    if (!TryGetDrop(seed, s, ii, jj, out DropFeature d)) continue;
                    keep = Math.Min(keep, ReliefDropKeepOf(in d, wx, wz));
                    if (keep <= 0) return 0;
                }
            }
            return keep;
        }

        /// <summary>
        /// 0 on one drop's or cliff's footprint (IsReserved's, from its run-up to the end of its
        /// runout with the landing fanning out at 45 degrees, and the 16 m above the run-up where its
        /// mask in HeightOffset begins), back to 1 ReliefDropAcross metres beside it and
        /// ReliefDropAlong metres above and below it.
        /// </summary>
        public static double ReliefDropKeepOf(in DropFeature d, double wx, double wz)
        {
            double u = wz - d.LipZ;
            double first = -(d.RunUp + d.Table + 16);
            double last = d.Landing + d.Runout;
            double halfWidth = d.Core + d.Shoulder + Math.Max(0, Math.Min(u, last));

            double across = Math.Max(0, Math.Abs(wx - d.LipX) - halfWidth) / ReliefDropAcross;
            double along = (u < first ? first - u : (u > last ? u - last : 0)) / ReliefDropAlong;
            return Smooth(0, 1, Math.Sqrt(across * across + along * along));
        }
    }
}
