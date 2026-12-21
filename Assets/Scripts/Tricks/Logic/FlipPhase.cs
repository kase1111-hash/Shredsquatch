namespace Shredsquatch.Tricks
{
    /// <summary>Where an air's flip is: not started, turning under a held push, finishing to the next upright after a release, or upright again.</summary>
    public enum FlipPhase { None = 0, Driving = 1, Finishing = 2, Upright = 3 }
}
