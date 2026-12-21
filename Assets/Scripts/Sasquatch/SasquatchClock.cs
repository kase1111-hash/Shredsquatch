using UnityEngine;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// Ticks the chase while the Sasquatch's own object is switched off (the gone spell between one
    /// Sasquatch and the next), which its own Update cannot. One per SasquatchAI, made by it beside
    /// it, never on it, since that object is the one switched off.
    /// </summary>
    public sealed class SasquatchClock : MonoBehaviour
    {
        internal SasquatchAI Owner;

        private void Update()
        {
            if (Owner == null)
            {
                Destroy(gameObject);
                return;
            }
            if (!Owner.gameObject.activeSelf) Owner.TickGone(Time.deltaTime);
        }
    }
}
