using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Town
{
    /// <summary>
    /// Makes the barrels' fires nearest the camera in Hollypine's alleys flicker, glow on the snow, spark
    /// and smoke (BarrelFire), all in one draw; the flames of the rest stand still (TownArt). On
    /// "GameModes", in every mode, and drawing nothing outside the town. No light, no sound. Looks only.
    /// </summary>
    [DefaultExecutionOrder(950)]   // after the camera is placed: the flames face it
    public sealed class TownFires : MonoBehaviour
    {
        /// <summary>Seconds between two looks for the nearest barrels.</summary>
        public const float LookEvery = 0.25f;

        // The snow's fall under a barrel is read this far to either side of it (m)
        private const float SlopeStep = 1f;

        private readonly List<TownItem> _found = new List<TownItem>(32);
        private readonly BarrelFire.Place[] _fires = new BarrelFire.Place[BarrelFire.Fires];
        private readonly float[] _away = new float[BarrelFire.Fires];
        private int _count;
        private float _nextLook;

        private GameObject _player;
        private TerrainGenerator _terrain;
        private SoftMeshView _view;
        private Camera _camera;
        private bool _light;
        private bool _failed;

        /// <summary>Fires found near enough at the last look, nearest first (for tests).</summary>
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
                for (int i = 0; i < _count; i++) _fires[i].At += new Vec3(delta.x, delta.y, delta.z);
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
                if (!InTown())
                {
                    _count = 0;
                    _nextLook = 0f;
                    if (_view != null && _view.IsShown) _view.Hide();
                    return;
                }

                if (_camera == null) _camera = Camera.main;
                if (_camera == null) return;

                if (Time.unscaledTime >= _nextLook)
                {
                    _nextLook = Time.unscaledTime + LookEvery;
                    Look(_camera.transform.position);
                }
                Draw();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private bool InTown()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState == GameState.MainMenu || _player == null || _terrain == null) return false;
            return TownLayout.IsReserved(_terrain.Seed, _terrain.Features, _player.transform.position.x, CourseOrigin.CourseZ(_player.transform.position.z));
        }

        // The nearest barrels to the camera whose snow is there, nearest first
        private void Look(Vector3 from)
        {
            _count = 0;
            _found.Clear();
            double z = CourseOrigin.CourseZ(from.z);
            TownAlley.BarrelsInRect(_terrain.Seed, from.x - BarrelFire.Reach, z - BarrelFire.Reach, from.x + BarrelFire.Reach, z + BarrelFire.Reach, _found);

            int most = _light ? BarrelFire.LightFires : BarrelFire.Fires;
            for (int i = 0; i < _found.Count; i++)
            {
                float x = (float)_found[i].X, wz = CourseOrigin.WorldZ(_found[i].Z);
                float dx = x - from.x, dz = wz - from.z, away = dx * dx + dz * dz;
                if (away > BarrelFire.Reach * BarrelFire.Reach || (_count == most && away >= _away[most - 1])) continue;
                if (!TryPlace(x, wz, _found[i], out BarrelFire.Place place)) continue;

                int at = _count < most ? _count++ : most - 1;
                for (; at > 0 && _away[at - 1] > away; at--)
                {
                    _away[at] = _away[at - 1];
                    _fires[at] = _fires[at - 1];
                }
                _away[at] = away;
                _fires[at] = place;
            }
        }

        private bool TryPlace(float x, float z, in TownItem barrel, out BarrelFire.Place place)
        {
            place = default;
            if (!_terrain.TryGetSurfaceHeight(x, z, out float y)) return false;

            // Where the snow beside it is not there yet, it is taken as level
            float x0 = Height(x - SlopeStep, z, y), x1 = Height(x + SlopeStep, z, y), z0 = Height(x, z - SlopeStep, y), z1 = Height(x, z + SlopeStep, y);
            place = new BarrelFire.Place
            {
                At = new Vec3(x, y, z),
                SlopeX = (x1 - x0) / (2f * SlopeStep),
                SlopeZ = (z1 - z0) / (2f * SlopeStep),
                Seed = barrel.Variant + barrel.Street * 31 + 7
            };
            return true;
        }

        private float Height(float x, float z, float otherwise) => _terrain.TryGetSurfaceHeight(x, z, out float y) ? y : otherwise;

        // Farthest first, those behind the camera left out. Time.time stands still while the game is paused
        private void Draw()
        {
            if (_count == 0)
            {
                if (_view != null && _view.IsShown) _view.Hide();
                return;
            }

            if (_view == null)
            {
                _view = new SoftMeshView("TownFiresMesh", BarrelFire.Fires * BarrelFire.Vertices, BarrelFire.Fires * BarrelFire.Indices,
                    SoftTrailMaterial.TrailQueue, 0, null);
            }

            SoftEye eye = SoftMeshView.Eye(_camera, null);
            _view.Mesh.Clear();
            for (int i = _count - 1; i >= 0; i--)
            {
                if (eye.Depth(_fires[i].At) < -BarrelFire.GlowRadius) continue;
                float shown = BarrelFire.Shown((_fires[i].At - eye.Position).Length);
                BarrelFire.Draw(_view.Mesh, eye, _fires[i], Time.time, shown, TownBuilder.GlowLevel, _light);
            }
            _view.Upload(eye);
        }

        private void Fail(Exception e)
        {
            _failed = true;
            _view?.Hide();
            Debug.LogWarning("[TownFires] The barrels' fires stand still for the rest of the session: " + e.Message);
        }
    }
}
