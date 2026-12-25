using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tracks;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The bear the rider chases. It waits ahead on the slope with its nose in the snow; when
    /// the rider comes it rears with a huff and races off down the fall line, weaving, keeping
    /// to a groomed run when one is near, finding its way round trees, flying off lips and
    /// tobogganing on its belly at speed. A throw trips it; riding into it tags it (points, once
    /// a chase, and a tracking collar round its bare neck), and then it tumbles, sits up and
    /// lumbers off. Otherwise it gets away (left behind, passed, too long, the Sasquatch, the end
    /// of the snow) and veers off out of sight.
    ///
    /// BearChase decides; this moves the bear, poses its body, leaves its tracks and tells the
    /// game what happened (WildlifeEvents, through the director). One is kept and reused:
    /// BearSpecies places it, ticks it while a run is on and lets it coast once the run is over.
    /// Its body (a CritterBody child) carries a trigger capsule on Default: throws hit it (this
    /// is the IShotTarget above it) and lead it by its Velocity, and the rider rides through it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BearActor : MonoBehaviour, IShotTarget
    {
        private const float SnapRange = 45f;          // within this of the rider its feet go on the snow exactly as drawn
        private const float SlideOn = 23f;            // it drops onto its belly above this speed...
        private const float SlideOff = 21f;           // ...and gallops again below this (m/s)
        private const float SlideBlend = 3f;          // how fast it gets down onto its belly or up again, per second
        private const float AirPose = 0.08f;          // seconds off the snow before its legs tuck up
        private const float LandPuffAir = 0.25f;      // landing after this long in the air throws up snow
        private const float RunCheckEvery = 0.5f;     // seconds between looks for a groomed run
        private const float AvoidEase = 1.5f;         // how fast it eases back onto its line once past a tree, per second
        private const float UpBlend = 0.75f;          // how far it leans with the slope (0 upright, 1 square to the snow)
        private const float LostBehind = -30f;        // a waiting bear this far behind the rider was missed
        private const float LeaveMax = 12f;           // a bear still in view this long after its chase fades away...
        private const float TaggedFadeAfter = 1.5f;   // ...or, tagged, once it has lumbered off this long...
        private const float FadeSeconds = 1.5f;       // ...over this long, into the snow
        private const float PrintStrength = 0.8f;
        private const float SlideWidth = 0.8f;
        private const float SlideStrength = 0.75f;
        private const float BedStrength = 0.8f;
        private const float MarkLife = 40f;           // seconds its prints, slides and the hollow where it fell last

        private WildlifeDirector _director;
        private CritterBody _body;
        private CritterSize _size;
        private readonly BearChase _chase = new BearChase();
        private BearView _view;
        private bool _inUse;
        private bool _paid;

        // Where it is and where it is going
        private float _yaw;                 // radians about +Y from +Z
        private float _turnRate;
        private float _time;
        private float _weavePhase;
        private float _runPull;
        private float _runCheck;
        private float _avoid;               // radians off its line, round a tree ahead
        private float _avoidHold;
        private float _avoidSide = 1f;
        private int _avoidTry;
        private float _leaveSide = 1f;
        private float _leaveRoll;

        // On the snow or over it
        private Vector3 _velocity;
        private float _height;              // its own height: the smooth snow, or its arc through the air
        private float _groundY;             // the snow under it
        private Vector3 _normal = Vector3.up;
        private float _vy;
        private bool _airborne;
        private float _airTime;

        // Its pose and its marks
        private float _slide;
        private bool _sliding;
        private float _skid = -1f;      // seconds since it slipped, below 0 for not at all
        private int _stroke = -1;
        private float _fade;

        // What the HUD shows
        private float _gap;
        private float _planar = float.MaxValue;
        private float _escapeGap = BearChase.MaxEscapeGap;

        #region For scripted use, the HUD and tests

        /// <summary>Where it is in its meeting with the rider (Gone when it is not on the slope).</summary>
        public BearState State => _inUse ? _chase.State : BearState.Gone;

        /// <summary>Its body: the model, its pose and the trigger capsule throws hit.</summary>
        public CritterBody Body => _body;

        /// <summary>How its last chase ended (None while it waits or runs).</summary>
        public BearEnd End => _chase.End;

        /// <summary>A chase is on: from its startle until it is tagged or gets away.</summary>
        public bool IsChasing => _inUse && _chase.Active;

        /// <summary>A throw has tripped it and it is down for a moment.</summary>
        public bool IsStumbling => _inUse && _chase.IsStumbling;

        /// <summary>Its last chase ended with the rider tagging it.</summary>
        public bool IsTagged => _chase.End == BearEnd.Tagged;

        /// <summary>Metres down the slope from the rider to it (bear z - rider z): negative once the rider is past.</summary>
        public float Gap => _gap;

        /// <summary>Metres from the rider to it across the snow (planar): what the HUD shows.</summary>
        public float Distance => _planar;

        /// <summary>
        /// Its speed, metres a second. While it is chased this is in the board's terms (what the
        /// rider's speedometer would read on the same heading: the slope takes a share of it, as
        /// it does of the rider's); once the chase is over, across the snow along its way.
        /// </summary>
        public float Speed => _inUse ? _chase.Speed : 0f;

        /// <summary>How it is moving, metres a second in world space.</summary>
        public Vector3 Velocity => _inUse ? _velocity : Vector3.zero;

        /// <summary>
        /// For scripted use and tests: the waiting bear startles now (it rears with a huff, then
        /// runs); nothing happens unless it is waiting. Works whether or not natural spawning is on.
        /// </summary>
        public void Startle()
        {
            if (!_inUse || _director == null || !_chase.Startle()) return;
            Appeared();
        }

        /// <summary>
        /// A snowball or a pellet struck it: snow flies off its fur, and a running bear trips
        /// (BearChase.TryStumble: not in its first seconds of running, nor while it shakes off the
        /// last stumble). A waiting bear startles. Pays nothing. True while it is on the slope.
        /// </summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!_inUse || _director == null) return false;

            _director.Puff(shot.Point, _velocity * 0.8f + shot.Direction * 1.5f, 9, 2.2f, 0.08f, _groundY);

            if (_chase.State == BearState.Waiting)
            {
                Startle();
                return true;
            }

            Trip();
            return true;
        }

        /// <summary>
        /// Something slippery under its paws: it goes round once and trips, as after a throw. False when it cannot trip
        /// now (BearChase.TryStumble).
        /// </summary>
        internal bool Slip()
        {
            if (!_inUse || _director == null || !Trip()) return false;
            _skid = 0f;
            return true;
        }

        private bool Trip()
        {
            if (!_chase.TryStumble()) return false;
            Vector3 chest = transform.position + transform.forward * (0.4f * _size.Length) + Vector3.up * 0.3f;
            _director.Puff(chest, _velocity * 0.5f + Vector3.up, 12, 2.6f, 0.1f, _groundY);
            _director.Tell(new WildlifeNews(WildlifeMoment.BearStumbled, transform.position, transform));
            return true;
        }

        #endregion

        #region For the species

        /// <summary>On the slope now (placed and not yet gone).</summary>
        internal bool InUse => _inUse;

        /// <summary>The chase as the HUD shows it (default: no chase on).</summary>
        internal BearStatus Status => _inUse && _chase.Active
            ? new BearStatus(true, _planar, _escapeGap, BearChase.TagRadius, _chase.IsStumbling)
            : default;

        /// <summary>Build its body (once, before its first meeting). It stays off the slope until Activate.</summary>
        internal void Build(WildlifeDirector director)
        {
            _director = director;
            _size = CritterSize.Of(CritterKind.Bear);
            _body = CritterBody.Create(CritterKind.Bear, transform, director.Template(), director.SnowMaterial());
        }

        /// <summary>
        /// Out on the slope at at (stood on the snow when there is snow there), facing yawDegrees
        /// about +Y from +Z, waiting. serial picks its weave and the way it leaves (from the run's seed).
        /// </summary>
        internal void Activate(Vector3 at, float yawDegrees, int serial)
        {
            _chase.Reset();
            _paid = false;

            _yaw = BearPath.WrapPi(yawDegrees * Mathf.Deg2Rad);
            _turnRate = 0f;
            _time = 0f;
            _weavePhase = (float)_director.Roll(serial, 1, WildlifeRules.SaltBearChance);
            _leaveRoll = (float)_director.Roll(serial, 2, WildlifeRules.SaltBearChance);
            _leaveSide = 1f;
            _runPull = 0f;
            _runCheck = 0f;
            _avoid = 0f;
            _avoidHold = 0f;
            _avoidSide = 1f;
            _avoidTry = 0;

            _velocity = Vector3.zero;
            _vy = 0f;
            _airborne = false;
            _airTime = 0f;
            _slide = 0f;
            _sliding = false;
            _skid = -1f;
            _fade = 0f;
            CloseStroke();

            _normal = Vector3.up;
            float y = at.y;
            if (_director.TryGetGround(at.x, at.z, out float ground, out Vector3 normal))
            {
                y = ground;
                _normal = normal;
            }
            _height = y;
            _groundY = y;
            transform.SetPositionAndRotation(new Vector3(at.x, y, at.z), Facing());

            _inUse = true;
            gameObject.SetActive(true);
            See();

            if (_body != null)
            {
                _body.Velocity = Vector3.zero;
                _body.GoesLikeABoard = false;
                _body.SetCamouflage(0f);
                _body.SetVariant(WildlifeArt.BareBear);
                _body.SnapPose();
            }
        }

        /// <summary>Off the slope now, quietly (kept for the next meeting).</summary>
        internal void Deactivate()
        {
            CloseStroke();
            _inUse = false;
            _chase.Vanish();
            _velocity = Vector3.zero;
            if (_body != null)
            {
                _body.Velocity = Vector3.zero;
                _body.GoesLikeABoard = false;
            }
            gameObject.SetActive(false);
        }

        /// <summary>The world moved by delta (CourseOrigin): the bear goes with it.</summary>
        internal void Shift(Vector3 delta)
        {
            transform.position += delta;
            _height += delta.y;
            _groundY += delta.y;
        }

        /// <summary>One frame of a run: see the rider, decide, move, pose, mark the snow; gone once done.</summary>
        internal void Tick(float dt)
        {
            if (!_inUse || _director == null || !(dt > 0f)) return;

            _time += dt;
            See();

            if (_skid >= 0f && (_skid += dt) >= SlipRules.AnimalSeconds) _skid = -1f;
            BearState before = _chase.State;
            BearEnd end = _chase.Step(dt, _view);
            if (before == BearState.Waiting && _chase.State == BearState.Startled) Appeared();
            if (end == BearEnd.Tagged) Tagged();
            else if (end != BearEnd.None) GotAway(end);

            Move(dt);
            Pose(dt);
            if (Done(dt)) Vanish();
        }

        /// <summary>
        /// One frame once the run is over: a chase on now just ends (nothing said, nothing paid)
        /// and the bear lopes off; a bear still waiting stays put.
        /// </summary>
        internal void Coast(float dt)
        {
            if (!_inUse || _director == null || !(dt > 0f)) return;

            _time += dt;
            See();
            _skid = -1f;
            if (_chase.Stop(BearEnd.RunOver)) Leave(_director.RiderPosition.x);
            if (_chase.State != BearState.Waiting) _chase.Step(dt, _view);

            Move(dt);
            Pose(dt);
            if (Done(dt)) Vanish();
        }

        #endregion

        private void OnDestroy()
        {
            CloseStroke();
        }

        #region Seeing and telling

        // Where the rider (and the Sasquatch) are from it, for the chase and the HUD
        private void See()
        {
            Vector3 here = transform.position;
            Vector3 rider = _director.RiderPosition;
            float dx = here.x - rider.x;
            float dz = here.z - rider.z;
            _gap = dz;
            _planar = Mathf.Sqrt(dx * dx + dz * dz);
            _escapeGap = BearChase.EscapeGapFor(_director.FogHidden);

            _view = BearView.At(_gap, _planar, rider.y - here.y);
            _view.RiderDown = _director.RiderDown;
            _view.EscapeGap = _escapeGap;
            _view.Z = WildlifeRange.MountainZ(CourseOrigin.CourseZ(here.z));

            if (_director.SasquatchActive)
            {
                Vector3 sasquatch = _director.SasquatchPosition;
                float sx = sasquatch.x - here.x;
                float sz = sasquatch.z - here.z;
                _view.SasquatchOut = true;
                _view.SasquatchDistance = Mathf.Sqrt(sx * sx + sz * sz);
            }

            if (_chase.State == BearState.Waiting) _view.Seen = !_director.OutOfSight(Ground(), _size.Height);
        }

        private void Appeared()
        {
            _director.Tell(new WildlifeNews(WildlifeMoment.BearAppeared, transform.position, transform));
        }

        private void Tagged()
        {
            Vector3 here = transform.position;
            int points = 0;
            if (_body != null) _body.SetVariant(WildlifeArt.CollaredBear);
            if (!_paid)
            {
                // Once a chase: ScoreTarget pays only while a run is on
                Vector3 top = _body != null ? _body.TopOfHead : here + Vector3.up * _size.Height;
                GameManager game = GameManager.Instance;
                if (game != null && game.ScoreTarget(ScoreTargetKind.Bear, Constants.Targets.BearTag,
                        top + Vector3.up * 0.3f, "TAGGED!"))
                {
                    _paid = true;
                    points = Constants.Targets.BearTag;
                }
            }
            _director.Tell(new WildlifeNews(WildlifeMoment.BearTagged, here, transform, 1, points, BearEnd.Tagged));

            // Head over heels into the snow
            CloseStroke();
            var facing = new Vector3(Mathf.Sin(_yaw), 0f, Mathf.Cos(_yaw));
            _director.Bed(new Vector3(here.x, _groundY, here.z) + facing * 0.6f, _yaw, _size.Length + 0.6f,
                _size.Width + 0.4f, BedStrength, MarkLife);
            _director.Puff(here + Vector3.up * 0.6f, _velocity * 0.4f + Vector3.up * 1.5f, 14, 2.8f, 0.1f, _groundY);
            Leave(_director.RiderPosition.x);
        }

        private void GotAway(BearEnd end)
        {
            _director.Tell(new WildlifeNews(WildlifeMoment.BearGotAway, transform.position, transform, 1, 0, end));
            Leave(end == BearEnd.Sasquatch ? _director.SasquatchPosition.x : _director.RiderPosition.x);
        }

        // It will leave away from fromX (the rider, or the Sasquatch it flees)
        private void Leave(float fromX)
        {
            _leaveSide = BearPath.AwayFrom(transform.position.x, fromX, _leaveRoll);
            _avoid = 0f;
            _avoidHold = 0f;
            _avoidTry = 0;
        }

        #endregion

        #region Moving

        private void Move(float dt)
        {
            Vector3 from = transform.position;
            float yaw = _yaw;

            switch (_chase.State)
            {
                case BearState.Running:
                case BearState.Stumbling:
                    // A stumbling bear holds its line
                    if (_chase.State == BearState.Running) Steer(dt);

                    // It goes the way the board goes, its heading laid onto the slope, so the slope
                    // takes the same share of its speed as of the rider's: at a share of the rider's
                    // top speed it stays that much slower than a flawless tuck, however steep the
                    // snow and whichever way it angles
                    BearPath.OnSnow(_yaw, _normal.x, _normal.y, _normal.z, out float acrossX, out float acrossZ);
                    float run = _chase.Speed * dt;
                    Travel(from, acrossX * run, acrossZ * run, dt);
                    break;

                case BearState.Tagged:
                case BearState.Leaving:
                    // Tagged, it tumbles on along its line; then it turns away
                    if (_chase.State == BearState.Leaving) SteerAway(dt);
                    float step = _chase.Speed * dt;
                    Travel(from, Mathf.Sin(_yaw) * step, Mathf.Cos(_yaw) * step, dt);
                    break;

                default:
                    // Waiting, or up on its hind legs: it stands where it is (rearing, it swings round
                    // to the fall line if it was not already facing down the slope)
                    if (_chase.State == BearState.Startled)
                    {
                        _yaw = BearPath.TurnToward(_yaw, 0f, dt);
                        transform.rotation = Facing();
                    }
                    _velocity = Vector3.zero;
                    break;
            }

            _turnRate = BearPath.WrapPi(_yaw - yaw) / dt;
        }

        // Down the fall line with a weave (straight once the rider is close), drawn toward a
        // groomed run, round whatever is in the way
        private void Steer(float dt)
        {
            if (_airborne) return;

            _runCheck -= dt;
            if (_runCheck <= 0f)
            {
                _runCheck = RunCheckEvery;
                _runPull = RunPull();
            }

            float line = _runPull + BearPath.WeaveShare(_gap) * BearPath.Weave(_chase.RunTime, _weavePhase);
            LookAhead(BearPath.ClampHeading(line + _avoid), dt);
            _yaw = BearPath.TurnToward(_yaw, BearPath.ClampHeading(line + _avoid), dt);
        }

        // Off the line and away, round whatever is in the way
        private void SteerAway(float dt)
        {
            if (_airborne) return;

            float line = BearPath.LeaveHeading(_leaveSide, _leaveRoll, _chase.End == BearEnd.Tagged);
            LookAhead(line + _avoid, dt);
            _yaw = BearPath.TurnToward(_yaw, line + _avoid, dt);
        }

        // One look a frame for a tree or a rock the way it means to go. Blocked, it tries the
        // next way round (near, then wide); once clear it holds that a moment, then eases back.
        private void LookAhead(float heading, float dt)
        {
            if (_avoidHold > 0f) _avoidHold -= dt;

            Vector3 here = transform.position;
            float reach = BearPath.LookAhead(_chase.Speed);
            float x = here.x + Mathf.Sin(heading) * reach;
            float z = here.z + Mathf.Cos(heading) * reach;
            float y = _director.TryGetHeight(x, z, out float ground) ? ground : _groundY;

            if (_director.IsClear(new Vector3(x, y, z), BearPath.ProbeRadius))
            {
                if (_avoidHold > 0f) return;
                _avoid = BearPath.Ease(_avoid, 0f, AvoidEase, dt);
                if (Mathf.Abs(_avoid) < 0.02f)
                {
                    _avoid = 0f;
                    _avoidTry = 0;
                }
                return;
            }

            if (_avoidTry == 0) _avoidSide = _yaw >= 0f ? 1f : -1f;
            _avoid = BearPath.AvoidOffset(_avoidTry, _avoidSide);
            _avoidTry++;
            _avoidHold = BearPath.AvoidHold;
        }

        // The pull toward a groomed run's centre line just down the slope (none off the runs)
        private float RunPull()
        {
            TerrainFeatureSettings features = _director.Features;
            if (features == null) return 0f;

            Vector3 here = transform.position;
            RunKind kind = RunLayout.KindAt(_director.Seed, features, here.x, CourseOrigin.CourseZ(here.z) + BearPath.RunLookAhead,
                out _, out double centre);
            if (kind != RunKind.Open && kind != RunKind.Fenced && kind != RunKind.Lit) return 0f;
            return BearPath.TowardRun(here.x, centre);
        }

        // On by (dx, dz), on the snow or through the air over it
        private void Travel(Vector3 from, float dx, float dz, float dt)
        {
            float x = from.x + dx;
            float z = from.z + dz;
            float y;

            if (!_director.TryGetGround(x, z, out float ground, out Vector3 normal))
            {
                // No snow found here (no terrain, or not loaded): carry on level
                _airborne = false;
                _vy = 0f;
                _normal = Vector3.up;
                y = _height;
                ground = _height;
            }
            else if (_airborne)
            {
                _airTime += dt;
                _vy -= BearPath.Gravity * dt;
                y = _height + _vy * dt;
                if (y <= ground)
                {
                    y = ground;
                    _normal = normal;
                    Land(x, z, ground, SlopeRise(normal, dx, dz) / dt);
                }
            }
            else if (BearPath.LeavesGround(_height, _vy, ground, dt))
            {
                // The snow fell away from under it: off a lip and through the air
                _airborne = true;
                _airTime = 0f;
                y = _height + _vy * dt - 0.5f * BearPath.Gravity * dt * dt;
                _vy -= BearPath.Gravity * dt;
            }
            else
            {
                _vy = Mathf.Clamp((ground - _height) / dt, -40f, 40f);
                y = ground;
                _normal = normal;
            }

            _height = y;
            _groundY = ground;

            // Near the rider its feet go on the snow exactly as it is drawn
            float shown = y;
            if (!_airborne && _planar < SnapRange && _director.TryGetSnow(x, z, y, out float snow)) shown = snow;

            var next = new Vector3(x, shown, z);
            _velocity = (next - from) / dt;
            transform.SetPositionAndRotation(next, Facing());
        }

        // Down on the snow again, running on with the slope (slopeVy: how fast the snow under it drops or rises)
        private void Land(float x, float z, float ground, float slopeVy)
        {
            if (_airTime > LandPuffAir)
            {
                _director.Puff(new Vector3(x, ground + 0.2f, z), _velocity * 0.3f, 10, 2.4f, 0.1f, ground);
            }
            _airborne = false;
            _airTime = 0f;
            _vy = Mathf.Clamp(slopeVy, -40f, 40f);
        }

        // How far the snow with this normal rises over a step of (dx, dz) (negative: it drops)
        private static float SlopeRise(Vector3 normal, float dx, float dz)
        {
            return -(normal.x * dx + normal.z * dz) / Mathf.Max(normal.y, 0.2f);
        }

        // Along its heading, leaning with the slope on the snow, nose down as it falls through the air
        private Quaternion Facing()
        {
            var flat = new Vector3(Mathf.Sin(_yaw), 0f, Mathf.Cos(_yaw));
            Vector3 up;
            Vector3 forward;
            if (_airborne)
            {
                up = Vector3.up;
                float speed = Mathf.Max(5f, _chase.Speed);
                forward = flat + Vector3.up * Mathf.Clamp(_vy / speed, -0.5f, 0.3f);
            }
            else
            {
                up = Vector3.Slerp(Vector3.up, _normal, UpBlend);
                forward = Vector3.ProjectOnPlane(flat, up);
            }

            if (forward.sqrMagnitude < 1e-6f) forward = flat;
            Quaternion facing = Quaternion.LookRotation(forward, up);
            return _skid >= 0f ? facing * Quaternion.Euler(0f, SlipRules.Skid(_skid, SlipRules.AnimalSeconds, 1, 1), 0f) : facing;
        }

        private Vector3 Ground()
        {
            Vector3 here = transform.position;
            return new Vector3(here.x, _groundY, here.z);
        }

        #endregion

        #region Pose and marks

        private void Pose(float dt)
        {
            if (_body == null) return;

            // Its legs keep pace with the ground it covers; whether it is on its belly goes by its
            // speed as the rider's speedometer would read it, which the slope does not take a share
            // of, so a steep landing does not stand it up
            float speed = Mathf.Max(0f, _velocity.x * Mathf.Sin(_yaw) + _velocity.z * Mathf.Cos(_yaw));
            Slide(_chase.Speed, dt);

            var motion = new CritterMotion
            {
                Speed = speed,
                TurnRate = _turnRate,
                Airborne = _airborne && _airTime > AirPose
            };

            switch (_chase.State)
            {
                case BearState.Waiting:
                    // Nose in the snow, sniffing about
                    motion.Graze = 0.75f + 0.25f * Mathf.Sin(_time * 1.9f);
                    break;

                case BearState.Startled:
                    motion.Rear = 1f;
                    motion.Alert = 1f;
                    LookAtRider(ref motion);
                    break;

                case BearState.Running:
                    motion.Alert = 0.3f;
                    motion.Slide = _slide;
                    break;

                case BearState.Stumbling:
                    motion.Stumble = _chase.Daze;
                    motion.Slide = _slide;
                    break;

                case BearState.Tagged:
                    if (_chase.SinceEnd < BearChase.TumbleSeconds)
                    {
                        motion.Stumble = 1f;
                    }
                    else
                    {
                        // Sat back on its haunches, looking round at the rider
                        motion.Lie = 1f;
                        motion.Alert = 0.6f;
                        LookAtRider(ref motion);
                    }
                    break;

                case BearState.Leaving:
                    motion.Slide = _slide;
                    break;
            }

            // How a throw leads it from here (IMovingTarget). Running or stumbling on the snow, it
            // goes as a board goes: the way and pace its heading laid onto the slope under it now
            // give it, which its next step takes (the step it has just taken was laid onto the
            // slope it left). Tagged or leaving it keeps its pace across the ground, and in the air
            // it goes as it is going
            bool board = _chase.State == BearState.Running || _chase.State == BearState.Stumbling;
            _body.GoesLikeABoard = board;
            _body.Velocity = board && !_airborne ? Going() : _velocity;
            _body.Animate(dt, motion);
            Mark();
        }

        // On over the snow from here at its speed: its heading laid onto the slope under it now
        private Vector3 Going()
        {
            BearPath.OnSnow(_yaw, _normal.x, _normal.y, _normal.z, out float acrossX, out float acrossZ);
            float x = acrossX * _chase.Speed;
            float z = acrossZ * _chase.Speed;
            return new Vector3(x, SlopeRise(_normal, x, z), z);
        }

        // On its belly above SlideOn, galloping again below SlideOff
        private void Slide(float speed, float dt)
        {
            BearState state = _chase.State;
            bool running = state == BearState.Running || state == BearState.Stumbling || state == BearState.Leaving;
            if (!running) _sliding = false;
            else if (_sliding) _sliding = speed >= SlideOff;
            else _sliding = speed > SlideOn;

            _slide = Mathf.MoveTowards(_slide, _sliding ? 1f : 0f, SlideBlend * dt);
        }

        private void LookAtRider(ref CritterMotion motion)
        {
            Vector3 to = _director.RiderPosition - transform.position;
            float flat = Mathf.Sqrt(to.x * to.x + to.z * to.z);
            motion.LookYaw = BearPath.WrapPi(Mathf.Atan2(to.x, to.z) - _yaw);
            motion.LookPitch = -Mathf.Atan2(to.y, Mathf.Max(flat, 0.1f));
        }

        // A belly slide while it toboggans (broken in the air), prints from its feet while it gallops
        private void Mark()
        {
            BearState state = _chase.State;
            bool moving = state == BearState.Running || state == BearState.Stumbling || state == BearState.Leaving;
            if (moving && _slide >= 0.5f)
            {
                if (_stroke < 0) _stroke = _director.OpenStroke();
                _director.MarkStroke(_stroke, transform.position, _yaw, TrackKind.Slide, SlideWidth, SlideStrength,
                    MarkLife, !_airborne);
                return;
            }

            CloseStroke();
            if (_airborne) return;

            int feet = _body.FootfallCount;
            for (int i = 0; i < feet; i++)
            {
                _director.Print(_body.FootfallPosition(i), _body.FootfallYaw(i), _size.PrintLength, _size.PrintWidth,
                    PrintStrength, MarkLife);
            }
        }

        private void CloseStroke()
        {
            if (_stroke < 0) return;
            if (_director != null) _director.CloseStroke(_stroke);
            _stroke = -1;
        }

        #endregion

        #region Going

        // Time to leave the slope? A leaving bear still in view too long fades into the snow first
        private bool Done(float dt)
        {
            if (_planar > WildlifeRules.DespawnDistance) return true;

            switch (_chase.State)
            {
                case BearState.Waiting:
                    // The rider went by somewhere else without ever coming near it
                    return _gap < LostBehind && _director.OutOfSight(Ground(), _size.Height);

                case BearState.Leaving:
                    if (_chase.SinceEnd > 0.5f && _director.OutOfSight(Ground(), _size.Height)) return true;

                    float fadeFrom = _chase.End == BearEnd.Tagged
                        ? BearChase.TumbleSeconds + BearChase.SitSeconds + TaggedFadeAfter
                        : LeaveMax;
                    bool onSnow = WildlifeRange.SnowLeft(CourseOrigin.CourseZ(transform.position.z)) > 0.0;
                    if (_chase.SinceEnd < fadeFrom && onSnow) return false;

                    _fade = Mathf.MoveTowards(_fade, 1f, dt / FadeSeconds);
                    if (_body != null) _body.SetCamouflage(_fade);
                    return _fade >= 1f;

                default:
                    return false;
            }
        }

        private void Vanish()
        {
            Vector3 ground = Ground();
            if (!_director.OutOfSight(ground, _size.Height))
            {
                _director.Puff(ground + Vector3.up * 0.6f, Vector3.zero, 16, 2f, 0.14f, ground.y);
            }
            Deactivate();
        }

        #endregion
    }
}
