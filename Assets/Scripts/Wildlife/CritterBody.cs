using UnityEngine;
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
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CritterBody : MonoBehaviour, IMovingTarget
    {
        private CritterKind _kind;
        private CapsuleCollider _hit;

        public CritterKind Kind => _kind;

        public CritterSize Size => CritterSize.Of(_kind);

        /// <summary>How the body is moving, metres a second in world space: set by its owner whenever it moves it.</summary>
        public Vector3 Velocity { get; set; }

        /// <summary>World point at the top of the head (antlers included): where a word over the animal goes.</summary>
        public Vector3 TopOfHead => transform.position + transform.up * Size.Height;

        /// <summary>Some camera sees the body this frame.</summary>
        public bool IsVisible => false;

        /// <summary>Feet that came down on the snow during the last Animate, for prints.</summary>
        public int FootfallCount => 0;

        /// <summary>Where footfall index came down (world space, on the sole).</summary>
        public Vector3 FootfallPosition(int index)
        {
            return transform.position;
        }

        /// <summary>The way footfall index points, radians about +Y from +Z (the body's facing then).</summary>
        public float FootfallYaw(int index)
        {
            return transform.eulerAngles.y * Mathf.Deg2Rad;
        }

        /// <summary>
        /// Build a body of this kind under parent (local origin, facing the parent's +Z). template
        /// is any URP/Lit material to copy (null: the shader by name); snow is the slope's own
        /// material, which a hiding fox's coat takes on (null: a snow-white copy of template).
        /// Bodies share their meshes per kind. Never null.
        /// </summary>
        public static CritterBody Create(CritterKind kind, Transform parent, Material template, Material snow = null)
        {
            var go = new GameObject(kind.ToString());
            go.layer = 0;
            go.transform.SetParent(parent, false);
            var body = go.AddComponent<CritterBody>();
            body.Build(kind, template, snow);
            return body;
        }

        /// <summary>Build the shared mesh of a kind ahead of time (a quiet moment). True when it is ready.</summary>
        public static bool WarmUp(CritterKind kind, Material template, Material snow)
        {
            return true;
        }

        /// <summary>Destroy the shared meshes (the director that owns the animals is going away).</summary>
        public static void ReleaseCache()
        {
        }

        private void Build(CritterKind kind, Material template, Material snow)
        {
            _kind = kind;
            CritterSize size = CritterSize.Of(kind);

            _hit = gameObject.AddComponent<CapsuleCollider>();
            _hit.isTrigger = true;
            _hit.direction = 2;
            _hit.center = new Vector3(0f, size.HitCentreY, 0f);
            _hit.radius = size.HitRadius;
            _hit.height = Mathf.Max(size.HitLength, 2f * size.HitRadius);
        }

        /// <summary>
        /// Advance the gait by dt and pose the body from motion. Call once a frame while the
        /// animal is near or seen; skipping frames when it is far is fine.
        /// </summary>
        public void Animate(float dt, in CritterMotion motion)
        {
        }

        /// <summary>The next Animate jumps straight to its pose instead of blending (after a spawn or a teleport).</summary>
        public void SnapPose()
        {
        }

        /// <summary>
        /// How far the coat has taken on the snow: 0 its own colour, 1 the slope's (the fox lying
        /// hidden). Its eyes and nose stay dark.
        /// </summary>
        public void SetCamouflage(float amount)
        {
        }
    }
}
