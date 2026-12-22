namespace Shredsquatch.Player
{
    /// <summary>What is over the rider's head inside a building's footprint. The strictest one wins where two overlap.</summary>
    public enum IndoorKind
    {
        /// <summary>Between walls or on a roof, under the open sky: the chase view as outside.</summary>
        OpenAir = 0,
        /// <summary>Under a roof high enough for the chase view to stay beneath it.</summary>
        HighRoof = 1,
        /// <summary>Under a low ceiling: the view goes to first person until the rider is out.</summary>
        LowRoof = 2
    }
}
