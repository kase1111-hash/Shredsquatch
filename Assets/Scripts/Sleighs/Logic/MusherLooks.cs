using System;
using Shredsquatch.Npc;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// The mushers: warm coats in colours one tells apart from far behind, in the clothes the mountain's people wear (PersonShape).
    /// A look's number is its place here, not PersonLooks'.
    /// </summary>
    public static class MusherLooks
    {
        private const int Pale = 0xFFD2B8, Fair = 0xF6BE98, Tan = 0xDC9E70, Olive = 0xBD8458, Brown = 0x8E5C3C, Deep = 0x643E2A;
        private const int Black = 0x241C1C, Chestnut = 0x5E3418, Auburn = 0xA8481C, Blond = 0xF2CE68, Silver = 0xDCDEE6;

        // Top, bottom, accent, trim, hands, boots, skin, hair
        private static readonly PersonLooks.Look[] Table =
        {
            new PersonLooks.Look(PersonShape.FurCoat, PersonCast.Town, 1.02f, 6, 0xC8372D, 0x3A3F4E, 0xE9D9BC, 0xE9D9BC, 0x6B4326, 0x4A2F1C, Tan, Black),
            new PersonLooks.Look(PersonShape.FurCoat, PersonCast.Town, 0.98f, 1, 0x1F6FC4, 0x2B2E40, 0xF4ECDC, 0xF4ECDC, 0xF08A24, 0x5A3A26, Brown, Black),
            new PersonLooks.Look(PersonShape.FurCoat, PersonCast.Town, 1f, 2, 0x2F8F4E, 0x4C3B30, 0xB99466, 0xB99466, 0x4A2F1C, 0x3A2A20, Fair, Auburn),
            new PersonLooks.Look(PersonShape.FurCoat, PersonCast.Town, 0.97f, 7, 0xF2A91E, 0x51386E, 0xFFFFFF, 0xFFFFFF, 0x51386E, 0x4B3324, Olive, Chestnut),
            new PersonLooks.Look(PersonShape.Puffy, PersonCast.Town, 1.01f, 0, 0x7B45C8, 0x2A3350, 0x35E0C0, 0xFFFFFF, 0x35E0C0, 0x37323E, Deep, Black),
            new PersonLooks.Look(PersonShape.Scarf, PersonCast.Town, 0.98f, 3, 0x18A0A6, 0x35405A, 0xFFD23C, 0xFFFFFF, 0xFFD23C, 0x5A3A26, Pale, Blond),
            new PersonLooks.Look(PersonShape.Flannel, PersonCast.Town, 1.03f, 6, 0xB8432B, 0x35405A, 0x5B4632, 0x35405A, 0xB98448, 0x3A2A20, Fair, Silver),
            new PersonLooks.Look(PersonShape.FurCoat, PersonCast.Town, 0.99f, 4, 0xE2559A, 0x2F2A3E, 0xDDE6F4, 0xDDE6F4, 0x2F2A3E, 0x2A2530, Fair, Auburn)
        };

        public static int Count => Table.Length;

        public static PersonLooks.Look Get(int look) => Table[look >= 0 && look < Table.Length ? look : 0];

        /// <summary>One of them for a roll of 0 to 1.</summary>
        public static int Pick(double roll) => Math.Max(0, Math.Min(Table.Length - 1, (int)(roll * Table.Length)));
    }
}
