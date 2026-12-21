using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The HUD's and the results' words for the business mogul. Announcement titles stay short:
    /// the box is 880 px of 72 px capitals, its subtitle 920 px of 30 px.
    /// </summary>
    public static class MogulText
    {
        /// <summary>The player bumped him and took his gold skis.</summary>
        public const string MuggedTitle = "MUGGED!";
        public const float MuggedSeconds = 2.5f;

        /// <summary>The points label that pops up over him (as the bear's "TAGGED!").</summary>
        public const string MuggedLabel = "MUGGED!";

        /// <summary>
        /// "+1,000 and his gold skis!" the first time in a run, "+1,000" after (the skis are
        /// won once); null when it paid nothing.
        /// </summary>
        public static string MuggedSubtitle(int points, bool goldSkis)
        {
            if (points <= 0) return goldSkis ? "His gold skis are yours!" : null;
            string paid = "+" + UiText.Number(points);
            return goldSkis ? paid + " and his gold skis!" : paid;
        }

        /// <summary>
        /// The results' line for the moguls a run mugged: "Mugged the business mogul!", "... twice!",
        /// "... 3 times!", or null for none.
        /// </summary>
        public static string Mugged(int count)
        {
            if (count <= 0) return null;
            if (count == 1) return "Mugged the business mogul!";
            if (count == 2) return "Mugged the business mogul twice!";
            return "Mugged the business mogul " + UiText.Number(count) + " times!";
        }
    }
}
