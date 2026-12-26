using System;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Toys;
using Shredsquatch.UI;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// One moose on the slope. It browses beside the rider's line, lifts its head as they come, and warns whoever
    /// comes too near: ears back, a snort, a forefoot stamped into the snow, and the hazard mark on the HUD. Who
    /// turns away is only watched; who does not is run at, once and not far (MooseMind says when, MooseLevel how).
    /// A touch puts the rider down. Hit or miss, it then runs off across the slope and is gone. Riding into one that
    /// stands counts as too close; jumping over it does not touch it. A throw that hits it or lands beside it sends
    /// it off, and leaves its body's root the thing that was hit (IShotTarget).
    ///
    /// MooseSpecies places and ticks it; it is pooled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MooseActor : MonoBehaviour, IShotTarget
    {
        // Browsing
        private const float StepTurnRate = 28f;         // degrees a second
        private const float StepAccel = 1.6f;
        private const float BlendRate = 2.5f;
        private const float NeckReach = 80f;
        private const float WatchTurnRate = 45f;
        private const float ShuffleSpeed = 0.35f;

        // Running
        private const float LeaveAccel = 10f;
        private const float LeaveTurnRate = 190f;
        private const float TrotOff = 5.5f;
        private const float ProbeEvery = 0.1f;
        private const float AvoidHold = 0.45f;
        private const float ProbeRadius = 1.4f;
        private const float BoxedInSpeed = 0.4f;
        private const float StopAccel = 26f;
        private static readonly float[] LeaveTurns = { 0f, 30f, -30f, 60f, -60f, 90f, -90f };
        private static readonly float[] ChargeTurns = { 0f, 30f, -30f };

        // Ground and pose
        private const float MinNormalY = 0.8f;
        private const float NormalRate = 8f;
        private const float ContactRange = 45f;
        private const float PoseRange = 240f;
        private const float PrintLife = 40f;

        // Leaving the slope
        private const float CheckEvery = 0.25f;
        private const float HideAfterRun = 2f;
        private const float GiveUpAfter = 4f;
        private const float FarOff = 150f;
        private const float BehindMargin = 25f;
        private const float EndMargin = 100f;

        /// <summary>After a hit it stands over it for this long before it goes, seconds.</summary>
        private const float HitPause = 0.35f;

        private readonly MooseMind _mind = new MooseMind();
        private WildlifeDirector _director;
        private CritterBody _body;
        private Action<ShotLanded> _onShotLanded;

        private bool _out;
        private int _key;
        private uint _noise;
        private Vector3 _at;
        private Vector3 _normal = Vector3.up;
        private float _yaw;
        private float _turnRate;
        private float _speed;
        private float _ran;
        private float _distance = float.MaxValue;
        private float _unloaded;
        private float _checkLeft;

        // Browsing
        private float _homeX;
        private float _homeZ;
        private float _actionLeft;
        private bool _stepping;
        private bool _glancing;
        private float _stepYaw;
        private float _glance;

        // Eased for the pose
        private float _graze;
        private float _alert;
        private float _lookYaw;
        private float _lookPitch;

        // Running
        private float _heading;
        private float _avoid;
        private float _avoidLeft;
        private float _avoidSide;
        private float _probeLeft;
        private bool _boxed;
        private float _leaving;
        private float _pause;
        private bool _going;
        private int _kicks;
        private float _skid = -1f;
        private int _skidSide = 1;

        // Meeting the rider
        private bool _startled;
        private bool _touched;
        private bool _paid;
        private bool _hasLast;
        private Vector3 _lastRider;
        private Vector3 _lastFront;
        private Vector3 _lastRear;
        private float _lastAir;

        #region For scripted use and tests

        /// <summary>What it is doing: Gone once it has left the slope (or before it is placed).</summary>
        public MooseState State => _out ? _mind.State : MooseState.Gone;

        public CritterBody Body => _body;

        /// <summary>Metres it ran in its charge.</summary>
        public float ChargeRun => _mind.Run;

        /// <summary>A throw hit it: snow off its coat, and it has had enough. No points for that.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!_out || _director == null) return false;

            bool pellet = shot.Ammo == AmmoKind.Pellet;
            _director.Puff(shot.Point, _body.Velocity, pellet ? 4 : 9, pellet ? 1.6f : 2.2f, pellet ? 0.035f : 0.08f, _at.y);
            Scare();
            return true;
        }

        #endregion

        #region For MooseSpecies

        internal bool IsOut => _out;

        internal Vector3 Place => _at;

        internal void Build(WildlifeDirector director, Material template, Material snow)
        {
            _director = director;
            _onShotLanded = HandleShotLanded;
            _body = CritterBody.Create(CritterKind.Moose, transform, template, snow);
        }

        /// <summary>Stand it on the snow at at, facing facingYaw degrees, browsing. look is one of WildlifeArt's moose; key seeds what it does with itself.</summary>
        internal void Appear(Vector3 at, float facingYaw, int look, int key)
        {
            _mind.Reset();
            _key = key;
            _noise = (uint)(key * 73856093 ^ 19349663) | 1u;
            _at = at;
            _homeX = at.x;
            _homeZ = at.z;
            _yaw = ElkRules.Wrap180(facingYaw);
            _normal = _director.TryGetGround(at.x, at.z, out _, out Vector3 normal) ? normal : Vector3.up;
            _turnRate = _speed = _ran = _unloaded = 0f;
            _distance = float.MaxValue;
            _checkLeft = CheckEvery;
            _stepping = _glancing = false;
            _actionLeft = 2f + 3f * Noise();
            _graze = 1f;
            _alert = _lookYaw = _lookPitch = 0f;
            _heading = _yaw;
            _avoid = _avoidLeft = _probeLeft = _leaving = _pause = 0f;
            _avoidSide = 1f;
            _boxed = false;
            _kicks = 0;
            _skid = -1f;
            _startled = _touched = _paid = _hasLast = false;

            _out = true;
            gameObject.SetActive(true);
            _body.SetVariant(look);
            _body.Velocity = Vector3.zero;
            PlaceBody();
            _body.SnapPose();
            _body.Animate(0f, Motion());
        }

        internal void Retire()
        {
            _mind.Go();
            _out = false;
            _startled = false;
            if (_body != null) _body.Velocity = Vector3.zero;
            gameObject.SetActive(false);
        }

        /// <summary>The world moved by delta (CourseOrigin). The body hangs on this object, and is put where _at says each frame.</summary>
        internal void Shift(Vector3 delta)
        {
            if (!_out) return;
            transform.position += delta;
            _at += delta;
            _homeX += delta.x;
            _homeZ += delta.z;
            _lastRider += delta;
            _lastFront += delta;
            _lastRear += delta;
        }

        /// <summary>One frame. may: it may lose its temper now (MooseSpecies.MayCharge). reactive: a run is on, not its results.</summary>
        internal void Tick(float dt, bool reactive, bool may, MooseLevel level)
        {
            if (!_out || _director == null) return;

            Vector3 rider = _director.RiderPosition;
            _distance = Planar(rider);

            if (reactive) React(dt, may, level);
            else
            {
                // Behind the results nobody is run at any more
                _startled = _hasLast = false;
                if (_mind.State == MooseState.Charging) Leave();
            }

            switch (_mind.State)
            {
                case MooseState.Browsing:
                    Browse(dt, rider);
                    break;
                case MooseState.Watching:
                    Watch(dt, rider);
                    break;
                case MooseState.Warning:
                    Face(dt, rider);
                    break;
                case MooseState.Charging:
                    Charge(dt, rider, level);
                    break;
                default:
                    RunOff(dt);
                    break;
            }

            Move(dt);
            if (reactive) Meet(rider, may);
            Pose(dt);

            _checkLeft -= dt;
            if (_checkLeft > 0f) return;
            _checkLeft = CheckEvery;
            if (IsDone(rider)) Retire();
        }

        #endregion

        private void OnEnable()
        {
            if (_onShotLanded != null) ToyEvents.ShotLandedAt += _onShotLanded;
        }

        private void OnDisable()
        {
            if (_onShotLanded != null) ToyEvents.ShotLandedAt -= _onShotLanded;
        }

        // A throw landed close by: taken in on its next tick, not inside the event
        private void HandleShotLanded(ShotLanded shot)
        {
            if (_out && Vector3.Distance(shot.Point, _at) <= MooseRules.NearMissRange) _startled = true;
        }

        #region Its temper

        private void React(float dt, bool may, MooseLevel level)
        {
            if (_startled)
            {
                _startled = false;
                Scare();
            }
            if (_director.SasquatchDistance < float.MaxValue && Planar(_director.SasquatchPosition) <= ElkRules.SasquatchRange) Scare();

            Vector3 rider = _director.RiderPosition, way = _director.RiderVelocityNow;
            var sense = new MooseSense
            {
                DX = rider.x - _at.x,
                DZ = rider.z - _at.z,
                VX = way.x,
                VZ = way.z,
                May = may,
                Down = _director.RiderDown
            };
            MooseNews news = _mind.Sense(dt, sense, level, _ran);
            switch (news)
            {
                case MooseNews.Warned:
                    // Its nose was in the snow: the snort blows it off
                    Vector3 facing = Forward(_yaw);
                    _director.Puff(_at + facing * 2f + Vector3.up * 1.5f, facing * 1.6f, 5, 0.9f, 0.05f, _at.y);
                    Tell(WildlifeMoment.MooseWarned);
                    break;
                case MooseNews.Charged:
                    _heading = _yaw;
                    _probeLeft = 0f;
                    _kicks = 6;
                    Tell(WildlifeMoment.MooseCharged);
                    break;
                case MooseNews.Missed:
                    Dodged();
                    Bolt();
                    break;
                case MooseNews.GaveUp:
                    Bolt();
                    break;
            }

            MooseState state = _mind.State;
            if (state != MooseState.Warning && state != MooseState.Charging) return;
            HUDController hud = HUDController.Instance;
            if (hud == null) return;
            Vector3 heading = _director.RiderForward;
            MooseRules.Sides(_at.x - rider.x, _at.z - rider.z, heading.x, heading.z, out bool left, out bool right);
            hud.ShowHazard(left, right, MooseRules.HazardLabel, false);
        }

        // Frightened, by a throw or by worse: off it goes, whatever it was doing
        private void Scare()
        {
            bool charging = _mind.State == MooseState.Charging;
            if (!_mind.Leave()) return;
            if (charging) Dodged();     // a charge that was broken off is one that missed
            Bolt();
        }

        private void Leave()
        {
            if (_mind.Leave()) Bolt();
        }

        // The charge came to nothing: that pays, once, unless they did touch (or the rider lies there by themselves)
        private void Dodged()
        {
            if (_paid || _touched || _director.RiderDown || !_director.Playing) return;
            _paid = true;
            GameManager game = GameManager.Instance;
            if (game != null) game.AddBonusScore(MooseRules.DodgePoints, ScoreSource.MooseDodge);
            RideNews.Raise(new RideNote(RideNoteKind.MooseDodged, MooseRules.DodgeWord, MooseRules.DodgePoints));
        }

        // Which way to run, and tell of it
        private void Bolt()
        {
            Vector3 rider = _director.RiderPosition;
            _heading = MooseRules.LeaveYaw(rider.x - _at.x, rider.z - _at.z, _yaw);
            _avoid = _avoidLeft = 0f;
            _avoidSide = ElkRules.DeltaAngle(_heading, _yaw) >= 0f ? 1f : -1f;
            _probeLeft = 0f;
            _boxed = false;
            _leaving = 0f;
            _kicks = 5;
            _going = false;
            if (_pause <= 0f) Go();
        }

        // The hooves are heard as it sets off, not while it still stands over somebody
        private void Go()
        {
            _going = true;
            Tell(WildlifeMoment.MooseLeft);
        }

        /// <summary>It trod on something slippery: once round, and it has had enough. False when it is skidding already.</summary>
        internal bool Slip()
        {
            if (!_out || _director == null || _skid >= 0f) return false;
            _director.Puff(_at + Vector3.up * 0.2f, _body.Velocity * 0.5f + Vector3.up, 10, 2.2f, 0.08f, _at.y);
            Scare();
            _skid = 0f;
            _skidSide = (_key & 1) == 0 ? 1 : -1;
            return true;
        }

        #endregion

        #region Meeting the rider

        // Did the board come within its reach since the last frame? Both moved, so it is looked at from the moose
        private void Meet(Vector3 rider, bool may)
        {
            Vector3 facing = Forward(_yaw);
            Vector3 front = _at + facing * MooseRules.FrontAt, rear = _at + facing * MooseRules.RearAt;
            bool had = _hasLast;
            float air = rider.y - (_director.TryGetHeight(rider.x, rider.z, out float under) ? under : _at.y), airBefore = _lastAir;
            _lastAir = air;
            Vector3 before = _lastRider - _lastFront, beforeRear = _lastRider - _lastRear;
            _lastRider = rider;
            _lastFront = front;
            _lastRear = rear;
            _hasLast = true;

            MooseState state = _mind.State;
            if (!had || !may || _touched || state == MooseState.Leaving || state == MooseState.Gone) return;

            Vector3 now = rider - front, nowRear = rider - rear;
            if (!MooseRules.Touched(before.x, airBefore, before.z, now.x, air, now.z, MooseRules.FrontReach)
                && !MooseRules.Touched(beforeRear.x, airBefore, beforeRear.z, nowRear.x, air, nowRear.z, MooseRules.RearReach)) return;

            // However it goes, this was the one touch it had in it
            _touched = true;
            Vector3 way = Flat(_director.RiderVelocityNow), mine = Flat(_body.Velocity);
            Vector3 toRider = Flat(rider - _at).normalized;
            Vector3 point = Vector3.Lerp(_at + facing, rider, 0.6f) + Vector3.up;
            Vector3 push = way.normalized * 0.7f + toRider * 0.7f + mine * 0.1f;
            bool down = _director.RiderCrash != null && _director.RiderCrash.Knockdown(point, (way - mine).magnitude * 3.6f, push);
            if (down)
            {
                _director.Puff(point, push * 1.5f + Vector3.up, 12, 2.6f, 0.09f, _at.y);
                Tell(WildlifeMoment.MooseHit);
                _pause = HitPause;
            }
            if (state != MooseState.Charging || down) Leave();
        }

        #endregion

        #region What it does

        private void Browse(float dt, Vector3 rider)
        {
            _actionLeft -= dt;
            if (_actionLeft <= 0f) PickBrowsing(rider);

            float speed = 0f;
            _turnRate = 0f;
            if (_stepping)
            {
                TurnToward(_stepYaw, StepTurnRate, dt);
                speed = _distance > MooseRules.WanderFrom ? MooseRules.WanderSpeed : 0.6f;
            }
            _speed = Mathf.MoveTowards(_speed, speed, StepAccel * dt);
            _graze = Mathf.MoveTowards(_graze, _glancing ? 0.1f : _speed > 0.9f ? 0.45f : 1f, 1.2f * dt);
            _alert = Mathf.MoveTowards(_alert, 0f, dt);
            Look(_glancing ? _glance : 0f, 0f, dt);
        }

        // A few steps, a look round with a mouthful, or on with the browsing. While the rider is far off the steps lead
        // toward the line they are on, so that the two are not simply past each other every time
        private void PickBrowsing(Vector3 rider)
        {
            float roll = Noise();
            _stepping = _glancing = false;

            float fromHome = Mathf.Sqrt((_at.x - _homeX) * (_at.x - _homeX) + (_at.z - _homeZ) * (_at.z - _homeZ));
            if (_distance > MooseRules.WanderFrom && _distance < PoseRange * 1.5f)
            {
                Vector3 forward = _director.RiderForward;
                float ahead = (_at.x - rider.x) * forward.x + (_at.z - rider.z) * forward.z;
                float aside = _at.x - (rider.x + (forward.z > 0.3f ? forward.x / forward.z : 0f) * Mathf.Min(_at.z - rider.z, MooseSchedule.FollowLine));
                if (ahead > 0f && Mathf.Abs(aside) > MooseSchedule.StandMin + 2f && fromHome < MooseRules.Wander && WayFree(aside > 0f ? -90f : 90f))
                {
                    _stepping = true;
                    _stepYaw = (aside > 0f ? -90f : 90f) + (Noise() - 0.5f) * 30f;
                    _actionLeft = 1.5f + 1.5f * Noise();
                    return;
                }
            }

            if (roll < 0.3f)
            {
                _stepping = true;
                _actionLeft = 1f + Noise();
                _stepYaw = fromHome > 3f ? Mathf.Atan2(_homeX - _at.x, _homeZ - _at.z) * Mathf.Rad2Deg : _yaw + (Noise() - 0.5f) * 50f;
            }
            else if (roll < 0.6f)
            {
                _glancing = true;
                _actionLeft = 1.5f + 1.5f * Noise();
                _glance = (Noise() - 0.5f) * 1.4f;
            }
            else
            {
                _actionLeft = 2f + 3f * Noise();
            }
        }

        private void Watch(float dt, Vector3 rider)
        {
            _graze = Mathf.MoveTowards(_graze, 0f, BlendRate * dt);
            _alert = Mathf.MoveTowards(_alert, 0.75f, BlendRate * dt);

            // The neck turns so far; past that it shuffles round
            float off = LookAt(rider, dt);
            float speed = 0f;
            _turnRate = 0f;
            if (Mathf.Abs(off) > NeckReach)
            {
                TurnToward(Bearing(rider) - Mathf.Sign(off) * (NeckReach - 15f), WatchTurnRate, dt);
                speed = ShuffleSpeed;
            }
            _speed = Mathf.MoveTowards(_speed, speed, StepAccel * 2f * dt);
        }

        // Square on to the rider, where the stamping can be seen
        private void Face(float dt, Vector3 rider)
        {
            _graze = Mathf.MoveTowards(_graze, 0f, 5f * dt);
            _alert = Mathf.MoveTowards(_alert, 1f, 5f * dt);
            _speed = Mathf.MoveTowards(_speed, 0f, StepAccel * 4f * dt);
            LookAt(rider, dt);
            TurnToward(Bearing(rider), MooseRules.FaceRate, dt);
        }

        private void Charge(float dt, Vector3 rider, MooseLevel level)
        {
            _graze = 0f;
            _alert = Mathf.MoveTowards(_alert, 0f, 4f * dt);
            Look(0f, 0f, dt);

            Vector3 way = _director.RiderVelocityNow;
            _heading = MooseRules.AimYaw(rider.x - _at.x, rider.z - _at.z, way.x, way.z, level.ChargeSpeed, level.Lead);
            _probeLeft -= dt;
            if (_probeLeft <= 0f)
            {
                _probeLeft = ProbeEvery;
                if (!ProbeCharge())
                {
                    // A tree in the way: it pulls up short, and the rider is well out of it
                    Dodged();
                    _pause = HitPause;
                    Leave();
                    return;
                }
            }

            TurnToward(_heading + _avoid, level.TurnRate, dt);
            _speed = Mathf.MoveTowards(_speed, level.ChargeSpeed, MooseRules.ChargeAccel * dt);
        }

        // The way at the rider if nothing solid stands in it, else a little to one side; false when there is none
        private bool ProbeCharge()
        {
            float ahead = Mathf.Min(2.5f + 0.3f * _speed, Mathf.Max(1.5f, _distance - 1f));
            Vector3 chest = _at + Vector3.up * 1.3f;
            for (int i = 0; i < ChargeTurns.Length; i++)
            {
                Vector3 way = Forward(_heading + ChargeTurns[i]);
                Vector3 to = _at + way * ahead;
                if (!_director.IsFreeSnow(to.x, to.z)) continue;
                if (_director.TryGetHeight(to.x, to.z, out float height)) to.y = height;
                if (_director.IsSolidBetween(chest, to + Vector3.up * 1.3f, 0.7f)) continue;
                _avoid = ChargeTurns[i];
                return true;
            }
            _avoid = 0f;
            return false;
        }

        private void RunOff(float dt)
        {
            _graze = Mathf.MoveTowards(_graze, 0f, 4f * dt);
            if (_pause > 0f)
            {
                _pause -= dt;
                _turnRate = 0f;
                _speed = Mathf.MoveTowards(_speed, 1f, StopAccel * dt);
                return;
            }
            if (!_going) Go();

            _leaving += dt;
            _alert = Mathf.MoveTowards(_alert, _leaving < MooseRules.LeaveSeconds ? 0.35f : 0f, dt);
            _probeLeft -= dt;
            if (_probeLeft <= 0f)
            {
                _probeLeft = ProbeEvery;
                Probe();
            }
            if (_avoidLeft > 0f) _avoidLeft -= dt;
            else _avoid = 0f;

            TurnToward(_heading + _avoid, LeaveTurnRate, dt);
            float top = _leaving < MooseRules.LeaveSeconds ? MooseRules.LeaveSpeed : TrotOff;
            _speed = Mathf.MoveTowards(_speed, _boxed ? top * BoxedInSpeed : top, LeaveAccel * dt);
            Look(0f, 0f, dt);
        }

        private void Probe()
        {
            for (int i = 0; i < LeaveTurns.Length; i++)
            {
                float offset = LeaveTurns[i] * _avoidSide;
                if (!IsWayClear(_heading + offset, 3f + 0.5f * Mathf.Max(_speed, 4f))) continue;
                _avoid = offset;
                _avoidLeft = offset != 0f ? AvoidHold : 0f;
                _boxed = false;
                return;
            }
            _boxed = true;
            _avoidSide = -_avoidSide;
        }

        private bool WayFree(float yaw) => IsWayClear(yaw, 4f);

        private bool IsWayClear(float yaw, float ahead)
        {
            Vector3 way = Forward(yaw);
            for (int step = 1; step <= 2; step++)
            {
                float x = _at.x + way.x * ahead * 0.5f * step, z = _at.z + way.z * ahead * 0.5f * step;
                if (!_director.IsFreeSnow(x, z)) return false;
                if (!_director.TryGetGround(x, z, out float height, out Vector3 normal) || normal.y < MinNormalY) return false;
                if (!_director.IsClear(new Vector3(x, height, z), ProbeRadius)) return false;
            }
            return true;
        }

        // Head round to the rider; how far off the way it faces they are, degrees
        private float LookAt(Vector3 rider, float dt)
        {
            float off = Mathf.DeltaAngle(_yaw, Bearing(rider));
            float dy = rider.y + 1.2f - (_at.y + 2f);
            Look(off * Mathf.Deg2Rad, -Mathf.Atan2(dy, Mathf.Max(_distance, 0.1f)), dt);
            return off;
        }

        private void Look(float yaw, float pitch, float dt)
        {
            float blend = 1f - Mathf.Exp(-5f * dt);
            _lookYaw = Mathf.Lerp(_lookYaw, Mathf.Clamp(yaw, -1.6f, 1.6f), blend);
            _lookPitch = Mathf.Lerp(_lookPitch, Mathf.Clamp(pitch, -0.7f, 0.7f), blend);
        }

        private void TurnToward(float yaw, float rate, float dt)
        {
            float step = Mathf.Clamp(Mathf.DeltaAngle(_yaw, yaw), -rate * dt, rate * dt);
            _yaw = ElkRules.Wrap180(_yaw + step);
            _turnRate = dt > 0f ? step * Mathf.Deg2Rad / dt : 0f;
        }

        #endregion

        #region Moving and posing

        private void Move(float dt)
        {
            Vector3 way = Forward(_yaw);
            _ran = _speed * dt;
            _at.x += way.x * _ran;
            _at.z += way.z * _ran;

            if (_director.TryGetGround(_at.x, _at.z, out float height, out Vector3 normal))
            {
                if (_distance < ContactRange && _director.TryGetSnow(_at.x, _at.z, height, out float snow)) height = snow;
                _at.y = height;
                _normal = Vector3.Slerp(_normal, normal, 1f - Mathf.Exp(-NormalRate * dt));
                _unloaded = 0f;
            }
            else
            {
                _unloaded += dt;
            }

            if (_skid >= 0f)
            {
                _skid += dt;
                if (_skid >= SlipRules.AnimalSeconds) _skid = -1f;
            }
            PlaceBody();
            _body.Velocity = way * _speed;
        }

        private void PlaceBody()
        {
            Vector3 forward = Forward(_yaw), along = forward;
            if (_normal.y > 0.2f)
            {
                along.y = -(_normal.x * forward.x + _normal.z * forward.z) / _normal.y;
                along.Normalize();
            }
            Quaternion facing = Quaternion.LookRotation(along, Vector3.Cross(along, new Vector3(forward.z, 0f, -forward.x)));
            if (_skid >= 0f) facing *= Quaternion.Euler(0f, SlipRules.Skid(_skid, SlipRules.AnimalSeconds, 1, _skidSide), 0f);
            transform.position = _at;
            _body.transform.SetPositionAndRotation(_at, facing);
        }

        private void Pose(float dt)
        {
            if (_distance >= ContactRange && !(_body.IsVisible && _distance < PoseRange)) return;

            _body.Animate(dt, Motion());
            int falls = _body.FootfallCount;
            if (falls <= 0) return;

            CritterSize size = _body.Size;
            MooseState state = _mind.State;
            float strength = state == MooseState.Warning ? 0.9f : Mathf.Lerp(0.55f, 0.95f, Mathf.Clamp01(_speed / 8f));
            for (int i = 0; i < falls; i++)
            {
                Vector3 at = _body.FootfallPosition(i);
                _director.Print(at, _body.FootfallYaw(i), size.PrintLength, size.PrintWidth, strength, PrintLife);

                if (state == MooseState.Warning)
                {
                    _director.Puff(at + Vector3.up * 0.05f, Vector3.up * 1.2f, 6, 1.7f, 0.08f, at.y);
                }
                else if (_kicks > 0 && _speed > 3f)
                {
                    _kicks--;
                    _director.Puff(at + Vector3.up * 0.05f, -Forward(_yaw) * 2.5f + Vector3.up * 1.3f, 5, 2f, 0.08f, at.y);
                }
            }
        }

        private CritterMotion Motion()
        {
            MooseState state = _mind.State;
            bool warning = state == MooseState.Warning, charging = state == MooseState.Charging;
            return new CritterMotion
            {
                Speed = _speed,
                TurnRate = _turnRate,
                LookYaw = _lookYaw,
                LookPitch = _lookPitch,
                Graze = _graze,
                Alert = _alert,
                EarsBack = warning || charging || _pause > 0f ? 1f : 0f,
                Threat = charging ? 1f : warning ? 0.25f * _mind.Temper : 0f,
                Stamp = warning ? 1f : 0f,
                Stumble = _skid >= 0f ? SlipRules.Stagger(_skid, SlipRules.AnimalSeconds) : 0f
            };
        }

        #endregion

        #region Leaving

        private bool IsDone(Vector3 rider)
        {
            if (_distance > WildlifeRules.DespawnDistance || _unloaded > GiveUpAfter) return true;

            if (_mind.State == MooseState.Leaving)
            {
                bool tired = _leaving > MooseRules.LeaveSeconds;
                if (tired && _distance > FarOff) return true;
                bool gone = _leaving > HideAfterRun || WildlifeRange.SnowLeft(CourseOrigin.CourseZ(_at.z)) < EndMargin;
                return gone && Unseen();
            }

            // Standing: once the rider is by and nobody looks back at it
            Vector3 forward = _director.RiderForward;
            float ahead = (_at.x - rider.x) * forward.x + (_at.z - rider.z) * forward.z;
            return ahead < -BehindMargin && _distance > MooseRules.CalmRange && Unseen();
        }

        private bool Unseen()
        {
            return !_body.IsVisible && _director.OutOfSight(_at, _body.Size.Height);
        }

        #endregion

        private void Tell(WildlifeMoment moment)
        {
            _director.Tell(new WildlifeNews(moment, _at + Vector3.up * 1.5f, _body.transform));
        }

        private float Planar(Vector3 point)
        {
            float dx = _at.x - point.x, dz = _at.z - point.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private float Bearing(Vector3 point) => Mathf.Atan2(point.x - _at.x, point.z - _at.z) * Mathf.Rad2Deg;

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Vector3 Forward(float yaw)
        {
            float radians = yaw * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }

        // Its own little dice for how it browses (looks only): 0..1
        private float Noise()
        {
            uint x = _noise;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _noise = x;
            return (x & 0xFFFFFF) / 16777216f;
        }
    }
}
