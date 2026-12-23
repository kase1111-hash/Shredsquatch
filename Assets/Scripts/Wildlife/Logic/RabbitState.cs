namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// What a rabbit is doing, in the order it goes through it. It may skip straight to Bolting
    /// from any state before it (a snowball, the Sasquatch, a rider creeping up), and Gone is
    /// final: the pooled rabbit waits for the next meeting.
    /// </summary>
    public enum RabbitState
    {
        Sitting,    // a grey loaf in the snow, nose twitching
        Alert,      // it has heard the board: up on its haunches, ears straight up
        Leading,    // dashing down the slope in front of the rider, from side to side
        Bolting,    // a sharp turn and off to one side
        Diving,     // one last hop, nose first into the snow
        Gone        // off the slope
    }
}
