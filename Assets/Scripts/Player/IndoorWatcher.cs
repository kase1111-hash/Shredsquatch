using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Looks up, once a frame, which building the rider is in: the one caller of IndoorZone.Refresh.
    /// PlayerController puts it on every rider. It looks in every state, so a rider put back at the
    /// start line or under the title is never still "indoors".
    /// </summary>
    // Before the chase, the modes and the player systems (order 0) and the camera (20) ask
    [DefaultExecutionOrder(-60)]
    public sealed class IndoorWatcher : MonoBehaviour
    {
        /// <summary>
        /// Metres over the feet that are looked up: the rider's middle, clear of a floor that lies a
        /// little lower than a box's bottom and always under a ceiling the rider fits beneath.
        /// </summary>
        public const float BodyMiddle = 0.9f;

        private void Update()
        {
            IndoorZone.Refresh(transform.position + Vector3.up * BodyMiddle);
        }

        private void OnDisable()
        {
            IndoorZone.Forget();
        }
    }
}
