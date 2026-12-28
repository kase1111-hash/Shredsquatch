using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The little folding signs in front of the resort's shops (ResortLayout.SignsInRect says where and what is on them): the one thing
    /// on those pavements there is to dodge. A rider who runs into one at speed goes over it, a slow one bumps it and rides on
    /// (FoldingSignRules), and one who is high enough over it is over it. A snowball or a pellet lays it flat first, for points. One
    /// that is down stays down for the run. On "GameModes", in every mode; a fixed number of bodies, moved to the signs near the rider.
    /// Allocates nothing a frame once every message has been read once.
    /// </summary>
    public sealed class FoldingSigns : MonoBehaviour
    {
        // Seconds between two looks for signs to put out, and how many are put out in one
        private const float LookEvery = 0.15f;
        private const int PutsPerLook = 4;
        // Further than this in one frame is a teleport, not riding (m)
        private const float Teleport = 12f;
        private const float RestLift = 0.07f, HopHeight = 0.55f;
        // The paving lies this far over the snow (ResortArt.Pavement); on the road it is the same to the eye
        private const float Paved = ResortArt.Pavement;

        private sealed class Body
        {
            public Transform Root, Pivot;
            public MeshFilter Filter;
            public Collider Collider;
            public bool Used, Down, Wanted;
            public int Key;
            public float Age, Yaw, Spin, Rest;
            public int Way;             // over which side: 1 down its +Z, -1 the other
            public Vector3 From, To;
        }

        private Body[] _bodies;
        private Mesh[] _meshes;
        private readonly List<ResortSign> _near = new List<ResortSign>();
        private readonly HashSet<int> _down = new HashSet<int>();

        private Transform _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private TerrainGenerator _terrain;
        private float _untilLook;
        private bool _any, _subscribed, _tracked;
        private Vector3 _last;

        /// <summary>How many signs are out now, standing or down (for tests).</summary>
        public int Out
        {
            get
            {
                int n = 0;
                for (int i = 0; _bodies != null && i < _bodies.Length; i++) if (_bodies[i].Used) n++;
                return n;
            }
        }

        /// <summary>How many have been knocked down this run.</summary>
        public int Knocked => _down.Count;

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetPlayer(GameObject player)
        {
            _rider = player != null ? player.transform : null;
            _physics = player != null ? player.GetComponent<SnowboardPhysics>() : null;
            _crash = player != null ? player.GetComponent<CrashHandler>() : null;
            _tracked = false;
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        private void Awake()
        {
            CourseOrigin.Shifted += HandleShifted;
        }

        private void Start()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnRunStarted += Clear;
            _subscribed = true;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            if (_subscribed && GameManager.Instance != null) GameManager.Instance.OnRunStarted -= Clear;
            for (int i = 0; _meshes != null && i < _meshes.Length; i++)
            {
                if (_meshes[i] != null) Destroy(_meshes[i]);
            }
        }

        private void HandleShifted(Vector3 delta)
        {
            _last += delta;
            for (int i = 0; _bodies != null && i < _bodies.Length; i++)
            {
                Body body = _bodies[i];
                body.From += delta;
                body.To += delta;
                body.Root.position += delta;
            }
        }

        /// <summary>A new run: every sign is put up again.</summary>
        private void Clear()
        {
            PutAway();
            _down.Clear();
            _tracked = false;
            _untilLook = 0f;
        }

        private void PutAway()
        {
            for (int i = 0; _any && i < _bodies.Length; i++) Free(_bodies[i]);
            _any = false;
        }

        private static void Free(Body body)
        {
            if (!body.Used) return;
            body.Used = false;
            body.Root.gameObject.SetActive(false);
        }

        private void Update()
        {
            GameManager game = GameManager.Instance;
            if (game == null || _rider == null || _physics == null || _terrain == null || game.CurrentState == GameState.MainMenu || game.CurrentState == GameState.Film)
            {
                PutAway();
                _tracked = false;
                return;
            }
            if (game.CurrentState == GameState.Paused) return;

            float dt = Time.deltaTime;
            Vector3 p = _rider.position;
            double z = CourseOrigin.CourseZ(p.z);
            // On a race day the shops keep theirs in: four teams come down that pavement
            if (game.CurrentMode == GameMode.DogSled || !ResortLayout.On(_terrain.Features) || !ResortLayout.Reaches(z - FoldingSignRules.Behind, z + FoldingSignRules.Ahead))
            {
                PutAway();
                _tracked = false;
                return;
            }

            _untilLook -= dt;
            if (_untilLook <= 0f)
            {
                _untilLook = LookEvery;
                Look(p, z);
            }
            if (!_any) return;

            if (game.CurrentState == GameState.Playing) Meet(p);
            for (int i = 0; i < _bodies.Length; i++)
            {
                Body body = _bodies[i];
                if (!body.Used || !body.Down || body.Age >= FoldingSignRules.FallSeconds) continue;
                body.Age += dt;
                Pose(body);
            }
        }

        // ------------------------------------------------------------------ putting them out

        // Those near the rider, the nearest first, as many as there are bodies for
        private void Look(Vector3 p, double z)
        {
            _near.Clear();
            ResortLayout.SignsInRect(_terrain.Seed, p.x - FoldingSignRules.Beside, z - FoldingSignRules.Behind,
                p.x + FoldingSignRules.Beside, z + FoldingSignRules.Ahead, _near);
            if (_near.Count == 0 && !_any) return;
            Ready();

            for (int i = 0; i < _bodies.Length; i++) _bodies[i].Wanted = false;
            int keep = Mathf.Min(_near.Count, _bodies.Length);
            for (int i = 0; i < keep; i++)
            {
                int best = i;
                double nearest = Away(_near[i], p.x, z);
                for (int k = i + 1; k < _near.Count; k++)
                {
                    double away = Away(_near[k], p.x, z);
                    if (away >= nearest) continue;
                    nearest = away;
                    best = k;
                }
                ResortSign sign = _near[best];
                _near[best] = _near[i];
                _near[i] = sign;

                Body body = Find(sign.Key);
                if (body != null) body.Wanted = true;
            }
            for (int i = 0; i < _bodies.Length; i++)
            {
                if (!_bodies[i].Wanted) Free(_bodies[i]);
            }

            int puts = 0;
            for (int i = 0; i < keep && puts < PutsPerLook; i++)
            {
                // One that is down and has been put away since is not worth putting out again
                if (_down.Contains(_near[i].Key) || Find(_near[i].Key) != null) continue;
                if (PutOut(_near[i])) puts++;
            }
        }

        private static double Away(in ResortSign sign, double x, double z)
        {
            double dx = sign.X - x, dz = sign.Z - z;
            return dx * dx + dz * dz;
        }

        private Body Find(int key)
        {
            for (int i = 0; i < _bodies.Length; i++)
            {
                if (_bodies[i].Used && _bodies[i].Key == key) return _bodies[i];
            }
            return null;
        }

        private bool PutOut(in ResortSign sign)
        {
            float x = (float)sign.X, z = CourseOrigin.WorldZ(sign.Z);
            if (!_terrain.TryGetGroundHeight(x, z, out float y)) return false;      // its snow is not there yet
            Body body = null;
            for (int i = 0; i < _bodies.Length && body == null; i++)
            {
                if (!_bodies[i].Used) body = _bodies[i];
            }
            if (body == null) return false;

            int words = ResortWords.SignOf(sign.Message);
            if (_meshes[words] == null) _meshes[words] = ResortLook.BuildMesh(ResortArt.BuildSign(words));
            body.Filter.sharedMesh = _meshes[words];
            body.Used = true;
            body.Down = false;
            body.Key = sign.Key;
            body.Age = 0f;
            body.Yaw = sign.Yaw;
            body.From = body.To = new Vector3(x, y + Paved, z);
            body.Root.SetPositionAndRotation(body.From, Quaternion.Euler(0f, body.Yaw, 0f));
            body.Pivot.localPosition = Vector3.zero;
            body.Pivot.localRotation = Quaternion.identity;
            body.Pivot.localScale = Vector3.one;
            body.Collider.enabled = true;
            body.Root.gameObject.SetActive(true);
            _any = true;
            return true;
        }

        private void Ready()
        {
            if (_bodies != null) return;
            Material material = ResortLook.GetMaterial(_terrain.PlainMaterial);
            bool light = TerrainGenerator.LightTreeLine;
            _meshes = new Mesh[ResortWords.Signs.Length];
            _bodies = new Body[light ? FoldingSignRules.LightMost : FoldingSignRules.Most];
            for (int i = 0; i < _bodies.Length; i++)
            {
                var root = new GameObject("FoldingSign");
                root.transform.SetParent(transform, false);
                var box = root.AddComponent<BoxCollider>();
                box.isTrigger = true;       // for the shots alone: the rider meets a sign by Meet
                box.center = new Vector3(0f, ResortArt.SignTall * 0.5f, 0f);
                box.size = new Vector3((float)ResortLayout.SignHalf * 2f + 0.2f, ResortArt.SignTall + 0.1f, ResortArt.SignFeet);
                FoldingSign sign = root.AddComponent<FoldingSign>();
                sign.Owner = this;
                sign.Slot = i;

                var pivot = new GameObject("Boards");
                pivot.transform.SetParent(root.transform, false);
                var filter = pivot.AddComponent<MeshFilter>();
                MeshRenderer renderer = pivot.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                if (light) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                root.SetActive(false);
                _bodies[i] = new Body { Root = root.transform, Pivot = pivot.transform, Filter = filter, Collider = box };
            }
        }

        // ------------------------------------------------------------------ meeting them

        // The rider goes from where they were last frame to p: whatever stands in between is run into
        private void Meet(Vector3 p)
        {
            Vector3 from = _tracked && (p - _last).sqrMagnitude < Teleport * Teleport ? _last : p;
            _last = p;
            _tracked = true;
            for (int i = 0; i < _bodies.Length; i++)
            {
                Body body = _bodies[i];
                if (!body.Used || body.Down) continue;
                if (Mathf.Abs(body.From.z - p.z) > Teleport + 2f || Mathf.Min(p.y, from.y) - body.From.y > FoldingSignRules.Clears + 2f) continue;

                Quaternion back = Quaternion.Euler(0f, -body.Yaw, 0f);
                Vector3 a = back * (from - body.From), b = back * (p - body.From);
                // As high as they are when they come past it
                float t = Mathf.Abs(b.z - a.z) < 1e-4f ? 1f : Mathf.Clamp01(-a.z / (b.z - a.z));
                if (Mathf.Lerp(a.y, b.y, t) > FoldingSignRules.Clears || !FoldingSignRules.Hits(a.x, a.z, b.x, b.z)) continue;
                RunInto(body);
            }
        }

        private void RunInto(Body body)
        {
            Vector3 velocity = _physics.Velocity;
            velocity.y = 0f;
            float kmh = velocity.magnitude * 3.6f;
            Vector3 way = kmh > 1f ? velocity.normalized : _rider.forward;
            Topple(body, way, kmh);

            // Still tumbling or still flashing from the last fall: it goes over, and that is all
            if (_crash == null || !_crash.Vulnerable) return;
            Vector3 point = body.From + Vector3.up * 0.6f;
            if (kmh > FoldingSignRules.WreckKmh) _crash.Knockdown(point, kmh, way);
            else _crash.Bump(point, FoldingSignRules.BumpCostKmh, FoldingSignRules.BumpKeepKmh);
        }

        /// <summary>A snowball or a pellet arrived at the sign in that slot: it is laid flat, and pays.</summary>
        internal bool Shot(int slot, in ShotInfo shot)
        {
            GameManager game = GameManager.Instance;
            if (game != null && game.CurrentState != GameState.Playing) return false;
            Body body = _bodies[slot];
            if (!body.Used || body.Down) return false;

            Vector3 way = shot.Direction;
            way.y = 0f;
            Topple(body, way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward, shot.Ammo == AmmoKind.Pellet ? 15f : 45f);
            if (game != null)
            {
                game.ScoreTarget(ScoreTargetKind.InfoSign, Constants.Targets.FoldingSign, body.From + Vector3.up * (ResortArt.SignTall + 0.3f), "FLAT!");
            }
            return true;
        }

        private void Topple(Body body, Vector3 way, float kmh)
        {
            body.Down = true;
            body.Age = 0f;
            body.Collider.enabled = false;
            _down.Add(body.Key);

            Vector3 local = Quaternion.Euler(0f, -body.Yaw, 0f) * way;
            body.Way = local.z < 0f ? -1 : 1;
            body.Spin = Mathf.Clamp(local.x, -1f, 1f) * 40f * body.Way;
            Vector3 to = body.From + way * FoldingSignRules.Flies(kmh);
            to.y = _terrain.TryGetGroundHeight(to.x, to.z, out float y) ? y + Paved : body.From.y;
            body.To = to;
            // Flat along the snow there: further over down the slope than up it
            float below = _terrain.TryGetGroundHeight(to.x, to.z + 1f, out float next) ? to.y - Paved - next : 0f;
            body.Rest = 90f + body.Way * Mathf.Atan(below) * Mathf.Rad2Deg;
            Pose(body);

            ToyAudio.PlayAt(ToyCue.SignKnock, body.From + Vector3.up);
        }

        private static void Pose(Body body)
        {
            FoldingSignRules.Fall(body.Age, out float over, out float fold, out float hop);
            float go = Mathf.Clamp01(body.Age / FoldingSignRules.FallSeconds);
            Vector3 at = Vector3.Lerp(body.From, body.To, go * (2f - go));
            at.y += hop * HopHeight;
            body.Root.SetPositionAndRotation(at, Quaternion.Euler(0f, body.Yaw + body.Spin * go, 0f));
            body.Pivot.localPosition = new Vector3(0f, RestLift * go, 0f);
            body.Pivot.localRotation = Quaternion.Euler(body.Way * body.Rest * over, 0f, 0f);
            body.Pivot.localScale = new Vector3(1f, 1f, fold);
        }
    }
}
