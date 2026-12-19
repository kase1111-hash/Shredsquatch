using System;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>What the bear schedule says to do when asked.</summary>
    public enum BearCall
    {
        Wait,       // nothing due (or none left this run)
        Place,      // a bear is due: place one now (then say Placed, or Postpone if no spot was found)
        Postpone    // one is due but not now (the Sasquatch is near, the rider is down, a bear is still out)
    }

    /// <summary>
    /// When the bears come in a run: the first once the rider is FirstMinZ..FirstMaxZ down the
    /// slope, then one every SpacingMin..SpacingMax metres further on, at most MaxPerRun, none
    /// starting past LatestZ, in Standard runs only. Each distance is rolled from the run's seed
    /// (SaltBearSchedule) when the one before is placed, so a seed always gives the same slope.
    /// A meeting that cannot happen yet (the Sasquatch within SasquatchClear of the rider, the
    /// rider down, a bear still out, nowhere to put it) is tried again PostponeBy further on.
    /// </summary>
    public sealed class BearSchedule
    {
        public const float FirstMinZ = 1500f;
        public const float FirstMaxZ = 2500f;
        public const float SpacingMin = 2500f;
        public const float SpacingMax = 4000f;
        public const int MaxPerRun = 3;
        public const float LatestZ = 7400f;
        public const float PostponeBy = 200f;
        public const float SasquatchClear = 400f;

        public BearSchedule(int seed)
        {
            Reset(seed);
        }

        /// <summary>The run's seed the distances are rolled from.</summary>
        public int Seed { get; private set; }

        /// <summary>Bears placed so far this run.</summary>
        public int Count { get; private set; }

        /// <summary>The rider's z at which the next bear is due.</summary>
        public float NextZ { get; private set; }

        /// <summary>No more bears this run.</summary>
        public bool Finished => Count >= MaxPerRun || NextZ > LatestZ;

        /// <summary>A new run with seed: none placed, the first due at FirstZ(seed).</summary>
        public void Reset(int seed)
        {
            Seed = seed;
            Count = 0;
            NextZ = FirstZ(seed);
        }

        /// <summary>Where the first bear of a run with seed is due, rider z.</summary>
        public static float FirstZ(int seed)
        {
            double roll = TerrainFeatures.U01(seed, 0, 0, WildlifeRules.SaltBearSchedule);
            return FirstMinZ + (float)roll * (FirstMaxZ - FirstMinZ);
        }

        /// <summary>How far past bear number placed (1, 2, ...) the next one is due, metres.</summary>
        public static float Spacing(int seed, int placed)
        {
            double roll = TerrainFeatures.U01(seed, placed, 1, WildlifeRules.SaltBearSchedule);
            return SpacingMin + (float)roll * (SpacingMax - SpacingMin);
        }

        /// <summary>
        /// What to do with the rider at riderZ: Place when a bear is due and nothing stands in
        /// its way, Postpone when one is due but the Sasquatch is within SasquatchClear of the
        /// rider (sasquatchDistance: float.MaxValue when it is not out), the rider is down or a
        /// bear is still out (bearOut). Bears come in Standard runs only, and none past LatestZ.
        /// </summary>
        public BearCall Check(float riderZ, GameMode mode, float sasquatchDistance, bool riderDown, bool bearOut)
        {
            if (mode != GameMode.Standard || Finished || float.IsNaN(riderZ) || riderZ < NextZ) return BearCall.Wait;

            if (riderZ > LatestZ)
            {
                // Too far down the slope for another chase
                NextZ = float.MaxValue;
                return BearCall.Wait;
            }

            if (sasquatchDistance < SasquatchClear || riderDown || bearOut) return BearCall.Postpone;
            return BearCall.Place;
        }

        /// <summary>Try again PostponeBy further down the slope than now.</summary>
        public void Postpone(float riderZ)
        {
            NextZ = Math.Max(NextZ, riderZ) + PostponeBy;
        }

        /// <summary>A bear was placed with the rider at riderZ: count it and roll where the next is due.</summary>
        public void Placed(float riderZ)
        {
            Count++;
            NextZ = Math.Max(NextZ, riderZ) + Spacing(Seed, Count);
        }
    }
}
