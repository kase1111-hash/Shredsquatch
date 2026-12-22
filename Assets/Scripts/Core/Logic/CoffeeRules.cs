namespace Shredsquatch.Core
{
    /// <summary>What came of asking for a coffee.</summary>
    public enum CoffeeSale
    {
        /// <summary>Nobody was riding, or this visit's coffee is already bought.</summary>
        None = 0,
        /// <summary>Not enough coins.</summary>
        TooPoor = 1,
        /// <summary>A coffee, and the run goes on.</summary>
        Sold = 2,
        /// <summary>A coffee, and the mountain is beaten: the credits follow the receipt.</summary>
        SoldAndDone = 3
    }

    /// <summary>
    /// The coffee at the Alpine Lodge. Buying one after riding far enough with enough points finishes
    /// the game. Nothing the player can see says so: keep it out of every text, sign and document
    /// that a player reads. No UnityEngine.
    /// </summary>
    public static class CoffeeRules
    {
        /// <summary>What a coffee costs (coins).</summary>
        public const int Price = 100;

        /// <summary>The run must have gone further than this (km).</summary>
        public const float FinishKm = 100f;

        /// <summary>The run's trick score, the score on the HUD, must be at least this.</summary>
        public const int FinishScore = 100000;

        /// <summary>What a rider with these coins, this distance (km) and this trick score gets.</summary>
        public static CoffeeSale Judge(int coinsHeld, float distanceKm, int trickScore)
        {
            if (coinsHeld < Price) return CoffeeSale.TooPoor;
            return distanceKm > FinishKm && trickScore >= FinishScore ? CoffeeSale.SoldAndDone : CoffeeSale.Sold;
        }
    }
}
