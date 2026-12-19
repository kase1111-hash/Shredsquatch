namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// Where a bear is in its meeting with the rider, from waiting ahead on the slope to gone.
    /// Not saved anywhere: add new states at the end.
    /// </summary>
    public enum BearState
    {
        Waiting,    // placed ahead, nose in the snow: the rider has not come close yet
        Startled,   // up on its hind legs with a huff as the rider comes: the chase is on
        Running,    // racing down the slope ahead of the rider
        Stumbling,  // a throw tripped it: chin in the snow for a moment
        Tagged,     // the rider rode into it: it tumbles, then sits up
        Leaving,    // the chase is over: it lopes off the line and away
        Gone        // off the slope (kept for the next meeting)
    }
}
