using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What stands on the ground between two landing lanes. Append only.</summary>
    public enum CliffFieldKind
    {
        /// <summary>A stand of tall trees.</summary>
        Trees = 0,

        /// <summary>Boulders strewn from 60 m out, under a few tall trees.</summary>
        Boulders = 1,

        /// <summary>One or two cabins, with trees round them.</summary>
        Cabins = 2
    }

    /// <summary>A boulder below a lip.</summary>
    public struct CliffBoulder
    {
        /// <summary>Course position of its middle.</summary>
        public double X, Z;

        /// <summary>How high it stands over the snow (m); it is about CliffField.BoulderWide times that across.</summary>
        public float Height;

        /// <summary>Turn about the vertical (degrees), and which of the shapes it is.</summary>
        public float Yaw;
        public int Variant;
    }

    /// <summary>A cabin below a lip.</summary>
    public struct CliffCabin
    {
        /// <summary>Course position of its middle.</summary>
        public double X, Z;

        /// <summary>Which way its ridge is turned from pointing down the slope (degrees), and its look.</summary>
        public float Yaw;
        public int Variant;
    }

    /// <summary>
    /// The ground between two neighbouring landing lanes below one lip of the cliff section, and
    /// everything that stands on it: what a rider who did not line up lands in. The tall things (trees of
    /// TallTree and more, cabins) come first, NearTall to NearEnd below the lip, so that their tops show
    /// over it on the approach; low boulders lie from NearEnd out. All of it keeps out of the lanes
    /// (CliffTerraces.LaneWidth) by its own width and LaneMargin, and it ends FarEnd out, so
    /// that the approach to the next lip is open snow. A pure function of the seed and the place.
    /// Engine-free.
    /// </summary>
    public sealed class CliffField
    {
        /// <summary>Metres below the cliff's edge: the first trees, the first low boulders, and the end of it all.</summary>
        public const double NearTall = 18;
        public const double NearEnd = 60;
        public const double FarEnd = 112;

        /// <summary>The least height (m) of a tree within NearEnd of the lip.</summary>
        public const double TallTree = 13;

        /// <summary>Clear snow between a lane's edge and the nearest thing beside it (m).</summary>
        public const double LaneMargin = 0.6;

        /// <summary>A tree's crown spreads this share of its height; a trunk and a rider's shoulders take this much (m).</summary>
        public const double CrownShare = 0.16;
        public const double TrunkRadius = 0.6;

        /// <summary>A boulder's half width over its height, and the least height with a solid (m).</summary>
        public const double BoulderWide = 0.95;
        public const float SolidBoulder = 0.8f;

        /// <summary>A cabin's half width and half length, eaves and all, and the circle round it (m).</summary>
        public const double CabinHalfX = 4.2, CabinHalfZ = 5.2;
        public const double CabinReach = 6.2;

        private const double TreesShare = 0.40, BouldersShare = 0.36;

        public const int SaltKind = 327;
        public const int SaltTree = 328;
        public const int SaltTreeShape = 329;
        public const int SaltBoulder = 330;
        public const int SaltBoulderShape = 331;
        public const int SaltCabin = 332;

        public readonly int Seed, Cycle, Row, Index;
        public readonly CliffFieldKind Kind;
        public readonly CliffWay Left, Right;
        public readonly List<TreeLineTree> Trees = new List<TreeLineTree>();
        public readonly List<CliffBoulder> Boulders = new List<CliffBoulder>();
        public readonly List<CliffCabin> Cabins = new List<CliffCabin>();

        private readonly double _start;     // course z of the section
        private readonly double _edge;      // v the distances below the lip are measured from

        // The fields asked for last, one to a slot
        private const int Slots = 256;
        private static readonly CliffField[] Known = new CliffField[Slots];

        /// <summary>The field between ways index and index + 1 of a lip (remembered).</summary>
        public static CliffField At(int seed, int cycle, int row, int index)
        {
            int slot = (index * CliffTerraces.Rows + row + cycle * 53) & (Slots - 1);
            CliffField f = Known[slot];
            if (f != null && f.Index == index && f.Row == row && f.Cycle == cycle && f.Seed == seed) return f;

            f = new CliffField(seed, cycle, row, index);
            Known[slot] = f;
            return f;
        }

        private CliffField(int seed, int cycle, int row, int index)
        {
            Seed = seed;
            Cycle = cycle;
            Row = row;
            Index = index;
            Left = CliffTerraces.Way(seed, cycle, row, index);
            Right = CliffTerraces.Way(seed, cycle, row, index + 1);
            _start = CourseMap.SectionStart(CourseSection.Cliffs, cycle);
            _edge = Math.Max(Left.Edge, Right.Edge);

            double roll = TerrainFeatures.U01(seed, index, Key(0), SaltKind);
            Kind = roll < TreesShare ? CliffFieldKind.Trees : roll < TreesShare + BouldersShare ? CliffFieldKind.Boulders : CliffFieldKind.Cabins;

            if (Kind == CliffFieldKind.Cabins) PutCabins();
            PutTrees();
            if (Kind == CliffFieldKind.Boulders) PutBoulders();
        }

        private int Key(int part) => unchecked((Cycle * 16 + Row) * 1024 + part);

        /// <summary>Course x of the field's sides, out metres below the lip, for something that reaches radius round its middle. False where there is no room.</summary>
        public bool Sides(double outBy, double radius, out double from, out double to)
        {
            from = Left.X + Half(Left, outBy) + LaneMargin + radius;
            to = Right.X - Half(Right, outBy) - LaneMargin - radius;
            return from < to;
        }

        // Half a lane's width at a place _edge + outBy: each lane is measured from its own edge. The widest it is
        // within two metres, so nothing that leans down the slope crosses it
        private double Half(in CliffWay way, double outBy) => CliffTerraces.LaneWidth(_edge + outBy - way.Edge + 2) * 0.5;

        private double ZOf(double outBy) => _start + _edge + outBy;

        private void PutCabins()
        {
            int count = TerrainFeatures.U01(Seed, Index, Key(1), SaltCabin) < 0.45 ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                double roll = TerrainFeatures.U01(Seed, Index, Key(2 + 8 * i), SaltCabin);
                double outBy = i == 0 ? 30 + 16 * roll : 74 + 12 * roll;
                if (!Sides(outBy + CabinReach, CabinReach, out double from, out double to)) continue;
                Cabins.Add(new CliffCabin
                {
                    X = from + (to - from) * TerrainFeatures.U01(Seed, Index, Key(3 + 8 * i), SaltCabin),
                    Z = ZOf(outBy),
                    Yaw = (float)((TerrainFeatures.U01(Seed, Index, Key(4 + 8 * i), SaltCabin) - 0.5) * 70),
                    Variant = (int)(TerrainFeatures.Hash(Seed, Index, Key(5 + 8 * i), SaltCabin) % 4)
                });
            }
        }

        private void PutTrees()
        {
            // On a loose lattice: thick in a stand, thin among cabins, a few by the lanes over boulders
            double column = Kind == CliffFieldKind.Trees ? 5.6 : 7.5, station = Kind == CliffFieldKind.Trees ? 7 : 9;
            double keep = Kind == CliffFieldKind.Trees ? 0.82 : Kind == CliffFieldKind.Cabins ? 0.42 : 0.5;
            double last = Kind == CliffFieldKind.Boulders ? NearEnd + 4 : FarEnd - 4;
            double middle = 0.5 * (Left.X + Right.X);

            int stations = (int)((last - NearTall) / station);
            for (int j = 0; j <= stations; j++)
            {
                for (int i = -4; i <= 4; i++)
                {
                    int part = 32 + j * 16 + i + 4;
                    if (TerrainFeatures.U01(Seed, Index, Key(part), SaltTree) >= keep) continue;

                    uint shape = TerrainFeatures.Hash(Seed, Index, Key(part), SaltTreeShape);
                    double a = (shape & 255) / 256.0, b = ((shape >> 8) & 255) / 256.0, c = ((shape >> 16) & 255) / 256.0, d = (shape >> 24) / 256.0;
                    double outBy = NearTall + j * station + a * (station - 2.5);
                    double tall = outBy < NearEnd ? TallTree + 1 + 8 * c * c : 9 + 8 * c;
                    double crown = tall * CrownShare;
                    double x = middle + (i + ((j & 1) == 0 ? 0 : 0.5)) * column + (b - 0.5) * (column - 3);
                    if (!Sides(outBy, crown, out double from, out double to) || x < from || x > to) continue;

                    double z = ZOf(outBy);
                    bool free = true;
                    for (int k = 0; k < Cabins.Count && free; k++)
                    {
                        double dx = x - Cabins[k].X, dz = z - Cabins[k].Z, room = CabinReach + crown;
                        free = dx * dx + dz * dz > room * room;
                    }
                    if (!free) continue;

                    Trees.Add(new TreeLineTree
                    {
                        X = x, Z = z, Height = tall,
                        Role = tall > 16 ? TreeLineRole.Edge : (i + j) % 3 == 0 ? TreeLineRole.Backing : TreeLineRole.Glade,
                        Variant = (int)(shape % 8), Yaw = d * 360, Keep = (float)(1 - outBy / 200 + 0.1 * a)
                    });
                }
            }
        }

        private void PutBoulders()
        {
            const double Column = 4.6, Station = 5.2;
            double middle = 0.5 * (Left.X + Right.X);
            int stations = (int)((FarEnd - NearEnd) / Station);
            for (int j = 0; j < stations; j++)
            {
                for (int i = -4; i <= 4; i++)
                {
                    int part = 256 + j * 16 + i + 4;
                    if (TerrainFeatures.U01(Seed, Index, Key(part), SaltBoulder) >= 0.8) continue;

                    uint shape = TerrainFeatures.Hash(Seed, Index, Key(part), SaltBoulderShape);
                    double a = (shape & 255) / 256.0, b = ((shape >> 8) & 255) / 256.0, c = ((shape >> 16) & 255) / 256.0, d = (shape >> 24) / 256.0;

                    // Many small ones, a few as high as a rider and more
                    double height = 0.4 + 2.3 * c * c;
                    double reach = height * BoulderWide;
                    double outBy = NearEnd + reach + (j + a) * Station;
                    double x = middle + (i + ((j & 1) == 0 ? 0 : 0.5)) * Column + (b - 0.5) * 2.2;
                    if (outBy + reach > FarEnd || !Sides(outBy, reach, out double from, out double to) || x < from || x > to) continue;

                    Boulders.Add(new CliffBoulder { X = x, Z = ZOf(outBy), Height = (float)height, Yaw = (float)(d * 360), Variant = (int)(shape % 8) });
                }
            }
        }

        /// <summary>True within room of a trunk, a boulder or a cabin.</summary>
        public bool Meets(double x, double z, double room)
        {
            for (int i = 0; i < Cabins.Count; i++)
            {
                if (Near(x - Cabins[i].X, z - Cabins[i].Z, CabinReach + room)) return true;
            }
            for (int i = 0; i < Trees.Count; i++)
            {
                if (Near(x - Trees[i].X, z - Trees[i].Z, TrunkRadius + room)) return true;
            }
            for (int i = 0; i < Boulders.Count; i++)
            {
                if (Near(x - Boulders[i].X, z - Boulders[i].Z, Boulders[i].Height * BoulderWide + room)) return true;
            }
            return false;
        }

        private static bool Near(double dx, double dz, double reach) => dx * dx + dz * dz < reach * reach;
    }
}
