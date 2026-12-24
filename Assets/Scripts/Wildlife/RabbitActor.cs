using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Toys;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// What the rabbits of one meeting share: how many they are, which side the last one shot off
    /// to (the next takes the other), and what has been told of them already (each thing once,
    /// however many rabbits there are).
    /// </summary>
    internal sealed class RabbitGroup
    {
        public int Count;
        public int TakenSide;
        public int Told;

        public void Reset()
        {
            Count = 0;
            TakenSide = 0;
            Told = 0;
        }
    }

    /// <summary>
    /// One little grey rabbit on the slope, pooled and run by RabbitSpecies. It sits by the
    /// rider's line, sits up when it hears the board, dashes out in front, swings from side to
    /// side a few metres ahead at the rider's own pace, then shoots off to one side and dives
    /// into the snow, leaving a hole. Its brain (RabbitBrain) decides and says how it moves; this
    /// puts it on the snow, looks for what is in its way, poses its body (RabbitBody, with the
    /// trigger that throws hit), leaves its prints and tells the rest of the game (WildlifeEvents).
    /// It touches nothing: the rider rides through it, it pays no points and costs none. A throw
    /// that hits it or lands close only makes it jump and go.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RabbitActor : MonoBehaviour, IShotTarget
    {
        /// <summary>This close to the rider it stands on the snow as it is drawn and leaves prints; its shadow is drawn a little closer.</summary>
        private const float ContactRange = 45f;
        private const float ShadowRange = 25f;
        private const float KickRange = 30f;

        /// <summary>On snow that is not loaded it is hidden after a moment and given up after a while.</summary>
        private const float HideAfter = 0.3f;
        private const float GiveUpAfter = 4f;

        /// <summary>The rider has gone by once it is this far behind.</summary>
        private const float BehindMargin = 8f;

        /// <summary>How often it looks: ahead for something solid, to the sides for room, and whether it is seen.</summary>
        private const float AheadInterval = 0.1f;
        private const float SidesInterval = 0.2f;
        private const float SightInterval = 0.25f;

        private const float ProbeRadius = 0.4f;
        private const float ProbeHeight = 0.8f;

        /// <summary>Where the snow drops away it falls after it, but is never left hanging higher than this.</summary>
        private const float Gravity = 22f;
        private const float MostAir = 0.8f;

        /// <summary>How quickly it turns to the way it goes, radians a second.</summary>
        private const float TurnSpeed = 16f;

        /// <summary>This far through its dive its nose is in the snow: the puff and the hole.</summary>
        private const float NoseIn = 0.55f;

        private WildlifeDirector _director;
        private RabbitBody _body;
        private RabbitGroup _group;
        private readonly RabbitBrain _brain = new RabbitBrain();
        private RabbitMotion _motion;

        private bool _active;
        private bool _unseen;
        private float _unloadedFor;
        private bool _nearest;

        private float _x;
        private float _z;
        private float _y;
        private float _placedY;
        private float _vy;
        private bool _airborne;
        private Vector3 _normal = Vector3.up;
        private float _heading;
        private float _skid = -1f;      // seconds since it slipped, below 0 for not at all
        private float _turnRate;
        private float _riderDistance = float.MaxValue;
        private bool _wentIn;

        private float _aheadTimer;
        private float _sidesTimer;
        private float _sightTimer;
        private bool _blocked;
        private bool _leftBlocked;
        private bool _rightBlocked;
        private bool _snowEnds;
        private bool _nobodyLooks;

        #region For scripted use, the capture and tests

        /// <summary>What it is doing now (Gone when it is not on the slope).</summary>
        public RabbitState State => _brain.State;

        /// <summary>How far ahead of the rider it is along the rider's line, and how far to its right, metres.</summary>
        public float Ahead => _brain.Ahead;
        public float Aside => _brain.Aside;

        /// <summary>The side it shot off to: -1 left, 1 right, 0 not yet.</summary>
        public int BoltSide => _brain.BoltSide;

        /// <summary>Its body (the pose, the trigger that throws hit, its velocity for the aim).</summary>
        public RabbitBody Body => _body;

        /// <summary>For scripted use and tests: scare it off to the side now. Nothing happens if it is already going.</summary>
        public void Bolt()
        {
            if (!_active || _director == null) return;
            if (_brain.Bolt(_group != null ? _group.TakenSide : 0) != RabbitSignal.None) WentAside();
        }

        /// <summary>Something slippery under its feet: it skids round once and shoots off. False while it is skidding already, or diving into its hole.</summary>
        internal bool Slip()
        {
            if (!_active || _unseen || _director == null || _skid >= 0f || _brain.State >= RabbitState.Diving) return false;
            _skid = 0f;
            Bolt();
            return true;
        }

        #endregion

        /// <summary>On the slope (not waiting in the pool).</summary>
        internal bool IsActive => _active;

        /// <summary>When it came out, to recycle the oldest first.</summary>
        internal int Order { get; private set; }

        internal void Build(WildlifeDirector director, RabbitBody body)
        {
            _director = director;
            _body = body;
        }

        /// <summary>
        /// Out onto the slope at at (on the snow), sitting, facing facingYaw degrees about +Y from
        /// +Z. index is its place in its group, delay and groupDelay when it goes after the
        /// group's cue (see RabbitBrain.Start), leadSeconds how long it runs ahead.
        /// </summary>
        internal void Activate(Vector3 at, float facingYaw, uint seed, RabbitGroup group, int index, float delay,
            float groupDelay, float leadSeconds, int order)
        {
            Order = order;
            _group = group;
            _nearest = index == 0;
            _active = true;
            _unseen = false;
            _unloadedFor = 0f;
            _wentIn = false;

            _x = at.x;
            _z = at.z;
            _y = at.y;
            _placedY = at.y;
            _vy = 0f;
            _airborne = false;
            _normal = Vector3.up;
            if (_director.TryGetGround(_x, _z, out _, out Vector3 normal)) _normal = normal;
            _heading = FoxRules.DeltaAngle(0f, facingYaw * Mathf.Deg2Rad);
            _turnRate = 0f;
            _riderDistance = float.MaxValue;

            // The rabbits of a group look at different moments
            _aheadTimer = 0.03f * (order % 3);
            _sidesTimer = 0.06f * (order % 3);
            _sightTimer = SightInterval;
            _blocked = _leftBlocked = _rightBlocked = _snowEnds = _nobodyLooks = false;

            _brain.Start(seed, index, delay, groupDelay, leadSeconds);
            transform.SetPositionAndRotation(at, Rotation());

            _motion = default;
            _body.Velocity = Vector3.zero;
            _body.Pose.Snap();
            _body.gameObject.SetActive(true);
            gameObject.SetActive(true);
            _body.Animate(0f, _motion);
        }

        /// <summary>Off the slope, back to the pool.</summary>
        internal void Deactivate()
        {
            _active = false;
            _skid = -1f;
            _brain.Leave();
            if (_body != null) _body.Velocity = Vector3.zero;
            gameObject.SetActive(false);
        }

        /// <summary>The world moved by delta (CourseOrigin): the rabbit goes with it.</summary>
        internal void Shift(Vector3 delta)
        {
            _z += delta.z;
            _y += delta.y;
            _placedY += delta.y;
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

        /// <summary>One frame: look, think, run, pose, leave. coasting: the run is over, and there is nobody to run ahead of.</summary>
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
            float dx = _x - rider.x;
            float dz = _z - rider.z;
            _riderDistance = Mathf.Sqrt(dx * dx + dz * dz);

            // The snow under it: while that chunk is not loaded it waits, then hides, then gives up
            if (!Ground(_x, _z, out float ground, out Vector3 normal))
            {
                _unloadedFor += dt;
                if (_unloadedFor > HideAfter) SetUnseen(true);
                if (_unloadedFor > GiveUpAfter) Deactivate();
                return;
            }
            _unloadedFor = 0f;
            if (_unseen) SetUnseen(false);

            LookAround(dt);
            if (!Think(dt, dx, dz, coasting)) return;

            float vx = _brain.VelocityX;
            float vz = _brain.VelocityZ;
            float speed = _brain.Speed;
            if (speed > 0.01f)
            {
                float nx = _x + vx * dt;
                float nz = _z + vz * dt;

                // The next stretch of snow is still loading: it waits at the edge
                if (Ground(nx, nz, out float nextGround, out Vector3 nextNormal))
                {
                    _x = nx;
                    _z = nz;
                    ground = nextGround;
                    normal = nextNormal;
                }
            }

            Turn(dt, vx, vz, speed);
            if (_skid >= 0f && (_skid += dt) >= SlipRules.AnimalSeconds) _skid = -1f;
            Settle(dt, ground, normal, speed);
            Dress(dt, rider, speed);
            if (_brain.State <= RabbitState.Alert) CheckLeave(rider);
        }

        // Something solid on the way it runs, room to either side, whether the snow goes on, whether anybody sees it
        private void LookAround(float dt)
        {
            _sightTimer -= dt;
            if (_sightTimer <= 0f)
            {
                _sightTimer = SightInterval;
                _nobodyLooks = _director.OutOfSight(new Vector3(_x, _y, _z), RabbitRig.Height);
            }

            RabbitState state = _brain.State;
            if (state != RabbitState.Leading && state != RabbitState.Bolting)
            {
                _blocked = _leftBlocked = _rightBlocked = _snowEnds = false;
                return;
            }

            float speed = _brain.Speed;
            if (speed < 1f) return;
            float fx = _brain.VelocityX / speed;
            float fz = _brain.VelocityZ / speed;
            float look = RabbitRules.LookAhead(speed);

            _aheadTimer -= dt;
            if (_aheadTimer <= 0f)
            {
                _aheadTimer = AheadInterval;
                _blocked = SolidOnTheWay(fx, fz, look);
            }

            _sidesTimer -= dt;
            if (_sidesTimer > 0f) return;
            _sidesTimer = SidesInterval;

            // Half ahead, half aside: where a dodge or the dash to the side would take it
            const float slant = 0.7071f;
            _leftBlocked = SolidOnTheWay((fx - fz) * slant, (fz + fx) * slant, look);
            _rightBlocked = SolidOnTheWay((fx + fz) * slant, (fz - fx) * slant, look);

            float on = RabbitRules.SnowAhead(speed);
            _snowEnds = !_director.IsFreeSnow(_x + fx * on, _z + fz * on);
        }

        private bool SolidOnTheWay(float fx, float fz, float distance)
        {
            float x = _x + fx * distance;
            float z = _z + fz * distance;
            if (!_director.TryGetHeight(x, z, out float height)) height = _y;
            return _director.IsSolidBetween(new Vector3(_x, _y + ProbeHeight, _z), new Vector3(x, height + ProbeHeight, z), ProbeRadius);
        }

        // What it senses, what its brain makes of it, and what follows. False: it has gone
        private bool Think(float dt, float dx, float dz, bool coasting)
        {
            Vector3 velocity = _director.RiderVelocityNow;
            var senses = new RabbitSenses
            {
                OffsetX = dx,
                OffsetZ = dz,
                RiderX = velocity.x,
                RiderZ = velocity.z,
                RiderDown = coasting || _director.RiderDown,
                RiderHeld = _director.RiderHeld,
                RiderAir = _director.RiderAirTime,
                SasquatchDistance = float.MaxValue,
                Blocked = _blocked,
                LeftBlocked = _leftBlocked,
                RightBlocked = _rightBlocked,
                SnowEnds = _snowEnds,
                Unseen = _nobodyLooks,
                TakenSide = _group != null ? _group.TakenSide : 0
            };
            if (_director.SasquatchActive)
            {
                Vector3 beast = _director.SasquatchPosition;
                float bx = beast.x - _x;
                float bz = beast.z - _z;
                senses.SasquatchDistance = Mathf.Sqrt(bx * bx + bz * bz);
            }

            RabbitSignal signal = _brain.Step(dt, senses);
            if ((signal & RabbitSignal.Alerted) != 0) Tell(WildlifeMoment.RabbitAlerted);
            if ((signal & RabbitSignal.Dashed) != 0)
            {
                Tell(WildlifeMoment.RabbitBolted);
                Kick(5, 1.8f);
            }
            if ((signal & RabbitSignal.Bolted) != 0) WentAside();
            if ((signal & RabbitSignal.Left) == 0) return true;

            Deactivate();
            return false;
        }

        // Off to one side it goes: the next of its group takes the other
        private void WentAside()
        {
            if (_group != null) _group.TakenSide = _brain.BoltSide;

            // One that never ran ahead dashes now
            Tell(WildlifeMoment.RabbitBolted);
            Kick(5, 1.8f);
        }

        private void Turn(float dt, float vx, float vz, float speed)
        {
            _turnRate = 0f;
            if (speed < 0.5f) return;

            float to = FoxRules.DeltaAngle(_heading, Mathf.Atan2(vx, vz));
            float step = Mathf.Clamp(to, -TurnSpeed * dt, TurnSpeed * dt);
            _heading = FoxRules.DeltaAngle(0f, _heading + step);
            _turnRate = step / dt;
        }

        // Onto the snow, or after it through the air where it drops away, tilted with the slope
        private void Settle(float dt, float ground, Vector3 normal, float speed)
        {
            float fall = _y + _vy * dt - 0.5f * Gravity * dt * dt;
            if (speed > 4f && fall > ground + 0.05f)
            {
                _airborne = true;
                _y = Mathf.Min(fall, ground + MostAir);
                _vy -= Gravity * dt;
            }
            else
            {
                _airborne = false;
                _vy = speed > 0.5f ? Mathf.Clamp((ground - _y) / dt, -40f, 12f) : 0f;
                _y = ground;
            }

            _normal = Vector3.Slerp(_normal, normal, 1f - Mathf.Exp(-10f * dt));
            transform.SetPositionAndRotation(new Vector3(_x, _y, _z), Rotation());
        }

        // The body: how it moves (for the aim), its pose, and the prints and snow its feet leave
        private void Dress(float dt, Vector3 rider, float speed)
        {
            RabbitBody body = _body;
            body.Velocity = new Vector3(_brain.VelocityX, _vy, _brain.VelocityZ);
            body.SetShadows(_riderDistance < ShadowRange);

            RabbitState state = _brain.State;
            bool alert = state == RabbitState.Alert;
            _motion.Speed = speed;
            _motion.Lean = Mathf.Clamp(_turnRate * speed / 40f, -1f, 1f);
            _motion.Alert = alert ? 1f : 0f;
            _motion.LookYaw = alert ? FoxRules.DeltaAngle(_heading, Mathf.Atan2(rider.x - _x, rider.z - _z)) : 0f;
            _motion.Dive = _brain.Dive;
            _motion.Airborne = _airborne;
            body.Animate(dt, _motion);

            RabbitPose pose = body.Pose;
            if (pose.HopStarted && _brain.RollBinky()) pose.Binky((Order & 1) == 0 ? 1f : -1f);

            if (state == RabbitState.Diving && !_wentIn && _brain.Dive >= NoseIn) GoIn();
            if (_riderDistance > ContactRange) return;

            Transform root = transform;
            for (int i = 0; i < pose.FootfallCount; i++)
            {
                Vector3 at = root.TransformPoint(new Vector3(pose.Footfall(i).X, 0f, pose.Footfall(i).Z));
                bool hind = pose.IsHind(i);
                _director.Print(at, _heading, hind ? RabbitRig.HindPrintLength : RabbitRig.ForePrintLength,
                    hind ? RabbitRig.HindPrintWidth : RabbitRig.ForePrintWidth, 0.85f, RabbitRules.TrackLife);

                // The first of a group kicks up a little snow as its hind feet push off
                if (hind && i == 0 && _nearest && _riderDistance < KickRange) Kick(2, 1.2f);
            }
        }

        // Nose first into the snow: a puff, and the hole it went down
        private void GoIn()
        {
            _wentIn = true;
            var at = new Vector3(_x, _y, _z);
            _director.Puff(at + Vector3.up * 0.1f, Vector3.up * 1.5f, 10, 2.5f, 0.07f, _y);
            _director.Bed(at, _heading, RabbitRules.HoleLength, RabbitRules.HoleWidth, 1f, RabbitRules.TrackLife);
            Tell(WildlifeMoment.RabbitVanished);
        }

        private void Kick(int bits, float speed)
        {
            var back = new Vector3(-Mathf.Sin(_heading), 0f, -Mathf.Cos(_heading));
            _director.Puff(new Vector3(_x, _y + 0.08f, _z) + back * 0.25f, back * 0.8f + Vector3.up * 0.9f, bits, speed, 0.05f, _y);
        }

        // Still sitting: the rider has gone by, or is nowhere near
        private void CheckLeave(Vector3 rider)
        {
            if (_riderDistance > WildlifeRules.DespawnDistance)
            {
                Deactivate();
                return;
            }

            Vector3 forward = _director.RiderForward;
            float along = (_x - rider.x) * forward.x + (_z - rider.z) * forward.z;
            if (along < -BehindMargin && _nobodyLooks) Deactivate();
        }

        #endregion

        #region Ground

        // The snow at (x, z): close to the rider as it is drawn, else smooth; false where it is not loaded
        private bool Ground(float x, float z, out float height, out Vector3 normal)
        {
            if (_director.Terrain == null)
            {
                // No mountain (a bare scene): it stays at the height it was put at
                height = _placedY;
                normal = Vector3.up;
                return true;
            }

            if (!_director.TryGetGround(x, z, out height, out normal)) return false;
            if (_riderDistance < ContactRange && _director.TryGetSnow(x, z, height, out float snow)) height = snow;
            return true;
        }

        private Quaternion Rotation()
        {
            return Quaternion.FromToRotation(Vector3.up, _normal) * Quaternion.Euler(0f, _heading * Mathf.Rad2Deg + SlipRules.Skid(_skid, SlipRules.AnimalSeconds, 1, Order % 2 * 2 - 1), 0f);
        }

        // On snow that is not loaded the body is put away until the snow is there again
        private void SetUnseen(bool unseen)
        {
            if (_unseen == unseen) return;
            _unseen = unseen;
            _body.gameObject.SetActive(!unseen);
            if (!unseen) _body.Pose.Snap();
        }

        #endregion

        #region Shots and news

        /// <summary>Hit by a snowball or a pellet: a puff of snow, a great twisting jump, and it is off. No points, no harm.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!_active || _director == null || _brain.State >= RabbitState.Diving) return false;

            // The thrower leaves a target that reacts to show its own hit
            _director.Puff(shot.Point, shot.Direction * 1.2f + Vector3.up, 8, 2f, 0.06f, _y);
            _body.Pose.Leap(shot.Direction.x >= 0f ? 1f : -1f);
            Bolt();
            return true;
        }

        // A throw landed somewhere: close by, off it goes
        private void HandleShotLanded(ShotLanded shot)
        {
            if (!_active || _director == null || !_director.Playing) return;

            Vector3 point = shot.Point;
            if (RabbitRules.IsNearMiss(point.x - _x, point.y - _y, point.z - _z)) Bolt();
        }

        // Each moment is told once a meeting, by whichever rabbit is first
        private void Tell(WildlifeMoment moment)
        {
            int bit = 1 << (int)moment;
            if (_group != null)
            {
                if ((_group.Told & bit) != 0) return;
                _group.Told |= bit;
            }

            Transform root = transform;
            _director.Tell(new WildlifeNews(moment, root.position, root, _group != null ? _group.Count : 1));
        }

        #endregion
    }
}
