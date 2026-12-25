using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Builds a long rail (RailLineSpec): one object holding the line's model (RailLineArt, one
    /// mesh a colour, a 250 m line's in two halves, no colliders of its own) and its grind surfaces, a chain of straight pieces
    /// (GrindLineBuilder) joined by GrindSurface.Next and one LineGroup, so a ride of the whole line
    /// is one grind with one cap of points. Each piece is solid from the side (FenceSolids) where it stands
    /// neither low enough to ride onto nor high enough to ride under. Build does it all at once; Job does it a piece at a time
    /// for a caller that spreads the work over frames.
    /// </summary>
    public static class RailLineBuilder
    {
        /// <summary>The root's name, before the look's.</summary>
        public const string RootName = "RailLine_";

        /// <summary>The model is drawn within this distance (m), and the light one within that.</summary>
        public const float ShowDistance = 300f, LightShowDistance = 220f;

        /// <summary>
        /// The long rail of a spec under parent, in the parent's own frame (a TerrainChunk adopts the
        /// root, so it goes with the chunk; a null parent is the world). spec.Ground gives the snow in
        /// that frame, or spec.Tops the riding heights. Null, building nothing, when the spec's path has
        /// no two points apart or it has neither. snow is the terrain's snow material for the ramp;
        /// left out, the parent chunk's own is used. plain is what the rail's own colours are copied from.
        /// </summary>
        public static GameObject Build(Transform parent, in RailLineSpec spec, Material snow = null, Material plain = null)
        {
            var job = new Job(parent, spec, snow, plain);
            while (job.Step()) { }
            return job.Root;
        }

        /// <summary>One long rail on its way: the plan, the model, drawing it, then a grind surface a step.</summary>
        public sealed class Job
        {
            private readonly Transform _parent;
            private readonly RailLineSpec _spec;
            private readonly Material _snow;
            private readonly Material _plain;
            private RailLinePlan _plan;
            private ArtModel _model;
            private GrindSurface _last;
            private int _stage;
            private int _piece;
            private int _part;
            private float _length;
            private readonly List<Vector3> _points = new List<Vector3>();
            private readonly List<Vector3> _sides = new List<Vector3>();
            private readonly List<float> _snowUnder = new List<float>();

            /// <summary>The line's object: null before it is drawn, and when the spec makes no line.</summary>
            public GameObject Root { get; private set; }

            /// <summary>The grind surfaces so far, the uphill one first: whoever lays two lines side by side joins them (GrindSurface.Twin).</summary>
            public readonly List<GrindSurface> Pieces = new List<GrindSurface>();

            /// <summary>Where the line runs, once planned.</summary>
            public RailLinePlan Plan => _plan;

            public Job(Transform parent, in RailLineSpec spec, Material snow, Material plain = null)
            {
                _parent = parent;
                _spec = spec;
                _snow = snow;
                _plain = plain;
            }

            /// <summary>One piece of the work; false once there is no more.</summary>
            public bool Step()
            {
                switch (_stage)
                {
                    case 0:
                        _plan = RailLinePlan.Make(_spec);
                        if (_plan == null) return Finish();
                        _length = (float)_plan.Length;
                        _stage = 1;
                        return true;

                    case 1:
                        _model = RailLineArt.Build(_spec, _plan, _part, RailLineArt.Parts(_plan));
                        _stage = 2;
                        return true;

                    case 2:
                        // The parent went while the line was on its way
                        if (_part > 0 && Root == null) return Finish();
                        Draw();
                        _model = null;
                        _stage = ++_part < RailLineArt.Parts(_plan) ? 1 : 3;
                        return true;

                    case 3:
                        // The parent went while the line was on its way
                        if (Root == null) return Finish();
                        AddPiece(_piece++);
                        return _piece < _plan.Pieces.Length - 1 || Finish();

                    default:
                        return false;
                }
            }

            private bool Finish()
            {
                _stage = 4;
                return false;
            }

            private void Draw()
            {
                int layer = _parent != null ? _parent.gameObject.layer : ParkFeatureBuilder.GroundLayer;
                TerrainChunk chunk = _parent != null ? _parent.GetComponent<TerrainChunk>() : null;
                if (_part == 0)
                {
                    Root = new GameObject(RootName + _spec.Look);
                    Root.layer = layer;
                    if (chunk != null)
                    {
                        chunk.AdoptObject(Root, Vector3.zero, Quaternion.identity);
                    }
                    else
                    {
                        Root.transform.SetParent(_parent, false);
                    }
                }

                Material snow = _snow;
                if (snow == null && chunk != null)
                {
                    MeshRenderer ground = chunk.GetComponent<MeshRenderer>();
                    if (ground != null) snow = ground.sharedMaterial;
                }
                GroundDetail detail = GroundDetail.Build(_model, snow, _plain, layer, _spec.Light ? LightShowDistance : ShowDistance, false);
                if (detail == null) return;
                detail.gameObject.name = _model.Name;
                detail.transform.SetParent(Root.transform, false);
            }

            private void AddPiece(int piece)
            {
                _points.Clear();
                for (int i = _plan.Pieces[piece]; i <= _plan.Pieces[piece + 1]; i++)
                {
                    _points.Add(new Vector3((float)(_plan.X[i] - _spec.OriginX), (float)_plan.Y[i], (float)(_plan.Z[i] - _spec.OriginZ)));
                }

                bool solid = !_spec.High && RailLineLooks.BodyHalf(_spec.Look) > 0f;
                if (solid) SideLine(_plan.Pieces[piece], _plan.Pieces[piece + 1]);

                var line = new GrindLineSpec
                {
                    Kind = RailLineLooks.Type(_spec.Look),
                    Points = _points.ToArray(),
                    High = _spec.High,
                    PointsCap = _spec.PointsCap > 0 ? _spec.PointsCap : RailLineLooks.CapFor(_length),
                    Name = "RailLinePiece_" + piece,
                    LineGroup = _spec.LineGroup != 0 ? _spec.LineGroup : RailLineLooks.GroupOf(_spec.X[0], _spec.Z[0]),
                    GroupLength = _length,
                    DisplayName = string.IsNullOrEmpty(_spec.Name) ? RailLineLooks.Name(_spec.Look) : _spec.Name,
                    SidePoints = solid ? _sides.ToArray() : null,
                    Snow = solid ? _snowUnder.ToArray() : null,
                    SideHalfWidth = RailLineLooks.BodyHalf(_spec.Look),
                    SideMaterial = RailLineLooks.Material(_spec.Look)
                };
                GrindSurface surface = GrindLineBuilder.Build(Root.transform, in line);
                if (_last != null) _last.Next = surface;
                _last = surface;
                Pieces.Add(surface);
            }

            // The line every SideStep metres with the snow under it, for its solid side
            private void SideLine(int from, int to)
            {
                const double SideStep = 2;
                _sides.Clear();
                _snowUnder.Clear();
                for (int i = from; i < to; i++)
                {
                    double dx = _plan.X[i + 1] - _plan.X[i], dz = _plan.Z[i + 1] - _plan.Z[i];
                    int steps = _spec.Ground != null ? Math.Max(1, (int)Math.Round(Math.Sqrt(dx * dx + dz * dz) / SideStep)) : 1;
                    for (int k = i == from ? 0 : 1; k <= steps; k++)
                    {
                        double t = (double)k / steps, x = _plan.X[i] + dx * t, z = _plan.Z[i] + dz * t;
                        _sides.Add(new Vector3((float)(x - _spec.OriginX), (float)_plan.HeightOn(i, t), (float)(z - _spec.OriginZ)));
                        double under = k == 0 ? _plan.Snow[i] : k == steps ? _plan.Snow[i + 1] : _spec.Ground(x, z);
                        _snowUnder.Add((float)under);
                    }
                }
            }
        }
    }
}
