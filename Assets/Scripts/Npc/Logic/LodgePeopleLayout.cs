using System;
using System.Collections.Generic;
using Shredsquatch.MiniGames;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// Who is where in an Alpine Lodge: guests by the doors, at the front desk and the hearth, before the shops
    /// and the guest rooms' porches, round the two fires, in and by the hot tub, in the queue for the coffee
    /// bar and out on the terrace. The places are given in the plan's own frame and mirrored with it; each is
    /// checked against the plan, so nobody stands in a wall, on a line to grind, over a coin or on either of the mats at the
    /// counter and the bike shop. Pure functions of the plan. (Whoever serves behind the counter is part of the building.)
    /// </summary>
    public static class LodgePeopleLayout
    {
        /// <summary>The lodge block's last salt: every roll of these people, told apart by their places.</summary>
        public const int SaltPeople = 379;

        /// <summary>The nearest anybody stands to a line to grind or to a coin, and the room they need (m).</summary>
        public const double LineClear = 1.4, CoinClear = 1.4, Body = 0.45;

        /// <summary>The hot tub's water is this far over the snow it stands on, and somebody sat in it is under it to the ribs.</summary>
        private const float TubFloor = 0.29f;

        private struct Place
        {
            public double X, V, Yaw;
            public PersonActivity Activity;
            public PersonCast Cast;
            /// <summary>A look of its own, or -1 for one of the cast's.</summary>
            public int Look;
            /// <summary>How often somebody is there.</summary>
            public double Chance;
            /// <summary>The other end of a stroll.</summary>
            public double ToX, ToV;
        }

        private static Place At(double x, double v, double towardX, double towardV, PersonActivity activity, PersonCast cast = PersonCast.Lodge, double chance = 1, int look = -1)
        {
            return new Place { X = x, V = v, Yaw = Math.Atan2(towardX - x, towardV - v), Activity = activity, Cast = cast, Chance = chance, Look = look, ToX = x, ToV = v };
        }

        private static Place Stroll(double x, double v, double toX, double toV, PersonCast cast = PersonCast.Lodge)
        {
            Place p = At(x, v, toX, toV, PersonActivity.Walk, cast, 0.8);
            p.ToX = toX;
            p.ToV = toV;
            return p;
        }

        // In riding order, unmirrored: x from the lane's centre (the coffee counter on the +x side), v down the lodge
        private static readonly Place[] Places =
        {
            // The forecourt: at the bed by the doors, by the ski rack, and a stroll along the wall
            At(25, 50, 20, 40, PersonActivity.Keeper, PersonCast.Lodge, 0.9),
            At(23.6, 51.2, 25, 50, PersonActivity.Chat, PersonCast.Lodge, 0.7),
            At(35.6, 88, 33, 78, PersonActivity.Stand),
            At(-35.6, 88, -33, 78, PersonActivity.Stand, PersonCast.Kid, 0.8),
            Stroll(-22, 14, -22, 38),

            // The lobby: behind the desk, at the hearth, by the hall's walls
            At(-9.8, 114, -4, 108, PersonActivity.Keeper, PersonCast.Shopkeeper, 1, PersonLooks.Concierge),
            At(7.6, 112, 9.5, 112.6, PersonActivity.Fire),
            At(7.6, 115.2, 9.5, 114.4, PersonActivity.Fire, PersonCast.Kid, 0.7),
            At(-9.6, 142, -9.4, 144, PersonActivity.Chat),
            At(-9.4, 143.9, -9.6, 142, PersonActivity.Chat, PersonCast.Lodge, 0.8),
            At(9.6, 143, 4, 136, PersonActivity.Stand),

            // The hall and its shops
            At(-9.7, 176, -4, 170, PersonActivity.Keeper, PersonCast.Shopkeeper),
            At(-9.6, 198, -10.5, 200, PersonActivity.Stand, PersonCast.Lodge, 0.7),
            At(9.7, 208, 4, 202, PersonActivity.Keeper, PersonCast.Shopkeeper),
            At(14.2, 222, 20, 219, PersonActivity.Stand),
            At(21.8, 232, 17, 224, PersonActivity.Keeper, PersonCast.Shopkeeper),
            At(9.6, 251, 3, 246, PersonActivity.Stand, PersonCast.Kid, 0.8),
            At(14.2, 272, 20, 268, PersonActivity.Stand, PersonCast.Lodge, 0.8),
            At(-21.8, 366, -17, 358, PersonActivity.Keeper, PersonCast.Shopkeeper),
            At(-9.7, 392, -4, 386, PersonActivity.Stand, PersonCast.Lodge, 0.7),

            // The garden and its hot tub: two in the water, one thinking about it
            At(-29, 158, -34, 156, PersonActivity.Stand),
            At(-34.6, 155, -37, 155, PersonActivity.Chat, PersonCast.Lodge, 1, PersonLooks.Robe),

            // The guest rooms' porches, and a stroll past them
            At(38.6, 195, 33, 188, PersonActivity.Keeper, PersonCast.Lodge, 0.9),
            At(38.6, 227, 33, 220, PersonActivity.Stand),
            At(37.4, 228.2, 38.6, 227, PersonActivity.Chat, PersonCast.Kid, 0.7),
            Stroll(37.2, 152, 37.2, 165),

            // The courtyard's fire, and by its beds
            At(2.6, 324, 0, 324, PersonActivity.Fire),
            At(-1.4, 326.6, 0, 324, PersonActivity.Fire),
            At(1.5, 326.5, 0, 324, PersonActivity.Fire, PersonCast.Kid, 0.7),
            At(-2.6, 323.2, 0, 324, PersonActivity.Fire, PersonCast.Lodge, 0.7),
            At(22, 318, 20.6, 319, PersonActivity.Chat),
            At(20.6, 319, 22, 318, PersonActivity.Chat),
            At(-22, 318, -15, 312, PersonActivity.Stand, PersonCast.Lodge, 0.8),

            // The coffee yard's fire
            At(11.9, 483.3, 9, 483.3, PersonActivity.Fire),
            At(11.2, 481.2, 9, 483.3, PersonActivity.Fire, PersonCast.Kid, 0.7),

            // The queue along the wall above the coffee bar, clear of the mat before its counter, and two who have been
            At(8.9, 560.4, 9, 566, PersonActivity.Queue),
            At(8.9, 558.6, 9, 566, PersonActivity.Queue, PersonCast.Lodge, 0.95),
            At(8.9, 556.8, 9, 566, PersonActivity.Queue, PersonCast.Kid, 0.85),
            At(8.9, 555, 9, 566, PersonActivity.Queue, PersonCast.Lodge, 0.75),
            At(8.9, 553.2, 9, 566, PersonActivity.Queue, PersonCast.Lodge, 0.5),
            At(-8.8, 598, -8.7, 600, PersonActivity.Chat),
            At(-8.7, 599.9, -8.8, 598, PersonActivity.Chat),
            At(-8.8, 604, -2, 596, PersonActivity.Stand, PersonCast.Kid, 0.8),

            // Whoever looks after the snow bikes, just past their mat
            At(-9.2, 592.6, -4, 584, PersonActivity.Keeper, PersonCast.Shopkeeper),

            // The terrace on the way out
            At(15.5, 640, 10, 632, PersonActivity.Stand),
            At(-15.5, 650, -14.6, 651.7, PersonActivity.Chat),
            At(-14.6, 651.7, -15.5, 650, PersonActivity.Chat),
            Stroll(21, 650, 21, 676),

            // Chris, by himself at the wall of the hall below the lobby, a rug before him. At the end: a place's number is part of its rolls
            At(DogStory.ChrisX, DogStory.ChrisV, -4, 154, PersonActivity.Stand, PersonCast.Lodge, 1, PersonLooks.Chris)
        };

        /// <summary>How many places there are to fill, those in the tub apart.</summary>
        public static int PlaceCount => Places.Length;

        /// <summary>Everybody in this lodge, in course metres, added to output; returns how many.</summary>
        public static int Spots(LodgePlan plan, List<PersonSpot> output)
        {
            if (plan == null || output == null) return 0;
            int before = output.Count, lodge = unchecked(plan.Cycle * 64 + plan.Lane) * 256;

            for (int i = 0; i < Places.Length; i++)
            {
                Place place = Places[i];
                int key = lodge + i;
                if (Roll(plan, key, 0) >= place.Chance) continue;
                double x = place.X * plan.Side, toX = place.ToX * plan.Side;
                LookAround(plan, x, place.V);
                if (!Clear(plan, x, place.V)) continue;

                var spot = new PersonSpot
                {
                    X = plan.CentreX + x, Z = plan.StartZ + place.V, WalkToX = plan.CentreX + toX, WalkToZ = plan.StartZ + place.ToV,
                    Yaw = (float)(place.Yaw * plan.Side), Activity = place.Activity, Key = key,
                    Look = place.Look >= 0 ? place.Look : PersonLooks.Pick(place.Cast, Roll(plan, key, 1)), Cast = place.Cast, Story = place.Look == PersonLooks.Chris,
                    RoomLeft = Room(plan, x, place.V, -1), RoomRight = Room(plan, x, place.V, 1)
                };
                if (place.Activity == PersonActivity.Walk)
                {
                    LookAround(plan, toX, place.ToV);
                    if (!Clear(plan, toX, place.ToV)) continue;
                    spot.RoomLeft = Math.Min(spot.RoomLeft, Room(plan, toX, place.ToV, -1));
                    spot.RoomRight = Math.Min(spot.RoomRight, Room(plan, toX, place.ToV, 1));
                }
                output.Add(spot);
            }

            Tub(plan, lodge + 200, output);
            return output.Count - before;
        }

        // Two in the hot tub, their backs to its rim, between the puffs of steam LodgeHallArt draws at 0, 109, 218 and 327 degrees round it
        private static void Tub(LodgePlan plan, int key, List<PersonSpot> output)
        {
            for (int i = 0; i < plan.Props.Count; i++)
            {
                LodgeProp tub = plan.Props[i];
                if (tub.Kind != LodgePropKind.HotTub) continue;
                for (int b = 0; b < PersonLooks.Bathers; b++)
                {
                    double a = (b == 0 ? 163 : 272) * Math.PI / 180, x = Math.Cos(a), v = Math.Sin(a);
                    output.Add(new PersonSpot
                    {
                        X = plan.CentreX + tub.X + 0.92 * x, Z = plan.StartZ + tub.V + 0.92 * v, Yaw = (float)Math.Atan2(-x, -v), Activity = PersonActivity.Soak,
                        Key = key + b, Look = PersonLooks.FirstBather + b, Cast = PersonCast.Lodge, Lift = (float)tub.Lift + TubFloor
                    });
                }
            }
        }

        // What stands, runs or hangs near one place: a plan has hundreds of solids and a place looks round it a
        // dozen times. Used one place at a time, on the main thread
        private static readonly List<LodgeSolid> _solids = new List<LodgeSolid>();
        private static readonly List<LodgeFence> _fences = new List<LodgeFence>();
        private static readonly List<LodgeLine> _lines = new List<LodgeLine>();
        private static readonly List<LodgeCoin> _coins = new List<LodgeCoin>();

        private static void LookAround(LodgePlan plan, double x, double v)
        {
            const double reach = PersonRules.HopMost + LineClear + 1;
            _solids.Clear();
            _fences.Clear();
            _lines.Clear();
            _coins.Clear();
            for (int i = 0; i < plan.Solids.Count; i++)
            {
                LodgeSolid s = plan.Solids[i];
                if (!s.Overhead && s.V0 < v + reach && s.V1 > v - reach && s.X0 < x + reach && s.X1 > x - reach) _solids.Add(s);
            }
            for (int i = 0; i < plan.Fences.Count; i++)
            {
                if (LodgePlan.FenceDistance(plan.Fences[i], x, v) < reach) _fences.Add(plan.Fences[i]);
            }
            for (int i = 0; i < plan.Lines.Count; i++)
            {
                if (LineDistance(plan.Lines[i], x, v) < reach) _lines.Add(plan.Lines[i]);
            }
            for (int i = 0; i < plan.Coins.Count; i++)
            {
                LodgeCoin coin = plan.Coins[i];
                if (!coin.OnRoof && Math.Abs(coin.V - v) < reach && Math.Abs(coin.X - x) < reach) _coins.Add(coin);
            }
        }

        // A place on the open floor: nothing solid, no line, no coin near, and not the mat at the counter, the bike shop's or the game corner's, nor Chris's rug. x from the
        // lane's centre, mirrored as the plan is; within a hop of where LookAround looked
        private static bool Clear(LodgePlan plan, double x, double v)
        {
            for (int i = 0; i < _solids.Count; i++)
            {
                LodgeSolid s = _solids[i];
                double dx = Math.Max(0, Math.Max(s.X0 - x, x - s.X1)), dv = Math.Max(0, Math.Max(s.V0 - v, v - s.V1));
                if (dx * dx + dv * dv < Body * Body) return false;
            }
            for (int i = 0; i < _fences.Count; i++)
            {
                if (LodgePlan.FenceDistance(_fences[i], x, v) < Body + _fences[i].Thickness * 0.5) return false;
            }
            for (int i = 0; i < _lines.Count; i++)
            {
                if (LineDistance(_lines[i], x, v) < LineClear) return false;
            }
            for (int i = 0; i < _coins.Count; i++)
            {
                LodgeCoin coin = _coins[i];
                if ((coin.X - x) * (coin.X - x) + (coin.V - v) * (coin.V - v) < CoinClear * CoinClear) return false;
            }
            double inner = x * plan.Side;
            if (inner > LodgePlan.BikeMatOuter - 1 && inner < LodgePlan.BikeMatInner + 1 && v > LodgePlan.BikeMatV0 - 4 && v < LodgePlan.BikeMatV1 + 1) return false;
            if (LodgeGamePlace.InTheWay(inner, v)) return false;
            if (inner > DogStory.RugX0 - Body && inner < DogStory.RugX1 + Body && v > DogStory.RugV0 - Body && v < DogStory.RugV1 + Body) return false;
            return !(inner > LodgePlan.MatInner - 1 && inner < LodgePlan.MatOuter + 1 && v > LodgePlan.MatV0 - 4 && v < LodgePlan.MatV1 + 2);
        }

        /// <summary>How far (x, v) is from a line's edge on the floor plan (m).</summary>
        public static double LineDistance(in LodgeLine line, double x, double v)
        {
            double dx = line.X1 - line.X0, dv = line.V1 - line.V0, length2 = dx * dx + dv * dv;
            double t = length2 > 1e-9 ? Math.Max(0, Math.Min(1, ((x - line.X0) * dx + (v - line.V0) * dv) / length2)) : 0;
            double ox = x - line.X0 - dx * t, ov = v - line.V0 - dv * t;
            return Math.Sqrt(ox * ox + ov * ov) - line.HalfWidth;
        }

        // How far to one side the floor stays open, off the lines too
        private static float Room(LodgePlan plan, double x, double v, int way)
        {
            float room = 0f;
            while (room < PersonRules.HopMost && Clear(plan, x + way * (room + 0.3), v)) room += 0.3f;
            return Math.Min(room, PersonRules.HopMost);
        }

        private static double Roll(LodgePlan plan, int key, int what)
        {
            return TerrainFeatures.U01(plan.Seed, key, what, SaltPeople);
        }
    }
}
