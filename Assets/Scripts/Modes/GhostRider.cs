using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The ghost as it is seen: the rider's own outfit, hat, hair and clothes as one see-through figure (GhostFigure),
    /// moved by the rider's own poses (RiderPoseSolver, RiderBody). Nothing touches it and it touches
    /// nothing: it has no colliders and casts no shadow. What it is behind it shows through, faintly.
    /// </summary>
    public sealed class GhostRider
    {
        private const string ShaderName = "Shredsquatch/Ghost Rider";

        // After the tracks and the trails on the snow, before the snowfall. The hidden tone comes first,
        // while the depth is still the world's alone: after the ghost's own it would find its far arm
        // hidden by its chest
        private const int HiddenQueue = 2996, DepthQueue = 2997, ColorQueue = 2998;

        // It leans into its turns as a rider does: degrees for each degree a second it turns, and the most
        private const float LeanPerTurn = 0.45f;
        private const float MostLean = 32f;
        private const float LeanRate = 6f;          // 1/s
        private const float TuckKmh = 95f;

        private static readonly int SolidId = Shader.PropertyToID("_Solid");

        // Room for the arms and the board in any pose, round the hips (m)
        private static readonly Bounds Reach = new Bounds(new Vector3(0f, -0.1f, 0f), new Vector3(3f, 3.4f, 3f));

        private readonly GameObject _object;
        private readonly Transform _root;
        private readonly Transform _rig;
        private readonly Transform _board;
        private readonly RiderBody _body;
        private readonly RiderPoseSolver _solver = new RiderPoseSolver();
        private readonly SkinnedMeshRenderer _skin;
        private readonly Material[] _materials;
        private readonly Transform _pom;
        private readonly Transform _ties;
        private readonly Transform[] _strands = new Transform[HairArt.MostStrands];
        private HatBounce _bounce;
        private HairSwing _swing;
        private Mesh _mesh;
        private RiderLook _look;
        private HatStyle _hat;
        private RiderClothes _clothes;
        private RiderExtras _extras;
        private bool _holdsHat;
        private float _lean;
        private float _solid = -1f;

        /// <summary>The ghost, out of sight and undressed; null when its shader is not in the build.</summary>
        public static GhostRider Create(Transform parent)
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogWarning("[GhostRider] Shader '" + ShaderName + "' is not available; the race goes on without a figure");
                return null;
            }
            return new GhostRider(parent, shader);
        }

        private GhostRider(Transform parent, Shader shader)
        {
            _object = new GameObject("Ghost");
            _object.layer = parent.gameObject.layer;
            _object.SetActive(false);
            _root = _object.transform;
            _root.SetParent(parent, false);
            _rig = NewChild("Rig", _root);

            _materials = new[] { Hidden(shader), Depth(shader), Colored(shader) };

            // The rider's body is borrowed for its sockets: they are the bones. Its own pieces stay unseen
            _board = NewChild("Board", _rig);
            _board.localScale = new Vector3(RiderProportions.BoardWidth, RiderProportions.BoardThickness, RiderProportions.BoardLength);
            _body = new RiderBody(_rig, _board, _materials[2]);
            Renderer[] pieces = _rig.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < pieces.Length; i++) pieces[i].enabled = false;

            Transform head = _body.Socket(RiderSocket.Head);
            _pom = NewChild("Pom", head);
            _ties = NewChild("Ties", head);

            var bones = new Transform[GhostFigure.BoneCount];
            for (int i = 0; i < RiderGearArt.SocketCount; i++) bones[i] = _body.Socket((RiderSocket)i);
            bones[GhostFigure.PomBone] = _pom;
            bones[GhostFigure.TiesBone] = _ties;
            for (int i = 0; i < _strands.Length; i++) bones[GhostFigure.HairBone + i] = _strands[i] = NewChild("Strand", head);

            _skin = NewChild("Body", _root).gameObject.AddComponent<SkinnedMeshRenderer>();
            _skin.bones = bones;
            _skin.rootBone = _rig;
            _skin.updateWhenOffscreen = false;
            _skin.quality = SkinQuality.Bone1;
            _skin.skinnedMotionVectors = false;
            _skin.shadowCastingMode = ShadowCastingMode.Off;
            _skin.receiveShadows = false;
            _skin.lightProbeUsage = LightProbeUsage.Off;
            _skin.reflectionProbeUsage = ReflectionProbeUsage.Off;

            // More materials than the mesh has parts: the one part is drawn once with each
            _skin.sharedMaterials = _materials;
        }

        /// <summary>Whether it has been dressed since it was made.</summary>
        public bool IsDressed => _mesh != null;

        /// <summary>The ghost's feet.</summary>
        public Transform Root => _root;

        public bool IsVisible => _object != null && _object.activeSelf;

        /// <summary>Triangles in the figure, drawn three times.</summary>
        public int Triangles { get; private set; }

        /// <summary>
        /// Put on this outfit, hat, clothes, goggles, gloves and hair (only their shape is to be seen); without the
        /// last ones what the outfit has always had. Does nothing when it already wears them.
        /// </summary>
        public void Dress(RiderLook look, HatStyle chosen, RiderClothes chosenClothes = default, RiderExtras chosenExtras = default)
        {
            HatStyle hat = GhostFigure.HatOf(look, chosen);
            RiderClothes clothes = GhostFigure.ClothesOf(look, chosenClothes);
            RiderExtras extras = GhostFigure.ExtrasOf(look, chosenExtras);
            if (_mesh != null && look == _look && hat == _hat && clothes.Equals(_clothes) && extras.Equals(_extras)) return;

            GhostFigure figure = GhostFigure.Build(look, hat, clothes, extras);
            Mesh mesh = MeshOf(figure);
            if (_mesh != null) Discard(_mesh);
            _mesh = mesh;
            _look = look;
            _hat = hat;
            _clothes = clothes;
            _extras = extras;
            _holdsHat = figure.HoldsHat;
            Triangles = figure.Triangles.Count / 3;

            _pom.localPosition = ToVector(figure.PomAnchor);
            _pom.localRotation = Quaternion.identity;
            _ties.localPosition = ToVector(figure.TiesAnchor);
            _ties.localRotation = Quaternion.identity;
            _bounce = new HatBounce(figure.HasPom ? _pom : null, figure.HasTies ? _ties : null);
            _swing = HangStrands(figure.Strands);
            _swing?.OverTheBack(figure.Outfit, false);

            _skin.sharedMesh = mesh;
            _skin.localBounds = Reach;
        }

        // The bones of the strands hang from the head or from one another; those it has none for lie on the head
        private HairSwing HangStrands(IReadOnlyList<HairStrand> strands)
        {
            Transform head = _body.Socket(RiderSocket.Head);
            var hung = new Transform[strands.Count];
            for (int i = 0; i < _strands.Length; i++) _strands[i].SetParent(head, false);
            for (int i = 0; i < _strands.Length; i++)
            {
                bool used = i < strands.Count;
                Transform bone = _strands[i];
                if (used && strands[i].Parent >= 0) bone.SetParent(_strands[strands[i].Parent], false);
                bone.localPosition = used ? ToVector(strands[i].Anchor) : Vector3.zero;
                bone.localRotation = Quaternion.identity;
                bone.localScale = Vector3.one;
                if (used) hung[i] = bone;
            }
            return hung.Length > 0 ? new HairSwing(hung, strands) : null;
        }

        public void SetVisible(bool visible)
        {
            if (_object != null && _object.activeSelf != visible) _object.SetActive(visible);
        }

        /// <summary>Stand up straight, as at the start of a run.</summary>
        public void Reset()
        {
            _solver.Reset(false);
            _lean = 0f;
            _bounce?.Reset();
            _swing?.Reset();
        }

        /// <summary>How solid it is, of 1.</summary>
        public void SetSolid(float solid)
        {
            if (Mathf.Abs(solid - _solid) < 0.004f) return;
            _solid = solid;
            for (int i = 0; i < _materials.Length; i++) _materials[i].SetFloat(SolidId, solid);
        }

        /// <summary>Crouch and spring off a lip or an edge.</summary>
        public void Jump() => _solver.Jump();

        /// <summary>Come down after this long in the air (s).</summary>
        public void Land(float airTime)
        {
            _solver.Land(airTime);
            _bounce?.Kick(-2f);
            _swing?.Kick(-2f);
        }

        /// <summary>
        /// One frame: stand here, facing this way, this many times life size (GhostGap.Scale), and move as a
        /// rider would who goes at this speed and turns this fast (degrees a second, + to the right).
        /// </summary>
        public void Step(Vector3 feet, Quaternion facing, float scale, float speedKmh, float turnRate, bool grounded, float dt)
        {
            _root.SetPositionAndRotation(feet, facing);
            _root.localScale = new Vector3(scale, scale, scale);

            float lean = Mathf.Clamp(turnRate * LeanPerTurn * Mathf.Clamp01(speedKmh / 40f), -MostLean, MostLean);
            _lean = Mathf.Lerp(_lean, lean, 1f - Mathf.Exp(-LeanRate * dt));

            var input = new RiderPoseInput
            {
                Grounded = grounded,
                SpeedKmh = speedKmh,
                Lean = _lean,
                Steer = Mathf.Clamp(_lean / MostLean, -1f, 1f),
                Tucking = grounded && speedKmh > TuckKmh,
                HoldsHat = _holdsHat
            };
            RiderPose pose = _solver.Step(input, dt);
            _rig.localPosition = pose.RigPosition;
            _rig.localRotation = pose.RigRotation;
            _board.localPosition = pose.BoardPosition;
            _board.localRotation = pose.BoardRotation;
            _body.Place(pose);
            _bounce?.Step(_body.Socket(RiderSocket.Head), dt);
            _swing?.Step(_body.Socket(RiderSocket.Head), _body.Socket(RiderSocket.Torso), dt);
        }

        private static void Discard(Object made)
        {
            if (Application.isPlaying) Object.Destroy(made);
            else Object.DestroyImmediate(made);
        }

        public void Destroy()
        {
            if (_mesh != null) Discard(_mesh);
            for (int i = 0; i < _materials.Length; i++) Discard(_materials[i]);
            if (_object != null) Discard(_object);
        }

        private static Mesh MeshOf(GhostFigure figure)
        {
            int count = figure.Positions.Count;
            var vertices = new List<Vector3>(count);
            var normals = new List<Vector3>(count);
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                vertices.Add(ToVector(figure.Positions[i]));
                normals.Add(ToVector(figure.Normals[i]));
                weights[i] = new BoneWeight { boneIndex0 = figure.Bones[i], weight0 = 1f };
            }

            // Every vertex is in its bone's own space already
            var poses = new Matrix4x4[GhostFigure.BoneCount];
            for (int i = 0; i < poses.Length; i++) poses[i] = Matrix4x4.identity;

            var mesh = new Mesh { name = "Ghost" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(figure.Triangles, 0, false);
            mesh.boneWeights = weights;
            mesh.bindposes = poses;
            mesh.bounds = Reach;
            return mesh;
        }

        private static Vector3 ToVector(Vec3 v) => new Vector3(v.X, v.Y, v.Z);

        // Where something stands in front of it: one faint tone, once
        private static Material Hidden(Shader shader)
        {
            Material material = New(shader, "GhostHidden", HiddenQueue);
            material.SetFloat("_Flat", 1f);
            material.SetFloat("_ZTest", (float)CompareFunction.Greater);
            material.SetFloat("_StencilComp", (float)CompareFunction.NotEqual);
            material.SetFloat("_StencilPass", (float)StencilOp.Replace);
            return material;
        }

        private static Material Depth(Shader shader)
        {
            Material material = New(shader, "GhostDepth", DepthQueue);
            material.SetFloat("_ZWrite", 1f);
            material.SetFloat("_ColorMask", 0f);
            return material;
        }

        private static Material Colored(Shader shader) => New(shader, "GhostColor", ColorQueue);

        private static Material New(Shader shader, string name, int queue)
        {
            return new Material(shader) { name = name, renderQueue = queue };
        }

        private static Transform NewChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return child.transform;
        }
    }
}
