using System.Collections.Generic;
using Shredsquatch.Art;
using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Swings the strands of HairArt as the head moves. A plain object, owned and stepped by whoever wears the
    /// hair, as HatBounce is for the hat; the sums are in Logic/HairSpring.
    /// </summary>
    public sealed class HairSwing
    {
        private readonly Transform[] _strands;
        private readonly Quaternion[] _rest;
        private readonly HairSpring _spring;

        /// <summary>
        /// One transform for each of the style's strands, in their order, each a child of its parent strand's
        /// or of the head (or of something that lies on it unmoved). Where they are now is where they rest.
        /// </summary>
        public HairSwing(IReadOnlyList<Transform> strands, IReadOnlyList<HairStrand> of)
        {
            _spring = new HairSpring(of);
            _strands = new Transform[of.Count];
            _rest = new Quaternion[of.Count];
            for (int i = 0; i < of.Count; i++)
            {
                _strands[i] = i < strands.Count ? strands[i] : null;
                _rest[i] = _strands[i] != null ? _strands[i].localRotation : Quaternion.identity;
            }
        }

        /// <summary>Whether there is anything to swing.</summary>
        public bool Any => _strands.Length > 0;

        /// <summary>
        /// Say what he wears, for the hair to lie over what is on his back: a hood, the outfit's own pack, the
        /// gold skis. Without it the hair knows only the body in a coat.
        /// </summary>
        public void OverTheBack(RiderOutfitArt outfit, bool goldSkis)
        {
            HairArt.Load(outfit, goldSkis, out float padding, out bool hood, out float depth, out float top);
            _spring.Carry(padding, hood, depth, top);
        }

        /// <summary>One frame, once the head and the torso are where they will be drawn. No time moves nothing.</summary>
        public void Step(Transform head, Transform torso, float dt)
        {
            if (head == null || torso == null || !(dt > 0f)) return;

            _spring.Step(FrameOf(head), FrameOf(torso), dt);
            for (int i = 0; i < _strands.Length; i++)
            {
                if (_strands[i] == null) continue;
                HairTurn turn = _spring.OwnTurn(i);
                _strands[i].localRotation = new Quaternion(turn.X, turn.Y, turn.Z, turn.W) * _rest[i];
            }
        }

        /// <summary>Knock it, in metres a second (a new style shown in the menu).</summary>
        public void Kick(float speed)
        {
            // Mostly aside, as hair is thrown by a turn of the head
            _spring.Knock(new Vec3(speed, -speed * 0.35f, speed * 0.45f));
        }

        /// <summary>The head has been put somewhere else: it hangs still.</summary>
        public void Reset()
        {
            _spring.Reset();
            for (int i = 0; i < _strands.Length; i++)
            {
                if (_strands[i] != null) _strands[i].localRotation = _rest[i];
            }
        }

        private static HairFrame FrameOf(Transform t)
        {
            Quaternion turn = t.rotation;
            return new HairFrame(ToVec3(t.position), ToVec3(turn * Vector3.right), ToVec3(turn * Vector3.up), ToVec3(turn * Vector3.forward));
        }

        private static Vec3 ToVec3(Vector3 v) => new Vec3(v.x, v.y, v.z);
    }
}
