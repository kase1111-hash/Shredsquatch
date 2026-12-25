using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Shredsquatch.Progression
{
    /// <summary>
    /// The looks a player picked (outfit, skin tone, trail, the Sasquatch's skin, hat, hair, goggles, gloves, clothes, colours, board, and which
    /// ride) as one line of text, by their PlayerPrefs keys: "GearHat=3;RiderSkin=1;". A key that is not
    /// there has not been picked. They travel together, and the last ones picked anywhere win.
    /// The player's own picture stays on the device it is on: a board that shows one is "GearTop=?" here,
    /// which leaves the board of whoever reads it alone, and a board that shows one is not changed.
    /// </summary>
    public static class SaveLooks
    {
        private const string TopKey = "GearTop", BaseKey = "GearBase";
        private const string OwnPicture = "?";
        private const int Picture = (int)Core.BoardTop.Picture;     // BoardBase's is the same

        /// <summary>In GameSettings and GearSettings.</summary>
        public static readonly string[] Keys =
        {
            "SasquatchSkin", "BoardTrail", "RiderSkin", "RiderColor",
            TopKey, BaseKey, "GearHat", "GearJacket", "GearPants", "GearRide",
            "GearBoots", "GearBindings", "GearStraps", "GearHatColor", "GearHatTrim",
            "GearJacketColor", "GearJacketTrim", "GearPantsColor", "GearPantsTrim",
            "GearBikeFrame", "GearBikeSkis", "GearBikeSeat",
            "GearGoggles", "GearGloves", "GearHair",
            "GearGoggleFrame", "GearGoggleLens", "GearGloveColor", "GearGloveTrim", "GearHairColor",
            "GearSkin"
        };

        /// <summary>The line for what is picked here. Empty when nothing is.</summary>
        public static string Write(Dictionary<string, int> picked)
        {
            var line = new StringBuilder();
            foreach (string key in Keys)
            {
                if (!picked.TryGetValue(key, out int value)) continue;
                line.Append(key).Append('=');
                if (IsOwnPicture(key, value)) line.Append(OwnPicture);
                else line.Append(value.ToString(CultureInfo.InvariantCulture));
                line.Append(';');
            }
            return line.ToString();
        }

        /// <summary>Pick what the line says, and nothing where it says nothing. Words nobody knows are passed over.</summary>
        public static void Lay(string line, Dictionary<string, int> picked)
        {
            var told = new Dictionary<string, string>();
            foreach (string part in (line ?? string.Empty).Split(';'))
            {
                int at = part.IndexOf('=');
                if (at > 0) told[part.Substring(0, at)] = part.Substring(at + 1);
            }

            foreach (string key in Keys)
            {
                if (picked.TryGetValue(key, out int here) && IsOwnPicture(key, here)) continue;
                if (!told.TryGetValue(key, out string word)) picked.Remove(key);
                else if (int.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
                    && !IsOwnPicture(key, value)) picked[key] = value;
            }
        }

        private static bool IsOwnPicture(string key, int value) => value == Picture && (key == TopKey || key == BaseKey);
    }
}
