using UnityEngine;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Opens the deck colliders of the grind lines near the rider only when riding onto them makes
    /// sense (GrindLineRules.Open): coming down onto the line from the air, stepping onto its low end
    /// from the snow, or riding it now. Closed, a line is drawn only, so the rider passes under or
    /// beside it. Runs before SnowboardPhysics' ground check. Added by RailGrindController.Awake;
    /// others do not add it. Workstream D owns this file: until it lands it opens nothing.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GrindLineGate : MonoBehaviour
    {
        /// <summary>The line dropped last, kept closed until GrindLineRules.DropOver. Stub: null.</summary>
        public GrindSurface Dropped => null;

        /// <summary>Closes the line now; it stays closed until GrindLineRules.DropOver. Stub: does nothing.</summary>
        public void Drop(GrindSurface line)
        {
        }
    }
}
