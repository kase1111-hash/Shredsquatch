using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Tracks;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The bodies of rocks that roll, for CouloirRockfall and AvalancheDirector: jagged ones (RollingRockArt)
    /// that tumble down the snow over their own corners (RockTumble), the snow the biggest of them stir up, and the
    /// splinters that fly when one breaks loose, lands or goes to pieces. Each frame: Begin, Put for every rock
    /// there is, End; a rock not put is gone. Bodies are kept and used again, and their meshes shared, so
    /// a rock costs nothing to make once Warm has run. They have no colliders: the sims decide what a rock hits.
    /// </summary>
    public sealed class RollingRockBodies
    {
        /// <summary>Rocks smaller than this (m) are the simple kind: one part, no shadow.</summary>
        public const float SmallBelow = 0.8f;

        /// <summary>Seconds a rock takes to break loose, growing from almost nothing.</summary>
        public const float GrowTime = 0.4f;

        private const float LeastScale = 0.05f;
        private const float SteepestSnow = 0.6f;        // the up of a normal: steeper than this is no snow to roll on

        // The trail of powder: for this many of the biggest rocks, this near the rider, this many puffs a second each
        private const int Trails = 3;
        private const float TrailRange = 90f, TrailRate = 3f;

        private const float RumbleRange = 90f, RumbleNear = 8f;
        private const float ShakeRange = 9f, ShakeNear = 3f;

        private sealed class Body
        {
            public int Id;
            public int Shape;           // variant, and Variants more for a small one
            public float Radius;
            public Transform Root;
            public RockTumble Tumble;
            public float Ground;
            public Vector3 Position, Velocity;
            public bool InAir, Put;
            public float PuffDue;
        }

        private readonly Transform _owner;
        private readonly RockTone _tone;
        private readonly string _name;
        private readonly Dictionary<int, Body> _bodies = new Dictionary<int, Body>();
        private readonly List<Body> _out = new List<Body>();
        private readonly Stack<Body>[] _pool = new Stack<Body>[2 * RollingRockArt.Variants];
        private readonly Body[] _biggest = new Body[Trails];
        private readonly RockChips _chips;

        /// <summary>Bodies for rocks of a tone under owner, each named name.</summary>
        public RollingRockBodies(Transform owner, RockTone tone, string name)
        {
            _owner = owner;
            _tone = tone;
            _name = name;
            _chips = new RockChips(tone);
            for (int i = 0; i < _pool.Length; i++) _pool[i] = new Stack<Body>();
        }

        /// <summary>Rocks that have a body.</summary>
        public int Count => _out.Count;

        /// <summary>How loud the rocks rumble where the rider is, 0 to 1, and how hard they shake the picture: as of the last End.</summary>
        public float Rumble { get; private set; }
        public float Shake { get; private set; }

        /// <summary>This many bodies of every shape made and put away, so that none is made while a run is on.</summary>
        public void Warm(int each = 1)
        {
            for (int shape = 0; shape < _pool.Length; shape++)
            {
                while (_pool[shape].Count < each) PutAway(Make(shape));
            }
        }

        /// <summary>A frame begins: say with Put where each rock is now.</summary>
        public void Begin()
        {
            for (int i = 0; i < _out.Count; i++) _out[i].Put = false;
        }

        /// <summary>
        /// Rock id is at (x, z), rolling at (vx, vz) m/s, fall metres over snow at height ground of this normal (hasGround false:
        /// not known here, and it stays at the last height it had, near at first). scale is the share of its
        /// radius it has. Returns where its middle is.
        /// </summary>
        public Vector3 Put(int id, int variant, float radius, float scale, float x, float z, float vx, float vz, float fall,
            bool hasGround, float ground, Vector3 normal, float near, float dt)
        {
            if (!_bodies.TryGetValue(id, out Body body))
            {
                body = Take(ShapeOf(variant, radius < SmallBelow));
                body.Id = id;
                body.Ground = near;
                body.PuffDue = 0f;
                body.Tumble = default;
                body.Tumble.Begin(id * 31 + variant, vx, vz);
                _bodies.Add(id, body);
                _out.Add(body);
            }

            if (hasGround) body.Ground = ground;
            if (!hasGround || normal.y < SteepestSnow) normal = Vector3.up;

            float size = radius * Mathf.Clamp(scale, LeastScale, 1f);
            body.Tumble.Step(dt, body.Shape % RollingRockArt.Variants, body.Shape >= RollingRockArt.Variants, size, vx, vz,
                new Vec3(normal.x, normal.y, normal.z), fall > 0f);
            body.Radius = radius;
            body.Position = new Vector3(x, body.Ground + body.Tumble.Height + fall, z);
            body.Velocity = new Vector3(vx, 0f, vz);
            body.InAir = fall > 0f;
            body.Put = true;
            if (body.Root != null)
            {
                body.Root.SetPositionAndRotation(body.Position, new Quaternion(body.Tumble.X, body.Tumble.Y, body.Tumble.Z, body.Tumble.W));
                body.Root.localScale = new Vector3(size, size, size);
            }
            return body.Position;
        }

        /// <summary>The frame's last: rocks not put are gone, the biggest near the rider trail powder, and the splinters fly on.</summary>
        public void End(Vector3 rider, float dt)
        {
            Rumble = 0f;
            Shake = 0f;
            for (int k = 0; k < Trails; k++) _biggest[k] = null;
            for (int i = _out.Count - 1; i >= 0; i--)
            {
                Body body = _out[i];
                if (!body.Put)
                {
                    _out.RemoveAt(i);
                    _bodies.Remove(body.Id);
                    PutAway(body);
                    continue;
                }

                float distance = Vector3.Distance(body.Position, rider);
                float weight = Mathf.Lerp(0.4f, 1f, Mathf.InverseLerp(0.4f, 1.4f, body.Radius));
                Rumble = Mathf.Max(Rumble, weight * Mathf.InverseLerp(RumbleRange, RumbleNear, distance));
                Shake = Mathf.Max(Shake, weight * Mathf.InverseLerp(ShakeRange, ShakeNear, distance));

                if (body.InAir || distance > TrailRange) continue;
                Body next = body;
                for (int k = 0; k < Trails; k++)
                {
                    if (_biggest[k] != null && _biggest[k].Radius >= next.Radius) continue;
                    Body smaller = _biggest[k];
                    _biggest[k] = next;
                    if (smaller == null) break;
                    next = smaller;
                }
            }

            SnowDust dust = SnowDust.Instance;
            for (int k = 0; dust != null && k < Trails; k++)
            {
                Body body = _biggest[k];
                if (body == null) break;
                body.PuffDue += Mathf.Min(dt, 0.1f) * (dust.IsLight ? TrailRate * SnowDustRules.LightRate : TrailRate);
                if (body.PuffDue < 1f) continue;
                body.PuffDue -= 1f;
                dust.Puff(new Vector3(body.Position.x, body.Ground + 0.2f, body.Position.z), body.Velocity * 0.35f, 1, 0.8f + body.Radius, 1f);
            }
            _chips.Step(dt);
        }

        /// <summary>Where a rock's middle is; false if it has no body.</summary>
        public bool TryGet(int id, out Vector3 position)
        {
            bool known = _bodies.TryGetValue(id, out Body body);
            position = known ? body.Position : Vector3.zero;
            return known;
        }

        /// <summary>A rock has come down hard: it bounds up again at rise m/s.</summary>
        public void Throw(int id, float rise)
        {
            if (_bodies.TryGetValue(id, out Body body)) body.Tumble.Throw(rise);
        }

        /// <summary>chips splinters and puffs of powder where a rock is, going on with a share of its way; nothing for one with no body.</summary>
        public void Burst(int id, int chips, int puffs)
        {
            if (!_bodies.TryGetValue(id, out Body body)) return;
            _chips.Burst(_owner, body.Position, body.Radius, body.Velocity * 0.5f, chips, 2.5f + 1.5f * body.Radius,
                Mathf.Clamp(0.32f * body.Radius, 0.15f, 0.5f), body.Ground + 0.05f);
            if (puffs > 0 && SnowDust.Instance != null)
            {
                SnowDust.Instance.Puff(new Vector3(body.Position.x, body.Ground + 0.2f, body.Position.z), body.Velocity * 0.2f, puffs,
                    1f + 1.2f * body.Radius, 2f + 1.5f * body.Radius);
            }
        }

        /// <summary>The world moved by delta (CourseOrigin): the rocks, the snow under them and their splinters go with it.</summary>
        public void Shift(Vector3 delta)
        {
            for (int i = 0; i < _out.Count; i++)
            {
                Body body = _out[i];
                body.Ground += delta.y;
                body.Position += delta;
                if (body.Root != null) body.Root.position += delta;
            }
            _chips.Shift(delta);
        }

        /// <summary>Every rock and splinter gone at once.</summary>
        public void Clear()
        {
            for (int i = 0; i < _out.Count; i++) PutAway(_out[i]);
            _out.Clear();
            _bodies.Clear();
            _chips.Clear();
            Rumble = 0f;
            Shake = 0f;
        }

        /// <summary>The share of its size a rock has age seconds after it broke loose, if it lasts until gone: it grows, and shrinks away over its last fade seconds.</summary>
        public static float Grown(float age, float gone, float fade)
        {
            return Mathf.Min(Mathf.Lerp(LeastScale, 1f, age / GrowTime), Mathf.InverseLerp(gone, gone - fade, age));
        }

        /// <summary>What only these bodies own; the owner's children go with the owner, and the rocks' meshes are the art cache's.</summary>
        public void Dispose()
        {
            _chips.Dispose();
        }

        private static int ShapeOf(int variant, bool small)
        {
            int at = variant % RollingRockArt.Variants;
            if (at < 0) at += RollingRockArt.Variants;
            return small ? at + RollingRockArt.Variants : at;
        }

        private Body Take(int shape)
        {
            while (_pool[shape].Count > 0)
            {
                Body kept = _pool[shape].Pop();
                if (kept.Root == null) continue;
                kept.Root.gameObject.SetActive(true);
                return kept;
            }
            return Make(shape);
        }

        private void PutAway(Body body)
        {
            if (body.Root == null) return;
            body.Root.gameObject.SetActive(false);
            _pool[body.Shape].Push(body);
        }

        private Body Make(int shape)
        {
            bool small = shape >= RollingRockArt.Variants;
            int variant = shape % RollingRockArt.Variants;
            Transform root = new GameObject(_name).transform;
            root.SetParent(_owner, false);
            Transform art = ArtMeshFactory.AttachModel("RollingRock/" + _tone + "/" + shape, () => RollingRockArt.Build(variant, small, _tone), root);
            foreach (MeshRenderer part in art.GetComponentsInChildren<MeshRenderer>())
            {
                if (small) part.shadowCastingMode = ShadowCastingMode.Off;
            }
            return new Body { Shape = shape, Root = root };
        }
    }
}
