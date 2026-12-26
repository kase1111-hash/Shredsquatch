using UnityEngine;
using Shredsquatch.Toys;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The dog beside the writing in the snow, run by DogSpecies. It stands there wagging and turns to look at whoever comes;
    /// when they are close, or something hits it, it woofs, hops, and trots off to its own side with its tail up, until nobody
    /// sees it. It pays nothing, and it never touches the rider.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SnowDog : MonoBehaviour, IShotTarget
    {
        private const float PrintRange = 120f, ExactRange = 45f, LookRange = 90f, PoseRange = 160f;
        private const float TrackLife = 40f, Gravity = 12f, SightEvery = 0.25f, ClearEvery = 0.2f, GiveUpAfter = 4f;

        private WildlifeDirector _director;
        private CritterBody _body;
        private CritterMotion _motion;

        private Vector3 _at;            // the snow under it
        private Vector3 _normal = Vector3.up;
        private float _placedY, _heading, _speed, _hop, _hopSpeed, _stateTime, _sightIn, _clearIn, _unloadedFor, _swerve;
        private int _side = 1;

        public DogState State { get; private set; } = DogState.Gone;

        public CritterBody Body => _body;

        internal bool IsActive => State != DogState.Gone;

        /// <summary>It has had its say to whoever came.</summary>
        internal bool HasWoofed => State == DogState.Woofing || State == DogState.Leaving;

        internal void Build(WildlifeDirector director, CritterBody body)
        {
            _director = director;
            _body = body;
        }

        internal void Activate(Vector3 at, float facingYaw, int side)
        {
            _at = at;
            _placedY = at.y;
            _heading = facingYaw * Mathf.Deg2Rad;
            _side = side < 0 ? -1 : 1;
            _speed = _hop = _hopSpeed = _unloadedFor = _swerve = _clearIn = 0f;
            _sightIn = SightEvery;
            if (!_director.TryGetGround(at.x, at.z, out _, out _normal)) _normal = Vector3.up;
            Enter(DogState.Waiting);

            transform.SetPositionAndRotation(at, Rotation());
            gameObject.SetActive(true);
            if (_body == null) return;
            _body.Velocity = Vector3.zero;
            _body.SnapPose();
        }

        internal void Deactivate()
        {
            Enter(DogState.Gone);
            if (_body != null) _body.Velocity = Vector3.zero;
            gameObject.SetActive(false);
        }

        internal void Shift(Vector3 delta)
        {
            _at += delta;
            _placedY += delta.y;
            transform.position += delta;
        }

        private void Enter(DogState state)
        {
            State = state;
            _stateTime = 0f;
        }

        /// <summary>One frame. coasting: the run is over; it carries on with what it was doing.</summary>
        internal void Tick(float dt, bool coasting)
        {
            if (!IsActive || _director == null) return;
            if (_body == null)
            {
                Deactivate();
                return;
            }

            _stateTime += dt;
            Vector3 rider = _director.RiderPosition;
            float dx = rider.x - _at.x, dz = rider.z - _at.z, away = Mathf.Sqrt(dx * dx + dz * dz);
            float toRider = Mathf.Atan2(dx, dz), wanted = _heading, turn = 4f, target = 0f;

            switch (State)
            {
                case DogState.Waiting:
                    // Turned to them, but not to stare up the hill behind it with its nose in its own tail
                    if (away < LookRange) wanted = toRider;
                    if (!coasting && away < DogRules.WoofDistance(_director.RiderSpeed)) Woof();
                    break;
                case DogState.Woofing:
                    wanted = toRider;
                    if (_stateTime >= DogRules.WoofSeconds) Enter(DogState.Leaving);
                    break;
                case DogState.Leaving:
                    wanted = DogRules.LeaveHeading(_side) + Swerve(dt);
                    turn = 5f;
                    target = DogRules.TrotSpeed;
                    break;
            }

            float delta = Mathf.DeltaAngle(_heading * Mathf.Rad2Deg, wanted * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            float step = Mathf.Clamp(delta, -turn * dt, turn * dt);
            _heading += step;
            // It turns round before it sets off
            if (Mathf.Abs(delta) > 1f) target = Mathf.Min(target, 1f);
            _speed = Mathf.MoveTowards(_speed, target, DogRules.Accel * dt);

            if (!Move(dt, away)) return;
            Pose(dt, dt > 0f ? step / dt : 0f, away, rider);
            CheckLeave(dt, away);
        }

        // Along the snow, and up from it while it hops. False while there is no snow loaded there
        private bool Move(float dt, float away)
        {
            float x = _at.x + Mathf.Sin(_heading) * _speed * dt, z = _at.z + Mathf.Cos(_heading) * _speed * dt;
            float height = _placedY;
            Vector3 normal = Vector3.up;
            if (_director.Terrain != null && !_director.TryGetGround(x, z, out height, out normal))
            {
                _speed = 0f;
                _unloadedFor += dt;
                if (_unloadedFor > GiveUpAfter) Deactivate();
                return false;
            }
            _unloadedFor = 0f;
            if (away < ExactRange && _director.Terrain != null && _director.TryGetSnow(x, z, height, out float snow)) height = snow;

            // Onto the drawn snow gently when that takes over from the smooth height
            height = _speed <= 0f && Mathf.Abs(height - _at.y) < 0.25f ? Mathf.MoveTowards(_at.y, height, 0.5f * dt) : height;
            _at = new Vector3(x, height, z);
            _normal = Vector3.Slerp(_normal, normal, 1f - Mathf.Exp(-8f * dt));

            if (_hopSpeed > 0f || _hop > 0f)
            {
                _hopSpeed -= Gravity * dt;
                _hop = Mathf.Max(0f, _hop + _hopSpeed * dt);
                if (_hop <= 0f) _hopSpeed = 0f;
            }
            transform.SetPositionAndRotation(_at + Vector3.up * _hop, Rotation());
            return true;
        }

        private void Pose(float dt, float turnRate, float away, Vector3 rider)
        {
            _body.Velocity = new Vector3(Mathf.Sin(_heading), 0f, Mathf.Cos(_heading)) * _speed;
            if (away > PoseRange && !_body.IsVisible) return;

            _motion = default;
            _motion.Speed = _speed;
            _motion.TurnRate = turnRate;
            _motion.Alert = State == DogState.Leaving ? 0f : 0.6f;
            _motion.Airborne = _hop > 0.02f;
            if (State != DogState.Leaving && away < LookRange)
            {
                Vector3 local = Quaternion.Inverse(transform.rotation) * (rider + Vector3.up * 1.1f - (transform.position + Vector3.up * 0.75f));
                _motion.LookYaw = Mathf.Atan2(local.x, local.z);
                _motion.LookPitch = -Mathf.Atan2(local.y, Mathf.Sqrt(local.x * local.x + local.z * local.z));
                // The muzzle goes up with each of the two woofs
                if (State == DogState.Woofing) _motion.LookPitch -= 0.45f * Mathf.Abs(Mathf.Sin(Mathf.PI * _stateTime / 0.34f));
            }
            _body.Animate(dt, _motion);

            if (_motion.Airborne || away > PrintRange) return;
            CritterSize size = _body.Size;
            for (int i = 0; i < _body.FootfallCount; i++)
            {
                _director.Print(_body.FootfallPosition(i), _body.FootfallYaw(i), size.PrintLength, size.PrintWidth, 0.7f, TrackLife);
            }
        }

        // Round whatever stands in its way
        private float Swerve(float dt)
        {
            _clearIn -= dt;
            if (_clearIn > 0f) return _swerve;
            _clearIn = ClearEvery;
            float way = DogRules.LeaveHeading(_side) + _swerve;
            var ahead = new Vector3(_at.x + Mathf.Sin(way) * 2.5f, _at.y, _at.z + Mathf.Cos(way) * 2.5f);
            if (_director.TryGetHeight(ahead.x, ahead.z, out float height)) ahead.y = height;
            _swerve = _director.IsClear(ahead, 0.5f) ? Mathf.MoveTowards(_swerve, 0f, 0.12f) : Mathf.Clamp(_swerve - _side * 0.5f, -1.6f, 1.6f);
            return _swerve;
        }

        private void CheckLeave(float dt, float away)
        {
            _sightIn -= dt;
            if (_sightIn > 0f) return;
            _sightIn = SightEvery;
            bool done = State == DogState.Leaving && _stateTime > DogRules.LeavesAfter && _director.OutOfSight(_at, _body.Size.Height);
            if (done || away > DogRules.GoesAt) Deactivate();
        }

        private Quaternion Rotation() => Quaternion.FromToRotation(Vector3.up, _normal) * Quaternion.Euler(0f, _heading * Mathf.Rad2Deg, 0f);

        private void Woof()
        {
            Enter(DogState.Woofing);
            _hopSpeed = DogRules.HopSpeed;
            Transform root = transform;
            _director.Tell(new WildlifeNews(WildlifeMoment.DogWoofed, root.position, root, 1, 0, BearEnd.None, false));
        }

        /// <summary>A snowball: it takes it for a game, shakes the snow off and is on its way.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!IsActive || _director == null) return false;
            _director.Puff(shot.Point, shot.Direction * 1.2f + Vector3.up * 0.8f, 8, 1.8f, 0.07f, _at.y);
            if (State == DogState.Waiting) Woof();
            return true;
        }
    }
}
