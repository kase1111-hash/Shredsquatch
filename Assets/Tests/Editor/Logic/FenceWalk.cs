using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A rider's body (the CharacterController's upright capsule: 0.5 m round, 1.8 m tall) against solid
    /// fence boxes, without an engine: how deep it is in one, for tests that ride past, over and under them.
    /// </summary>
    public static class FenceWalk
    {
        public const float Radius = 0.5f, Height = 1.8f;

        /// <summary>A tap hop (1.25 m) and gravity.</summary>
        public const float TapRise = 7.07f, Gravity = 20f;

        /// <summary>Whether a rider with their feet at (x, feet, z) is touching the box.</summary>
        public static bool Touches(in FenceBox box, float x, float feet, float z)
        {
            // The capsule's middle line, looked at every 0.1 m, against the box's own axes
            Vec3 up = box.Up;
            Vec3 across = new Vec3(box.Forward.Z, 0f, -box.Forward.X).Normalized();
            for (float y = Radius; y <= Height - Radius + 0.001f; y += 0.1f)
            {
                Vec3 p = new Vec3(x, feet + y, z) - box.Centre;
                float a = Math.Max(0f, Math.Abs(Vec3.Dot(p, across)) - box.Half.X);
                float b = Math.Max(0f, Math.Abs(Vec3.Dot(p, up)) - box.Half.Y);
                float c = Math.Max(0f, Math.Abs(Vec3.Dot(p, box.Forward)) - box.Half.Z);
                if (a * a + b * b + c * c < Radius * Radius) return true;
            }
            return false;
        }

        public static bool Touches(IReadOnlyList<FenceBox> boxes, float x, float feet, float z)
        {
            for (int i = 0; i < boxes.Count; i++)
            {
                if (Touches(boxes[i], x, feet, z)) return true;
            }
            return false;
        }
    }
}
