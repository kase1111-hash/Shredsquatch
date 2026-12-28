using Shredsquatch.Art;

namespace Shredsquatch.Npc
{
    /// <summary>Whose words somebody has (PersonLines).</summary>
    public enum PersonCast
    {
        Town,
        Lodge,
        Shopkeeper,
        Kid
    }

    /// <summary>A person's clothes, whatever their colours: one mesh each (NpcArt.BuildPerson).</summary>
    public enum PersonShape
    {
        /// <summary>A coat with a long scarf, a bobble cap.</summary>
        Scarf,
        /// <summary>A quilted puffy coat, a beanie over scruffy hair.</summary>
        Puffy,
        /// <summary>A coat with a big fur collar and a fur hat.</summary>
        FurCoat,
        /// <summary>A banded jumper, a headband and a ponytail.</summary>
        Jumper,
        /// <summary>A checked shirt, a flat cap and a beard.</summary>
        Flannel,
        /// <summary>A striped jacket and a big head of curls.</summary>
        Curls,
        /// <summary>A scarf, a bun and round glasses.</summary>
        Granny,
        /// <summary>A snowsuit with a fluffy collar and a bobble cap, for somebody small.</summary>
        Snowsuit,
        /// <summary>An apron over a jumper, a moustache.</summary>
        Apron,
        /// <summary>An apron, a baker's cap and a bun.</summary>
        Baker,
        /// <summary>A suit and a tie, hair combed back.</summary>
        Concierge,
        /// <summary>A bath robe with a belt, hair up.</summary>
        Robe,
        /// <summary>Bare arms, a towel round the neck and, in the snow, a bobble cap.</summary>
        Bather,
        /// <summary>A jumper and a bobble cap in stripes, round dark glasses, a beard, a rucksack with a stick: somebody who hides (HikerLayout).</summary>
        Hiker,
        /// <summary>Bare arms, a towel round the neck and a tall felt hat against the steam (the resort's hot springs).</summary>
        Soaker,
        /// <summary>A red coat with white trim over a round belly, a wide belt, a hat with a bobble and a great white beard: Santa, in the light show.</summary>
        Santa,
        /// <summary>A tunic with a jagged collar and hem, a tall pointed hat with a bell, pointed ears: an elf at work.</summary>
        Elf,
        /// <summary>A jumper with two bands and a roll neck, a plain wool hat, round clear glasses: Chris, in the lodge (DogStory).</summary>
        Chris
    }

    /// <summary>The colours of a person's palette: a shape's parts are named after them.</summary>
    public enum PersonTone
    {
        Top,
        Bottom,
        Accent,
        Trim,
        Hands,
        Boots,
        Skin,
        Hair,
        Dark,
        Lens
    }

    /// <summary>
    /// The people of the town and the lodge: a shape, a row of the palette, how big, how they sound and
    /// whose words they have. A look's number is its row, so a body is one mesh a shape and one small
    /// material a look: one draw each, every colour of everybody in one little texture.
    /// </summary>
    public static class PersonLooks
    {
        public const int ShapeCount = (int)PersonShape.Chris + 1;
        public const int ToneCount = (int)PersonTone.Lens + 1;

        /// <summary>A child's size against a grown-up's.</summary>
        public const float KidSize = 0.72f;

