using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The mat before the lodge's snow bike shop. A rider who comes over it on the snow is told what the
    /// bike costs, or offered it (GameManager.VisitBikeShop); one who owns it may stop here to swap what
    /// they ride. BikeShopVisit decides when. In the air over it, or down in the snow, nothing is said.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class BikeMat : MonoBehaviour
    {
        // One for the whole run: a chunk built again under the rider must not ask twice
        private static readonly BikeShopVisit s_visit = new BikeShopVisit();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_visit.Forget();
        }

        private SnowboardPhysics _rider;
        private CrashHandler _crash;

        private void OnTriggerEnter(Collider other)
        {
            Meet(other);
        }

        private void OnTriggerStay(Collider other)
        {
            // A mat built under a standing rider, or a rider who was put down on it
            if (_rider == null && !Meet(other)) return;
            if (other.transform != _rider.transform && !other.transform.IsChildOf(_rider.transform)) return;
            if (!_rider.IsGrounded || (_crash != null && _crash.IsDown)) return;

            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.Playing || !GameModes.HasStops(game.CurrentMode)) return;

            double z = CourseOrigin.CourseZ(transform.position.z);
            if (s_visit.Step(transform.position.x, z, game.RunNumber, game.Progress.SnowBikeUnlocked, _rider.CurrentSpeedKmh, Time.fixedDeltaTime))
            {
                game.VisitBikeShop();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (_rider == null || (other.transform != _rider.transform && !other.transform.IsChildOf(_rider.transform))) return;
            Leave();
        }

        private void OnDisable()
        {
            Leave();
        }

        private void Leave()
        {
            if (_rider == null) return;
            _rider = null;
            _crash = null;
            s_visit.Leave();
        }

        private bool Meet(Collider other)
        {
            if (_rider != null || other == null || other.isTrigger) return false;
            _rider = other.GetComponentInParent<SnowboardPhysics>();
            _crash = _rider != null ? _rider.GetComponent<CrashHandler>() : null;
            return _rider != null;
        }
    }
}
