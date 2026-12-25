using System;
using System.Collections.Generic;
using Shredsquatch.Npc;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One lane's light show, laid out once: a drive that winds down its middle, a gate at the top of it, a tunnel of light, the
    /// hedge animals, an avenue of candy canes, a second tunnel, and from half way down Santa's North Pole. What stands
    /// where along the drive is the same in every lane; which hedge has which place, on which side the houses are
    /// and how the drive winds are the lane's own.
    /// </summary>
    public static partial class LightShowLayout
    {
        // ---- The drive ---------------------------------------------------------------------------

        /// <summary>Half the width of the drive that is always free, and of the packed snow (m).</summary>
        public const double DriveHalf = 7;

        /// <summary>The drive winds within this of its lane's middle (m).</summary>
        public const double DriveSway = 14.5;

        private const double WindLong = 420, WindShort = 190, SwayLong = 12, SwayShort = 2.5;

        /// <summary>The drive's bulbs stand this far from its middle, this far apart (m).</summary>
        public const double EdgeAt = 7.7, EdgeEvery = 8;

        // ---- Down the drive (metres into the section) --------------------------------------------

        public const double GateV = 44, FirstTunnelV = 72, AvenueV = 262, SnowflakeV = 336, SecondTunnelV = 472, PoleV = 536, WorkshopV = 648,
            StripedPoleV = 706, SleighV = 752, TreeV = 822, LastTunnelV = 886, LastArchV = 958;

        /// <summary>Nothing of the show stands below this (m): the last SignRoom metres are the next section's signs'.</summary>
        public const double LastV = CourseMap.LightShowLength - SignRoom;

        // The hedge animals' places: down the front half, and two for the end
        private static readonly double[] HedgeAt = { 124, 154, 184, 214, 244, 362, 392, 422, 452, 912, 936 };

        private static readonly LightShowKind[] Deck =
        {
            LightShowKind.Reindeer, LightShowKind.Bear, LightShowKind.Train, LightShowKind.Snowman, LightShowKind.Moose,
            LightShowKind.Gifts, LightShowKind.Yeti, LightShowKind.Penguins, LightShowKind.Mug
        };

        // ---- Salts (600-639 are the light show's) -------------------------------------------------

        public const int SaltWind = 600, SaltDeck = 601, SaltSide = 602, SaltHedge = 603, SaltTree = 604, SaltTreeSize = 605, SaltTreeLook = 606,
            SaltPeople = 607, SaltLook = 608, SaltKey = 609, SaltGift = 610, SaltCoin = 611, SaltTunnel = 612, SaltVisitor = 613, SaltAttraction = 614, SaltFiller = 615, SaltFillerLook = 616, SaltFar = 617;

        /// <summary>How far the drive's middle is from its lane's middle v metres into the show (m), and how it turns: metres across for a metre down.</summary>
        public static double DriveU(int seed, int cycle, int lane, double v) => DriveU(seed, cycle, lane, v, out _);

        private static double DriveU(int seed, int cycle, int lane, double v, out double slope)
        {
            int key = cycle * 2;
            double a = 2 * Math.PI * (v / WindLong + TerrainFeatures.U01(seed, lane, key, SaltWind));
            double b = 2 * Math.PI * (v / WindShort + TerrainFeatures.U01(seed, lane, key + 1, SaltWind));
            slope = SwayLong * 2 * Math.PI / WindLong * Math.Cos(a) + SwayShort * 2 * Math.PI / WindShort * Math.Cos(b);
            return SwayLong * Math.Sin(a) + SwayShort * Math.Sin(b);
        }

        /// <summary>The course x of the drive's middle in x's lane at course z; x itself outside the section.</summary>
        public static double DriveX(int seed, double x, double z)
        {
            return TryGetPlace(x, z, out int cycle, out int lane, out _, out double v) ? LaneX(lane) + DriveU(seed, cycle, lane, v) : x;
        }

        #region Plans

        // The shows asked for last: a chunk's edge runs down the middle between two lanes, and a rider looks at one
        private static readonly Plan[] _plans = new Plan[6];
        private static int _nextPlan;
        private static readonly List<Plan> _found = new List<Plan>();

        private static Plan PlanAt(int seed, int cycle, int lane)
        {
            for (int i = 0; i < _plans.Length; i++)
            {
                Plan known = _plans[i];
                if (known != null && known.Seed == seed && known.Cycle == cycle && known.Lane == lane) return known;
            }
            var plan = new Plan(seed, cycle, lane);
            _plans[_nextPlan] = plan;
            _nextPlan = (_nextPlan + 1) % _plans.Length;
            return plan;
        }

        // The plans of every show the rectangle reaches, into _found. False for none
        private static bool Plans(int seed, double minX, double minZ, double maxX, double maxZ)
        {
            _found.Clear();
            if (!(maxX > minX) || !(maxZ > minZ) || !Reaches(minZ, maxZ)) return false;
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double top = CourseMap.SectionStart(CourseSection.LightShow, cycle);
                if (minZ >= top + CourseMap.LightShowLength || maxZ <= top) continue;
                for (int lane = LaneOf(minX); lane <= LaneOf(maxX); lane++) _found.Add(PlanAt(seed, cycle, lane));
            }
            return _found.Count > 0;
        }

        private static bool In(double x, double z, double minX, double minZ, double maxX, double maxZ) => x >= minX && x < maxX && z >= minZ && z < maxZ;

        /// <summary>One lane's show. Never changed once it is made.</summary>
        private sealed partial class Plan
        {
            public readonly int Seed, Cycle, Lane;
            public readonly List<LightShowItem> Items = new List<LightShowItem>();
            public readonly List<LightShowSolid> Solids = new List<LightShowSolid>();
            public readonly List<PersonSpot> People = new List<PersonSpot>();
            /// <summary>One to a person: leave them out on a phone.</summary>
            public readonly List<bool> PersonExtra = new List<bool>();
            public readonly List<TerrainFeatures.TrailCoin> Coins = new List<TerrainFeatures.TrailCoin>();

            public LightShowItem Tree { get; private set; }

            private readonly double _top, _middle;

            public Plan(int seed, int cycle, int lane)
            {
                Seed = seed;
                Cycle = cycle;
                Lane = lane;
                _top = CourseMap.SectionStart(CourseSection.LightShow, cycle);
                _middle = LaneX(lane);
                Drive();
                Hedges();
                NorthPole();
                Attractions();
                Trees();
                Fillers();
                TrailOfCoins();
            }

            private double Roll(int index, int salt) => TerrainFeatures.U01(Seed, Lane * 64 + index, Cycle, salt);

            #region Placing

            // A place off metres to the right of the drive's middle at v, and the way the drive runs there
            private void At(double v, double off, out double x, out double z, out double yaw)
            {
                double u = DriveU(Seed, Cycle, Lane, v, out double slope);
                yaw = Math.Atan(slope);
                x = _middle + u + off * Math.Cos(yaw);
                z = _top + v - off * Math.Sin(yaw);
            }

            // turned: from the way the drive runs, toward its right
            private LightShowItem Put(LightShowKind kind, double v, double off, double turned = 0, float size = 1f, int variant = 0, int turn = 0, bool extra = false)
            {
                At(v, off, out double x, out double z, out double yaw);
                var item = new LightShowItem { Kind = kind, X = x, Z = z, Yaw = yaw + turned, Size = size, Variant = variant, Turn = turn & 7, Extra = extra };
                Items.Add(item);
                return item;
            }

            // Something solid at a place of the item's own space
            private void Solid(in LightShowItem on, double x, double z, float halfWide, float halfLong, float high, bool round = false)
            {
                double sin = Math.Sin(on.Yaw), cos = Math.Cos(on.Yaw);
                Solids.Add(new LightShowSolid
                {
                    X = on.X + on.Size * (cos * x + sin * z), Z = on.Z + on.Size * (cos * z - sin * x), Yaw = on.Yaw,
                    HalfWide = halfWide * on.Size, HalfLong = halfLong * on.Size, High = high * on.Size, Round = round
                });
            }

            // Somebody at a place off the drive who looks toward another
            private void Person(double v, double off, double towardV, double towardOff, PersonActivity activity, int look, bool extra = false)
            {
                At(v, off, out double x, out double z, out _);
                At(towardV, towardOff, out double tx, out double tz, out _);
                int n = People.Count;
                People.Add(new PersonSpot
                {
                    X = x, Z = z, Yaw = (float)Math.Atan2(tx - x, tz - z), Activity = activity, WalkToX = x, WalkToZ = z, Look = look, Cast = PersonLooks.Get(look).Cast,
                    Show = true, Key = (int)(TerrainFeatures.Hash(Seed, Lane * 64 + n, Cycle, SaltKey) >> 1), RoomLeft = 1.2f, RoomRight = 1.2f
                });
                PersonExtra.Add(extra);
            }

            private int Visitor(int index) => PersonLooks.Pick(PersonCast.Town, Roll(index, SaltLook));
            private int Child(int index) => PersonLooks.Pick(PersonCast.Kid, Roll(index, SaltLook));
            private int Elf(int index) => PersonLooks.PickElf(Roll(index, SaltLook));

            #endregion

            #region The front half

            private void Drive()
            {
                // Two lines of bulbs gather whoever comes down the lane to the gate, the light running that way
                const int gather = 13;
                for (int i = 0; i < gather; i++)
                {
                    double t = i / (double)gather;
                    foreach (int s in new[] { -1, 1 }) Put(LightShowKind.EdgeBulb, 8 + (GateV - 13) * t, s * (82 + (EdgeAt + 2 - 82) * t), 0, 1.3f, i, -i, (i & 1) == 1);
                }
                foreach (int s in new[] { -1, 1 })
                {
                    Put(LightShowKind.Arrow, 16, s * 52, s > 0 ? Math.PI : 0, 1.2f, turn: 2);
                    // The one on the right would show its back: it is turned round by its look
                    Put(LightShowKind.Arrow, 27, s * 28, s > 0 ? Math.PI : 0, 1.2f);
                }

                LightShowItem gate = Put(LightShowKind.Gate, GateV, 0);
                foreach (int s in new[] { -1, 1 })
                {
                    Solid(gate, s * 11.8, 0, 1.85f, 1.65f, 4.4f);
                    // The queue, and an elf who sells the tickets
                    Person(GateV - 1.2, s * 14.6, GateV - 14, 0, PersonActivity.Keeper, Elf(s + 1), s > 0);
                    if (Roll(s + 1, SaltPeople) < 0.7) Person(GateV - 3.4, s * 11.9, GateV, s * 11.8, PersonActivity.Queue, Visitor(s + 1));
                    if (Roll(s + 1, SaltPeople) < 0.5) Person(GateV - 4.8, s * 12.3, GateV, s * 11.8, PersonActivity.Queue, Child(s + 1), true);
                }

                // Its edges, all the way down
                int edge = 0;
                for (double v = GateV + 6; v < LastV - 6; v += EdgeEvery, edge++)
                {
                    foreach (int s in new[] { -1, 1 }) Put(LightShowKind.EdgeBulb, v, s * EdgeAt, 0, 1f, edge, -edge, (edge & 1) == 1);
                }

                // Rainbow first, ice before the North Pole, and one more to go home through
                int first = (int)(Roll(0, SaltTunnel) * 6);
                Tunnel(FirstTunnelV, 11, i => (first + i) % 6);
                Tunnel(SecondTunnelV, 10, i => 6);
                Tunnel(LastTunnelV, 6, i => i % 2 == 0 ? 0 : 3);

                for (int i = 0; i < 7; i++)
                {
                    foreach (int s in new[] { -1, 1 }) Put(LightShowKind.CandyCane, AvenueV + i * 9, s * 9.8, 0, 1f, s > 0 ? 1 : 0, -i, (i & 1) == 1);
                }
                Put(LightShowKind.SnowflakeArch, SnowflakeV, 0);
                foreach (double v in new[] { 109.0, 346 }) Put(LightShowKind.Icicles, v, Roll((int)v, SaltSide) < 0.5 ? -11 : 11, 0, 1f, extra: true);
            }

            private void Tunnel(double from, int hoops, Func<int, int> look)
            {
                for (int i = 0; i < hoops; i++) Put(LightShowKind.Hoop, from + i * 3, 0, 0, 1f, look(i), -i);
            }

            private void Hedges()
            {
                // The nine of them dealt out: every lane has them all, each in an order of its own
                var deck = (LightShowKind[])Deck.Clone();
                for (int i = deck.Length - 1; i > 0; i--)
                {
                    int j = (int)(Roll(i, SaltDeck) * (i + 1));
                    (deck[i], deck[j]) = (deck[j], deck[i]);
                }

                int first = Roll(0, SaltSide) < 0.5 ? 1 : -1;
                for (int i = 0; i < HedgeAt.Length; i++)
                {
                    int side = (i & 1) == 0 ? first : -first;
                    LightShowKind kind = deck[i % deck.Length];
                    // Two of them say goodbye: not the train, which is as much to draw as two others and stands by the giant tree there
                    if (i >= deck.Length && kind == LightShowKind.Train) kind = deck[4];
                    double off = Beside(kind) + 3 * Roll(i, SaltHedge);
                    Put(kind, HedgeAt[i], side * off, Facing(kind, side), 1.1f, (int)(Roll(i + 16, SaltHedge) * 5), extra: i % 4 == 3);

                    // Across from every other one a snowflake on its foot
                    if (i % 2 == 0) Put(LightShowKind.Snowflake, HedgeAt[i] + 2, -side * (15 + 4 * Roll(i + 32, SaltHedge)), 0, 0.95f, i, extra: true);

                    // A family that has got out to look
                    if (Roll(i, SaltVisitor) < 0.6)
                    {
                        double at = side * (EdgeAt + 1.6);
                        Person(HedgeAt[i] - 4.5, at, HedgeAt[i], side * off, PersonActivity.Stand, Visitor(i + 4), i % 3 == 0);
                        Person(HedgeAt[i] - 5.6, at + side * 0.7, HedgeAt[i], side * off, PersonActivity.Stand, Child(i + 4), i % 3 == 0);
                    }
                }
            }

            // How far from the drive's middle a hedge stands: clear of the drive's bulbs however it is turned
            private static double Beside(LightShowKind kind)
            {
                switch (kind)
                {
                    case LightShowKind.Train: return 14.5;
                    case LightShowKind.Reindeer:
                    case LightShowKind.Moose:
                    case LightShowKind.Yeti: return 14.2;
                    default: return 13.4;
                }
            }

            // Those with a face look up the hill at the one who comes, those with a side to show turn it to them
            private static double Facing(LightShowKind kind, int side)
            {
                switch (kind)
                {
                    case LightShowKind.Train: return Math.PI + side * 0.45;
                    case LightShowKind.Reindeer:
                    case LightShowKind.Moose: return Math.PI + side * 1.05;
                    case LightShowKind.Yeti: return Math.PI + side * 0.8;
                    default: return Math.PI + side * 0.35;
                }
            }

            #endregion

            #region The North Pole

            private void NorthPole()
            {
                Put(LightShowKind.PoleArch, PoleV, 0);
                Soldiers(PoleV + 5, 0);

                // The workshop on one side with everything that belongs to it, the stable and the sleigh on the other
                int shop = Roll(1, SaltSide) < 0.5 ? 1 : -1;
                Put(LightShowKind.Mailbox, PoleV + 32, shop * 12, Math.PI + shop * 0.5, 1f);
                Person(PoleV + 30.5, shop * 10, PoleV + 32, shop * 12, PersonActivity.Stand, Child(16));
                Person(PoleV + 29.6, shop * 11.4, PoleV + 32, shop * 12, PersonActivity.Stand, Visitor(16));
                LightShowItem stable = Put(LightShowKind.Stable, 606, -shop * 17.5, Math.PI - shop * 0.55, 1f);
                Solid(stable, 0, 0, 4.7f, 2.4f, 4f);
                Person(599.5, -shop * 12.5, 588, 0, PersonActivity.Stand, Elf(17));
                Fence(566, -shop);
                Fence(574, -shop);

                // The front up the hill; the belt comes out on the far side from the drive on the left, and toward it on the right
                double door = shop > 0 ? 34 : -30;
                LightShowItem house = Put(LightShowKind.Workshop, WorkshopV, door, Math.PI, 1f);
                Solid(house, 0, 0, 11.5f, 6f, 11f);
                Solid(house, 16.2, 3.9, 5.6f, 1.6f, 3.4f);
                Person(WorkshopV - 9.5, door - 3.4, WorkshopV - 8, door, PersonActivity.Stand, Elf(18));
                Person(WorkshopV - 9.5, door + 3.2, WorkshopV - 20, 0, PersonActivity.Keeper, Elf(19), true);
                Pile(WorkshopV - 16, shop * 13, 0);
                Person(WorkshopV - 18.8, shop * 10.6, WorkshopV - 16, shop * 13, PersonActivity.Stand, Elf(20));
                Soldiers(SleighV + 28, 1);

                LightShowItem pole = Put(LightShowKind.StripedPole, StripedPoleV, -shop * 12.5);
                Solid(pole, 0, 0, 0.72f, 0.72f, 15f, true);
                Fence(StripedPoleV - 11, shop);
                Fence(StripedPoleV - 3, shop);
                Pile(StripedPoleV + 6, shop * 12.7, 1);
                Person(StripedPoleV + 3.2, shop * 10.4, StripedPoleV + 6, shop * 12.7, PersonActivity.Chat, Elf(21));
                Person(StripedPoleV + 2.6, shop * 11.7, StripedPoleV + 6, shop * 12.7, PersonActivity.Chat, Elf(22), true);

                // The old sleigh, its team toward the drive and up the hill, for pictures. Santa is out with the new one (SleighLayout): an
                // elf has the bench, sees everybody come, and waves
                double turned = Math.PI + shop * 0.62;
                LightShowItem sleigh = Put(LightShowKind.Sleigh, SleighV, -shop * 18, -turned, 1f);
                Solid(sleigh, 0, 0, 1.15f, 2.5f, 2.4f);
                Solid(sleigh, 0, 6.1, 1.35f, 2.6f, 2f);
                OnTheBench(sleigh, Elf(26));
                Pile(SleighV + 8, -shop * 12.7, 2);
                Person(SleighV + 5.2, -shop * 10.6, SleighV + 8, -shop * 12.7, PersonActivity.Stand, Elf(23));

                // The tree every lane is steered by, gifts all round it
                LightShowItem tree = Put(LightShowKind.GiantTree, TreeV, shop * 21, 0, 1f);
                Tree = tree;
                Solid(tree, 0, 0, 1f, 1f, 7f, true);
                Pile(TreeV - 7, shop * 13.5, 3);
                Person(TreeV - 8.8, shop * 11.6, TreeV, shop * 21, PersonActivity.Chat, Visitor(24));
                Person(TreeV - 8.2, shop * 10.3, TreeV, shop * 21, PersonActivity.Chat, Child(24));
                Person(TreeV - 5.2, shop * 11.8, TreeV - 7, shop * 13.5, PersonActivity.Stand, Elf(25));
                Soldiers(LastArchV, 2);

                Put(LightShowKind.LastArch, LastArchV, 0);
            }

            private void Soldiers(double v, int first)
            {
                foreach (int s in new[] { -1, 1 }) Put(LightShowKind.Nutcracker, v, s * 13, Math.PI + s * 0.35, 1f, first + (s > 0 ? 1 : 0), extra: first == 1);
            }

            private void Pile(double v, double off, int look) => Put(LightShowKind.GiftPile, v, off, Roll(look, SaltGift) * 6, 1f, look + (int)(Roll(look + 8, SaltGift) * 4), extra: look == 1);

            private void Fence(double v, int side) => Put(LightShowKind.CaneFence, v, side * 9.6, extra: true);

            // They stand on the bench, over the team's heads, where all the drive can see them. Not Raised, which would wait for a deck one can ride on
            private void OnTheBench(in LightShowItem sleigh, int look)
            {
                const double ahead = 0.1;
                double sin = Math.Sin(sleigh.Yaw), cos = Math.Cos(sleigh.Yaw);
                People.Add(new PersonSpot
                {
                    X = sleigh.X + ahead * sin, Z = sleigh.Z + ahead * cos, Yaw = (float)sleigh.Yaw, Activity = PersonActivity.Keeper, WalkToX = sleigh.X + ahead * sin, WalkToZ = sleigh.Z + ahead * cos,
                    Look = look, Cast = PersonLooks.Get(look).Cast, Show = true, Key = (int)(TerrainFeatures.Hash(Seed, Lane * 64 + 63, Cycle, SaltKey) >> 1), Lift = SleighSeat
                });
                PersonExtra.Add(false);
            }

            #endregion

            // Firs in lights on both sides, out to where the next lane's begin, wherever nothing else stands
            private void Trees()
            {
                int built = Items.Count;
                int n = 0;
                for (double v = 58; v < LastV - 8; v += 34, n++)
                {
                    foreach (int s in new[] { -1, 1 })
                    {
                        int key = n * 2 + (s > 0 ? 1 : 0);
                        // By turns near the drive and far out
                        double r = TerrainFeatures.U01(Seed, Lane * 128 + key, Cycle, SaltTree);
                        double off = ((n + (s > 0 ? 1 : 0)) & 1) == 0 ? 21 + 15 * r : 48 + 48 * r;
                        float size = (float)(0.8 + 0.65 * TerrainFeatures.U01(Seed, Lane * 128 + key, Cycle, SaltTreeSize));
                        At(v, s * off, out double x, out double z, out _);
                        // The North Pole is full enough without the ones beside its drive
                        if (off < 40 && v > PoleV - 20 && v < TreeV + 20 || Taken(x, z, 2.4 * size + 1.5, built)) continue;
                        int look = (int)(TerrainFeatures.U01(Seed, Lane * 128 + key, Cycle, SaltTreeLook) * 6);
                        // Every other one is left out on a phone, its trunk with it: solids are only laid for what is drawn
                        LightShowItem tree = Put(LightShowKind.WoundTree, v, s * off, 0, size, look, key, (n & 1) == 1);
                        Solid(tree, 0, 0, 0.27f, 0.27f, 3f, true);
                        TreeSolids[Solids.Count - 1] = tree.Extra;
                    }
                }
            }

            /// <summary>The solids that belong to a tree, and whether that tree is an extra one.</summary>
            public readonly Dictionary<int, bool> TreeSolids = new Dictionary<int, bool>();

            private bool Taken(double x, double z, double room, int items)
            {
                for (int i = 0; i < items; i++)
                {
                    LightShowItem o = Items[i];
                    if (o.Kind == LightShowKind.EdgeBulb) continue;
                    LightShowItem.Footprint(o.Kind, out float wide, out float deep, out _);
                    var box = new LightShowSolid { X = o.X, Z = o.Z, Yaw = o.Yaw, HalfWide = wide * o.Size, HalfLong = deep * o.Size };
                    if (box.Distance(x, z) < room) return true;
                }
                return false;
            }

            private void TrailOfCoins()
            {
                // Eight at a time down the drive, straight down the hill from one to the next and from side to side of the
                // middle: through every tunnel and by every bend
                foreach (double from in new[] { 58.0, 146, 262, 372, 466, 560, 668, 770, 872 })
                {
                    double phase = Roll((int)(from / 8) % 64, SaltCoin);
                    for (int i = 0; i < TerrainFeatures.CoinTrailLength; i++)
                    {
                        double v = from + i * TerrainFeatures.CoinTrailSpacing, off = 2.4 * Math.Sin(2 * Math.PI * (i / 8.0 + phase));
                        Coins.Add(new TerrainFeatures.TrailCoin { X = _middle + DriveU(Seed, Cycle, Lane, v) + off, Z = _top + v });
                    }
                }
            }
        }

        /// <summary>The seat of the standing sleigh, on which an elf stands, over the snow (m).</summary>
        public const float SleighSeat = 1.65f;

        #endregion
    }
}
