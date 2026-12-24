using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The fog in the mountain's low places (FogWispRules), all of it in one draw: only the few wisps nearest ahead of the
    /// camera, in the wind and the light of the hour, none in a storm or under a roof. The terrain tells it where they lie.
    /// Drawn for the game's own camera alone. Looks only: a fault switches it off with one warning.
    /// </summary>
    [DefaultExecutionOrder(950)]   // after the camera is placed: the puffs stand across its view
    public class FogWisps : MonoBehaviour
    {
        // The wisps of a chunk, in the space of the chunk, which goes along when the world's origin moves
        private struct Patch
        {
            public Transform Chunk;
            public FogWispSpot[] Spots;
        }

        // A wisp about to be crowded out by a nearer one thins over this many metres
        private const float CrowdedOver = 14f;

        // From the middle of a chunk to its corner, and a little (m)
        private const float ChunkReach = 185f;

        private readonly List<Patch> _patches = new List<Patch>();
        private readonly FogWisp[] _near = new FogWisp[FogWispRules.Most + 1];
        private readonly float[] _far = new float[FogWispRules.Most + 1];
        private SoftMeshView _view;
        private Camera _camera;
        private float _time;
        private float _slid;
        private bool _failed;

        /// <summary>How many wisps lie on the snow that is loaded (for tests).</summary>
        public int Count
        {
            get
            {
                int count = 0;
                foreach (Patch patch in _patches) count += patch.Spots.Length;
                return count;
            }
        }

        /// <summary>What draws it (for tests).</summary>
        public MeshRenderer Renderer => _view?.Renderer;

        private void Awake()
        {
            try
            {
                _view = new SoftMeshView("FogWispMesh", FogWispRules.Vertices, FogWispRules.Indices, SoftTrailMaterial.FogQueue, 0, null);
            }
            catch (Exception e)
            {
                Fail(e);
            }
            CourseOrigin.Shifted += HandleShifted;
            RenderPipelineManager.beginCameraRendering += HandleBeginCameraRendering;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            RenderPipelineManager.beginCameraRendering -= HandleBeginCameraRendering;
            _view?.Dispose();
            _view = null;
        }

        /// <summary>The low places of a chunk, in its space.</summary>
        public void Add(Transform chunk, FogWispSpot[] spots)
        {
            if (chunk != null && spots != null && spots.Length > 0) _patches.Add(new Patch { Chunk = chunk, Spots = spots });
        }

        /// <summary>A chunk goes, and its fog with it.</summary>
        public void Forget(Transform chunk)
        {
            for (int i = _patches.Count - 1; i >= 0; i--)
            {
                if (_patches[i].Chunk == null || _patches[i].Chunk == chunk) _patches.RemoveAt(i);
            }
        }

        private void HandleShifted(Vector3 delta)
        {
            if (!_failed) _view.Shift(delta);
        }

        // The puffs stand across this camera's view, and mean nothing to one that looks from elsewhere
        private void HandleBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            MeshRenderer renderer = Renderer;
            if (renderer != null) renderer.forceRenderingOff = camera != _camera;
        }

        private void LateUpdate()
        {
            if (_failed) return;

            try
            {
                if (_camera == null) _camera = Camera.main;

                EnvironmentController sky = EnvironmentController.Instance;
                float wind = sky != null ? sky.WindX : 0f, storm = sky != null ? sky.StormShare : 0f;
                GameManager gm = GameManager.Instance;
                if (gm == null || gm.CurrentState != GameState.Paused)
                {
                    // Paused, it hangs where it is
                    _time = (_time + Time.deltaTime) % 7000f;
                    _slid = FogWispRules.Slid(_slid, Time.deltaTime, wind);
                }

                bool roofed = IndoorZone.Current != null && IndoorZone.Current.Kind != IndoorKind.OpenAir;
                float km = sky != null && sky.DayKm.HasValue ? sky.DayKm.Value : gm != null && gm.CurrentState != GameState.MainMenu ? gm.CurrentRun.Distance : 0f;
                float amount = roofed ? 0f : FogWispRules.Hour(km) * (1f - storm);
                float sight = FogWispRules.Sight(sky != null ? sky.Visibility : FogWispRules.Far);
                bool light = TerrainGenerator.LightTreeLine;
                int count = _camera != null && amount > 0.01f ? FindNear(_camera.transform, sight, light ? FogWispRules.MostLight : FogWispRules.Most) : 0;
                if (count == 0)
                {
                    if (_view.IsShown) _view.Hide();
                    return;
                }

                ArtColor lit = sky != null ? Linear(sky.SnowLightNow.Lit) : new ArtColor(0.95f, 0.95f, 0.95f);
                ArtColor shade = sky != null ? Linear(sky.SnowLightNow.Shade) : new ArtColor(0.4f, 0.45f, 0.55f);
                ArtColor haze = Linear(RenderSettings.fogColor.linear);
                SoftEye eye = SoftMeshView.Eye(_camera, null);
                _view.Mesh.Clear();
                FogWispRules.Draw(_view.Mesh, eye, _near, count, _time, _slid,
                    FogWispRules.Foot(haze, lit, shade), FogWispRules.Crest(lit, shade), amount, sight, light);
                _view.Upload(eye);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // A colour that is linear light already
        private static ArtColor Linear(Color c) => new ArtColor(c.r, c.g, c.b);

        // The nearest wisps ahead within sight, nearest first, into _near; how many
        private int FindNear(Transform camera, float sight, int most)
        {
            Vector3 eye = camera.position, ahead = camera.forward;
            ahead.y = 0f;
            float reach = sight + ChunkReach;

            // One more than are drawn: how near the next one is tells how much of the last is left
            int count = 0, keep = most + 1;
            for (int p = 0; p < _patches.Count; p++)
            {
                Transform chunk = _patches[p].Chunk;
                if (chunk == null) continue;
                Vector3 origin = chunk.position;
                float dx = origin.x - eye.x, dz = origin.z - eye.z;
                if (dx * dx + dz * dz > reach * reach) continue;

                FogWispSpot[] spots = _patches[p].Spots;
                for (int i = 0; i < spots.Length; i++)
                {
                    ref FogWispSpot spot = ref spots[i];
                    float x = dx + spot.X, z = dz + spot.Z;
                    float far = Mathf.Sqrt(x * x + z * z);
                    if (far >= sight || x * ahead.x + z * ahead.z <= 0f || count == keep && far >= _far[count - 1]) continue;

                    int at = count < keep ? count++ : count - 1;
                    for (; at > 0 && _far[at - 1] > far; at--)
                    {
                        _far[at] = _far[at - 1];
                        _near[at] = _near[at - 1];
                    }
                    _far[at] = far;
                    _near[at] = new FogWisp
                    {
                        At = new Vec3(origin.x + spot.X, origin.y + spot.Y, origin.z + spot.Z),
                        RiseX = spot.RiseX,
                        RiseZ = spot.RiseZ,
                        Strength = spot.Strength,
                        Fade = 1f,
                        Id = spot.Id
                    };
                }
            }

            if (count < keep) return count;
            for (int i = 0; i < most; i++) _near[i].Fade = Mathf.Clamp01((_far[most] - _far[i]) / CrowdedOver);
            return most;
        }

        private void Fail(Exception e)
        {
            _failed = true;
            _view?.Hide();
            Debug.LogWarning("[FogWisps] No fog in the hollows for the rest of the session: " + e.Message);
        }
    }
}
