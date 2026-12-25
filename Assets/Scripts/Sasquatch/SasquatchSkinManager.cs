using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// Dresses the Sasquatch in the skin picked in Settings. The skins are defined in Cosmetics and their
    /// coats are painted by SasquatchCoat (there are no skin assets): SasquatchAnimator puts them on
    /// its body. Follows the setting live, and wears the original look whenever the saved
    /// choice is not unlocked. SasquatchAI adds this to every Sasquatch.
    /// </summary>
    public class SasquatchSkinManager : MonoBehaviour
    {
        private SasquatchAnimator _animator;
        private SasquatchSkinType _worn = SasquatchSkinType.Default;
        private bool _hasWorn;
        private bool _failed;

        /// <summary>The skin it is wearing right now.</summary>
        public SasquatchSkinType CurrentSkin => _worn;

        private void Awake()
        {
            // The setting can change while the Sasquatch is hidden (it is inactive until it
            // spawns), so listen for the object's whole life rather than while enabled
            GameSettings.Changed += Refresh;
            Refresh();
        }

        private void OnEnable()
        {
            // Shown again for a new chase: a skin unlocked since last time may now apply
            Refresh();
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= Refresh;
        }

        /// <summary>Wear what the settings and the unlocks say. Cheap when nothing changed.</summary>
        public void Refresh()
        {
            if (_failed) return;

            GameManager gm = GameManager.Instance;
            float best = gm != null ? gm.Progress.BestDistance : 0f;
            SasquatchSkinType skin = Cosmetics.Resolve(GameSettings.SasquatchSkin, best);
            if (_hasWorn && skin == _worn) return;

            if (_animator == null) _animator = GetComponent<SasquatchAnimator>();
            if (_animator == null) return;

            // Every settings change comes through here: a skin that cannot be applied must not
            // take the settings screen down with it
            try
            {
                _animator.Wear(skin);
                _worn = skin;
                _hasWorn = true;
            }
            catch (System.Exception ex)
            {
                _failed = true;
                Debug.LogWarning("[SasquatchSkinManager] Could not apply the " + skin + " skin; keeping the current look: " + ex.Message);
            }
        }
    }
}
