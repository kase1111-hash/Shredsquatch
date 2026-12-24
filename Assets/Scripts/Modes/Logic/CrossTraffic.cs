using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>One car on a road across the slope: which it is, for as long as it drives.</summary>
    public struct CrossCar
    {
        /// <summary>The road (a crossing of the plan) and the way: +1 bound for +x, -1 for -x.</summary>
        public int Crossing, Way;
        /// <summary>Its pair, numbered along the road, and its place in it (0 the first).</summary>
        public int Pair, Place;
        /// <summary>Its middle's x at the time asked for (m).</summary>
        public float X;
        /// <summary>How soon it matters to the rider: the lower the sooner (CrossTraffic.Near).</summary>
        public float Score;
    }

    /// <summary>
    /// What crosses the streets, as a pure function of the run's clock. On every road across, each way,
    /// pairs of cars drive two street spacings apart at the pace of the green wave (StreetPlan), for ever:
    /// each meets every street's signal at the same point of its turn, a moment after its green began, and
    /// is over and away before its yellow. So none ever has to stop, and a green hill street has no cross
    /// car between its shops, whatever the rider does. Which of the places in a pair are taken, and by
    /// what, is dealt from the seed. Nothing is remembered from one call to the next.
    /// </summary>
    public static class CrossTraffic
    {
        private const int SaltCrossOn = 640;
        private const int SaltCrossKind = 641;
        private const int SaltCrossPaint = 642;

        /// <summary>Cars in a pair.</summary>
        public const int Places = 2;
        /// <summary>Seconds the road across has been green when the first car's nose comes to the hill street's lanes.</summary>
        public const double AfterGreen = 1.3;
        /// <summary>The longest car's half length (m).</summary>
        public const double HalfLongest = 2.5;

        /// <summary>The pace of what crosses (m/s).</summary>
        public static double Speed(StreetPlan plan) => plan.Signals.CrossSpeed(plan.StreetSpacing);

        /// <summary>When in a street's turn the first car of a pair is at its centre line (s).</summary>
        public static double CentrePhase(StreetPlan plan)
        {
            return plan.Signals.CrossAt + AfterGreen + (plan.LaneOuter + HalfLongest) / Speed(plan);
        }

        // x from street 0's centre line of a car that is at Place of the pair passing there this turn; the
        // pairs' numbers move along the road by one a turn, for a car goes two spacings in that time
        private static double Offset(StreetPlan plan, double runSeconds, int crossing, int way, int place, out long turns)
        {
            double at = runSeconds - crossing * plan.CrossingLag, period = plan.Signals.Period;
            double whole = Math.Floor(at / period);
            turns = (long)whole;
            return way * ((at - whole * period - CentrePhase(plan)) * Speed(plan) - place * plan.Rates.CrossGap);
        }

        /// <summary>A car's middle's x at a time on the run's clock (world and course x are one).</summary>
        public static double XAt(StreetPlan plan, int seed, int cycle, double runSeconds, int crossing, int way, int pair, int place)
        {
            double offset = Offset(plan, runSeconds, crossing, way, place, out long turns);
            return plan.CentreX(seed, cycle, 0) + offset + 2 * plan.StreetSpacing * (pair + way * turns);
        }

        /// <summary>The course z of the middle of its lane.</summary>
        public static double ZAt(StreetPlan plan, int cycle, int crossing, int way)
        {
            StreetCrossing c = plan.Crossing;
            return plan.Start(cycle) + plan.CrossingV(crossing) + (way > 0 ? c.LanePlusX : c.LaneMinusX);
        }

        private static int Key(StreetPlan plan, int cycle, int crossing, int way, int place)
        {
            return unchecked(plan.Dice * 1000003 + cycle * 7919 + crossing * 4 + (way > 0 ? 2 : 0) + place);
        }

        /// <summary>True when that place in that pair is taken.</summary>
        public static bool Exists(StreetPlan plan, int seed, int cycle, int crossing, int way, int pair, int place)
        {
            float share = place == 0 ? plan.Rates.CrossFirst : plan.Rates.CrossSecond;
            return TerrainFeatures.U01(seed, Key(plan, cycle, crossing, way, place), pair, SaltCrossOn) < share;
        }

        /// <summary>What a car is: a car or a van, and its paint and look (0 to paints - 1 and any number).</summary>
        public static VehicleKind KindOf(StreetPlan plan, int seed, int cycle, in CrossCar car, int paints, out int paint, out int look)
        {
            int key = Key(plan, cycle, car.Crossing, car.Way, car.Place);
            double roll = TerrainFeatures.U01(seed, key, car.Pair, SaltCrossPaint) * paints;
            paint = Math.Min(paints - 1, (int)roll);
            look = (int)((roll - paint) * 1024);
            return TerrainFeatures.U01(seed, key, car.Pair, SaltCrossKind) < plan.Rates.VanShare ? VehicleKind.Van : VehicleKind.Car;
        }

        /// <summary>
        /// The cars nearest the rider in nearness (Score), nearest first, into found (at most most of them, and
        /// no more than it holds); how many. riderZ is on the course. Roads from behind m up the hill of the
        /// rider to ahead m down it; along them, reach m to either side of the rider.
        /// </summary>
        public static int Near(StreetPlan plan, int seed, int cycle, double runSeconds, double riderX, double riderZ,
            double behind, double ahead, double reach, int most, CrossCar[] found)
        {
            most = Math.Min(most, found.Length);
            int count = 0;
            if (most <= 0) return 0;

            double centre = plan.CentreX(seed, cycle, 0), pitch = 2 * plan.StreetSpacing;
            for (int crossing = 0; crossing < plan.Crossings; crossing++)
            {
                for (int way = -1; way <= 1; way += 2)
                {
                    double away = ZAt(plan, cycle, crossing, way) - riderZ;
                    if (away < -behind || away > ahead) continue;
                    for (int place = 0; place < Places; place++)
                    {
                        double first = centre + Offset(plan, runSeconds, crossing, way, place, out long turns);
                        int from = (int)Math.Ceiling((riderX - reach - first) / pitch), to = (int)Math.Floor((riderX + reach - first) / pitch);
                        for (int at = from; at <= to; at++)
                        {
                            int pair = (int)(at - way * turns);
                            if (!Exists(plan, seed, cycle, crossing, way, pair, place)) continue;
                            double x = first + at * pitch;
                            var car = new CrossCar
                            {
                                Crossing = crossing, Way = way, Pair = pair, Place = place, X = (float)x,
                                Score = (float)(Math.Abs(away) + Math.Abs(x - riderX))
                            };
                            Insert(found, ref count, most, car);
                        }
                    }
                }
            }
            return count;
        }

        private static void Insert(CrossCar[] found, ref int count, int most, in CrossCar car)
        {
            if (count == most && car.Score >= found[most - 1].Score) return;
            int at = count < most ? count++ : most - 1;
            for (; at > 0 && found[at - 1].Score > car.Score; at--) found[at] = found[at - 1];
            found[at] = car;
        }
    }
}
