using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The mat along the lodge's coffee counter: a rider who comes over it with the board on the snow buys a
    /// coffee (GameManager.BuyCoffee), one to a visit to this lodge (CoffeeVisit), however often they ride off the
    /// mat and on again. A rider turned away for want of coins is asked again the next time they come on to it. A
    /// rider in the air over it, on a roof or down in the snow buys nothing, but may still land or get up on it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class CoffeeMat : MonoBehaviour
    {
        private SnowboardPhysics _rider;
        private CrashHandler _crash;
        private bool _asked;

        // One for the whole run: a chunk built again under the rider must not sell a second coffee
        private static readonly CoffeeVisit s_visit = new CoffeeVisit();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_visit.Forget();
        }

        /// <summary>Which lodge has sold the run its last coffee, into and out of a kept run (wired by SceneInitializer: there is a mat only near a lodge).</summary>
        public static void Keep(KeptRun run)
        {
            if (GameManager.Instance != null) s_visit.Keep(run, GameManager.Instance.CurrentRun);
        }

        public static void Restore(KeptRun run) => s_visit.Restore(run);

        /// <summary>The rider has been served, or turned away, since they came on to the mat.</summary>
        public bool Asked => _asked;

        private void OnTriggerEnter(Collider other)
        {
            Meet(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (_asked) return;
            // A mat built under a standing rider, or a rider who was put down on it
            if (_rider == null && !Meet(other)) return;
            if (other.transform != _rider.transform && !other.transform.IsChildOf(_rider.transform)) return;
            if (!_rider.IsGrounded || (_crash != null && _crash.IsDown)) return;

            GameManager game = GameManager.Instance;
            if (game == null || game.CurrentState != GameState.Playing || !GameModes.HasStops(game.CurrentMode)) return;

            _asked = true;
            double z = CourseOrigin.CourseZ(transform.position.z);
            if (!s_visit.MaySell(transform.position.x, z, game.CurrentRun)) return;
            CoffeeSale sale = game.BuyCoffee();
            s_visit.Note(transform.position.x, z, sale, game.CurrentRun);

            // The run was written down as the sale paused it, before this lodge was known to have made one
            if (sale == CoffeeSale.Sold) game.KeepRun();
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
            _asked = false;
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
