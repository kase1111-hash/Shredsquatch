using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The HUD's and the results' words for the Sasquatch chase. Announcement titles stay short:
    /// the box is 880 px of 72 px capitals, its subtitle 920 px of 30 px.
    /// </summary>
    public static class ChaseText
    {
        /// <summary>A Sasquatch comes on the scene.</summary>
        public const string SpawnTitle = "SASQUATCH!";
        public const string FirstSubtitle = "It's behind you. Don't crash.";
        public const string NextSubtitle = "Another one, and it's faster";
        public const float SpawnSeconds = 3.5f;

        /// <summary>
        /// What a rider who has never met it reads at each sign of it before it comes (FirstSigns), on the HUD's
        /// prompt panel: at the far roar, and at the footprints before the nearer one.
        /// </summary>
        public const string FarSign = "Something big is awake up there.";
        public const string NearSign = "Those are not elk tracks.";

        /// <summary>The rider got 1000 m clear and it lost the trail.</summary>
        public const string EscapedTitle = "ESCAPED!";

        /// <summary>The rider stayed out of its reach for ten minutes and it gave up.</summary>
        public const string GaveUpTitle = "IT GAVE UP!";

        /// <summary>How long an escape or a give-up is announced, seconds.</summary>
        public const float LostSeconds = 3f;

        /// <summary>
        /// Every ten kilometres: the bonus, and a faster Sasquatch from there. The title is longer
        /// than the box at the announcements' size, so it is written smaller (AnnounceRules.TitleSize).
        /// </summary>
        public const string SweatTitle = "YOU'VE WORKED UP A SWEAT";
        public const string SweatSubtitle = "Here's some points. Success is attractive.";
        public const float SweatSeconds = 4.5f;

        /// <summary>Under "WIPEOUT!" while a Sasquatch hunts.</summary>
        public const string WipeoutSubtitle = "It's coming!";

        /// <summary>"+3,000  It has lost your trail" ("It has lost your trail" when it paid nothing).</summary>
        public static string EscapedSubtitle(int points)
        {
            const string line = "It has lost your trail";
            return points > 0 ? "+" + UiText.Number(points) + "  " + line : line;
        }

        /// <summary>"+2,000  You outlasted it" ("You outlasted it" when it paid nothing).</summary>
        public static string GaveUpSubtitle(int points)
        {
            const string line = "You outlasted it";
            return points > 0 ? "+" + UiText.Number(points) + "  " + line : line;
        }

        /// <summary>
        /// The results' line for the Sasquatches a run shook off: "Escaped the Sasquatch!",
        /// "Escaped the Sasquatch 2 times!", "Outlasted the Sasquatch!", "Outlasted 2 Sasquatches!",
        /// "Shook off 3 Sasquatches!" for both kinds, or null for none.
        /// </summary>
        public static string News(int escapes, int giveUps)
        {
            if (escapes < 0) escapes = 0;
            if (giveUps < 0) giveUps = 0;
            if (escapes == 0 && giveUps == 0) return null;
            if (giveUps == 0)
                return escapes == 1 ? "Escaped the Sasquatch!" : "Escaped the Sasquatch " + UiText.Number(escapes) + " times!";
            if (escapes == 0)
                return giveUps == 1 ? "Outlasted the Sasquatch!" : "Outlasted " + UiText.Number(giveUps) + " Sasquatches!";
            return "Shook off " + UiText.Number(escapes + giveUps) + " Sasquatches!";
        }
    }
}
