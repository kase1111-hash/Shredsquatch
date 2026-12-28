using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// A sleigh and its team as numbers (metres): what the art is built to (SleighArt), where everybody sits, where the
    /// reindeer go and where the lines between them are tied. The sleigh's own space has its runners' middle at the origin
    /// on the snow and its team before it (+Z).
    /// </summary>
    public static class SleighRig
    {
        /// <summary>The runners: how far apart, and where they touch the snow.</summary>
        public const float RunnerHalf = 0.74f, RunnerBack = -1.75f, RunnerFront = 1.45f, RunnerWidth = 0.1f;

        /// <summary>The floor people have their boots on, and how high the benches are over it.</summary>
        public const float FloorY = 0.62f, SeatHeight = 0.52f;

        /// <summary>The middles of the two benches.</summary>
        public const float FrontBench = 0.42f, BackBench = -0.86f;

        /// <summary>The reindeer: pairs this far either side of the middle, the first this far before the sleigh, the next so far before that.</summary>
        public const float DeerSide = 0.66f, FirstPair = 4.3f, PairPitch = 2.75f;

        /// <summary>From a reindeer's middle to its feet before and behind, where its height over the snow is asked for.</summary>
        public const float DeerReach = 0.6f;

        public const int DeerPerPair = 2;

        /// <summary>Lines and poles for each pair: the pole between them, the bar across it, and a rein and a trace for each.</summary>
        public const int LinksPerPair = 6;

        /// <summary>Santa has four, everybody else a pair; on a phone he makes do with two as well.</summary>
        public static int Pairs(bool santa, bool light) => santa && !light ? 2 : 1;

        public static int BoneCount(int pairs) => pairs * (DeerPerPair * CritterRig.BoneCount + LinksPerPair);

        /// <summary>From the sleigh's middle to the noses of its first reindeer.</summary>
        public static float Front(int pairs) => PairAt(pairs - 1) + Nose;

        /// <summary>From a pair's middle to its noses.</summary>
        public const float Nose = 1.6f;

        /// <summary>The middle of a pair, before the sleigh's.</summary>
        public static float PairAt(int pair) => FirstPair + pair * PairPitch;

        /// <summary>From the middle to the very back.</summary>
        public const float Back = 1.95f;

        #region Who sits where

        /// <summary>Seats: the driver's first, then the one beside, then the two behind.</summary>
        public const int Seats = 4;

        /// <summary>Where somebody sits: the floor right under them, in the sleigh's space.</summary>
        public static Vec3 Seat(int seat, bool santa)
        {
            // Santa has the front bench to himself, and behind him an elf looks after the sack
            if (santa) return seat == 0 ? new Vec3(0f, FloorY, FrontBench) : new Vec3(-0.42f, FloorY, BackBench);
            float x = seat % 2 == 0 ? -0.35f : 0.35f;
            return new Vec3(x, FloorY, seat < 2 ? FrontBench : BackBench);
        }

        /// <summary>How many of the seats are taken: Santa and an elf, or a driver with two or three guests (one on a phone).</summary>
        public static int Riders(bool santa, bool light, int roll)
        {
            if (santa) return 2;
            return light ? 2 : 3 + (roll & 1);
        }

        /// <summary>The seat the nth rider takes: the two guests behind sit together before anybody joins the driver.</summary>
        public static int SeatOf(int rider, bool santa)
        {
            if (santa || rider == 0) return rider;
            return rider == 1 ? 2 : rider == 2 ? 3 : 1;
        }

        #endregion

        #region Where the lines are tied

        /// <summary>The pole's foot on the sleigh, the traces' ends either side of it, and the driver's hands.</summary>
        public static readonly Vec3 PoleFoot = new Vec3(0f, 0.5f, 1.55f);
        public static Vec3 TraceFoot(float side) => new Vec3(side * 0.55f, 0.52f, 1.6f);
        public static Vec3 Hands(float side) => new Vec3(side * 0.16f, FloorY + SeatHeight + 0.42f, FrontBench + 0.42f);

        /// <summary>On a pair's own middle: the bar across the pole, before their chests.</summary>
        public static readonly Vec3 BarMiddle = new Vec3(0f, 0.86f, 0.86f);

        /// <summary>On a reindeer: where the bar meets its collar, and where its trace leaves the harness, on its outer flank.</summary>
        public static Vec3 Collar(float side) => new Vec3(-side * 0.17f, 0.88f, 0.84f);
        public static Vec3 Trace(float side) => new Vec3(side * 0.24f, 0.86f, -0.62f);

        /// <summary>On its head (CritterBone.Head's space): the bridle's ring, on the outside.</summary>
        public static Vec3 Bridle(float side) => new Vec3(side * 0.1f, -0.02f, 0.27f);

        #endregion
    }
}
