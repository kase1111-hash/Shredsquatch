using UnityEngine;

namespace Shredsquatch.Core
{
    /// <summary>
    /// Moves what Unity's own components remember in world space when the world moves
    /// (CourseOrigin.Shifted): a trail's ribbon and particles that were left behind in the world.
    /// Without it a ribbon would be drawn across the whole move, and the particles would be gone.
    /// </summary>
    public static class WorldShift
    {
        // Grown to the longest ribbon and the fullest system moved so far: nothing is made otherwise
        private static Vector3[] _points = new Vector3[64];
        private static ParticleSystem.Particle[] _particles = new ParticleSystem.Particle[64];

        /// <summary>Move the ribbon a trail has laid so far (its own object moves with whatever carries it).</summary>
        public static void Move(TrailRenderer trail, Vector3 delta)
        {
            if (trail == null) return;
            int count = trail.positionCount;
            if (count <= 0) return;

            if (_points.Length < count) _points = new Vector3[Mathf.NextPowerOfTwo(count)];
            count = Mathf.Min(count, trail.GetPositions(_points));
            for (int i = 0; i < count; i++) trail.SetPosition(i, _points[i] + delta);
        }

        /// <summary>Move the particles already out, when they live in world space (else they move with their object).</summary>
        public static void Move(ParticleSystem system, Vector3 delta)
        {
            if (system == null || system.main.simulationSpace != ParticleSystemSimulationSpace.World) return;
            int count = system.particleCount;
            if (count <= 0) return;

            if (_particles.Length < count) _particles = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(count)];
            count = system.GetParticles(_particles);
            for (int i = 0; i < count; i++) _particles[i].position += delta;
            system.SetParticles(_particles, count);
        }
    }
}
