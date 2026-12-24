using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The colours of the moving vehicles (CarArt.Build) as squares of one small picture, so that each is
    /// drawn as one mesh in one draw: a column a part, a row a state of its lights. The next row down is
    /// the same vehicle braking, or a plow with its other beacon on. VehicleBodies makes the picture. No engine.
    /// </summary>
    public static class CarPalette
    {
        public const int Width = 16, Height = 4;
        public const int Rows = Height;

        private const int Glass = CarArt.Paints, Metal = Glass + 1, Plow = Metal + 1, Blade = Plow + 1;
        private const int Head = Blade + 1, Tail = Head + 1, BeaconA = Tail + 1, BeaconB = BeaconA + 1;
        public const int Columns = BeaconB + 1;

        /// <summary>One finish for the whole of a vehicle: between its paint's and its glass's.</summary>
        public const float Smoothness = 0.4f;

        // Tail lights that are only on, and a beacon between two flashes
        private const float TailOn = 0.4f, BeaconOff = 0.35f;

        /// <summary>The row for a vehicle that brakes or not, with the one beacon on or the other.</summary>
        public static int Row(bool braking, bool beaconB) => (braking ? 1 : 0) + (beaconB ? 2 : 0);

        /// <summary>The column of a part of CarArt.Build's models, by its name; -1 for one it does not know.</summary>
        public static int ColumnOf(string part)
        {
            switch (part)
            {
                case "Glass": return Glass;
                case "Metal": return Metal;
                case "PlowYellow": return Plow;
                case "Blade": return Blade;
                case CarArt.GlowPart: return Head;
                case CarArt.TailGlowPart: return Tail;
                case CarArt.BeaconAPart: return BeaconA;
                case CarArt.BeaconBPart: return BeaconB;
            }
            for (int i = 0; i < CarArt.Paints; i++)
            {
                if (part == PaintNames[i]) return i;
            }
            return -1;
        }

        private static readonly string[] PaintNames = { "Paint0", "Paint1", "Paint2", "Paint3", "Paint4", "Paint5" };

        /// <summary>A square's colour.</summary>
        public static ArtColor Color(int column, int row)
        {
            if (column < CarArt.Paints) return TownArt.Facades[Math.Max(0, column)];
            switch (column)
            {
                case Glass: return CarArt.Glass;
                case Metal: return CarArt.Metal;
                case Plow: return CarArt.PlowYellow;
                case Blade: return CarArt.Blade;
                case Head: return CarArt.HeadLight;
                case Tail: return Times(CarArt.TailLight, Braking(row) ? 1f : TailOn);
                case BeaconA: return Times(CarArt.Beacon, OnB(row) ? BeaconOff : 1f);
                case BeaconB: return Times(CarArt.Beacon, OnB(row) ? 1f : BeaconOff);
            }
            return ArtColor.Black;
        }

        /// <summary>What a square gives off at the town's full glow; black for what is no light.</summary>
        public static ArtColor Emission(int column, int row)
        {
            switch (column)
            {
                case Head: return CarArt.HeadLight;
                case Tail: return Braking(row) ? new ArtColor(1f, 0.12f, 0.08f) : Times(CarArt.TailLight, TailOn);
                case BeaconA: return OnB(row) ? ArtColor.Black : CarArt.Beacon;
                case BeaconB: return OnB(row) ? CarArt.Beacon : ArtColor.Black;
            }
            return ArtColor.Black;
        }

        private static bool Braking(int row) => (row & 1) != 0;
        private static bool OnB(int row) => (row & 2) != 0;

        private static ArtColor Times(ArtColor c, float by) => new ArtColor(c.R * by, c.G * by, c.B * by);
    }
}
