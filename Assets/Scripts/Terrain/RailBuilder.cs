using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Builds the scattered rails: a contact grind line pitched to the snow, with a ride-on ramp,
    /// drawn by RailArt. The rail's spot and heading come from the generator's seeded stream; this
    /// class draws nothing from it.
    /// </summary>
    public static class RailBuilder
    {
        // The corridor a rail needs clear of trees, rocks and other solids
        private const float CorridorRadius = 1f;
        private const float CorridorLift = 1.2f;

        private static readonly Collider[] _hits = new Collider[16];
        // One snow buffer per kind, each exactly as long as ScatterRails.SampleCount wants
        private static readonly float[][] _snowByKind = new float[3][];
        private static bool _synced;

        /// <summary>Start a chunk's rails: the first rail whose plan passes syncs the physics transforms once.</summary>
        public static void BeginChunk()
        {
            _synced = false;
        }

        /// <summary>
        /// A scattered rail centred (its line's mid-point in plan) at chunk-local centre, turned
        /// yawDeg: plans it on the chunk's snow (ScatterRails.Plan), checks the corridor for trees,
        /// rocks and other solids, then builds the grind line (GrindLineBuilder, points ramp start,
        /// line start, line end; name "Rail_&lt;kind&gt;") and its art (ArtMeshFactory.AttachModel(RailArt.Key, ..)
        /// under a "RailArt" child at the snow plane under the line start, yaw only, drawn as a prop
        /// with no colliders). False, building nothing, when the plan or the corridor fails.
        /// reservation is the ground it covers: from ScatterRails.Reach before the ramp start to
        /// Reach past the line end, ScatterRails.Across either side.
        /// </summary>
        public static bool TryBuild(TerrainChunk chunk, RailKind kind, Vector3 centre, float yawDeg, Material template,
                                    out ParkReservation reservation)
        {
            reservation = default;
            if (chunk == null) return false;

            RailSpec spec = RailArt.Spec(kind);
            float yawRad = yawDeg * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Sin(yawRad), Mathf.Cos(yawRad));
            var mid = new Vector2(centre.x, centre.z);
            Vector2 lineStart = mid - dir * (spec.Length * 0.5f);
            Vector2 rampStart = lineStart - dir * spec.EntryRamp;
            Vector2 lineEnd = mid + dir * (spec.Length * 0.5f);

            // The snow along the axis, from the ramp's start every SampleStep to the line's end or beyond
            int n = ScatterRails.SampleCount(spec);
            int slot = Mathf.Clamp((int)kind, 0, _snowByKind.Length - 1);
            float[] snow = _snowByKind[slot];
            if (snow == null || snow.Length != n) snow = _snowByKind[slot] = new float[n];
            for (int k = 0; k < n; k++)
            {
                Vector2 p = rampStart + dir * (k * ScatterRails.SampleStep);
                snow[k] = chunk.SampleHeight(p.x, p.y);
            }

            RailPlan plan = ScatterRails.Plan(spec, snow);
            if (!plan.Ok) return false;

            // Trees, rocks, kickers, boxes and buildings all reject the rail; the snow itself does not
            if (!_synced)
            {
                Physics.SyncTransforms();
                _synced = true;
            }
            Transform chunkT = chunk.transform;
            Vector3 a = chunkT.TransformPoint(new Vector3(rampStart.x, plan.RampStartY + CorridorLift, rampStart.y));
            Vector3 b = chunkT.TransformPoint(new Vector3(lineEnd.x, plan.LineEndY + CorridorLift, lineEnd.y));
            int hits = Physics.OverlapCapsuleNonAlloc(a, b, CorridorRadius, _hits, ~0, QueryTriggerInteraction.Ignore);
            if (hits >= _hits.Length) return false;
            for (int i = 0; i < hits; i++)
            {
                Collider hit = _hits[i];
                _hits[i] = null;
                if (hit == null) continue;
                if (hit.GetComponent<TerrainChunk>() == null)
                {
                    for (int j = i + 1; j < hits; j++) _hits[j] = null;
                    return false;
                }
            }

            var spec3 = new GrindLineSpec
            {
                Kind = spec.Type,
                Points = new[]
                {
                    new Vector3(rampStart.x, plan.RampStartY, rampStart.y),
                    new Vector3(lineStart.x, plan.LineStartY, lineStart.y),
                    new Vector3(lineEnd.x, plan.LineEndY, lineEnd.y)
                },
                Name = "Rail_" + kind,
                SidePoints = SideLine(rampStart, dir, spec, plan, snow, out float[] under),
                Snow = under,
                SideHalfWidth = kind == RailKind.Pipe ? 0.22f : FenceBoxes.ThinHalf,
                SideMaterial = kind == RailKind.Fence ? FenceMaterial.Wood : FenceMaterial.Metal
            };
            GrindSurface line = GrindLineBuilder.Build(chunkT, spec3);

            // The art's frame: the snow plane under the line's uphill end, turned with the line
            var artRoot = new GameObject("RailArt");
            artRoot.transform.SetParent(line.transform, false);
            artRoot.transform.localPosition = new Vector3(0f, plan.LineStartY - spec.Top - plan.RampStartY, spec.EntryRamp);
            artRoot.transform.localRotation = Quaternion.identity;
            float pitch = plan.PitchDeg;
            Transform art = ArtMeshFactory.AttachModel(RailArt.Key(kind, pitch), () => RailArt.Build(kind, pitch),
                artRoot.transform, template);
            ParkFeatureBuilder.DrawAsProp(art, true);

            reservation = new ParkReservation
            {
                Origin = rampStart - dir * ScatterRails.Reach,
                Dir = dir,
                Length = spec.EntryRamp + spec.Length + 2f * ScatterRails.Reach,
                HalfWidthStart = ScatterRails.Across,
                HalfWidthEnd = ScatterRails.Across
            };
            return true;
        }

        // The riding line at every snow sample from the ramp's foot to the line's end, for the solid side
        private static Vector3[] SideLine(Vector2 rampStart, Vector2 dir, in RailSpec spec, in RailPlan plan, float[] snow, out float[] under)
        {
            float end = spec.EntryRamp + spec.Length;
            int count = Mathf.Min(snow.Length, Mathf.FloorToInt(end / ScatterRails.SampleStep) + 1);
            var line = new Vector3[count];
            under = new float[count];
            for (int k = 0; k < count; k++)
            {
                float at = k * ScatterRails.SampleStep;
                Vector2 p = rampStart + dir * at;
                float y = at < spec.EntryRamp
                    ? Mathf.Lerp(plan.RampStartY, plan.LineStartY, at / spec.EntryRamp)
                    : Mathf.Lerp(plan.LineStartY, plan.LineEndY, (at - spec.EntryRamp) / spec.Length);
                line[k] = new Vector3(p.x, y, p.y);
                under[k] = snow[k];
            }
            return line;
        }
    }
}
