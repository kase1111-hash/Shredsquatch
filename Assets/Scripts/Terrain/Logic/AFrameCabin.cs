using System;

namespace Shredsquatch.Terrain
{
    /// <summary>Where an A-frame cabin stands (AFrameLayout). Append only.</summary>
    public enum AFramePlace
    {
        /// <summary>One of the three beside the start.</summary>
        Hamlet = 0,
        /// <summary>In a gap of the forest beside a groomed run.</summary>
        Glade = 1,
        /// <summary>Among the big trees of the tree line, below a clearing.</summary>
        TreeLine = 2,
        /// <summary>In the row on one of the frozen lake's points, looking over the ice.</summary>
        Lake = 3
    }

    /// <summary>
    /// One little A-frame cabin, in course metres. Its own space has the ridge of its roof along +Z, the gable of glass
    /// with the door and the deck at the +Z end, and X, Z at the middle of the hall.
    /// </summary>
    public struct AFrameCabin
    {
        public const int Sizes = 3, Doors = 5, Woods = 2;

        private static readonly double[] Widths = { 6.0, 7.6, 9.2 }, Lengths = { 7.0, 9.0, 11.0 }, Decks = { 2.0, 2.4, 2.6 };

        /// <summary>The steps before the deck, and the snow banked against the sides and the back (m).</summary>
        public const double Steps = 0.9, Bank = 0.7;

        public double X, Z;

        /// <summary>The way its front looks, radians about +Y from +Z (down the hill) toward +X.</summary>
        public double Yaw;

        /// <summary>0 small, 1 middling, 2 large.</summary>
        public int Size;

        /// <summary>The door's colour, 0-4: red, teal, mustard, green, plum. And the wood's: honey or grey-brown.</summary>
        public int Door, Wood;

        /// <summary>Its own number: the art's dice.</summary>
        public int Id;

        public AFramePlace Place;

        public double Width => Widths[Size];
        public double Length => Lengths[Size];

        /// <summary>How far the deck stands out in front of the gable (m).</summary>
        public double Deck => Decks[Size];

        /// <summary>From its middle to the furthest corner of what is built (m).</summary>
        public double Reach => ReachOf(Size);

        public static double ReachOf(int size)
        {
            double across = 0.5 * Widths[size] + Bank, along = 0.5 * Lengths[size] + Decks[size] + Steps;
            return Math.Sqrt(across * across + along * along);
        }

        /// <summary>A place in the cabin's own space, across and along, in course metres.</summary>
        public void At(double across, double along, out double x, out double z)
        {
            double cos = Math.Cos(Yaw), sin = Math.Sin(Yaw);
            x = X + across * cos + along * sin;
            z = Z - across * sin + along * cos;
        }

        /// <summary>Metres from a course place to what is built, 0 on it. front: as if the cabin reached this much further forward.</summary>
        public double Distance(double x, double z, double front = 0)
        {
            double cos = Math.Cos(Yaw), sin = Math.Sin(Yaw), dx = x - X, dz = z - Z;
            double across = Math.Abs(dx * cos - dz * sin) - (0.5 * Width + Bank), along = dx * sin + dz * cos;
            double past = Math.Max(-0.5 * Length - Bank - along, along - (0.5 * Length + Deck + Steps + front));
            across = Math.Max(0, across);
            past = Math.Max(0, past);
            return Math.Sqrt(across * across + past * past);
        }

        /// <summary>The corners of what is built (x0, z0, x1, z1, ...), in order round it.</summary>
        public double[] Outline()
        {
            double across = 0.5 * Width + Bank, back = -0.5 * Length - Bank, front = 0.5 * Length + Deck + Steps;
            At(-across, back, out double ax, out double az);
            At(across, back, out double bx, out double bz);
            At(across, front, out double cx, out double cz);
            At(-across, front, out double dx, out double dz);
            return new[] { ax, az, bx, bz, cx, cz, dx, dz };
        }
    }
}
