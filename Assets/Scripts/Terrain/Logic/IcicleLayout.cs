using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>One icicle that hangs for good from the ice river's ceiling, in lane coordinates.</summary>
    public struct IcicleHang
    {
        /// <summary>Where its root is: across and down (m).</summary>
        public float U, V;

        /// <summary>From its root to its tip, and its radius at the root (m).</summary>
        public float Length, Radius;

        /// <summary>For the dice of its look.</summary>
        public int Id;
    }

    /// <summary>A rib of ice across the ceiling, bowed and never quite square to the river: most icicles hang from one.</summary>
    public struct IcicleRib
    {
        /// <summary>Its number down the river, and its middle (m into the section).</summary>
        public int Index;
        public float V;

        /// <summary>Metres its ends lie further down than its middle, and its left end than its right.</summary>
        public float Bow, Slant;

        public float At(float u)
        {
            float t = u / IcicleLayout.CeilingHalf;
            return V + Bow * t * t + Slant * t;
        }
    }

    /// <summary>A place where icicles break off the ceiling as a rider comes: IcicleSim hangs them there and lets them go.</summary>
    public struct IcicleRow
    {
        /// <summary>Metres into the section.</summary>
        public float V;

        /// <summary>0: a row by itself. 1 to IcicleLayout.Showers: one of the rows of that shower, Step rows into it.</summary>
        public int Shower, Step;
    }

    /// <summary>
    /// The icicles in the ice river's tunnel: those that hang (Ribs, Hanging: part of the ceiling, drawn chunk by chunk) and the rows
    /// where some come down (Rows). A tunnel has three showers, several rows one close after another: one on the way to
    /// the gauntlet, one under it, one below it; and rows by themselves between them. No row lies under a hole, nor
    /// where a rider lands who comes down through one, nor along a log that is ridden up. Lane coordinates throughout, as
    /// IceRiverLayout's. Pure in seed, cycle and lane. Engine-free.
    /// </summary>
    public static class IcicleLayout
    {
        /// <summary>Icicles hang between these (m into the section), and break off between those.</summary>
        public const float HangFrom = IceRiverLayout.SheetFrom + 1.5f, HangTo = 1976f, RowsFrom = 290f, RowsTo = 1950f;

        /// <summary>The ceiling reaches so far either side of the middle before it meets the banks (m).</summary>
        public const float CeilingHalf = 30f;

        /// <summary>A tip hangs no lower than this over the bed: in the middle, where riders jump, and by the walls (m).</summary>
        public const float ClearMiddle = 6.2f, ClearWalls = 3.6f;

        /// <summary>No row for this far below a hole's lower lip, above its upper lip, above a log's foot, and below that of a log down (m).</summary>
        public const float LandingClear = 40f, HoleBefore = 6f, LogBefore = 10f, SlideAfter = 20f;

        /// <summary>Showers in a tunnel, the rows of one at most, and the way from each row to the next (m).</summary>
        public const int Showers = 3, ShowerRows = 5;
        public const float ShowerStep = 14f;

        /// <summary>Metres between two rows that do not belong together, at least.</summary>
        public const float RowsApart = 70f;

        // Ribs: so far apart, give or take
        private const float RibPitch = 14f, RibShift = 3.5f;

        public const int SaltIcicleRib = 740, SaltIcicleHang = 741, SaltIcicleRow = 742;

        // Tunnels worked out lately: an entry never changes once it is made, so no lock is needed
        private static readonly Tunnel[] Lately = new Tunnel[4 * 16];

        private sealed class Tunnel
        {
            public int Seed, Cycle, Lane;
            public IcicleRow[] Rows;
        }

        private static int Key(int cycle, int lane) => unchecked(cycle * 65536 + lane);

        #region The rows that fall

        /// <summary>A tunnel's rows of falling icicles, from its head down. Not to be changed.</summary>
        public static IcicleRow[] Rows(int seed, int cycle, int lane)
        {
            int slot = (cycle & 3) * 16 + (lane & 15);
            Tunnel kept = Lately[slot];
            if (kept == null || kept.Seed != seed || kept.Cycle != cycle || kept.Lane != lane)
            {
                Lately[slot] = kept = new Tunnel { Seed = seed, Cycle = cycle, Lane = lane, Rows = Plan(seed, cycle, lane) };
            }
            return kept.Rows;
        }

        /// <summary>
        /// The stretches of the tunnel where icicles may come down on a rider (m into the section), from the head down: all but the holes, the landings
        /// below them and the logs.
        /// </summary>
        public static List<(float From, float To)> Free(int seed, int cycle, int lane)
        {
            var free = new List<(float, float)>();
            float from = RowsFrom;
            for (int i = 0; i < IceRiverLayout.Holes(seed, cycle, lane); i++)
            {
                RiverHole h = IceRiverLayout.Hole(seed, cycle, lane, i);
                float to = h.V - h.HalfLong - HoleBefore;
                if (h.Log >= 0) to = Math.Min(to, IceRiverLayout.Log(seed, cycle, lane, h.Log).FootV - LogBefore);
                if (to > from) free.Add((from, to));
                from = Math.Max(from, h.V + h.HalfLong + LandingClear);
                if (h.Slide >= 0) from = Math.Max(from, IceRiverLayout.Slide(seed, cycle, lane, h.Slide).FootV + SlideAfter);
            }
            if (RowsTo > from) free.Add((from, RowsTo));
            return free;
        }

        private static IcicleRow[] Plan(int seed, int cycle, int lane)
        {
            List<(float From, float To)> free = Free(seed, cycle, lane);
            int key = Key(cycle, lane);
            var rows = new List<IcicleRow>();

            // The showers: each in the longest free stretch of its third of the river
            for (int k = 0; k < Showers; k++)
            {
                float first = k == 0 ? 0f : k == 1 ? IceRiverLayout.NoHolesFrom : IceRiverLayout.NoHolesTo + 1f;
                float last = k == 0 ? IceRiverLayout.NoHolesFrom - 1f : k == 1 ? IceRiverLayout.NoHolesTo : IceRiverLayout.SheetTo;
                float from = 0f, length = 0f;
                for (int i = 0; i < free.Count; i++)
                {
                    float a = Math.Max(first, free[i].From), b = Math.Min(last, free[i].To);
                    if (b - a <= length) continue;
                    from = a;
                    length = b - a;
                }

                int count = Math.Min(ShowerRows, 1 + (int)(length / ShowerStep));
                if (count < 3) continue;        // no room: only rows by themselves there
                float spare = length - (count - 1) * ShowerStep;
                float at = from + spare * (0.25f + 0.5f * (float)TerrainFeatures.U01(seed, key, k, SaltIcicleRow));
                for (int n = 0; n < count; n++) rows.Add(new IcicleRow { V = at + n * ShowerStep, Shower = k + 1, Step = n });
            }

            // Rows by themselves wherever there is room away from everything else
            for (int i = 0; i < free.Count; i++)
            {
                float at = free[i].From + 6f + 10f * (float)TerrainFeatures.U01(seed, key, 16 + i, SaltIcicleRow);
                for (; at < free[i].To; at += 6f)
                {
                    if (Lonely(rows, at)) rows.Add(new IcicleRow { V = at });
                }
            }
            rows.Sort((a, b) => a.V.CompareTo(b.V));
            return rows.ToArray();
        }

        private static bool Lonely(List<IcicleRow> rows, float v)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (Math.Abs(rows[i].V - v) < RowsApart) return false;
            }
            return true;
        }

        /// <summary>True at v when a row comes down between before metres above it and after metres below it: the bed is kept clear there, for riders to dodge on.</summary>
        public static bool NearRow(int seed, int cycle, int lane, float v, float before, float after)
        {
            IcicleRow[] rows = Rows(seed, cycle, lane);
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i].V - before < v && v < rows[i].V + after) return true;
            }
            return false;
        }

        #endregion

        #region What hangs there

        /// <summary>The room between the bed and the underside of the ice at v (m).</summary>
        public static float RoomAt(float v) => (float)IceRiverLayout.DepthAt(v) - IceRiverLayout.SheetThick;

        /// <summary>Adds the ribs whose middles lie from vFrom up to vTo.</summary>
        public static void Ribs(int seed, int cycle, int lane, float vFrom, float vTo, List<IcicleRib> output)
        {
            int key = Key(cycle, lane);
            for (int i = Math.Max(0, (int)((vFrom - HangFrom - RibShift) / RibPitch)); i * RibPitch + HangFrom - RibShift < vTo; i++)
            {
                float v = i == 0 ? HangFrom : HangFrom + i * RibPitch + RibShift * (2f * (float)TerrainFeatures.U01(seed, key, i * 4, SaltIcicleRib) - 1f);
                if (v < vFrom || v >= vTo || v > HangTo) continue;
                output.Add(new IcicleRib
                {
                    Index = i, V = v,
                    Bow = i == 0 ? 0f : 1f + 4f * (float)TerrainFeatures.U01(seed, key, i * 4 + 1, SaltIcicleRib),
                    Slant = i == 0 ? 0f : 5f * (float)(TerrainFeatures.U01(seed, key, i * 4 + 2, SaltIcicleRib) - 0.5)
                });
            }
        }

        /// <summary>How high over the bed a tip must stay at u (m): lower by the walls, where nobody rides fast.</summary>
        public static float ClearAt(float u)
        {
            float t = Math.Max(0f, Math.Min(1f, (Math.Abs(u) - 14f) / 11f));
            return ClearMiddle + (ClearWalls - ClearMiddle) * t;
        }

        /// <summary>
        /// Adds the icicles whose roots lie from vFrom up to vTo: curtains along the ribs, a few between them, and a fringe round every
        /// hole. thin: only the bigger ones, for light settings.
        /// </summary>
        public static void Hanging(int seed, int cycle, int lane, float vFrom, float vTo, bool thin, List<IcicleHang> output)
        {
            int key = Key(cycle, lane);
            var ribs = new List<IcicleRib>();
            Ribs(seed, cycle, lane, vFrom - 12f, vTo + 12f, ribs);
            float step = thin ? 2.6f : 1.45f;
            int most = (int)(2f * CeilingHalf / step);
            for (int r = 0; r < ribs.Count; r++)
            {
                IcicleRib rib = ribs[r];
                for (int k = 0; k <= most; k++)
                {
                    int id = unchecked(rib.Index * 256 + k);
                    float u = -CeilingHalf + step * (k + 0.7f * (float)TerrainFeatures.U01(seed, key, id, SaltIcicleHang));
                    float v = rib.At(u);
                    if (v < vFrom || v >= vTo) continue;

                    // A curtain has long ones among many short, and thins out here and there
                    double roll = TerrainFeatures.U01(seed, key ^ 0x5A5A, id, SaltIcicleHang);
                    double gap = 0.5 + 0.5 * Math.Sin(u * 0.31 + rib.Index * 2.1);
                    if (roll < 0.22 * gap) continue;
                    float share = (float)(0.20 + 0.80 * roll * roll * (0.45 + 0.55 * gap));
                    Add(seed, cycle, lane, u, v, share, 0.20f + 0.36f * share, id, output);
                }
            }

            // Between the ribs, in twos and threes
            if (!thin)
            {
                const int cell = 8;
                for (int j = (int)Math.Floor((vFrom - 1f) / cell); j * cell < vTo + 1f; j++)
                {
                    for (int i = -3; i <= 3; i++)
                    {
                        int id = unchecked(0x40000 + j * 64 + (i + 8) * 4);
                        if (TerrainFeatures.U01(seed, key, id, SaltIcicleHang) > 0.55) continue;
                        float u = i * cell + 6f * (float)(TerrainFeatures.U01(seed, key, id + 1, SaltIcicleHang) - 0.5);
                        float v = j * cell + 8f * (float)TerrainFeatures.U01(seed, key, id + 2, SaltIcicleHang);
                        int count = 2 + (int)(2 * TerrainFeatures.U01(seed, key, id + 3, SaltIcicleHang));
                        for (int n = 0; n < count; n++)
                        {
                            float size = n == 0 ? 0.68f : 0.3f, turn = n * 2.3f + i, away = n == 0 ? 0f : 0.55f;
                            float at = v + away * (float)Math.Sin(turn);
                            if (at >= vFrom && at < vTo) Add(seed, cycle, lane, u + away * (float)Math.Cos(turn), at, size, 0.12f + 0.3f * size, id + n, output);
                        }
                    }
                }
            }

            for (int i = 0; i < IceRiverLayout.Holes(seed, cycle, lane); i++)
            {
                Fringe(seed, cycle, lane, key, i, vFrom, vTo, thin, output);
            }
        }

        // Round a hole, just back from its lips: short ones where a rider comes through, none over a log
        private static void Fringe(int seed, int cycle, int lane, int key, int index, float vFrom, float vTo, bool thin, List<IcicleHang> output)
        {
            RiverHole h = IceRiverLayout.Hole(seed, cycle, lane, index);
            const float back = 0.35f;
            if (h.V + h.HalfLong + back < vFrom || h.V - h.HalfLong - back >= vTo) return;
            float wide = h.HalfWide + back, tall = h.HalfLong + back, round = 4f * (wide + tall), step = thin ? 1.9f : 0.95f;
            int n = 0;
            for (float at = 0f; at < round; at += step, n++)
            {
                int id = unchecked(0x80000 + index * 1024 + n);
                double roll = TerrainFeatures.U01(seed, key, id, SaltIcicleHang);
                if (roll < 0.12) continue;
                float along = at + 0.5f * step * (float)roll, u, v;
                if (along < 2f * wide) { u = along - wide; v = -tall; }
                else if (along < 2f * (wide + tall)) { u = wide; v = along - 2f * wide - tall; }
                else if (along < 4f * wide + 2f * tall) { u = 3f * wide + 2f * tall - along; v = tall; }
                else { u = -wide; v = 4f * wide + 3f * tall - along; }
                v += h.V;
                if (v < vFrom || v >= vTo) continue;
                float share = (float)(0.10 + 0.35 * roll * roll);
                Add(seed, cycle, lane, h.U + u, v, share, 0.09f + 0.22f * share, id, output);
            }
        }

        // One icicle, share of as long as there is room for; none in a hole, off the ice or where a log comes up or leads down
        private static void Add(int seed, int cycle, int lane, float u, float v, float share, float radius, int id, List<IcicleHang> output)
        {
            if (v > HangTo || !IceRiverLayout.OnSheet(seed, cycle, lane, u, v) || v > IceRiverLayout.SheetTo - 24f) return;
            float room = RoomAt(v);
            float most = v < HangFrom + 1f ? 2.2f : room - ClearAt(u);
            if (most < 0.4f || Math.Abs(u) > CeilingHalf) return;
            for (int i = 0; i < IceRiverLayout.Logs(seed, cycle, lane); i++)
            {
                RiverLog log = IceRiverLayout.Log(seed, cycle, lane, i);
                if (v < log.FootV || v > log.TipV) continue;
                float logU = log.X - IceRiverLayout.CentreX(seed, cycle, lane, v);
                if (Math.Abs(u - logU) < 2.4f) return;
            }
            for (int i = 0; i < IceRiverLayout.Slides(seed, cycle, lane); i++)
            {
                RiverSlide slide = IceRiverLayout.Slide(seed, cycle, lane, i);
                if (v < slide.TopV || v > slide.FootV) continue;
                if (Math.Abs(u - (slide.X - IceRiverLayout.CentreX(seed, cycle, lane, v))) < 2.4f) return;
            }
            output.Add(new IcicleHang { U = u, V = v, Length = Math.Max(0.35f, share * most), Radius = radius, Id = id });
        }

        #endregion
    }
}
