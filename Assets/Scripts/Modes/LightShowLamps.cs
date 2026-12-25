using System;
using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// Keeps the light show alight (LightShowLayout, LightShowArt). It turns the lights on and off by writing one small picture a few times a
    /// second (LightShowBodies.WriteLights), and draws the glow round every lamp near the camera, the pools of light on the snow, and the giant
    /// trees' stars from far up the hill, all in one draw (LightShowGlow). On "GameModes", in every mode, and on
    /// the title's slope. No light source, no shader of its own, no sound.
    /// </summary>
    [DefaultExecutionOrder(950)]   // after the camera is placed: the glow faces it
    public sealed class LightShowLamps : MonoBehaviour
    {
        /// <summary>Seconds between two pictures of the lights, on the clock they show.</summary>
        public const float PictureEvery = 0.05f;

        // Seconds between two looks for the next trees; how much of the slope's width is looked at, in lanes to either side
        private const float LookEvery = 0.5f;
        private const int LanesBeside = 1;

        // What is this far behind the camera's back glows for nobody (m)
        private const float Behind = 2f;

        private readonly Vector3[] _trees = new Vector3[2 * LanesBeside + 1];
        private int _treeCount;
        private float _nextLook;
        private double _nextPicture;

        // Where there are more lamps than may be drawn, those furthest off are left out: a share of every lamp's reach
        private float _reach = 1f;

        private TerrainGenerator _terrain;
        private SoftMeshView _view;
        private Camera _camera;
        private int _most;
        private bool _failed;

        /// <summary>Lamps drawn in the last frame, and the trees one steers by (for tests).</summary>
        public int Count { get; private set; }
        public int TreeCount => _treeCount;

        /// <summary>What draws them (for tests).</summary>
        public MeshRenderer Renderer => _view?.Renderer;

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }

        private void Awake()
        {
            _most = TerrainGenerator.LightTreeLine ? LightShowGlow.LightLamps : LightShowGlow.Lamps;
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
                for (int i = 0; i < _treeCount; i++) _trees[i] += delta;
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
                if (_camera == null) _camera = Camera.main;
                if (_camera == null) return;

                if (Time.unscaledTime >= _nextLook)
                {
                    _nextLook = Time.unscaledTime + LookEvery;
                    LookForTrees(_camera.transform.position);
                }

                IReadOnlyList<LightShowGlowSource> sources = LightShowGlowSource.All;
                if (sources.Count == 0 && _treeCount == 0)
                {
                    Count = 0;
                    if (_view != null && _view.IsShown) _view.Hide();
                    return;
                }

                // The run's clock, for when to write as for what: a game that is paused has its lights stand still, and they
                // blink as they should however fast its frames are made
                double now = Time.timeAsDouble;
                if (sources.Count > 0 && now >= _nextPicture)
                {
                    _nextPicture = now + PictureEvery;
                    LightShowBodies.WriteLights(now);
                }
                Draw(sources, now);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // The giant trees still to come within sight, in this lane and those beside it. Their chunks are far from built
        private void LookForTrees(Vector3 eye)
        {
            _treeCount = 0;
            if (_terrain == null) return;
            double z = CourseOrigin.CourseZ(eye.z);
            if (!LightShowLayout.Reaches(z, z + LightShowGlow.FarReach)) return;

            int lane = LightShowLayout.LaneOf(eye.x);
            for (int l = lane - LanesBeside; l <= lane + LanesBeside; l++)
            {
                if (!LightShowLayout.TryGetTree(_terrain.Seed, _terrain.Features, l, z, out double x, out double treeZ) || treeZ - z > LightShowGlow.FarReach) continue;
                var at = new Vector3((float)x, 0f, CourseOrigin.WorldZ(treeZ));
                at.y = _terrain.GroundHeightAt(at.x, at.z);
                _trees[_treeCount++] = at;
            }
        }

        private void Draw(IReadOnlyList<LightShowGlowSource> sources, double now)
        {
            if (_view == null)
            {
                _view = new SoftMeshView("LightShowLamps", LightShowGlow.Lamps * LightShowGlow.Vertices, LightShowGlow.Lamps * LightShowGlow.Indices,
                    SoftTrailMaterial.TrailQueue, 0, null);
            }

            SoftEye eye = SoftMeshView.Eye(_camera, null);
            SoftMesh mesh = _view.Mesh;
            mesh.Clear();
            float night = LightShowGlow.Night(TownBuilder.GlowLevel);
            int drawn = 0;

            // First those one steers by: they must never be the ones there is no room for
            for (int t = 0; t < _treeCount; t++)
            {
                var foot = new Vec3(_trees[t].x, _trees[t].y, _trees[t].z);
                float depth = eye.Depth(foot), away = (foot - eye.Position).Length, share = LightShowGlow.Far(away);
                if (depth <= 0f || share <= 0f) continue;
                float strong = share * LightShowGlow.ThroughFog(RenderSettings.fog ? RenderSettings.fogDensity : 0f, Mathf.Min(depth, LightShowGlow.FarDrawn), LightShowGlow.FarShare);
                for (int i = 0; i <= LightShowGlow.FarLamps; i++, drawn++) One(mesh, eye, LightShowGlow.FarLamp(i, foot, eye, away), now, night, strong);
            }

            for (int s = 0; s < sources.Count && drawn < _most; s++)
            {
                LightShowGlowSource source = sources[s];
                Vector3 at = source.transform.position, centre = at + source.Centre;
                var middle = new Vec3(centre.x, centre.y, centre.z);
                float furthest = LightShowGlow.MostReach * _reach + source.Radius;
                if (Squared(middle - eye.Position) > furthest * furthest || eye.Depth(middle) < -source.Radius - Behind) continue;

                var from = new Vec3(at.x, at.y, at.z);
                ShowLamp[] lamps = source.Lamps;
                for (int i = 0; i < lamps.Length && drawn < _most; i++)
                {
                    ShowLamp lamp = lamps[i];
                    lamp.At += from;
                    float reach = LightShowGlow.Reach(lamp) * _reach, away = Squared(lamp.At - eye.Position);
                    if (away >= reach * reach || eye.Depth(lamp.At) < -lamp.Size) continue;
                    One(mesh, eye, lamp, now, night, LightShowGlow.Fade(Mathf.Sqrt(away) / reach));
                    drawn++;
                }
            }
            Count = drawn;
            _reach = LightShowGlow.NextReach(_reach, drawn, _most);
            _view.Upload(eye);
        }

        private static float Squared(Vec3 v) => Vec3.Dot(v, v);

        private static void One(SoftMesh mesh, in SoftEye eye, in ShowLamp lamp, double now, float night, float fade)
        {
            LightShowGlow.Draw(mesh, eye, lamp, LightShowPalette.Level(LightShowPalette.TurnOf(lamp.Cell), now), night, fade);
        }

        private void Fail(Exception e)
        {
            _failed = true;
            _view?.Hide();
            Debug.LogWarning("[LightShowLamps] The light show goes without its glow for the rest of the session: " + e.Message);
        }
    }
}
