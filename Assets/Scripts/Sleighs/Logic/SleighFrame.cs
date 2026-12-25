using System;
using Shredsquatch.Art;

namespace Shredsquatch.Sleighs
{
    /// <summary>Where a piece of a sleigh's outfit stands and how it leans: its foot on the snow and its three directions, all square to each other.</summary>
    public struct SleighFrame
    {
        public Vec3 At, Right, Up, Forward;

        public Vec3 Point(Vec3 own) => At + Turn(own);

        public Vec3 Turn(Vec3 own) => Right * own.X + Up * own.Y + Forward * own.Z;

        /// <summary>
        /// On the snow from its back to its front, both on the ground: level across, as a team keeps its feet and
        /// a sleigh its runners on a run that hardly leans. at: where between the two its own origin is, 0 to 1.
        /// </summary>
        public static SleighFrame Along(Vec3 back, Vec3 front, float at)
        {
            Vec3 way = front - back;
            float length = way.Length;
            Vec3 forward = length > 1e-4f ? way * (1f / length) : new Vec3(0f, 0f, 1f);
            Vec3 right = Vec3.Cross(Vec3.Up, forward);
            right = right.Length > 1e-4f ? right.Normalized() : new Vec3(1f, 0f, 0f);
            return new SleighFrame { At = Vec3.Lerp(back, front, at), Right = right, Up = Vec3.Cross(forward, right), Forward = forward };
        }

        /// <summary>The way it faces, radians about up from +Z.</summary>
        public float Yaw => MathF.Atan2(Forward.X, Forward.Z);
    }
}
