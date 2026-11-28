using UnityEngine;

namespace Shredsquatch.Sasquatch
{
    public enum SasquatchSkinType
    {
        Default,
        ClassicYeti,    // 5km unlock - white fur
        Abominable,     // 5km unlock - ice blue
        Golden          // 30km unlock
    }

    [CreateAssetMenu(fileName = "SasquatchSkin", menuName = "Shredsquatch/Sasquatch Skin")]
    public class SasquatchSkin : ScriptableObject
    {
        public SasquatchSkinType Type;
        public string DisplayName;
        public float UnlockDistanceKm;

        [Header("Appearance")]
        public Material FurMaterial;
        public Color EyeGlowColor = Color.red;
        public float EyeGlowIntensity = 2f;

        [Header("Audio")]
        public AudioClip RoarSound;
        public AudioClip FootstepSound;
    }
}
