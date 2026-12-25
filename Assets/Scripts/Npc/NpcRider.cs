using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tracks;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// One rider on the slope, pooled and moved by NpcDirector: it carves S-turns down the hill
    /// near the player, keeps to a groomed run when one is near, steers round trees, rocks and
    /// park pieces, glides over the snow and poses its toy body (one skinned renderer). It
    /// reacts to snowballs and pellets (a hit sound and a puff, swerve, speed burst, an angry
    /// line, a shaken fist), to the Sasquatch (a scared line, flailing, fleeing) and to the
    /// player's tricks (a cheer). No physics body: a trigger on Default catches shots and
    /// never touches the player. The business mogul is one of them, placed by the director in
    /// each mogul section: bumped (mugged), he loses his skis, somersaults and sits in the snow.
    /// The ski patrol are riders too, on skis or on a snowmobile: some ride, some stand posted at
    /// the top of a section to warn whoever comes, and one near the Sasquatch turns its head.
    /// </summary>
    public class NpcRider : MonoBehaviour, IShotTarget
    {
        /// <summary>Render bounds about the rider's feet: wide enough for skis, poles flung out, a lean, and a snowmobile with its flag.</summary>
        public static readonly Bounds BodyBounds = new Bounds(new Vector3(0f, 1.25f, 0f), new Vector3(4.3f, 3.3f, 3.6f));

        private const float BubbleHeight = 2.3f;
        private const float LowBubbleHeight = 1.75f;    // over someone sat on a sled
        private const float TubeTurn = 1.15f;           // radians a second a tube goes round, on its way
        private const float BubbleSeconds = 2.5f;

        /// <summary>Lines further than this from the player go unsaid: nobody would read them.</summary>
        private const float HearingRange = 70f;

        private const float FearRange = 60f;
        private const float FleeSeconds = 3f;
        private const float GrudgeSeconds = 25f;
        private const float PassRange = 12f;
        private const float WhooshRange = 6.5f;
        private const float PoseRange = 300f;
        private const float HideAfter = 0.3f;
        private const float GiveUpAfter = 4f;
        private const float LaneRefresh = 0.25f;
        private const float PlantSeconds = 0.45f;

        /// <summary>Within this distance of the player the skis or board rest on the snow as it is drawn.</summary>
        private const float ContactRange = 45f;

        /// <summary>A rider this far behind the player leaves no more marks: nobody looks back at them, and the snow holds only so many.</summary>
        private const float TrackBehind = 40f;

        /// <summary>The look ahead for trees and rocks is taken every other frame near the player, every fourth further off.</summary>
        private const float ProbeNear = 60f;

        /// <summary>
        /// Solid things a rider steers round: trees and rocks sit on Obstacles (10) or on Default
        /// (0) depending on whether a prefab or the procedural factory made them, and lift towers
        /// and ramps are on Default. The terrain park's kickers, boxes and rails are on Ground
        /// (8) with the snow itself, so a probe skips the snow (NpcDirector.IsSnow). Triggers
        /// (targets, coins, other riders) are ignored.
        /// </summary>
        internal const int ObstacleMask = (1 << 0) | (1 << 8) | (1 << 10);

        private NpcDirector _director;
        private NpcArchetypeInfo _info;
        private readonly NpcCarver _carver = new NpcCarver();
        private readonly NpcPose _pose = new NpcPose();
        private NpcPoseInput _poseInput;

        private Transform _rig;
        private Transform[] _bones;
        private SkinnedMeshRenderer _skin;
        private CapsuleCollider _collider;

        private bool _active;
        private bool _hidden;
        private bool _snapPose;
        private float _unloadedFor;
        private Vector3 _normal = Vector3.up;

        // Riding
        private NpcLane _lane;
        private float _laneTimer;
        private float _homeX;
        private float _factor;
        private float _cruiseFactor;
        private bool _overtaking;
        private float _passSide;
        private float _avoid;
        private float _swerve;
        private float _burst = 1f;
        private float _topSpeed = NpcSteering.MaxSpeed;
        private bool _onLine;                       // a line of the high country (NpcZones) holds it between trees or walls
        private readonly NpcDetour _detour = new NpcDetour();
        private int _probeIn;
        private float _nearest = float.MaxValue;    // how far off the last look ahead met something...
        private float _seen;                        // ...and the change of heading it asked for
        private float _size = 1f;

        // What it knows about the player
        private float _playerDistance;
        private float _aheadOfPlayer;
        private float _closingSpeed;

        // Moods
        private float _fleeUntil = NpcLineGate.Never;
        private float _threatX;
        private float _threatDistance;
        private float _grudgeUntil = NpcLineGate.Never;
        private bool _passArmed = true;
        private bool _whooshArmed = true;
        private float _lastLine = NpcLineGate.Never;
        private float _bubbleUntil = NpcLineGate.Never;
        private NpcLineRequest _request;

        // Body language
        private float _lean;
        private float _leanSign;
        private float _tuck;
        private float _lookYaw;
        private float _spin;
        private float _plantLeftAt = NpcLineGate.Never;
        private float _plantRightAt = NpcLineGate.Never;
        private NpcGesture _gesture;
        private float _gestureUntil;
        private float _gestureSide = 1f;
        private float _gestureWeight;
        private NpcGesture _queued;
        private float _queuedSeconds;
        private bool _goofy;

        // The line its skis or board leave in the snow
        private SnowTrackSystem _tracks;
        private int _stroke = -1;

        // The business mogul: his own stop line; once mugged, the tumble and the seat in the snow
        private const float HailRange = 45f;
        private double _stopZ = NpcSpawnRules.StopZ;     // on the course
        private bool _isMogul;
        private bool _hailed;
        private bool _mugged;
        private float _slippedAt = NpcLineGate.Never;
        private int _slipSide = 1;
        private float _muggedAt;
        private bool _sat;

        // The ski patrol: posted at the top of a section, it stands, waves and warns
        private bool _posted;
        private int _post;
        private bool _waved;
        private bool _called;

        public bool IsActive => _active;
        public NpcArchetype Archetype => _info != null ? _info.Kind : NpcArchetype.HotDogger;
        public float Speed => _carver.Speed;
        public float X => _carver.X;
        public float Z => _carver.Z;
        public float PlayerDistance => _playerDistance;

        /// <summary>This rider is the business mogul (placed by the director in a mogul section).</summary>
        public bool IsBusinessMogul => _active && _isMogul;

        /// <summary>The business mogul has been mugged: tumbling, or sat in the snow without his skis.</summary>
        public bool IsMugged => _active && _mugged;

        /// <summary>Slipped on something, and not riding again yet.</summary>
        public bool IsSlipping => _active && _slippedAt != NpcLineGate.Never;

        /// <summary>One of the ski patrol, riding or posted.</summary>
        public bool IsPatrol => _active && _info != null && _info.IsPatrol;

        /// <summary>A patroller standing at the top of a section.</summary>
        public bool IsPosted => _active && _posted;

        internal bool IsHidden => _hidden;

        #region Setup

        /// <summary>Make the rider's pieces: the trigger, the bones and the skinned body. Inactive until spawned.</summary>
        internal void Build(NpcDirector director)
        {
            _director = director;
            gameObject.layer = 0;

            _collider = gameObject.AddComponent<CapsuleCollider>();
            _collider.isTrigger = true;
            _collider.direction = 1;

            _rig = new GameObject("Rig").transform;
            _rig.SetParent(transform, false);
            _bones = new Transform[NpcRig.BoneCount];
            for (int i = 0; i < _bones.Length; i++)
            {
                var bone = new GameObject(((NpcBone)i).ToString()).transform;
                bone.SetParent(_rig, false);
                _bones[i] = bone;
            }

            var body = new GameObject("Body");
            body.layer = gameObject.layer;
            body.transform.SetParent(transform, false);
            _skin = body.AddComponent<SkinnedMeshRenderer>();
            _skin.bones = _bones;
            _skin.rootBone = _rig;
            _skin.updateWhenOffscreen = false;
            _skin.quality = SkinQuality.Bone1;
            _skin.skinnedMotionVectors = false;
            _skin.shadowCastingMode = ShadowCastingMode.On;
            _skin.receiveShadows = true;

            gameObject.SetActive(false);
        }

        /// <summary>Start down the slope with a body, from a plan the director made.</summary>
        internal void Activate(in NpcSpawnPlan plan, NpcArchetypeInfo info, Mesh mesh, Material[] materials)
        {
            _info = info;

            // Who is talking, for the hierarchy and for anything that names a bubble's speaker
            gameObject.name = info.Title;
            _carver.Reset(plan.X, plan.Z, plan.Speed, plan.Amplitude, plan.Phase);
            _factor = plan.SpeedFactor;
            _cruiseFactor = plan.CruiseFactor;
            _overtaking = plan.FromBehind;
            _passSide = plan.PassSide >= 0f ? 1f : -1f;
            _goofy = plan.Goofy;
            _homeX = plan.X;
            _lane = new NpcLane(plan.X, 28f, false);
            _laneTimer = 0f;
            _onLine = false;
            _detour.Clear();
            _topSpeed = plan.TopSpeed > 0f ? plan.TopSpeed : NpcSteering.MaxSpeed;
            _stopZ = plan.StopZ > 0f ? plan.StopZ : NpcSpawnRules.StopZ;
            _isMogul = info.Kind == NpcArchetype.BusinessMogul;
            _hailed = false;
            _mugged = false;
            _slippedAt = NpcLineGate.Never;
            _sat = false;
            _posted = plan.Posted;
            _post = plan.Post;
            _waved = false;
            _called = false;
            if (_posted) _carver.Heading = plan.Heading;

            // Riders look ahead on different frames from each other
            _probeIn = plan.Serial & 1;
            _nearest = float.MaxValue;
            _seen = 0f;

            _unloadedFor = 0f;
            _normal = Vector3.up;
            _avoid = 0f;
            _swerve = 0f;
            _burst = 1f;
            _playerDistance = float.MaxValue;
            _aheadOfPlayer = 0f;
            _closingSpeed = 0f;
            _fleeUntil = NpcLineGate.Never;
            _grudgeUntil = NpcLineGate.Never;
            _passArmed = true;
            _whooshArmed = true;
            _lastLine = NpcLineGate.Never;
            _bubbleUntil = NpcLineGate.Never;
            _request.Clear();
            _lean = 0f;
            _leanSign = 0f;
            _tuck = 0f;
            _lookYaw = 0f;
            _spin = 0f;
            _plantLeftAt = NpcLineGate.Never;
            _plantRightAt = NpcLineGate.Never;
            _gesture = NpcGesture.None;
            _gestureWeight = 0f;
            _queued = NpcGesture.None;

            _skin.sharedMesh = mesh;
            _skin.sharedMaterials = materials;
            _skin.localBounds = BodyBounds;

            // A pooled body may last have been a mugged mogul's, mid-somersault
            _rig.localPosition = Vector3.zero;
            _rig.localRotation = Quaternion.identity;
            Fit(info);

            _active = true;
            gameObject.SetActive(true);
            _hidden = true;
            SetHidden(false);
            OpenTrack();

            // Stand on the snow and take a pose before the first frame is drawn
            if (_director.TryGetGround(plan.X, plan.Z, out float ground, out Vector3 normal))
            {
                _normal = normal;
                PlaceRoot(ground);
            }
            _snapPose = true;
            Pose(Time.time, 0f, _director.PlayerPosition);
        }

        // A child is smaller all over; a snowmobile is a bigger thing to hit than a rider
        private void Fit(NpcArchetypeInfo info)
        {
            _size = info.Size;
            _rig.localScale = new Vector3(_size, _size, _size);

            // Someone sat on a sled is lower, too
            float height = info.IsSledder ? 1.3f : 1.9f;
            _collider.center = new Vector3(0f, 0.5f * height * _size, 0f);
            _collider.radius = (info.Style == NpcStyle.Snowmobile ? 0.8f : 0.5f) * _size;
            _collider.height = height * _size;
        }

        internal void Deactivate()
        {
            _active = false;
            _request.Clear();
            CloseTrack();
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            CloseTrack();
        }

        /// <summary>The world moved by delta (CourseOrigin): the rider goes with it.</summary>
        internal void Shift(Vector3 delta)
        {
            _carver.Z += delta.z;
            transform.position += delta;
        }

        #endregion

        #region Per frame

        internal void Tick(float dt, float now)
        {
            if (!_active) return;

            // The snow under the rider: while its chunk is not loaded it waits, then hides
            if (!_director.TryGetGround(_carver.X, _carver.Z, out _, out _))
            {
                _unloadedFor += dt;
                if (_unloadedFor > HideAfter) SetHidden(true);
                LiftTrack();
                return;
            }
            _unloadedFor = 0f;

            Vector3 player = _director.PlayerPosition;
            MeasurePlayer(player);
            if (_mugged)
            {
                TickMugged(dt, now, player);
                return;
            }
            if (IsSlipping)
            {
                TickSlipped(dt, now, player);
                return;
            }
            React(now, dt, player);
            if (_posted)
            {
                TickPosted(dt, now, player);
                return;
            }

            float desired = Steer(now, dt, player, out float slow);
            float target = TargetSpeed(now, dt) * slow;
            _carver.Step(dt, desired, target);
            float stopZ = CourseOrigin.WorldZ(_stopZ);
            if (_carver.Z > stopZ)
            {
                _carver.Z = stopZ;
                _carver.Speed = 0f;
            }

            _swerve = Mathf.MoveTowards(_swerve, 0f, dt * 1.1f);
            _burst = Mathf.MoveTowards(_burst, 1f, dt * 0.25f);

            // The next stretch of snow may be a chunk that is still loading: wait for it there
            if (!_director.TryGetGround(_carver.X, _carver.Z, out float ground, out Vector3 normal))
            {
                _unloadedFor += dt;
                LiftTrack();
                return;
            }

            _normal = Vector3.Slerp(_normal, normal, 1f - Mathf.Exp(-10f * dt));
            PlaceRoot(ground);
            if (_hidden) SetHidden(false);
            MarkTrack();

            Pose(now, dt, player);
        }

        /// <summary>Time to go: lost on an unloaded chunk, or too far from the player (but not mid-line).</summary>
        internal bool WantsToLeave(float now)
        {
            if (!_active) return false;
            if (_unloadedFor > GiveUpAfter) return true;
            if (now < _bubbleUntil) return false;

            // The business mogul waits at his stop line however far ahead: he leaves only once left behind
            // So does a patroller at a post: placed near the far end of what is kept, and never placed again
            if (_isMogul || _posted) return MogulRules.ShouldLeave(_aheadOfPlayer, _closingSpeed);
            return NpcSpawnRules.ShouldDespawn(_playerDistance, _aheadOfPlayer, _closingSpeed);
        }

        private void MeasurePlayer(Vector3 player)
        {
            Vector3 position = transform.position;
            _playerDistance = Vector3.Distance(position, player);
            _aheadOfPlayer = _carver.Z - player.z;

            // How fast the gap to the player shrinks: positive when catching up from behind
            float riderVz = Mathf.Cos(_carver.Heading) * _carver.Speed;
            float playerVz = _director.PlayerVelocity.z;
            _closingSpeed = _aheadOfPlayer < 0f ? riderVz - playerVz : playerVz - riderVz;
        }

        private void PlaceRoot(float ground)
        {
            Quaternion yaw = Quaternion.Euler(0f, _carver.Heading * Mathf.Rad2Deg, 0f);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, _normal) * yaw;

            // ground is smooth between the terrain's grid points, but the snow is drawn as flat
            // triangles: close to the player the skis or board are laid on those instead
            float height = _playerDistance < ContactRange ? RestHeight(ground, rotation * Vector3.forward) : ground;
            transform.SetPositionAndRotation(new Vector3(_carver.X, height, _carver.Z), rotation);
        }

        // Of the tail end, the middle and the nose end of the skis or board, the lowest touches
        // the drawn snow and none sinks into it
        private float RestHeight(float ground, Vector3 along)
        {
            float reach = _info != null ? NpcRig.RestReach(_info.Style) * _size : NpcRig.GearReach;
            float back = DrawnSnow(-reach, along, ground);
            float middle = DrawnSnow(0f, along, ground);
            float front = DrawnSnow(reach, along, ground);
            return NpcRig.RestHeight(back, middle, front, along.y * reach, ground);
        }

        // The drawn snow under the point offset metres along the gear; NaN where none is found
        private float DrawnSnow(float offset, Vector3 along, float ground)
        {
            float x = _carver.X + along.x * offset;
            float z = _carver.Z + along.z * offset;
            return _director.TryGetSnow(x, z, ground + along.y * offset, out float snow) ? snow : float.NaN;
        }

        private void SetHidden(bool hidden)
        {
            if (_hidden == hidden) return;
            _hidden = hidden;
            if (_skin != null) _skin.enabled = !hidden;
            if (_collider != null) _collider.enabled = !hidden;
            if (hidden) LiftTrack();
        }

        private void OpenTrack()
        {
            CloseTrack();
            _tracks = SnowTrackSystem.Instance;
            if (_tracks != null) _stroke = _tracks.OpenStroke(TrackProfile.NpcMinSpacing, TrackProfile.NpcMaxSpacing);
        }

        private void CloseTrack()
        {
            if (_tracks != null && _stroke >= 0) _tracks.CloseStroke(_stroke);
            _tracks = null;
            _stroke = -1;
        }

        private void LiftTrack()
        {
            if (_tracks != null && _stroke >= 0) _tracks.Lift(_stroke);
        }

        // Two ski lines, a board's groove, a snowmobile's belt or what a sled leaves, carved deeper the harder it turns; the track system
        // puts it on the snow as drawn and decides when to lay the next section
        private void MarkTrack()
        {
            if (_tracks == null || _stroke < 0 || _info == null) return;
            if (_aheadOfPlayer < -TrackBehind)
            {
                LiftTrack();
                return;
            }

            TrackLook look;
            switch (_info.Style)
            {
                case NpcStyle.Skier: look = TrackProfile.NpcSkis(_carver.TurnRate, _carver.Speed); break;
                case NpcStyle.Snowmobile: look = TrackProfile.NpcSnowmobile(_carver.TurnRate, _carver.Speed); break;
                case NpcStyle.Sled:
                case NpcStyle.Tube:
                case NpcStyle.Toboggan: look = TrackProfile.NpcSledder(_info.Style, _size, _carver.TurnRate, _carver.Speed); break;
                default: look = TrackProfile.NpcBoard(_carver.TurnRate, _carver.Speed); break;
            }
            _tracks.Mark(_stroke, new Vector3(_carver.X, transform.position.y, _carver.Z), _carver.Heading, look, true);
        }

        #endregion

        #region Riding

        private float Steer(float now, float dt, Vector3 player, out float slow)
        {
            slow = 1f;
            UpdateLane(dt);

            float preferSide = _lane.Centre >= _carver.X ? 1f : -1f;
            float playerAhead = player.z - _carver.Z;

            // Trees, rocks or park pieces ahead: hold the strongest recent swerve and let it ease
            // off, so the rider does not wobble round a trunk; slow down when one is very close
            float bias = LookOut(preferSide);
            _avoid = Mathf.Abs(bias) >= Mathf.Abs(_avoid) ? bias : Mathf.MoveTowards(_avoid, 0f, dt * 2.5f);
            if (_nearest < 4f) slow = 0.75f;

            // On its way round a crag it does nothing else but keep off what stands in the way
            if (_detour.Active) return _detour.Heading(_carver.X, CourseOrigin.CourseZ(_carver.Z)) + _avoid;

            // Never through the player: give way to them ahead, sidestep them coming from behind.
            // The business mogul gives way to nobody: he is there to be caught.
            float nudge = _avoid + _swerve + _director.Separation(this, preferSide);
            if (!_isMogul)
            {
                float dx = player.x - _carver.X;
                nudge += NpcSteering.GiveWay(dx, playerAhead, 2.6f, 14f, preferSide);
                nudge += 0.6f * NpcSteering.GiveWay(dx, -playerAhead, 2f, 8f, preferSide);
            }
            if (now < _fleeUntil) nudge += NpcSteering.FleeBias(_threatX, _threatDistance, FearRange + 15f, preferSide);

            // Between trees or walls it moves over inside its line and never out of it
            if (_onLine) return _carver.CarveHeading(LaneAhead(), nudge);

            // An overtaker lines up to pass close beside the player, then carves on
            float desired = _overtaking && playerAhead > -6f && playerAhead < 45f
                ? _carver.HeadingToward(player.x + _passSide * 4.5f)
                : _carver.CarveHeading(LaneAhead());
            return desired + nudge;
        }

        private float TargetSpeed(float now, float dt)
        {
            // The business mogul keeps under the player's speed and never over his own top speed,
            // a scare or a snowball's burst included, and pulls up at his own stop line
            if (_isMogul)
            {
                float mogul = MogulRules.TargetSpeed(_director.PlayerSpeed, _aheadOfPlayer);
                if (now < _fleeUntil) mogul = mogul * 1.3f + 2f;
                mogul = Mathf.Min(mogul * _burst, MogulRules.TopSpeed);
                return Mathf.Min(mogul, NpcSteering.StoppingSpeed(_carver.Z, CourseOrigin.WorldZ(_stopZ), 3f));
            }

            // Overtakers ease to cruising speed once they are well past the player
            if (_overtaking && _aheadOfPlayer > 25f) _overtaking = false;
            if (!_overtaking && _factor > _cruiseFactor && _aheadOfPlayer > 0f)
            {
                _factor = Mathf.MoveTowards(_factor, _cruiseFactor, dt * 0.06f);
            }

            // Well ahead it eases off for the player to catch up, unless it is running from the Sasquatch
            float target = NpcSteering.TargetSpeed(_director.PlayerSpeed, _factor);
            if (now < _fleeUntil) target = Mathf.Min(NpcSteering.MaxSpeed, target * 1.3f + 2f);
            else target *= NpcSpawnRules.WaitFactor(_aheadOfPlayer);
            target = Mathf.Min(target * _burst, _topSpeed);

            // Pull up at the bottom of the snow, short of the glacier, or at the end of its zone
            return Mathf.Min(target, NpcSteering.StoppingSpeed(_carver.Z, CourseOrigin.WorldZ(_stopZ), 3f));
        }

        // Which lane to carve: the line of a high-country zone, a groomed run near the rider, else its own
        // line over open snow, and round any crag that stands in it
        private void UpdateLane(float dt)
        {
            _laneTimer -= dt;
            if (_detour.Active)
            {
                _homeX = _detour.X;
                if (!_lane.OnRun) _lane.Centre = _homeX;
            }
            else if (!_lane.OnRun)
            {
                // Over open snow the line follows the rider slowly, so a swerve round a tree sticks
                _homeX = Mathf.MoveTowards(_homeX, _carver.X, dt * 0.5f);
                _lane.Centre = _homeX;
            }
            if (_laneTimer > 0f) return;
            _laneTimer = LaneRefresh;

            _onLine = _director.TryGetLine(_carver.X, _carver.Z, _carver.Z + _carver.LookAhead, out float line, out float swing);
            if (_onLine)
            {
                _detour.Clear();
                _lane = new NpcLane(line, swing + NpcSteering.EdgeMargin, true);
                return;
            }

            if (_director.TryGetRun(_carver.X, _carver.Z + _carver.LookAhead, out float centre)
                && Mathf.Abs(_carver.X - centre) < 40f)
            {
                _detour.Clear();
                _lane = new NpcLane(centre, (float)RunLayout.HalfWidth, true);
                return;
            }

            _director.LookForCrags(_detour, _carver, _homeX);

            if (_lane.OnRun) _homeX = _carver.X;
            _lane = new NpcLane(_homeX, 28f, false);
        }

        private NpcLane LaneAhead()
        {
            if (!_lane.OnRun) return _lane;
            if (_onLine)
            {
                return _director.TryGetLine(_carver.X, _carver.Z, _carver.Z + _carver.LookAhead, out float line, out _)
                    ? new NpcLane(line, _lane.HalfWidth, true)
                    : _lane;
            }
            return _director.TryGetRun(_carver.X, _carver.Z + _carver.LookAhead, out float centre)
                ? new NpcLane(centre, _lane.HalfWidth, true)
                : _lane;
        }

        // The look ahead costs a few sphere casts, so it is not taken every frame: in between the last one stands
        private float LookOut(float preferSide)
        {
            if (_probeIn-- > 0) return _seen;
            _probeIn = _playerDistance < ProbeNear ? 1 : 3;
            _seen = AvoidTrees(preferSide, out _nearest);
            return _seen;
        }

        private float AvoidTrees(float preferSide, out float nearest)
        {
            nearest = float.MaxValue;
            RaycastHit[] hits = _director.Hits;
            if (hits == null) return 0f;

            float heading = _carver.Heading;
            var flat = new Vector3(Mathf.Sin(heading), 0f, Mathf.Cos(heading));
            var right = new Vector3(flat.z, 0f, -flat.x);
            float range = NpcSteering.ProbeRange(_carver.Speed);
            Vector3 origin = transform.position + Vector3.up * NpcSteering.ProbeHeight;

            // The probe runs down the snow in a few straight legs, each ending at the same height
            // over the snow, so it stays low enough for rocks on a steep pitch and over a roller.
            // The first leg that meets something holds the nearest thing ahead.
            Vector3 from = origin;
            for (int leg = 0; leg < NpcSteering.ProbeLegs; leg++)
            {
                float reach = NpcSteering.ProbeLegEnd(range, leg);
                float x = _carver.X + flat.x * reach;
                float z = _carver.Z + flat.z * reach;
                if (!_director.TryGetHeight(x, z, out float snow)) break;

                var to = new Vector3(x, snow + NpcSteering.ProbeHeight, z);
                Vector3 path = to - from;
                float length = path.magnitude;
                if (length < 0.01f) break;
                Vector3 direction = path / length;

                int count = Physics.SphereCastNonAlloc(from, NpcSteering.ProbeRadius, direction, hits, length,
                    ObstacleMask, QueryTriggerInteraction.Ignore);
                bool any = false;
                float lateral = 0f;
                float best = range;
                for (int i = 0; i < count; i++)
                {
                    RaycastHit hit = hits[i];
                    Collider collider = hit.collider;
                    if (collider == null || NpcDirector.IsSnow(collider)) continue;

                    // The crag or cabin it is already on its way round
                    if (_detour.Active && _director.IsCrag(hit.point)) continue;

                    // How far along the heading the probe got before it met this
                    Vector3 point = hit.point;
                    Vector3 centre = from + direction * hit.distance;
                    if (hit.distance <= 0f)
                    {
                        // Already touching it: steer away from its middle
                        point = collider.bounds.center;
                        centre = from;
                    }
                    float distance = Mathf.Max(0f, Vector3.Dot(centre - origin, flat));
                    if (distance < best || !any)
                    {
                        best = distance;
                        lateral = Vector3.Dot(point - origin, right);
                        any = true;
                    }
                }

                if (any)
                {
                    nearest = best;
                    return NpcSteering.AvoidObstacle(best, lateral, range, preferSide);
                }
                from = to;
            }

            return 0f;
        }

        #endregion

        #region Reactions

        private void React(float now, float dt, Vector3 player)
        {
            // The Sasquatch: a scared line, flailing arms, and run
            if (_director.SasquatchActive)
            {
                Vector3 beast = _director.SasquatchPosition;
                float dx = beast.x - _carver.X;
                float dz = beast.z - _carver.Z;
                float distance = Mathf.Sqrt(dx * dx + dz * dz);
                if (distance < FearRange && !(_info.IsPatrol && _director.PatrolStandsUpToIt))
                {
                    if (now >= _fleeUntil)
                    {
                        RequestLine(NpcMood.Scared, now);
                        SetGesture(NpcGesture.Flail, 1.8f, 1f, now);
                    }
                    _fleeUntil = now + FleeSeconds;
                    _threatX = dx;
                    _threatDistance = distance;
                }
            }

            // Close passes: a swish and maybe a word
            bool moving = _carver.Speed > 4f || _director.PlayerSpeed > 4f;
            if (_playerDistance < WhooshRange)
            {
                if (_whooshArmed && moving)
                {
                    _whooshArmed = false;
                    Play(ToyCue.NpcWhoosh);
                }
            }
            else if (_playerDistance > WhooshRange + 8f)
            {
                _whooshArmed = true;
            }

            if (_playerDistance < PassRange)
            {
                if (_passArmed)
                {
                    _passArmed = false;
                    OnPass(now, player);
                }
            }
            else if (_playerDistance > PassRange + 10f)
            {
                _passArmed = true;
            }

            // The business mogul hails the player coming up behind him, once
            if (_isMogul && !_hailed && _aheadOfPlayer > 0f && _playerDistance < HailRange)
            {
                _hailed = true;
                RequestLine(NpcMood.Chatter, now);
            }

            TrySpeak(now);
        }

        private void OnPass(float now, Vector3 player)
        {
            float side = SideToward(player);
            if (now < _grudgeUntil)
            {
                SetGesture(NpcGesture.FistShake, 2f, side, now);
                if (_director.Roll(NpcDirector.SaltChance) < 0.7) RequestLine(NpcMood.Angry, now);
                return;
            }

            if (now < _fleeUntil) return;
            if (_carver.Speed < 2f) SetGesture(NpcGesture.Wave, 2.2f, side, now);
            if (_director.Roll(NpcDirector.SaltChance) < 0.5) RequestLine(NpcMood.Chatter, now);
        }

        /// <summary>
        /// A patroller turns the Sasquatch's head for a moment (the director has seen to that): it shouts at it
        /// at once, waving both arms.
        /// </summary>
        internal void Distract(string line, float now)
        {
            if (!_active || IsSlipping) return;
            SetGesture(NpcGesture.Flail, PatrolRules.DistractGesture, 1f, now);
            ShoutNow(line, NpcMood.Angry, now);
        }

        /// <summary>Hit by a snowball or a pellet: swerve off the shot's line, burst away, shout, and remember who did it.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!_active || _director == null) return false;

            float now = Time.time;
            float shotX = shot.Direction.x;
            float shooterDx = shot.ShooterPosition.x - _carver.X;
            float fallback = _director.Roll(NpcDirector.SaltSide) < 0.5 ? -1f : 1f;
            _swerve = NpcSteering.SwerveSide(shotX, shooterDx, fallback) * 0.85f;
            _burst = 1.35f;
            _grudgeUntil = now + GrudgeSeconds;

            // A mugged mogul mid-somersault is a curled ball: an arm out would swing through the snow
            bool rolling = (_mugged && now - _muggedAt < MogulRules.TumbleSeconds) || (IsSlipping && now - _slippedAt < SlipRules.SpinSeconds);
            if (!rolling)
            {
                float side = SideToward(shot.ShooterPosition);
                SetGesture(NpcGesture.Flinch, 0.3f, side, now);
                _queued = NpcGesture.FistShake;
                _queuedSeconds = 2.2f;
            }

            // The thrower leaves a target that reacts to show its own hit: a crunch or a tick
            // every time, and the snow (or chips of plastic) knocked off, flying on with the
            // rider. The angry line comes on top, when the slope is not too busy for it.
            PlayHit(shot);
            _director.Splat(shot, transform.forward * _carver.Speed);

            RequestLine(NpcMood.Angry, now);
            return true;
        }

        internal bool CanCheer(float now)
        {
            return _active && !_hidden && now >= _grudgeUntil && now >= _fleeUntil;
        }

        /// <summary>Near enough to the player for a line of its to be read.</summary>
        internal bool CanShout => _active && !_hidden && _playerDistance <= HearingRange;

        internal void Cheer(float now)
        {
            SetGesture(NpcGesture.Cheer, 1.4f, 1f, now);
        }

        /// <summary>Ask to say a line; it waits a moment if the slope is busy, and lapses if it stays busy.</summary>
        internal void RequestLine(NpcMood mood, float now)
        {
            if (!_active) return;
            _request.Offer(mood, now);
            TrySpeak(now);
        }

        private void TrySpeak(float now)
        {
            if (!_request.IsWaiting(now)) return;
            if (_hidden || _playerDistance > HearingRange || _director.Quiet)
            {
                _request.Clear();
                return;
            }

            NpcLineGate gate = _director.Gate;
            if (!gate.IsOpen(now, _lastLine)) return;

            NpcMood mood = _request.Mood;
            _request.Clear();
            string line = _director.PickLine(_info.Kind, mood);
            if (string.IsNullOrEmpty(line)) return;

            gate.Spoke(now);
            _lastLine = now;
            _bubbleUntil = now + BubbleSeconds;
            Shout(line, mood);
        }

        private void Shout(string line, NpcMood mood)
        {
            if (_director.Muted) return;

            // The listeners (bubbles, voices) belong to others: a fault there must not stop the riders
            try
            {
                ShoutMood shoutMood = ToShoutMood(mood);
                var tint = new Color(_info.R, _info.G, _info.B);
                ToyEvents.Shout(new ShoutInfo(transform, line, shoutMood, tint, (_info.IsSledder ? LowBubbleHeight : BubbleHeight) * _size, BubbleSeconds));
                ToyAudio.Shout(transform.position + transform.up * (1.6f * _size), _info.Voice, shoutMood);
            }
            catch (Exception e)
            {
                _director.Mute(e);
            }
        }

        private void Play(ToyCue cue)
        {
            if (_director.Muted || _director.Quiet) return;
            try
            {
                ToyAudio.PlayAt(cue, transform.position + transform.up, 1f);
            }
            catch (Exception e)
            {
                _director.Mute(e);
            }
        }

        // The impact, as loud as the thrower makes a hit on anything else: softer further off
        private void PlayHit(in ShotInfo shot)
        {
            if (_director.Muted) return;
            try
            {
                ToyCue cue = ToyAudio.HitOf(shot.Ammo);
                float volume = Mathf.Lerp(0.7f, 0.12f, Mathf.Clamp01(_playerDistance / 90f));
                ToyAudio.PlayAt(cue, shot.Point, volume);
            }
            catch (Exception e)
            {
                _director.Mute(e);
            }
        }

        private static ShoutMood ToShoutMood(NpcMood mood)
        {
            switch (mood)
            {
                case NpcMood.Cheer: return ShoutMood.Cheer;
                case NpcMood.Angry: return ShoutMood.Angry;
                case NpcMood.Scared: return ShoutMood.Scared;
                default: return ShoutMood.Chatter;
            }
        }

        // -1 when the point is on the rider's left, +1 on its right
        private float SideToward(Vector3 point)
        {
            return transform.InverseTransformPoint(point).x >= 0f ? 1f : -1f;
        }

        #endregion

        #region The patrol's posts

        // Posted, a patroller stands where it was put: it waves at the player from a way off and calls out
        // what is below once they are close enough to read it. It ducks, scares and cheers as the riders do.
        private void TickPosted(float dt, float now, Vector3 player)
        {
            if (!_director.TryGetGround(_carver.X, _carver.Z, out float ground, out Vector3 normal)) return;

            // The snow it stands on may only now have been drawn in full
            _normal = Vector3.Slerp(_normal, normal, 1f - Mathf.Exp(-10f * dt));
            PlaceRoot(ground);
            if (_hidden) SetHidden(false);

            if (_aheadOfPlayer > 0f && !_director.Quiet)
            {
                if (!_waved && _playerDistance < PatrolRules.PostWave)
                {
                    _waved = true;
                    SetGesture(NpcGesture.Wave, 4f, SideToward(player), now);
                }
                if (!_called && _playerDistance < PatrolRules.PostCall && now >= _fleeUntil && now >= _grudgeUntil)
                {
                    _called = true;
                    ShoutNow(NpcLines.GetPost(_post, _director.PostLine()), NpcMood.Chatter, now);
                }
            }

            Pose(now, dt, player);
        }

        #endregion

        #region The business mogul

        // The dent he leaves sitting in the snow: metres along and across, how deep, how long it lasts
        private const float SeatLength = 1.6f;
        private const float SeatWidth = 0.9f;
        private const float SeatStrength = 0.8f;
        private const float SeatLife = 90f;

        /// <summary>
        /// Mugged by the player: his skis come off (muggedBody, the same surfaces on the same
        /// materials), he curls up, somersaults once and sits in the snow; his shout goes out at once.
        /// Only the business mogul, once.
        /// </summary>
        internal void Mug(float now, Mesh muggedBody, Material[] muggedMaterials, string line)
        {
            if (!_active || !_isMogul || _mugged) return;

            _mugged = true;
            _muggedAt = now;
            _sat = false;
            if (muggedBody != null && muggedMaterials != null)
            {
                _skin.sharedMesh = muggedBody;
                _skin.sharedMaterials = muggedMaterials;
            }
            LiftTrack();

            // A curled ball: no arms out, nothing to flee, a grudge against the player
            _grudgeUntil = now + GrudgeSeconds;
            _fleeUntil = NpcLineGate.Never;
            _swerve = 0f;
            _burst = 1f;
            _tuck = 0f;
            _gesture = NpcGesture.None;
            _gestureWeight = 0f;
            _queued = NpcGesture.None;

            Play(ToyCue.SnowmanTopple);
            _director.GoldBurst(transform.position + transform.up * 0.3f, transform.forward * _carver.Speed);
            ShoutNow(line, NpcMood.Angry, now);
        }

        // Mugged: no steering and no reactions; he slides on along his heading, somersaults once,
        // sits down and shakes his fist at the player
        private void TickMugged(float dt, float now, Vector3 player)
        {
            float t = now - _muggedAt;
            _carver.Speed = MogulRules.TumbleSpeed(_carver.Speed, t, dt);
            _carver.Step(dt, _carver.Heading, _carver.Speed);
            float stopZ = CourseOrigin.WorldZ(_stopZ);
            if (_carver.Z > stopZ)
            {
                _carver.Z = stopZ;
                _carver.Speed = 0f;
            }

            if (!_director.TryGetGround(_carver.X, _carver.Z, out float ground, out Vector3 normal))
            {
                _unloadedFor += dt;
                return;
            }

            _normal = Vector3.Slerp(_normal, normal, 1f - Mathf.Exp(-10f * dt));
            PlaceRoot(ground);
            if (_hidden) SetHidden(false);
            Tumble(t);

            if (!_sat && t >= MogulRules.TumbleSeconds)
            {
                _sat = true;
                StampSeat();
                SetGesture(NpcGesture.FistShake, MogulRules.FistSeconds, SideToward(player), now);
            }

            TrySpeak(now);
            Pose(now, dt, player);
        }

        // The somersault: the rig (the bones' parent and the skin's root bone) turns once forward
        // (+X: the head goes over the skis) about MogulRules' pivot, lifted at the middle of the turn
        private void Tumble(float t)
        {
            if (t >= MogulRules.TumbleSeconds)
            {
                _rig.localRotation = Quaternion.identity;
                _rig.localPosition = Vector3.zero;
                return;
            }

            var pivot = new Vector3(0f, MogulRules.PivotHeight, MogulRules.PivotForward);
            Quaternion roll = Quaternion.AngleAxis(MogulRules.TumbleAngle(t), Vector3.right);
            _rig.localRotation = roll;
            _rig.localPosition = pivot - roll * pivot + Vector3.up * MogulRules.TumbleLift(t);
        }

        // A line said now, whatever the gate says (the mugged shout); the slope's next line still
        // waits its usual gap after it
        private void ShoutNow(string line, NpcMood mood, float now)
        {
            if (string.IsNullOrEmpty(line) || _hidden) return;

            _request.Clear();
            _director.Gate.Spoke(now);
            _lastLine = now;
            _bubbleUntil = now + BubbleSeconds;
            Shout(line, mood);
        }

        private void StampSeat()
        {
            SnowTrackSystem tracks = SnowTrackSystem.Instance;
            if (tracks == null) return;
            tracks.Stamp(transform.position, _carver.Heading, SeatLength, SeatWidth, TrackKind.Slide, SeatStrength, SeatLife);
        }

        #endregion

        #region Something slippery

        /// <summary>
        /// Over something slippery: down on the seat, round twice while sliding on (a snowmobile goes round on its own
        /// belt and a sled on its runners, whoever sits on it holding on), a moment in the snow, up again and on. False for one who stands at a post, is not
        /// drawn, is as good as stopped, or is down already.
        /// </summary>
        internal bool Slip(float now)
        {
            if (!_active || _hidden || _mugged || _posted || IsSlipping || !(_carver.Speed > PeelRules.LeastSpeed)) return false;

            _slippedAt = now;
            _slipSide = _lean < 0f ? -1 : 1;
            _sat = false;
            LiftTrack();
            _swerve = 0f;
            _burst = 1f;
            _tuck = 0f;
            _overtaking = false;
            _gesture = NpcGesture.None;
            _gestureWeight = 0f;
            _queued = NpcGesture.None;
            RequestLine(NpcMood.Angry, now);
            return true;
        }

        // No steering and no reactions until they are up again; then the ride goes on from a standing start
        private void TickSlipped(float dt, float now, Vector3 player)
        {
            float t = now - _slippedAt;
            _carver.Speed = SlipRules.Slide(_carver.Speed, t, dt);
            _carver.Step(dt, _carver.Heading, _carver.Speed);
            float stopZ = CourseOrigin.WorldZ(_stopZ);
            if (_carver.Z > stopZ) _carver.Z = stopZ;

            // Over snow that is still loading they wait, as when they ride
            if (_director.TryGetGround(_carver.X, _carver.Z, out float ground, out Vector3 normal))
            {
                _normal = Vector3.Slerp(_normal, normal, 1f - Mathf.Exp(-10f * dt));
                PlaceRoot(ground);
                if (_hidden) SetHidden(false);
            }
            else
            {
                _unloadedFor += dt;
            }

            if (t >= SlipRules.RiderSeconds)
            {
                _slippedAt = NpcLineGate.Never;
                _rig.localRotation = Quaternion.identity;
                _homeX = _carver.X;
            }
            else
            {
                _rig.localRotation = Quaternion.Euler(0f, SlipRules.Turned(t, _slipSide), 0f);
                if (!_sat && t >= SlipRules.SpinSeconds)
                {
                    _sat = true;
                    if (!_info.IsSeated) StampSeat();
                }
            }

            TrySpeak(now);
            Pose(now, dt, player);
        }

        #endregion

        #region Body language

        private static int Rank(NpcGesture gesture)
        {
            switch (gesture)
            {
                case NpcGesture.Flinch: return 5;
                case NpcGesture.FistShake: return 4;
                case NpcGesture.Flail: return 3;
                case NpcGesture.Cheer: return 2;
                case NpcGesture.Wave: return 1;
                default: return 0;
            }
        }

        private void SetGesture(NpcGesture gesture, float seconds, float side, float now)
        {
            bool busy = _gesture != NpcGesture.None && now < _gestureUntil;
            if (busy && Rank(gesture) < Rank(_gesture)) return;

            _gesture = gesture;
            _gestureUntil = now + seconds;
            _gestureSide = side;
            _queued = NpcGesture.None;
        }

        private void UpdateGesture(float now, float dt)
        {
            bool live = _gesture != NpcGesture.None && now < _gestureUntil;
            if (!live && _queued != NpcGesture.None)
            {
                _gesture = _queued;
                _gestureUntil = now + _queuedSeconds;
                _queued = NpcGesture.None;
                live = true;
            }

            _gestureWeight = Mathf.MoveTowards(_gestureWeight, live ? 1f : 0f, dt * 6f);
            if (!live && _gestureWeight <= 0f) _gesture = NpcGesture.None;
        }

        private void Pose(float now, float dt, Vector3 player)
        {
            UpdateGesture(now, dt);

            // Lean from how hard it is turning; a new turn plants the inside pole
            float leanTarget = NpcSteering.LeanFor(_carver.Speed, _carver.TurnRate);
            _lean = dt > 0f ? Mathf.Lerp(_lean, leanTarget, 1f - Mathf.Exp(-8f * dt)) : leanTarget;
            float sign = _lean > 0.08f ? 1f : _lean < -0.08f ? -1f : _leanSign;
            if (sign != _leanSign)
            {
                if (sign > 0f) _plantRightAt = now;
                else if (sign < 0f) _plantLeftAt = now;
                _leanSign = sign;
            }

            // Skiers tuck when running fast and straight
            float tuckTarget = _info.IsSkier
                ? Mathf.Clamp01((_carver.Speed - NpcPose.TuckFrom) / NpcPose.TuckRange) * Mathf.Clamp01(1f - Mathf.Abs(_lean) / 0.35f)
                : 0f;
            _tuck = Mathf.MoveTowards(_tuck, tuckTarget, dt * 1.5f);

            // A tube never stops turning while it slides, a little quicker in a bend
            if (_info.Style == NpcStyle.Tube)
            {
                float round = TubeTurn * _passSide * Mathf.Clamp01(_carver.Speed / 6f) + 0.8f * _carver.TurnRate;
                _spin = Mathf.Repeat(_spin + round * dt, 2f * Mathf.PI);
            }

            // Look at the player while talking, gesturing, holding a grudge or passing close
            bool engaged = now - _lastLine < BubbleSeconds || _gestureWeight > 0.1f
                || (now < _grudgeUntil && _playerDistance < 30f) || _playerDistance < 12f;
            float lookTarget = 0f;
            if (engaged)
            {
                // Clamped before easing, so a player straight behind never flips the head across
                Vector3 local = transform.InverseTransformPoint(player);
                lookTarget = Mathf.Clamp(Mathf.Atan2(local.x, local.z), -1.4f, 1.4f);
            }
            _lookYaw = dt > 0f ? Mathf.MoveTowards(_lookYaw, lookTarget, dt * 5f) : lookTarget;

            if (!_snapPose && !(_playerDistance < 45f || (_skin.isVisible && _playerDistance < PoseRange))) return;

            float pump = 0.06f * Mathf.Sin(_carver.Phase * 2f);
            _poseInput.Style = _info.Style;
            _poseInput.Goofy = _goofy;
            _poseInput.Lean = _lean;
            _poseInput.Crouch = Mathf.Clamp01(_info.Crouch + 0.3f * Mathf.Abs(_lean) / NpcSteering.MaxLean + 0.15f * _tuck + pump);
            _poseInput.Tuck = _tuck;
            _poseInput.Stand = 1f - Mathf.Clamp01(_carver.Speed / 3f);
            _poseInput.Time = now;
            _poseInput.PlantLeft = Plant(now - _plantLeftAt);
            _poseInput.PlantRight = Plant(now - _plantRightAt);
            _poseInput.Gesture = _gesture;
            _poseInput.GestureWeight = _gestureWeight;
            _poseInput.GestureSide = _gestureSide;
            _poseInput.LookYaw = _lookYaw;
            _poseInput.Wobble = _info.Wobble;
            _poseInput.Spin = _spin;
            _poseInput.Down = _mugged ? MogulRules.Curl(now - _muggedAt)
                : IsSlipping && !_info.IsSeated ? SlipRules.Down(now - _slippedAt) : 0f;
            _pose.Solve(_poseInput);

            ApplyPose(dt);
        }

        private static float Plant(float since)
        {
            if (since < 0f || since > PlantSeconds) return 0f;
            return Mathf.Sin(since / PlantSeconds * Mathf.PI);
        }

        private void ApplyPose(float dt)
        {
            // A light filter takes the pop out of a gesture changing; a new rider snaps straight in
            float blend = _snapPose || dt <= 0f ? 1f : 1f - Mathf.Exp(-20f * dt);
            _snapPose = false;

            for (int i = 0; i < _bones.Length; i++)
            {
                Vec3 p = _pose.Position[i];
                Vec3 a = _pose.Axis[i];
                Vec3 f = _pose.Front[i];
                var position = new Vector3(p.X, p.Y, p.Z);
                Quaternion rotation = Quaternion.LookRotation(new Vector3(f.X, f.Y, f.Z), new Vector3(a.X, a.Y, a.Z));

                Transform bone = _bones[i];
                if (blend < 1f)
                {
                    position = Vector3.Lerp(bone.localPosition, position, blend);
                    rotation = Quaternion.Slerp(bone.localRotation, rotation, blend);
                }
                bone.localPosition = position;
                bone.localRotation = rotation;
            }
        }

        #endregion
    }
}
