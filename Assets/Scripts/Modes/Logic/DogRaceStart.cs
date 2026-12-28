using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>One start of a dogsled race, at the head of an ice river: the row of sleds, the gate they leave through and the camp beside them. Course metres.</summary>
    public struct DogRacePlace
    {
        public int Cycle, Lane;

        /// <summary>The river's bank it is on: -1 or 1. The camp lies on its outer side.</summary>
        public int Side;

        /// <summary>The river's middle and its first metre.</summary>
        public double MiddleX, StartZ;

        /// <summary>Course x so far off the river's middle on this bank.</summary>
        public double Out(double u) => MiddleX + Side * u;

        /// <summary>Course z of the sleds' runners before the start, and of the gate before their teams.</summary>
        public double RowZ => StartZ + DogRaceStart.RowV;
        public double GateZ => StartZ + DogRaceStart.GateV;

        /// <summary>Course x of the rider's sled in the row, and of a rival's (0 to 2): each straight above its own column of the way.</summary>
        public double RiderX => Out(DogRaceStart.RiderU);
        public double RivalX(int rival) => MiddleX + Side * DogRaceWay.Bank + DogRaceRivals.HomeColumn(rival) * DogRaceWay.Beside;

        /// <summary>The gate's two posts.</summary>
        public double GateInnerX => Out(DogRaceStart.GateInner);
        public double GateOuterX => Out(DogRaceStart.GateOuter);

        /// <summary>The mat: slow on it, a rider may take the musher's sled.</summary>
        public double MatFromX => Math.Min(Out(DogRaceStart.MatInner), Out(DogRaceStart.MatOuter));
        public double MatToX => Math.Max(Out(DogRaceStart.MatInner), Out(DogRaceStart.MatOuter));
        public double MatFromZ => StartZ + DogRaceStart.MatV0;
        public double MatToZ => StartZ + DogRaceStart.MatV1;

        public bool OnTheMat(double x, double z) => x >= MatFromX && x <= MatToX && z >= MatFromZ && z <= MatToZ;

        /// <summary>The musher, sitting between the mat and the tent, and the dog lying on its blanket beside them.</summary>
        public double MusherX => Out(DogRaceStart.MusherU);
        public double MusherZ => StartZ + DogRaceStart.MusherV;
        public double PatientX => Out(DogRaceStart.PatientU);
        public double PatientZ => StartZ + DogRaceStart.PatientV;

        /// <summary>The tent behind them, and the wrecked sled propped against it.</summary>
        public double TentX => Out(DogRaceStart.TentU);
        public double TentZ => StartZ + DogRaceStart.TentV;
        public double WreckX => Out(DogRaceStart.WreckU);
        public double WreckZ => StartZ + DogRaceStart.WreckV;
    }

    /// <summary>What the mat at the camp answers a rider.</summary>
    public enum DogRaceWelcome
    {
        /// <summary>Not on the mat's snow, in the air or down.</summary>
        Nothing = 0,
        /// <summary>The sled is theirs, if they like: it ends the run they are on, so they are asked first.</summary>
        Ride = 1,
        /// <summary>No dog to lead the team yet.</summary>
        NoLeader = 2,
        TooFast = 3,
        /// <summary>A hurt skier is on the sled: home first.</summary>
        Towing = 4
    }

    /// <summary>
    /// Where a dogsled race begins: on the open snow at the head of an ice river, on the bank its way runs down (DogRaceLine.BankSide). Four sleds
    /// stand side by side across the bank, the rider's nearest to the ice. A gate stands before the teams; below it the way goes on between and
    /// beside the poles of the river's board, and well past the ramp down to the river. Further out, off everybody's way, is the camp of a musher who
    /// cannot race, with a mat before it. The same place in every cycle, so a run can come upon it at any river. Engine-free.
    /// </summary>
    public static class DogRaceStart
    {
        /// <summary>Metres into the section: the sleds' runners, and the gate, with room for a team between them.</summary>
        public const double RowV = 20, GateV = 32;

        /// <summary>Metres off the river's middle: the rider's sled, inside the rivals', and the gate's posts to either side of all four.</summary>
        public const double RiderU = DogRaceWay.Bank - 2 * DogRaceWay.Beside, GateInner = 40.4, GateOuter = 56.0;

        /// <summary>The mat, long down the hill, for who comes on to it slowly from above.</summary>
        public const double MatInner = 58.5, MatOuter = 63, MatV0 = 8, MatV1 = 26;

        public const double MusherU = 65, MusherV = 20, PatientU = 65.2, PatientV = 23, TentU = 70, TentV = 21, WreckU = 67, WreckV = 14;

        /// <summary>The camp's ground, kept clear of whatever is strewn about: off the river's middle, and into the section.</summary>
        public const double CampInner = MatInner - 1, CampOuter = 75, CampV0 = 4, CampV1 = 30;

        /// <summary>Seconds of READY, SET before GO, and what is said is this many beats long.</summary>
        public const float CountSeconds = 3f;

        /// <summary>At most this fast on the mat, as at every other (km/h).</summary>
        public const float SlowKmh = 25f;

        /// <summary>The start at cycle's river in one of the 512 m lanes.</summary>
        public static DogRacePlace At(int seed, int cycle, int lane)
        {
            return new DogRacePlace
            {
                Cycle = cycle, Lane = lane, Side = DogRaceLine.BankSide(seed, cycle, lane),
                MiddleX = lane * IceRiverLayout.LanePitch, StartZ = IceRiverLayout.Start(cycle)
            };
        }

        /// <summary>
        /// Where the gate's middle is: before the row where the race begins, and at every river after that right on the line that ends the lap, over
        /// all four columns of the way. False while the way is not worked out there.
        /// </summary>
        public static bool GateAt(int seed, TerrainFeatureSettings s, in DogRacePlace place, bool first, out double x, out double z)
        {
            x = 0.5 * (place.GateInnerX + place.GateOuterX);
            z = place.GateZ;
            if (first) return true;
            z = place.StartZ + LineV;
            if (!DogRaceLine.IsReady(seed, s, place.Lane, z)) return false;
            x = 0.5 * (DogRaceLine.XAt(seed, s, place.Lane, z, DogRaceWay.FirstColumn) + DogRaceLine.XAt(seed, s, place.Lane, z, DogRaceWay.LastColumn));
            return true;
        }

        /// <summary>Metres into the river's section of the gate on every lap but the first: the lap is told as ended on the first metre.</summary>
        public const double LineV = 1;

        /// <summary>The start in the lane x is in, if z is in or just above an ice river's first metres.</summary>
        public static bool TryNear(int seed, TerrainFeatureSettings s, double x, double z, double ahead, out DogRacePlace place)
        {
            place = default;
            if (!IceRiverLayout.On(s) || !(z > IceRiverLayout.Start(0) - ahead) || !(z < 1e7) || !(Math.Abs(x) < 1e6)) return false;
            int cycle = CourseMap.CycleOf(z);
            double v = z - IceRiverLayout.Start(cycle);
            if (v < -ahead || v > CampV1 + ahead) return false;
            place = At(seed, cycle, IceRiverLayout.LaneOf(x));
            return true;
        }

        /// <summary>
        /// What the musher's mat answers. hasLeader: there is a dog to lead the team. Whoever has none is told so once they stop; a rider in a hurry
        /// is only asked to slow down.
        /// </summary>
        public static DogRaceWelcome Ask(bool grounded, bool down, bool towing, bool hasLeader, float kmh)
        {
            if (!grounded || down) return DogRaceWelcome.Nothing;
            if (kmh > SlowKmh) return DogRaceWelcome.TooFast;
            if (!hasLeader) return DogRaceWelcome.NoLeader;
            return towing ? DogRaceWelcome.Towing : DogRaceWelcome.Ride;
        }
    }
}
