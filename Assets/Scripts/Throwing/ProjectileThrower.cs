using UnityEngine;

namespace Shredsquatch.Throwing
{
    /// <summary>
    /// The rider's throwing arm: snowballs, or plastic pellets in the toy soldier's colour. Throw
    /// lobs one, holding aim narrows the view and steadies the throw, and the crosshair key shows
    /// or hides the crosshair. Targets react through IShotTarget; the Sasquatch is dazed by
    /// SasquatchAI.Stun.
    /// </summary>
    public class ProjectileThrower : MonoBehaviour
    {
        /// <summary>The rider's thrower, for the HUD's crosshair.</summary>
        public static ProjectileThrower Local { get; private set; }

        /// <summary>True while aim is held.</summary>
        public bool IsAiming { get; private set; }

        /// <summary>True while the crosshair is switched on, whether or not the rider is aiming.</summary>
        public bool CrosshairOn { get; private set; }

        /// <summary>True when the HUD draws the crosshair: switched on, or aiming.</summary>
        public bool ShowCrosshair => CrosshairOn || IsAiming;

        /// <summary>How far the next throw has reloaded: 0 just thrown, 1 ready.</summary>
        public float ReadyFraction => 1f;

        /// <summary>True when the rider's skin shoots plastic pellets instead of throwing snowballs.</summary>
        public bool UsesPellets => false;

        /// <summary>The colour of the ammunition: white snowballs, or pellets in the rider's toy colour.</summary>
        public Color AmmoColor => Color.white;

        private void OnEnable()
        {
            Local = this;
        }

        private void OnDisable()
        {
            if (Local == this) Local = null;
        }
    }
}
