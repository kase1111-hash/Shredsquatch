using System;
using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Which controls the player is using: the on-screen touch controls, or keys, mouse and
    /// gamepad. TouchControls switches it (a finger on the screen turns it on, a key, a gamepad
    /// or a real mouse click turns it off); the prompts, the menus' hints and the camera read it.
    /// </summary>
    public static class ControlScheme
    {
        /// <summary>True while the player rides with the on-screen touch controls.</summary>
        public static bool Touch { get; private set; }

        /// <summary>Raised when Touch changes.</summary>
        public static event Action Changed;

        /// <summary>
        /// Raised by the on-screen pause button. The menus pause the run if one is being ridden.
        /// </summary>
        public static event Action PauseRequested;

        public static void SetTouch(bool touch)
        {
            if (Touch == touch) return;
            Touch = touch;
            Changed?.Invoke();
        }

        public static void RequestPause()
        {
            PauseRequested?.Invoke();
        }

        // Statics outlive a play session in the Editor when domain reload is off
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Touch = false;
        }
    }
}
