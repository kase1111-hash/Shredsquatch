using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The cape on a rider's shoulders: CapeArt's cloth as one skinned mesh on a chain of joints under the
    /// torso's socket, hung and blown by CapeSwing. It tells the swing which way is down, how the air goes
    /// past, and where the legs and the snow are. A plain object, owned and stepped by RiderOutfit.
    /// </summary>
    public sealed class RiderCape
    {
        /// <summary>The name of the cape's root, under the torso socket.</summary>
        public const string Name = "Cape";

        private const float Teleport = 10f;             // as HatSpring: this far in a frame is no movement
        private const float WindSettle = 8f;            // how fast the air's push takes to a new speed, a second
        private const float HardestKnock = 3f;          // metres a second
        private const float ThighRadius = 0.08f, ShinRadius = 0.078f;   // boots and all
        private const float SeatRadius = 0.09f;

        // Room for the cloth in any swing, round the shoulders (m)
        private static readonly Bounds Reach = new Bounds(new Vector3(0f, CapeArt.SeamHeight, -0.2f), new Vector3(2.2f, 2.2f, 2.2f));

        // One mesh for every rider who wears one, made when the first does
        private static Mesh _mesh;

        private readonly RiderBody _body;
        private readonly Transform _torso;
        private readonly GameObject _root;
        private readonly Transform[] _joints = new Transform[CapeArt.Joints];
        private readonly CapeSwing _swing = new CapeSwing();
        private Vector3 _at, _speed, _air;
        private int _known;             // 0 nothing of the shoulders, 1 their place, 2 their velocity too

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _mesh = null;
        }

        public RiderCape(RiderBody body, Material template)
        {
            _body = body;
            _torso = body.Socket(RiderSocket.Torso);
            if (_mesh == null) _mesh = MeshOf(CapeArt.Build());

            _root = NewChild(Name, _torso);
            var bones = new Transform[CapeArt.Joints + 1];
            bones[0] = _root.transform;
            for (int i = 0; i < _joints.Length; i++)
            {
                _joints[i] = bones[i + 1] = NewChild("Joint" + i, _root.transform).transform;
                _joints[i].localPosition = ToVector(CapeArt.Joint(i));
            }

            var skin = NewChild("Cloth", _root.transform).AddComponent<SkinnedMeshRenderer>();
            skin.bones = bones;
            skin.rootBone = _root.transform;
            skin.quality = SkinQuality.Bone2;
            skin.updateWhenOffscreen = false;
            skin.skinnedMotionVectors = false;
            skin.sharedMaterials = new[] { Cloth("Cape", CapeArt.Cloth, template), Cloth("CapeLining", CapeArt.Lining, template) };
            skin.sharedMesh = _mesh;
            skin.localBounds = Reach;
        }

        public Transform Root => _root.transform;

        /// <summary>Whether the rider sits on a bike, whose seat is under and behind him.</summary>
        public bool Seated { get; set; }

        /// <summary>How fast he is meant to be going, for a figure that stands still while he rides (the world's directions, m/s).</summary>
        public Vector3 Wind { get; set; }

        /// <summary>Degrees the snow falls away ahead of his feet.</summary>
        public float SnowPitch { get; set; }

        /// <summary>One frame, once the body is where it will be drawn. No time (a paused game) moves nothing.</summary>
        public void Step(float dt)
        {
            if (!(dt > 0f) || !_root.activeInHierarchy) return;

            Quaternion toTorso = Quaternion.Inverse(_torso.rotation);
            Vector3 at = _torso.TransformPoint(new Vector3(0f, CapeArt.SeamHeight, 0f)), knock = Vector3.zero;
            Vector3 moved = at - _at;
            _at = at;
            if (_known == 0)
            {
                _known = 1;
            }
            else if (moved.sqrMagnitude < Teleport * Teleport)
            {
                Vector3 speed = moved / dt;
                if (_known == 2) knock = Vector3.ClampMagnitude(speed - _speed, HardestKnock);
                else _air = -speed;
                _speed = speed;
                _known = 2;
            }
            _air = Vector3.Lerp(_air, -_speed, 1f - Mathf.Exp(-WindSettle * dt));

            FindWhatIsInTheWay(toTorso);
            _swing.Step(ToVec3(toTorso * Vector3.down), ToVec3(toTorso * (_air - Wind)), ToVec3(toTorso * knock), dt);
            Place();
        }

        /// <summary>He has been put somewhere else: it hangs as it would there.</summary>
        public void Reset()
        {
            _swing.Reset();
            _speed = _air = Vector3.zero;
            _known = 0;
            Place();
        }

        public void SetVisible(bool visible)
        {
            if (_root.activeSelf == visible) return;
            _root.SetActive(visible);
            if (visible) Reset();
        }

        private void FindWhatIsInTheWay(Quaternion toTorso)
        {
            _swing.ClearStops();
            _swing.AddBack();
            AddLimb(RiderSocket.ThighLeft, RiderSocket.ShinLeft, ThighRadius);
            AddLimb(RiderSocket.ThighRight, RiderSocket.ShinRight, ThighRadius);
            AddLimb(RiderSocket.ShinLeft, RiderSocket.FootLeft, ShinRadius);
            AddLimb(RiderSocket.ShinRight, RiderSocket.FootRight, ShinRadius);

            if (Seated)
            {
                // The seat, from under him to its end
                Quaternion rig = toTorso * _body.Rig.rotation;
                _swing.AddLimb(ToVec3(rig * new Vector3(0f, -0.17f, 0f)), ToVec3(rig * new Vector3(0f, -0.13f, -0.32f)), SeatRadius);
            }

            Transform feet = _body.Rig.parent;
            if (feet == null) return;
            Vector3 up = feet.rotation * (Quaternion.Euler(SnowPitch, 0f, 0f) * Vector3.up);
            _swing.SetSnow(ToVec3(toTorso * up), Vector3.Dot(_torso.position - feet.position, up));
        }

        private void AddLimb(RiderSocket from, RiderSocket to, float radius)
        {
            _swing.AddLimb(ToVec3(_torso.InverseTransformPoint(_body.Socket(from).position)),
                ToVec3(_torso.InverseTransformPoint(_body.Socket(to).position)), radius);
        }

        private void Place()
        {
            Vector3 at = ToVector(CapeArt.Joint(0));
            for (int i = 0; i < _joints.Length; i++)
            {
                // The way CapeArt.Turned does it: aside in the cloth's plane, then the plane back
                Quaternion turn = Quaternion.Euler(_swing.Back(i), 0f, 0f) * Quaternion.Euler(0f, 0f, _swing.Aside(i));
                _joints[i].localPosition = at;
                _joints[i].localRotation = turn;
                at += turn * new Vector3(0f, -CapeArt.PanelLength, 0f);
            }
        }

        private static Material Cloth(string name, ArtColor color, Material template)
        {
            return ArtMeshFactory.GetMaterial(new ArtPart { Name = name, Color = color, Smoothness = 0.2f }, template);
        }

        private static Mesh MeshOf(CapeSheet sheet)
        {
            int count = sheet.Vertices.Count;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                vertices[i] = ToVector(sheet.Vertices[i]);
                normals[i] = ToVector(sheet.Normals[i]);
                weights[i] = new BoneWeight
                {
                    boneIndex0 = sheet.First[i], weight0 = 1f - sheet.Blend[i],
                    boneIndex1 = sheet.Second[i], weight1 = sheet.Blend[i]
                };
            }

            var poses = new Matrix4x4[CapeArt.Joints + 1];
            poses[0] = Matrix4x4.identity;
            for (int i = 0; i < CapeArt.Joints; i++) poses[i + 1] = Matrix4x4.Translate(-ToVector(CapeArt.Joint(i)));

            // Left readable, as every mesh made for skinning here is: it is bent on the processor where the
            // graphics card cannot
            var mesh = new Mesh { name = "Cape", vertices = vertices, normals = normals, subMeshCount = 2 };
            mesh.SetTriangles(sheet.Outside, 0, false);
            mesh.SetTriangles(sheet.Inside, 1, false);
            mesh.boneWeights = weights;
            mesh.bindposes = poses;
            mesh.bounds = Reach;
            return mesh;
        }

        private static GameObject NewChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.layer = parent.gameObject.layer;
            child.transform.SetParent(parent, false);
            return child;
        }

        private static Vec3 ToVec3(Vector3 v) => new Vec3(v.x, v.y, v.z);

        private static Vector3 ToVector(Vec3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
