using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// One owl's body: OwlArt's model, one renderer over five bones, posed every frame by OwlPose.
    /// The root is under its feet and faces +Z. It carries a trigger capsule on Default, untagged:
    /// throws hit it and the rider rides through it. The two kinds have a mesh and materials each,
    /// shared by every owl; a pooled body changes from one kind to the other.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwlBody : MonoBehaviour
    {
        private const int KindCount = 2;

        // Room for every pose, the wings up or down and the bird leaning over
        private static readonly Bounds Room = new Bounds(new Vector3(0f, 0.3f, 0f), new Vector3(2f, 2f, 2f));

        private static readonly Mesh[] Meshes = new Mesh[KindCount];
        private static readonly Material[][] Materials = new Material[KindCount][];

        private readonly OwlPose _pose = new OwlPose();
        private SkinnedMeshRenderer _skin;
        private Transform[] _bones;
        private Material _template;
        private bool _shadows;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            for (int i = 0; i < KindCount; i++)
            {
                Meshes[i] = null;
                Materials[i] = null;
            }
        }

        public OwlKind Kind { get; private set; }

        /// <summary>The renderer, for tests and pictures.</summary>
        public SkinnedMeshRenderer Skin => _skin;

        /// <summary>The middle of its head in the world: what looks for it looks here.</summary>
        public Vector3 Face => _bones[(int)OwlBone.Head].position;

        /// <summary>Build a body under parent (local origin, facing its +Z). template is any URP/Lit material to copy. Never null.</summary>
        public static OwlBody Create(Transform parent, Material template)
        {
            var go = new GameObject("Owl");
            go.layer = 0;
            go.transform.SetParent(parent, false);
            var body = go.AddComponent<OwlBody>();
            body.Build(template);
            return body;
        }

        /// <summary>Build a kind's shared mesh and materials ahead of time (a quiet moment).</summary>
        public static void WarmUp(OwlKind kind, Material template)
        {
            int index = (int)kind;
            if (Meshes[index] != null) return;
            SkinnedBodyBuilder.Build("Owl" + kind, CritterSkin.Build(OwlArt.BuildBody(kind)), template, Room,
                out Meshes[index], out Materials[index]);
        }

        /// <summary>Destroy the shared meshes (the director that owns the owls is going away).</summary>
        public static void ReleaseCache()
        {
            for (int i = 0; i < KindCount; i++)
            {
                if (Meshes[i] != null)
                {
                    if (Application.isPlaying) Destroy(Meshes[i]);
                    else DestroyImmediate(Meshes[i]);
                }
                Meshes[i] = null;
                Materials[i] = null;
            }
        }

        private void Build(Material template)
        {
            _template = template;
            var hit = gameObject.AddComponent<CapsuleCollider>();
            hit.isTrigger = true;
            hit.direction = 1;
            hit.center = new Vector3(0f, OwlRig.HitCentreY, 0f);
            hit.radius = OwlRig.HitRadius;
            hit.height = OwlRig.HitHeight;

            _shadows = true;
            _skin = SkinnedBodyBuilder.CreateRenderer(transform, OwlRig.BoneNames(), true, out Transform _, out _bones);
            Wear(OwlKind.Brown);
            ApplyPose();
        }

        /// <summary>Be an owl of this kind from now on.</summary>
        public void Wear(OwlKind kind)
        {
            Kind = kind;
            transform.localScale = Vector3.one * OwlRig.SizeOf(kind);
            WarmUp(kind, _template);
            if (Meshes[(int)kind] == null) return;
            _skin.sharedMesh = Meshes[(int)kind];
            _skin.sharedMaterials = Materials[(int)kind];
            _skin.localBounds = Room;
        }

        /// <summary>Its shadow, only worth drawing close by.</summary>
        public void SetShadows(bool on)
        {
            if (_shadows == on || _skin == null) return;
            _shadows = on;
            _skin.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        /// <summary>Pose the body from motion, once a frame.</summary>
        public void Show(in OwlMotion motion)
        {
            _pose.Set(motion);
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

            var wing = new Vector3(1f, _pose.WingStretch, 1f);
            _bones[(int)OwlBone.WingLeft].localScale = wing;
            _bones[(int)OwlBone.WingRight].localScale = wing;
        }
    }
}
