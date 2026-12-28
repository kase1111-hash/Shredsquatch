using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Audio;
using Shredsquatch.Core;
using Shredsquatch.Procedural;
using Shredsquatch.Toys;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The body of somebody in the town or the lodge: PersonMind says where they are and what they are at, this
    /// stands them on the snow (or the terrace), poses them, turns their head to the rider, and lets them wave,
    /// cheer and talk. Its only collider is a trigger that snowballs find: the rider goes through them, is never
    /// slowed, wrecked or paid for it, and they are soon on their feet again. Made and moved by PeopleDirector;
    /// nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PersonActor : MonoBehaviour, IShotTarget, IMovingTarget
    {
        /// <summary>A line can be read from this near (m).</summary>
        public const float HearingRange = 45f;

        private const float BubbleHeight = 2.15f, BubbleSeconds = 2.5f, SeatMost = 0.5f;
        private const float WaveRange = 30f, LookRange = 34f;
        private const float DeckLook = 3.2f, DeckRetry = 0.5f, DeckRefresh = 2f;

        // The hiker sees a rider sooner than anybody: a quick wave he is sorry for, and down he ducks as they pass
        private const float HikerWaveRange = 48f, HikerWaveSeconds = 1.3f, HikerDuckRange = 20f, HikerDuckSeconds = 1.4f;

        // What they say when they are up again waits for its turn longer than the rest: it is the point of it
        private const float UpPatience = 5f;

        private static readonly string[] BoneNames = Enum.GetNames(typeof(NpcBone));

        private readonly PersonMind _mind = new PersonMind();
        private readonly NpcPose _pose = new NpcPose();
        private PeopleDirector _director;
        private SkinnedMeshRenderer _skin;
        private CapsuleCollider _hit;
        private Transform _rig;
        private Transform[] _bones;

        private bool _active;
        private bool _shown;
        private bool _snapPose;
        private float _size = 1f;
        private Color _tint = Color.white;
        private float _deckY, _nextDeck;
        private bool _hasDeck, _inSomething;
        private float _lookYaw;
        private float _riderDistance = float.PositiveInfinity;
        private float _riderDz;

        // What the arms are at, and what comes next
        private NpcGesture _gesture, _ambient;
        private float _gestureUntil, _gestureWeight, _gestureSide = 1f;
        private bool _greeted;
        private float _duckFrom, _duck;

        // What Chris has to tell, and which part of it is next
        private readonly DogStoryTeller _story = new DogStoryTeller();

        // A line waiting for its turn
        private bool _asking;
        private PersonMoment _moment;
        private float _askUntil;
        private float _lastLine = NpcLineGate.Never;
        private float _spokeAt = NpcLineGate.Never;     // kept from one person to the next, with how long those words stay up
        private float _spokeFor = BubbleSeconds;

        public bool IsActive => _active;

        /// <summary>Drawn, and there for snowballs: not where the snow or their terrace is not built yet.</summary>
        public bool IsShown => _active && _shown;

        public PersonMind Mind => _mind;
        public PersonSpot Spot => _mind.Spot;
        public int Key => _mind.Spot.Key;
        internal float RiderDistance => _riderDistance;

        /// <summary>Knocked over, or up again with the words for it still to come.</summary>
        internal bool HasToGetUp => _active && (_mind.IsDown || (_asking && _moment == PersonMoment.Up));

        /// <summary>Their speech bubble is still up: it belongs to this body, whoever it is by now.</summary>
        internal bool IsTalking(float now) => now - _spokeAt < _spokeFor;

        /// <summary>Every bubble has been taken down (a run starts or is over): this body is free for whoever comes.</summary>
        internal void Hush() => _spokeAt = NpcLineGate.Never;

        public Vector3 Velocity => _active ? new Vector3(_mind.VX, 0f, _mind.VZ) : Vector3.zero;

        /// <summary>On their feet: they keep their pace across the ground, whatever the slope.</summary>
        public bool GoesLikeABoard => false;

        internal void Build(PeopleDirector director)
        {
            _director = director;
            gameObject.layer = 0;
            _skin = SkinnedBodyBuilder.CreateRenderer(transform, BoneNames, false, out _rig, out _bones);
            _skin.localBounds = NpcRider.BodyBounds;

            _hit = gameObject.AddComponent<CapsuleCollider>();
            _hit.isTrigger = true;
            _hit.radius = 0.42f;
            _hit.height = 1.75f;
            _hit.center = new Vector3(0f, 0.88f, 0f);
            Show(false);
        }

        /// <summary>Becomes whoever belongs at a spot.</summary>
        internal void Appear(in PersonSpot spot, Mesh mesh, Material material, bool shadows)
        {
            PersonLooks.Look look = PersonLooks.Get(spot.Look);
            _mind.Place(spot);
            _size = look.Size;
            ArtColor tint = look.Tone(PersonTone.Top);
            _tint = new Color(tint.R, tint.G, tint.B);
            _skin.sharedMesh = mesh;
            _skin.sharedMaterial = material;
            _skin.localBounds = NpcRider.BodyBounds;
            _skin.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            _skin.receiveShadows = shadows;
            transform.localScale = new Vector3(_size, _size, _size);

            _active = true;
            _snapPose = true;
            _hasDeck = false;
            _nextDeck = 0f;
            _gesture = _ambient = NpcGesture.None;
            _gestureUntil = _gestureWeight = 0f;
            _lookYaw = 0f;
            _greeted = _inSomething = false;
            _duckFrom = float.PositiveInfinity;
            _duck = 0f;
            _dive = 0f;
            _asking = false;
            _story.Reset();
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

        /// <summary>The world moved under them (CourseOrigin.Shifted): their place on the course has not.</summary>
        internal void Shift(Vector3 delta)
        {
            transform.position += delta;
            _deckY += delta.y;
        }

        internal void Tick(float dt, float now)
        {
            float x = (float)_mind.X, z = CourseOrigin.WorldZ(_mind.Z);
            Vector3 rider = _director.RiderPosition, velocity = _director.RiderVelocity;
            var world = new PersonWorld
            {
                RiderX = rider.x - x, RiderZ = rider.z - z, RiderY = rider.y - transform.position.y,
                RiderVX = velocity.x, RiderVZ = velocity.z,
                Riding = _shown && !_director.Quiet,
                RoadClear = _mind.Spot.Activity != PersonActivity.Cross || _director.RoadClear(_mind.Spot)
            };
            _mind.Step(dt, world);

            x = (float)_mind.X;
            z = CourseOrigin.WorldZ(_mind.Z);
            _riderDz = rider.z - z;
            _riderDistance = Vector2.Distance(new Vector2(rider.x, rider.z), new Vector2(x, z));

            bool stands = TryStand(x, z, now, out float floor);
            if (stands != _shown)
            {
                Show(stands);
                _snapPose = true;
            }
            if (!stands) return;

            // A child's boots hang clear of the ground when they sit
            float hang = Mathf.Max(0f, _mind.Spot.SeatHeight - SeatMost * _size) * _mind.Sit;
            transform.SetPositionAndRotation(new Vector3(x, floor + _mind.Spot.Lift + hang + _mind.Lift - Dive(dt), z), Quaternion.Euler(0f, _mind.Yaw * Mathf.Rad2Deg, 0f));

            React(now);
            Pose(dt, now);
            TrySpeak(now);
        }

        private const float DiveRange = 3.2f, DiveDepth = 0.95f;
        private float _dive;

        // In a hot spring nobody can hop aside: they hold their hat and duck under until the board has gone over
        private float Dive(float dt)
        {
            bool under = _mind.Spot.Resort && _mind.Spot.Activity == PersonActivity.Soak && _riderDistance < DiveRange && !_director.Quiet;
            if (under && _dive <= 0f)
            {
                _director.Sound(ToyCue.WaterBob, transform.position, 0.5f * Loudness);
                Ask(PersonMoment.Aside, Time.time, UpPatience);
            }
            _dive = Mathf.MoveTowards(_dive, under ? 1f : 0f, dt * (under ? 7f : 2f));
            return DiveDepth * _dive;
        }

        // The snow under them, or the terrace built over it; false until it is there
        private bool TryStand(float x, float z, float now, out float floor)
        {
            if (!_director.TryGetSnow(x, z, out floor))
            {
                _hasDeck = false;
                return false;
            }
            if (!_mind.Spot.Raised) return !(_mind.Spot.Hiker && _mind.Spot.Activity == PersonActivity.Stand && InSomething(x, floor, z, now));

            bool moving = _mind.Stage != PersonStage.Living;
            if (now >= _nextDeck || (moving && _hasDeck))
            {
                _hasDeck = _director.TryGetDeck(new Vector3(x, floor + DeckLook, z), DeckLook - 0.15f, out _deckY);
                _nextDeck = now + (_hasDeck ? DeckRefresh : DeckRetry);
            }
            floor = _deckY;
            return _hasDeck;
        }

        // The trees and rocks strewn about a chunk are only known once they stand there: rather no hiker than one
        // inside a trunk (what he hides behind, and any wall in town, is further off than this reaches)
        private bool InSomething(float x, float floor, float z, float now)
        {
            if (now < _nextDeck) return _inSomething;
            _nextDeck = now + DeckRetry;
            _inSomething = _mind.Stage == PersonStage.Living && _director.IsSolid(new Vector3(x, floor + 1f, z), 0.25f);
            return _inSomething;
        }

        private void Show(bool shown)
        {
            _shown = shown;
            if (_skin != null) _skin.enabled = shown;
            // Off, no throw looks for them
            if (_hit != null) _hit.enabled = shown;
        }

        #region Manners

        private void React(float now)
        {
            if (_mind.JustHopped)
            {
                Gesture(NpcGesture.Flail, PersonRules.HopSeconds + 0.25f, now);
                if (_mind.Next01() < 0.65f) Ask(PersonMoment.Aside, now);
                _director.Sound(ToyCue.NpcWhoosh, transform.position, 0.35f * Loudness);
            }
            if (_mind.JustTouched)
            {
                _gesture = NpcGesture.None;
                _director.Puff(transform.position + Vector3.up * 0.6f, _director.RiderVelocity);
                _director.Sound(ToyCue.SnowmanTopple, transform.position, 0.4f * Loudness);
                if (_mind.Spot.Hiker) _director.HikerFound(Key);
            }
            if (_mind.JustUp)
            {
                Gesture(NpcGesture.Wave, 1.8f, now);
                Ask(PersonMoment.Up, now, UpPatience);
            }

            if (_mind.Spot.Advice > 0) GiveTip(now);
            if (_mind.Spot.Story) TellStory(now);

            // Somebody comes by: once each time they are met
            bool hiker = _mind.Spot.Hiker;
            if (_greeted || !_mind.AtEase || _riderDistance > (hiker ? HikerWaveRange : WaveRange) || _riderDz > 2f || _director.Quiet) return;
            _greeted = true;
            if (hiker)
            {
                // Always: it is all a sharp eye has to go by
                _gestureSide = Vector3.Dot(_director.RiderPosition - transform.position, transform.right) < 0f ? -1f : 1f;
                Gesture(NpcGesture.Wave, HikerWaveSeconds, now);
                if (_mind.Next01() < 0.4f) Ask(PersonMoment.Hello, now);
                return;
            }
            PersonSpot spot = _mind.Spot;
            bool keen = spot.Activity == PersonActivity.Keeper || spot.Cast == PersonCast.Kid;
            if (_mind.Next01() < (keen ? 0.9f : 0.5f))
            {
                _gestureSide = _mind.Next01() < 0.5f ? -1f : 1f;
                Gesture(NpcGesture.Wave, 2.2f, now);
            }
            // At the top of the mountain the talking is left to those who have a tip; and Chris has something on his mind
            if (spot.Summit || spot.Story) return;
            if (_mind.Next01() < (keen ? 0.75f : 0.45f)) Ask(PersonMoment.Hello, now);
        }

        private float Loudness => 1f - 0.8f * Mathf.Clamp01(_riderDistance / 60f);

        internal bool CanCheer => IsShown && _mind.AtEase;

        internal void Cheer(float now)
        {
            Gesture(NpcGesture.Cheer, 1.5f, now);
        }

        /// <summary>A throw found them: they flinch, laugh and wave. Nobody is hurt, cross or worth any points.</summary>
        public bool OnShot(ShotInfo shot)
        {
            if (!IsShown || _director == null) return false;
            float now = Time.time;
            if (_mind.Stage == PersonStage.Living || _mind.Stage == PersonStage.Aside || _mind.Stage == PersonStage.Returning)
            {
                _gestureSide = Vector3.Dot(shot.ShooterPosition - transform.position, transform.right) < 0f ? -1f : 1f;
                Gesture(NpcGesture.Flinch, 0.45f, now);
                _laughUntil = now + 2f;
            }
            _director.Splat(shot);
            _director.Sound(ToyAudio.HitOf(shot.Ammo), shot.Point, 0.7f * Loudness);
            Ask(PersonMoment.Snowball, now);
            if (_mind.Spot.Hiker) _director.HikerFound(Key);
            return true;
        }

        private float _laughUntil;

        /// <summary>They walked over something slippery (PersonMind.Slip). Whoever looks for the hiker has not found him by it.</summary>
        internal bool Slip()
        {
            if (!IsShown || _director == null || !_mind.Slip()) return false;
            _gesture = NpcGesture.None;
            return true;
        }

        private void Gesture(NpcGesture gesture, float seconds, float now)
        {
            _gesture = gesture;
            _gestureUntil = now + seconds;
        }

        #endregion

        #region Words

        internal void Ask(PersonMoment moment, float now, float patience = NpcLineGate.WaitSeconds)
        {
            // The later in the list, the more there is to say; a cheer never cuts off one who has just got up
            if (_asking && now <= _askUntil && moment < _moment) return;
            _asking = true;
            _moment = moment;
            _askUntil = now + patience;
        }

        private void TrySpeak(float now)
        {
            if (!_asking) return;
            float reach = _moment == PersonMoment.Up ? PersonRules.BehindDown : HearingRange;
            if (now > _askUntil || _riderDistance > reach || _director.Quiet)
            {
                _asking = false;
                return;
            }

            NpcLineGate gate = _director.Gate;
            if (!gate.IsOpen(now, _lastLine)) return;

            _asking = false;
            string line = _director.PickLine(PersonLines.SpeakerOf(_mind.Spot), _moment);
            if (!string.IsNullOrEmpty(line)) Speak(line, ToShoutMood(PersonLines.Mood(_moment)), BubbleSeconds, now);
        }

        private void Speak(string line, ShoutMood mood, float seconds, float now)
        {
            _director.Gate.Spoke(now);
            _lastLine = _spokeAt = now;
            _spokeFor = seconds;
            var shout = new ShoutInfo(transform, line, mood, _tint, BubbleHeight * _size, seconds);
            _director.Say(shout, transform.position + Vector3.up * (1.5f * _size), PersonLooks.Get(_mind.Spot.Look).Voice);
        }

        // Somebody at the top of the mountain with something to tell a rider who sets off: with a wave, when it is their turn (AdviceClock)
        private void GiveTip(float now)
        {
            if (!_mind.AtEase || !_director.Gate.IsOpen(now, _lastLine)) return;
            string tip = _director.TipOf(_mind.Spot, -_riderDz, now);
            if (tip == null) return;
            _director.TipSaid(_mind.Spot, now);
            _gestureSide = Vector3.Dot(_director.RiderPosition - transform.position, transform.right) < 0f ? -1f : 1f;
            Gesture(NpcGesture.Wave, 2.2f, now);
            Speak(tip, ShoutMood.Chatter, AdviceClock.Seconds, now);
        }

        // Chris, to a rider who has stopped on his rug. It does not wait for the others to have finished: it is what the rider stopped for
        private void TellStory(float now)
        {
            if (!_mind.AtEase || _director.Quiet) return;
            bool on = _director.OnRugOf(_mind.Spot, transform.position.y, out bool slowly);
            string line = _story.Step(on, slowly, _director.StoryStep, now);
            if (line == null) return;

            bool thanks = line == DogStory.Thanks;
            _asking = false;
            _gestureSide = Vector3.Dot(_director.RiderPosition - transform.position, transform.right) < 0f ? -1f : 1f;
            Gesture(thanks ? NpcGesture.Cheer : NpcGesture.Talk, thanks ? 1.8f : DogStory.Seconds, now);
            Speak(line, thanks ? ShoutMood.Cheer : ShoutMood.Chatter, DogStory.Seconds, now);
            _director.StoryTold();
        }

        private static ShoutMood ToShoutMood(NpcMood mood)
        {
            switch (mood)
            {
                case NpcMood.Cheer: return ShoutMood.Cheer;
                case NpcMood.Scared: return ShoutMood.Scared;
                default: return ShoutMood.Chatter;
            }
        }

        #endregion

        #region Pose

        private void Pose(float dt, float now)
        {
            PersonSpot spot = _mind.Spot;
            if (_gesture != NpcGesture.None && now >= _gestureUntil)
            {
                bool laughs = _gesture == NpcGesture.Flinch && now < _laughUntil;
                _gesture = laughs ? spot.Cast == PersonCast.Kid ? NpcGesture.Cheer : NpcGesture.Wave : NpcGesture.None;
                if (laughs) _gestureUntil = _laughUntil;
            }

            NpcGesture gesture = _gesture;
            if (gesture == NpcGesture.None && _mind.AtEase) gesture = Ambient(spot, now);
            if (gesture != NpcGesture.None) _ambient = gesture;
            // The last one is let go of slowly rather than dropped
            _gestureWeight = _snapPose ? (gesture != NpcGesture.None ? 1f : 0f) : Mathf.MoveTowards(_gestureWeight, gesture != NpcGesture.None ? 1f : 0f, dt * 5f);

            // Down once, when the wave is over and the rider is almost upon him
            if (spot.Hiker && _greeted && _gesture == NpcGesture.None && _riderDistance < HikerDuckRange) _duckFrom = Mathf.Min(_duckFrom, now);
            bool ducks = now >= _duckFrom && now < _duckFrom + HikerDuckSeconds && _mind.AtEase && _gesture == NpcGesture.None;
            _duck = Mathf.MoveTowards(_duck, ducks ? 1f : 0f, dt * 6f);

            var input = new NpcPoseInput
            {
                Style = NpcStyle.OnFoot,
                Crouch = _duck,
                Walk = _mind.Walk,
                Stride = _mind.Stride,
                Sit = _mind.Sit,
                SeatHeight = Mathf.Min(SeatMost, spot.SeatHeight / _size),
                Down = _mind.Down,
                Gesture = _gestureWeight > 0f ? _ambient : NpcGesture.None,
                GestureWeight = _gestureWeight,
                GestureSide = _gestureSide,
                LookYaw = Look(dt, now),
                Time = now + (spot.Key & 255) * 0.37f
            };
            _pose.Solve(input);

            // The somersault turns them about their middle
            Quaternion turn = Quaternion.Euler(_mind.Somersault, 0f, 0f);
            var pivot = new Vector3(0f, MogulRules.PivotHeight, MogulRules.PivotForward);
            float curl = _mind.Stage == PersonStage.Tumbling ? 1f : 0f;
            _rig.localRotation = turn;
            _rig.localPosition = (pivot - turn * pivot) * curl;

            float blend = _snapPose || dt <= 0f ? 1f : 1f - Mathf.Exp(-18f * dt);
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

        // What the hands do when nothing has happened: held out to the fire, or going with the talk, turn about
        private static NpcGesture Ambient(in PersonSpot spot, float now)
        {
            if (spot.Activity == PersonActivity.Fire) return NpcGesture.Warm;
            if (spot.Activity != PersonActivity.Chat) return NpcGesture.None;
            float turn = Mathf.Sin(now * 0.8f + (spot.Key >> 1 & 63)) * ((spot.Key & 1) == 0 ? 1f : -1f);
            return turn > 0.25f ? NpcGesture.Talk : NpcGesture.None;
        }

        // The head turns to the rider when there is one to look at, else a little this way and that
        private float Look(float dt, float now)
        {
            float target = 0f;
            Vector3 to = _director.RiderPosition - transform.position;
            float toward = PersonRules.Turn(_mind.Yaw, Mathf.Atan2(to.x, to.z));
            if (_riderDistance < LookRange && Mathf.Abs(toward) < 2.3f) target = Mathf.Clamp(toward, -1.15f, 1.15f);
            else if (_mind.Spot.Activity != PersonActivity.Chat) target = 0.45f * Mathf.Sin(now * 0.45f + (Key & 127));
            _lookYaw = _snapPose ? target : Mathf.Lerp(_lookYaw, target, 1f - Mathf.Exp(-6f * dt));
            return _lookYaw;
        }

        #endregion
    }
}