        public readonly struct Look
        {
            public readonly PersonShape Shape;
            public readonly PersonCast Cast;
            /// <summary>Drawn at this scale.</summary>
            public readonly float Size;
            /// <summary>Voice number for ToyAudio.Shout: 0-7 (NpcVoices).</summary>
            public readonly int Voice;
            private readonly ArtColor[] _tones;

            public Look(PersonShape shape, PersonCast cast, float size, int voice, params int[] tones)
            {
                Shape = shape;
                Cast = cast;
                Size = size;
                Voice = voice;
                _tones = new ArtColor[ToneCount];
                for (int i = 0; i < _tones.Length; i++) _tones[i] = i < tones.Length ? Rgb(tones[i]) : i == (int)PersonTone.Dark ? Rgb(0x1C1B22) : Rgb(0x2C7F9E);
            }

            public ArtColor Tone(PersonTone tone) => _tones[(int)tone];

            private static ArtColor Rgb(int hex)
            {
                return new ArtColor((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
            }
        }

        private const int Pale = 0xFFD2B8, Fair = 0xF6BE98, Tan = 0xDC9E70, Olive = 0xBD8458, Brown = 0x8E5C3C, Deep = 0x643E2A;
        private const int Black = 0x241C1C, Chestnut = 0x5E3418, Auburn = 0xA8481C, Blond = 0xF2CE68, Silver = 0xDCDEE6;

        // Top, bottom, accent, trim, hands, boots, skin, hair (dark and lens are everybody's)
        private static readonly Look[] Table =
        {
            // The town
            new Look(PersonShape.Scarf, PersonCast.Town, 1f, 0, 0x2A7BD8, 0x3A3F5A, 0xFF7A1E, 0xFFFFFF, 0xFF7A1E, 0x5A3A26, Fair, Chestnut),
            new Look(PersonShape.Scarf, PersonCast.Town, 0.97f, 1, 0xB43AC8, 0x2B2E40, 0x35E0C0, 0xFFF2C8, 0x35E0C0, 0x37323E, Deep, Black),
            new Look(PersonShape.Puffy, PersonCast.Town, 1f, 4, 0xF2B71E, 0x394B66, 0xE2402E, 0x2B2F3C, 0x2B2F3C, 0x2B2F3C, Tan, Black),
            new Look(PersonShape.Puffy, PersonCast.Town, 1.03f, 6, 0x24A867, 0x4C3B30, 0xF4F4FF, 0xFFD23C, 0xFFD23C, 0x5B4028, Brown, Black),
            new Look(PersonShape.Puffy, PersonCast.Town, 0.96f, 3, 0xFF5FA2, 0x5A3FA0, 0x4FD6FF, 0xFFFFFF, 0xFFFFFF, 0x3A3140, Pale, Auburn),
            new Look(PersonShape.FurCoat, PersonCast.Town, 1f, 5, 0x9C2338, 0x2A2530, 0xF3E3C3, 0xF3E3C3, 0x2A2530, 0x2A2530, Fair, Silver),
            new Look(PersonShape.Jumper, PersonCast.Town, 0.98f, 1, 0xE9443A, 0x33466E, 0xFFFFFF, 0xFFFFFF, 0x2E8B57, 0x6B4326, Tan, Chestnut),
            new Look(PersonShape.Flannel, PersonCast.Town, 1.04f, 2, 0x2F8F7B, 0x5B4632, 0x7A5030, 0x5B4632, 0xB98448, 0x4A2F1C, Fair, Auburn),
            new Look(PersonShape.Flannel, PersonCast.Town, 1f, 6, 0xC9482A, 0x35405A, 0x35405A, 0x35405A, 0x8A5A34, 0x3A2A20, Deep, Black),
            new Look(PersonShape.Curls, PersonCast.Town, 0.98f, 3, 0xFF8A2B, 0x3B3560, 0xFFE46B, 0xFFFFFF, 0xFFE46B, 0x3B2C28, Brown, Black),
            new Look(PersonShape.Granny, PersonCast.Town, 0.92f, 5, 0x6F5AD6, 0x54507A, 0xFFC1DB, 0xFFFFFF, 0xFFC1DB, 0x4A3B52, Pale, Silver),

            // The lodge's guests
            new Look(PersonShape.Jumper, PersonCast.Lodge, 1f, 7, 0x2458B8, 0xE9E3D4, 0xFFD54A, 0xFFFFFF, 0xFFD54A, 0x7A4E2C, Pale, Blond),
            new Look(PersonShape.Jumper, PersonCast.Lodge, 0.97f, 1, 0x1F9A8A, 0x2F2A3E, 0xFFB08A, 0xFFFFFF, 0xFFB08A, 0x5A3A26, Brown, Black),
            new Look(PersonShape.FurCoat, PersonCast.Lodge, 0.98f, 7, 0xF2F0FF, 0x7B3FA0, 0xC8A070, 0xC8A070, 0x7B3FA0, 0x6B4326, Olive, Black),
            new Look(PersonShape.Curls, PersonCast.Lodge, 1f, 4, 0x3FA9F5, 0x4B4038, 0xFF4F6D, 0xFFFFFF, 0xFF4F6D, 0x4B3324, Fair, Auburn),
            new Look(PersonShape.Granny, PersonCast.Lodge, 0.92f, 5, 0xD8475E, 0x6B5046, 0xFFF0C0, 0xFFFFFF, 0xFFF0C0, 0x5A3F36, Olive, Silver),
            new Look(PersonShape.Flannel, PersonCast.Lodge, 1.03f, 2, 0x4F7D3A, 0x6A5138, 0xC9A060, 0x6A5138, 0xC9A060, 0x4A3222, Tan, Silver),
            new Look(PersonShape.Robe, PersonCast.Lodge, 0.98f, 7, 0xF6F4FF, 0xF6F4FF, 0x4FC3E8, 0xFFFFFF, Tan, 0xFF9AC0, Tan, Chestnut),
            new Look(PersonShape.Bather, PersonCast.Lodge, 1f, 0, Fair, 0xFF6A3D, 0xE23B4E, Fair, Fair, Fair, Fair, Chestnut),
            new Look(PersonShape.Bather, PersonCast.Lodge, 0.97f, 1, Brown, 0x2FB8C9, 0xFFC93C, Brown, Brown, Brown, Brown, Black),

            // Behind a counter, or at its door
            new Look(PersonShape.Concierge, PersonCast.Shopkeeper, 1f, 6, 0x7A1F2E, 0x26232C, 0xF0C24A, 0xFFFFFF, 0xFFFFFF, 0x1E1B22, Olive, Black),
            new Look(PersonShape.Apron, PersonCast.Shopkeeper, 1.02f, 2, 0xE8E2D2, 0x3E4A62, 0x2E8B57, 0xFFFFFF, Fair, 0x4A3222, Fair, Chestnut),
            new Look(PersonShape.Apron, PersonCast.Shopkeeper, 1f, 0, 0xD94F3A, 0x35343E, 0x2B4C8C, 0xFFE9A8, Deep, 0x33261E, Deep, Black),
            new Look(PersonShape.Baker, PersonCast.Shopkeeper, 0.97f, 7, 0x7FB6E8, 0x4C4668, 0xFFF6E6, 0xFFFFFF, Pale, 0x6B4326, Pale, Auburn),
            new Look(PersonShape.Baker, PersonCast.Shopkeeper, 0.98f, 1, 0xF5A8B8, 0x5A4038, 0xFFF6E6, 0xFFFFFF, Tan, 0x5A3A26, Tan, Black),

            // Small
            new Look(PersonShape.Snowsuit, PersonCast.Kid, KidSize, 3, 0xFFCE2E, 0xFFCE2E, 0xE8413B, 0xFFFFFF, 0x2F7DE0, 0x2F7DE0, Fair, Blond),
            new Look(PersonShape.Snowsuit, PersonCast.Kid, KidSize * 1.06f, 1, 0x7D4FE0, 0x7D4FE0, 0x5BE38A, 0xFFFFFF, 0x5BE38A, 0x2E2940, Brown, Black),
            new Look(PersonShape.Snowsuit, PersonCast.Kid, KidSize * 0.95f, 3, 0xFF5C8D, 0xFF5C8D, 0x4AC8FF, 0xFFFFFF, 0x4AC8FF, 0xFFFFFF, Pale, Auburn),
            new Look(PersonShape.Snowsuit, PersonCast.Kid, KidSize, 4, 0x1FB5A6, 0x1FB5A6, 0xFF8A2B, 0xFFFFFF, 0xFF8A2B, 0x263044, Tan, Black),

            // The hiker, in the Lost Hiker's own colours (RiderGearArt): there is only the one
            new Look(PersonShape.Hiker, PersonCast.Town, 1f, 6, 0xF5F2EB, 0x3857AD, 0xDB1A24, 0x786138, 0x6B4529, 0x754724, Fair, 0x803D1A, 0x1F1714, 0x0F0F14),

            // More for the hot springs, with a hat against the steam but for the one
            new Look(PersonShape.Soaker, PersonCast.Lodge, 1f, 7, Pale, 0x7A4FD0, 0xFFE46B, 0xE9443A, Pale, Pale, Pale, Silver),
            new Look(PersonShape.Soaker, PersonCast.Lodge, 1.03f, 2, Olive, 0x2E8B57, 0xF4F4FF, 0xFF8A2B, Olive, Olive, Olive, Black),
            new Look(PersonShape.Soaker, PersonCast.Lodge, 0.97f, 4, Deep, 0xFF5FA2, 0x4FD6FF, 0xFFD23C, Deep, Deep, Deep, Black),
            new Look(PersonShape.Bather, PersonCast.Lodge, 0.98f, 3, Deep, 0xFFC93C, 0x35E0C0, Deep, Deep, Deep, Deep, Black),
            // The North Pole's own (LightShowLayout): Santa, then his elves
            new Look(PersonShape.Santa, PersonCast.Town, 1.05f, 2, 0xD8202A, 0xC41C26, 0xFFC93C, 0xFFFFFF, 0xFFFFFF, 0x1E1B22, Fair, 0xFAFAFF),
            new Look(PersonShape.Elf, PersonCast.Town, 0.82f, 3, 0x1FA34A, 0xD8202A, 0xE8303A, 0xFFD23C, 0xFFFFFF, 0xE8303A, Fair, Auburn),
            new Look(PersonShape.Elf, PersonCast.Town, 0.8f, 4, 0xE23440, 0x1C8A40, 0x2FBF5B, 0xFFD23C, 0xFFFFFF, 0x2FBF5B, Brown, Black),
            new Look(PersonShape.Elf, PersonCast.Town, 0.84f, 1, 0x7B45D8, 0xFFB62E, 0xFFC93C, 0xFFFFFF, 0xFFC93C, 0xFFC93C, Tan, Chestnut),
            new Look(PersonShape.Elf, PersonCast.Town, 0.81f, 7, 0x2F9FE8, 0xF4F4FF, 0xFF6FA8, 0xFFFFFF, 0xFF6FA8, 0xFF6FA8, Pale, Blond),

            // At work at the top of the mountain (SummitPeopleLayout): the lift attendant, the ski patroller and the ski teacher
            new Look(PersonShape.Puffy, PersonCast.Lodge, 1.02f, 2, 0xFF6A14, 0x26344A, 0x1FC2B4, 0xFFFFFF, 0x1FC2B4, 0x2B2F3C, Tan, Chestnut),
            new Look(PersonShape.Puffy, PersonCast.Lodge, 1.04f, 6, 0xD8202A, 0x24262E, 0xFFFFFF, 0xFFFFFF, 0x24262E, 0x24262E, Deep, Black),
            new Look(PersonShape.Puffy, PersonCast.Lodge, 0.98f, 1, 0x2A6BD8, 0x2A3350, 0xFFD23C, 0xFFFFFF, 0xFFD23C, 0x3A3140, Fair, Blond),

            // Chris, by the rug in the lodge's hall: there is only the one
            new Look(PersonShape.Chris, PersonCast.Lodge, 1.02f, 4, 0x5E7355, 0x3C4358, 0x9C5A3C, 0xD9CDB4, 0x6B4A33, 0x4F3524, Fair, 0x8A7C70, 0x3A2C26, 0xF9CDAF)
        };

        public static int Count => Table.Length;

        // Where each cast's looks begin (the bathers and the concierge are asked for by name)
        private const int LodgeFrom = 11, RobeAt = 17, BatherAt = 18, ConciergeAt = 20, KeeperFrom = 21, KidFrom = 25, KidTo = 29;

        /// <summary>The robe at the hot tub, the first of the two in it, and the one at the front desk.</summary>
        public const int Robe = RobeAt, FirstBather = BatherAt, Bathers = ConciergeAt - BatherAt, Concierge = ConciergeAt;

        /// <summary>The hiker in red and white stripes: never picked, only HikerLayout puts him anywhere.</summary>
        public const int Hiker = KidTo;

        /// <summary>The first of those who are only ever in a hot spring, after the hiker, and how many there are.</summary>
        public const int FirstSoaker = Hiker + 1, Soakers = 4;

        /// <summary>Santa: never picked, he is only in his sleigh (Sleighs.SleighDirector).</summary>
        public const int Santa = FirstSoaker + Soakers;

        private const int ElfFrom = Santa + 1, ElfTo = ElfFrom + 4;

        /// <summary>The lift attendant, the ski patroller and the ski teacher at the start: never picked, asked for by name.</summary>
        public const int LiftAttendant = ElfTo, SkiPatroller = ElfTo + 1, SkiTeacher = ElfTo + 2;

        /// <summary>Chris, in the lodge: never picked, only LodgePeopleLayout puts him anywhere.</summary>
        public const int Chris = SkiTeacher + 1;

        /// <summary>Santa and his elves stand among thousands of bulbs at full night: this share of their colours shines, as everything's does there (LightShowPalette).</summary>
        public const float LampLit = 0.3f;

        /// <summary>Whether a look is one of those.</summary>
        public static bool IsLampLit(int look) => look >= Santa && look < ElfTo;

        /// <summary>One of Santa's elves for a roll of 0 to 1.</summary>
        public static int PickElf(double roll) => Range(ElfFrom, ElfTo, roll);

        public static Look Get(int look)
        {
            return Table[look >= 0 && look < Table.Length ? look : 0];
        }

        /// <summary>One of a cast's looks for a roll of 0 to 1: guests in their coats, keepers in their aprons.</summary>
        public static int Pick(PersonCast cast, double roll)
        {
            switch (cast)
            {
                case PersonCast.Lodge: return Range(LodgeFrom, RobeAt, roll);
                case PersonCast.Shopkeeper: return Range(KeeperFrom, KidFrom, roll);
                case PersonCast.Kid: return Range(KidFrom, KidTo, roll);
                default: return Range(0, LodgeFrom, roll);
            }
        }

        private static int Range(int from, int to, double roll)
        {
            int pick = from + (int)(roll * (to - from));
            return pick < from ? from : pick >= to ? to - 1 : pick;
        }
    }
}
