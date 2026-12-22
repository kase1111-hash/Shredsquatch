using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The mat along the lodge's coffee counter: a rider who comes over it with the board on the snow buys a
    /// coffee (GameManager.BuyCoffee), once a visit. Riding off the mat ends the visit. A rider in the
    /// air over it, on a roof or down in the snow buys nothing, but may still land or get up on it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CoffeeMat : MonoBehaviour
    {
        private SnowboardPhysics _rider;
        private CrashHandler _crash;
        private bool _served;

        /// <summary>The rider has been served, or turned away, on this visit.</summary>
        public bool Served => _served;

        private void OnTriggerEnter(Collider other)
        {
            Meet(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (_served) return;
            // A mat built under a standing rider, or a rider who was put down on it
            if (_rider == null && !Meet(other)) return;
            if (other.transform != _rider.transform && !other.transform.IsChildOf(_rider.transform)) return;
            if (!_rider.IsGrounded || (_crash != null && _crash.IsDown)) return;

            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.Playing) return;

            _served = true;
            game.BuyCoffee();
        }

        private void OnTriggerExit(Collider other)
        {
            if (_rider == null || (other.transform != _rider.transform && !other.transform.IsChildOf(_rider.transform))) return;
            Forget();
        }

        private void OnDisable()
        {
            Forget();
        }

        private void Forget()
        {
            _rider = null;
            _crash = null;
            _served = false;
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
