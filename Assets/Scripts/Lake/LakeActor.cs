using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Npc;
using Shredsquatch.Procedural;
using Shredsquatch.Toys;

namespace Shredsquatch.Lake
{
    /// <summary>
    /// The body of somebody on the lake's ice, a skater or a hockey player: LakeLifeDirector says where they are
    /// and how they hold themselves, this shows it, turns their head to the rider, and lets them wave, laugh, cheer and
    /// talk. Its only collider is a trigger that snowballs find; running into them is the director's to judge.
    /// Nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LakeActor : MonoBehaviour, IShotTarget, IMovingTarget
    {
        /// <summary>A line can be read from this near (m).</summary>
        public const float HearingRange = 45f;

        private const float BubbleHeight = 2.15f, BubbleSeconds = 2.5f, LookRange = 40f, WaveRange = 34f;

        // The words of one who has just got up wait for their turn longer than the rest
        private const float UpPatience = 5f, HearingUp = 80f;

        private static readonly string[] BoneNames = Enum.GetNames(typeof(NpcBone));

        private readonly NpcPose _pose = new NpcPose();
        private LakeLifeDirector _director;
        private SkinnedMeshRenderer _skin;
        private CapsuleCollider _hit;
        private Transform[] _bones;

        private bool _active, _shown, _snapPose, _small;
        private float _size = 1f, _lookYaw, _riderDistance = float.PositiveInfinity;
        private Color _tint = Color.white;
        private int _voice;
        private LakeCast _cast;
        private Vector3 _velocity;

        private NpcGesture _gesture, _held;
        private float _gestureUntil, _gestureWeight, _gestureSide = 1f, _laughUntil, _cheerUntil;
        private bool _greeted;

        private bool _asking;
        private LakeMoment _moment;
        private float _askUntil, _lastLine = NpcLineGate.Never, _spokeAt = NpcLineGate.Never;
        private uint _rng = 1u;

        public bool IsActive => _active;

        /// <summary>Drawn, and there for snowballs and for the rider: not where the ice is not built yet.</summary>
        public bool IsShown => _active && _shown;

        public LakeCast Cast => _cast;

        internal float Size => _size;
        internal float RiderDistance => _riderDistance;

        public Vector3 Velocity => _active ? _velocity : Vector3.zero;

        /// <summary>On skates they keep their pace over the ice, which is as good as flat.</summary>
        public bool GoesLikeABoard => false;

        internal void Build(LakeLifeDirector director)
        {
            _director = director;
            gameObject.layer = 0;
            _skin = SkinnedBodyBuilder.CreateRenderer(transform, BoneNames, false, out _, out _bones);
            _skin.localBounds = NpcRider.BodyBounds;

            _hit = gameObject.AddComponent<CapsuleCollider>();
            _hit.isTrigger = true;
            _hit.radius = 0.42f;
            _hit.height = 1.75f;
            _hit.center = new Vector3(0f, 0.88f, 0f);
            Show(false);
        }

        /// <summary>Becomes somebody.</summary>
        internal void Appear(int look, LakeCast cast, bool small, Mesh mesh, Material material, bool shadows, uint seed)
        {
            RinkLooks.Look l = RinkLooks.Get(look);
            _cast = cast;
            _small = small;
            _size = l.Size;
            _voice = l.Voice;
            ArtColor tint = l.Tone(PersonTone.Top);
            _tint = new Color(tint.R, tint.G, tint.B);
            _rng = seed | 1u;
            _skin.sharedMesh = mesh;
            _skin.sharedMaterial = material;
            _skin.localBounds = NpcRider.BodyBounds;
            _skin.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            _skin.receiveShadows = shadows;
            transform.localScale = new Vector3(_size, _size, _size);

            _active = true;
            _snapPose = true;
            _gesture = _held = NpcGesture.None;
            _gestureUntil = _gestureWeight = _laughUntil = _cheerUntil = _lookYaw = 0f;
            _greeted = _asking = false;
            _lastLine = NpcLineGate.Never;
            _riderDistance = float.PositiveInfinity;
            gameObject.SetActive(true);
            Show(false);
        }

        internal void Leave()
        {
            _active = false;
            Show(false);
            gameObject.SetActive(false);
        }

        /// <summary>The world moved under them (CourseOrigin.Shifted).</summary>
        internal void Shift(Vector3 delta)
        {
            transform.position += delta;
        }

        /// <summary>One frame: stood here on the ice (when it is built), facing yaw, tipped with it, holding themselves like this.</summary>
        internal void Tick(bool stands, Vector3 at, float yaw, float tip, Vector3 velocity, SkatePoseInput pose, bool inControl, float dt, float now)
        {
            if (stands != _shown)
            {
                Show(stands);
                _snapPose = true;
            }
            _velocity = velocity;
            _riderDistance = Vector3.Distance(at, _director.RiderPosition);
            if (!stands) return;

            transform.SetPositionAndRotation(at, Quaternion.Euler(tip * Mathf.Rad2Deg, 0f, 0f) * Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f));
            if (inControl) Greet(now);
            Pose(pose, yaw, inControl, dt, now);
            TrySpeak(now);
        }

        private void Show(bool shown)
        {
            _shown = shown;
            if (_skin != null) _skin.enabled = shown;
            // Off, no throw looks for them
            if (_hit != null) _hit.enabled = shown;
        }

        #region Manners

