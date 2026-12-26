using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Toys;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// One four-legged animal's body (an elk, the bear, a fox): a code-built model on the shared
    /// quadruped rig, posed every frame from what the animal is doing (CritterMotion).
    ///
    /// The root stands on the ground under the middle of the body and faces +Z. The animal that
    /// owns the body (a parent object) moves and turns the root, sets Velocity, then calls
    /// Animate. The body carries a trigger capsule on Default, untagged, fitted to it
    /// (CritterSize): throws hit it and the rider rides through it. The owner implements
    /// IShotTarget; the aim leads the body by Velocity (IMovingTarget).
    ///
    /// It is one SkinnedMeshRenderer over a transform per bone of the shared rig (CritterBone),
    /// its mesh and materials shared by every body of the same kind and look; the bear adds the
    /// dizzy stars while it is stumbling.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CritterBody : MonoBehaviour, IMovingTarget
    {
        /// <summary>The thrower's dizzy stars, under the same key so the mesh is shared.</summary>
        private const string StarsKey = "Throwing/DizzyStars";
        private const float StarHeight = 0.55f;
        private const float StarSpinSpeed = 260f;

        private const string BaseColor = "_BaseColor";
        private const string Smoothness = "_Smoothness";
        private const string EmissionColor = "_EmissionColor";

        private static readonly ArtColor SnowWhite = new ArtColor(0.95f, 0.97f, 1f);
        private const float SnowSmoothness = 0.3f;

        /// <summary>
        /// A kind's body in one look: the shared mesh, its materials, and the surfaces that take on
        /// the snow (CritterSkin.SnowSurfaces: the coat and all else but the dark eyes, nose, hooves
        /// and claws).
        /// </summary>
        private sealed class Look
        {
            public Mesh Mesh;
            public Material[] Materials;
            public Surface[] Camouflaged;
        }

        /// <summary>A surface that takes on the snow: its submesh, and the finish it blends from.</summary>
        private struct Surface
        {
            public int Index;
            public Color Color;
            public float Smoothness;
            public bool Glows;
            public Color Glow;
        }

        private static Look[][] _looks;
        private static string[] _boneNames;

        private CritterKind _kind;
        private int _variant;
        private CapsuleCollider _hit;
        private SkinnedMeshRenderer _skin;
        private Transform[] _bones;
        private CritterPose _pose;
        private Material _template;
        private Material _snow;
        private Look _look;

        private readonly Vector3[] _footfallAt = new Vector3[CritterRig.LegCount];
        private readonly float[] _footfallYaw = new float[CritterRig.LegCount];
        private int _footfallCount;

        private float _camouflage;
        private MaterialPropertyBlock _block;
        private Material[] _hidden;
        private bool _swapped;

        private Transform _stars;
        private bool _starsFailed;
        private float _starSpin;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _looks = null;
        }

        public CritterKind Kind => _kind;

        public CritterSize Size => CritterSize.Of(_kind);

        /// <summary>Which look the body wears (a bull's antler set, a bear's bare or collared neck, a moose's palms or none; 0 for the other kinds).</summary>
        public int Variant => _variant;

        /// <summary>
        /// How the body goes on from where it is, metres a second in world space, for the aim to
        /// lead it by: set by its owner whenever it moves it.
        /// </summary>
        public Vector3 Velocity { get; set; }

        /// <summary>
        /// Whether the animal goes over the snow as a board does, for the aim to lead it so: set
        /// by its owner (the bear, while it runs or stumbles; tagged or leaving it keeps its pace
        /// across the ground, as an elk or a fox does).
        /// </summary>
        public bool GoesLikeABoard { get; set; }

        /// <summary>World point at the top of the head (antlers included): where a word over the animal goes.</summary>
        public Vector3 TopOfHead
        {
            get
            {
                if (_bones == null || _pose == null) return transform.position + transform.up * Size.Height;
                return _bones[(int)CritterBone.Head].position + transform.up * _pose.Shape.HeadTop;
            }
        }

        /// <summary>Some camera sees the body this frame.</summary>
        public bool IsVisible => _skin != null && _skin.enabled && _skin.isVisible;

        /// <summary>Feet that came down on the snow during the last Animate, for prints.</summary>
        public int FootfallCount => _footfallCount;

        /// <summary>Where footfall index came down (world space, on the sole).</summary>
        public Vector3 FootfallPosition(int index)
        {
            return index >= 0 && index < _footfallCount ? _footfallAt[index] : transform.position;
        }

        /// <summary>The way footfall index points, radians about +Y from +Z (the body's facing then).</summary>
        public float FootfallYaw(int index)
        {
            return index >= 0 && index < _footfallCount ? _footfallYaw[index] : Yaw(transform.forward);
        }

        /// <summary>How far the coat has taken on the snow, 0..1 (as last set).</summary>
        public float Camouflage => _camouflage;

        /// <summary>
        /// Build a body of this kind under parent (local origin, facing the parent's +Z). template
        /// is any URP/Lit material to copy (null: the shader by name); snow is the slope's own
        /// material, which a hiding fox's coat takes on (null: a snow-white copy of template).
        /// Bodies share their meshes per kind. Never null. A bull's antler set comes from the
        /// parent's name (the same name, the same antlers) until SetVariant picks one; a bear's neck is bare until then.
        /// </summary>
        public static CritterBody Create(CritterKind kind, Transform parent, Material template, Material snow = null)
        {
            var go = new GameObject(kind.ToString());
            go.layer = 0;
            go.transform.SetParent(parent, false);
            var body = go.AddComponent<CritterBody>();
            bool bull = kind == CritterKind.ElkBull;
            body.Build(kind, template, snow, bull && parent != null ? StableHash(parent.name) : 0);
            return body;
        }

        /// <summary>
        /// Build a kind's shared meshes and materials ahead of time (a quiet moment): one look
        /// per call. True when every look of the kind is ready.
        /// </summary>
        public static bool WarmUp(CritterKind kind, Material template, Material snow)
        {
            int count = WildlifeArt.VariantCount(kind);
            for (int variant = 0; variant < count; variant++)
            {
                if (IsBuilt(kind, variant)) continue;
                GetLook(kind, variant, template);
                if (snow == null) SnowFallback(template);
                return variant == count - 1;
            }
            return true;
        }

        /// <summary>Destroy the shared meshes (the director that owns the animals is going away).</summary>
        public static void ReleaseCache()
        {
            if (_looks == null) return;
            for (int k = 0; k < _looks.Length; k++)
            {
                Look[] looks = _looks[k];
                if (looks == null) continue;
                for (int v = 0; v < looks.Length; v++)
                {
                    Mesh mesh = looks[v] != null ? looks[v].Mesh : null;
                    if (mesh == null) continue;
                    if (Application.isPlaying) Destroy(mesh);
                    else DestroyImmediate(mesh);
                }
            }
            _looks = null;
        }

        /// <summary>
        /// Wear the look a seed picks (any int; a bull's antler set, the same seed the same antlers; a
        /// bear's WildlifeArt.BareBear or CollaredBear). Other kinds have one look and keep it.
        /// </summary>
        public void SetVariant(int seed)
        {
            int variant = WildlifeArt.Variant(_kind, seed);
            if (variant == _variant && _look != null) return;
            _variant = variant;
            Wear(GetLook(_kind, variant, _template));
        }

        private void Build(CritterKind kind, Material template, Material snow, int seed)
        {
            _kind = kind;
            _template = template;
            _snow = snow;
            CritterSize size = CritterSize.Of(kind);

            _hit = gameObject.AddComponent<CapsuleCollider>();
            _hit.isTrigger = true;
            _hit.direction = 2;
            _hit.center = new Vector3(0f, size.HitCentreY, 0f);
            _hit.radius = size.HitRadius;
            _hit.height = Mathf.Max(size.HitLength, 2f * size.HitRadius);

            _skin = SkinnedBodyBuilder.CreateRenderer(transform, BoneNames(), true, out Transform _, out _bones);
            _pose = new CritterPose(kind);

            _variant = WildlifeArt.Variant(kind, seed);
            Wear(GetLook(kind, _variant, template));

            // Standing on the snow from the first frame
            ApplyPose();
        }

        private void Wear(Look look)
        {
            _look = look;
            _hidden = null;
            _swapped = false;
            if (_skin == null) return;

            if (look == null)
            {
                _skin.sharedMesh = null;
                return;
            }

            _skin.sharedMesh = look.Mesh;
            _skin.sharedMaterials = look.Materials;
            _skin.localBounds = RenderBounds(_kind);

            // The coat keeps whatever camouflage it had
            float amount = _camouflage;
            _camouflage = -1f;
            SetCamouflage(amount);
        }

        /// <summary>
        /// Advance the gait by dt and pose the body from motion. Call once a frame while the
        /// animal is near or seen; skipping frames when it is far is fine.
        /// </summary>
        public void Animate(float dt, in CritterMotion motion)
        {
            if (_pose == null) return;

            _pose.Step(dt, motion);
            ApplyPose();

            _footfallCount = _pose.FootfallCount;
            if (_footfallCount > 0)
            {
                float yaw = Yaw(transform.forward);
                for (int i = 0; i < _footfallCount; i++)
                {
                    Vec3 at = _pose.Footfall(i);
                    _footfallAt[i] = transform.TransformPoint(new Vector3(at.X, at.Y, at.Z));
                    _footfallYaw[i] = yaw;
                }
            }

            if (_kind == CritterKind.Bear) PlaceStars(dt);
        }

        /// <summary>The next Animate jumps straight to its pose instead of blending (after a spawn or a teleport).</summary>
        public void SnapPose()
        {
            if (_pose != null) _pose.Snap();
        }

        /// <summary>
        /// How far the coat has taken on the snow: 0 its own colour, 1 the slope's (the fox lying
        /// hidden, the bear fading away). Its dark eyes, nose, hooves and claws stay dark, and it
        /// keeps its shadow; everything else goes with the coat (the bear's muzzle, and its collar,
        /// glow and all). In between, their colour and gloss blend toward the snow's; at 1 they are
        /// drawn with the snow's own material, so nothing but its shape and those dark bits tell it
        /// from the slope. Only in between does the body carry property blocks.
        /// </summary>
        public void SetCamouflage(float amount)
        {
            if (float.IsNaN(amount)) amount = 0f;
            amount = Mathf.Clamp01(amount);
            if (Mathf.Abs(amount - _camouflage) < 0.001f) return;
            _camouflage = amount;

            if (_skin == null || _look == null || _look.Camouflaged.Length == 0) return;

            if (amount >= 0.999f)
            {
                if (_hidden == null) _hidden = HiddenMaterials();
                ClearBlends();
                if (!_swapped)
                {
                    _skin.sharedMaterials = _hidden;
                    _swapped = true;
                }
                return;
            }

            if (_swapped)
            {
                _skin.sharedMaterials = _look.Materials;
                _swapped = false;
            }

            if (amount <= 0.001f)
            {
                ClearBlends();
                return;
            }

            Material snow = SnowMaterial();
            Color snowColor = snow != null && snow.HasProperty(BaseColor)
                ? snow.GetColor(BaseColor)
                : new Color(SnowWhite.R, SnowWhite.G, SnowWhite.B);
            float snowGloss = snow != null && snow.HasProperty(Smoothness) ? snow.GetFloat(Smoothness) : SnowSmoothness;
            if (_block == null) _block = new MaterialPropertyBlock();

            Surface[] surfaces = _look.Camouflaged;
            for (int i = 0; i < surfaces.Length; i++)
            {
                // The same block, refilled: each submesh keeps the values it was given
                Surface surface = surfaces[i];
                _block.Clear();
                _block.SetColor(BaseColor, Color.Lerp(surface.Color, snowColor, amount));
                _block.SetFloat(Smoothness, Mathf.Lerp(surface.Smoothness, snowGloss, amount));
                if (surface.Glows) _block.SetColor(EmissionColor, Color.Lerp(surface.Glow, Color.black, amount));
                _skin.SetPropertyBlock(_block, surface.Index);
            }
        }

        // Null takes a submesh's block off; an empty block would stay attached, and a renderer that
        // carries any block is drawn outside the SRP Batcher even while its animal is in its own colours
        private void ClearBlends()
        {
            Surface[] surfaces = _look.Camouflaged;
            for (int i = 0; i < surfaces.Length; i++) _skin.SetPropertyBlock(null, surfaces[i].Index);
        }

        private Material[] HiddenMaterials()
        {
            var materials = (Material[])_look.Materials.Clone();
            Material snow = SnowMaterial();
            if (snow != null)
            {
                Surface[] surfaces = _look.Camouflaged;
                for (int i = 0; i < surfaces.Length; i++) materials[surfaces[i].Index] = snow;
            }
            return materials;
        }

        private Material SnowMaterial()
        {
            if (_snow == null) _snow = SnowFallback(_template);
            return _snow;
        }

        private static Material SnowFallback(Material template)
        {
            var part = new ArtPart { Name = "Snow", Color = SnowWhite, Smoothness = SnowSmoothness };
            return ArtMeshFactory.GetMaterial(part, template);
        }

        private void ApplyPose()
        {
            if (_bones == null) return;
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

        #region Dizzy stars

        /// <summary>The ring of stars over a stumbling bear's head: pops in with the stumble, wheels round, shrinks away.</summary>
        private void PlaceStars(float dt)
        {
            float daze = _pose.Stumble;
            if (daze <= 0.02f)
            {
                if (_stars != null && _stars.gameObject.activeSelf) _stars.gameObject.SetActive(false);
                return;
            }

            if (_stars == null && !BuildStars()) return;
            if (!_stars.gameObject.activeSelf) _stars.gameObject.SetActive(true);

            _starSpin = Mathf.Repeat(_starSpin + StarSpinSpeed * Mathf.Max(0f, dt), 360f);
            float tilt = _pose.Time * 4.2f;
            _stars.localPosition = _bones[(int)CritterBone.Head].localPosition + Vector3.up * StarHeight;
            _stars.localRotation = Quaternion.Euler(9f * Mathf.Cos(tilt), _starSpin, 9f * Mathf.Sin(tilt));
            _stars.localScale = Vector3.one * Mathf.Max(0.001f, ProceduralAnimation.EaseOutBack(daze));
        }

        private bool BuildStars()
        {
            if (_starsFailed) return false;

            try
            {
                _stars = new GameObject("DizzyStars").transform;
                _stars.gameObject.layer = gameObject.layer;
                _stars.SetParent(transform, false);
                ArtMeshFactory.AttachModel(StarsKey, ProjectileArt.DizzyStars, _stars, _template);

                // Little glowing things: no shadows
                foreach (Renderer renderer in _stars.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                return true;
            }
            catch (Exception ex)
            {
                // The stumble still shows in the pose
                Debug.LogWarning("[CritterBody] Could not build the dizzy stars: " + ex.Message);
                _starsFailed = true;
                if (_stars != null) Destroy(_stars.gameObject);
                _stars = null;
                return false;
            }
        }

        #endregion

        #region Shared looks

        private static bool IsBuilt(CritterKind kind, int variant)
        {
            int k = (int)kind;
            return _looks != null && k >= 0 && k < _looks.Length && _looks[k] != null
                && variant < _looks[k].Length && _looks[k][variant] != null && _looks[k][variant].Mesh != null;
        }

        private static Look GetLook(CritterKind kind, int variant, Material template)
        {
            int kinds = Enum.GetValues(typeof(CritterKind)).Length;
            if (_looks == null) _looks = new Look[kinds][];
            int k = (int)kind;
            if (k < 0 || k >= kinds) return null;
            if (_looks[k] == null) _looks[k] = new Look[WildlifeArt.VariantCount(kind)];
            variant = WildlifeArt.Variant(kind, variant);

            Look look = _looks[k][variant];
            if (look != null && look.Mesh != null) return look;

            CritterSkin skin = CritterSkin.Build(WildlifeArt.BuildBody(kind, variant));
            string name = "Critter " + kind + (WildlifeArt.VariantCount(kind) > 1 ? " " + variant : "");
            if (!SkinnedBodyBuilder.Build(name, skin, template, RenderBounds(kind), out Mesh mesh, out Material[] materials))
            {
                return null;
            }

            look = new Look { Mesh = mesh, Materials = materials, Camouflaged = CamouflagedSurfaces(skin) };
            _looks[k][variant] = look;
            return look;
        }

        /// <summary>The surfaces that take on the snow, each with the colour, gloss and glow it starts from.</summary>
        private static Surface[] CamouflagedSurfaces(CritterSkin skin)
        {
            int[] snowy = skin.SnowSurfaces();
            var surfaces = new Surface[snowy.Length];
            for (int i = 0; i < snowy.Length; i++)
            {
                ArtPart part = skin.Surfaces[snowy[i]];
                surfaces[i] = new Surface
                {
                    Index = snowy[i],
                    Color = new Color(part.Color.R, part.Color.G, part.Color.B),
                    Smoothness = part.Smoothness,
                    Glows = !part.Emission.IsBlack,
                    Glow = new Color(part.Emission.R, part.Emission.G, part.Emission.B)
                };
            }
            return surfaces;
        }

        /// <summary>A box round every pose a kind takes (a rearing bear, a galloping elk looking back, a curled fox), in its own space.</summary>
        private static Bounds RenderBounds(CritterKind kind)
        {
            switch (kind)
            {
                case CritterKind.ElkBull:
                case CritterKind.ElkCow:
                case CritterKind.Reindeer:
                    return new Bounds(new Vector3(0f, 1.45f, 0.25f), new Vector3(3.2f, 3.4f, 4.4f));
                case CritterKind.Moose:
                    return new Bounds(new Vector3(0f, 1.6f, 0.35f), new Vector3(3.6f, 3.8f, 5.4f));
                case CritterKind.Dog:
                    return new Bounds(new Vector3(0f, 0.6f, 0f), new Vector3(1.7f, 2f, 2.4f));
                case CritterKind.Bear:
                    return new Bounds(new Vector3(0f, 1.15f, 0f), new Vector3(2.6f, 2.9f, 3.6f));
                default:
                    return new Bounds(new Vector3(0f, 0.4f, -0.05f), new Vector3(1.4f, 1.1f, 2f));
            }
        }

        private static string[] BoneNames()
        {
            if (_boneNames == null)
            {
                _boneNames = new string[CritterRig.BoneCount];
                for (int i = 0; i < _boneNames.Length; i++) _boneNames[i] = ((CritterBone)i).ToString();
            }
            return _boneNames;
        }

        #endregion

        private static float Yaw(Vector3 forward)
        {
            return Mathf.Atan2(forward.x, forward.z);
        }

        // FNV-1a: the same name gives the same number on every platform and run
        private static int StableHash(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            uint hash = 2166136261u;
            for (int i = 0; i < text.Length; i++)
            {
                hash ^= text[i];
                hash *= 16777619u;
            }
            return (int)(hash & 0x7fffffff);
        }
    }
}
