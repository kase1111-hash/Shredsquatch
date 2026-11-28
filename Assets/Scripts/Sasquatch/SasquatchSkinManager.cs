using UnityEngine;

namespace Shredsquatch.Sasquatch
{
    public class SasquatchSkinManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Renderer _furRenderer;
        [SerializeField] private Light _leftEyeLight;
        [SerializeField] private Light _rightEyeLight;
        [SerializeField] private AudioSource _roarSource;

        [Header("Skins")]
        [SerializeField] private SasquatchSkin[] _availableSkins;

        private SasquatchSkin _currentSkin;

        public void ApplySkin(SasquatchSkinType type)
        {
            foreach (var skin in _availableSkins)
            {
                if (skin.Type == type)
                {
                    ApplySkin(skin);
                    return;
                }
            }
        }

        public void ApplySkin(SasquatchSkin skin)
        {
            _currentSkin = skin;

            if (_furRenderer != null && skin.FurMaterial != null)
            {
                _furRenderer.material = skin.FurMaterial;
            }

            if (_leftEyeLight != null)
            {
                _leftEyeLight.color = skin.EyeGlowColor;
                _leftEyeLight.intensity = skin.EyeGlowIntensity;
            }

            if (_rightEyeLight != null)
            {
                _rightEyeLight.color = skin.EyeGlowColor;
                _rightEyeLight.intensity = skin.EyeGlowIntensity;
            }

            if (_roarSource != null && skin.RoarSound != null)
            {
                _roarSource.clip = skin.RoarSound;
            }
        }

        public SasquatchSkin GetCurrentSkin() => _currentSkin;
    }
}
