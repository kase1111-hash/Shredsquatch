namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// What a snow fox is doing, in the order a fox usually goes through it. A fox only ever moves
    /// forward through Alert, Hiding and Hidden; Bolting can come from any state before it, and
    /// Gone is final (the pooled fox waits for the next one).
    /// </summary>
    public enum FoxState
    {
        Standing,   // out in the open, sniffing the snow
        Trotting,   // ambling across the slope, nose down
        Alert,      // it has seen the rider: stopped, facing the rider, ears up
        Hiding,     // lying down and curling up, its coat taking on the snow
        Hidden,     // curled in the snow, blended in, still while the rider goes by
        Bolting,    // broke cover (or never hid): springing up and running off in a zig-zag
        Gone        // off the slope
    }
}
