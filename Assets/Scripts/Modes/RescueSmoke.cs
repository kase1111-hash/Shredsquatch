using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The orange smoke over a hurt skier, which leads the rider there from half a kilometre off: FlareSmoke
    /// writes it, this gives it the game's time, wind, light and camera and draws it in one draw. Looks only.
    /// </summary>
    [DefaultExecutionOrder(950)]   // after the camera is placed: the puffs face it
    public class RescueSmoke : MonoBehaviour
    {
        private const float FadeSeconds = 2.5f;

        private SoftMeshView _view;
        private Camera _camera;
        private Vector3 _tip;
        private float _age;
        private float _strength;
        private bool _burning;
        private bool _failed;
        private int _puffs;

        /// <summary>A flare is lit.</summary>
        public bool IsBurning => _burning;

        /// <summary>What draws it (for tests).</summary>
        public MeshRenderer Renderer => _view?.Renderer;

        private void Awake()
        {
            try
            {
                _puffs = TerrainGenerator.LightTreeLine ? FlareSmoke.LightPuffs : FlareSmoke.Puffs;
                _view = new SoftMeshView("RescueSmokeMesh", FlareSmoke.Vertices, FlareSmoke.Indices, SoftTrailMaterial.DustQueue, 0, null);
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

        /// <summary>A flare burns with its tip here, and has for a while: the whole column stands.</summary>
        public void Burn(Vector3 tip)
        {
            _tip = tip;
            _age = FlareSmoke.Seconds;
            _strength = 1f;
            _burning = true;
        }

        /// <summary>It is out, and the smoke thins away.</summary>
        public void PutOut()
        {
            _burning = false;
        }

        /// <summary>All of it gone at once.</summary>
        public void Clear()
        {
            _burning = false;
            _strength = 0f;
            _view?.Hide();
        }

        private void HandleShifted(Vector3 delta)
        {
            _tip += delta;
            if (!_failed) _view.Shift(delta);
        }

        private void LateUpdate()
        {
            if (_failed) return;
            if (_strength <= 0f)
            {
                if (_view.IsShown) _view.Hide();
                return;
            }

            try
            {
                // Paused, it hangs where it is, and still turns to the camera
                GameManager gm = GameManager.Instance;
                if (gm == null || gm.CurrentState != GameState.Paused)
                {
                    _age += Time.deltaTime;
                    if (!_burning) _strength = Mathf.MoveTowards(_strength, 0f, Time.deltaTime / FadeSeconds);
                }

                if (_camera == null) _camera = Camera.main;
                if (_camera == null) return;

                EnvironmentController sky = EnvironmentController.Instance;
                Color lit = sky != null ? sky.SnowLightNow.Lit : Color.white;
                SoftEye eye = SoftMeshView.Eye(_camera, null);
                _view.Mesh.Clear();
                FlareSmoke.Draw(_view.Mesh, in eye, new Vec3(_tip.x, _tip.y, _tip.z), _age, sky != null ? sky.WindX : 0f,
                    Mathf.Clamp01(lit.maxColorComponent), _strength, sky != null ? sky.Visibility : 400f, _puffs);
                _view.Upload(eye);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void Fail(Exception e)
        {
            _failed = true;
            _view?.Hide();
            Debug.LogWarning("[RescueSmoke] No flare smoke for the rest of the session: " + e.Message);
        }
    }
}
