using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;

namespace Shredsquatch.Props
{
    /// <summary>
    /// What every prop on the slope shares. It registers with the PropDirector, which wakes it
    /// (lets its Update run) while the rider is near and hides its look when the rider is far.
    /// Asleep it costs nothing: trigger contacts and shots still reach it, and a reaction keeps it
    /// awake until its animation ends. It pays its points once, and only during a run.
    /// </summary>
    public abstract class PropBehaviour : MonoBehaviour, IShotTarget
    {
        /// <summary>Where it is in the PropDirector's list (-1: not in it).</summary>
        internal int DirectorSlot = -1;

        private Transform _look;
        private Transform _extraLook;
        private TerrainChunk _chunk;
        private bool _chunkLooked;
        private bool _near;
        private bool _busy;
        private bool _shown = true;
        private bool _paid;

        /// <summary>True while the rider is near enough for idle animation.</summary>
        internal bool IsNear => _near;

        /// <summary>True while its look is shown (the rider is near enough to see it).</summary>
        internal bool IsShown => _shown;

        /// <summary>True while it wants Update for idle animation when the rider is near (bobbing, twinkling).</summary>
        protected virtual bool WantsIdle => false;

        /// <summary>Props react only during a run (or in a scene without a GameManager).</summary>
        protected static bool CanReact
        {
            get
            {
                GameManager manager = GameManager.Instance;
                return manager == null || manager.CurrentState == GameState.Playing;
            }
        }

        protected virtual void Awake()
        {
            enabled = false;
            PropDirector.Register(this);
        }

        protected virtual void OnDestroy()
        {
            PropDirector.Unregister(this);
        }

        /// <summary>The child that holds everything drawn (hidden when far), and another to hide with it.</summary>
        protected void SetLook(Transform look, Transform extra = null)
        {
            _look = look;
            _extraLook = extra;
            ApplyShown();
        }

        /// <summary>The director: the rider came near (true) or went away (false).</summary>
        internal void SetNear(bool near)
        {
            if (_near == near) return;
            _near = near;
            RefreshEnabled();
        }

        /// <summary>The director: show the look (true) or hide it (false).</summary>
        internal void SetShown(bool shown)
        {
            if (_shown == shown) return;
            _shown = shown;
            ApplyShown();
        }

        private void ApplyShown()
        {
            if (_look != null) _look.gameObject.SetActive(_shown);
            if (_extraLook != null) _extraLook.gameObject.SetActive(_shown);
        }

        /// <summary>Busy keeps Update running whatever the distance (an animation is playing).</summary>
        protected void SetBusy(bool busy)
        {
            _busy = busy;
            RefreshEnabled();
        }

        /// <summary>Call when WantsIdle changes (a balloon popped, a tree's lights went out).</summary>
        protected void RefreshEnabled()
        {
            bool run = _busy || (_near && WantsIdle);
            if (enabled != run) enabled = run;
        }

        /// <summary>
        /// Pay this object's points (once): they pop up at position. Outside a run nothing is
        /// paid and it may still pay later.
        /// </summary>
        protected void PayOnce(ScoreTargetKind kind, int points, Vector3 position, string label)
        {
            if (_paid) return;

            GameManager manager = GameManager.Instance;
            if (manager != null && manager.ScoreTarget(kind, points, position, label)) _paid = true;
        }

        /// <summary>
        /// True when other is the rider; velocity is how the rider is moving (zero when it
        /// cannot be read).
        /// </summary>
        protected static bool IsRider(Collider other, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (other == null) return false;

            PlayerController rider = other.GetComponentInParent<PlayerController>();
            if (rider == null) return false;

            SnowboardPhysics physics = rider.GetComponent<SnowboardPhysics>();
            if (physics != null) velocity = physics.Velocity;
            return true;
        }

        /// <summary>
        /// The way a hit pushes this prop, flat on the slope: along the hitter's motion, else
        /// from the hitter toward the prop, else downhill.
        /// </summary>
        protected Vector3 PushDirection(Vector3 motion, Vector3 from)
        {
            motion.y = 0f;
            if (motion.sqrMagnitude > 0.04f) return motion.normalized;

            Vector3 away = transform.position - from;
            away.y = 0f;
            return away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.forward;
        }

        /// <summary>The height of the snow under a world point (the prop's own base height when unknown).</summary>
        protected float GroundY(Vector3 world)
        {
            if (!_chunkLooked)
            {
                _chunk = GetComponentInParent<TerrainChunk>();
                _chunkLooked = true;
            }

            if (_chunk == null) return transform.position.y;

            Vector3 local = _chunk.transform.InverseTransformPoint(world);
            return _chunk.transform.position.y + _chunk.SampleHeight(local.x, local.z);
        }

        /// <summary>The renderer of a part of the art (null when the art has no such part).</summary>
        protected static MeshRenderer PartRenderer(Transform art, string part)
        {
            if (art == null) return null;
            Transform child = art.Find(part);
            return child != null ? child.GetComponent<MeshRenderer>() : null;
        }

        public abstract bool OnShot(ShotInfo shot);
    }
}
