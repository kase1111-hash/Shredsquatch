using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Toys;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// One rabbit's body: RabbitArt's model, one renderer over nine bones, posed every frame by
    /// RabbitPose. The root stands on the snow under the middle of the body and faces +Z. It
    /// carries a trigger capsule on Default, untagged: throws hit it and the rider rides through
    /// it. The owner (RabbitActor, on the parent) is the shot's target; a hard throw leads the
    /// body by Velocity (IMovingTarget). Every rabbit shares one mesh and its materials.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RabbitBody : MonoBehaviour, IMovingTarget
    {
        // Room for every pose: ears up in mid-hop, and all of it under the snow after a dive
        private static readonly Bounds Room = new Bounds(new Vector3(0f, -0.2f, 0f), new Vector3(2.4f, 5f, 2.4f));

        private static Mesh _mesh;
        private static Material[] _materials;

        private readonly RabbitPose _pose = new RabbitPose();
        private SkinnedMeshRenderer _skin;
        private Transform[] _bones;
        private bool _shadows;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _mesh = null;
            _materials = null;
        }

        /// <summary>How it goes on from where it is, metres a second in world space: set by its owner whenever it moves it.</summary>
        public Vector3 Velocity { get; set; }

        /// <summary>It keeps its pace across the ground, whatever the slope.</summary>
        public bool GoesLikeABoard => false;

        /// <summary>Its pose, for what its feet did in the last Animate.</summary>
        public RabbitPose Pose => _pose;

        /// <summary>Build a body under parent (local origin, facing its +Z). template is any URP/Lit material to copy. Never null.</summary>
        public static RabbitBody Create(Transform parent, Material template)
        {
            var go = new GameObject("Rabbit");
            go.layer = 0;
            go.transform.SetParent(parent, false);
            var body = go.AddComponent<RabbitBody>();
            body.Build(template);
            return body;
        }

        /// <summary>Build the shared mesh and materials ahead of time (a quiet moment).</summary>
        public static void WarmUp(Material template)
        {
            if (_mesh != null) return;
            SkinnedBodyBuilder.Build("Rabbit", CritterSkin.Build(RabbitArt.BuildBody()), template, Room, out _mesh, out _materials);
        }

        /// <summary>Destroy the shared mesh (the director that owns the rabbits is going away).</summary>
        public static void ReleaseCache()
        {
            if (_mesh != null)
            {
                if (Application.isPlaying) Destroy(_mesh);
                else DestroyImmediate(_mesh);
            }
            _mesh = null;
            _materials = null;
        }

        private void Build(Material template)
        {
            var hit = gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.direction = 2;
            hit.center = new Vector3(0f, RabbitRig.HitCentreY, 0f);
            hit.radius = RabbitRig.HitRadius;
            hit.height = RabbitRig.HitLength;

            WarmUp(template);
            _shadows = true;
            _skin = SkinnedBodyBuilder.CreateRenderer(transform, RabbitRig.BoneNames(), true, out Transform _, out _bones);
            if (_mesh != null)
            {
                _skin.sharedMesh = _mesh;
                _skin.sharedMaterials = _materials;
                _skin.localBounds = Room;
            }

            _pose.Step(0f, default);
            ApplyPose();
        }

        /// <summary>Its shadow, only worth drawing close by.</summary>
        public void SetShadows(bool on)
        {
            if (_shadows == on || _skin == null) return;
            _shadows = on;
            _skin.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        /// <summary>Advance by dt and pose the body from motion, once a frame.</summary>
        public void Animate(float dt, in RabbitMotion motion)
        {
            _pose.Step(dt, motion);
            ApplyPose();
        }

        private void ApplyPose()
        {
            for (int i = 0; i < _bones.Length; i++)
            {
                Vec3 p = _pose.Position[i];
                Vec3 a = _pose.Axis[i];
                Vec3 f = _pose.Front[i];
                Transform bone = _bones[i];
                bone.localPosition = new Vector3(p.X, p.Y, p.Z);
                bone.localRotation = Quaternion.LookRotation(new Vector3(f.X, f.Y, f.Z), new Vector3(a.X, a.Y, a.Z));
            }
        }
    }
}
