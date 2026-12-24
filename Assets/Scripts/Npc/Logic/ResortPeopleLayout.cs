using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// Who is where in the mountain resort, planned round what ResortLayout has built: strolling the pavements
    /// between the two rows of folding signs, minding the shop doors, crossing at the lights, round the fires, and up
    /// to their shoulders in the hot springs. Nobody stands in a lane or in anything solid. Pure in the
    /// seed and the place (course metres), so the same people are always in the same spots.
    /// </summary>
    public static class ResortPeopleLayout
    {
        /// <summary>Every roll of these people, told apart by their keys.</summary>
        public const int SaltResortPeople = 575;

        /// <summary>The line people stroll along (m from the street's middle): clear of a folding sign in either row.</summary>
        public const double StrollD = 11.2;

        /// <summary>Those at a fire stand this far from its middle (m), and a bather this far from the edge of the water.</summary>
        public const double FireRing = 2.1, BathEdge = 0.75;

        /// <summary>Places in a hot spring: a pair in each of its lower steps, one by each side.</summary>
        public const int BathersPerSpring = (HotSpringLayout.Steps - 1) * 2;

        // Chances, a place each
        private const double StrollChance = 0.8, KeeperChance = 0.5, CrossChance = 0.85, PairChance = 0.6, FireChance = 0.6, BathChance = 0.62, KidShare = 0.18;

        // Used one at a time, on the main thread
        private static readonly List<ResortItem> _items = new List<ResortItem>();

        private struct Area
        {
            public int Seed;
            public double MinX, MinZ, MaxX, MaxZ;
            public bool Light;
            public List<PersonSpot> Output;
        }

        /// <summary>
        /// Everybody whose spot is in the course rectangle [minX, maxX) x [minZ, maxZ), added to output; light: about
        /// half of them, the same ones.
        /// </summary>
        public static void SpotsInRect(int seed, double minX, double minZ, double maxX, double maxZ, bool light, List<PersonSpot> output)
        {
            if (output == null || !(maxX > minX) || !(maxZ > minZ) || !ResortLayout.Reaches(minZ, maxZ)) return;
            var area = new Area { Seed = seed, MinX = minX, MinZ = minZ, MaxX = maxX, MaxZ = maxZ, Light = light, Output = output };
            const double long_ = ResortLayout.BlockPitch;
            _items.Clear();
            ResortLayout.ItemsInRect(seed, minX - 20, minZ - long_, maxX + 20, maxZ + long_, _items);
            for (int i = 0; i < _items.Count; i++)
            {
                ResortItem o = _items[i];
                switch (o.Kind)
                {
                    case ResortItemKind.Street:
                        Strollers(area, o);
                        Crossing(area, o);
                        break;
                    case ResortItemKind.Apartments: Keepers(area, o, ResortLayout.WingSteps, 2); break;
                    case ResortItemKind.Chalet: Keepers(area, o, ResortLayout.ChaletShops, 1); break;
                    case ResortItemKind.Tree: if (o.Block >= 0) Pair(area, o); break;
                    case ResortItemKind.FirePit: Fire(area, o); break;
                    case ResortItemKind.Pool: Bathers(area, o); break;
                    case ResortItemKind.Gate: Welcome(area, o); break;
                }
            }
            _items.Clear();
        }

        // Two to a side of a block, each on their own stretch
        private static void Strollers(in Area area, in ResortItem street)
        {
            double top = street.MinZ + ResortLayout.CrossWidth, half = ResortLayout.BlockLength * 0.5 - 3;
            for (int side = -1; side <= 1; side += 2)
            {
                double x = street.X + side * StrollD;
                for (int i = 0; i < 2; i++)
                {
                    int key = Key(area.Seed, x, top, 1 + i);
                    if (Roll(area.Seed, key, 0) >= StrollChance) continue;
                    double length = 20 + 25 * Roll(area.Seed, key, 1), from = top + 3 + i * half + (half - length) * Roll(area.Seed, key, 2);
                    Add(area, new PersonSpot
                    {
                        X = x, Z = from, WalkToX = x, WalkToZ = from + length, Activity = PersonActivity.Walk, Key = key, Look = AnyLook(area.Seed, key),
                        RoomLeft = 0.8f, RoomRight = 0.8f
                    });
                }
            }
        }

        // One each way on the walk painted across the boulevard, below the road across
        private static void Crossing(in Area area, in ResortItem street)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int key = Key(area.Seed, street.X + side, street.MinZ, 4 + side);
                if (Roll(area.Seed, key, 0) >= CrossChance) continue;
                double z = street.MinZ + (ResortLayout.CrosswalkFrom + ResortLayout.CrosswalkTo) * 0.5 + side * 0.5;
                Add(area, new PersonSpot
                {
                    X = street.X + side * StrollD, Z = z, WalkToX = street.X - side * StrollD, WalkToZ = z, Yaw = Toward(-side, 0), Activity = PersonActivity.Cross,
                    Key = key, Look = AnyLook(area.Seed, key), RoomLeft = 1.2f, RoomRight = 1.2f
                });
            }
        }

        // By the door of a shop with a name, looking out over the pavement
        private static void Keepers(in Area area, in ResortItem house, int steps, int every)
        {
            double front = house.X - house.Side * house.Width * 0.5, step = house.Length / steps;
            for (int i = 0; i < steps; i += every)
            {
                double z = house.MinZ + (i + 0.5) * step;
                int key = Key(area.Seed, front, z, 6);
                if (Roll(area.Seed, key, 0) >= KeeperChance) continue;
                bool right = house.Side > 0;
                Add(area, new PersonSpot
                {
                    X = front - house.Side * 0.7, Z = z + (Roll(area.Seed, key, 1) < 0.5 ? -1.5 : 1.5), Yaw = Toward(-house.Side, 0), Activity = PersonActivity.Keeper,
                    Key = key, Look = PersonLooks.Pick(PersonCast.Shopkeeper, Roll(area.Seed, key, 2)), RoomLeft = right ? 0.8f : 0f, RoomRight = right ? 0f : 0.8f
                });
            }
        }

        // Two with something to talk about under the lit tree between two houses
        private static void Pair(in Area area, in ResortItem tree)
        {
            int key = Key(area.Seed, tree.X, tree.Z, 7);
            if (Roll(area.Seed, key, 0) >= PairChance) return;
            for (int i = 0; i < 2; i++)
            {
                int up = i == 0 ? -1 : 1, own = key + i;
                Add(area, new PersonSpot
                {
                    X = tree.X + tree.Side * 2.6, Z = tree.Z + up * 0.65, Yaw = Toward(0, -up), Activity = PersonActivity.Chat, Key = own, Look = AnyLook(area.Seed, own),
                    RoomLeft = 1.2f, RoomRight = 1.2f
                });
            }
        }

        // Round a fire
        private static void Fire(in Area area, in ResortItem pit)
        {
            const int places = 5;
            for (int i = 0; i < places; i++)
            {
                int key = Key(area.Seed, pit.X, pit.Z, 9 + i);
                if (Roll(area.Seed, key, 0) >= FireChance) continue;
                double a = (i + 0.5 * (Roll(area.Seed, key, 1) - 0.5)) * 2 * Math.PI / places, sx = Math.Sin(a), sz = Math.Cos(a);
                Add(area, new PersonSpot
                {
                    X = pit.X + FireRing * sx, Z = pit.Z + FireRing * sz, Yaw = Toward(-sx, -sz), Activity = PersonActivity.Fire, Key = key, Look = AnyLook(area.Seed, key),
                    RoomLeft = sx > 0.3 ? 0f : 1f, RoomRight = sx < -0.3 ? 0f : 1f
                });
            }
        }

        // Sat along both sides of the water with their backs to the stones; the middle is anybody's
        private static void Bathers(in Area area, in ResortItem spring)
        {
            for (int i = 0; i < BathersPerSpring; i++)
            {
                int side = (i & 1) == 0 ? -1 : 1, step = 1 + i / 2;
                int key = Key(area.Seed, spring.X, spring.Z, 14 + i);
                if (Roll(area.Seed, key, 0) >= BathChance) continue;
                // The lowest step's corners are cut
                double off = HotSpringLayout.Width * 0.5 - BathEdge - (step == HotSpringLayout.Steps - 1 ? 0.7 : 0);
                double z = HotSpringLayout.StepTop(spring, step) + HotSpringLayout.StepLength * (step == HotSpringLayout.Steps - 1 ? 0.5 : 0.66);
                int look = (int)(Roll(area.Seed, key, 1) * (PersonLooks.Bathers + PersonLooks.Soakers));
                Add(area, new PersonSpot
                {
                    X = spring.X + side * off, Z = z, Yaw = Toward(-side, 0.35 - 0.7 * Roll(area.Seed, key, 2)), Activity = PersonActivity.Soak, Key = key,
                    Look = look < PersonLooks.Bathers ? PersonLooks.FirstBather + look : PersonLooks.FirstSoaker + look - PersonLooks.Bathers, Lift = BathLift
                });
            }
        }

        // They sit on a ledge of stones under the water, only their shoulders out of it
        private const float BathLift = -0.42f;

        // Somebody by the gate, facing up the hill: the first people a rider meets
        private static void Welcome(in Area area, in ResortItem gate)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int key = Key(area.Seed, gate.X + side * ResortLayout.GateD, gate.Z, 21);
                bool right = side > 0;
                Add(area, new PersonSpot
                {
                    X = gate.X + side * (ResortLayout.GateD + 1.8), Z = gate.Z - 0.6, Yaw = Toward(-0.35 * side, -1), Activity = PersonActivity.Stand, Key = key,
                    Look = AnyLook(area.Seed, key), RoomLeft = right ? 0f : 1.8f, RoomRight = right ? 1.8f : 0f
                });
            }
        }

        private static void Add(in Area area, PersonSpot spot)
        {
            if (spot.X < area.MinX || spot.X >= area.MaxX || spot.Z < area.MinZ || spot.Z >= area.MaxZ) return;
            if (area.Light && Roll(area.Seed, spot.Key, 40) >= 0.5) return;
            spot.Cast = PersonLooks.Get(spot.Look).Cast;
            spot.Resort = true;
            area.Output.Add(spot);
        }

        private static int AnyLook(int seed, int key)
        {
            double cast = Roll(seed, key, 30);
            return PersonLooks.Pick(cast < KidShare ? PersonCast.Kid : cast < 0.6 ? PersonCast.Town : PersonCast.Lodge, Roll(seed, key, 31));
        }

        // A place's own number: the same however it is asked for
        private static int Key(int seed, double x, double z, int what)
        {
            return unchecked((int)(TerrainFeatures.U01(seed, (int)Math.Floor(x * 4), (int)Math.Floor(z * 4), SaltResortPeople) * 1073741824) * 32 + what * 4);
        }

        private static double Roll(int seed, int key, int what) => TerrainFeatures.U01(seed, key, what, SaltResortPeople);

        private static float Toward(double x, double z) => (float)Math.Atan2(x, z);
    }
}
