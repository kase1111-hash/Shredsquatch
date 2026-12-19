using Shredsquatch.Core;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The settings page's words for the choice rows, the rider's outfit and its toy colour:
    /// what the rows show, the line under them and the caption under the rider preview.
    /// </summary>
    public static class SettingsText
    {
        /// <summary>A choice row's value: arrows either side only when there is something to step to.</summary>
        public static string Choice(string name, bool canChange)
        {
            string upper = (name ?? string.Empty).ToUpperInvariant();
            return canChange ? "<  " + upper + "  >" : upper;
        }

        /// <summary>The outfits made of toy plastic, by name: "Toy Soldier".</summary>
        public static string ColouredRiders()
        {
            string names = null;
            RiderSkinDefinition[] riders = Cosmetics.RiderSkins;
            for (int i = 0; i < riders.Length; i++)
            {
                if (!riders[i].UsesToyColor) continue;
                names = names == null ? riders[i].Name : names + " or " + riders[i].Name;
            }
            return names ?? "No outfit";
        }

        /// <summary>The colour row's value for an outfit that is not made of toy plastic: "TOY SOLDIER ONLY".</summary>
        public static string ColourOnly()
        {
            return ColouredRiders().ToUpperInvariant() + " ONLY";
        }

        /// <summary>The line under the rows while the cursor is on the colour row.</summary>
        public static string ColourHint(RiderSkinDefinition rider)
        {
            if (rider == null || !rider.UsesToyColor) return "Only the " + ColouredRiders() + " comes in colours";

            string hint = Cosmetics.ToyColors.Length + " colours of plastic";
            return rider.ShootsPellets ? hint + ", and the pellets match" : hint;
        }

        /// <summary>Under the rider preview: what the outfit throws.</summary>
        public static string Throws(RiderSkinDefinition rider, ToyColorDefinition toy)
        {
            if (rider == null || !rider.ShootsPellets) return "THROWS SNOWBALLS";
            return toy != null ? "FIRES " + toy.Name.ToUpperInvariant() + " PELLETS" : "FIRES PELLETS";
        }
    }
}
