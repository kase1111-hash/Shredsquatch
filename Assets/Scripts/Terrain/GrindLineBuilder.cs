using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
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
        /// <summary>GrindSurface.GroupLength: the whole length of the line this is a piece of; 0 = a short one.</summary>
        public float GroupLength;
        /// <summary>GrindSurface.DisplayName: what the HUD calls it; null = Kind's own name.</summary>
        public string DisplayName;
        /// <summary>
        /// The snow's height under each of Points (parent-local): with it the rail is solid from the side
        /// wherever it is neither low enough to ride onto nor high enough to ride under (FenceBoxes). Null: no
        /// solid side (a cable, a bench or a ledge that has a body of its own).
        /// </summary>
        public float[] Snow;
        /// <summary>Points to make the solid side from where Points are too far apart to follow the snow, with a height in Snow for each; null = Points.</summary>
        public Vector3[] SidePoints;
        /// <summary>Half the solid side's width (m); 0 = a thin rail's (FenceBoxes.ThinHalf).</summary>
        public float SideHalfWidth;
        /// <summary>What a knock on the side sounds like.</summary>
        public FenceMaterial SideMaterial;
    }

    /// <summary>Builds grind lines: the GrindSurface, its deck colliders and a rail's solid side, never the art.</summary>
    public static class GrindLineBuilder
    {
        private static readonly List<Vector3> _locals = new List<Vector3>(16);

        /// <summary>
        /// A grind line under parent: a root at Points[0] turned (yaw only) along Points[0] to
        /// Points[last], with the GrindSurface (IsLine, Type Kind, DeckStartZ 0, DeckEndZ the
        /// horizontal length, DeckHalfWidth HalfWidth, High, PointsCap, LineGroup) and one child
        /// BoxCollider per segment ("Deck_i": Ground layer, untagged, not a trigger, top face on the
        /// line, 2 HalfWidth wide, GrindLineRules.DeckThickness thick, 0.02 m longer than the
        /// segment, pitched to it), created DISABLED: GrindLineGate opens them for a rider riding
        /// onto the line, so closed it holds nobody up. Points off the plan line are put on it; points
        /// that do not advance along it are dropped. A TerrainChunk parent adopts the root
        /// (AdoptObject) so the chunk clears it. Draws nothing: the caller adds its own art.
        /// Reaching the end of a line whose GrindSurface.Next the caller sets rides straight on.
        /// With spec.Snow the rail also gets its solid side (FenceSolids, a child of the root).
        /// Throws ArgumentException for fewer than 2 usable points.
        /// </summary>
        public static GrindSurface Build(Transform parent, in GrindLineSpec spec)
        {
            Vector3[] points = spec.Points;
            if (points == null || points.Length < 2) throw new ArgumentException("A grind line needs at least 2 points.");

            Vector3 origin = points[0];
            Vector3 plan = points[points.Length - 1] - origin;
            plan.y = 0f;
            if (plan.sqrMagnitude < 1e-6f) throw new ArgumentException("A grind line's ends must be apart in plan.");
            plan.Normalize();

            // Along the plan line from the first point; a point that does not advance is dropped
            _locals.Clear();
            float lastAlong = float.NegativeInfinity;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 d = points[i] - origin;
                float along = d.x * plan.x + d.z * plan.z;
                if (i > 0 && along <= lastAlong + 1e-3f) continue;
                if (i == 0) along = 0f;
                _locals.Add(new Vector3(0f, d.y, along));
                lastAlong = along;
            }
            if (_locals.Count < 2) throw new ArgumentException("A grind line needs at least 2 points that advance along it.");

            float halfWidth = spec.HalfWidth > 0f ? spec.HalfWidth : GrindLineRules.CaptureHalfWidth;
            Vector3[] local = _locals.ToArray();

            var root = new GameObject(string.IsNullOrEmpty(spec.Name) ? "GrindLine_" + spec.Kind : spec.Name);
            root.layer = ParkFeatureBuilder.GroundLayer;
            Quaternion yaw = Quaternion.Euler(0f, Mathf.Atan2(plan.x, plan.z) * Mathf.Rad2Deg, 0f);
            TerrainChunk chunk = parent != null ? parent.GetComponent<TerrainChunk>() : null;
            if (chunk != null)
            {
                chunk.AdoptObject(root, origin, yaw);
            }
            else
            {
                if (parent != null) root.transform.SetParent(parent, false);
                root.transform.localPosition = origin;
                root.transform.localRotation = yaw;
            }

            GrindSurface surface = root.AddComponent<GrindSurface>();
            surface.IsLine = true;
            surface.Type = spec.Kind;
            surface.DeckStartZ = 0f;
            surface.DeckEndZ = local[local.Length - 1].z;
            surface.DeckHalfWidth = halfWidth;
            surface.High = spec.High;
            surface.PointsCap = spec.PointsCap;
            surface.LineGroup = spec.LineGroup;
            surface.GroupLength = spec.GroupLength;
            surface.DisplayName = spec.DisplayName;
            surface.LocalPoints = local;

            var decks = new BoxCollider[local.Length - 1];
            for (int i = 0; i < decks.Length; i++)
            {
                Vector3 a = local[i], b = local[i + 1];
                Vector3 seg = b - a;
                float length = seg.magnitude;
                Quaternion pitch = Quaternion.LookRotation(seg / length, Vector3.up);
                Vector3 normal = pitch * Vector3.up;

                var deck = new GameObject("Deck_" + i);
                deck.layer = ParkFeatureBuilder.GroundLayer;
                deck.transform.SetParent(root.transform, false);
                deck.transform.localPosition = (a + b) * 0.5f - normal * (GrindLineRules.DeckThickness * 0.5f);
                deck.transform.localRotation = pitch;

                BoxCollider box = deck.AddComponent<BoxCollider>();
                box.size = new Vector3(2f * halfWidth, GrindLineRules.DeckThickness, length + 0.02f);
                box.enabled = false;
                decks[i] = box;
            }
            surface.DeckColliders = decks;
            _locals.Clear();
            if (spec.Snow != null) AddSides(surface, spec, origin, yaw);
            return surface;
        }

        // The rail's solid side, in the root's own frame
        private static void AddSides(GrindSurface surface, in GrindLineSpec spec, Vector3 origin, Quaternion yaw)
        {
            Vector3[] points = spec.SidePoints ?? spec.Points;
            Quaternion back = Quaternion.Inverse(yaw);
            var line = new List<Vec3>(points.Length);
            var snow = new List<float>(points.Length);
            for (int i = 0; i < points.Length && i < spec.Snow.Length; i++)
            {
                Vector3 p = back * (points[i] - origin);
                line.Add(new Vec3(p.x, p.y, p.z));
                snow.Add(spec.Snow[i] - origin.y);
            }

            float half = spec.SideHalfWidth > 0f ? spec.SideHalfWidth : FenceBoxes.ThinHalf;
            var boxes = new List<FenceBox>();
            FenceBoxes.Plan(line, snow, half, true, boxes);
            surface.SideHalfWidth = half;
            GameObject solids = FenceSolids.Build(surface.transform, boxes, spec.SideMaterial);
            if (solids != null) surface.SideColliders = solids.GetComponentsInChildren<BoxCollider>(true);
        }
    }
}
