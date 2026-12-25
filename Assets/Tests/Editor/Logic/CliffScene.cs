using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the cliff tests stand on: the mountain as its 4 m grid draws it (without the base noise, which
    /// needs the engine) and the drops of a seed with their rock faces, in world space.
    /// </summary>
    internal sealed class CliffScene
    {
        public readonly int Seed;
        public readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private readonly Dictionary<(int, int), double> _vertices = new Dictionary<(int, int), double>();

        public CliffScene(int seed)
        {
            Seed = seed;
        }

        private double Vertex(int i, int j)
        {
            if (!_vertices.TryGetValue((i, j), out double y))
            {
                y = TerrainFeatures.HeightOffset(Seed, Settings, i * 4.0, j * 4.0) - CourseMap.Drop(j * 4.0);
                _vertices.Add((i, j), y);
            }
            return y;
        }

        /// <summary>The snow mesh's height at a world position.</summary>
        public double Snow(double x, double z)
        {
            int i = (int)Math.Floor(x / 4), j = (int)Math.Floor(z / 4);
            return TerrainSurface.PlanarHeight((float)Vertex(i, j), (float)Vertex(i + 1, j), (float)Vertex(i, j + 1),
                (float)Vertex(i + 1, j + 1), (float)(x / 4 - i), (float)(z / 4 - j));
        }

        /// <summary>The seed's drops and cliffs over the first 12 km and 900 m to each side.</summary>
        public List<DropFeature> Drops()
        {
            var found = new List<DropFeature>();
            CliffStep.InRect(Seed, Settings, -900, 0, 900, 12000, found);
            return found;
        }

        /// <summary>The first drop of this height, of any seed. Those the canyons and mine shafts would have left out count too: it is the shape that is looked at.</summary>
        public static CliffScene WithDrop(double height, out DropFeature drop)
        {
            for (int seed = 1; seed < 60; seed++)
            {
                var scene = new CliffScene(seed);
                scene.Settings.BigRides = false;
                scene.Settings.SnowTunnels = false;
                foreach (DropFeature d in scene.Drops())
                {
                    if (Math.Abs(d.Height - height) > 1e-6) continue;
                    drop = d;
                    return scene;
                }
            }
            throw new InvalidOperationException("no drop of " + height + " m");
        }

        /// <summary>The face in the space whose origin is the lip's grid corner, so its floats stay small.</summary>
        public RockFaceArt.Built Face(in DropFeature d, bool light, out double originX, out double originZ, int onChunk = 1)
        {
            double ox = Math.Floor(d.LipX / 4) * 4, oz = d.LipZ;
            originX = ox;
            originZ = oz;
            RockFaceSpec spec = CliffStep.Face(Seed, Settings, in d, Snow, ox, oz, light, onChunk);
            spec.Ground = (x, z) => (float)Snow(ox + x, oz + z);
            return RockFaceArt.Build("face", spec);
        }

        /// <summary>The highest of the triangles at (x, z), or NaN where none lies over it.</summary>
        public static double Top(List<Vec3> triangles, double x, double z)
        {
            double best = double.NaN;
            for (int i = 0; i + 2 < triangles.Count; i += 3)
            {
                Vec3 a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                double area = (b.X - a.X) * (double)(c.Z - a.Z) - (c.X - a.X) * (double)(b.Z - a.Z);
                if (Math.Abs(area) < 1e-9) continue;        // upright
                double u = ((x - a.X) * (c.Z - a.Z) - (c.X - a.X) * (z - a.Z)) / area;
                double v = ((b.X - a.X) * (z - a.Z) - (x - a.X) * (b.Z - a.Z)) / area;
                if (u < 0 || v < 0 || u + v > 1) continue;
                double y = a.Y + u * (b.Y - a.Y) + v * (c.Y - a.Y);
                if (double.IsNaN(best) || y > best) best = y;
            }
            return best;
        }

        /// <summary>The furthest down the slope (+z) that the triangles reach at (x, y), or NaN where they are not met.</summary>
        public static double Front(IList<Vec3> triangles, double x, double y)
        {
            double best = double.NaN;
            for (int i = 0; i + 2 < triangles.Count; i += 3)
            {
                Vec3 a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                double area = (b.X - a.X) * (double)(c.Y - a.Y) - (c.X - a.X) * (double)(b.Y - a.Y);
                if (Math.Abs(area) < 1e-9) continue;        // edge on
                double u = ((x - a.X) * (c.Y - a.Y) - (c.X - a.X) * (y - a.Y)) / area;
                double v = ((b.X - a.X) * (y - a.Y) - (x - a.X) * (b.Y - a.Y)) / area;
                if (u < 0 || v < 0 || u + v > 1) continue;
                double z = a.Z + u * (b.Z - a.Z) + v * (c.Z - a.Z);
                if (double.IsNaN(best) || z > best) best = z;
            }
            return best;
        }
    }
}
