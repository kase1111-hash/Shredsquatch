using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Yukigassen
{
    /// <summary>
    /// Who plays in a snow gauntlet: people in the clothes of the town, all of a team in its one colour from head to foot, so that
    /// who is on which side is plain from the start line. Two of each team are children, who throw as well as anybody.
    /// </summary>
    public static class YukigassenLooks
    {
        public readonly struct Look
        {
            public readonly PersonShape Shape;
            public readonly float Size;
            /// <summary>Voice number for ToyAudio.Shout: 0-7 (NpcVoices).</summary>
            public readonly int Voice;
            private readonly ArtColor[] _tones;

            public Look(PersonShape shape, float size, int voice, params int[] tones)
            {
                Shape = shape;
                Size = size;
                Voice = voice;
                _tones = new ArtColor[PersonLooks.ToneCount];
                for (int i = 0; i < _tones.Length; i++) _tones[i] = Rgb(i < tones.Length ? tones[i] : i == (int)PersonTone.Dark ? 0x1C1B22 : 0x2C7F9E);
            }

            public ArtColor Tone(PersonTone tone) => _tones[(int)tone];
        }

        /// <summary>The teams' colours.</summary>
        public const int Red = 0xE3202C, Blue = 0x1E58E8;

        /// <summary>The share of their colours that shines at night: they stand among lanterns.</summary>
        public const float Lit = 0.62f;

        /// <summary>Somebody small is drawn at this scale: just tall enough to look over the wall.</summary>
        public const float Small = 0.82f;

        private const int Crimson = 0xB0121F, Oxblood = 0x5A1018, Navy = 0x18224A, Royal = 0x1540B4, White = 0xFAFAFF, Gold = 0xFFD23C, Sky = 0x7FD0FF;
        private const int Pale = 0xFFD2B8, Fair = 0xF6BE98, Tan = 0xDC9E70, Olive = 0xBD8458, Brown = 0x8E5C3C, Deep = 0x643E2A;
        private const int Black = 0x241C1C, Chestnut = 0x5E3418, Auburn = 0xA8481C, Blond = 0xF2CE68;

        // Top, bottom, accent, trim, hands, boots, skin, hair (dark and lens are everybody's)
        private static readonly Look[] Table =
        {
            // Red
            new Look(PersonShape.Puffy, 1f, 4, Red, Oxblood, Red, White, White, 0x2A2126, Tan, Black),
            new Look(PersonShape.Scarf, 0.98f, 1, Red, Oxblood, White, White, White, 0x2A2126, Fair, Chestnut),
            new Look(PersonShape.Snowsuit, Small, 3, Red, Red, Gold, White, White, 0x2A2126, Pale, Blond),
            new Look(PersonShape.Curls, 1f, 6, Red, Oxblood, Crimson, White, White, 0x2A2126, Brown, Black),
            new Look(PersonShape.FurCoat, 1.03f, 5, Red, Oxblood, White, White, White, 0x2A2126, Olive, Black),
            new Look(PersonShape.Snowsuit, Small * 1.06f, 1, Red, Red, White, White, Gold, 0x2A2126, Deep, Black),
            new Look(PersonShape.Jumper, 1f, 7, Red, Oxblood, White, White, White, 0x2A2126, Pale, Auburn),

            // Blue
            new Look(PersonShape.Puffy, 1.02f, 6, Blue, Navy, Blue, White, White, 0x1C2030, Pale, Auburn),
            new Look(PersonShape.Scarf, 1f, 0, Blue, Navy, White, White, White, 0x1C2030, Deep, Black),
            new Look(PersonShape.Snowsuit, Small * 1.04f, 1, Blue, Blue, White, White, Sky, 0x1C2030, Fair, Chestnut),
            new Look(PersonShape.Curls, 0.98f, 5, Blue, Navy, Royal, White, White, 0x1C2030, Tan, Chestnut),
            new Look(PersonShape.FurCoat, 1f, 2, Blue, Navy, White, White, White, 0x1C2030, Fair, Blond),
            new Look(PersonShape.Snowsuit, Small, 3, Blue, Blue, Gold, White, White, 0x1C2030, Brown, Black),
            new Look(PersonShape.Jumper, 1.02f, 4, Blue, Navy, White, White, White, 0x1C2030, Olive, Black)
        };

        public const int TeamSize = 7;

        private static ArtColor Rgb(int hex) => new ArtColor((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);

        public static int Count => Table.Length;

        public static Look Get(int look) => Table[look < 0 || look >= Table.Length ? 0 : look];

        /// <summary>
        /// Who stands at a place: the side's own by turns down the hill, so that nobody has a double within sight, from a
        /// different one for every river (turn: 0 to 1).
        /// </summary>
        public static int Of(int side, int place, double turn)
        {
            int at = ((int)(turn * TeamSize) + place / 2) % TeamSize;
            return (side < 0 ? 0 : TeamSize) + at;
        }
    }
}
