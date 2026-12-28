
namespace Shredsquatch.UI
{
    /// <summary>The words of the mountain that have a card in the glossary. Append only: a shot is found by its number.</summary>
    public enum MountainTerm
    {
        Arete, Bergschrund, Chimney, Col, Cornice, Couloir, Crevasse, Dihedral, Hoarfrost, Massif,
        Moat, Moraine, ObjectiveHazard, OffWidth, Scree, Serac, Spur, Talus, Verglas, WindSlab
    }

    /// <summary>One card of the glossary: a word, how to say it, what it is, where to meet it and what to mind.</summary>
    public readonly struct GlossaryCard
    {
        public readonly MountainTerm Term;
        /// <summary>Say: a plain respelling, the loud part in capitals. Care: a safety line for real mountains, or null.</summary>
        public readonly string Name, Say, What, Meet, Care;

        public GlossaryCard(MountainTerm term, string name, string say, string what, string meet, string care)
        {
            Term = term;
            Name = name;
            Say = say;
            What = what;
            Meet = meet;
            Care = care;
        }
    }

    /// <summary>
    /// The glossary's words, for a reader of about nine: our own, checked against several sources each. Plain letters
    /// only, as the font and the signs have no others. Engine-free.
    /// </summary>
    public static class GlossaryText
    {
        /// <summary>The most letters the page leaves room for.</summary>
        public const int MaxSay = 22, MaxWhat = 170, MaxMeet = 90, MaxCare = 90;

        /// <summary>The longest name, and with it the longest button.</summary>
        public const int MaxName = 18;

        public const string PageTitle = "MOUNTAIN GUIDE";
        public const string SayHead = "Say it: ";
        public const string MeetHead = "IN THE GAME";
        public const string CareHead = "STAY SAFE";

        /// <summary>
        /// The pictures: a JPG for each word, called as MountainTerm calls it, in a Resources folder. Unity takes
        /// a file with this ending as it is, so that nothing presses it a second time.
        /// </summary>
        public const string PictureFolder = "Glossary";
        public const string PictureEnding = ".bytes";
        public const int PictureWidth = 960, PictureHeight = 540;
        public const int MaxPictureBytes = 130 * 1000;

        /// <summary>What Resources.Load is asked for.</summary>
        public static string PictureOf(MountainTerm term) => PictureFolder + "/" + term;

