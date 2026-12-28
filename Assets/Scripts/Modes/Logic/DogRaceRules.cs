using System;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The rules of a dogsled race: four sleds down the mountain, from one ice river to the next. Every ice river's first metre crossed is a lap,
    /// whoever is further down the hill is ahead, and each lap pays coins by the place it was ended in. Engine-free.
    /// </summary>
    public static class DogRaceRules
    {
        /// <summary>The rider's sled and the rivals'.</summary>
        public const int Sleds = 1 + Rivals, Rivals = 3;

        /// <summary>Sections in a lap: so many splits, the lap itself the last of them.</summary>
        public const int Splits = 13;

        private static readonly int[] Pay = { 40, 25, 15, 5 };

        /// <summary>The coins a lap ended in a place pays (1 the first).</summary>
        public static int Coins(int place) => Pay[Math.Max(1, Math.Min(Sleds, place)) - 1];

        /// <summary>Course z of the line that ends the lap before cycle's river and begins the next one.</summary>
        public static double LapZ(int cycle) => IceRiverLayout.Start(cycle);

        /// <summary>How long a lap is down the course (m).</summary>
        public static double LapLength => CourseMap.CycleLength;

        /// <summary>The section a lap's split ends in: 0 the lake, right under the river, and Splits - 1 the next river.</summary>
        public static CourseSection SplitAt(int index)
        {
            return CourseMap.SectionInOrder((OrderOfRiver + 1 + index) % Splits);
        }

        /// <summary>Course z of a lap's split, for the lap that began at cycle's river.</summary>
        public static double SplitZ(int cycle, int index)
        {
            int order = OrderOfRiver + 1 + index;
            return CourseMap.SectionStart(CourseMap.SectionInOrder(order % Splits), cycle + order / Splits);
        }

        private static int OrderOfRiver
        {
            get
            {
                int order = 0;
                while (CourseMap.SectionInOrder(order) != CourseSection.IceRiver) order++;
                return order;
            }
        }

        /// <summary>The rider's place among the four, 1 the first: one more than there are rivals further down the hill.</summary>
        public static int Place(double riderZ, DogRaceRivals rivals)
        {
            int place = 1;
            for (int i = 0; i < Rivals; i++) if (rivals[i].Z > riderZ) place++;
            return place;
        }

        /// <summary>
        /// A speed over the snow as metres of course a second: less down a steep hill, and less where the way runs across it. slope is metres across
        /// for a metre down the course.
        /// </summary>
        public static double CourseSpeed(double kmh, double slope, double courseZ)
        {
            double grade = CourseMap.Grade(courseZ);
            return kmh / 3.6 / Math.Sqrt(1 + slope * slope + grade * grade);
        }
    }

    /// <summary>How good the rivals are on a difficulty.</summary>
    public sealed class DogRaceLevel
    {
        //                                                                pace  lap     back  wait   slips
        public static readonly DogRaceLevel Easy = new DogRaceLevel(0.88, 0.015, 0.05, 0.09, 0.30);
        public static readonly DogRaceLevel Normal = new DogRaceLevel(1.00, 0.02, 0.05, 0.05, 0.20);
        public static readonly DogRaceLevel Hard = new DogRaceLevel(1.08, 0.025, 0.06, 0.04, 0.15);
        public static readonly DogRaceLevel Extreme = new DogRaceLevel(1.15, 0.03, 0.07, 0.02, 0.10);

        /// <summary>Their pace, a share of what each section is ridden at (DogRaceRivals.PaceOf).</summary>
        public readonly double Pace;

        /// <summary>So much quicker with every lap, MostLaps laps long.</summary>
        public readonly double PerLap;

        /// <summary>So much quicker, at most, when they are behind the rider, and so much slower when ahead: a race, not a time trial.</summary>
        public readonly double Chase, Wait;

        /// <summary>The chance of a mistake in a section.</summary>
        public readonly double Slips;

        /// <summary>After this many laps they get no quicker.</summary>
        public const int MostLaps = 6;

        private DogRaceLevel(double pace, double perLap, double chase, double wait, double slips)
        {
            Pace = pace;
            PerLap = perLap;
            Chase = chase;
            Wait = wait;
            Slips = slips;
        }

        /// <summary>Their pace on the rider's nth lap (0 the first).</summary>
        public double PaceOn(int lap) => Pace * (1 + PerLap * Math.Max(0, Math.Min(MostLaps, lap)));

        public static DogRaceLevel For(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return Easy;
                case Difficulty.Hard: return Hard;
                case Difficulty.Extreme: return Extreme;
                default: return Normal;
            }
        }
    }
}
