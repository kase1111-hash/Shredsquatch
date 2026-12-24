namespace Shredsquatch.Player
{
    /// <summary>
    /// What may scale the board's top speed through SnowboardPhysics.SetSpeedScale. Each source
    /// holds its own multiplier (1 is none); the sources multiply with each other. The numbers index
    /// the physics' per-source scales: add new sources at the end, and never renumber one.
    /// </summary>
    public enum SpeedSource
    {
        /// <summary>The business mogul's gold skis, held to the end of the run: they also scale the cruising speed.</summary>
        GoldSkis = 0,

        /// <summary>The Nitro powerup, while it lasts: it scales the top speed only.</summary>
        Nitro = 1,

        /// <summary>
        /// A stomped trick's landing, for LandingJudge.StompSeconds (TrickController sets and clears
        /// it): it scales the top speed only.
        /// </summary>
        Stomp = 2,

        /// <summary>The weight of the sled behind the rider in a ski rescue: it scales the top speed only.</summary>
        Tow = 3,

        /// <summary>Wading through a hot spring (HotSpringRules, HotSpringWatcher): it scales the top speed only, and is gone with the water.</summary>
        Water = 4
    }
}
