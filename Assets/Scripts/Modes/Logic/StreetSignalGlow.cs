using System;
using Shredsquatch.Art;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The lit lamps of the traffic signals: on every head that faces the eye one solid disc of light in its
    /// place of the three, and a glow round it. The disc covers what is behind it, so it is as clear against
    /// the noon snow as at night, and grows a little with the distance, so it can be told from far up the
    /// hill. StreetSignalLamps finds the signals near and draws all of it in one mesh. No engine.
    /// </summary>
    public static class StreetSignalGlow
    {
        /// <summary>Streets' crossings whose signals are lit at once, and on a phone.</summary>
        public const int Crossings = 6, LightCrossings = 4;
        /// <summary>How far off (m).</summary>
        public const float Reach = 190f;

        /// <summary>A lamp's radius near by, and how many times that it is drawn from Far metres on.</summary>
        public const float Radius = 0.34f, FarTimes = 1.35f, Near = 35f, Far = 100f;
        /// <summary>The glow's radius against the lamp's.</summary>
        public const float HaloTimes = 3.4f;
        /// <summary>How far before the housing a lamp is drawn (m).</summary>
        public const float Proud = 0.15f;

        private const int Sides = 8;
        /// <summary>The most points and corners one head takes.</summary>
        public const int Vertices = Sides + 4, Indices = (Sides - 2) * 3 + 6;

        private static readonly ArtColor Green = SoftMesh.Linear(0.16f, 1f, 0.42f);
        private static readonly ArtColor Yellow = SoftMesh.Linear(1f, 0.80f, 0.10f);
        private static readonly ArtColor Red = SoftMesh.Linear(1f, 0.14f, 0.10f);

        /// <summary>One head: the middle of its housing in the world, and its signal.</summary>
        public struct Head
        {
            public Vec3 At;
            public int Way, Street, Crossing;
        }

        public static ArtColor ColorOf(StreetLight light) => light == StreetLight.Green ? Green : light == StreetLight.Yellow ? Yellow : Red;

        /// <summary>A lamp's radius seen from so far off (m).</summary>
        public static float RadiusAt(float distance)
        {
            float t = Math.Max(0f, Math.Min(1f, (distance - Near) / (Far - Near)));
            return Radius * (1f + (FarTimes - 1f) * t);
        }

        /// <summary>True for an eye in front of a head.</summary>
        public static bool Faces(in Head head, Vec3 eye)
        {
            StreetSignalHead.Facing(head.Way, out int fx, out int fz);
            return (eye.X - head.At.X) * fx + (eye.Z - head.At.Z) * fz > 0.5f;
        }

        /// <summary>Writes a head's lit lamp; nothing for an eye behind it. night is the town's glow (0.25 by day to 1).</summary>
        public static void Draw(SoftMesh mesh, in SoftEye eye, in Head head, StreetLight light, float night)
        {
            if (!Faces(head, eye.Position) || !mesh.HasRoom(Vertices, Indices)) return;

            StreetSignalHead.Facing(head.Way, out int fx, out int fz);
            var face = new Vec3(fx, 0f, fz);
            // Across the housing, to the right of one who looks at it
            var across = new Vec3(-fz, 0f, fx);
            Vec3 at = head.At + new Vec3(0f, StreetSignalHead.LampHeight(light) - StreetSignalHead.HeadHeight, 0f) + face * (StreetSignalHead.HeadDeep * 0.5f + Proud);
            float radius = RadiusAt((at - eye.Position).Length);
            ArtColor color = ColorOf(light);

            // The disc, flat on the housing: plain colour, as three strips of an octagon
            int first = 0;
            for (int i = 0; i < Sides; i++)
            {
                double a = (i + 0.5) * 2 * Math.PI / Sides;
                int v = mesh.Add(at + across * (radius * (float)Math.Cos(a)) + new Vec3(0f, radius * (float)Math.Sin(a), 0f), color, 1f, SoftAtlas.SolidU, SoftAtlas.SolidV, 0f);
                if (i == 0) first = v;
            }
            mesh.Quad(first, first + 1, first + 2, first + 3);
            mesh.Quad(first, first + 3, first + 4, first + 7);
            mesh.Quad(first + 4, first + 5, first + 6, first + 7);

            // The glow, facing the eye
            float wide = radius * HaloTimes;
            Vec3 right = eye.Right * wide, up = eye.Up * wide;
            Vec3 before = at + face * 0.1f;
            float alpha = 0.3f + 0.4f * night;
            SoftAtlas.Cell(SoftCell.Dot, out float u0, out float v0, out float u1, out float v1);
            int p = mesh.Add(before - right - up, color, alpha, u0, v0, 1f);
            int q = mesh.Add(before + right - up, color, alpha, u1, v0, 1f);
            int r = mesh.Add(before + right + up, color, alpha, u1, v1, 1f);
            int s = mesh.Add(before - right + up, color, alpha, u0, v1, 1f);
            mesh.Quad(p, q, r, s);
        }
    }
}
