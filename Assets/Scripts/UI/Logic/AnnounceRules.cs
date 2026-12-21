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
