namespace Shredsquatch.Npc
{
    /// <summary>
    /// The riders who share the slope, original characters in the spirit of the old ski films.
    /// The order is the tables' order (NpcArchetypes, NpcLines): first those the slope rolls for, then
    /// the ones who are placed (the business mogul and the ski patrol). Nothing saves these numbers.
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
        SchoolKid,      // small: oversized helmet and goggles, a ski-school bib, short skis
        Beginner,       // puffy coat, an inflatable duck round the waist, arms out, wobbling
        RetroRacer,     // striped speed suit with a start number, helmet, always in a tuck
        Dinosaur,       // a green dinosaur costume with orange spines and a tail, on a board
        SledKid,        // small: a bobble cap and a scarf, on a wooden sled with a rope to steer by
        TubeRider,      // puffy jacket and shades, laid back in a striped inflatable tube that never stops turning
        TobogganPair,   // a parent at the back of a long toboggan, a child in front with both arms up
        BusinessMogul,  // dark suit, white shirt, tie, slicked hair, shades, briefcase, gold skis (scheduled, never rolled)
        PatrolSkier,    // ski patrol: orange jacket with PATROL on the back, radio, black skis (scheduled, never rolled)
        PatrolSled      // ski patrol on a snowmobile with a turning beacon and a flag (scheduled, never rolled)
    }

    /// <summary>What a body stands or sits on, which is how it is posed (NpcPose).</summary>
    public enum NpcStyle
    {
        Skier,
        Boarder,

        /// <summary>Sat astride a snowmobile, hands on its bars. The machine is on the Board bone.</summary>
        Snowmobile,

        /// <summary>In boots on the snow or a floor: standing, walking, or sat on a bench. No archetype rides like this: it is for bodies built on foot.</summary>
        OnFoot,

        /// <summary>Sat on a small wooden sled, boots on its front bar, a rope in the hands. Sleds, tubes and toboggans are on the Board bone.</summary>
        Sled,

        /// <summary>Laid back in an inflatable tube, boots over its rim, a hand on each handle; the lot goes round (NpcPoseInput.Spin).</summary>
        Tube,

        /// <summary>Sat at the back of a toboggan with its rope in the hands. Who sits in front is part of the toboggan.</summary>
        Toboggan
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

        /// <summary>Voice number for ToyAudio.Shout: 0-7 (NpcVoices). The first seven characters and the business mogul have one each; the rest share the one that suits them.</summary>
        public readonly int Voice;

        /// <summary>Speech bubble colour, 0-1 RGB.</summary>
        public readonly float R, G, B;

        /// <summary>How fast it rides next to the others (multiplies its speed factor).</summary>
        public readonly float Pace;

        /// <summary>How far either side of its line it carves, metres.</summary>
        public readonly float Swing;

        /// <summary>How low it rides at cruising speed, 0 upright .. 1 deep crouch.</summary>
        public readonly float Crouch;

        /// <summary>How big it is next to the others: 1 for a grown-up, less for a child. Scales the whole body, skis included.</summary>
        public readonly float Size;

        /// <summary>How badly it keeps its balance, 0..1: arms out and wobbling (NpcPoseInput.Wobble).</summary>
        public readonly float Wobble;

        public NpcArchetypeInfo(NpcArchetype kind, string title, NpcStyle style, int voice,
            float r, float g, float b, float pace, float swing, float crouch,
            float size = 1f, float wobble = 0f)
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
            Size = size;
            Wobble = wobble;
        }

        public bool IsSkier => Style == NpcStyle.Skier;

        /// <summary>Out on a sled, a tube or a toboggan: sat low, with nothing to steer by between rocks and trees.</summary>
        public bool IsSledder => Style == NpcStyle.Sled || Style == NpcStyle.Tube || Style == NpcStyle.Toboggan;

        /// <summary>Sat on what it rides, so something slippery turns the lot round and nobody falls off (SlipRules).</summary>
        public bool IsSeated => IsSledder || Style == NpcStyle.Snowmobile;

        /// <summary>One of the ski patrol, on skis or on the snowmobile (placed by PatrolRules).</summary>
        public bool IsPatrol => Kind == NpcArchetype.PatrolSkier || Kind == NpcArchetype.PatrolSled;
    }

    public static class NpcArchetypes
    {
        /// <summary>Every archetype, the business mogul and the ski patrol included (sizes per-archetype tables).</summary>
        public const int Count = 17;

        /// <summary>
        /// The archetypes the slope rolls for (the first RoamingCount): the business mogul comes
        /// only when a mogul section places him (MogulRules) and the ski patrol when it is due
        /// (PatrolRules), never from Pick.
        /// </summary>
        public const int RoamingCount = 14;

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
            new NpcArchetypeInfo(NpcArchetype.SchoolKid, "Ski-School Kid", NpcStyle.Skier, 3,
                0.55f, 0.90f, 0.25f, 0.94f, 7.5f, 0.45f, 0.72f),
            new NpcArchetypeInfo(NpcArchetype.Beginner, "Wobbly Beginner", NpcStyle.Skier, 1,
                1.00f, 0.88f, 0.25f, 0.86f, 4.0f, 0.30f, 1f, 1f),
            new NpcArchetypeInfo(NpcArchetype.RetroRacer, "Retro Racer", NpcStyle.Skier, 5,
                0.55f, 0.35f, 0.95f, 1.07f, 3.5f, 0.60f),
            new NpcArchetypeInfo(NpcArchetype.Dinosaur, "Slope Dinosaur", NpcStyle.Boarder, 2,
                0.35f, 0.85f, 0.45f, 0.98f, 7.0f, 0.35f),
            new NpcArchetypeInfo(NpcArchetype.SledKid, "Sled Kid", NpcStyle.Sled, 3,
                1.00f, 0.36f, 0.30f, 0.93f, 3.5f, 0.35f, 0.72f),
            new NpcArchetypeInfo(NpcArchetype.TubeRider, "Tube Twirler", NpcStyle.Tube, 4,
                0.15f, 0.85f, 0.95f, 0.90f, 4.0f, 0.20f),
            new NpcArchetypeInfo(NpcArchetype.TobogganPair, "Toboggan Team", NpcStyle.Toboggan, 6,
                0.98f, 0.66f, 0.28f, 0.92f, 3.0f, 0.30f),
            new NpcArchetypeInfo(NpcArchetype.BusinessMogul, "Business Mogul", NpcStyle.Skier, 7,
                0.30f, 0.95f, 0.60f, 0.90f, 5.0f, 0.35f),
            new NpcArchetypeInfo(NpcArchetype.PatrolSkier, "Ski Patrol", NpcStyle.Skier, 0,
                1.00f, 0.42f, 0.10f, 0.95f, 5.0f, 0.25f),
            new NpcArchetypeInfo(NpcArchetype.PatrolSled, "Patrol Snowmobile", NpcStyle.Snowmobile, 6,
                1.00f, 0.42f, 0.10f, 0.95f, 4.0f, 0.20f)
        };

        public static NpcArchetypeInfo Get(NpcArchetype kind)
        {
            int index = (int)kind;
            if (index < 0 || index >= Table.Length) index = 0;
            return Table[index];
        }

        /// <summary>
        /// An archetype from a roll in [0, 1), skipping any in use (bit i of busyMask = archetype i)
        /// while a free one remains, so the slope shows a mix of characters. Without sledders, where they
        /// have no business (the high country's gullies, trees, moguls, jumps and thin ice), never one of them.
        /// </summary>
        public static NpcArchetype Pick(double roll, int busyMask, bool sledders = true)
        {
            int free = 0, any = 0;
            for (int i = 0; i < RoamingCount; i++)
            {
                if (!sledders && Table[i].IsSledder) continue;
                any++;
                if ((busyMask & (1 << i)) == 0) free++;
            }

            bool skipBusy = free > 0;
            int choices = skipBusy ? free : any;
            if (roll < 0) roll = 0;
            int pick = (int)(roll * choices);
            if (pick >= choices) pick = choices - 1;

            for (int i = 0; i < RoamingCount; i++)
            {
                if (!sledders && Table[i].IsSledder) continue;
                if (skipBusy && (busyMask & (1 << i)) != 0) continue;
                if (pick == 0) return (NpcArchetype)i;
                pick--;
            }

            return NpcArchetype.HotDogger;
        }
    }
}