        /// <summary>Every card, in the order of MountainTerm. Constant data, never changed at run time.</summary>
        public static readonly GlossaryCard[] Cards =
        {
            new GlossaryCard(MountainTerm.Arete, "ARETE", "uh-RET",
                "A thin, sharp ridge of rock, like the back of a dinosaur. It is what is left when glaciers grind away both sides of a mountain.",
                "The sharp, jagged top edge of the mountain over the mine.",
                "A real one drops away on both sides. Look at it, but keep off the top."),
            new GlossaryCard(MountainTerm.Bergschrund, "BERGSCHRUND", "BERK-shroont",
                "The big crack near the top of a glacier. It opens where the moving ice pulls away from the ice and snow stuck to the mountain above.",
                "The long crack across the top of the glacier. Jump it, or ride round the end!",
                "Snow can hide it. Only cross a glacier with a trained guide."),
            new GlossaryCard(MountainTerm.Chimney, "CHIMNEY", "CHIM-nee",
                "A tall crack in a rock wall, wide enough for a whole person to fit inside. Climbers go up it by pushing on both walls at once.",
                "A tall slot in the purple and orange walls you can ride between, on the open mountain.",
                "Climbing one takes a rope, a helmet and a teacher."),
            new GlossaryCard(MountainTerm.Col, "COL", "KOL, like doll",
                "The low gap in a ridge between two peaks. People use it to cross over to the other side, so some cols are called passes.",
                "The dip between the two tops of the mountain over the mine.",
                null),
            new GlossaryCard(MountainTerm.Cornice, "CORNICE", "KOR-niss",
                "A lip of snow that wind builds out over the edge of a ridge. It hangs over empty air, like a frozen wave.",
                "The curl of snow on top of the wall on your left as you ride down THE COULOIR.",
                "A real one can snap off under you. Never go on top of one or under one."),
            new GlossaryCard(MountainTerm.Couloir, "COULOIR", "kool-WAR",
                "A steep, narrow gully between walls of rock, often full of snow. The name comes from a French word for a corridor.",
                "THE COULOIR, 17 km down. Pick a gully and dodge the falling rocks!",
                "Falling rocks and avalanches use it too, and there is no room to dodge."),
            new GlossaryCard(MountainTerm.Crevasse, "CREVASSE", "kruh-VASS",
                "A deep crack in a glacier. The ice slides slowly downhill, and where it bends or stretches it splits open.",
                "All over the glacier, 10 km down. Flags on thin wands mark the edges.",
                "Snow can hide a real one. Only cross a glacier with a trained guide."),
            new GlossaryCard(MountainTerm.Dihedral, "DIHEDRAL", "dy-HEE-drul",
                "An inside corner in a rock wall, where two flat faces meet like the pages of an open book.",
                "An open-book corner in the purple and orange walls, a little way below the chimney.",
                null),
            new GlossaryCard(MountainTerm.Hoarfrost, "HOARFROST", "HOR-frost",
                "Feathery white ice that grows on twigs, grass and snow on cold, still nights. Water in the air turns straight into ice.",
                "The white feathers on the reeds and twigs beside the FROZEN LAKE.",
                "When new snow buries it, that layer can slip and start an avalanche."),
            new GlossaryCard(MountainTerm.Massif, "MASSIF", "ma-SEEF",
                "A big group of peaks joined together in one block, like a family of mountains standing shoulder to shoulder.",
                "The great mountain over the mine: many tops, one mountain.",
                null),
            new GlossaryCard(MountainTerm.Moat, "MOAT", "MOHT, like boat",
                "The gap between a bank of snow and a rock wall. The rock gets warm in the sun, and the snow next to it melts away.",
                "The dark gap at the foot of the purple and orange walls, where the snow stops short.",
                "The snow at its edge can be thin and hollow. Keep well back."),
            new GlossaryCard(MountainTerm.Moraine, "MORAINE", "muh-RAYN",
                "A ridge or heap of rocks and dirt that a glacier carried along and then dropped. Some show how far the ice once reached.",
                "The long bank of stones where the glacier ends. Watch it pop your board!",
                null),
            new GlossaryCard(MountainTerm.ObjectiveHazard, "OBJECTIVE HAZARD", "ub-JEK-tiv HAZ-urd",
                "A danger that comes from the mountain itself, like falling rocks, storms or avalanches. It is there however good you are.",
                "The falling rocks in THE COULOIR and the gusts in STORM MODE.",
                "You cannot switch it off, but you can pick a safer place or a safer day."),
            new GlossaryCard(MountainTerm.OffWidth, "OFF-WIDTH", "OFF-width",
                "A crack in the rock of an awkward size: too wide to jam your fist in, but too narrow to climb inside.",
                "A thin black crack in the purple and orange walls. No, you won't fit!",
                null),
            new GlossaryCard(MountainTerm.Scree, "SCREE", "SKREE",
                "A slope of small, loose stones that broke off the cliffs above. It slides and rattles under your feet.",
                "The fans of small stones at the foot of the walls in THE COULOIR.",
                "Each step can send stones rolling. Watch for people below you."),
            new GlossaryCard(MountainTerm.Serac, "SERAC", "suh-RAK",
                "A tower or block of ice, often as big as a house, standing where a glacier cracks and breaks apart.",
                "The leaning blue blocks on the glacier, 10 km down. Steer round them.",
                "They can topple with no warning at all. Never stop near one."),
            new GlossaryCard(MountainTerm.Spur, "SPUR", "SPUR, like fur",
                "A smaller ridge that runs down the side of a mountain, like a root growing out from a tree trunk.",
                "The ridges that run down the sides of the mountain over the mine.",
                null),
            new GlossaryCard(MountainTerm.Talus, "TALUS", "TAY-lus",
                "A pile of big broken rocks at the bottom of a cliff. They fell from the wall above. Smaller stones are called scree.",
                "The BOULDER FIELD, 12 km down. They are solid: aim for clear snow!",
                "Even big rocks can tip when you step on them. Go slowly."),
            new GlossaryCard(MountainTerm.Verglas, "VERGLAS", "vair-GLAH",
                "A thin, clear skin of ice on rock. It forms when rain or melted snow freezes, and it is so clear you can hardly see it.",
                "The clear, shiny ice on top of the big rock slabs. No grip at all!",
                "Rock that looks wet on a freezing day may be ice. Keep off it."),
            new GlossaryCard(MountainTerm.WindSlab, "WIND SLAB", "WIND slab",
                "A stiff layer of snow packed down by the wind. It often lies on softer snow, so the whole slab can crack and slide.",
                "The smooth snow with a crack across it, just below the mountain over the mine.",
                "Smooth, stiff snow below a ridge can crack and slide. Stay off it.")
        };

        public static GlossaryCard Of(MountainTerm term) => Cards[(int)term];
    }
}
