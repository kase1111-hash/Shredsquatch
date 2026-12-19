namespace Shredsquatch.Wildlife
{
    /// <summary>What an elk herd is doing (ElkHerd.State), for the herd's own code, scripted use and tests.</summary>
    public enum ElkState
    {
        Grazing,    // heads down in the snow, a slow step now and then
        Watching,   // heads up, following the rider with their eyes as it goes by
        Fleeing,    // scattered: every elk galloping its own way
        Gone        // off the slope (or never placed)
    }
}
