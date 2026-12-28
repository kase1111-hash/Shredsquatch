using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Procedural;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The view of a catch: out of the rider's eyes, or off the boom, to a spot a few metres in front of the
    /// Sasquatch (CatchShot), where it stays, turning after it, until the next run or the title. It uses the
    /// stage (SetStage), so whatever puts the rider's own view back ends it too.
    /// </summary>
    public partial class FirstPersonCamera
    {
        // Seconds from the view the rider had. Under a roof, or with the calm camera, it cuts
        private const float CatchEaseSeconds = 0.35f;

        // The way there rises a little, over the heads of the two
        private const float CatchArc = 0.8f;

        // Turning after a Sasquatch still coming down from a leap, 1/s
        private const float CatchFollowRate = 6f;

        // Aside for the results: only a screen at least this wide has room beside them, and it goes slowly
        private const float CatchAsideFrom = 1.6f, CatchAsideRate = 1.6f;

        private const float CatchMostStep = 0.1f;

        private Transform _catchBeast;
        private float _catchTall = CatchShot.BeastTall, _catchWide = CatchShot.BeastWide;
        private bool _catching;
        private CatchGround _catchGround;
        private Vector3 _catchEye, _catchFrom;
        private Quaternion _catchFromRotation = Quaternion.identity;
        private float _catchFromFov;
        private float _catchEase;
        private float _catchYaw, _catchPitch, _catchFov;
        private float _catchAside;
        private bool _catchPage;

        /// <summary>
        /// The Sasquatch has the rider: show the two of them from outside. False when this camera cannot leave the
        /// rider's eyes or something else has it, and then nothing changes. tall and wide: what is to be seen there (CatchShot.Frame).
        /// </summary>
        public bool BeginCatch(Transform beast, float tall = CatchShot.BeastTall, float wide = CatchShot.BeastWide)
        {
            if (beast == null || _staged || !_cameraIsChild || _camera == null) return false;

            if (_catchGround == null) _catchGround = new CatchGround(this);
            _catchBeast = beast;
            _catchTall = tall;
            _catchWide = wide;
            Vector3 rider = RootPosition();
            Vector3 at = beast.position;

            // Caught out of a leap: the shot is for where it comes down
            if (_catchGround.Height(at.x, at.z, at.y + 1f, out float snow)) at.y = Mathf.Min(at.y, snow);

            // The side the view is on already is the shorter way round
            Vector3 way = rider - at, now = _cameraTransform.position - at;
            float side = way.x * now.z - way.z * now.x > 0f ? -1f : 1f;
            CatchShot.Pick(Vec(at), Vec(rider), side, _camera.aspect, _catchGround, out Vec3 eye);
            _catchEye = new Vector3(eye.X, eye.Y, eye.Z);
            if (!IsFinite(_catchEye)) return false;

            _catchFrom = _cameraTransform.position;
            _catchFromRotation = _cameraTransform.rotation;
            _catchFromFov = _camera.fieldOfView;
            _catchEase = GameSettings.CalmCamera || IndoorZone.Over(rider + Vector3.up) != null ? 1f : 0f;
            _catchAside = 0f;
            _catchPage = false;
            _catching = true;
            AimCatch(1f);
            PlaceCatch();
            return true;
        }

        /// <summary>The results are up: on a wide screen the Sasquatch goes to the edge, where they leave room for it.</summary>
        public void MakeRoomForResults() => _catchPage = true;

        /// <summary>The view of a catch is up.</summary>
        public bool IsCatching => _catching;

        private void EndCatch()
        {
            _catching = false;
            _catchBeast = null;
        }

        // Real time: the end of a run may slow the game or stop it
        private void UpdateCatch()
        {
            if (!_catching) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, CatchMostStep);
            _catchEase = Mathf.Min(1f, _catchEase + dt / CatchEaseSeconds);

            bool aside = _catchPage && !GameSettings.CalmCamera && _camera.aspect >= CatchAsideFrom;
            _catchAside = ProceduralAnimation.Damp(_catchAside, aside ? 1f : 0f, CatchAsideRate, dt);
            AimCatch(1f - Mathf.Exp(-CatchFollowRate * dt));
            PlaceCatch();
        }

        private void AimCatch(float share)
        {
            if (_catchBeast == null) return;    // gone with the scene: the view stays as it is
            CatchShot.Frame(Vec(_catchEye), Vec(_catchBeast.position), Vec(RootPosition()), _camera.aspect,
                _catchAside, out float yaw, out float pitch, out float fov, _catchTall, _catchWide);
            _catchYaw = share >= 1f ? yaw : _catchYaw + Mathf.DeltaAngle(_catchYaw, yaw) * share;
            _catchPitch = Mathf.Lerp(_catchPitch, pitch, share);
            _catchFov = Mathf.Lerp(_catchFov, fov, share);
        }

        private void PlaceCatch()
        {
            Quaternion look = Quaternion.Euler(_catchPitch, _catchYaw, 0f);
            float t = ProceduralAnimation.EaseInOutCubic(_catchEase);
            if (t >= 1f)
            {
                SetStage(_catchEye, look, _catchFov);
                return;
            }
            Vector3 position = Vector3.Lerp(_catchFrom, _catchEye, t) + Vector3.up * (CatchArc * Mathf.Sin(t * Mathf.PI));
            SetStage(position, Quaternion.Slerp(_catchFromRotation, look, t), Mathf.Lerp(_catchFromFov, _catchFov, t));
        }

        private static Vec3 Vec(Vector3 v) => new Vec3(v.x, v.y, v.z);

        /// <summary>The snow, the roofs and what stands about, as the chase boom knows them.</summary>
        private sealed class CatchGround : ICatchGround
        {
            // A wall of a tunnel may be the way it is ridden and no collider: the line is followed in steps of this (m)
            private const float RoofStep = 0.4f;

            private readonly FirstPersonCamera _view;

            public CatchGround(FirstPersonCamera view) => _view = view;

            public bool Height(float x, float z, float about, out float y)
            {
                var at = new Vector3(x, about, z);
                IndoorZone zone = IndoorZone.Over(at);
                float ceiling = zone != null ? zone.RoofAt(at) : float.PositiveInfinity;
                at.y = IndoorView.ProbeTop(about, zone != null, ceiling);
                bool hit = Physics.Raycast(at, Vector3.down, out RaycastHit ground, 80f, _view._groundMask, QueryTriggerInteraction.Ignore);
                y = hit ? ground.point.y : 0f;
                return hit;
            }

            public float Ceiling(Vec3 at)
            {
                var world = new Vector3(at.X, at.Y, at.Z);
                IndoorZone zone = IndoorZone.Over(world);
                return zone != null ? zone.RoofAt(world) : float.PositiveInfinity;
            }

            public float Clear(Vec3 from, Vec3 to)
            {
                Vector3 start = new Vector3(from.X, from.Y, from.Z), way = new Vector3(to.X, to.Y, to.Z) - start;
                float length = way.magnitude;
                if (length < 0.01f) return length;
                way /= length;

                float free = length;
                if (IndoorZone.Over(start) != null)
                {
                    for (float along = RoofStep; along < length + RoofStep; along += RoofStep)
                    {
                        if (IndoorZone.Over(start + way * Mathf.Min(along, length)) != null) continue;
                        free = Mathf.Max(0f, along - RoofStep);
                        break;
                    }
                }
                int count = Physics.SphereCastNonAlloc(start, ChaseCollisionRadius, way, _view._boomHits, length,
                    _view._boomMask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    float d = _view._boomHits[i].distance;
                    Collider c = _view._boomHits[i].collider;
                    if (d <= 0f || d >= free || c == null) continue;
                    if (_view._root != null && c.transform.IsChildOf(_view._root)) continue;
                    if (_view._catchBeast != null && c.transform.IsChildOf(_view._catchBeast)) continue;
                    free = d;
                }
                return free;
            }
        }
    }
}
