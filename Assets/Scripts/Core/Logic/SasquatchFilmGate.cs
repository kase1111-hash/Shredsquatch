namespace Shredsquatch.Core
{
    /// <summary>
    /// When the Sasquatch's own film is shown: the thank-you for a run that was ended by the coffee on Extreme,
    /// after its credits, every time it is done. Nothing a player can read before that lets on that there is
    /// one. No UnityEngine.
    /// </summary>
    public static class SasquatchFilmGate
    {
        /// <summary>Whether the film follows the credits of a run: its difficulty, and whether it has just been ended by the coffee.</summary>
        public static bool Wanted(Difficulty difficulty, bool beatenNow) => beatenNow && difficulty == Difficulty.Extreme;
    }
}
