using System;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Lake;
using Shredsquatch.Npc;
using Shredsquatch.Procedural;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// Somebody in a sleigh, one of the mountain's people sat on its bench: turns their head to the rider, waves, cheers
    /// and flinches. The driver has the reins in both hands the rest of the time. Nothing allocated a frame.
    /// </summary>
    internal class SleighRider
    {
        protected const float LookRange = 45f;

        private static readonly string[] BoneNames = Enum.GetNames(typeof(NpcBone));

        private readonly NpcPose _pose = new NpcPose();
        private readonly SkinnedMeshRenderer _skin;
        protected readonly Transform[] Bones;

        private NpcGesture _rest, _shown;
        private float _weight, _side = 1f, _until, _look, _size = 1f;
        private readonly float _phase;
        private NpcGesture _asked;

        public readonly Transform Body;
        public SleighCast Cast { get; private set; }
        public Color Tint { get; private set; }
        public int Voice { get; private set; }
        public float Size => _size;
        public bool IsIn { get; private set; }

        /// <summary>Once each time they are met.</summary>
        public bool Greeted;

        public SleighRider(Transform sleigh, int index)
        {
            var body = new GameObject("Rider " + index);
            body.transform.SetParent(sleigh, false);
            Body = body.transform;
            _phase = index * 1.7f;
            _skin = SkinnedBodyBuilder.CreateRenderer(Body, BoneNames, false, out _, out Bones);
            _skin.localBounds = NpcRider.BodyBounds;
            body.SetActive(false);
        }

        /// <summary>Becomes somebody, on a seat.</summary>
        public void Sit(in PersonLooks.Look look, SleighCast cast, Vec3 seat, Mesh mesh, Material material, bool shadows, float side)
        {
            Cast = cast;
            Voice = look.Voice;
            _size = look.Size;
            ArtColor tint = look.Tone(PersonTone.Top);
            Tint = new Color(tint.R, tint.G, tint.B);
            _skin.sharedMesh = mesh;
            _skin.sharedMaterial = material;
            _skin.localBounds = NpcRider.BodyBounds;
            _skin.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            _skin.receiveShadows = shadows;
            Body.localPosition = new Vector3(seat.X, seat.Y, seat.Z);
            Body.localRotation = Quaternion.identity;
            Body.localScale = new Vector3(_size, _size, _size);

            bool drives = cast == SleighCast.Santa || cast == SleighCast.Driver;
            _rest = _shown = drives ? NpcGesture.Warm : NpcGesture.None;
            _weight = drives ? 1f : 0f;
            _side = side;
            _until = _look = 0f;
            _asked = NpcGesture.None;
            Greeted = false;
            IsIn = true;
            Body.gameObject.SetActive(true);
        }

        public void Leave()
        {
            IsIn = false;
            Body.gameObject.SetActive(false);
        }

        public void Do(NpcGesture gesture, float seconds, float now)
        {
            _asked = gesture;
            _until = now + seconds;
        }

        /// <summary>The gesture that is shown now, how far up it is, and with which arm; and where the head is turned (radians).</summary>
        protected NpcGesture Shown => _shown;
        protected float Weight => _weight;
        protected float Side => _side;
        protected float Look => _look;
        protected float Beat(float now) => now + _phase;

        // The gestures one after the other, and the head to a rider who is near
        protected void Ease(Vector3 rider, float yaw, float dt, float now)
        {
            NpcGesture wanted = now < _until ? _asked : _rest;
            // One gesture goes down before the next comes up
            if (_shown == wanted) _weight = Mathf.MoveTowards(_weight, wanted == NpcGesture.None ? 0f : 1f, dt * 5f);
            else
            {
                _weight = Mathf.MoveTowards(_weight, 0f, dt * (wanted == NpcGesture.Flinch ? 20f : 6f));
                if (_weight <= 0f) _shown = wanted;
            }

            Vector3 to = rider - Body.position;
            float toward = SkaterRules.Wrap(Mathf.Atan2(to.x, to.z) - yaw);
            bool near = to.sqrMagnitude < LookRange * LookRange && Mathf.Abs(toward) < 2.4f;
            _look = Mathf.Lerp(_look, near ? Mathf.Clamp(toward, -1.15f, 1.15f) : 0f, 1f - Mathf.Exp(-6f * dt));
        }

        /// <summary>One frame. yaw: the way the sleigh faces.</summary>
        public void Pose(Vector3 rider, float yaw, float dt, float now)
        {
            Ease(rider, yaw, dt, now);
            _pose.Solve(new NpcPoseInput
            {
                Style = NpcStyle.OnFoot, Sit = 1f, SeatHeight = SleighRig.SeatHeight / _size, Gesture = _shown, GestureWeight = _weight, GestureSide = _side,
                LookYaw = _look, Time = Beat(now)
            });
            Move(_pose.Position, _pose.Axis, _pose.Front);
        }

        protected void Move(Vec3[] position, Vec3[] axis, Vec3[] front)
        {
            for (int i = 0; i < Bones.Length; i++)
            {
                Vec3 p = position[i], a = axis[i], f = front[i];
                Bones[i].localPosition = new Vector3(p.X, p.Y, p.Z);
                Bones[i].localRotation = Quaternion.LookRotation(new Vector3(f.X, f.Y, f.Z), new Vector3(a.X, a.Y, a.Z));
            }
        }
    }
}
