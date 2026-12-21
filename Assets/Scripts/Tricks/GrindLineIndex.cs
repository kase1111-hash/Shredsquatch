using System.Collections.Generic;
using UnityEngine;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Grind lines by 32 m cell (GrindLineRules.CellOf), so GrindLineGate looks only at the lines
    /// near the rider. A line registers in its Start and leaves in OnDisable/OnDestroy. Workstream D
    /// owns this file: until it lands nothing is kept (Query finds nothing).
    /// </summary>
    public static class GrindLineIndex
    {
        /// <summary>Lines registered. Stub: 0.</summary>
        public static int Count => 0;

        /// <summary>Adds a line to every cell its points' XZ box (plus CaptureHalfWidth) touches; idempotent. Stub: does nothing.</summary>
        public static void Register(GrindSurface line)
        {
        }

        /// <summary>Removes a line from every cell. Stub: does nothing.</summary>
        public static void Unregister(GrindSurface line)
        {
        }

        /// <summary>Clears results and fills it with the lines within radius of world, each once, none null. Stub: clears results.</summary>
        public static void Query(Vector3 world, float radius, List<GrindSurface> results)
        {
            results?.Clear();
        }
    }
}
