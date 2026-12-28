using System;
using System.Collections.Generic;
using System.Threading;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The small and medium hills of the open ground: rounded mounds, longer across the slope than down it, no two alike and
    /// in no pattern, that are part of the snow itself. TerrainFeatures.HeightOffset adds them, so the snow, its collider, the
    /// tracks and everything that stands on it follow, and a rider goes over them as over any other ground: the medium ones
    /// lift him, hide what lies behind their crest and let him down again, the small ones ripple under the board.
    ///
    /// Each cell of a grid tries for one hill, at a few spots of its own. A hill stands whole or not at all: its whole
    /// outline keeps off the start, the sections that shape their own ground, the chutes' floors, the drops with their
    /// run-ups and landings, the canyons and mine shafts and the cabins and lodges, so there is nothing of a hill on any of
    /// those. Where the rollers grow strong the hills give way to them.
    ///
    /// Two heights that must not grow: a hill's sides may not climb faster than the mountain falls by more than a rider
    /// makes light of (Height over Along), and its crest may not be so sharp that it throws him off (CrestPop).
    ///
    /// Pure in the seed, the settings and the place, the same on any thread: the hills are kept by tile once worked out. It
    /// asks only the terrain's own features and StructureLayout, none of which asks for a height. Engine-free.
    /// </summary>
    public static class HillLayout
    {
        /// <summary>One hill: an ellipse of ground, turned a little, raised by Height in the middle and by nothing at its edge.</summary>
        public sealed class Hill
        {
            public double X, Z;
            /// <summary>Half its length down the slope and across it (m), before it is turned.</summary>
            public double Along, Across;
            /// <summary>Metres it stands over the ground round it.</summary>
            public double Height;
            public bool Medium;

            // The ellipse as a quadratic form about the middle: r^2 = A dx^2 + 2 B dx dz + C dz^2
            internal double A, B, C;

            /// <summary>The furthest it reaches from its middle, down the slope and across (m).</summary>
            public double ReachZ, ReachX;

            internal void Shape(double turn)
            {
                double sin = Math.Sin(turn), cos = Math.Cos(turn), a = 1 / (Across * Across), b = 1 / (Along * Along);
                A = cos * cos * a + sin * sin * b;
                B = sin * cos * (a - b);
                C = sin * sin * a + cos * cos * b;
                ReachX = Math.Sqrt(Across * Across * cos * cos + Along * Along * sin * sin);
                ReachZ = Math.Sqrt(Across * Across * sin * sin + Along * Along * cos * cos);
            }

            /// <summary>What it adds at course (x, z) on its own (m): 0 from its edge on, with no kink there.</summary>
            public double At(double x, double z)
            {
                double dx = x - X, dz = z - Z, rest = 1 - (A * dx * dx + 2 * B * dx * dz + C * dz * dz);
                return rest > 0 ? Height * rest * rest : 0;
            }

            // The part of its outline in the row at dz from its middle: from X + middle - half to X + middle + half
            internal bool Row(double dz, out double middle, out double half)
            {
                middle = -B * dz / A;
                double rest = (1 - (C - B * B / A) * dz * dz) / A;
                half = rest > 0 ? Math.Sqrt(rest) : 0;
                return rest > 0;
            }
        }

        /// <summary>The hills start below the run's first slopes and have their full height from FullZ on.</summary>
        public const double StartZ = 512, FullZ = 900;

        /// <summary>The medium hills' grid (m), across and down the slope, and the small ones'.</summary>
        public const double MediumCellX = 116, MediumCellZ = 84, SmallCellX = 48, SmallCellZ = 40;

        /// <summary>Half a medium hill's length down the slope (m), and how high one stands for each metre of it.</summary>
        public const double MediumMin = 36, MediumMax = 48, MediumRiseMin = 0.122, MediumRiseMax = 0.132;

        /// <summary>The same for the small ones.</summary>
        public const double SmallMin = 17, SmallMax = 25, SmallRiseMin = 0.052, SmallRiseMax = 0.060;

        /// <summary>A hill is this many times as wide across the slope as it is long, and turned by at most this much (radians).</summary>
        public const double WideMin = 1.15, WideMax = 1.7, MostTurn = 0.42;

        /// <summary>The share of its cell a hill's middle may lie in: all of it, and too many would run into one another and leave no hollow between.</summary>
        public const double Spread = 0.75;

        /// <summary>Hills that run into each other never stand higher than this together (m).</summary>
        public const double MediumTop = 6.4, SmallTop = 1.6;

        /// <summary>The share of the cells that try for a hill at all: here and there the slope stays even.</summary>
        public const double MediumChance = 0.97, SmallChance = 0.5;

        /// <summary>The hills give way to the rollers where the rollers' noise rises from RollersFrom to RollersTo.</summary>
        public const double RollersFrom = 0.50, RollersTo = 0.68;

        /// <summary>Snow left as it is between a hill's foot and a chute's floor or a drop's ground (m).</summary>
        public const double Clear = 3;

        /// <summary>What is left of a hill after everything that takes from it has to be this much of it, or it is not built.</summary>
        public const double LeastShare = 0.3;

        /// <summary>A hill's steepest side for each metre of height over each of half its length: of the shape 1 - r^2, squared.</summary>
        public const double Steepest = 1.5396;

        /// <summary>The spurs and knolls may climb by this much (metres a metre) under a hill's uphill side before it has to be lower for it.</summary>
        public const double Leeway = 0.015;

        public const int SaltHillMedium = 800, SaltHillSmall = 801;

        private const int MediumTries = 7, SmallTries = 3;

        // What the lattice of a hill's own ground is asked at: rows from its upper edge to its lower one
        private const int MediumRows = 6, SmallRows = 3;

        // The structures' and the big rides' ground is asked at points, so they keep off a little more than its edge
        private const double LeastKeep = 0.25;

        /// <summary>Whether the settings have hills.</summary>
        public static bool Enabled(TerrainFeatureSettings s) => s != null && s.Enabled && s.Hills;

        /// <summary>How much the hills raise the snow at course (x, z) (m), 0 or more. TerrainFeatures.HeightOffset adds it.</summary>
        public static double HeightAt(int seed, TerrainFeatureSettings s, double x, double z)
        {
            if (z <= StartZ || !Enabled(s)) return 0;
            Hill[] near = WorldFor(seed, s).Near(x, z);

            // How much is left of the way up to the top each kind may reach
            double medium = 1, small = 1;
            for (int i = 0; i < near.Length; i++)
            {
                Hill h = near[i];
                double dx = x - h.X, dz = z - h.Z, rest = 1 - (h.A * dx * dx + 2 * h.B * dx * dz + h.C * dz * dz);
                if (rest <= 0) continue;
                double up = h.Height * rest * rest;
                if (h.Medium) medium *= 1 - up / MediumTop;
                else small *= 1 - up / SmallTop;
            }
            return MediumTop * (1 - medium) + SmallTop * (1 - small);
        }

        /// <summary>The hills whose middle is in the rectangle, added to output. For tests and pictures.</summary>
        public static void InRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<Hill> output)
        {
            if (!Enabled(s)) return;
            World world = WorldFor(seed, s);
            for (int kind = 0; kind < 2; kind++)
            {
                double cellX = kind == 0 ? MediumCellX : SmallCellX, cellZ = kind == 0 ? MediumCellZ : SmallCellZ;
                for (int row = Floor(minZ / cellZ); row <= Floor(maxZ / cellZ); row++)
                {
                    for (int column = Floor(minX / cellX) - 1; column <= Floor(maxX / cellX); column++)
                    {
                        Hill h = world.HillOf(kind == 0, column, row);
                        if (h != null && h.X >= minX && h.X < maxX && h.Z >= minZ && h.Z < maxZ) output.Add(h);
                    }
                }
            }
        }

        private static int Floor(double v) => (int)Math.Floor(v);

        #region Placing one

        // The hill of a cell, or null: the first of its spots where a whole hill has room. relief: the settings with the
        // spurs and knolls on, whether they are or not, so that the hills are the same without them
        private static Hill Place(int seed, TerrainFeatureSettings s, TerrainFeatureSettings relief, bool medium, int column, int row)
        {
            int salt = medium ? SaltHillMedium : SaltHillSmall;
            double cellX = medium ? MediumCellX : SmallCellX, cellZ = medium ? MediumCellZ : SmallCellZ;
            if ((row + 1) * cellZ <= StartZ) return null;

            uint cell = TerrainFeatures.Hash(seed, column, row, salt);
            if (Part(cell, 0, 1024) >= (medium ? MediumChance : SmallChance)) return null;

            // Every other row of cells stands half a cell aside
            double left = (column + ((row & 1) == 0 ? 0 : 0.5)) * cellX;
            var h = new Hill { Medium = medium };
            for (int t = 0; t < (medium ? MediumTries : SmallTries); t++)
            {
                uint spot = Mix(cell, 2 * t + 1), look = Mix(cell, 2 * t + 2);
                h.X = left + cellX * (0.5 + Spread * (Part(spot, 0, 65536) - 0.5));
                h.Z = (row + 0.5 + Spread * (Part(spot, 16, 65536) - 0.5)) * cellZ;

                // From the second spot on they get smaller, for the room between two things in the way
                double size = Part(look, 0, 256) * (1 - 0.5 * t / MediumTries), rise = Part(look, 8, 256);
                h.Along = medium ? MediumMin + (MediumMax - MediumMin) * size : SmallMin + (SmallMax - SmallMin) * size;
                h.Height = h.Along * (medium ? MediumRiseMin + (MediumRiseMax - MediumRiseMin) * rise : SmallRiseMin + (SmallRiseMax - SmallRiseMin) * rise);
                h.Across = h.Along * (WideMin + (WideMax - WideMin) * Part(look, 16, 256));
                h.Shape(MostTurn * (2 * Part(look, 24, 256) - 1));

                double share = Room(seed, s, h);
                if (share < LeastShare) continue;
                share *= Gentle(seed, relief, h);
                if (share < LeastShare) continue;
                h.Height *= share * CourseMap.MountainGrade(h.Z) / CourseMap.MainGrade;
                return h;
            }
            return null;
        }

        // How much of its height a hill may have where it stands, 0 to 1: nothing if any of its outline is on ground it must leave alone
        private static double Room(int seed, TerrainFeatureSettings s, Hill h)
        {
            double top = h.Z - h.ReachZ, bottom = h.Z + h.ReachZ;
            if (top < StartZ) return 0;
            double share = TerrainFeatures.Smooth(StartZ, FullZ, h.Z);

            // By z alone: the sections with their own ground, the glacier's ice, the moraine
            if (s.Sections)
            {
                share *= Math.Min(CourseMap.RollerRoom(top), Math.Min(CourseMap.RollerRoom(h.Z), CourseMap.RollerRoom(bottom)));
                if (share < LeastShare) return 0;
            }
            share *= GlacierLayout.RollerRoom(s, h.Z);
            share *= Math.Min(MoraineLayout.RollerRoom(seed, s, top), Math.Min(MoraineLayout.RollerRoom(seed, s, h.Z), MoraineLayout.RollerRoom(seed, s, bottom)));
            if (share < LeastShare) return 0;

            int rows = h.Medium ? MediumRows : SmallRows;
            if (s.Rollers)
            {
                double most = 0;
                for (int k = -1; k <= 1; k++)
                {
                    h.Row(k * 0.7 * h.ReachZ, out double middle, out double half);
                    for (int side = -1; side <= 1; side++) most = Math.Max(most, RollerNoise(seed, h.X + middle + side * half, h.Z + k * 0.7 * h.ReachZ));
                }
                share *= 1 - TerrainFeatures.Smooth(RollersFrom, RollersTo, most);
                if (share < LeastShare) return 0;
            }

            if (s.Chutes && MeetsChute(seed, s, h, rows)) return 0;
            if (s.Drops && MeetsDrop(seed, s, h)) return 0;

            // Points no further apart than the narrowest of these is wide
            for (int k = -rows; k <= rows; k++)
            {
                double dz = 0.98 * h.ReachZ * k / rows, z = h.Z + dz;
                h.Row(dz, out double middle, out double half);
                int steps = Math.Max(1, (int)Math.Ceiling(half / 14));
                for (int i = -steps; i <= steps; i++)
                {
                    double x = h.X + middle + half * i / steps;
                    if (BigRideLayout.GroundKeep(seed, s, x, z) < LeastKeep) return 0;
                    if (StructureLayout.ReliefKeep(seed, s, x, z) < LeastKeep) return 0;
                }
            }
            return share;
        }

        // How much of its height a hill may keep for what the spurs and knolls do under its uphill side, where it climbs: the
        // two together climb no faster than a hill does on an even slope by more than Leeway
        private static double Gentle(int seed, TerrainFeatureSettings relief, Hill h)
        {
            const double steep = 0.577, step = 2;
            double most = 0;
            for (int k = -1; k <= 1; k++)
            {
                double dz = -steep * h.ReachZ;
                h.Row(dz, out double middle, out double half);
                double x = h.X + middle + 0.6 * k * half, z = h.Z + dz;
                most = Math.Max(most, (TerrainFeatures.Relief(seed, relief, x, z + step) - TerrainFeatures.Relief(seed, relief, x, z - step)) / (2 * step));
            }
            double own = Steepest * h.Height / h.Along, over = most - Leeway;
            return over <= 0 ? 1 : Math.Max(0, 1 - over / own);
        }

        private static double RollerNoise(int seed, double x, double z)
        {
            return TerrainFeatures.ValueNoise(seed, x / TerrainFeatures.RollerNoiseScale + 0.37, z / TerrainFeatures.RollerNoiseScale + 0.61, TerrainFeatures.SaltRoller);
        }

        private static bool MeetsChute(int seed, TerrainFeatureSettings s, Hill h, int rows)
        {
            const double keep = TerrainFeatures.ChuteHalfWidth + Clear;
            int first = TerrainFeatures.LaneOf(h.X - h.ReachX - 120), last = TerrainFeatures.LaneOf(h.X + h.ReachX + 120);
            for (int lane = first; lane <= last; lane++)
            {
                if (!TerrainFeatures.TryGetChute(seed, s, lane, out double jitter, out double phase)) continue;
                for (int k = -rows; k <= rows; k++)
                {
                    double dz = h.ReachZ * k / rows, z = h.Z + dz;
                    h.Row(dz, out double middle, out double half);
                    double off = Math.Abs(h.X + middle - TerrainFeatures.ChuteCentre(lane, z, jitter, phase));
                    if (off < half + keep && TerrainFeatures.ChutePresence(seed, s, lane, z) > 0.02) return true;
                }
            }
            return false;
        }

        // The ground of a drop or a cliff that has a shape of its own: its run-up, its table, the step and the landing's slope
        private static bool MeetsDrop(int seed, TerrainFeatureSettings s, Hill h)
        {
            int i0 = Floor((h.X - h.ReachX - Clear) / TerrainFeatures.DropCellX), i1 = Floor((h.X + h.ReachX + Clear) / TerrainFeatures.DropCellX);
            int j0 = Floor((h.Z - h.ReachZ - Clear) / TerrainFeatures.DropCellZ), j1 = Floor((h.Z + h.ReachZ + Clear) / TerrainFeatures.DropCellZ);
            for (int i = i0; i <= i1; i++)
            {
                for (int j = j0; j <= j1; j++)
                {
                    if (!TerrainFeatures.TryGetDrop(seed, s, i, j, out DropFeature d)) continue;
                    double above = d.LipZ - d.RunUp - d.Table - 16 - Clear - h.Z, below = d.LipZ + d.Landing + 16 + Clear - h.Z, side = d.Core + d.Shoulder + Clear;
                    if (below <= -h.ReachZ || above >= h.ReachZ) continue;

                    // The hill's outline over the rows it shares with the drop
                    double from = Math.Max(above, -h.ReachZ), to = Math.Min(below, h.ReachZ);
                    const int steps = 8;
                    for (int k = 0; k <= steps; k++)
                    {
                        h.Row(from + (to - from) * k / steps, out double middle, out double half);
                        if (Math.Abs(h.X + middle - d.LipX) < half + side) return true;
                    }
                }
            }
            return false;
        }

        // A part of a hash as a number from 0 up to 1, range (a power of two) values from bit shift on
        private static double Part(uint hash, int shift, int range) => ((hash >> shift) & (uint)(range - 1)) / (double)range;

        private static uint Mix(uint h, int n)
        {
            unchecked
            {
                h += (uint)n * 0x9E3779B9u;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                return h ^ (h >> 16);
            }
        }

        #endregion

        #region Kept

        // The hills are asked for at every point of the snow, so they are kept by tile: a tile holds the hills that reach it
        private const double Tile = 64;
        private const int TileBits = 5, CellBits = 6;      // 2 km of tiles and 2.8 km and more of cells before a place is used again

        private static readonly Hill[] None = new Hill[0];
        private static World[] _worlds = new World[0];
        private const int MostWorlds = 4;

        private static World WorldFor(int seed, TerrainFeatureSettings s)
        {
            LayoutKey key = LayoutKey.For(seed, s);
            World[] worlds = Volatile.Read(ref _worlds);
            for (int i = 0; i < worlds.Length; i++) if (worlds[i].Of.Equals(key)) return worlds[i];

            // The newest first; whoever else makes one at the same time only makes it twice
            var made = new World(key, seed, s);
            var next = new World[Math.Min(MostWorlds, worlds.Length + 1)];
            next[0] = made;
            for (int i = 1; i < next.Length; i++) next[i] = worlds[i - 1];
            Volatile.Write(ref _worlds, next);
            return made;
        }

        /// <summary>
        /// The hills of one seed and one set of settings. Each place in its tables holds the last tile or cell that was asked
        /// for there and is replaced whole, so any thread may ask at any time without a lock.
        /// </summary>
        private sealed class World
        {
            private sealed class TileHills
            {
                public int X, Z;
                public Hill[] Hills;
            }

            private sealed class CellHill
            {
                public int Column, Row;
                public Hill Hill;
            }

            public readonly LayoutKey Of;
            private readonly int _seed;
            private readonly TerrainFeatureSettings _settings, _relief;
            private readonly TileHills[] _tiles = new TileHills[1 << (2 * TileBits)];
            private readonly CellHill[] _medium = new CellHill[1 << (2 * CellBits - 2)], _small = new CellHill[1 << (2 * CellBits)];

            public World(LayoutKey key, int seed, TerrainFeatureSettings s)
            {
                Of = key;
                _seed = seed;
                _settings = s.Copy();
                _relief = s.Copy();
                _relief.Relief = true;
            }

            public Hill[] Near(double x, double z)
            {
                int tx = Floor(x / Tile), tz = Floor(z / Tile);
                int at = (tx & ((1 << TileBits) - 1)) | (tz & ((1 << TileBits) - 1)) << TileBits;
                TileHills tile = Volatile.Read(ref _tiles[at]);
                if (tile == null || tile.X != tx || tile.Z != tz)
                {
                    tile = new TileHills { X = tx, Z = tz, Hills = Gather(tx, tz) };
                    Volatile.Write(ref _tiles[at], tile);
                }
                return tile.Hills;
            }

            private Hill[] Gather(int tx, int tz)
            {
                List<Hill> found = null;
                double minX = tx * Tile, minZ = tz * Tile, maxX = minX + Tile, maxZ = minZ + Tile;
                for (int kind = 0; kind < 2; kind++)
                {
                    bool medium = kind == 0;
                    double cellX = medium ? MediumCellX : SmallCellX, cellZ = medium ? MediumCellZ : SmallCellZ;

                    // The furthest a hill can reach from its middle, whichever way it is turned
                    double reachX = (medium ? MediumMax : SmallMax) * WideMax, reachZ = (medium ? MediumMax : SmallMax) * LongestZ;
                    for (int row = Floor((minZ - reachZ) / cellZ); row <= Floor((maxZ + reachZ) / cellZ); row++)
                    {
                        for (int column = Floor((minX - reachX) / cellX) - 1; column <= Floor((maxX + reachX) / cellX); column++)
                        {
                            Hill h = HillOf(medium, column, row);
                            if (h == null || h.X + h.ReachX <= minX || h.X - h.ReachX >= maxX || h.Z + h.ReachZ <= minZ || h.Z - h.ReachZ >= maxZ) continue;
                            if (found == null) found = new List<Hill>(8);
                            found.Add(h);
                        }
                    }
                }
                return found == null ? None : found.ToArray();
            }

            public Hill HillOf(bool medium, int column, int row)
            {
                CellHill[] cells = medium ? _medium : _small;
                int bits = medium ? CellBits - 1 : CellBits, at = (column & ((1 << bits) - 1)) | (row & ((1 << bits) - 1)) << bits;
                CellHill cell = Volatile.Read(ref cells[at]);
                if (cell == null || cell.Column != column || cell.Row != row)
                {
                    cell = new CellHill { Column = column, Row = row, Hill = Place(_seed, _settings, _relief, medium, column, row) };
                    Volatile.Write(ref cells[at], cell);
                }
                return cell.Hill;
            }
        }

        // How far down the slope the most turned of the widest hills reaches, for each metre of its length: sqrt(1.7^2 sin^2 + cos^2) at MostTurn
        private const double LongestZ = 1.16;

        #endregion
    }
}
