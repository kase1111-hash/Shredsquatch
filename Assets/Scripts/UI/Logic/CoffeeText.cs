using Shredsquatch.Core;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.UI
{
    /// <summary>What the coffee bar says to a rider who cannot pay. Engine-free.</summary>
    public static class CoffeeText
    {
        /// <summary>"A coffee is 100 coins. You have 37." on the HUD's two prompt lines.</summary>
        public static string TooPoor(int coins)
        {
            return "A coffee is " + UiText.Number(CoffeeRules.Price) + " coins.\nYou have " + UiText.Number(coins) + ".";
        }
    }
}
