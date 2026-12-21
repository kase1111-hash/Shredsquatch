namespace Shredsquatch.Npc
{
    /// <summary>
    /// The riders who share the slope, original characters in the spirit of the old ski films.
    /// The order is the voice number and the table order: append only.
    /// </summary>
    public enum NpcArchetype
    {
        HotDogger,      // neon one-piece, headband, mullet, red skis
        PowderBro,      // baggy flannel, beanie with goggles up, lime board
        Instructor,     // red jacket, white trousers, aviators, mullet and moustache
        LodgeSnob,      // gold jacket, fur hat, shades, white skis
        Rival,          // team suit, helmet, mirrored goggles, board
        OldTimer,       // wool jumper, bobble cap, beard, wooden skis
        SkiBunny,       // pastel one-piece, earmuffs, ponytail, board
        BusinessMogul   // dark suit, white shirt, tie, slicked hair, shades, briefcase, gold skis (scheduled, never rolled)
    }

    public enum NpcStyle
    {
        Skier,
        Boarder
    }

    /// <summary>The mood a line is said in. Same order as Toys.ShoutMood (that one needs the engine).</summary>
    public enum NpcMood
    {
        Chatter,
        Cheer,
        Angry,
        Scared
    }

    /// <summary>Who an archetype is: how it rides, sounds and shows up in a speech bubble.</summary>
    public sealed class NpcArchetypeInfo
    {
        public readonly NpcArchetype Kind;

        /// <summary>A short descriptive name (never shown as a real person's or film's name).</summary>
        public readonly string Title;

        public readonly NpcStyle Style;

        /// <summary>Voice number for ToyAudio.Shout: 0-7, one per archetype.</summary>
        public readonly int Voice;

        /// <summary>Speech bubble colour, 0-1 RGB.</summary>
        public readonly float R, G, B;

        /// <summary>How fast it rides next to the others (multiplies its speed factor).</summary>
        public readonly float Pace;

        /// <summary>How far either side of its line it carves, metres.</summary>
        public readonly float Swing;

        /// <summary>How low it rides at cruising speed, 0 upright .. 1 deep crouch.</summary>
        public readonly float Crouch;

        public NpcArchetypeInfo(NpcArchetype kind, string title, NpcStyle style, int voice,
            float r, float g, float b, float pace, float swing, float crouch)
        {
            Kind = kind;
            Title = title;
            Style = style;
            Voice = voice;
            R = r;
            G = g;
            B = b;
            Pace = pace;
            Swing = swing;
            Crouch = crouch;
        }

        public bool IsSkier => Style == NpcStyle.Skier;
    }

    public static class NpcArchetypes
    {
        /// <summary>Every archetype, the business mogul included (sizes per-archetype tables).</summary>
        public const int Count = 8;

        /// <summary>
        /// The archetypes the slope rolls for (the first RoamingCount): the business mogul comes
        /// only when a mogul section places him (MogulRules), never from Pick.
        /// </summary>
        public const int RoamingCount = 7;

        // Constant data, never changed at run time
        private static readonly NpcArchetypeInfo[] Table =
        {
            new NpcArchetypeInfo(NpcArchetype.HotDogger, "Neon Hot-Dogger", NpcStyle.Skier, 0,
                1.00f, 0.25f, 0.64f, 1.05f, 8.0f, 0.35f),
            new NpcArchetypeInfo(NpcArchetype.PowderBro, "Powder Bro", NpcStyle.Boarder, 1,
                1.00f, 0.55f, 0.10f, 0.97f, 7.0f, 0.40f),
            new NpcArchetypeInfo(NpcArchetype.Instructor, "Ski Instructor", NpcStyle.Skier, 2,
                0.92f, 0.14f, 0.14f, 0.95f, 6.0f, 0.25f),
            new NpcArchetypeInfo(NpcArchetype.LodgeSnob, "Lodge Snob", NpcStyle.Skier, 3,
                1.00f, 0.78f, 0.20f, 0.92f, 5.0f, 0.20f),
            new NpcArchetypeInfo(NpcArchetype.Rival, "Team Rival", NpcStyle.Boarder, 4,
                0.20f, 0.45f, 1.00f, 1.06f, 5.0f, 0.50f),
            new NpcArchetypeInfo(NpcArchetype.OldTimer, "Old-Timer", NpcStyle.Skier, 5,
                0.25f, 0.70f, 0.35f, 0.88f, 5.5f, 0.15f),
            new NpcArchetypeInfo(NpcArchetype.SkiBunny, "Ski Bunny", NpcStyle.Boarder, 6,
                0.85f, 0.55f, 1.00f, 0.96f, 6.5f, 0.30f),
            new NpcArchetypeInfo(NpcArchetype.BusinessMogul, "Business Mogul", NpcStyle.Skier, 7,
                0.30f, 0.95f, 0.60f, 0.90f, 5.0f, 0.35f)
        };

        public static NpcArchetypeInfo Get(NpcArchetype kind)
        {
            int index = (int)kind;
            if (index < 0 || index >= Table.Length) index = 0;
            return Table[index];
        }

        /// <summary>
        /// An archetype from a roll in [0, 1), skipping any in use (bit i of busyMask = archetype i)
        /// while a free one remains, so the slope shows a mix of characters.
        /// </summary>
        public static NpcArchetype Pick(double roll, int busyMask)
        {
            int free = 0;
            for (int i = 0; i < RoamingCount; i++)
            {
                if ((busyMask & (1 << i)) == 0) free++;
            }

            bool skipBusy = free > 0;
            int choices = skipBusy ? free : RoamingCount;
            if (roll < 0) roll = 0;
            int pick = (int)(roll * choices);
            if (pick >= choices) pick = choices - 1;

            for (int i = 0; i < RoamingCount; i++)
            {
                if (skipBusy && (busyMask & (1 << i)) != 0) continue;
                if (pick == 0) return (NpcArchetype)i;
                pick--;
            }

            return NpcArchetype.HotDogger;
        }
    }
}