        // Somebody comes by: once each time they are met
        private void Greet(float now)
        {
            if (_greeted || _riderDistance > WaveRange || _director.Quiet) return;
            _greeted = true;
            if (_cast == LakeCast.Player || _cast == LakeCast.Goalie)
            {
                // They have a game on: a word from one of them, and no waving
                if (Next01() < 0.3f) Ask(LakeMoment.Hello, now);
                return;
            }
            if (Next01() < (_small ? 0.85f : 0.55f)) Gesture(NpcGesture.Wave, 2.2f, now);
            if (Next01() < 0.5f) Ask(LakeMoment.Hello, now);
        }

        internal void Gesture(NpcGesture gesture, float seconds, float now)
        {
            _gestureSide = Next01() < 0.5f ? -1f : 1f;
            _gesture = gesture;
            _gestureUntil = now + seconds;
        }

        /// <summary>Arms up; a hockey player's stick with them.</summary>
        internal void Cheer(float now)
        {
            _cheerUntil = now + 1.5f;
            Gesture(NpcGesture.Cheer, 1.5f, now);
        }

        /// <summary>A throw found them: they flinch and laugh. Nobody is hurt, cross or worth any points.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!IsShown || _director == null) return false;
            float now = Time.time;
            Gesture(NpcGesture.Flinch, 0.45f, now);
            _laughUntil = now + 2f;
            _director.Splat(shot);
            _director.Sound(shot.Ammo == AmmoKind.Pellet ? ToyCue.PelletHit : ToyCue.SnowballHit, shot.Point, 0.7f * (1f - 0.8f * Mathf.Clamp01(_riderDistance / 60f)));
            Ask(LakeMoment.Snowball, now);
            return true;
        }

        #endregion

        #region Words

        internal void Ask(LakeMoment moment, float now)
        {
            // The later in the list, the more there is to say
            if (_asking && now <= _askUntil && moment < _moment) return;
            _asking = true;
            _moment = moment;
            _askUntil = now + (moment == LakeMoment.Up ? UpPatience : NpcLineGate.WaitSeconds);
        }

        private void TrySpeak(float now)
        {
            if (!_asking) return;
            if (now > _askUntil || _riderDistance > (_moment == LakeMoment.Up ? HearingUp : HearingRange) || _director.Quiet)
            {
                _asking = false;
                return;
            }

            NpcLineGate gate = _director.Gate;
            if (!gate.IsOpen(now, _lastLine)) return;
            _asking = false;
            string line = _director.PickLine(_cast, _moment);
            if (string.IsNullOrEmpty(line)) return;
            gate.Spoke(now);
            _lastLine = _spokeAt = now;
            ShoutMood mood = _moment == LakeMoment.Hello || _moment == LakeMoment.Up ? ShoutMood.Chatter : _moment == LakeMoment.HeadsUp ? ShoutMood.Scared : ShoutMood.Cheer;
            _director.Say(new ShoutInfo(transform, line, mood, _tint, BubbleHeight * _size, BubbleSeconds), transform.position + Vector3.up * (1.5f * _size), _voice);
        }

        /// <summary>Their speech bubble is still up: it belongs to this body, whoever it is by now.</summary>
        internal bool IsTalking(float now) => now - _spokeAt < BubbleSeconds;

        #endregion

        #region Pose

        private void Pose(SkatePoseInput input, float yaw, bool inControl, float dt, float now)
        {
            if (_gesture != NpcGesture.None && now >= _gestureUntil)
            {
                bool laughs = _gesture == NpcGesture.Flinch && now < _laughUntil;
                _gesture = laughs ? _small ? NpcGesture.Cheer : NpcGesture.Wave : NpcGesture.None;
                if (laughs) _gestureUntil = _laughUntil;
            }

            // What the game has them do comes first; hands that hold somebody's, or a penguin, wave little
            if (input.Gesture == NpcGesture.None && inControl && input.Spin <= 0f && input.Glide <= 0f)
            {
                if (_gesture != NpcGesture.None) _held = _gesture;
                _gestureWeight = _snapPose ? 0f : Mathf.MoveTowards(_gestureWeight, _gesture != NpcGesture.None ? 1f : 0f, dt * 5f);
                input.Gesture = _gestureWeight > 0f ? _held : NpcGesture.None;
                input.GestureWeight = _gestureWeight;
                input.GestureSide = _gestureSide;
                if (now < _cheerUntil) input.StickUp = Mathf.Max(input.StickUp, _gestureWeight);
            }
            else _gestureWeight = 0f;
            input.LookYaw = Look(yaw, input.LookYaw, dt);
            _pose.Solve(input);

            float blend = _snapPose || dt <= 0f ? 1f : 1f - Mathf.Exp(-20f * dt);
            _snapPose = false;
            for (int i = 0; i < _bones.Length; i++)
            {
                Vec3 p = _pose.Position[i], a = _pose.Axis[i], f = _pose.Front[i];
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

        // The head turns to the rider when there is one near enough to look at
        private float Look(float yaw, float otherwise, float dt)
        {
            float target = otherwise;
            Vector3 to = _director.RiderPosition - transform.position;
            float toward = SkaterRules.Wrap(Mathf.Atan2(to.x, to.z) - yaw);
            if (_riderDistance < LookRange && _riderDistance > 0.5f && Mathf.Abs(toward) < 2.2f) target = Mathf.Clamp(toward, -1.15f, 1.15f);
            _lookYaw = _snapPose ? target : Mathf.Lerp(_lookYaw, target, 1f - Mathf.Exp(-6f * dt));
            return _lookYaw;
        }

        #endregion

        private float Next01()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return (_rng >> 8) * (1f / 16777216f);
        }
    }
}
