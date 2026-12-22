using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>Where the camera is and how it is held, for things that turn to face it.</summary>
    public struct SoftEye
    {
        public Vec3 Position, Right, Up, Forward;

        /// <summary>The tangent of half its angle of view, up and down, and the picture's width over its height.</summary>
        public float TanHalfFov, Aspect;

        /// <summary>Metres in front of the lens (behind it: less than 0).</summary>
        public float Depth(Vec3 point) => Vec3.Dot(point - Position, Forward);
    }
}
