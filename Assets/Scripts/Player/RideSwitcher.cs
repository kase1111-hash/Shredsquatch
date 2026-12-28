using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Puts the rider on what the player has picked (GearSettings.Ride, the board until the bike is
    /// owned): at the title as soon as it is picked, at the start of a run, and in the lodge's shop when
    /// told to (Swap). Never in the middle of a run by itself. The physics gets the ride's numbers
    /// (RideProfile), the animator its pose and its look.
    /// </summary>
    public class RideSwitcher : MonoBehaviour
    {
        /// <summary>The player's, or null.</summary>
        public static RideSwitcher Local { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Local = null;
        }

        private SnowboardPhysics _physics;
        private RiderAnimator _animator;
        private RailGrindController _rails;
        private GameManager _game;

        private RideKind? _forced;

        /// <summary>What is being ridden.</summary>
        public RideKind Ride { get; private set; } = RideKind.Snowboard;

        private void Awake()
        {
            Local = this;
            _physics = GetComponent<SnowboardPhysics>();
            _rails = GetComponent<RailGrindController>();
            // It does nothing, and builds nothing, until there is a dogsled to ride
            if (GetComponent<PlayerDogSled>() == null) gameObject.AddComponent<PlayerDogSled>();
        }

        private void Start()
        {
            _game = GameManager.Instance;
            if (_game != null)
            {
                _game.OnRunStarted += Swap;
                _game.OnReturnedToMenu += Swap;
            }
            GearSettings.Changed += HandleGearChanged;
            Swap();
        }

        private void OnDestroy()
        {
            if (_game != null)
            {
                _game.OnRunStarted -= Swap;
                _game.OnReturnedToMenu -= Swap;
            }
            GearSettings.Changed -= HandleGearChanged;
            if (Local == this) Local = null;
        }

        private void HandleGearChanged()
        {
            if (_game == null || _game.CurrentState == GameState.MainMenu) Swap();
        }

        /// <summary>
        /// Put the rider on this, whatever is picked, until it is null again: the sled of a dogsled race. What is picked stays as it is.
        /// </summary>
        public void Force(RideKind? ride)
        {
            _forced = ride;
            Swap();
        }

        /// <summary>Ride what is picked, from now on. Nothing happens if it is ridden already.</summary>
        public void Swap()
        {
            GameManager game = GameManager.Instance;
            RideKind ride = _forced ?? Gear.ResolveRide(GearSettings.Ride, game != null && game.Progress.SnowBikeUnlocked);
            // The animator may be added to the rider after this
            if (_animator == null) _animator = GetComponent<RiderAnimator>();
            if (ride == Ride && (_animator == null || _animator.Ride == ride)) return;

            Ride = ride;
            if (_physics != null) _physics.Ride = RideProfile.Of(ride);
            if (_rails != null) _rails.OnBike = ride != RideKind.Snowboard;     // a sled is as heavy against a fence
            if (_animator != null) _animator.SetRide(ride);
            if (ride == RideKind.DogSled && PlayerDogSled.Local != null) PlayerDogSled.Local.Prepare();
        }
    }
}
