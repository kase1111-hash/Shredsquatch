using System;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The avalanche behind the rider as it is seen: the wall of snow (SnowWall) and the snowballs it throws out ahead
    /// of itself (SnowballFlight). AvalancheDirector makes it, on an object of its own, for the runs that have a wall, and says
    /// where the wall stands; it hurts nobody and decides nothing. A part of it that cannot be drawn is left out.
    /// </summary>
    [DefaultExecutionOrder(950)]   // after the camera is placed: the billows face it
    public sealed class AvalancheWall : MonoBehaviour
    {
        // How many places under the wall have their height looked up in a frame, and how far it may have come before all are
        private const int GroundAFrame = 5;
        private const float GroundStep = 12f;

        // At night there is always this much light on it (linear), or it would be a black hole in the stars
        private static readonly Color LeastLit = new Color(0.10f, 0.115f, 0.15f), LeastShade = new Color(0.045f, 0.055f, 0.08f);

        // With the eye in it, the rider is still to be made out
        private const float InsideStrength = 0.6f;

        private const float ThudShake = 0.8f;

        // The powder that overtakes: how far to the rider's sides (m), how much faster than they ride (m/s) and how big it grows (m)
        private const float GustNear = 2.5f, GustFar = 13f, GustFaster = 11f, GustSize = 2.4f;

        // The air stops powder fast: thrown at this many times the rider's pace it is past them before it hangs
        private const float GustCarry = 1.9f;

        private readonly SnowWall _wall = new SnowWall();
        private readonly float[] _heights = new float[SnowWall.Columns];
        private SnowballFlight _flight;
        private SnowballBodies _bodies;
        private SoftMeshView _view;
        private TerrainGenerator _terrain;
        private Camera _camera;
        private Transform _rider;
        private int _made;
        private bool _noWall, _light;
        private bool _shown;
        private double _footZ;      // course z
        private float _lastGroundZ;
        private int _nextColumn;
        private float _gustDue;
        private int _gusts;
        private float _groundY;

        /// <summary>What draws the wall (for tests).</summary>
        public MeshRenderer Renderer => _view?.Renderer;

        /// <summary>The snowballs in the air (for tests).</summary>
        public int Snowballs => _flight != null ? _flight.Alive : 0;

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
            _bodies?.Dispose();
            _bodies = null;
        }

        /// <summary>The snow it stands on, and whom it is after.</summary>
        public void Attach(TerrainGenerator terrain, Transform rider)
        {
            _terrain = terrain;
            _rider = rider;
        }

        /// <summary>One part of it a frame, so that no run stutters over it. True once all is there.</summary>
        public bool Prepare()
        {
            switch (_made)
            {
                case 0:
                    try
                    {
                        _view = new SoftMeshView("AvalancheWallMesh", SnowWall.Vertices, SnowWall.Indices, SoftTrailMaterial.DustQueue, 0, null);
                    }
                    catch (Exception e)
                    {
                        Fail(e);
                    }
                    break;
                case 1:
                    _flight = new SnowballFlight(Environment.TickCount) { Ground = GroundAt };
                    break;
                case 2:
                    _bodies = new SnowballBodies(_light ? SnowballFlight.LightMost : SnowballFlight.Most);
                    break;
                default:
                    return true;
            }
            _made++;
            return false;
        }

        /// <summary>The wall's foot is here (course z), and is to be seen.</summary>
        public void Show(double footZ)
        {
            if (!_shown)
            {
                _shown = true;
                _wall.Reset();
                _lastGroundZ = float.NaN;
            }
            _footZ = footZ;
        }

        /// <summary>No wall and no snowballs.</summary>
        public void Hide()
        {
            _shown = false;
            _view?.Hide();
            ClearSnowballs();
        }

        public void ClearSnowballs()
        {
            _flight?.Clear();
            _bodies?.Hide();
        }

        /// <summary>One frame of the snowballs: rate new ones a second come from behind a rider going at this velocity.</summary>
        public void Throw(float dt, Vector3 velocity, float rate)
        {
            if (_flight == null || _bodies == null || _rider == null) return;
            if (rate <= 0f && _flight.Alive == 0) return;

            Vector3 at = _rider.position;
            _flight.Step(dt, new Vec3(at.x, at.y, at.z), new Vec3(velocity.x, velocity.y, velocity.z), rate,
                _light ? SnowballFlight.LightMost : SnowballFlight.Most);
            Puffs(at);
            _bodies.Show(_flight);
        }

        /// <summary>One frame of the powder the wall blows past the rider, low over the snow and to both sides: rate gusts a second.</summary>
        public void Blow(float dt, Vector3 velocity, float rate)
        {
            SnowDust dust = SnowDust.Instance;
            if (dust == null || _rider == null || rate <= 0f)
            {
                _gustDue = 0f;
                return;
            }

            _gustDue = Mathf.Min(_gustDue + rate * dt, 2f);
            while (_gustDue >= 1f)
            {
                _gustDue -= 1f;
                _gusts++;
                float side = (_gusts & 1) == 0 ? 1f : -1f, out01 = Mathf.Repeat(_gusts * 0.618f, 1f);
                Vector3 at = _rider.position + new Vector3(side * Mathf.Lerp(GustNear, GustFar, out01), 0f, -3f + 4f * out01);
                at.y = GroundAt(at.x, at.z) + 0.4f;
                dust.Puff(at, velocity * GustCarry + Vector3.forward * GustFaster, 1, GustSize * (0.6f + 0.6f * out01), 0.8f);
            }
        }

        // Powder where they come down, and all over the rider where one breaks on them
        private void Puffs(Vector3 rider)
        {
            SnowDust dust = SnowDust.Instance;
            for (int i = 0; i < _flight.Count; i++)
            {
                ref readonly FlyingSnowball ball = ref _flight[i];
                if (ball.News == SnowballNews.None || ball.News == SnowballNews.Broke) continue;

                var at = new Vector3(ball.At.X, ball.At.Y, ball.At.Z);
                var push = new Vector3(ball.Velocity.X, 0f, ball.Velocity.Z);
                if (ball.News == SnowballNews.Bounced)
                {
                    // Only those that are seen: ahead of the rider, or as good as level
                    if (dust != null && at.z > rider.z - 4f) dust.Puff(at, push * 0.35f, 1, 0.35f + 0.9f * ball.Radius, 0.6f);
                    continue;
                }
                if (dust != null) dust.Puff(at, push * 0.6f, _light ? 4 : 7, 0.5f + ball.Radius, 1.6f);
                if (GameFeedback.Instance != null) GameFeedback.Instance.TriggerScreenShake(ThudShake);
                if (Audio.AudioManager.Instance != null) Audio.AudioManager.Instance.Play(Audio.Synth.SoundId.SnowballHit, 0.6f);
            }
        }

        private void HandleShifted(Vector3 delta)
        {
            // The foot is kept down the course, which does not move
            _flight?.Shift(delta.x, delta.y, delta.z);
            if (_bodies != null && _bodies.IsShown) _bodies.Show(_flight);
            _view?.Shift(delta);
            _wall.Shift(delta.x);
            _groundY += delta.y;
            _lastGroundZ += delta.z;
        }

        private void LateUpdate()
        {
            if (_noWall || _view == null) return;
            if (!_shown)
            {
                if (_view.IsShown) _view.Hide();
                return;
            }

            try
            {
                if (_camera == null) _camera = Camera.main;
                if (_camera == null) return;

                SoftEye eye = SoftMeshView.Eye(_camera, null);
                float footZ = CourseOrigin.WorldZ(_footZ);
                if (!SnowWall.InSight(eye, footZ))
                {
                    if (_view.IsShown) _view.Hide();
                    _lastGroundZ = float.NaN;       // it is somewhere else by the time it is seen again
                    return;
                }

                LayOnTheSnow(eye, footZ);
                EnvironmentController sky = EnvironmentController.Instance;
                Color lit = sky != null ? sky.SnowLightNow.Lit : Color.white * 0.95f, shade = sky != null ? sky.SnowLightNow.Shade : new Color(0.4f, 0.45f, 0.55f);
                var scene = new SnowWallScene
                {
                    FootZ = footZ,
                    GroundY = _groundY,
                    Seconds = Time.time,
                    Lit = AtLeast(lit, LeastLit),
                    Shade = AtLeast(shade, LeastShade),
                    Visibility = sky != null ? sky.Visibility : 400f,
                    Strength = eye.Position.Z < footZ ? InsideStrength : 1f,
                    Light = _light
                };
                _view.Mesh.Clear();
                _wall.Draw(_view.Mesh, eye, scene);
                _view.Upload(eye);
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        // A few places a frame: it is far off or it is moving, and nobody sees a step of a few centimetres in it
        private void LayOnTheSnow(in SoftEye eye, float footZ)
        {
            if (_terrain == null) return;
            bool all = !(Mathf.Abs(footZ - _lastGroundZ) < GroundStep);
            if (all) _lastGroundZ = footZ;
            else _lastGroundZ = Mathf.MoveTowards(_lastGroundZ, footZ, GroundStep * GroundAFrame / SnowWall.Columns);

            _groundY = _terrain.GroundHeightAt(SnowWall.MiddleX(eye, footZ), footZ);
            for (int k = 0; k < (all ? SnowWall.Columns : GroundAFrame); k++)
            {
                _nextColumn = (_nextColumn + 1) % SnowWall.Columns;
                _heights[_nextColumn] = _terrain.GroundHeightAt(SnowWall.ColumnX(_nextColumn, eye, footZ), footZ);
            }
            for (int i = 0; i < SnowWall.Columns; i++) _wall.Ground(i, _heights[i] - _groundY);
        }

        private float GroundAt(float x, float z) => _terrain != null ? _terrain.GroundHeightAt(x, z) : _rider != null ? _rider.position.y : 0f;

        private static ArtColor AtLeast(Color colour, Color least) =>
            new ArtColor(Mathf.Max(colour.r, least.r), Mathf.Max(colour.g, least.g), Mathf.Max(colour.b, least.b));

        private void Fail(Exception e)
        {
            _noWall = true;
            _view?.Hide();
            Debug.LogWarning("[AvalancheWall] No wall is drawn for the rest of the session: " + e.Message);
        }
    }
}
