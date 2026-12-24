using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Film
{
    /// <summary>
    /// Where the camera is (SasquatchFilmCamera says which way it was turned): round the two of them, clear
    /// of the snow and of whatever stands in between; or between the Sasquatch's own eyes, level enough to
    /// be watched for an hour, over its own two arms and board.
    /// </summary>
    public sealed class SasquatchFilmView
    {
        private const float PivotHeight = 1.5f;
        private const float FriendShare = 0.38f;            // the pivot is this far over towards the friend
        private const float FarthestFriend = 9f;
        private const float OverSnow = 0.6f;
        private const float Ball = 0.3f, ClosestPull = 1.6f;
        private const float Fov = 60f, EyeFov = 74f;
        private const float EyeShare = 0.3f;                // of the body's roll that the eyes take over
        private const float LowestEye = 0.55f;

        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        private Vector3 _pivot, _eye;
        private float _eyeYaw, _eyePitch, _eyeRoll, _pull;
        private bool _placed;

        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        public float FieldOfView { get; private set; } = Fov;

        /// <summary>Another place: nothing is followed there.</summary>
        public void Cut() => _placed = false;

        public void Shift(Vector3 delta)
        {
            _pivot += delta;
            Position += delta;
        }

        /// <summary>
        /// One frame. feet and slope are the Sasquatch's (no spin, no flip in slope), eyes is where its eyes
        /// are from its feet in that turn, friend the other's feet, heading the way it goes (degrees).
        /// </summary>
        public void Step(SasquatchFilmCamera camera, Vector3 feet, Quaternion slope, Vector3 eyes, Vector3 friend, float heading,
            float lean, TerrainGenerator terrain, Transform ignored, float aspect, float dt)
        {
            Vector3 aside = Vector3.ClampMagnitude(friend - feet, FarthestFriend);
            Vector3 pivot = feet + aside * FriendShare + Vector3.up * PivotHeight;
            Vector3 eye = slope * eyes;
            float pitch = Mathf.DeltaAngle(0f, slope.eulerAngles.x);
            if (!_placed)
            {
                _placed = true;
                _pivot = pivot;
                _eye = eye;
                _eyeYaw = heading;
                _eyePitch = pitch;
                _eyeRoll = 0f;
                _pull = float.MaxValue;
            }

            // Along with them down the hill, a little behind in all they do on it
            _pivot.z = pivot.z;
            _pivot.x = ProceduralAnimation.Damp(_pivot.x, pivot.x, 5f, dt);
            _pivot.y = ProceduralAnimation.Damp(_pivot.y, pivot.y, 9f, dt);
            _eye = ProceduralAnimation.Damp(_eye, eye, 9f, dt);
            _eyeYaw = Mathf.LerpAngle(_eyeYaw, heading, 1f - Mathf.Exp(-6f * dt));
            _eyePitch = ProceduralAnimation.Damp(_eyePitch, pitch, 5f, dt);
            _eyeRoll = ProceduralAnimation.Damp(_eyeRoll, -lean * EyeShare, 5f, dt);

            float glide = (float)camera.Glide;
            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.identity;
            if (glide < 1f) Round(camera, terrain, ignored, dt, out position, out rotation);
            if (glide > 0f)
            {
                Vector3 from = feet + _eye;
                if (terrain.TryGetSurfaceHeight(from.x, from.z, out float snow)) from.y = Mathf.Max(from.y, snow + LowestEye);
                Quaternion look = Quaternion.Euler(0.75f * _eyePitch, _eyeYaw, _eyeRoll)
                    * Quaternion.Euler((float)camera.LookPitch, (float)camera.LookYaw, 0f);
                position = Vector3.Lerp(position, from, glide >= 1f ? 1f : glide);
                rotation = Quaternion.Slerp(rotation, look, glide);
                if (glide >= 1f)
                {
                    position = from;
                    rotation = look;
                }
            }
            Position = position;
            Rotation = rotation;
            FieldOfView = ViewFov.Apply(Mathf.Lerp(Fov, EyeFov, glide), aspect, Mathf.Lerp(Fov, EyeFov, glide));
        }

        private void Round(SasquatchFilmCamera camera, TerrainGenerator terrain, Transform ignored, float dt, out Vector3 position, out Quaternion rotation)
        {
            // Yaw 0 looks down the hill from behind them
            Quaternion orbit = Quaternion.Euler((float)camera.Pitch, (float)camera.Yaw, 0f);
            float distance = (float)camera.Distance;
            Vector3 back = orbit * Vector3.back;
            position = _pivot + back * distance;
            if (terrain.TryGetSurfaceHeight(position.x, position.z, out float snow) && position.y < snow + OverSnow) position.y = snow + OverSnow;

            // In at once when something comes between, and gently out again
            Vector3 way = position - _pivot;
            float whole = way.magnitude, free = Clear(way / whole, whole, ignored);
            _pull = Mathf.Min(free, _pull > whole ? whole : Mathf.MoveTowards(_pull, whole, 6f * dt));
            position = _pivot + way * (_pull / whole);
            rotation = Quaternion.LookRotation(_pivot - position, Vector3.up);
        }

        private float Clear(Vector3 way, float whole, Transform ignored)
        {
            float free = whole;
            int count = Physics.SphereCastNonAlloc(_pivot, Ball, way, Hits, whole, OpenSnow.SolidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = Hits[i].collider;
                if (hit == null || Hits[i].distance <= 0f || hit.transform.IsChildOf(ignored)) continue;
                free = Mathf.Min(free, Mathf.Max(ClosestPull, Hits[i].distance));
            }
            return free;
        }
    }
}
