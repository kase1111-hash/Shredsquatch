using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Marks a trigger volume as a ramp zone. JumpController reads it in OnTriggerEnter before
    /// falling back to the legacy ramp tags. The zone's +Z is the launch direction and
    /// LipLocalZ is the lip's local Z (0 = the zone origin sits on the lip).
    /// </summary>
    public class RampZone : MonoBehaviour
    {
        public JumpController.RampType Ramp = JumpController.RampType.SmallBump;

        /// <summary>Throws the rider at the lip with no press (drops and cliffs only). Kickers leave it false. ParkFeatureBuilder.ConfigureZone always sets it.</summary>
        public bool AutoLaunch = false;

        /// <summary>
        /// A kicker's timed takeoff (TakeoffRules): a jump released within TakeoffRules.Window seconds of the lip
        /// pops at the lip with the full bonus; earlier on the deck it pops at once with half. Never with AutoLaunch.
        /// </summary>
        public bool Takeoff = false;

        public float LipLocalZ = 0f;

        /// <summary>Zone-local z of the deck's entry edge (where the ramp surface leaves the snow).</summary>
        public float DeckStartLocalZ = 0f;

        /// <summary>Half the deck's width (m). A takeoff only counts within DeckHalfWidth + 0.25 of the axis; 0 = no check.</summary>
        public float DeckHalfWidth = 0f;

        public float MaxEntryAngle = Constants.Launch.KickerMaxEntryAngle;
        public float MinSpeed = Constants.Launch.DefaultMinSpeed;

        /// <summary>Metres of launch height this zone adds on top of its ramp type's bonus (cliff lips).</summary>
        public float ExtraLaunchHeight = 0f;
    }
}
