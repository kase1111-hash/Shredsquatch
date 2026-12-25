using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>The shapes that stand in the ice river's tunnel.</summary>
    public enum ClearIceKind
    {
        /// <summary>From the bed to the ceiling, slim in its middle.</summary>
        Column = 0,
        /// <summary>A plate on its edge, leaning.</summary>
        Slab = 1,
        /// <summary>Long down the river, rising from a point to a crest: a fin.</summary>
        Fin = 2,
        /// <summary>A lump as wide as it is high.</summary>
        Boulder = 3,
        /// <summary>Several crystals out of one foot.</summary>
        Crystals = 4,
        /// <summary>A gate to ride through.</summary>
        Arch = 5
    }

    /// <summary>One formation of clear blue ice.</summary>
    public struct ClearIce
    {
        public ClearIceKind Kind;

        /// <summary>Its middle in the river's lane coordinates, and where that is on the course.</summary>
        public float U, V;
        public double X, Z;

        /// <summary>Half of the room it takes, across and down the river, whatever way it is turned (m).</summary>
        public float HalfWide, HalfLong;

        /// <summary>From the bed to its top (m).</summary>
        public float Height;

        /// <summary>For the dice of its look.</summary>
        public int Id;

        /// <summary>True when (u, v) is in the way of it, margin metres round it counted. An arch is only its two legs.</summary>
        public bool Covers(float u, float v, float margin)
        {
            float across = Math.Abs(u - U);
            if (Math.Abs(v - V) >= HalfLong + margin || across >= HalfWide + margin) return false;
            return Kind != ClearIceKind.Arch || across > ClearIceLayout.ArchOpen - margin;
        }
    }

    /// <summary>
    /// The formations of clear blue ice scattered down the ice river's tunnel, for a rider to dodge. A clear way WayHalf metres
    /// either side of Way runs from the head to the foot past all of them, winding gently enough to be followed at 120 km/h, and most of
    /// the bed is open beside that. None stands where a rider comes down through a hole, on a log's line, on the coins below a hole
    /// or where icicles break off (IcicleLayout.Rows). Lane coordinates as IceRiverLayout's. Pure in seed, cycle and lane; asks only the river
    /// and the icicles. Engine-free.
    /// </summary>
    public static class ClearIceLayout
    {
        /// <summary>The formations stand between these (m into the section).</summary>
        public const float From = 262f, To = 1944f;

        /// <summary>Metres kept clear either side of Way.</summary>
        public const float WayHalf = 3.6f;

        /// <summary>The way winds this far from the river's middle at most (m).</summary>
        public const float WaySwing = 11f;

        /// <summary>Half of an arch's opening (m).</summary>
        public const float ArchOpen = 4.4f;

        /// <summary>Nothing reaches further out than this: riders can pass by the walls too (m).</summary>
        public const float BedHalf = 27f;

        /// <summary>Kept clear below a hole's lower lip, above its upper lip, and to either side of it and of a log (m).</summary>
        public const float LandingClear = 48f, HoleBefore = 6f, HoleBeside = 5f, LogBeside = 3.5f, CoinBeside = 1.6f;

        /// <summary>Rows of formations so far apart, give or take (m).</summary>
        public const float RowPitch = 17f;
        private const float RowShift = 4f;

        // A log up is approached over so much, and a log down ridden off so far
        private const float LogBefore = 34f, SlideAfter = 40f;

        // Round a row of falling icicles, as far out as they come down
        private const float RowBefore = 10f, RowAfter = 18f, RowReach = 17f;

        // At least so much room between two formations of a row: a rider and a half
        private const float Between = 3.4f;

        public const int SaltClearIceRow = 745, SaltClearIceWay = 746, SaltClearIceShape = 747;

        // Tunnels worked out lately: an entry never changes once it is made, so no lock is needed
        private static readonly Tunnel[] Lately = new Tunnel[4 * 16];

        private sealed class Tunnel
        {
            public int Seed, Cycle, Lane;
            public ClearIce[] All;      // from the head down
        }

        #region The way

        /// <summary>The middle of the way that is always clear, across from the river's middle (m).</summary>
        public static float Way(int seed, int cycle, int lane, float v)
        {
            int key = unchecked(cycle * 65536 + lane);
            double a = TerrainFeatures.U01(seed, key, 0, SaltClearIceWay), b = TerrainFeatures.U01(seed, key, 1, SaltClearIceWay);
            return WaySwing * (float)(0.68 * Math.Sin(2 * Math.PI * (v / 520 + a)) + 0.32 * Math.Sin(2 * Math.PI * (v / 270 + b)));
        }

        #endregion

        /// <summary>A tunnel's formations, from its head down. Not to be changed.</summary>
        public static ClearIce[] All(int seed, int cycle, int lane)
        {
            int slot = (cycle & 3) * 16 + (lane & 15);
            Tunnel kept = Lately[slot];
            if (kept == null || kept.Seed != seed || kept.Cycle != cycle || kept.Lane != lane)
            {
                Lately[slot] = kept = new Tunnel { Seed = seed, Cycle = cycle, Lane = lane, All = Plan(seed, cycle, lane) };
            }
            return kept.All;
        }

        /// <summary>Adds the formations whose middles lie in the course rectangle.</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<ClearIce> output)
        {
            if (output == null || !IceRiverLayout.On(s) || !(maxX > minX) || !(maxX - minX < 1e5) || !IceRiverLayout.Reaches(minZ, maxZ)) return;
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                for (int lane = IceRiverLayout.LaneOf(minX - 64); lane <= IceRiverLayout.LaneOf(maxX + 64); lane++)
                {
                    ClearIce[] all = All(seed, cycle, lane);
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i].X >= minX && all[i].X < maxX && all[i].Z >= minZ && all[i].Z < maxZ) output.Add(all[i]);
                    }
                }
            }
        }

        /// <summary>The formation within margin metres of a course place on the bed; false where there is none.</summary>
        public static bool TryAt(int seed, TerrainFeatureSettings s, double x, double z, float margin, out ClearIce ice)
        {
            ice = default;
            if (!IceRiverLayout.On(s) || !IceRiverLayout.TryGetPlace(z, out int cycle, out double v)) return false;
            return TryAt(seed, cycle, IceRiverLayout.LaneOf(x), x, v, margin, out ice);
        }

        internal static bool TryAt(int seed, int cycle, int lane, double x, double v, float margin, out ClearIce ice)
        {
            ice = default;
            if (v < From - 10 || v > To + 10) return false;
            ClearIce[] all = All(seed, cycle, lane);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].V < v - 12) continue;
                if (all[i].V > v + 12) break;

                // Straight from its own middle: it does not bend with the river
                if (!all[i].Covers((float)(x - all[i].X) + all[i].U, (float)v, margin)) continue;
                ice = all[i];
                return true;
            }
            return false;
        }

        /// <summary>True where a rider may not be stood up on the bed: in a formation, or margin metres from it.</summary>
        public static bool Blocks(int seed, TerrainFeatureSettings s, double x, double z, float margin) => TryAt(seed, s, x, z, margin, out _);

        /// <summary>Adds three coins under an arch, nothing for the others: it is there to be ridden through.</summary>
        public static void AddCoins(in ClearIce ice, List<TerrainFeatures.TrailCoin> output)
        {
            if (ice.Kind != ClearIceKind.Arch || output == null) return;
            for (int n = -1; n <= 1; n++) output.Add(new TerrainFeatures.TrailCoin { X = ice.X, Z = ice.Z + n * 6 });
        }

        #region Planning

        private static ClearIce[] Plan(int seed, int cycle, int lane)
        {
            int key = unchecked(cycle * 65536 + lane);
            var all = new List<ClearIce>();
            int rows = (int)((To - From) / RowPitch);
            int sinceArch = 4;
            for (int r = 0; r <= rows; r++)
            {
                double U(int k) => TerrainFeatures.U01(seed, key, r * 64 + k, SaltClearIceRow);
                float v = From + r * RowPitch + RowShift * (float)(2 * U(0) - 1);

                // An arch, on the way itself, with nothing beside it but the open bed
                sinceArch++;
                if (sinceArch > 10 && U(1) < 0.5)
                {
                    ClearIce arch = Made(seed, cycle, lane, key, r * 8, ClearIceKind.Arch, Way(seed, cycle, lane, v), v);
                    if (Fits(seed, cycle, lane, in arch))
                    {
                        all.Add(arch);
                        sinceArch = 0;
                        continue;
                    }
                }

                // Else up to three, four or five, each at a place of its own across the bed
                int wanted = 3 + (int)(3 * U(2)), first = all.Count;
                for (int k = 0; k < 9 && all.Count - first < wanted; k++)
                {
                    float u = (float)((2 * U(8 + k) - 1) * 24), at = v + 5f * (float)(2 * U(24 + k) - 1);
                    ClearIce ice = Made(seed, cycle, lane, key, r * 8 + all.Count - first, KindOf(U(40 + k)), u, at);
                    if (!Fits(seed, cycle, lane, in ice)) continue;

                    bool apart = true;
                    for (int i = all.Count - 1; apart && i >= 0 && i >= first - 4; i--)
                    {
                        apart = Math.Abs(all[i].V - at) >= all[i].HalfLong + ice.HalfLong + 6f || Math.Abs(all[i].U - u) >= all[i].HalfWide + ice.HalfWide + Between;
                    }
                    if (apart) all.Add(ice);
                }
            }
            all.Sort((a, b) => a.V.CompareTo(b.V));
            return all.ToArray();
        }

        private static ClearIceKind KindOf(double roll)
        {
            if (roll < 0.20) return ClearIceKind.Column;
            if (roll < 0.42) return ClearIceKind.Slab;
            if (roll < 0.62) return ClearIceKind.Fin;
            return roll < 0.78 ? ClearIceKind.Boulder : ClearIceKind.Crystals;
        }

        private static ClearIce Made(int seed, int cycle, int lane, int key, int index, ClearIceKind kind, float u, float v)
        {
            float size = (float)TerrainFeatures.U01(seed, key, index * 4, SaltClearIceShape), tall = (float)TerrainFeatures.U01(seed, key, index * 4 + 1, SaltClearIceShape);
            var ice = new ClearIce { Kind = kind, U = u, V = v, Id = unchecked((int)TerrainFeatures.Hash(seed, key, index * 4 + 2, SaltClearIceShape)) & 0x7FFFFFFF };
            switch (kind)
            {
                case ClearIceKind.Column:
                    ice.HalfWide = ice.HalfLong = 1.7f + 0.7f * size;
                    ice.Height = IcicleLayout.RoomAt(v) + 0.3f;     // grown into the ice overhead
                    break;
                case ClearIceKind.Slab:
                    ice.HalfWide = 2.0f + 0.9f * size;
                    ice.HalfLong = 1.5f;
                    ice.Height = 4.6f + 3.0f * tall;
                    break;
                case ClearIceKind.Fin:
                    ice.HalfWide = 1.1f + 0.3f * size;
                    ice.HalfLong = 3.6f + 1.8f * size;
                    ice.Height = 3.5f + 2.4f * tall;
                    break;
                case ClearIceKind.Boulder:
                    ice.HalfWide = 1.7f + 1.0f * size;
                    ice.HalfLong = 1.6f + 0.9f * size;
                    ice.Height = 2.2f + 1.7f * tall;
                    break;
                case ClearIceKind.Crystals:
                    ice.HalfWide = ice.HalfLong = 2.1f + 0.6f * size;
                    ice.Height = 4.4f + 3.4f * tall;
                    break;
                default:
                    ice.HalfWide = ArchOpen + 2.3f;
                    ice.HalfLong = 1.7f;
                    ice.Height = 6.8f + 0.9f * tall;
                    break;
            }
            ice.X = IceRiverLayout.CentreX(seed, cycle, lane, v) + (double)u;
            ice.Z = IceRiverLayout.Start(cycle) + v;
            return ice;
        }

        // Clear of the way, the walls, the holes' landings, the logs, the coins and the falling icicles
        private static bool Fits(int seed, int cycle, int lane, in ClearIce ice)
        {
            bool arch = ice.Kind == ClearIceKind.Arch;
            if (ice.V - ice.HalfLong < From || ice.V + ice.HalfLong > To || Math.Abs(ice.U) + ice.HalfWide > BedHalf) return false;
            if (Math.Abs(ice.U) - ice.HalfWide < RowReach && IcicleLayout.NearRow(seed, cycle, lane, ice.V, RowBefore + ice.HalfLong, RowAfter + ice.HalfLong)) return false;

            // The river may move over by a cell while the formation stands straight: it counts where it is, not where its middle would be
            float middle = IceRiverLayout.CentreX(seed, cycle, lane, ice.V);
            for (float v = ice.V - ice.HalfLong - 2f; v <= ice.V + ice.HalfLong + 2.01f; v += 1f)
            {
                float u = ice.U + middle - IceRiverLayout.CentreX(seed, cycle, lane, v), way = Math.Abs(u - Way(seed, cycle, lane, v));
                if (arch ? way > ArchOpen - WayHalf : way < ice.HalfWide + WayHalf) return false;
            }

            for (int i = 0; i < IceRiverLayout.Holes(seed, cycle, lane); i++)
            {
                RiverHole h = IceRiverLayout.Hole(seed, cycle, lane, i);
                float across = Math.Abs((middle + ice.U) - (IceRiverLayout.CentreX(seed, cycle, lane, h.V) + h.U)) - ice.HalfWide;
                if (ice.V + ice.HalfLong > h.V - h.HalfLong - HoleBefore && ice.V - ice.HalfLong < h.V + h.HalfLong + LandingClear && across < h.HalfWide + HoleBeside) return false;
                if (IceRiverLayout.TryTrail(seed, cycle, lane, i, out float coinU, out float from, out float to)
                    && ice.V + ice.HalfLong > from - 6f && ice.V - ice.HalfLong < to + 6f && CoinInWay(seed, cycle, lane, in ice, coinU, middle)) return false;
            }

            for (int i = 0; i < IceRiverLayout.Logs(seed, cycle, lane); i++)
            {
                RiverLog log = IceRiverLayout.Log(seed, cycle, lane, i);
                if (ice.V + ice.HalfLong > log.FootV - LogBefore && ice.V - ice.HalfLong < log.TipV + 4f && Math.Abs((middle + ice.U) - log.X) - ice.HalfWide < LogBeside) return false;
            }

            // A log down is ridden from its top, and off its foot straight on
            for (int i = 0; i < IceRiverLayout.Slides(seed, cycle, lane); i++)
            {
                RiverSlide slide = IceRiverLayout.Slide(seed, cycle, lane, i);
                if (ice.V + ice.HalfLong > slide.TopV && ice.V - ice.HalfLong < slide.FootV + SlideAfter && Math.Abs((middle + ice.U) - slide.X) - ice.HalfWide < LogBeside) return false;
            }
            return true;
        }

        // The coins below a hole follow the river's middle
        private static bool CoinInWay(int seed, int cycle, int lane, in ClearIce ice, float coinU, float middle)
        {
            for (float v = ice.V - ice.HalfLong - 1f; v <= ice.V + ice.HalfLong + 1.01f; v += 1f)
            {
                float u = ice.U + middle - IceRiverLayout.CentreX(seed, cycle, lane, v);
                if (Math.Abs(u - coinU) < ice.HalfWide + CoinBeside) return true;
            }
            return false;
        }

        #endregion
    }
}
