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
    /// When the bears come in a run. On the mountain: the first once the rider is FirstMinZ..FirstMaxZ down the
    /// slope, then one every SpacingMin..SpacingMax metres further on, at most MaxPerRun, none
    /// starting past LatestZ, in Standard runs only. Each distance is rolled from the run's seed
    /// (SaltBearSchedule) when the one before is placed, so a seed always gives the same slope.
    /// A meeting that cannot happen yet (the Sasquatch within SasquatchClear of the rider, the
    /// rider down, a bear still out, nowhere to put it) is tried again PostponeBy further on.
    ///
    /// Past the mountain's end of the snow each high-country cycle has one bear at most, due up to
    /// CycleDueShare into that cycle's tree line (SaltBearCycle) and put off CyclePostponeBy at a
    /// time for the same reasons; with less than CycleRoom of the tree line left it is let go.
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

        /// <summary>The high country: how far into a tree line its bear may be due (a share of its length), the
        /// wait when it is put off (m), and the least tree line there must be left for a chase (m).</summary>
        public const float CycleDueShare = 0.25f;
        public const float CyclePostponeBy = 50f;
        public const float CycleRoom = 600f;

        // The cycle whose bear is being waited for, where it is due, and the last cycle whose bear came
        private int _cycle = -1;
        private double _cycleDue;
        private int _cyclePlaced = -1;

        public BearSchedule(int seed)
        {
            Reset(seed);
        }

        /// <summary>The run's seed the distances are rolled from.</summary>
        public int Seed { get; private set; }

        /// <summary>Bears placed so far this run.</summary>
        public int Count { get; private set; }

        /// <summary>The rider's z at which the mountain's next bear is due.</summary>
        public float NextZ { get; private set; }

        /// <summary>No more bears on the mountain this run.</summary>
        public bool Finished => Count >= MaxPerRun || NextZ > LatestZ;

        /// <summary>The number a bear placed with the rider at riderZ rolls its own things with: the mountain's in order, then one per cycle.</summary>
        public int Serial(float riderZ)
        {
            return riderZ <= WildlifeRules.LimitZ ? Count : MaxPerRun + CourseMap.CycleOf(riderZ);
        }

        /// <summary>A new run with seed: none placed, the first due at FirstZ(seed).</summary>
        public void Reset(int seed)
        {
            Seed = seed;
            Count = 0;
            NextZ = FirstZ(seed);
            _cycle = -1;
            _cyclePlaced = -1;
        }

        /// <summary>Where the bear of a high-country cycle is due: the rider's z, in that cycle's tree line.</summary>
        public static double CycleZ(int seed, int cycle)
        {
            CourseSpan trees = CourseMap.Span(CourseSection.TreeLine, cycle);
            return trees.Start + trees.Length * CycleDueShare * TerrainFeatures.U01(seed, cycle, 0, WildlifeRules.SaltBearCycle);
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
        /// bear is still out (bearOut). Bears come where the mountain is ridden for itself (GameModes.IsMountain), and on the mountain none past LatestZ.
        /// </summary>
        public BearCall Check(float riderZ, GameMode mode, float sasquatchDistance, bool riderDown, bool bearOut)
        {
            if (!GameModes.IsMountain(mode) || float.IsNaN(riderZ)) return BearCall.Wait;
            if (riderZ > WildlifeRules.LimitZ)
            {
                if (!CycleIsDue(riderZ)) return BearCall.Wait;
                return sasquatchDistance < SasquatchClear || riderDown || bearOut ? BearCall.Postpone : BearCall.Place;
            }
            if (Finished || riderZ < NextZ) return BearCall.Wait;

            if (riderZ > LatestZ)
            {
                // Too far down the slope for another chase
                NextZ = float.MaxValue;
                return BearCall.Wait;
            }

            if (sasquatchDistance < SasquatchClear || riderDown || bearOut) return BearCall.Postpone;
            return BearCall.Place;
        }

        // The rider is where the bear of the cycle it is in should come, and that has not come yet
        private bool CycleIsDue(float riderZ)
        {
            int cycle = CourseMap.CycleOf(riderZ);
            if (cycle < 0 || cycle == _cyclePlaced) return false;
            if (cycle != _cycle)
            {
                _cycle = cycle;
                _cycleDue = CycleZ(Seed, cycle);
            }
            return riderZ >= _cycleDue && riderZ + CycleRoom <= CourseMap.SectionEnd(CourseSection.TreeLine, cycle);
        }

        /// <summary>Try again PostponeBy (CyclePostponeBy past the mountain) further down the slope than now.</summary>
        public void Postpone(float riderZ)
        {
            if (riderZ > WildlifeRules.LimitZ)
            {
                _cycleDue = Math.Max(_cycleDue, riderZ) + CyclePostponeBy;
                return;
            }
            NextZ = Math.Max(NextZ, riderZ) + PostponeBy;
        }

        /// <summary>A bear was placed with the rider at riderZ: count it and roll where the next is due (past the mountain, in the next cycle).</summary>
        public void Placed(float riderZ)
        {
            if (riderZ > WildlifeRules.LimitZ)
            {
                Count++;
                _cyclePlaced = CourseMap.CycleOf(riderZ);
                return;
            }
            Count++;
            NextZ = Math.Max(NextZ, riderZ) + Spacing(Seed, Count);
        }
    }
}
