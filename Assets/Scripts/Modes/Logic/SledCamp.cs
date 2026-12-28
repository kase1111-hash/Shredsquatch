using System;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Modes
{
    /// <summary>The things of the sled camp, in the order they are put up.</summary>
    public enum SledCampThing
    {
        Mat, Board, Tent, Wreck, Seat, Fire, Blanket
    }

    /// <summary>
    /// How the camp at the head of an ice river is laid out about DogRacePlace's own places: which way everything faces, what of it is solid, and
    /// who sits there. Course metres; yaw in radians about up from +z, down the hill. Engine-free.
    /// </summary>
    public static class SledCamp
    {
        public const int Things = (int)SledCampThing.Blanket + 1;

        /// <summary>The musher's own look: a warm green coat with a fur collar, red hair under her hat, and a voice nobody else on the river has.</summary>
        public static readonly PersonLooks.Look Hattie =
            new PersonLooks.Look(PersonShape.FurCoat, PersonCast.Town, 0.98f, 5, 0x2C8C5C, 0x3B3F55, 0xF1E4CC, 0xF1E4CC, 0xD8452F, 0x5A3A26, 0xF6BE98, 0xA8481C);

        // The carpet lies in the lower part of the mat's snow, so that a rider has stopped by the time they are on it; the board stands at its head
        private const double MatV = 14.6, BoardV = 6.4;

        // Between her and the wreck, off the mat and out of the way of the dog
        private const double FireU = 66.6, FireV = 17.9;

        /// <summary>Where a thing stands, and the way its +Z faces.</summary>
        public static void Place(in DogRacePlace at, SledCampThing thing, out double x, out double z, out double yaw)
        {
            double mat = 0.5 * (at.MatFromX + at.MatToX);
            switch (thing)
            {
                case SledCampThing.Mat:
                    x = mat;
                    z = at.StartZ + MatV;
                    yaw = 0;
                    break;
                case SledCampThing.Board:
                    // A little to the camp's side: the outermost sleds of the race come by here
                    x = mat + at.Side * 0.6;
                    z = at.StartZ + BoardV;
                    yaw = 0;
                    break;
                case SledCampThing.Tent:
                    x = at.TentX;
                    z = at.TentZ;
                    yaw = Toward(at, x, z, 59.5, 15);
                    break;
                case SledCampThing.Wreck:
                    x = at.WreckX;
                    z = at.WreckZ;
                    yaw = -at.Side * 0.75;
                    break;
                case SledCampThing.Seat:
                    x = at.MusherX;
                    z = at.MusherZ;
                    yaw = Toward(at, x, z, 60.2, 15.5);
                    break;
                case SledCampThing.Fire:
                    x = at.Out(FireU);
                    z = at.StartZ + FireV;
                    yaw = -at.Side * 1.2;
                    break;
                default:
                    x = at.PatientX;
                    z = at.PatientZ;
                    yaw = Toward(at, x, z, 60, 17.5);
                    break;
            }
        }

        private static double Toward(in DogRacePlace at, double x, double z, double u, double v) => Math.Atan2(at.Out(u) - x, at.StartZ + v - z);

        /// <summary>How far to its sides and along a thing is solid, and how high (m); false for what one may ride over or walk round.</summary>
        public static bool TrySolid(SledCampThing thing, out double halfWidth, out double halfLength, out double high)
        {
            switch (thing)
            {
                case SledCampThing.Tent:
                    halfWidth = SledCampArt.TentHalfWidth;
                    halfLength = SledCampArt.TentHalfLength;
                    high = 1.7;
                    return true;
                case SledCampThing.Wreck:
                    halfWidth = 0.6;
                    halfLength = 1.15;
                    high = 0.9;
                    return true;
                default:
                    halfWidth = halfLength = high = 0;
                    return false;
            }
        }

        /// <summary>A thing's picture.</summary>
        public static LightShowModel Model(SledCampThing thing, bool light)
        {
            switch (thing)
            {
                case SledCampThing.Mat: return SledCampArt.Mat(light);
                case SledCampThing.Board: return SledCampArt.Board(DogRaceText.Mat, light);
                case SledCampThing.Tent: return SledCampArt.Tent(light);
                case SledCampThing.Wreck: return SledCampArt.Wreck(light);
                case SledCampThing.Seat: return SledCampArt.Seat(light);
                case SledCampThing.Fire: return SledCampArt.Fire(light);
                default: return SledCampArt.Blanket(light);
            }
        }
    }
}
