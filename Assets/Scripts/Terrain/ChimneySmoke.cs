using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Rendering;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The smoke over the A-frames' stovepipes (ChimneySmokeRules) and the steam over the resort's hot springs (HotSpringSteam), all of it in one draw: only over the few nearest to
    /// the camera, in the wind and the light of the hour. The terrain tells it which stovepipes stand. Looks only: a fault switches
    /// the smoke off with one warning.
    /// </summary>
    [DefaultExecutionOrder(950)]   // after the camera is placed: the puffs face it
    public class ChimneySmoke : MonoBehaviour
    {
        // A stovepipe's top in the space of the chunk it stands on, which goes along when the world's origin moves
        private struct Pipe
        {
            public Transform Chunk;
            public Vector3 Top;
            public int Id;
            /// <summary>Not a stovepipe but a hot spring, Top the middle of its water.</summary>
            public bool Steam;
        }

        private readonly List<Pipe> _pipes = new List<Pipe>();
        private readonly int[] _near = new int[ChimneySmokeRules.Most];
        private readonly float[] _far = new float[ChimneySmokeRules.Most];
        private SoftMeshView _view;
        private Camera _camera;
        private float _time;
        private int _next;
        private bool _failed;

        /// <summary>How many stovepipes stand (for tests).</summary>
        public int Count => _pipes.Count;

        /// <summary>What draws it (for tests).</summary>
        public MeshRenderer Renderer => _view?.Renderer;

        private void Awake()
        {
            try
            {
                _view = new SoftMeshView("ChimneySmokeMesh", Mathf.Max(ChimneySmokeRules.Vertices, HotSpringSteam.Vertices), Mathf.Max(ChimneySmokeRules.Indices, HotSpringSteam.Indices), SoftTrailMaterial.DustQueue, 0, null);
            }
            catch (Exception e)
            {
                Fail(e);
            }
            CourseOrigin.Shifted += HandleShifted;
        }

        private void OnDestroy()
        {
            CourseOrigin.Shifted -= HandleShifted;
            _view?.Dispose();
            _view = null;
        }

        /// <summary>A stovepipe stands on chunk, its top at top in the chunk's space.</summary>
        public void Add(Transform chunk, Vector3 top)
        {
            if (chunk != null) _pipes.Add(new Pipe { Chunk = chunk, Top = top, Id = _next++ });
        }

        /// <summary>A hot spring steams on chunk, the snow in its middle at middle in the chunk's space.</summary>
        public void AddSteam(Transform chunk, Vector3 middle)
        {
            if (chunk != null) _pipes.Add(new Pipe { Chunk = chunk, Top = middle, Id = _next++, Steam = true });
        }

        /// <summary>A chunk goes, and its cabins with it.</summary>
        public void Forget(Transform chunk)
        {
            for (int i = _pipes.Count - 1; i >= 0; i--)
            {
                if (_pipes[i].Chunk == null || _pipes[i].Chunk == chunk) _pipes.RemoveAt(i);
            }
        }

        private void HandleShifted(Vector3 delta)
        {
            if (!_failed) _view.Shift(delta);
        }

        private void LateUpdate()
        {
            if (_failed) return;

            try
            {
                if (_camera == null) _camera = Camera.main;
                int count = _camera != null ? FindNear(_camera.transform.position, TerrainGenerator.LightTreeLine ? ChimneySmokeRules.MostLight : ChimneySmokeRules.Most) : 0;
                if (count == 0)
                {
                    if (_view.IsShown) _view.Hide();
                    return;
                }

                // Paused, it hangs where it is, and still turns to the camera
                GameManager gm = GameManager.Instance;
                if (gm == null || gm.CurrentState != GameState.Paused) _time = (_time + Time.deltaTime) % 7000f;

                EnvironmentController sky = EnvironmentController.Instance;
                float light = sky != null ? Mathf.Clamp01(sky.SnowLightNow.Lit.maxColorComponent) : 1f, wind = sky != null ? sky.WindX : 0f;
                SoftEye eye = SoftMeshView.Eye(_camera, null);
                _view.Mesh.Clear();
                for (int k = count - 1; k >= 0; k--)
                {
                    Pipe pipe = _pipes[_near[k]];
                    Vector3 top = pipe.Chunk.TransformPoint(pipe.Top);
                    float share = ChimneySmokeRules.Share(Mathf.Sqrt(_far[k]));
                    if (pipe.Steam) HotSpringSteam.Draw(_view.Mesh, in eye, new Vec3(top.x, top.y, top.z), _time, pipe.Id, wind, light, share);
                    else ChimneySmokeRules.Draw(_view.Mesh, in eye, new Vec3(top.x, top.y, top.z), _time, pipe.Id, wind, light, share);
                }
                _view.Upload(eye);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // The nearest stovepipes within sight of their smoke, nearest first, into _near; how many
        private int FindNear(Vector3 eye, int most)
        {
            int count = 0;
            for (int i = 0; i < _pipes.Count; i++)
            {
                if (_pipes[i].Chunk == null) continue;
                float far = (_pipes[i].Chunk.TransformPoint(_pipes[i].Top) - eye).sqrMagnitude;
                if (far >= ChimneySmokeRules.Far * ChimneySmokeRules.Far || count == most && far >= _far[count - 1]) continue;

                int at = count < most ? count++ : count - 1;
                for (; at > 0 && _far[at - 1] > far; at--)
                {
                    _far[at] = _far[at - 1];
                    _near[at] = _near[at - 1];
                }
                _far[at] = far;
                _near[at] = i;
            }
            return count;
        }

        private void Fail(Exception e)
        {
            _failed = true;
            _view?.Hide();
            Debug.LogWarning("[ChimneySmoke] No smoke over the cabins for the rest of the session: " + e.Message);
        }
    }
}
