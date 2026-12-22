using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Builds a long rail (RailLineSpec): one object holding the whole line's model (RailLineArt, one
    /// mesh a colour, no colliders of its own) and its grind surfaces, a chain of straight pieces
    /// (GrindLineBuilder) joined by GrindSurface.Next and one LineGroup, so a ride of the whole line
    /// is one grind with one cap of points. Build does it all at once; Job does it a piece at a time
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
            private float _length;
            private readonly List<Vector3> _points = new List<Vector3>();

            /// <summary>The line's object: null before it is drawn, and when the spec makes no line.</summary>
            public GameObject Root { get; private set; }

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
                        _model = RailLineArt.Build(_spec, _plan);
                        _stage = 2;
                        return true;

                    case 2:
                        Draw();
                        _model = null;
                        _stage = 3;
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
                Root = new GameObject(RootName + _spec.Look);
                int layer = _parent != null ? _parent.gameObject.layer : ParkFeatureBuilder.GroundLayer;
                Root.layer = layer;

                TerrainChunk chunk = _parent != null ? _parent.GetComponent<TerrainChunk>() : null;
                if (chunk != null)
                {
                    chunk.AdoptObject(Root, Vector3.zero, Quaternion.identity);
                }
                else
                {
                    Root.transform.SetParent(_parent, false);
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

                var line = new GrindLineSpec
                {
                    Kind = RailLineLooks.Type(_spec.Look),
                    Points = _points.ToArray(),
                    High = _spec.High,
                    PointsCap = _spec.PointsCap > 0 ? _spec.PointsCap : RailLineLooks.Cap,
                    Name = "RailLinePiece_" + piece,
                    LineGroup = _spec.LineGroup != 0 ? _spec.LineGroup : RailLineLooks.GroupOf(_spec.X[0], _spec.Z[0]),
                    GroupLength = _length,
                    DisplayName = string.IsNullOrEmpty(_spec.Name) ? RailLineLooks.Name(_spec.Look) : _spec.Name
                };
                GrindSurface surface = GrindLineBuilder.Build(Root.transform, in line);
                if (_last != null) _last.Next = surface;
                _last = surface;
            }
        }
    }
}
