using System;

namespace Shredsquatch.Terrain
{
    /// <summary>What a traffic signal shows.</summary>
    public enum StreetLight
    {
        Green = 0,
        Yellow = 1,
        Red = 2
    }

    /// <summary>
    /// One turn of a crossing's lights: the hill street's green and yellow, red all round, the cross road's
    /// green and yellow, red all round again. Where in its turn a crossing is follows from the run's clock
    /// alone (StreetPlan.Phase), so the lights stand still while the game is paused and go on where they
    /// were in a run that is taken up again.
    /// </summary>
    public sealed class StreetSignalTiming
    {
        /// <summary>Seconds of each, in order.</summary>
        public readonly double HillGreen, HillYellow, AllRed, CrossGreen, CrossYellow, LastRed;

        /// <summary>Seconds from the hill street's green to its next.</summary>
        public readonly double Period;

        /// <summary>When the cross road's green begins (s into the turn).</summary>
        public readonly double CrossAt;

        public StreetSignalTiming(double hillGreen, double hillYellow, double allRed, double crossGreen, double crossYellow, double lastRed)
        {
            HillGreen = hillGreen;
            HillYellow = hillYellow;
            AllRed = allRed;
            CrossGreen = crossGreen;
            CrossYellow = crossYellow;
            LastRed = lastRed;
            CrossAt = hillGreen + hillYellow + allRed;
            Period = CrossAt + crossGreen + crossYellow + lastRed;
        }

        /// <summary>What the hill street is shown at a phase in [0, Period).</summary>
        public StreetLight Hill(double phase)
        {
            if (phase < HillGreen) return StreetLight.Green;
            return phase < HillGreen + HillYellow ? StreetLight.Yellow : StreetLight.Red;
        }

        /// <summary>What the cross road is shown.</summary>
        public StreetLight Cross(double phase)
        {
            if (phase < CrossAt || phase >= CrossAt + CrossGreen + CrossYellow) return StreetLight.Red;
            return phase < CrossAt + CrossGreen ? StreetLight.Green : StreetLight.Yellow;
        }

        /// <summary>Seconds until the cross road's green, or the hill street's, next begins; 0 while it is on.</summary>
        public double ToCrossGreen(double phase)
        {
            if (phase < CrossAt) return CrossAt - phase;
            return phase < CrossAt + CrossGreen ? 0 : CrossAt + Period - phase;
        }

        public double ToHillGreen(double phase) => phase < HillGreen ? 0 : Period - phase;

        /// <summary>The pace (m/s) at which what crosses finds every street at the same point of its turn: one spacing in half a turn.</summary>
        public double CrossSpeed(double streetSpacing) => 2 * streetSpacing / Period;
    }

    /// <summary>
    /// One of the four signal heads of a street's crossing. Each stands on the far side of the crossing from
    /// those it is for, on their right, and faces them.
    /// </summary>
    public struct StreetSignalHead
    {
        /// <summary>The ways in, in the order of Way: down the hill (the riders' own), up it, towards +x, towards -x.</summary>
        public const int Down = 0, Up = 1, ToPlusX = 2, ToMinusX = 3;
        public const int Count = 4;

        // ---- The post (StreetSignalArt draws it, StreetSignalLamps lights it): heights over its snow, metres
        /// <summary>The arm, the housing's middle on the end of it, and how far that is from the post.</summary>
        public const float ArmHeight = 5.9f, HeadHeight = 5.0f, ArmReach = 2.0f;
        /// <summary>The housing with its light edge: width, height, depth; and between the middles of two lamps.</summary>
        public const float HeadWidth = 1.2f, HeadTall = 3.1f, HeadDeep = 0.4f, LampPitch = 0.92f;

        public int Way;
        /// <summary>The post's place on the course, and the side of the street it is on (+1 or -1).</summary>
        public double PostX, Z;
        public int Side;
        /// <summary>The way it faces: against those it is for.</summary>
        public int FaceX, FaceZ;

        /// <summary>True for the two that tell the hill street what to do.</summary>
        public bool ForHill => Way == Down || Way == Up;
        /// <summary>The housing's place, on the end of its arm.</summary>
        public double HeadX { get { Arm(Way, out int x, out _); return PostX + x * ArmReach; } }
        public double HeadZ { get { Arm(Way, out _, out int z); return Z + z * ArmReach; } }

        /// <summary>The middle of one of a head's three lamps over the snow at its post (m): red on top, green at the bottom, in every signal.</summary>
        public static float LampHeight(StreetLight light) => HeadHeight + ((int)light - 1) * LampPitch;

        /// <summary>Which corner of the crossing a way in's post stands on: the side of the street, and above the road or below it.</summary>
        public static void Post(int way, out int side, out bool below)
        {
            side = way == Down || way == ToPlusX ? 1 : -1;
            below = way == Down || way == ToMinusX;
        }

        /// <summary>
        /// Which way a post's arm points: over the lane its head is for, so the hill's over the street and the
        /// others along it, over the road across. That also keeps those out of the way of the hill's own heads,
        /// which are read from far off.
        /// </summary>
        public static void Arm(int way, out int x, out int z)
        {
            Post(way, out int side, out bool below);
            bool hill = way == Down || way == Up;
            x = hill ? -side : 0;
            z = hill ? 0 : below ? -1 : 1;
        }

        public static void Facing(int way, out int faceX, out int faceZ)
        {
            faceX = way == ToPlusX ? -1 : way == ToMinusX ? 1 : 0;
            faceZ = way == Down ? -1 : way == Up ? 1 : 0;
        }

        /// <summary>What a head shows at a phase of its crossing's turn.</summary>
        public static StreetLight Shown(StreetSignalTiming timing, int way, double phase)
        {
            return way == Down || way == Up ? timing.Hill(phase) : timing.Cross(phase);
        }
    }
}
