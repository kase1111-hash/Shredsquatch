using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Lights the traffic signals near the camera in whatever place with streets the rider is in (StreetPlans),
    /// all in one draw (StreetSignalGlow), at what the run's clock says: the same clock TrafficSim's cars go
    /// by, so they stand still together in a paused game and go on together in a run taken up again. The posts
    /// are the place's own art. On "GameModes", in every mode. No light source, no sound.
    /// </summary>
    [DefaultExecutionOrder(950)]   // after the camera is placed: the glow faces it
    public sealed class StreetSignalLamps : MonoBehaviour
    {
        /// <summary>Seconds between two looks for the nearest crossings.</summary>
        public const float LookEvery = 0.25f;

        // A crossing this far behind the camera's back is not worth one of the few (m)
        private const float Behind = 15f;

        private struct Near
        {
            public int Street, Crossing;
            public float Away;
        }

        private readonly Near[] _near = new Near[StreetSignalGlow.Crossings];
        private readonly StreetSignalGlow.Head[] _heads = new StreetSignalGlow.Head[StreetSignalGlow.Crossings * StreetSignalHead.Count];
        private int _count;
        private float _nextLook;
        private StreetPlan _plan;

        private GameObject _player;
        private TerrainGenerator _terrain;
        private SoftMeshView _view;
        private Camera _camera;
        private bool _light;
        private bool _failed;

        /// <summary>Heads found near enough at the last look, those of the nearest crossing first (for tests).</summary>
        public int Count => _count;

        /// <summary>What draws them (for tests).</summary>
        public MeshRenderer Renderer => _view?.Renderer;

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetPlayer(GameObject player)
        {
            _player = player;
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        private void Awake()
        {
            _light = TerrainGenerator.LightTreeLine;
            CourseOrigin.Shifted += HandleShifted;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            _view?.Dispose();
            _view = null;
        }

        private void HandleShifted(Vector3 delta)
        {
            if (_failed) return;
            try
            {
                for (int i = 0; i < _count; i++) _heads[i].At += new Vec3(delta.x, delta.y, delta.z);
                _view?.Shift(delta);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void LateUpdate()
        {
            if (_failed) return;
            try
            {
                if (!InStreets(out StreetPlan plan, out int cycle))
                {
                    _count = 0;
                    _nextLook = 0f;
                    if (_view != null && _view.IsShown) _view.Hide();
                    return;
                }

                if (_camera == null) _camera = Camera.main;
                if (_camera == null) return;

                if (Time.unscaledTime >= _nextLook || plan != _plan)
                {
                    _nextLook = Time.unscaledTime + LookEvery;
                    _plan = plan;
                    Look(cycle, _camera.transform);
                }
                Draw(GameManager.Instance.CurrentRun.RunSeconds);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private bool InStreets(out StreetPlan plan, out int cycle)
        {
            plan = null;
            cycle = -1;
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState == GameState.MainMenu || _player == null || _terrain == null) return false;
            return StreetPlans.TryNear(_terrain.Features, CourseOrigin.CourseZ(_player.transform.position.z), out plan, out cycle);
        }

        // The heads of the nearest crossings before the camera whose snow is there
        private void Look(int cycle, Transform eye)
        {
            const float reach = StreetSignalGlow.Reach;
            int seed = _terrain.Seed, found = 0, most = _light ? StreetSignalGlow.LightCrossings : StreetSignalGlow.Crossings;
            Vector3 from = eye.position, ahead = eye.forward;
            int k0 = _plan.NearestStreet(seed, cycle, from.x - reach), k1 = _plan.NearestStreet(seed, cycle, from.x + reach);
            for (int i = 0; i < _plan.Crossings; i++)
            {
                float dz = CourseOrigin.WorldZ(_plan.Start(cycle) + _plan.CrossingV(i)) - from.z;
                if (Mathf.Abs(dz) > reach) continue;
                for (int k = k0; k <= k1; k++)
                {
                    float dx = (float)_plan.CentreX(seed, cycle, k) - from.x, away = Mathf.Sqrt(dx * dx + dz * dz);
                    if (away > reach || dx * ahead.x + dz * ahead.z < -Behind || (found == most && away >= _near[most - 1].Away)) continue;
                    int at = found < most ? found++ : most - 1;
                    for (; at > 0 && _near[at - 1].Away > away; at--) _near[at] = _near[at - 1];
                    _near[at] = new Near { Street = k, Crossing = i, Away = away };
                }
            }

            _count = 0;
            for (int n = 0; n < found; n++)
            {
                for (int way = 0; way < StreetSignalHead.Count; way++)
                {
                    StreetSignalHead head = _plan.Head(seed, cycle, _near[n].Street, _near[n].Crossing, way);
                    float z = CourseOrigin.WorldZ(head.Z);
                    if (!_terrain.TryGetSurfaceHeight((float)head.PostX, z, out float y)) continue;
                    _heads[_count++] = new StreetSignalGlow.Head
                    {
                        At = new Vec3((float)head.HeadX, y + StreetSignalHead.HeadHeight, CourseOrigin.WorldZ(head.HeadZ)),
                        Way = way,
                        Street = _near[n].Street,
                        Crossing = _near[n].Crossing
                    };
                }
            }
        }

        // Farthest first
        private void Draw(double clock)
        {
            if (_count == 0)
            {
                if (_view != null && _view.IsShown) _view.Hide();
                return;
            }

            if (_view == null)
            {
                _view = new SoftMeshView("StreetSignalLamps", _heads.Length * StreetSignalGlow.Vertices, _heads.Length * StreetSignalGlow.Indices,
                    SoftTrailMaterial.TrailQueue, 0, null);
            }

            SoftEye eye = SoftMeshView.Eye(_camera, null);
            _view.Mesh.Clear();
            for (int i = _count - 1; i >= 0; i--)
            {
                StreetSignalGlow.Head head = _heads[i];
                if (eye.Depth(head.At) < -1f) continue;
                StreetLight light = StreetSignalHead.Shown(_plan.Signals, head.Way, _plan.Phase(clock, head.Street, head.Crossing));
                StreetSignalGlow.Draw(_view.Mesh, eye, head, light, TownBuilder.GlowLevel);
            }
            _view.Upload(eye);
        }

        private void Fail(Exception e)
        {
            _failed = true;
            _view?.Hide();
            Debug.LogWarning("[StreetSignalLamps] The traffic signals stay dark for the rest of the session: " + e.Message);
        }
    }
}
