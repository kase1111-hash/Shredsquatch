using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Toys;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// One snow fox on the slope, pooled and run by FoxSpecies. It stands or trots across the
    /// slope sniffing the snow; when the rider comes within FoxRules.AlertRange it stops, faces
    /// the rider with its ears up, then lies down and curls up while its coat takes on the
    /// slope's own snow and its body settles a few centimetres in (its dark eyes and nose and its
    /// shadow stay), and it lies still while the rider goes by. Ride too close, hit it with a
    /// throw or land one beside it and it springs up and runs off in a zig-zag, leaving prints,
    /// until nobody sees it. Its brain (FoxBrain) decides; this moves it over the snow, poses its
    /// body (CritterBody, which carries the trigger that throws hit) and tells the rest of the
    /// game what it did (WildlifeEvents). It never pays points and never touches the rider.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SnowFox : MonoBehaviour, IShotTarget
    {
        /// <summary>Within this distance of the rider it stands on the snow as it is drawn, not the smooth height.</summary>
        private const float ContactRange = 45f;

        /// <summary>Posed every frame this close to the rider; further off only while a camera sees it, within SeenPoseRange.</summary>
        private const float PoseRange = 45f;
        private const float SeenPoseRange = 220f;

        /// <summary>It turns its head to the rider within this distance while it stares.</summary>
        private const float LookRange = 80f;

        /// <summary>Prints are left only this close to the rider, where somebody could see them.</summary>
        private const float PrintRange = 150f;

        /// <summary>On snow that is not loaded it is hidden after a moment and given up after a while.</summary>
        private const float HideAfter = 0.3f;
        private const float GiveUpAfter = 4f;

        /// <summary>The rider has gone by once it is this far behind the rider.</summary>
        private const float BehindMargin = 8f;

        /// <summary>Whether to leave, and whether the way ahead is clear, is looked at a few times a second.</summary>
        private const float SightInterval = 0.25f;
        private const float ClearInterval = 0.2f;

        /// <summary>The probe for trees and rocks ahead: this far ahead, this big.</summary>
        private const float LookAhead = 2.5f;
        private const float ProbeRadius = 0.45f;

        /// <summary>While the rider is this close a running fox keeps running from it; further off it holds its line.</summary>
        private const float ChaseRange = 40f;

        private const float Gravity = 20f;

        /// <summary>A fox keeping still eases onto a snow height this close at this rate (metres, metres a second).</summary>
        private const float SettleStep = 0.25f;
        private const float SettleRate = 0.5f;

        /// <summary>Springing up out of the curl, metres a second upward.</summary>
        private const float HopSpeed = 2.4f;
        private const float MaxAirSeconds = 3f;

        /// <summary>Prints and the bed it lay in last this long, seconds.</summary>
        private const float TrackLife = 40f;

        /// <summary>The hollow a curled fox leaves in the snow, a little bigger than the curl.</summary>
        private const float BedLength = 0.85f;
        private const float BedWidth = 0.65f;

        private WildlifeDirector _director;
        private CritterBody _body;
        private readonly FoxBrain _brain = new FoxBrain();
        private CritterMotion _motion;

        private bool _active;
        private bool _unseen;
        private bool _needsPose;
        private float _unloadedFor;

        // Where it is. _y is the snow under it (or where it is in the air); the curled body sinks below it.
        private float _x;
        private float _z;
        private float _y;
        private float _vy;
        private bool _airborne;
        private float _airTime;
        private float _placedY;
        private Vector3 _normal = Vector3.up;

        // The snow last looked up: a fox that has not moved keeps it
        private bool _hasGround;
        private float _groundX;
        private float _groundZ;
        private bool _groundExact;
        private float _groundY;
        private Vector3 _groundNormal = Vector3.up;

        private float _heading;
        private float _skid = -1f;      // seconds since it slipped, below 0 for not at all
        private float _speed;
        private float _turnRate;
        private float _wanderHeading;
        private float _fleeHeading;
        private float _avoidTurn;
        private int _leg;
        private float _legTimer;
        private float _clearTimer;
        private float _sightTimer;
        private float _riderDistance = float.MaxValue;
        private float _shownCamouflage = -1f;

        #region For scripted use, the capture and tests

        /// <summary>What it is doing now (Gone when it is not on the slope).</summary>
        public FoxState State => _brain.State;

        /// <summary>How far its coat has taken on the snow: 0 its own white, 1 the slope's.</summary>
        public float Camouflage => _brain.Camouflage;

        /// <summary>Its body (the pose, the trigger that throws hit, its velocity for the aim).</summary>
        public CritterBody Body => _body;

        /// <summary>
        /// For scripted use and tests: break cover now and run from threat (a point in the world),
        /// as a hit or a near miss does. Nothing happens if it is already running or gone.
        /// </summary>
        public void Bolt(Vector3 threat)
        {
            if (!_active || _director == null) return;
            if (_brain.Bolt() == FoxSignal.None) return;

            BeginRun(threat, ThreatVelocity(threat));
        }

        /// <summary>
        /// Something slippery under its paws: it skids round once and dashes off (it runs on when it was running). False
        /// while it is skidding already.
        /// </summary>
        internal bool Slip()
        {
            if (!_active || _unseen || _director == null || _skid >= 0f) return false;
            _skid = 0f;
            Bolt(transform.position + new Vector3(Mathf.Sin(_heading), 0f, Mathf.Cos(_heading)) * 2f);
            return true;
        }

        #endregion

        /// <summary>On the slope (not waiting in the pool).</summary>
        internal bool IsActive => _active;

        /// <summary>When it came out, to recycle the oldest fox first.</summary>
        internal int Order { get; private set; }

        internal void Build(WildlifeDirector director, CritterBody body)
        {
            _director = director;
            _body = body;
        }

        /// <summary>
        /// Out onto the slope at at (on the snow), facing facingYaw degrees about +Y from +Z.
        /// seed picks its own small choices; a fox that wanders stands and trots by turns.
        /// </summary>
        internal void Activate(Vector3 at, float facingYaw, uint seed, bool wanders, int order)
        {
            Order = order;
            _active = true;
            _unseen = false;
            _needsPose = true;
            _unloadedFor = 0f;

            _x = at.x;
            _z = at.z;
            _y = at.y;
            _placedY = at.y;
            _vy = 0f;
            _airborne = false;
            _airTime = 0f;
            _hasGround = false;
            _normal = Vector3.up;
            if (_director != null && _director.TryGetGround(_x, _z, out _, out Vector3 normal)) _normal = normal;

            _heading = FoxRules.DeltaAngle(0f, facingYaw * Mathf.Deg2Rad);
            _speed = 0f;
            _turnRate = 0f;
            _fleeHeading = _heading;
            _avoidTurn = 0f;
            _leg = 0;
            _legTimer = 0f;
            _clearTimer = 0f;
            _sightTimer = SightInterval;
            _riderDistance = float.MaxValue;

            _brain.Start(seed, wanders);

            // A fox that comes out trotting keeps on the way it faces
            _wanderHeading = _brain.State == FoxState.Trotting ? _heading : _brain.WanderHeading;

            transform.SetPositionAndRotation(at, Rotation());
            if (_body != null && !_body.gameObject.activeSelf) _body.gameObject.SetActive(true);
            gameObject.SetActive(true);

            if (_body != null)
            {
                _body.Velocity = Vector3.zero;
                _body.SetCamouflage(0f);
                _body.SnapPose();
            }
            _shownCamouflage = 0f;
        }

        /// <summary>Off the slope, back to the pool.</summary>
        internal void Deactivate()
        {
            _active = false;
            _skid = -1f;
            _brain.Leave();
            _speed = 0f;
            if (_body != null) _body.Velocity = Vector3.zero;
            gameObject.SetActive(false);
        }

        /// <summary>The world moved by delta (CourseOrigin): the fox, and the snow it last looked up, go with it.</summary>
        internal void Shift(Vector3 delta)
        {
            _z += delta.z;
            _y += delta.y;
            _placedY += delta.y;
            _groundZ += delta.z;
            _groundY += delta.y;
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

        /// <summary>
        /// One frame: see, think, move, pose, leave. coasting: the run is over and it only carries
        /// on with what it was doing (nothing new startles it).
        /// </summary>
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
            float rdx = rider.x - _x;
            float rdz = rider.z - _z;
            _riderDistance = Mathf.Sqrt(rdx * rdx + rdz * rdz);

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

            Think(dt, coasting, rider);
            Steer(dt, rider);

            if (_speed > 0f)
            {
                float nx = _x + Mathf.Sin(_heading) * _speed * dt;
                float nz = _z + Mathf.Cos(_heading) * _speed * dt;
                if (Ground(nx, nz, out float nextGround, out Vector3 nextNormal))
                {
                    _x = nx;
                    _z = nz;
                    ground = nextGround;
                    normal = nextNormal;
                }
                else
                {
                    // The next stretch of snow is still loading: it waits at the edge
                    _speed = 0f;
                }
            }

            if (_skid >= 0f && (_skid += dt) >= SlipRules.AnimalSeconds) _skid = -1f;
            Settle(dt, ground, normal);
            Dress(dt, rider);
            CheckLeave(dt, rider);
        }

        // What it sees, what its brain makes of it, and what it does about it
        private void Think(float dt, bool coasting, Vector3 rider)
        {
            FoxSenses senses = FoxSenses.Nothing;
            float sasquatch = float.MaxValue;
            if (!coasting)
            {
                senses.RiderDistance = _riderDistance;
                senses.RiderSpeed = _director.RiderSpeed;
                if (_director.SasquatchActive)
                {
                    Vector3 position = _director.SasquatchPosition;
                    float dx = position.x - _x;
                    float dz = position.z - _z;
                    sasquatch = Mathf.Sqrt(dx * dx + dz * dz);
                }
                senses.SasquatchDistance = sasquatch;
            }

            FoxSignal signal = _brain.Step(dt, senses);
            if (signal == FoxSignal.None) return;

            if ((signal & FoxSignal.Trotted) != 0) _wanderHeading = _brain.WanderHeading;
            if ((signal & FoxSignal.Alerted) != 0) Tell(WildlifeMoment.FoxAlerted, false);

            if ((signal & FoxSignal.Hidden) != 0)
            {
                // The hollow it lies in, still there after it has gone
                _director.Bed(new Vector3(_x, _y, _z), _heading, BedLength, BedWidth, 0.8f, TrackLife);
                Tell(WildlifeMoment.FoxHidden, false);
            }

            if ((signal & FoxSignal.Bolted) != 0)
            {
                bool fromSasquatch = sasquatch < _riderDistance;
                Vector3 threat = fromSasquatch ? _director.SasquatchPosition : rider;
                BeginRun(threat, fromSasquatch ? Vector3.zero : _director.RiderVelocity);
            }
        }

        // It has just broken cover: off it goes, away from threat and out of its way
        private void BeginRun(Vector3 threat, Vector3 threatVelocity)
        {
            _fleeHeading = FoxRules.FleeHeading(_x, _z, threat.x, threat.z, threatVelocity.x, threatVelocity.z);
            _leg = Order & 1;
            _legTimer = _brain.NextLegSeconds();
            _avoidTurn = 0f;
            _clearTimer = 0f;

            // Out of the curl it springs up, throwing the snow off its back
            if (_brain.Lie > 0.3f)
            {
                _airborne = true;
                _airTime = 0f;
                _vy = HopSpeed;
                _director.Puff(new Vector3(_x, _y + 0.2f, _z), Vector3.up * 1.2f, 7, 1.6f, 0.07f, _y);
            }

            Tell(WildlifeMoment.FoxBolted, _brain.WasHidden);
        }

        // A threat at the rider moves with the rider: the fox gets out of the rider's way
        private Vector3 ThreatVelocity(Vector3 threat)
        {
            Vector3 rider = _director.RiderPosition;
            float dx = threat.x - rider.x;
            float dz = threat.z - rider.z;
            return dx * dx + dz * dz < 25f ? _director.RiderVelocity : Vector3.zero;
        }

        private void Steer(float dt, Vector3 rider)
        {
            FoxState state = _brain.State;
            float desired = _heading;
            float turnSpeed = 3f;

            switch (state)
            {
                case FoxState.Trotting:
                    // A tree or a rock in the way: it trots off another way
                    if (Blocked(dt, _wanderHeading)) _wanderHeading = FoxRules.DeltaAngle(0f, _wanderHeading + 0.75f * Mathf.PI);
                    desired = _wanderHeading;
                    turnSpeed = 2.5f;
                    break;

                case FoxState.Alert:
                case FoxState.Hiding:
                    // It turns to stare at the rider, and lies down the way it faced
                    if (state == FoxState.Alert || _brain.Lie < 0.5f) desired = Mathf.Atan2(rider.x - _x, rider.z - _z);
                    turnSpeed = 7f;
                    break;

                case FoxState.Bolting:
                    _legTimer -= dt;
                    if (_legTimer <= 0f) NextLeg(rider);
                    _avoidTurn = Mathf.MoveTowards(_avoidTurn, 0f, 0.5f * dt);
                    desired = _fleeHeading + _avoidTurn + FoxRules.ZigZag(_leg);
                    if (Blocked(dt, desired))
                    {
                        // Something solid ahead: it cuts the other way, and harder
                        _leg++;
                        _legTimer = _brain.NextLegSeconds();
                        _avoidTurn = Mathf.Clamp(_avoidTurn + FoxRules.ZigZag(_leg) * 1.3f, -1.6f, 1.6f);
                        desired = _fleeHeading + _avoidTurn + FoxRules.ZigZag(_leg);
                    }

                    // Near the end of the snow it runs across the slope, never further down
                    if (FoxRules.NearTheEnd(CourseOrigin.CourseZ(_z)) && Mathf.Cos(desired) > 0f)
                    {
                        desired = (Mathf.Sin(desired) >= 0f ? 0.5f : -0.5f) * Mathf.PI;
                    }
                    turnSpeed = 12f;
                    break;
            }

            float delta = FoxRules.DeltaAngle(_heading, desired);
            float step = Mathf.Clamp(delta, -turnSpeed * dt, turnSpeed * dt);
            _heading = FoxRules.DeltaAngle(0f, _heading + step);
            _turnRate = step / dt;

            float target = _brain.TargetSpeed;

            // Facing the wrong way it turns on the spot before it runs
            if (Mathf.Abs(delta - step) > 1.2f) target = Mathf.Min(target, 2f);

            float accel = state == FoxState.Bolting ? FoxRules.RunAccel : target > _speed ? 4f : 12f;
            _speed = Mathf.MoveTowards(_speed, target, accel * dt);
        }

        private void NextLeg(Vector3 rider)
        {
            _leg++;
            _legTimer = _brain.NextLegSeconds();

            // While the rider is close it keeps running from the rider; further off it holds its line
            if (_riderDistance < ChaseRange)
            {
                Vector3 velocity = _director.RiderVelocity;
                _fleeHeading = FoxRules.FleeHeading(_x, _z, rider.x, rider.z, velocity.x, velocity.z);
            }
        }

        // Something solid a few strides ahead that way (looked for a few times a second)
        private bool Blocked(float dt, float heading)
        {
            _clearTimer -= dt;
            if (_clearTimer > 0f) return false;
            _clearTimer = ClearInterval;

            float x = _x + Mathf.Sin(heading) * LookAhead;
            float z = _z + Mathf.Cos(heading) * LookAhead;
            if (!_director.TryGetHeight(x, z, out float height)) height = _y;
            return !_director.IsClear(new Vector3(x, height, z), ProbeRadius);
        }

        // Onto the snow (or through the air where the snow drops away), tilted with the slope
        private void Settle(float dt, float ground, Vector3 normal)
        {
            if (_airborne)
            {
                _airTime += dt;
                _vy -= Gravity * dt;
                _y += _vy * dt;
                if (_y <= ground || _airTime > MaxAirSeconds)
                {
                    _y = ground;
                    _vy = 0f;
                    _airborne = false;
                }
            }
            else
            {
                float fall = _y + _vy * dt - 0.5f * Gravity * dt * dt;
                if (_speed > 4f && ground < fall - 0.05f)
                {
                    // The snow drops away faster than it can follow: it flies on and lands further down
                    _airborne = true;
                    _airTime = 0f;
                    _y = fall;
                    _vy -= Gravity * dt;
                }
                else if (_speed <= 0f && Mathf.Abs(ground - _y) < SettleStep)
                {
                    // Keeping still, it eases onto the snow as drawn when the rider comes near (a
                    // few centimetres off the smooth height) rather than jumping
                    _y = Mathf.MoveTowards(_y, ground, SettleRate * dt);
                    _vy = 0f;
                }
                else
                {
                    _vy = Mathf.Clamp((ground - _y) / dt, -30f, 30f);
                    _y = ground;
                }
            }

            _normal = Vector3.Slerp(_normal, normal, 1f - Mathf.Exp(-8f * dt));
            transform.SetPositionAndRotation(new Vector3(_x, _y - _brain.Sink, _z), Rotation());
        }

        // The body: how it moves (for the aim), its coat, its pose, and the prints its feet leave
        private void Dress(float dt, Vector3 rider)
        {
            CritterBody body = _body;
            body.Velocity = new Vector3(Mathf.Sin(_heading) * _speed, _vy, Mathf.Cos(_heading) * _speed);

            float camouflage = _brain.Camouflage;
            if (camouflage != _shownCamouflage)
            {
                body.SetCamouflage(camouflage);
                _shownCamouflage = camouflage;
            }

            // Posed close by, or where a camera sees it; further off it keeps its last pose
            bool seen = _riderDistance < SeenPoseRange && body.IsVisible;
            if (!_needsPose && _riderDistance >= PoseRange && !seen) return;
            _needsPose = false;

            FoxState state = _brain.State;
            _motion.Speed = _speed;
            _motion.TurnRate = _turnRate;
            _motion.Graze = _brain.Sniff;
            _motion.Alert = _brain.Alertness;
            _motion.Lie = _brain.Lie;
            _motion.Airborne = _airborne;
            _motion.LookYaw = 0f;
            _motion.LookPitch = 0f;
            bool staring = state == FoxState.Alert || (state == FoxState.Hiding && _brain.Lie < 0.5f);
            if (staring && _riderDistance < LookRange) Look(rider);
            body.Animate(dt, _motion);

            if (_airborne || _riderDistance > PrintRange) return;
            int count = body.FootfallCount;
            if (count <= 0) return;

            CritterSize size = body.Size;
            float strength = state == FoxState.Bolting ? 0.9f : 0.6f;
            for (int i = 0; i < count; i++)
            {
                _director.Print(body.FootfallPosition(i), body.FootfallYaw(i), size.PrintLength, size.PrintWidth,
                    strength, TrackLife);
            }
        }

        // The head turns to the rider (the body clamps it to what the neck can reach)
        private void Look(Vector3 rider)
        {
            Transform root = transform;
            Vector3 to = rider + Vector3.up * 1.2f - (root.position + Vector3.up * 0.45f);
            Vector3 local = Quaternion.Inverse(root.rotation) * to;
            float flat = Mathf.Sqrt(local.x * local.x + local.z * local.z);
            _motion.LookYaw = Mathf.Atan2(local.x, local.z);
            _motion.LookPitch = -Mathf.Atan2(local.y, flat);
        }

        // Time to go: far from the rider, or (running, or left behind) where nobody sees it go
        private void CheckLeave(float dt, Vector3 rider)
        {
            _sightTimer -= dt;
            if (_sightTimer > 0f) return;
            _sightTimer = SightInterval;

            if (_riderDistance > WildlifeRules.DespawnDistance)
            {
                Deactivate();
                return;
            }

            var ground = new Vector3(_x, _y, _z);
            float height = CritterSize.Of(CritterKind.Fox).Height;
            if (_brain.State == FoxState.Bolting)
            {
                if (_brain.StateTime >= FoxRules.MinRunSeconds && _director.OutOfSight(ground, height)) Deactivate();
                return;
            }

            Vector3 forward = _director.RiderForward;
            float along = (_x - rider.x) * forward.x + (_z - rider.z) * forward.z;
            if (along < -BehindMargin && _director.OutOfSight(ground, height)) Deactivate();
        }

        #endregion

        #region Ground

        // The snow at (x, z): close to the rider as it is drawn, else smooth; false where it is not loaded
        private bool Ground(float x, float z, out float height, out Vector3 normal)
        {
            WildlifeDirector director = _director;
            if (director.Terrain == null)
            {
                // No mountain (a bare scene): it stays at the height it was put at
                height = _placedY;
                normal = Vector3.up;
                return true;
            }

            bool exact = _riderDistance < ContactRange;
            if (_hasGround && x == _groundX && z == _groundZ && exact == _groundExact)
            {
                height = _groundY;
                normal = _groundNormal;
                return true;
            }

            if (!director.TryGetGround(x, z, out height, out normal)) return false;

            // The smooth height cuts across the drawn triangles by a few centimetres: a curled
            // fox sunk into the snow on purpose shows it, so near the rider it uses the drawn snow
            if (exact && director.TryGetSnow(x, z, height, out float snow)) height = snow;

            _hasGround = true;
            _groundX = x;
            _groundZ = z;
            _groundExact = exact;
            _groundY = height;
            _groundNormal = normal;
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
            if (_body == null) return;

            _body.gameObject.SetActive(!unseen);
            if (!unseen)
            {
                _needsPose = true;
                _body.SnapPose();
            }
        }

        #endregion

        #region Shots and news

        /// <summary>Hit by a snowball or a pellet: a little snow knocked off where it struck, and it bolts. No points.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!_active || _director == null) return false;

            // The thrower leaves a target that reacts to show its own hit
            _director.Puff(shot.Point, shot.Direction * 1.5f + Vector3.up * 0.8f, 8, 2f, 0.07f, _y);

            // A hidden fox that is hit has been found (the brain remembers it was blended in)
            Bolt(shot.ShooterPosition);
            return true;
        }

        // A throw landed somewhere: close by, it runs (from the rider who threw it, like every bolt)
        private void HandleShotLanded(ShotLanded shot)
        {
            if (!_active || _director == null || !_director.Playing) return;

            FoxState state = _brain.State;
            if (state == FoxState.Bolting || state == FoxState.Gone) return;

            Vector3 point = shot.Point;
            if (!FoxRules.IsNearMiss(point.x - _x, point.y - _y, point.z - _z)) return;
            Bolt(_director.RiderPosition);
        }

        private void Tell(WildlifeMoment moment, bool wasHidden)
        {
            Transform root = transform;
            _director.Tell(new WildlifeNews(moment, root.position, root, 1, 0, BearEnd.None, wasHidden));
        }

        #endregion
    }
}
