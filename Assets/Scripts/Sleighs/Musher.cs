using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Sleighs
{
    /// <summary>
    /// Whoever stands on the runners of a dogsled (MusherPose): holds on, leans into the bends, kicks along when the team needs a hand,
    /// stands on the brake to stop, and waves with one arm as everybody in a sleigh does. Nothing allocated a frame.
    /// </summary>
    internal sealed class Musher : SleighRider
    {
        private readonly MusherPose _pose = new MusherPose();
        private float _lean, _push, _brake, _crouch;

        public Musher(Transform sled) : base(sled, 0)
        {
        }

        /// <summary>One of MusherLooks steps on.</summary>
        public void StepOn(int look, Mesh mesh, Material material, bool shadows, float side)
        {
            Sit(MusherLooks.Get(look), SleighCast.Musher, MusherPose.Stand, mesh, material, shadows, side);
            _lean = _push = _crouch = 0f;
            _brake = 1f;
        }

        /// <summary>
        /// One frame. sled: how it stands; turn: how fast it does (radians a second); speed: m/s; push, brake, crouch: 0 to 1, what they
        /// would do with their feet and knees; rider: who they look at.
        /// </summary>
        public void Pose(in SleighFrame sled, float speed, float turn, float push, float brake, float crouch, Vector3 rider, float dt, float now)
        {
            Ease(rider, sled.Yaw, dt, now);
            float ease = 1f - Mathf.Exp(-6f * dt);
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(speed * turn * 0.11f, -0.6f, 0.6f), ease);
            _push = Mathf.MoveTowards(_push, push, 2.5f * dt);
            _brake = Mathf.MoveTowards(_brake, brake, 3f * dt);
            _crouch = Mathf.Lerp(_crouch, crouch, ease);
            _pose.Solve(new MusherMotion
            {
                Lean = _lean, Climb = Mathf.Asin(Mathf.Clamp(sled.Forward.Y, -1f, 1f)), Push = _push, Brake = _brake, Crouch = _crouch, LookYaw = Look, Time = Beat(now),
                Gesture = Shown, GestureWeight = Weight, GestureSide = Side
            }, Size);
            Move(_pose.Position, _pose.Axis, _pose.Front);
        }
    }
}
