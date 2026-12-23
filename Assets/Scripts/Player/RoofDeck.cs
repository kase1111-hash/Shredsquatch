using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Marks a ridden surface on the Ground layer as the top of something built (a shop, a car, a
    /// station, a cabin), not the mountain. Bounce is how much of BounceRules' spring it has: 1 on a
    /// car, 0 on a building. Put it on the collider's own object. What stands or rolls on the mountain
    /// looks for its ground with TryGround, which looks through roofs.
    /// </summary>
    public class RoofDeck : MonoBehaviour
    {
        /// <summary>0 (none) to 1 (a car's roof).</summary>
        public float Bounce;

        // Roofs one over another at the most (a shop's two slopes, a cabin over a station over a car)
        private const int MostRoofs = 6;
        private const float PastRoof = 0.02f;

        /// <summary>The roof a collider belongs to, or null.</summary>
        public static RoofDeck Of(Collider collider)
        {
            return collider != null && collider.TryGetComponent(out RoofDeck roof) ? roof : null;
        }

        /// <summary>Marks an object's colliders as a roof.</summary>
        public static RoofDeck Mark(GameObject deck, float bounce)
        {
            RoofDeck roof = deck.AddComponent<RoofDeck>();
            roof.Bounce = bounce;
            return roof;
        }

        /// <summary>
        /// The ground straight below a point within reach metres, looking through any roof on the way:
        /// what a Physics.Raycast on the ground layers gives where there is none.
        /// </summary>
        public static bool TryGround(Vector3 from, float reach, int groundMask, out RaycastHit hit)
        {
            Vector3 at = from;
            for (int i = 0; i <= MostRoofs; i++)
            {
                if (!Physics.Raycast(at, Vector3.down, out hit, reach, groundMask, QueryTriggerInteraction.Ignore)) return false;
                if (Of(hit.collider) == null) return true;
                reach -= hit.distance + PastRoof;
                at = hit.point + Vector3.down * PastRoof;
                if (!(reach > 0f)) break;
            }
            hit = default;
            return false;
        }
    }
}
