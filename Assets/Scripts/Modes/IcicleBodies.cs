using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Rendering;
using Shredsquatch.Tracks;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The bodies of the icicles that can fall, for IcicleDirector: each hangs, shakes with frost trickling from its root, comes down
    /// and stands in the bed, while a dark ring on the bed draws in round the place; and it goes to splinters and powder. Each frame: Begin, Put for every one
    /// there is, End; one not put is gone. Bodies are kept and used again and their meshes shared. They have no colliders: IcicleSim
    /// decides what they hit.
    /// </summary>
    public sealed class IcicleBodies
    {
        // One hung in sight of the rider grows out of the ice over this long (s)
        private const float GrowTime = 0.5f;

        // How it shakes once it has cracked (m, times a second), and the frost that trickles down (puffs a second)
        private const float ShakeWide = 0.05f, ShakeFast = 13f, TrickleRate = 5f;

        // The ring on the bed: how wide as it cracks and as it lands (m), and how far over the snow it lies
        private const float RingFrom = 3f, RingTo = 1.25f, RingOver = 0.05f;

        private sealed class Body
        {
            public int Id, Variant;
            public Transform Root, Ring;
            public float Length, Shown, PuffDue;
            public Vector3 Floor;
            public bool Put;
        }

        private readonly Transform _owner;
        private readonly Dictionary<int, Body> _bodies = new Dictionary<int, Body>();
        private readonly List<Body> _out = new List<Body>();
        private readonly Stack<Transform>[] _pool = new Stack<Transform>[IcicleArt.Variants];
        private readonly Stack<Transform> _rings = new Stack<Transform>();
        private readonly Stack<Body> _spare = new Stack<Body>();
        private readonly RockChips _chips = new RockChips(RockTone.Ice);

        public IcicleBodies(Transform owner)
        {
            _owner = owner;
            for (int i = 0; i < _pool.Length; i++) _pool[i] = new Stack<Transform>();
        }

        /// <summary>Icicles that have a body, and rings on the bed.</summary>
        public int Count => _out.Count;
        public int Rings { get; private set; }

        public void Begin()
        {
            for (int i = 0; i < _out.Count; i++) _out[i].Put = false;
        }

        /// <summary>Where an icicle is now: over the place floor on the bed, which looks along normal.</summary>
        public void Put(in FallingIcicle icicle, Vector3 floor, Vector3 normal, float dt)
        {
            if (!_bodies.TryGetValue(icicle.Id, out Body body))
            {
                body = _spare.Count > 0 ? _spare.Pop() : new Body();
                body.Id = icicle.Id;
                body.Variant = icicle.Variant;
                body.Length = icicle.Length;
                body.Shown = 0f;
                body.PuffDue = 0f;
                body.Root = Take(icicle.Variant);
                body.Ring = null;
                _bodies.Add(icicle.Id, body);
                _out.Add(body);
            }
            body.Put = true;
            body.Floor = floor;
            body.Shown = Mathf.Min(1f, body.Shown + dt / GrowTime);

            Vector3 root = floor + Vector3.up * (icicle.Tip + icicle.Length);
            float lean = 0f;
            if (icicle.State == IcicleState.Cracking)
            {
                float hard = Mathf.Clamp01(icicle.Age * 3f), at = (icicle.Age + icicle.Id) * ShakeFast * 2f * Mathf.PI;
                root += new Vector3(Mathf.Sin(at), 0f, Mathf.Sin(at * 1.3f)) * (ShakeWide * hard);
                lean = 1.6f * hard * Mathf.Sin(at * 0.8f);
                Trickle(body, root, dt);
            }
            else if (icicle.State == IcicleState.Standing)
            {
                lean = 4f * Mathf.Sin(icicle.Id * 2.4f);
            }

            if (body.Root != null)
            {
                body.Root.SetPositionAndRotation(root, Quaternion.Euler(lean, icicle.Id * 47f, lean * 0.6f));
                float size = icicle.Length * Mathf.Max(0.02f, body.Shown);
                body.Root.localScale = new Vector3(size, size, size);
            }

            bool ringed = icicle.State == IcicleState.Cracking || icicle.State == IcicleState.Falling;
            if (!ringed)
            {
                DropRing(body);
                return;
            }
            if (body.Ring == null) body.Ring = TakeRing();
            float wide = Mathf.Lerp(RingFrom, RingTo, icicle.Closing) * Mathf.Clamp01(icicle.Age * 6f + (icicle.State == IcicleState.Falling ? 1f : 0f));
            body.Ring.SetPositionAndRotation(floor + normal * RingOver, Quaternion.FromToRotation(Vector3.up, normal));
            body.Ring.localScale = new Vector3(Mathf.Max(0.01f, wide), 1f, Mathf.Max(0.01f, wide));
        }

        /// <summary>The frame's last: icicles not put are gone, and the splinters fly on.</summary>
        public void End(float dt)
        {
            for (int i = _out.Count - 1; i >= 0; i--)
            {
                Body body = _out[i];
                if (body.Put) continue;
                _out.RemoveAt(i);
                _bodies.Remove(body.Id);
                PutAway(body);
            }
            _chips.Step(dt);
        }

        /// <summary>One lets go of the ceiling: a few splinters and a puff from where it hung.</summary>
        public void Crack(int id)
        {
            if (!_bodies.TryGetValue(id, out Body body) || body.Root == null) return;
            Vector3 at = body.Root.position;
            _chips.Burst(_owner, at, 0.3f, Vector3.down, 3, 1.2f, 0.16f, body.Floor.y + 0.05f);
            Puff(at, Vector3.down, 2, 0.8f, 0.6f);
        }

        /// <summary>Its tip has gone into the bed: powder thrown up, and a few splinters.</summary>
        public void Land(int id)
        {
            if (!_bodies.TryGetValue(id, out Body body)) return;
            Puff(body.Floor + Vector3.up * 0.2f, Vector3.up * 1.5f, 5, 1.4f, 2.2f);
            _chips.Burst(_owner, body.Floor + Vector3.up * 0.4f, 0.4f, Vector3.up, 4, 3f, 0.2f, body.Floor.y + 0.05f);
        }

        /// <summary>It goes to pieces where it is, the pieces going on with push.</summary>
        public void Shatter(int id, Vector3 push)
        {
            if (!_bodies.TryGetValue(id, out Body body) || body.Root == null) return;
            Vector3 middle = body.Root.position + Vector3.down * (0.5f * body.Length);
            middle.y = Mathf.Max(middle.y, body.Floor.y + 0.4f);
            _chips.Burst(_owner, middle, 0.35f * body.Length, push, 12, 4f, 0.36f, body.Floor.y + 0.05f);
            Puff(middle, push * 0.3f, 5, 1.5f, 2f);
        }

        /// <summary>Where one is, about its middle; false if it has no body.</summary>
        public bool TryGet(int id, out Vector3 position)
        {
            bool known = _bodies.TryGetValue(id, out Body body) && body.Root != null;
            position = known ? body.Root.position + Vector3.down * (0.5f * body.Length) : Vector3.zero;
            return known;
        }

        /// <summary>The world moved by delta (CourseOrigin). The icicles are put anew each frame; the splinters are not.</summary>
        public void Shift(Vector3 delta)
        {
            for (int i = 0; i < _out.Count; i++)
            {
                _out[i].Floor += delta;
                if (_out[i].Root != null) _out[i].Root.position += delta;
                if (_out[i].Ring != null) _out[i].Ring.position += delta;
            }
            _chips.Shift(delta);
        }

        public void Clear()
        {
            for (int i = 0; i < _out.Count; i++) PutAway(_out[i]);
            _out.Clear();
            _bodies.Clear();
            _chips.Clear();
        }

        /// <summary>What only these bodies own; the owner's children go with the owner, and the meshes are the art cache's.</summary>
        public void Dispose() => _chips.Dispose();

        private void Trickle(Body body, Vector3 root, float dt)
        {
            SnowDust dust = SnowDust.Instance;
            if (dust == null) return;
            body.PuffDue += Mathf.Min(dt, 0.1f) * (dust.IsLight ? TrickleRate * SnowDustRules.LightRate : TrickleRate);
            if (body.PuffDue < 1f) return;
            body.PuffDue -= 1f;
            dust.Puff(root + Vector3.down * 0.3f, Vector3.down * 2.5f, 1, 0.55f, 0.35f);
        }

        private static void Puff(Vector3 at, Vector3 push, int count, float size, float spread)
        {
            if (SnowDust.Instance != null) SnowDust.Instance.Puff(at, push, count, size, spread);
        }

        private Transform Take(int variant)
        {
            while (_pool[variant].Count > 0)
            {
                Transform kept = _pool[variant].Pop();
                if (kept == null) continue;
                kept.gameObject.SetActive(true);
                return kept;
            }
            Transform root = Under("FallingIcicle");
            Transform art = ArtMeshFactory.AttachModel("FallingIcicle/" + variant, () => IcicleArt.Falling(variant), root);
            foreach (MeshRenderer part in art.GetComponentsInChildren<MeshRenderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
            return root;
        }

        private Transform TakeRing()
        {
            Rings++;
            while (_rings.Count > 0)
            {
                Transform kept = _rings.Pop();
                if (kept == null) continue;
                kept.gameObject.SetActive(true);
                return kept;
            }
            Transform root = Under("IcicleRing");
            MeshRenderer ring = ArtMeshFactory.AttachModel("FallingIcicle/Ring", IcicleArt.Mark, root).GetComponentInChildren<MeshRenderer>();
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.sharedMaterial = ClearIceMaterial.Mark(ring.sharedMaterial);
            return root;
        }

        private Transform Under(string name)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(_owner, false);
            return root;
        }

        private void DropRing(Body body)
        {
            if (body.Ring == null) return;
            Rings--;
            body.Ring.gameObject.SetActive(false);
            _rings.Push(body.Ring);
            body.Ring = null;
        }

        private void PutAway(Body body)
        {
            DropRing(body);
            if (body.Root != null)
            {
                body.Root.gameObject.SetActive(false);
                _pool[body.Variant].Push(body.Root);
                body.Root = null;
            }
            _spare.Push(body);
        }
    }
}
