namespace Shredsquatch.UI
{
    /// <summary>Who an announcement (the HUD's big centre text) is for. Append only.</summary>
    public enum AnnounceSource
    {
        General,    // the rider's own moments: a new best, the coin bonus, a wipeout
        Sasquatch,  // the Sasquatch: it has appeared, or it is coming for a rider who fell
        Wildlife,   // the animals: a bear breaking into a run, a bear tagged
        Course      // the course: a section's banner, or a rider met in one
    }

    /// <summary>
    /// The HUD has one announcement slot, and the last line wins it, with one exception: an
    /// animal's or the course's line never covers the Sasquatch's while that is still up. It is
    /// dropped, not held back: the bear meter, the hint and the animals' own sounds carry an
    /// animal's moment, and the course announcer tries again.
    /// </summary>
    public static class AnnounceRules
    {
        /// <summary>
        /// A bold capital of the HUD's font runs about this share of the font size wide, a little
        /// over what the ten-kilometre line measures (0.63), so its words end inside their box.
        /// </summary>
        public const float CapitalEm = 0.64f;

        /// <summary>
        /// The font size a title of this many capitals is written at: the layout's own size when
        /// it fits the box's width, else the largest that does.
        /// </summary>
        public static int TitleSize(int layoutSize, float boxWidth, int length)
        {
            if (length <= 0 || boxWidth <= 0f) return layoutSize;
            int fits = (int)(boxWidth / (CapitalEm * length));
            if (fits < 1) fits = 1;
            return fits < layoutSize ? fits : layoutSize;
        }

        /// <summary>
        /// Whether a new line from <paramref name="incoming"/> may take the slot, given whether a
        /// line is up and who that one is for.
        /// </summary>
        public static bool MayReplace(bool announcing, AnnounceSource current, AnnounceSource incoming)
        {
            if (!announcing) return true;
            return !(current == AnnounceSource.Sasquatch
                && (incoming == AnnounceSource.Wildlife || incoming == AnnounceSource.Course));
        }
    }
}
