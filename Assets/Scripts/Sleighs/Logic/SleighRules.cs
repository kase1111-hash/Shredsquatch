using System;

namespace Shredsquatch.Sleighs
{
    /// <summary>What a rider did to a sleigh, or it to them, in one frame.</summary>
    public enum SleighMeeting
    {
        None,
        /// <summary>Ran into it.</summary>
        Hit,
        /// <summary>Flew over it.</summary>
        Over
    }

    /// <summary>A meeting: how fast the two closed (m/s), and which way the face that was hit looks, in the space of what was hit.</summary>
    public struct SleighTouch
    {
        public SleighMeeting Meeting;
        public float Closing, NormalX, NormalZ;
    }

    /// <summary>
    /// The rules of meeting a sleigh. It is no wall: like the skaters on the lake it is judged by how the two moved
    /// against each other since the last frame, so a fast rider never slips through it between two frames. No engine.
    /// </summary>
    public static class SleighRules
    {
        /// <summary>Half of the sleigh's width and length, and how high one has to be to clear it (m).</summary>
        public const float SleighHalfWidth = 0.95f, SleighHalfLength = 1.95f, SleighHeight = 1.9f;

        /// <summary>The same for a pair of reindeer; they duck a little.</summary>
        public const float PairHalfWidth = 1.1f, PairHalfLength = 1.2f, PairHeight = 1.7f;

        /// <summary>Half as wide as a rider with a board under them.</summary>
        public const float RiderRadius = 0.35f;

        /// <summary>A pass counts as close with no more than this between the rider and the sleigh (m).</summary>
        public const float CloseGap = 1.8f;

        public const int PassPoints = 250, OverPoints = 750;

        /// <summary>
        /// The rider's way against a box from the last frame to this one, both in the box's own space: x to its right,
        /// y over the snow, z to its front, in a frame of dt seconds.
        /// </summary>
        public static SleighTouch Meet(float x0, float y0, float z0, float x1, float y1, float z1, float halfWidth, float halfLength, float height, float dt)
        {
            float w = halfWidth + RiderRadius, l = halfLength + RiderRadius;
            float dx = x1 - x0, dz = z1 - z0;
            var touch = new SleighTouch();

            // Where the way goes into the box and out of it (slabs)
            float enter = 0f, leave = 1f;
            int axis = 0;
            if (!Slab(x0, dx, w, 1, ref enter, ref leave, ref axis) || !Slab(z0, dz, l, 2, ref enter, ref leave, ref axis)) return touch;

            float high = y0 + (y1 - y0) * enter, lowest = Math.Min(high, y0 + (y1 - y0) * leave);
            if (lowest > height)
            {
                touch.Meeting = SleighMeeting.Over;
                return touch;
            }

            touch.Meeting = SleighMeeting.Hit;
            if (axis == 0)
            {
                // Already inside: out by the nearest face
                axis = w - Math.Abs(x0) < l - Math.Abs(z0) ? 1 : 2;
            }
            if (axis == 1) touch.NormalX = x0 >= 0f ? 1f : -1f;
            else touch.NormalZ = z0 >= 0f ? 1f : -1f;
            float into = -(dx * touch.NormalX + dz * touch.NormalZ);
            touch.Closing = dt > 0f ? Math.Max(0f, into / dt) : 0f;
            return touch;
        }

        private static bool Slab(float from, float way, float half, int name, ref float enter, ref float leave, ref int axis)
        {
            if (Math.Abs(way) < 1e-6f) return Math.Abs(from) <= half;
            float a = (-half - from) / way, b = (half - from) / way;
            if (a > b) (a, b) = (b, a);
            if (a > enter)
            {
                enter = a;
                axis = name;
            }
            if (b < leave) leave = b;
            return enter <= leave;
        }
    }

    /// <summary>
    /// A rider overtaking a sleigh: past it from behind to before the first reindeer, close beside it and without a
    /// touch. In the sleigh's own space.
    /// </summary>
    public struct SleighPassage
    {
        private bool _behind, _spoilt;
        private float _gap;

        public void Reset()
        {
            _behind = _spoilt = false;
            _gap = 0f;
        }

        /// <summary>They touched, or fell: this one is no pass.</summary>
        public void Spoil() => _spoilt = true;

        /// <summary>
        /// The rider is x to the right and z before the sleigh's middle, whose first noses are front before it. True once, when a close
        /// pass is done.
        /// </summary>
        public bool Step(float x, float z, float front, float halfWidth = SleighRules.SleighHalfWidth, float halfLength = SleighRules.SleighHalfLength)
        {
            if (z < -halfLength)
            {
                _behind = true;
                _spoilt = false;
                _gap = float.PositiveInfinity;
                return false;
            }
            if (!_behind) return false;
            if (z <= front)
            {
                _gap = Math.Min(_gap, Math.Abs(x) - halfWidth - SleighRules.RiderRadius);
                return false;
            }
            _behind = false;
            return !_spoilt && _gap <= SleighRules.CloseGap;
        }
    }
}
