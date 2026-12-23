using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Lake
{
    /// <summary>The clothes of everybody on skates, whatever their colours: one mesh each (NpcArt.BuildSkater).</summary>
    public enum RinkShape
    {
        /// <summary>A quilted coat and a beanie: the teacher.</summary>
        Coach,
        /// <summary>A snowsuit and a bobble cap, for somebody small.</summary>
        Kid,
        /// <summary>A close top and a short skirt that stands out, hair up.</summary>
        Star,
        /// <summary>A coat with a long scarf and a bobble cap.</summary>
        Scarf,
        /// <summary>A banded jumper, a headband and a ponytail.</summary>
        Jumper,
        /// <summary>A snowsuit, and a penguin on runners to hold on to.</summary>
        Learner,
        /// <summary>Hockey: a big jersey with a number, a helmet and a stick.</summary>
        Centre,
        LeftWing,
        RightWing,
        /// <summary>Hockey: the big pads, the mitt and the wide stick.</summary>
        Goalie
    }

    /// <summary>
    /// Everybody who skates on the lake: a shape, a row of colours, how big and how they sound, with the
    /// colours by PersonTone as the people of the town have theirs. The two hockey teams are one bright red and one bright blue
    /// from helmet to socks, so who plays with whom is plain from far off.
    /// </summary>
    public static class RinkLooks
    {
        public const int ShapeCount = (int)RinkShape.Goalie + 1;

        public readonly struct Look
        {
            public readonly RinkShape Shape;
            public readonly float Size;
            /// <summary>Voice number for ToyAudio.Shout: 0-7 (NpcVoices).</summary>
            public readonly int Voice;
            private readonly ArtColor[] _tones;

            public Look(RinkShape shape, float size, int voice, params int[] tones)
            {
                Shape = shape;
                Size = size;
                Voice = voice;
                _tones = new ArtColor[PersonLooks.ToneCount];
                for (int i = 0; i < _tones.Length; i++) _tones[i] = Rgb(i < tones.Length ? tones[i] : i == (int)PersonTone.Dark ? 0x1C1B22 : 0x8FD3E8);
            }

            public ArtColor Tone(PersonTone tone) => _tones[(int)tone];
        }

        internal static ArtColor Rgb(int hex)
        {
            return new ArtColor((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        }

        /// <summary>The teams' colours: red goes down the hill, blue up it.</summary>
        public const int Red = 0xE3202C, Blue = 0x1E58E8;

        private const float Kid = PersonLooks.KidSize;
        private const int Pale = 0xFFD2B8, Fair = 0xF6BE98, Tan = 0xDC9E70, Olive = 0xBD8458, Brown = 0x8E5C3C, Deep = 0x643E2A;
        private const int Black = 0x241C1C, Chestnut = 0x5E3418, Auburn = 0xA8481C, Blond = 0xF2CE68;
        private const int White = 0xFAFAFF, Navy = 0x18224A, Oxblood = 0x5A1018, Orange = 0xFF8A1E;

        // Top, bottom, accent, trim, hands, boots, skin, hair, dark, lens
        private static readonly Look[] Table =
        {
            // The teachers: orange, to be found by small people
            new Look(RinkShape.Coach, 1f, 1, 0xFF7A1E, 0x2B3550, 0x2B3550, White, White, White, Tan, Black),
            new Look(RinkShape.Coach, 1.02f, 6, 0xFF7A1E, 0x3A3F5A, 0x18A08A, White, White, 0x2A2A34, Brown, Black),

            // The children behind them
            new Look(RinkShape.Kid, Kid, 3, 0xFFD02E, 0xFFD02E, 0xE8413B, White, 0x2F7DE0, White, Fair, Blond),
            new Look(RinkShape.Kid, Kid * 1.05f, 1, 0x8A55EE, 0x8A55EE, 0x5BE38A, White, 0x5BE38A, 0x2E2940, Brown, Black),
            new Look(RinkShape.Kid, Kid * 0.95f, 3, 0xFF5C9D, 0xFF5C9D, 0x4AC8FF, White, 0x4AC8FF, White, Pale, Auburn),
            new Look(RinkShape.Kid, Kid, 4, 0x1FC0AE, 0x1FC0AE, 0xFF8A2B, White, 0xFF8A2B, 0x263044, Tan, Black),
            new Look(RinkShape.Kid, Kid * 1.08f, 1, 0x3E8BFF, 0x3E8BFF, 0xFFD02E, White, 0xFFD02E, White, Deep, Black),

            // The ones who can really skate
            new Look(RinkShape.Star, 0.99f, 7, 0xC22BB8, 0x33244E, 0xF26BE0, White, White, White, Fair, Chestnut),
            new Look(RinkShape.Star, 1f, 5, 0x1693C8, 0x1C2C52, 0x6FE3FF, White, White, White, Deep, Black),

            // Out for the day
            new Look(RinkShape.Scarf, 1f, 0, 0x2F9E58, 0x3A3F5A, 0xFFC02E, White, 0xFFC02E, 0x5A3A26, Fair, Chestnut),
            new Look(RinkShape.Scarf, 0.97f, 5, 0xD2455A, 0x2B2E40, 0xF7E6C8, White, 0xF7E6C8, White, Olive, Black),
            new Look(RinkShape.Jumper, 0.97f, 1, 0x3557C8, 0x4B3C58, 0xFFFFFF, White, 0xFF7FA8, White, Tan, Chestnut),
            new Look(RinkShape.Jumper, 1.02f, 2, 0xE08A1E, 0x33466E, 0x7A2E1E, White, 0x33466E, 0x2A2A34, Brown, Black),

            // Learning, with the penguin (black, white and an orange beak: its colours are the dark, the trim and the lens)
            new Look(RinkShape.Learner, Kid * 0.98f, 4, 0xF2503C, 0xF2503C, 0xFFE05A, White, 0xFFE05A, White, Pale, Auburn, 0x1D2230, Orange),
            new Look(RinkShape.Learner, Kid * 1.04f, 3, 0x46B8F0, 0x46B8F0, 0xFF6FA5, White, 0xFF6FA5, White, Brown, Black, 0x1D2230, Orange),

            // Red
            new Look(RinkShape.Centre, 1f, 0, Red, Oxblood, Red, White, 0x2A2126, 0x2A2126, Fair, Auburn),
            new Look(RinkShape.LeftWing, 0.96f, 1, Red, Oxblood, Red, White, 0x2A2126, 0x2A2126, Brown, Black),
            new Look(RinkShape.RightWing, 1.03f, 6, Red, Oxblood, Red, White, 0x2A2126, 0x2A2126, Tan, Black),
            new Look(RinkShape.Goalie, 1f, 2, Red, Oxblood, Red, White, 0xC98A4A, 0x2A2126, Pale, Blond),

            // Blue
            new Look(RinkShape.Centre, 0.97f, 5, Blue, Navy, Blue, White, 0x1C2030, 0x1C2030, Olive, Black),
            new Look(RinkShape.LeftWing, 1.02f, 4, Blue, Navy, Blue, White, 0x1C2030, 0x1C2030, Pale, Auburn),
            new Look(RinkShape.RightWing, 1f, 7, Blue, Navy, Blue, White, 0x1C2030, 0x1C2030, Deep, Black),
            new Look(RinkShape.Goalie, 1.02f, 0, Blue, Navy, Blue, White, 0xC98A4A, 0x1C2030, Tan, Chestnut)
        };

        private const int CoachAt = 0, KidAt = 2, StarAt = 7, ScarfAt = 9, JumperAt = 11, LearnerAt = 13, RedAt = 15, BlueAt = 19;

        public static int Count => Table.Length;

        public static Look Get(int look) => Table[look < 0 || look >= Table.Length ? 0 : look];

        /// <summary>The look of the member-th of a group (SkaterGroupPlan.LookSeed): nobody in a group is dressed like another.</summary>
        public static int OfSkater(SkaterRole role, int member, int seed)
        {
            switch (role)
            {
                case SkaterRole.Teacher: return CoachAt + seed % (KidAt - CoachAt);
                case SkaterRole.Star: return StarAt + seed % (ScarfAt - StarAt);
                case SkaterRole.Learner: return LearnerAt + seed % (RedAt - LearnerAt);
                case SkaterRole.Parent: return member == 0 ? ScarfAt + seed % (JumperAt - ScarfAt) : JumperAt + seed / 2 % (LearnerAt - JumperAt);
                default: return KidAt + (seed + member) % (StarAt - KidAt);
            }
        }

        /// <summary>The look of a hockey player: team 0 red, 1 blue; slot 0 the centre, 1 and 2 the wings.</summary>
        public static int OfPlayer(int team, int slot, bool keeper)
        {
            return (team == 0 ? RedAt : BlueAt) + (keeper ? 3 : slot);
        }
    }
}
