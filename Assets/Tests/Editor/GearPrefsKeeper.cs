using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Sets the player's saved gear aside for a test and puts it back: a test must not leave its board
    /// on whoever plays in this editor.
    /// </summary>
    public sealed class GearPrefsKeeper
    {
        private static readonly string[] Numbers =
        {
            "GearTop", "GearBase", "GearHat", "GearBoots", "GearBindings", "GearStraps", "GearHatColor", "GearHatTrim",
            "GearJacket", "GearPants", "GearJacketColor", "GearJacketTrim", "GearPantsColor", "GearPantsTrim",
            "GearRide", "GearBikeFrame", "GearBikeSkis", "GearBikeSeat",
            "GearGoggles", "GearGloves", "GearHair",
            "GearGoggleFrame", "GearGoggleLens", "GearGloveColor", "GearGloveTrim", "GearHairColor", "GearSkin"
        };
        private static readonly string[] Texts = { "GearTopFit", "GearBaseFit" };

        private readonly Dictionary<string, int> _numbers = new Dictionary<string, int>();
        private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();

        /// <summary>Keep what is saved and start from nothing.</summary>
        public GearPrefsKeeper()
        {
            foreach (string key in Numbers)
            {
                if (PlayerPrefs.HasKey(key)) _numbers[key] = PlayerPrefs.GetInt(key);
            }
            foreach (string key in Texts)
            {
                if (PlayerPrefs.HasKey(key)) _texts[key] = PlayerPrefs.GetString(key);
            }
            Clear();
            GearSettings.Reload();
        }

        /// <summary>Put it back.</summary>
        public void Restore()
        {
            Clear();
            foreach (KeyValuePair<string, int> entry in _numbers) PlayerPrefs.SetInt(entry.Key, entry.Value);
            foreach (KeyValuePair<string, string> entry in _texts) PlayerPrefs.SetString(entry.Key, entry.Value);
            GearSettings.Reload();
        }

        private static void Clear()
        {
            foreach (string key in Numbers) PlayerPrefs.DeleteKey(key);
            foreach (string key in Texts) PlayerPrefs.DeleteKey(key);
        }
    }
}
