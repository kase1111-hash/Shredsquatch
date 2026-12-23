using System;

namespace Shredsquatch.Core
{
    /// <summary>What the bike shop at the lodge has for a rider.</summary>
    public enum BikeSale
    {
        /// <summary>Nobody was riding, or the shop has nothing to say.</summary>
        None = 0,
        /// <summary>Not enough coins saved up yet.</summary>
        TooPoor = 1,
        /// <summary>There are coins enough, and no bike yet.</summary>
        CanBuy = 2,
        /// <summary>The bike is the rider's: the shop only swaps rides.</summary>
        Owned = 3
    }

    /// <summary>
    /// The snow bike in the shop at the Alpine Lodge. It is paid from every coin saved up over all the
    /// runs (PlayerProgress.Purse) and, where those fall short, from what this run has in the pocket.
    /// It is bought once and kept. Engine-free.
    /// </summary>
    public static class BikeShopRules
    {
        /// <summary>What the snow bike costs (coins).</summary>
        public const int Price = 1000;

        /// <summary>What a rider with these coins saved up and in the pocket gets.</summary>
        public static BikeSale Judge(bool owned, int purse, int held)
        {
            if (owned) return BikeSale.Owned;
            return Saved(purse, held) >= Price ? BikeSale.CanBuy : BikeSale.TooPoor;
        }

        /// <summary>All the coins there are to pay with. Stops at int.MaxValue instead of wrapping.</summary>
        public static int Saved(int purse, int held)
        {
            long all = Math.Max(0L, purse) + Math.Max(0, held);
            return all < int.MaxValue ? (int)all : int.MaxValue;
        }

        /// <summary>
        /// Where the price comes from: the savings first, and the pocket only for the rest. False, and
        /// nothing from either, when the two together fall short.
        /// </summary>
        public static bool Split(int purse, int held, out int fromPurse, out int fromPocket)
        {
            fromPurse = 0;
            fromPocket = 0;
            if (Saved(purse, held) < Price) return false;
            fromPurse = Math.Min(Price, Math.Max(0, purse));
            fromPocket = Price - fromPurse;
            return true;
        }
    }
}
