using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Toys;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// One owl, pooled and run by OwlSpecies. It sits on its bough, stump or stone and looks after
    /// the rider with its whole head (OwlBrain); when they come close, or a throw or the Sasquatch
    /// does, it opens its wings and glides off low over the snow (OwlFlight), round the trees,
    /// until it is out of sight. It touches nothing: no points, no harm, and hardly a sound.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwlActor : MonoBehaviour, IShotTarget
    {
        /// <summary>Its shadow is drawn this close to the rider.</summary>
        private const float ShadowRange = 40f;

        /// <summary>How often it looks for something in its way, and whether anybody sees it.</summary>
        private const float AheadInterval = 0.12f;
        private const float SightInterval = 0.25f;

        /// <summary>The room it keeps from trunks, and how far to either side it looks for a way round.</summary>
        private const float ProbeRadius = 0.7f;
        private const float SideLook = 0.6f;

        /// <summary>So long after it let go it does not look out for trees: it is still in its own.</summary>
        private const float FreeOfSeat = 0.45f;

        private WildlifeDirector _director;
        private OwlBody _body;
        private readonly OwlBrain _brain = new OwlBrain();
        private readonly OwlFlight _flight = new OwlFlight();

        private bool _active;
        private bool _seated;           // on a collider, which can go with its chunk
        private Collider _seat;
        private Vector3 _at;
        private bool _startled;
        private float _aheadTimer;
        private float _sightTimer;
        private bool _nobodyLooks;
        private OwlAir _air;

        #region For scripted use, the capture and tests

        /// <summary>What it is doing now (Gone when it is not on the slope).</summary>
        public OwlState State => _brain.State;

        /// <summary>Which owl it is.</summary>
        public OwlKind Kind => _body.Kind;

        /// <summary>Its body (the pose, the trigger that throws hit).</summary>
        public OwlBody Body => _body;

        /// <summary>The way its face is turned, radians about +Y from +Z in the world.</summary>
        public float FaceYaw => _brain.FaceYaw;

        /// <summary>For scripted use and tests: frighten it off its seat now.</summary>
        public void Startle()
        {
            if (_active && _brain.State == OwlState.Perched) _startled = true;
        }

        #endregion

        internal bool IsActive => _active;

        /// <summary>When it came, to recycle the oldest first.</summary>
        internal int Order { get; private set; }

        internal void Build(WildlifeDirector director, OwlBody body)
        {
            _director = director;
            _body = body;
        }

        /// <summary>
        /// Onto a seat: feet at at, its body facing yaw (radians about +Y from +Z). seat is what it
        /// sits on (null: nothing that could go from under it).
        /// </summary>
        internal void Activate(OwlKind kind, Vector3 at, float yaw, Collider seat, uint seed, int order)
        {
            Order = order;
            _active = true;
            _at = at;
            _seat = seat;
            _seated = seat != null;
            _startled = false;
            _aheadTimer = 0f;
            _sightTimer = 0f;
            _nobodyLooks = false;
            _air = default;

            _brain.Start(kind, yaw, seed);
            _body.Wear(kind);
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, _brain.Yaw * Mathf.Rad2Deg, 0f));
            gameObject.SetActive(true);
            _body.Show(_brain.Motion);
        }

        /// <summary>Off the slope, back to the pool.</summary>
        internal void Deactivate()
        {
            _active = false;
            _seat = null;
            _brain.Leave();
            gameObject.SetActive(false);
        }

        /// <summary>The world moved by delta (CourseOrigin): the owl goes with it.</summary>
        internal void Shift(Vector3 delta)
        {
            _at += delta;
            _flight.Shift(delta.y, delta.z);
            _air.Ground += delta.y;
            _air.GroundAhead += delta.y;
            transform.position += delta;
        }

        private void OnEnable()
        {
            ToyEvents.ShotLandedAt += HandleShotLanded;
        }

        private void OnDisable()
        {
            ToyEvents.ShotLandedAt -= HandleShotLanded;
        }

        #region Per frame

        /// <summary>One frame. coasting: the run is over, and it only sits and looks about, or flies on.</summary>
        internal void Tick(float dt, bool coasting)
        {
            if (!_active || _director == null) return;
            if (_body == null)
            {
                // Its body was destroyed under it: nothing left to run
                Deactivate();
                return;
            }

            Vector3 rider = _director.RiderPosition;
            Vector3 here = transform.position;
            _sightTimer -= dt;
            if (_sightTimer <= 0f)
            {
                _sightTimer = SightInterval;
                _nobodyLooks = _director.OutOfSight(here, OwlRig.Height * 2f);
            }
            _body.SetShadows((here - rider).sqrMagnitude < ShadowRange * ShadowRange);

            if (_brain.State == OwlState.Perched) Sit(dt, rider, here, coasting);
            else Fly(dt);
        }

        private void Sit(float dt, Vector3 rider, Vector3 here, bool coasting)
        {
            // Its tree or its stone went with its chunk: nobody sees that far, or else it leaves
            if (_seated && (_seat == null || !_seat.enabled || !_seat.gameObject.activeInHierarchy))
            {
                _seated = false;
                if (_nobodyLooks)
                {
                    Deactivate();
                    return;
                }
                _startled = true;
            }

            Vector3 velocity = _director.RiderVelocity;
            var senses = new OwlSenses
            {
                RiderX = rider.x - here.x,
                RiderY = rider.y + 1f - here.y,
                RiderZ = rider.z - here.z,
                RiderVelocityX = velocity.x,
                RiderVelocityZ = velocity.z,
                SasquatchDistance = _director.SasquatchActive ? Vector3.Distance(_director.SasquatchPosition, here) : float.MaxValue,
                Startled = _startled,
                Dark = OwlRules.IsDark(CourseOrigin.CourseZ(here.z)),
                Coasting = coasting
            };

            OwlSignal signal = _brain.Step(dt, senses);
            if ((signal & OwlSignal.Flew) != 0)
            {
                Leave(rider);
                Tell(WildlifeMoment.OwlFlew);
            }
            if ((signal & OwlSignal.Hooted) != 0) Tell(WildlifeMoment.OwlHooted);

            transform.rotation = Quaternion.Euler(0f, _brain.Yaw * Mathf.Rad2Deg, 0f);
            _body.Show(_brain.Motion);
            if (_brain.State == OwlState.Perched) CheckLeave(rider, here);
        }

        // Away down the slope on its own side of the rider, the first way that is free of trees
        private void Leave(Vector3 rider)
        {
            Vector3 forward = _director.RiderForward;
            float along = Mathf.Atan2(forward.x, forward.z);
            float side = (_at.x - rider.x) * forward.z - (_at.z - rider.z) * forward.x >= 0f ? 1f : -1f;

            float heading = along + side * OwlRules.LeaveAngles[0];
            for (int i = 0; i < 2 * OwlRules.LeaveAngles.Length; i++)
            {
                float to = along + (i < OwlRules.LeaveAngles.Length ? side : -side) * OwlRules.LeaveAngles[i % OwlRules.LeaveAngles.Length];
                if (Blocked(_at, to, OwlRules.LeaveClear)) continue;
                heading = to;
                break;
            }
            _flight.Start(_at.x, _at.y, _at.z, heading);
        }

        // From (x, z) low over the snow, that far on. What it sits on is in nobody's way
        private bool Blocked(Vector3 from, float heading, float distance)
        {
            float x = from.x + Mathf.Sin(heading) * distance;
            float z = from.z + Mathf.Cos(heading) * distance;
            float y = _director.TryGetHeight(x, z, out float ground) ? ground + OwlRules.LowHeight : from.y;
            return _director.IsSolidBetween(from + Vector3.up * 0.4f, new Vector3(x, y, z), ProbeRadius, _seat);
        }

        private void Fly(float dt)
        {
            _brain.Step(dt, default);
            float time = _brain.StateTime;
            if (time < OwlRules.OpenSeconds)
            {
                // Turning on its seat as its wings open
                float turn = Mathf.LerpAngle(_brain.Yaw * Mathf.Rad2Deg, _flight.Heading * Mathf.Rad2Deg, time / OwlRules.OpenSeconds);
                transform.rotation = Quaternion.Euler(0f, turn, 0f);
                _body.Show(_brain.Motion);
                return;
            }

            LookAhead(dt);
            _flight.Step(dt, _air);
            transform.SetPositionAndRotation(new Vector3(_flight.X, _flight.Y, _flight.Z),
                Quaternion.Euler(0f, _flight.Heading * Mathf.Rad2Deg, 0f));

            OwlMotion motion = _brain.Motion;
            motion.Wing = _flight.Wing;
            motion.Climb = _flight.Climb;
            motion.Bank = _flight.Bank;
            _body.Show(motion);

            if (_flight.Time > OwlRules.FlightSeconds
                || (_flight.Time > OwlRules.MinFlightSeconds && (_nobodyLooks || CameraDistance(transform.position) > OwlRules.LeaveDistance)))
            {
                Deactivate();
            }
        }

        private void LookAhead(float dt)
        {
            _aheadTimer -= dt;
            if (_aheadTimer > 0f) return;
            _aheadTimer = AheadInterval;

            float x = _flight.X;
            float z = _flight.Z;
            float heading = _flight.Heading;
            const float ahead = OwlRules.LookAhead;
            _air.HasGround = _director.TryGetHeight(x, z, out _air.Ground);
            if (!_director.TryGetHeight(x + Mathf.Sin(heading) * ahead, z + Mathf.Cos(heading) * ahead, out _air.GroundAhead)) _air.GroundAhead = _air.Ground;

            _air.Blocked = _air.LeftBlocked = _air.RightBlocked = false;
            if (_flight.Time < FreeOfSeat) return;
            var from = new Vector3(x, _flight.Y, z);
            _air.Blocked = Blocked(from, heading, ahead);
            if (!_air.Blocked) return;
            _air.LeftBlocked = Blocked(from, heading - SideLook, ahead);
            _air.RightBlocked = Blocked(from, heading + SideLook, ahead);
        }

        private float CameraDistance(Vector3 at)
        {
            Camera view = _director.ViewCamera;
            return view != null ? Vector3.Distance(view.transform.position, at) : float.MaxValue;
        }

        // Still sitting: the rider has gone by, or is nowhere near
        private void CheckLeave(Vector3 rider, Vector3 here)
        {
            float dx = here.x - rider.x;
            float dz = here.z - rider.z;
            if (dx * dx + dz * dz > WildlifeRules.DespawnDistance * WildlifeRules.DespawnDistance)
            {
                Deactivate();
                return;
            }

            Vector3 forward = _director.RiderForward;
            if (dx * forward.x + dz * forward.z < -OwlRules.BehindMargin && _nobodyLooks) Deactivate();
        }

        #endregion

        #region Shots and news

        /// <summary>Hit by a snowball or a pellet: a puff of snow, and it is off. No points, no harm.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!_active || _director == null || _brain.State == OwlState.Gone) return false;
            _director.Puff(shot.Point, shot.Direction * 1.2f + Vector3.up, 8, 2f, 0.06f, _at.y);
            Startle();
            return true;
        }

        // A throw landed somewhere: close by, off it goes
        private void HandleShotLanded(ShotLanded shot)
        {
            if (!_active || _director == null || !_director.Playing) return;
            if ((shot.Point - _at).sqrMagnitude < OwlRules.NearMiss * OwlRules.NearMiss) Startle();
        }

        private void Tell(WildlifeMoment moment)
        {
            Transform root = transform;
            _director.Tell(new WildlifeNews(moment, _body.Face, root, animal: AnimalOf(_body.Kind)));
        }

        internal static AnimalKind AnimalOf(OwlKind kind)
        {
            return kind == OwlKind.Snow ? AnimalKind.SnowOwl : AnimalKind.BrownOwl;
        }

        #endregion
    }
}
