using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The HUD's and the results screen's words for the animals. Announcement titles stay short:
    /// the box is 880 px of 72 px capitals.
    /// </summary>
    public static class WildlifeText
    {
        /// <summary>A bear breaks into a run ahead: the chase is on.</summary>
        public const string BearTitle = "BEAR!";
        public const string BearSubtitle = "Ride it down. A throw trips it.";
        public const float BearSeconds = 3f;

        /// <summary>The rider caught up and tagged it.</summary>
        public const string TaggedTitle = "BEAR TAGGED!";
        public const float TaggedSeconds = 2.5f;

        /// <summary>"+2,000": what the tag paid, under its title (null when it paid nothing).</summary>
        public static string TaggedSubtitle(int points)
        {
            return points > 0 ? "+" + UiText.Number(points) : null;
        }

        /// <summary>
        /// The results' line for the bears a run tagged: "Tagged a bear!", "Tagged 2 bears!", or
        /// null for none.
        /// </summary>
        public static string BearsTagged(int count)
        {
            if (count <= 0) return null;
            if (count == 1) return "Tagged a bear!";
            return "Tagged " + UiText.Number(count) + " bears!";
        }
    }
}
