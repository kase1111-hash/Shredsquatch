using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>The rescue sled as it is seen: the tub with the patient tucked in, and the rope to the rider. SledTow says where it is.</summary>
    public sealed class RescueSled
    {
        private const float TipSeconds = 0.55f;
        private const float TipAngle = 78f;         // on its side, resting on the rail

        private static readonly ArtColor RopeColor = new ArtColor(0.95f, 0.8f, 0.2f);

        private readonly SledRope _rope = new SledRope();
        private readonly Vector3[] _points = new Vector3[(SledRope.Pieces + 1) * SledRope.Sides];
        private readonly Vector3[] _normals = new Vector3[(SledRope.Pieces + 1) * SledRope.Sides];
        private readonly Transform _ropeRoot;
        private readonly Mesh _ropeMesh;
        private float _tip;
        private float _tipSide;

        public Transform Root { get; }

        public RescueFigure Patient { get; }

        /// <summary>The rope is drawn.</summary>
        public bool RopeShown => _ropeRoot.gameObject.activeSelf;

        /// <summary>It lies on its side.</summary>
        public bool Tipped => _tipSide != 0f;

        public RescueSled(Transform parent, Material template)
        {
            Root = new GameObject("RescueSled").transform;
            Root.SetParent(parent, false);
            ParkFeatureBuilder.DrawAsProp(ArtMeshFactory.AttachModel("Rescue/Sled", () => RescueArt.Sled(true), Root, template), true);

            Patient = new RescueFigure("Patient", Root);
            Patient.Root.localPosition = new Vector3(0f, RescueArt.BedY, 0f);
            Patient.SetVisible(true);

            _ropeMesh = new Mesh { name = "RescueRope" };
            _ropeMesh.MarkDynamic();
            _ropeMesh.vertices = _points;
            _ropeMesh.normals = _normals;
            _ropeMesh.triangles = SledRope.Triangles();
            var colour = new ArtPart { Name = "rope", Color = RopeColor, Smoothness = 0.1f };
            _ropeRoot = ProceduralRig.CreatePart("RescueRope", _ropeMesh, parent, ArtMeshFactory.GetPlainMaterial(colour, template));

            SetVisible(false);
        }

        public bool IsVisible => Root.gameObject.activeSelf;

        public void SetVisible(bool visible)
        {
            if (Root.gameObject.activeSelf != visible) Root.gameObject.SetActive(visible);
            if (!visible) HideRope();
        }

        /// <summary>Back on its runners.</summary>
        public void Right()
        {
            _tip = 0f;
            _tipSide = 0f;
        }

        /// <summary>Over it goes, onto its left (-1) or its right side (1).</summary>
        public void Tip(float side)
        {
            if (_tipSide == 0f) _tipSide = side < 0f ? -1f : 1f;
        }

        /// <summary>Stand it at a pose, lift metres higher than that has it.</summary>
        public void Place(in SledPose pose, float lift, float dt)
        {
            float angle = 0f;
            float raised = lift;
            if (_tipSide != 0f)
            {
                _tip = Mathf.Min(1f, _tip + dt / TipSeconds);
                float t = ProceduralAnimation.EaseInOutCubic(_tip);
                angle = TipAngle * t * _tipSide;

                // Round its lower rail, so that none of it goes into the snow
                raised += Mathf.Sin(Mathf.Abs(angle) * Mathf.Deg2Rad) * (RescueArt.SledHalfWidth + 0.02f);
            }

            var at = new Vector3((float)pose.X, CourseOrigin.WorldY(pose.Y) + raised, CourseOrigin.WorldZ(pose.Z));
            Quaternion turn = Quaternion.Euler(pose.Pitch * Mathf.Rad2Deg, pose.Yaw * Mathf.Rad2Deg, -pose.Roll * Mathf.Rad2Deg - angle);
            Root.SetPositionAndRotation(at, turn);
        }

        /// <summary>The rope from the sled's ring to the rider's waist.</summary>
        public void Tie(Vector3 waist)
        {
            // About the sled's own place, where its numbers are small and the world may move under it
            Vector3 origin = Root.position;
            Vector3 ring = Root.TransformPoint(0f, RescueArt.RingY, RescueArt.RingZ) - origin;
            Vector3 end = waist - origin;
            _rope.Hang(new Vec3(ring.x, ring.y, ring.z), new Vec3(end.x, end.y, end.z));
            for (int i = 0; i < _points.Length; i++)
            {
                Vec3 p = _rope.Points[i], n = _rope.Normals[i];
                _points[i] = new Vector3(p.X, p.Y, p.Z);
                _normals[i] = new Vector3(n.X, n.Y, n.Z);
            }
            _ropeMesh.vertices = _points;
            _ropeMesh.normals = _normals;
            _ropeMesh.RecalculateBounds();
            _ropeRoot.position = origin;
            if (!_ropeRoot.gameObject.activeSelf) _ropeRoot.gameObject.SetActive(true);
        }

        public void HideRope()
        {
            if (_ropeRoot.gameObject.activeSelf) _ropeRoot.gameObject.SetActive(false);
        }

        /// <summary>The world moved.</summary>
        public void Shift(Vector3 delta)
        {
            Root.position += delta;
            _ropeRoot.position += delta;
        }

        /// <summary>The mesh made for this rope alone (the models are shared, and stay).</summary>
        public void Dispose()
        {
            if (_ropeMesh != null) Object.Destroy(_ropeMesh);
        }
    }
}
