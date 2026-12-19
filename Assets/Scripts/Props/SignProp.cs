using UnityEngine;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Toys;

namespace Shredsquatch.Props
{
    /// <summary>
    /// A sign on its posts: a trail sign, a warning sign or an info board. Hit it (or ride into
    /// it) and it clangs or knocks, wobbles on its posts like a spring and ends up leaning back
    /// a little further each time. It pays the first time; after that it still wobbles.
    /// </summary>
    public class SignProp : PropBehaviour
    {
        private const float Stiffness = 80f;
        private const float Damping = 4f;
        private const float LeanPerHit = 6f;
        private const float MaxLean = 14f;
        private const float RiderCooldown = 0.35f;

        private PropKind _kind;
        private Transform _pivot;
        private float _top;
        private Material _snow;
        private DampedSpring _tiltX;    // degrees the top leans toward the sign's +X
        private DampedSpring _tiltZ;    // ... and toward its +Z (downhill, behind the face)
        private Vector2 _lean;          // where it settles
        private float _lastRiderHit = -10f;

        internal void Init(PropKind kind, float top, Transform pivot, Material snow)
        {
            _kind = kind;
            _top = top;
            _pivot = pivot;
            _snow = snow;
            SetLook(pivot);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!CanReact || !IsRider(other, out Vector3 velocity)) return;
            if (Time.time - _lastRiderHit < RiderCooldown) return;

            _lastRiderHit = Time.time;
            Hit(PushDirection(velocity, other.transform.position), velocity.magnitude);
        }

        public override bool OnShot(ShotInfo shot)
        {
            if (!CanReact) return false;

            Hit(PushDirection(shot.Direction, shot.ShooterPosition), shot.Ammo == AmmoKind.Pellet ? 4f : 10f);
            return true;
        }

        private void Hit(Vector3 push, float strength)
        {
            Vector3 local = transform.InverseTransformDirection(push);
            var flat = new Vector2(local.x, local.z);
            flat = flat.sqrMagnitude > 0.0001f ? flat.normalized : new Vector2(0f, 1f);

            // A kick to the spring, and the post gives a little for good
            float kick = Mathf.Clamp(120f + 4f * strength, 120f, 240f);
            _tiltX.Velocity += flat.x * kick;
            _tiltZ.Velocity += flat.y * kick;
            _lean += flat * LeanPerHit;
            if (_lean.magnitude > MaxLean) _lean = _lean.normalized * MaxLean;
            SetBusy(true);

            Vector3 top = transform.position + Vector3.up * _top;
            bool warning = _kind == PropKind.WarningSign;
            ToyAudio.PlayAt(warning ? ToyCue.SignClang : ToyCue.SignKnock, top);
            PropDirector.Burst(top - Vector3.up * 0.15f, push * 0.8f, _snow, 6, 1.4f, 0.07f, GroundY(top), 1.2f);

            if (warning)
            {
                PayOnce(ScoreTargetKind.WarningSign, Constants.Targets.WarningSign, top + Vector3.up * 0.3f, "CLANG!");
            }
            else
            {
                PayOnce(ScoreTargetKind.InfoSign, Constants.Targets.InfoSign, top + Vector3.up * 0.3f, "BONK!");
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _pivot == null) return;

            _tiltX.Step(_lean.x, Stiffness, Damping, dt);
            _tiltZ.Step(_lean.y, Stiffness, Damping, dt);

            var tilt = new Vector2(_tiltX.Value, _tiltZ.Value);
            float angle = tilt.magnitude;
            if (angle > 0.001f)
            {
                // Tip the top toward (x, z): about the axis square to it on the ground
                Vector3 toward = new Vector3(tilt.x, 0f, tilt.y) / angle;
                _pivot.localRotation = Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, toward));
            }
            else
            {
                _pivot.localRotation = Quaternion.identity;
            }

            bool still = Mathf.Abs(_tiltX.Value - _lean.x) < 0.05f && Mathf.Abs(_tiltZ.Value - _lean.y) < 0.05f
                && Mathf.Abs(_tiltX.Velocity) < 0.5f && Mathf.Abs(_tiltZ.Velocity) < 0.5f;
            if (still) SetBusy(false);
        }
    }
}
