using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// Adds the fires that burn in the back alleys, those whose middle is in the course rectangle
    /// [minX, maxX) x [minZ, maxZ), to output. X, Z and Cycle are what is read of each.
    /// </summary>
    public delegate void AlleyFireSource(int seed, double minX, double minZ, double maxX, double maxZ, List<TownItem> output);

    /// <summary>
    /// Who is where in Hollypine, planned round what TownLayout has built: strolling the sidewalks, sat on the
    /// benches without coins, talking on the terraces, minding the shop doors, waiting to cross at the cross
    /// streets, round the plaza's tree and snowmen, at the gate, and round the back alleys' fires. Nobody
    /// stands in a lane, on a ledge's line, over a row of coins or in anything solid. Pure functions of the seed
    /// and the place (course metres), so the same people are always in the same spots.
    /// </summary>
    public static class TownPeopleLayout
    {
        /// <summary>The town block's last salt: every roll of these people, told apart by their keys.</summary>
        public const int SaltPeople = 199;

        /// <summary>
        /// Where the alleys' fires are; null: there are none. Whoever plans the alleys sets it once
        /// (they are not known here), and the people come of their own accord.
        /// </summary>
        public static AlleyFireSource AlleyFires;

        /// <summary>The line people stroll along (m from the street's centre): clear of the benches and lamps on one side and 1.6 m from the ledge riders grind on the other.</summary>
        public const double StrollD = 9.85;

        /// <summary>The nearest anybody stands to a ledge's line or to a coin (m).</summary>
        public const double LineClear = 1.45, CoinClear = 1.5;

        /// <summary>Those at a fire stand this far from its middle.</summary>
        public const double FireRing = 1.5;

        // Chances, a place each
        private const double StrollChance = 0.75, SitChance = 0.45, PairChance = 0.2, KeeperChance = 0.25, CrossChance = 0.8, KidShare = 0.2;

        // How far a planned thing's people may be from its middle (m): what is asked for is planned with this much round it
        private const double Reach = 100;

        // Used one at a time, on the main thread
        private static readonly List<TownItem> _items = new List<TownItem>();
        private static readonly List<TownCoin> _coins = new List<TownCoin>();
        private static readonly List<TownItem> _fires = new List<TownItem>();

        /// <summary>Everybody whose spot is in the course rectangle [minX, maxX) x [minZ, maxZ), added to output; returns how many.</summary>
        public static int SpotsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<PersonSpot> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || maxZ <= CourseMap.HighCountryZ) return 0;
            int before = output.Count;
            for (int cycle = Math.Max(0, CourseMap.CycleOf(Math.Max(minZ, CourseMap.HighCountryZ))); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double start = TownLayout.TownStart(cycle);
                if (start + TownLayout.RoadEnd <= minZ || start >= maxZ) continue;
                var area = new Area { Seed = seed, MinX = minX, MinZ = minZ, MaxX = maxX, MaxZ = maxZ, Output = output };
                Plan(area, cycle, start);
            }
            _items.Clear();
            _coins.Clear();
            _fires.Clear();
            return output.Count - before;
        }

        private struct Area
        {
            public int Seed;
            public double MinX, MinZ, MaxX, MaxZ;
            public List<PersonSpot> Output;
        }

        private static void Plan(in Area area, int cycle, double start)
        {
            double x0 = area.MinX - 20, x1 = area.MaxX + 20, z0 = area.MinZ - 20, z1 = area.MaxZ + 20;
            _items.Clear();
            _coins.Clear();
            TownLayout.ItemsInRect(area.Seed, x0, z0, x1, z1, _items);
            TownLayout.CoinsInRect(area.Seed, x0, z0, x1, z1, _coins);

            for (int i = 0; i < _items.Count; i++)
            {
                TownItem item = _items[i];
                if (item.Cycle != cycle) continue;
                switch (item.Kind)
                {
                    case TownItemKind.BenchRow: Bench(area, item); break;
                    case TownItemKind.Shop: Shopkeeper(area, item); break;
                    case TownItemKind.Terrace: Terrace(area, item); break;
                    case TownItemKind.PlazaTree: Tree(area, item); break;
                    case TownItemKind.Snowman: Snowman(area, item); break;
                    case TownItemKind.WelcomeBoard: Welcome(area, item); break;
                }
            }

            int k0 = TownLayout.NearestStreet(area.Seed, cycle, area.MinX), k1 = TownLayout.NearestStreet(area.Seed, cycle, area.MaxX);
            for (int k = k0; k <= k1; k++)
            {
                double cx = TownLayout.StreetCentreX(area.Seed, cycle, k);
                for (int b = 0; b <= TownLayout.FullBlocks; b++)
                {
                    double b0 = start + TownLayout.FirstBlock + b * TownLayout.BlockPitch;
                    double b1 = b < TownLayout.FullBlocks ? b0 + TownLayout.BlockLength : start + TownLayout.LastBlockEnd;
                    if (b1 < area.MinZ - Reach || b0 > area.MaxZ + Reach) continue;
                    Strollers(area, cycle, k, b, cx, b0, b1);
                    Crossing(area, cycle, k, b, cx, b0 - TownLayout.CrossWidth);
                }
            }

            Fires(area, cycle);
        }

        #region Who is where

        // Two to a side of a block, each on their own stretch
        private static void Strollers(in Area area, int cycle, int k, int b, double cx, double b0, double b1)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                double half = (b1 - b0 - 6) * 0.5;
                for (int i = 0; i < 2; i++)
                {
                    int key = Key(area.Seed, cx + side * StrollD, b0, 1 + i);
                    if (Roll(area.Seed, key, 0) >= StrollChance) continue;
                    double length = Math.Min(half - 2, 18 + 22 * Roll(area.Seed, key, 1));
                    double from = b0 + 3 + i * half + (half - length) * Roll(area.Seed, key, 2);
                    double x = cx + side * StrollD;
                    var spot = new PersonSpot
                    {
                        X = x, Z = from, WalkToX = x, WalkToZ = from + length, Activity = PersonActivity.Walk, Key = key, Look = AnyLook(area.Seed, key),
                        RoomLeft = side > 0 ? 0.95f : 0.8f, RoomRight = side > 0 ? 0.8f : 0.95f
                    };
                    Add(area, spot);
                }
            }
        }

        // Somebody who crosses the street on the painted walk above block b, below the road across and in front of
        // the cars that wait there on their way up. The snow ramps start further out, and the signals' posts stand above it
        private static void Crossing(in Area area, int cycle, int k, int b, double cx, double top)
        {
            int key = Key(area.Seed, cx, top, 3);
            if (Roll(area.Seed, key, 0) >= CrossChance) return;
            double z = top + TownLayout.CrosswalkFrom + 0.8 + 0.7 * Roll(area.Seed, key, 1);
            int side = Roll(area.Seed, key, 2) < 0.5 ? -1 : 1;
            var spot = new PersonSpot
            {
                X = cx + side * StrollD, Z = z, WalkToX = cx - side * StrollD, WalkToZ = z, Yaw = Toward(-side, 0), Activity = PersonActivity.Cross,
                Key = key, Look = AnyLook(area.Seed, key), RoomLeft = 1.4f, RoomRight = 1.4f
            };
            Add(area, spot);
        }

        // One or two on a row, on benches of their own, watching the street; the rows with coins over them are the riders'
        private static void Bench(in Area area, in TownItem row)
        {
            for (int i = 0; i < _coins.Count; i++)
            {
                if (Math.Abs(_coins[i].X - row.X) < CoinClear && Math.Abs(_coins[i].Z - row.Z) < row.Length * 0.5 + CoinClear) return;
            }

            int key = Key(area.Seed, row.X, row.Z, 4);
            if (Roll(area.Seed, key, 0) >= SitChance) return;
            int first = (int)(Roll(area.Seed, key, 1) * TownLayout.BenchesPerRow);
            int sitters = Roll(area.Seed, key, 2) < 0.4 ? 2 : 1;

            // The backrest is on the wall's side, and in the plaza on the +x side
            int facing = row.Side != 0 ? -row.Side : -1;
            for (int i = 0; i < sitters; i++)
            {
                double z = row.Z - row.Length * 0.5 + first * (TownLayout.BenchLength + TownLayout.BenchGap) + TownLayout.BenchLength * 0.5;
                if (sitters == 2) z += i == 0 ? -0.55 : 0.55;
                int own = key + i;
                var spot = new PersonSpot
                {
                    X = row.X, Z = z, Yaw = Toward(facing, 0), Activity = PersonActivity.Sit, Key = own, Look = AnyLook(area.Seed, own),
                    SeatHeight = (float)TownLayout.BenchHeight
                };
                // Up and over the back, on to the sidewalk
                float room = row.Side != 0 ? (float)(10.6 - TownLayout.FurnitureD) : 1.8f;
                if (facing < 0) spot.RoomRight = room;
                else spot.RoomLeft = room;
                Add(area, spot);
            }
        }

        // At the door, a step to one side of it, looking out over the terrace
        private static void Shopkeeper(in Area area, in TownItem shop)
        {
            int key = Key(area.Seed, shop.X, shop.Z, 6);
            if (Roll(area.Seed, key, 0) >= KeeperChance) return;
            double front = shop.X - shop.Side * (TownLayout.ShopOuter - TownLayout.TerraceOuter) * 0.5;
            var spot = new PersonSpot
            {
                X = front - shop.Side * 0.75, Z = shop.Z + (Roll(area.Seed, key, 1) < 0.5 ? -1.5 : 1.5), Yaw = Toward(-shop.Side, 0),
                Activity = PersonActivity.Keeper, Key = key, Look = PersonLooks.Pick(PersonCast.Shopkeeper, Roll(area.Seed, key, 2)), Raised = true
            };
            if (shop.Side > 0) spot.RoomLeft = 0.8f;
            else spot.RoomRight = 0.8f;
            Add(area, spot);
        }

        // Two with something to talk about: either side of a table when there are tables, by the wall of the terrace otherwise
        private static void Terrace(in Area area, in TownItem terrace)
        {
            int key = Key(area.Seed, terrace.X, terrace.Z, 7);
            if (Roll(area.Seed, key, 0) >= PairChance) return;

            double x = terrace.X, z = terrace.Z + (Roll(area.Seed, key, 1) - 0.5) * (terrace.Length - 5), apart = 0.6;
            for (int i = 0; i < _items.Count; i++)
            {
                TownItem garden = _items[i];
                if (garden.Kind != TownItemKind.GardenSet || Math.Abs(garden.X - terrace.X) > 0.1 || Math.Abs(garden.Z - terrace.Z) > 0.1) continue;
                // The tables as TownArt lays them, under their parasols
                int tables = Math.Max(1, (int)(garden.Length / 5.0)), table = (int)(Roll(area.Seed, key, 1) * tables);
                z = garden.Z - garden.Length * 0.5 + (table + 0.5) * garden.Length / tables;
                apart = 0.95;
                break;
            }

            for (int i = 0; i < 2; i++)
            {
                int up = i == 0 ? -1 : 1, own = key + i;
                Add(area, new PersonSpot
                {
                    X = x, Z = z + up * apart, Yaw = Toward(0, -up), Activity = PersonActivity.Chat, Key = own, Look = AnyLook(area.Seed, own),
                    Raised = true, RoomLeft = 1.4f, RoomRight = 1.4f
                });
            }
        }

        // A ring round the plaza's tree, looking up at it, and two who walk past
        private static void Tree(in Area area, in TownItem tree)
        {
            const int places = 7;
            const double ring = TownLayout.PlazaTreeClear + 2.3;
            for (int i = 0; i < places; i++)
            {
                int key = Key(area.Seed, tree.X, tree.Z, 9 + i);
                if (Roll(area.Seed, key, 0) >= 0.75) continue;
                double a = (i + 0.5 * (Roll(area.Seed, key, 1) - 0.5)) * 2 * Math.PI / places, sx = Math.Sin(a), sz = Math.Cos(a);
                Add(area, new PersonSpot
                {
                    X = tree.X + ring * sx, Z = tree.Z + ring * sz, Yaw = Toward(-sx, -sz), Activity = i % 3 == 0 ? PersonActivity.Chat : PersonActivity.Stand,
                    Key = key, Look = AnyLook(area.Seed, key, 0.4), RoomLeft = sx > 0.3 ? 0.9f : 1.8f, RoomRight = sx < -0.3 ? 0.9f : 1.8f
                });
            }
            for (int side = -1; side <= 1; side += 2)
            {
                int key = Key(area.Seed, tree.X, tree.Z, 18 + side);
                double x = tree.X + side * 19;      // outside the snowmen and the children round them
                Add(area, new PersonSpot
                {
                    X = x, Z = tree.Z - 26, WalkToX = x, WalkToZ = tree.Z + 18, Activity = PersonActivity.Walk, Key = key, Look = AnyLook(area.Seed, key),
                    RoomLeft = 1.8f, RoomRight = 1.8f
                });
            }
        }

        // A child who has just finished one, or thinks they have
        private static void Snowman(in Area area, in TownItem man)
        {
            int key = Key(area.Seed, man.X, man.Z, 20);
            if (Roll(area.Seed, key, 0) >= 0.6) return;
            int side = Roll(area.Seed, key, 1) < 0.5 ? -1 : 1;
            Add(area, new PersonSpot
            {
                X = man.X + side * 1.5, Z = man.Z + 0.4, Yaw = Toward(-side, -0.25), Activity = PersonActivity.Stand, Key = key,
                Look = PersonLooks.Pick(PersonCast.Kid, Roll(area.Seed, key, 2)), RoomLeft = side > 0 ? 0f : 1.8f, RoomRight = side > 0 ? 1.8f : 0f
            });
        }

        // Somebody by each welcome board, facing up the hill: the first people a rider meets
        private static void Welcome(in Area area, in TownItem board)
        {
            int key = Key(area.Seed, board.X, board.Z, 21);
            bool right = board.Side > 0;
            Add(area, new PersonSpot
            {
                X = board.X + board.Side * 3.5, Z = board.Z - 1, Yaw = Toward(-0.35 * board.Side, -1), Activity = PersonActivity.Keeper, Key = key,
                Look = AnyLook(area.Seed, key), RoomLeft = right ? 0.6f : 1.8f, RoomRight = right ? 1.8f : 0.6f
            });
        }

        // Two or three round each fire, never on the alley's line of coins or in anything that stands there
        private static void Fires(in Area area, int cycle)
        {
            AlleyFireSource source = AlleyFires;
            if (source == null) return;

            _fires.Clear();
            source(area.Seed, area.MinX - 3, area.MinZ - 3, area.MaxX + 3, area.MaxZ + 3, _fires);
            for (int f = 0; f < _fires.Count; f++)
            {
                TownItem fire = _fires[f];
                if (fire.Cycle != cycle) continue;
                int key = Key(area.Seed, fire.X, fire.Z, 22), wanted = Roll(area.Seed, key, 0) < 0.45 ? 3 : 2;
                double turn = Roll(area.Seed, key, 1) * 2 * Math.PI;
                for (int i = 0; i < 6 && wanted > 0; i++)
                {
                    double a = turn + i * 2 * Math.PI / 6 * (i % 2 == 0 ? 1 : -1), sx = Math.Sin(a), sz = Math.Cos(a);
                    double x = fire.X + FireRing * sx, z = fire.Z + FireRing * sz;
                    // Their back to a wall, but not in it; the fire itself keeps the snow about its foot
                    if (!TownLayout.IsOpenGround(area.Seed, x, z) || !TownLayout.IsOpenGround(area.Seed, x + (sx < 0 ? -0.4 : 0.4), z) || !OffLanesAndCoins(area.Seed, x, z)) continue;
                    int own = key + 1 + i;
                    Add(area, new PersonSpot
                    {
                        X = x, Z = z, Yaw = Toward(-sx, -sz), Activity = PersonActivity.Fire, Key = own, Look = AnyLook(area.Seed, own, 0),
                        RoomLeft = sx < 0.2 ? Room(area.Seed, x, z, -1) : 0f, RoomRight = sx > -0.2 ? Room(area.Seed, x, z, 1) : 0f
                    });
                    wanted--;
                }
            }
        }

        #endregion

        #region Clear ground

        /// <summary>Snow anybody may stand on: open ground (TownLayout.IsOpenGround), out of the lanes, no coin near.</summary>
        private static bool Clear(int seed, double x, double z)
        {
            if (!TownLayout.IsOpenGround(seed, x, z) || !TownLayout.IsOpenGround(seed, x - 0.4, z) || !TownLayout.IsOpenGround(seed, x + 0.4, z)) return false;
            return OffLanesAndCoins(seed, x, z);
        }

        private static bool OffLanesAndCoins(int seed, double x, double z)
        {
            if (TownLayout.InTrafficLane(seed, x, z, 1)) return false;
            for (int i = 0; i < _coins.Count; i++)
            {
                double dx = _coins[i].X - x, dz = _coins[i].Z - z;
                if (dx * dx + dz * dz < CoinClear * CoinClear) return false;
            }
            return true;
        }

        private static float Room(int seed, double x, double z, int way)
        {
            float room = 0f;
            while (room < PersonRules.HopMost && TownLayout.IsOpenGround(seed, x + way * (room + 0.7), z)) room += 0.3f;
            return Math.Min(room, PersonRules.HopMost);
        }

        private static void Add(in Area area, PersonSpot spot)
        {
            if (spot.X < area.MinX || spot.X >= area.MaxX || spot.Z < area.MinZ || spot.Z >= area.MaxZ) return;
            // The street's and the terraces' places are clear by their lines; what stands on open snow is looked at
            if (!spot.Raised && spot.Activity != PersonActivity.Sit && spot.Activity != PersonActivity.Fire && !Clear(area.Seed, spot.X, spot.Z)) return;
            spot.Cast = PersonLooks.Get(spot.Look).Cast;
            area.Output.Add(spot);
        }

        #endregion

        private static int AnyLook(int seed, int key, double kids = KidShare)
        {
            PersonCast cast = Roll(seed, key, 30) < kids ? PersonCast.Kid : PersonCast.Town;
            return PersonLooks.Pick(cast, Roll(seed, key, 31));
        }

        // A place's own number: the same however it is asked for
        private static int Key(int seed, double x, double z, int what)
        {
            return unchecked((int)(TerrainFeatures.U01(seed, (int)Math.Floor(x * 4), (int)Math.Floor(z * 4), SaltPeople) * 1073741824) * 32 + what * 4);
        }

        private static double Roll(int seed, int key, int what)
        {
            return TerrainFeatures.U01(seed, key, what, SaltPeople);
        }

        private static float Toward(double x, double z)
        {
            return (float)Math.Atan2(x, z);
        }
    }
}
