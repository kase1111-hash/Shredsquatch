using UnityEngine;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The works of a toy workshop: its two cogs turn against each other, tooth by tooth, and its belt carries gifts to the machine that ties the
    /// ribbons. Only while the house is on somebody's screen; it stands still with the game's clock.
    /// </summary>
    public sealed class LightShowMill : MonoBehaviour
    {
        // Degrees a second, and metres a second
        private const float Turning = 24f, Belt = 0.7f;

        private const float SmallTurning = Turning * LightShowArt.CogTeeth / LightShowArt.SmallCogTeeth;

        private Transform _cog, _smallCog, _gifts;
        private Renderer _house;

        internal void Init(Renderer house, Transform cog, Transform smallCog, Transform gifts)
        {
            _house = house;
            _cog = cog;
            _smallCog = smallCog;
            _gifts = gifts;
        }

        private void Update()
        {
            if (_house == null || !_house.isVisible) return;

            float time = Time.time;
            _cog.localRotation = Quaternion.Euler(0f, 0f, Mathf.Repeat(time * Turning, 360f));
            _smallCog.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(time * SmallTurning, 360f));
            // Moved on by one pitch they look as they did, so back they go
            Vector3 at = _gifts.localPosition;
            at.x = LightShowArt.BeltFrom + Mathf.Repeat(time * Belt, LightShowArt.GiftPitch);
            _gifts.localPosition = at;
        }
    }
}
