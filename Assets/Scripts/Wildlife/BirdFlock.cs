using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Toys;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// One flock of little birds: five to eight of them sitting on a tree's crown, which burst
    /// out of it together and fly off up and away. The whole flock is one skinned mesh (every
    /// flock shares it): three bones a bird, the body and its two wings, every vertex bound
    /// rigidly to one bone. Birds a smaller flock does not use are folded away to nothing.
    ///
    /// The bird species places, flushes and retires flocks; a flock only holds its birds and
    /// poses them. It hears throws landing by its tree for itself while it is out. No collider:
    /// birds are not something to hit or to ride into.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BirdFlock : MonoBehaviour
    {
        private const int MaxBirds = BirdRig.MaxBirds;

        /// <summary>Bounds round the birds: half a wingspan and a little more.</summary>
        private const float BoundsMargin = 0.6f;

        /// <summary>Spare birds are folded to this scale: a speck no camera can draw.</summary>
        private const float Gone = 1e-4f;

        // The mesh every flock shares, built once; the flocks built so far still in the scene
        private static Mesh _mesh;
        private static Material[] _materials;
        private static int _live;

        private BirdSpecies _species;
        private WildlifeDirector _director;
        private Transform _rig;
        private readonly Transform[] _bodies = new Transform[MaxBirds];
        private readonly Transform[] _leftWings = new Transform[MaxBirds];
        private readonly Transform[] _rightWings = new Transform[MaxBirds];
        private SkinnedMeshRenderer _skin;
        private Action<ShotLanded> _onShot;
        private Quaternion _foldedLeft = Quaternion.identity;
        private Quaternion _foldedRight = Quaternion.identity;
        private bool _built;

        private BirdState _state = BirdState.Flown;
        private Collider _tree;
        private Vector3 _treeBase;
        private float _treeHeight;
        private Vector3 _crown;
        private int _count;
        private int _seed;
        private readonly Vector3[] _perches = new Vector3[MaxBirds];
        private readonly float[] _perchYaws = new float[MaxBirds];
        private readonly BirdFlightPlan[] _plans = new BirdFlightPlan[MaxBirds];
        private Vector3 _centre;
        private float _flightTime;
        private float _idleTime;
        private bool _shotHeard;
        private Vector3 _shotPoint;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _mesh = null;
            _materials = null;
            _live = 0;
        }

        #region For scripted use and tests

        /// <summary>Perched on its tree, bursting out of it, or flown (gone, back in the pool).</summary>
        public BirdState State => _state;

        /// <summary>Birds in the flock (0 once it has flown).</summary>
        public int BirdCount => _state == BirdState.Flown ? 0 : _count;

        /// <summary>The tree it sits in, or burst out of (null once it has flown, or if the tree is gone).</summary>
        public Collider Tree => _state == BirdState.Flown ? null : _tree;

        /// <summary>
        /// For scripted use and tests: the flock bursts out of its tree now, away from the rider,
        /// as if the rider had come close. Nothing happens unless it is perched.
        /// </summary>
        public void Flush()
        {
            Vector3 from = _director != null ? _director.RiderPosition : _treeBase - Vector3.forward;
            Burst(from);
        }

        #endregion

        #region For the species

        /// <summary>Where the trunk meets the snow.</summary>
        internal Vector3 TreeBase => _treeBase;

        /// <summary>How tall its tree is, metres.</summary>
        internal float TreeHeight => _treeHeight;

        /// <summary>The middle of the birds as they sat: where the burst came from.</summary>
        internal Vector3 Crown => _crown;

        /// <summary>The middle of the birds now.</summary>
        internal Vector3 Centre => _centre;

        /// <summary>Seconds since it burst out of its tree.</summary>
        internal float FlightTime => _flightTime;

        /// <summary>Some camera drew it last frame.</summary>
        internal bool Seen => _skin != null && _skin.isVisible;

        /// <summary>Its tree has been knocked down or taken away.</summary>
        internal bool TreeGone => _tree == null || !_tree.enabled || !_tree.gameObject.activeInHierarchy;

        /// <summary>A throw landed close to its tree since the last call (and where); the news is used up.</summary>
        internal bool TakeShot(out Vector3 point)
        {
            point = _shotPoint;
            bool heard = _shotHeard;
            _shotHeard = false;
            return heard;
        }

        #endregion

        private void Awake()
        {
            _onShot = HandleShot;
            _foldedLeft = Folded(true);
            _foldedRight = Folded(false);
        }

        private void OnEnable()
        {
            if (_onShot != null) ToyEvents.ShotLandedAt += _onShot;
        }

        private void OnDisable()
        {
            if (_onShot != null) ToyEvents.ShotLandedAt -= _onShot;
        }

        private void OnDestroy()
        {
            if (!_built) return;
            _built = false;

            // The last flock out takes the shared mesh with it (the materials are shared art and stay)
            _live--;
            if (_live > 0) return;
            _live = 0;
            if (_mesh != null) Destroy(_mesh);
            _mesh = null;
            _materials = null;
        }

        #region Building

        /// <summary>Build the mesh all flocks share ahead of time. template is any URP/Lit material to copy (null: the shader by name).</summary>
        internal static bool WarmUp(Material template)
        {
            if (_mesh == null || _materials == null) BuildMesh(template);
            return _mesh != null;
        }

        /// <summary>Make the flock's bones and its skinned body. Inactive until it is perched on a tree.</summary>
        internal void Build(BirdSpecies species, WildlifeDirector director, Material template)
        {
            _species = species;
            _director = director;
            gameObject.layer = 0;

            _rig = new GameObject("Rig").transform;
            _rig.SetParent(transform, false);

            var bones = new Transform[BirdRig.BoneCount];
            for (int i = 0; i < MaxBirds; i++)
            {
                Transform body = new GameObject("Bird" + i).transform;
                body.SetParent(_rig, false);
                Transform left = new GameObject("WingLeft").transform;
                left.SetParent(body, false);
                left.localPosition = ToVector(BirdRig.ShoulderLeft);
                Transform right = new GameObject("WingRight").transform;
                right.SetParent(body, false);
                right.localPosition = ToVector(BirdRig.ShoulderRight);

                _bodies[i] = body;
                _leftWings[i] = left;
                _rightWings[i] = right;
                bones[i * BirdRig.BonesPerBird + BirdRig.Body] = body;
                bones[i * BirdRig.BonesPerBird + BirdRig.WingLeft] = left;
                bones[i * BirdRig.BonesPerBird + BirdRig.WingRight] = right;
            }

            var shape = new GameObject("Birds");
            shape.layer = gameObject.layer;
            shape.transform.SetParent(transform, false);
            _skin = shape.AddComponent<SkinnedMeshRenderer>();
            _skin.bones = bones;
            _skin.rootBone = _rig;
            _skin.updateWhenOffscreen = false;
            _skin.quality = SkinQuality.Bone1;
            _skin.skinnedMotionVectors = false;
            _skin.shadowCastingMode = ShadowCastingMode.Off;
            _skin.receiveShadows = false;

            if (WarmUp(template))
            {
                _skin.sharedMesh = _mesh;
                _skin.sharedMaterials = _materials;
            }

            _built = true;
            _live++;
            gameObject.SetActive(false);
        }

        // Every bird of the flock in one mesh: one submesh per surface, each vertex on its bone,
        // in the bone's own space (identity bind poses). Readable, so WebGL can skin it on the CPU.
        private static void BuildMesh(Material template)
        {
            ArtModel[] bones = BirdArt.BuildBones();

            var surfaces = new List<ArtPart>();
            int perBird = 0;
            for (int bone = 0; bone < bones.Length; bone++)
            {
                List<ArtPart> parts = bones[bone].Parts;
                for (int p = 0; p < parts.Count; p++)
                {
                    ArtPart part = parts[p];
                    if (part.Vertices.Count == 0) continue;
                    if (IndexOf(surfaces, part.Name) < 0) surfaces.Add(part);
                    perBird += part.Vertices.Count;
                }
            }
            if (perBird == 0 || surfaces.Count == 0) return;

            int vertexCount = perBird * MaxBirds;
            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var weights = new BoneWeight[vertexCount];
            var triangles = new int[surfaces.Count][];
            int next = 0;

            for (int s = 0; s < surfaces.Count; s++)
            {
                int start = next;
                for (int bird = 0; bird < MaxBirds; bird++)
                {
                    for (int bone = 0; bone < bones.Length; bone++)
                    {
                        List<ArtPart> parts = bones[bone].Parts;
                        int boneIndex = bird * BirdRig.BonesPerBird + bone;
                        for (int p = 0; p < parts.Count; p++)
                        {
                            ArtPart part = parts[p];
                            if (part.Name != surfaces[s].Name) continue;

                            for (int v = 0; v < part.Vertices.Count; v++)
                            {
                                vertices[next] = ToVector(part.Vertices[v]);
                                normals[next] = ToVector(part.Normals[v]);
                                weights[next] = new BoneWeight { boneIndex0 = boneIndex, weight0 = 1f };
                                next++;
                            }
                        }
                    }
                }

                // Flat shaded: every triangle has its own three vertices, in order
                var indices = new int[next - start];
                for (int i = 0; i < indices.Length; i++) indices[i] = start + i;
                triangles[s] = indices;
            }

            var bindposes = new Matrix4x4[BirdRig.BoneCount];
            for (int i = 0; i < bindposes.Length; i++) bindposes[i] = Matrix4x4.identity;

            var mesh = new Mesh { name = "BirdFlock" };
            if (vertexCount > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.boneWeights = weights;
            mesh.bindposes = bindposes;
            mesh.subMeshCount = surfaces.Count;
            for (int s = 0; s < surfaces.Count; s++) mesh.SetTriangles(triangles[s], s, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);

            var materials = new Material[surfaces.Count];
            for (int s = 0; s < surfaces.Count; s++) materials[s] = ArtMeshFactory.GetPlainMaterial(surfaces[s], template);

            _mesh = mesh;
            _materials = materials;
        }

        private static int IndexOf(List<ArtPart> surfaces, string name)
        {
            for (int i = 0; i < surfaces.Count; i++)
            {
                if (surfaces[i].Name == name) return i;
            }
            return -1;
        }

        #endregion

        #region Perched

        /// <summary>
        /// Sit count birds on tree, at positions (world) facing yaws (radians about +Y from +Z,
        /// world), the trunk's foot at treeBase, the tree treeHeight metres tall. seed makes
        /// each bird's flight its own.
        /// </summary>
        internal void Perch(Collider tree, Vector3 treeBase, float treeHeight, int seed, int count, Vector3[] positions,
            float[] yaws)
        {
            if (count > MaxBirds) count = MaxBirds;
            if (count < 1) count = 1;

            _tree = tree;
            _treeBase = treeBase;
            _treeHeight = treeHeight;
            _seed = seed;
            _count = count;
            _flightTime = 0f;
            _idleTime = 0f;
            _shotHeard = false;

            Vector3 sum = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                _perches[i] = positions[i];
                _perchYaws[i] = yaws[i];
                sum += positions[i];
            }
            _crown = sum / count;
            _centre = _crown;

            // The flock's root sits in the crown, square to the world, and the birds round it
            transform.SetPositionAndRotation(_crown, Quaternion.identity);
            _rig.localPosition = Vector3.zero;
            _rig.localRotation = Quaternion.identity;

            if (_skin.sharedMesh == null && WarmUp(_species != null && _director != null ? _director.Template() : null))
            {
                _skin.sharedMesh = _mesh;
                _skin.sharedMaterials = _materials;
            }

            _state = BirdState.Perched;
            gameObject.SetActive(true);
            PoseAll(0f);
        }

        /// <summary>Sitting: now and then a bird looks about. Only worth it where it can be seen up close.</summary>
        internal void Idle(float dt, bool closeAndSeen)
        {
            _idleTime += dt;
            if (closeAndSeen) PoseAll(_idleTime);
        }

        // Every bird on its perch, wings folded, glancing about with the time
        private void PoseAll(float time)
        {
            Vector3 root = transform.position;
            for (int i = 0; i < MaxBirds; i++)
            {
                if (i >= _count)
                {
                    Hide(i);
                    continue;
                }
                PosePerched(i, root, time);
            }
            FitBounds(root);
        }

        private void PosePerched(int i, Vector3 root, float time)
        {
            // A slow look to and fro, each bird to its own rhythm
            float rate = 0.6f + 0.07f * ((i * 5 + _seed) & 7);
            float look = time > 0f ? 0.45f * Mathf.Sin(time * rate + i * 1.7f) : 0f;

            Transform body = _bodies[i];
            body.localScale = Vector3.one;
            body.localPosition = _perches[i] - root;
            body.localRotation = Quaternion.Euler(0f, (_perchYaws[i] + look) * Mathf.Rad2Deg, 0f);
            _leftWings[i].localRotation = _foldedLeft;
            _rightWings[i].localRotation = _foldedRight;
        }

        private void Hide(int i)
        {
            Transform body = _bodies[i];
            body.localScale = new Vector3(Gone, Gone, Gone);
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.identity;
        }

        #endregion

        #region Bursting

        /// <summary>
        /// Out of the tree: every bird its own way in a fan away from from (the rider, a throw,
        /// the Sasquatch), a puff of snow shaken off the crown, and the news told. Only from a perch.
        /// </summary>
        internal void Burst(Vector3 from)
        {
            if (_state != BirdState.Perched) return;

            Vector3 away = _crown - from;
            away.y = 0f;
            if (away.sqrMagnitude < 0.25f)
            {
                away = _director != null ? _director.RiderForward : Vector3.forward;
                away.y = 0f;
            }
            if (away.sqrMagnitude < 1e-4f) away = Vector3.forward;
            away.Normalize();

            for (int i = 0; i < _count; i++) _plans[i] = BirdFlight.Plan(_seed, i, _count, away.x, away.z);

            _state = BirdState.Bursting;
            _flightTime = 0f;
            _shotHeard = false;
            if (_species != null) _species.Stamp(this);

            if (_director != null)
            {
                _director.Puff(_crown + Vector3.up * 0.2f, away * 1.5f + Vector3.up * 1.2f, 10 + _count, 2.2f, 0.1f,
                    _treeBase.y);
                _director.Tell(new WildlifeNews(WildlifeMoment.FlockFlushed, _crown, transform, _count));
            }
        }

        /// <summary>Fly on by dt: every bird along its own flight, the bounds round them all.</summary>
        internal void Fly(float dt)
        {
            if (_state != BirdState.Bursting) return;
            _flightTime += dt;

            Vector3 root = transform.position;
            for (int i = 0; i < MaxBirds; i++)
            {
                if (i >= _count)
                {
                    Hide(i);
                    continue;
                }

                BirdFlight.Sample(_plans[i], _flightTime, out BirdFlightPose pose);
                if (!pose.Flying)
                {
                    PosePerched(i, root, 0f);
                    continue;
                }

                Transform body = _bodies[i];
                body.localScale = Vector3.one;
                body.localPosition = _perches[i] + new Vector3(pose.X, pose.Y, pose.Z) - root;
                body.localRotation = Quaternion.Euler(-pose.Pitch * Mathf.Rad2Deg, pose.Yaw * Mathf.Rad2Deg,
                    -pose.Bank * Mathf.Rad2Deg);

                float wing = pose.Wing * Mathf.Rad2Deg;
                _leftWings[i].localRotation = Quaternion.Euler(0f, 0f, 90f - wing);
                _rightWings[i].localRotation = Quaternion.Euler(0f, 0f, wing - 90f);
            }
            FitBounds(root);
        }

        #endregion

        /// <summary>The world moved by delta (CourseOrigin): the flock, its perches and its tree's place go with it.</summary>
        internal void Shift(Vector3 delta)
        {
            if (_state == BirdState.Flown) return;
            transform.position += delta;
            _treeBase += delta;
            _crown += delta;
            _centre += delta;
            _shotPoint += delta;
            for (int i = 0; i < _count; i++) _perches[i] += delta;
        }

        /// <summary>Gone: off the screen and back in the pool, with nothing left to say.</summary>
        internal void Retire()
        {
            _state = BirdState.Flown;
            _tree = null;
            _shotHeard = false;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        // The renderer is culled by these bounds, so they follow the birds wherever they fly
        private void FitBounds(Vector3 root)
        {
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (int i = 0; i < _count; i++)
            {
                Vector3 p = _bodies[i].localPosition;
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
            if (_count <= 0) min = max = Vector3.zero;

            Vector3 margin = new Vector3(BoundsMargin, BoundsMargin, BoundsMargin);
            var bounds = new Bounds();
            bounds.SetMinMax(min - margin, max + margin);
            _skin.localBounds = bounds;
            _centre = root + bounds.center;
        }

        private void HandleShot(ShotLanded shot)
        {
            if (_state != BirdState.Perched) return;
            if (!BirdRules.ShotFlushes(shot.Point.x - _treeBase.x, shot.Point.z - _treeBase.z)) return;

            _shotHeard = true;
            _shotPoint = shot.Point;
        }

        private static Quaternion Folded(bool left)
        {
            BirdRig.FoldedWing(left, out Vec3 span, out Vec3 front);
            return Quaternion.LookRotation(ToVector(front), ToVector(span));
        }

        private static Vector3 ToVector(Vec3 v)
        {
            return new Vector3(v.X, v.Y, v.Z);
        }
    }
}
