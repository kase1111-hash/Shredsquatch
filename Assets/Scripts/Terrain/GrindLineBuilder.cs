using UnityEngine;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>A grind line to build (GrindLineBuilder.Build): benches, ledges, scattered rails and lift cable segments.</summary>
    public struct GrindLineSpec
    {
        /// <summary>The rail type the line grinds as (GrindLineRules' pay and cap).</summary>
        public RailType Kind;
        /// <summary>
        /// Parent-local points in riding order (downhill), straight in plan, at least 2; for
        /// scattered and town lines the axis within GrindLineRules.MaxAxisFromFallLine of downhill (+Z).
        /// </summary>
        public Vector3[] Points;
        /// <summary>The collider's half width (m); 0 = GrindLineRules.CaptureHalfWidth (0.9 m).</summary>
        public float HalfWidth;
        /// <summary>High above the snow (a lift cable): GrindSurface.High.</summary>
        public bool High;
        /// <summary>Most points one grind pays; 0 = GrindLineRules.Cap's default for Kind.</summary>
        public int PointsCap;
        /// <summary>The root's name; null = "GrindLine_" + Kind.</summary>
        public string Name;
        /// <summary>GrindSurface.LineGroup: lines of one group continue a grind on a quick re-snap; 0 = none.</summary>
        public int LineGroup;
    }

    /// <summary>Builds grind lines. Workstream D owns this file: until it lands Build builds nothing.</summary>
    public static class GrindLineBuilder
    {
        /// <summary>
        /// A grind line under parent: a root at Points[0] turned (yaw only) along Points[0] to
        /// Points[last], with the GrindSurface (IsLine, Type Kind, DeckStartZ 0, DeckEndZ the
        /// horizontal length, DeckHalfWidth HalfWidth, High, PointsCap, LineGroup) and one child
        /// BoxCollider per segment ("Deck_i": Ground layer, untagged, not a trigger, top face on the
        /// line, 2 HalfWidth wide, GrindLineRules.DeckThickness thick, 0.02 m longer than the
        /// segment, pitched to it), created DISABLED. Points off the plan line are put on it; points
        /// that do not advance along it are dropped. A TerrainChunk parent adopts the root
        /// (AdoptObject) so the chunk clears it. Draws nothing: the caller adds its own art. Throws
        /// ArgumentException for fewer than 2 usable points. Stub: builds nothing and returns null.
        /// </summary>
        public static GrindSurface Build(Transform parent, in GrindLineSpec spec)
        {
            return null;
        }
    }
}
