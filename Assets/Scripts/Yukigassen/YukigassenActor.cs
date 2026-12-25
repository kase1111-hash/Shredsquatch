using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Procedural;
using Shredsquatch.Toys;

namespace Shredsquatch.Yukigassen
{
    /// <summary>
    /// The body of one of the throwers in a snow gauntlet. YukigassenSim says what they are at, this shows it: up behind the wall with
    /// a snowball in hand and their eyes on the rider, the arm back, the throw, down for the next one, and flat on the seat in the
    /// snow when one of the rider's has found them. Its only collider is a trigger that the rider's snowballs find.
    /// Nothing allocated a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class YukigassenActor : MonoBehaviour, IShotTarget
    {
        /// <summary>A line can be read from this near (m).</summary>
        public const float HearingRange = 55f;

        private const float BubbleHeight = 2.15f, BubbleSeconds = 2.2f;

        // The hit volume over the wall, whoever is behind it: its middle and its height over the snow (m); ducked it goes down with them
        private const float HitMiddle = 1.35f, HitDucked = 0.95f, HitTall = 1.05f, HitWide = 0.46f;

        // Ducked, the boots are so much lower behind the wall (m); hit, they land so far back from it
        private const float DuckSink = 0.2f, FallBack = 0.45f;

        // The arm goes slowly back in this share of the wind-up, then a little on while they wait for the moment
        private const float BackShare = 0.75f, HeldBack = 0.68f;

        private static readonly string[] BoneNames = Enum.GetNames(typeof(NpcBone));

        private readonly NpcPose _pose = new NpcPose();
        private YukigassenDirector _director;
        private SkinnedMeshRenderer _skin;
        private CapsuleCollider _hit;
        private Transform[] _bones;
        private Transform _ball;
        private MeshFilter _ballMesh;
        private MeshRenderer _ballDrawn;

        private bool _snap;
        private float _size = 1f, _yaw, _crouch, _down, _through, _raised, _bob, _cheerUntil;
        private int _voice;
        private Color _tint = Color.white;
        private NpcGesture _shown;

        private bool _asking;
        private YukigassenTopic _topic;
        private float _askUntil, _lastLine = NpcLineGate.Never, _spokeAt = NpcLineGate.Never;

        /// <summary>Whose place they stand at (YukigassenLayout.Spot); -1 while they are nobody.</summary>
        public int Spot { get; private set; } = -1;

        public bool IsActive => Spot >= 0;

        /// <summary>Metres to the rider.</summary>
        internal float RiderDistance { get; private set; } = float.PositiveInfinity;

        internal void Build(YukigassenDirector director)
        {
            _director = director;
            gameObject.layer = 0;
            _skin = SkinnedBodyBuilder.CreateRenderer(transform, BoneNames, false, out _, out _bones);
            _skin.localBounds = NpcRider.BodyBounds;

            _hit = gameObject.AddComponent<CapsuleCollider>();
            _hit.isTrigger = true;

            _ball = new GameObject("SnowballInHand").transform;
            _ball.SetParent(transform, false);
            _ballMesh = _ball.gameObject.AddComponent<MeshFilter>();
            _ballDrawn = _ball.gameObject.AddComponent<MeshRenderer>();
            _ballDrawn.shadowCastingMode = ShadowCastingMode.Off;
            _ballDrawn.enabled = false;
            gameObject.SetActive(false);
        }

        /// <summary>Becomes the one who stands at a place.</summary>
        internal void Appear(int spot, int look, Mesh mesh, Material material, Mesh ball, Material ballMaterial, bool shadows)
        {
            YukigassenLooks.Look l = YukigassenLooks.Get(look);
            Spot = spot;
            _size = l.Size;
            _voice = l.Voice;
            ArtColor tint = l.Tone(PersonTone.Top);
            _tint = new Color(tint.R, tint.G, tint.B);
            _skin.sharedMesh = mesh;
            _skin.sharedMaterial = material;
            _skin.localBounds = NpcRider.BodyBounds;
            _skin.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            _skin.receiveShadows = shadows;
            _ballMesh.sharedMesh = ball;
            _ballDrawn.sharedMaterial = ballMaterial;
            transform.localScale = new Vector3(_size, _size, _size);
            // The volume is the same over the wall for the small ones
            _hit.radius = HitWide / _size;
            _hit.height = HitTall / _size;

            _snap = true;
            _asking = false;
            _cheerUntil = 0f;
            _bob = spot * 1.7f;
            _lastLine = NpcLineGate.Never;
            RiderDistance = float.PositiveInfinity;
            gameObject.SetActive(true);
        }

        internal void Leave()
        {
            Spot = -1;
            _asking = false;
            gameObject.SetActive(false);
        }

        internal void Shift(Vector3 delta) => transform.position += delta;

        /// <summary>One frame at their place on the snow (at), back: the way from the wall to them.</summary>
        internal void Tick(in YukigassenThrower thrower, float windUp, Vector3 at, Vector3 back, bool friendly, float dt, float now)
        {
            YukigassenAct act = thrower.Act;
            bool isOut = act == YukigassenAct.Out, ducked = act == YukigassenAct.Pack;
            Vector3 to = _director.RiderPosition - at;
            RiderDistance = to.magnitude;

            // Down at once, up again in a moment
            _down = _snap ? isOut ? 1f : 0f : Mathf.MoveTowards(_down, isOut ? 1f : 0f, dt * 4f);
            _crouch = _snap ? ducked ? 1f : 0f : Mathf.MoveTowards(_crouch, ducked ? 1f : 0f, dt * 5f);
            if (!isOut)
            {
                float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                _yaw = _snap ? yaw : Mathf.LerpAngle(_yaw, yaw, 1f - Mathf.Exp(-9f * dt));
            }
            transform.SetPositionAndRotation(at + back * (FallBack * _down) + Vector3.down * (DuckSink * _crouch), Quaternion.Euler(0f, _yaw, 0f));

            _hit.enabled = !isOut;
            _hit.center = new Vector3(0f, (Mathf.Lerp(HitMiddle, HitDucked, _crouch) + DuckSink * _crouch) / _size, 0f);
            Pose(thrower, windUp, friendly, dt, now);
            TrySpeak(now);
        }

        /// <summary>Arms up: theirs hit, or the game is won.</summary>
        internal void Cheer(float now, float seconds) => _cheerUntil = now + seconds;

        /// <summary>One of the rider's: the game counts it, and they go down.</summary>
        public bool OnShot(ShotInfo shot)
        {
            return IsActive && _director != null && _director.TakeShot(this, shot);
        }

        #region Words

        internal void Ask(YukigassenTopic topic, float now)
        {
            if (_asking && now <= _askUntil && topic < _topic) return;
            _asking = true;
            _topic = topic;
            _askUntil = now + NpcLineGate.WaitSeconds;
        }

        private void TrySpeak(float now)
        {
            if (!_asking) return;
            if (now > _askUntil || RiderDistance > HearingRange || _director.Quiet)
            {
                _asking = false;
                return;
            }
            NpcLineGate gate = _director.Gate;
            if (!gate.IsOpen(now, _lastLine)) return;
            _asking = false;
            string line = _director.PickLine(_topic);
            if (string.IsNullOrEmpty(line)) return;
            gate.Spoke(now);
            _lastLine = _spokeAt = now;
            ShoutMood mood = _topic == YukigassenTopic.Hit || _topic == YukigassenTopic.Wall ? ShoutMood.Scared
                : _topic == YukigassenTopic.GotYou ? ShoutMood.Cheer : ShoutMood.Chatter;
            _director.Say(new ShoutInfo(transform, line, mood, _tint, BubbleHeight * _size, BubbleSeconds), transform.position + Vector3.up * (1.5f * _size), _voice);
        }

        /// <summary>Their speech bubble is still up: it belongs to this body, whoever it is by now.</summary>
        internal bool IsTalking(float now) => now - _spokeAt < BubbleSeconds;

        #endregion

        #region Pose

        private void Pose(in YukigassenThrower thrower, float windUp, bool friendly, float dt, float now)
        {
            _bob += dt;
            var input = new NpcPoseInput { Style = NpcStyle.OnFoot, Time = _bob, GestureSide = 1f, Down = _down, Crouch = _crouch };
            bool holds = false, throws = false;
            float through = 0f;
            switch (thrower.Act)
            {
                case YukigassenAct.Ready:
                    throws = holds = !friendly;
                    // On their toes, and the ball tossed from hand to hand
                    through = 0.06f + 0.05f * Mathf.Sin(_bob * 3.1f);
                    break;
                case YukigassenAct.WindUp:
                    throws = holds = true;
                    float t = windUp > 0f ? thrower.Since / windUp : 1f;
                    through = t < BackShare ? NpcPose.ThrowBack * t / BackShare : Mathf.Lerp(NpcPose.ThrowBack, HeldBack, (t - BackShare) / (1f - BackShare));
                    break;
                case YukigassenAct.Follow:
                    throws = true;
                    through = Mathf.Lerp(NpcPose.ThrowOver, 1f, thrower.Since / (YukigassenSim.FollowSeconds * 0.8f));
                    break;
                case YukigassenAct.Pack:
                    throws = true;
                    holds = thrower.Since > 0.35f;
                    // Pressed between two hands
                    through = 0.04f + 0.04f * Mathf.Sin(_bob * 14f);
                    break;
            }

            NpcGesture gesture = throws ? NpcGesture.Throw : NpcGesture.None;
            if (!throws)
            {
                if (now < _cheerUntil || thrower.Act == YukigassenAct.Out && thrower.Since > 0.5f && thrower.Since < 2.4f) gesture = NpcGesture.Cheer;
                else if (friendly && thrower.Act != YukigassenAct.Out && RiderDistance < 45f) gesture = NpcGesture.Wave;
            }
            // The throw is all of the arm at once; the other gestures come and go
            if (gesture != NpcGesture.None) _shown = gesture;
            _raised = _snap || gesture == NpcGesture.Throw ? gesture != NpcGesture.None ? 1f : 0f : Mathf.MoveTowards(_raised, gesture != NpcGesture.None ? 1f : 0f, dt * 5f);
            _through = _snap || thrower.Act != YukigassenAct.Ready ? through : Mathf.MoveTowards(_through, through, dt * 2.5f);
            input.Gesture = _raised > 0f ? _shown : NpcGesture.None;
            input.GestureWeight = _raised;
            input.Throw = _through;
            _pose.Solve(input);

            // The throw itself is over in a tenth of a second: hardly smoothed at all
            float blend = _snap || dt <= 0f ? 1f : 1f - Mathf.Exp(-(thrower.Act == YukigassenAct.Follow ? 45f : 18f) * dt);
            _snap = false;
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

            if (_ballDrawn.enabled != holds) _ballDrawn.enabled = holds;
            if (holds) _ball.localPosition = _bones[(int)NpcBone.PoleR].localPosition + _bones[(int)NpcBone.ForearmR].localRotation * new Vector3(0f, 0.12f, 0f);
        }

        #endregion
    }
}
