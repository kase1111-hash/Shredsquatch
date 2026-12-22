using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the trick park's tests stand on: the mountain round the first parks as its 4 m grid draws it,
    /// with a stand-in for the scene's base noise, and the park's items, all in course metres.
    /// </summary>
    internal sealed class TrickParkScene
    {
        public const double Chunk = 256;
        public const double Spacing = 4;

        public readonly int Seed;
        public readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();
        private readonly CourseSectionsTests.SceneNoise _noise;
        private readonly Dictionary<(int, int), float> _vertices = new Dictionary<(int, int), float>();

        public TrickParkScene(int seed)
        {
            Seed = seed;
            _noise = new CourseSectionsTests.SceneNoise(seed);
        }

        /// <summary>The course z of a park's first metre.</summary>
        public static double Start(int cycle) => CourseMap.SectionStart(CourseSection.TrickPark, cycle);

        /// <summary>The snow's height at one of the mountain's vertices.</summary>
        public float Vertex(int i, int j)
        {
            if (_vertices.TryGetValue((i, j), out float y)) return y;
            double x = i * Spacing, z = j * Spacing;
            y = (float)(CourseMap.SettleNoise(Settings, _noise.At(x, z), x, z) * 50 - CourseMap.Drop(z)
                + TerrainFeatures.HeightOffset(Seed, Settings, x, z));
            _vertices.Add((i, j), y);
            return y;
        }

        /// <summary>The snow mesh's height at a course position.</summary>
        public float Snow(double x, double z)
        {
            int i = (int)Math.Floor(x / Spacing), j = (int)Math.Floor(z / Spacing);
            return TerrainSurface.PlanarHeight(Vertex(i, j), Vertex(i + 1, j), Vertex(i, j + 1), Vertex(i + 1, j + 1),
                (float)(x / Spacing - i), (float)(z / Spacing - j));
        }

        /// <summary>The items of chunk (cx, cz).</summary>
        public List<TrickParkItem> InChunk(int cx, int cz)
        {
            var items = new List<TrickParkItem>();
            TrickParkLayout.ItemsInRect(Seed, Settings, (cx - 0.5) * Chunk, (cz - 0.5) * Chunk, (cx + 0.5) * Chunk, (cz + 0.5) * Chunk, items);
            return items;
        }

        /// <summary>The middle lane's items of a park (its own fences and the point at its left corner among them).</summary>
        public List<TrickParkItem> Lane(int cycle = 0)
        {
            double z = Start(cycle);
            var items = new List<TrickParkItem>();
            TrickParkLayout.ItemsInRect(Seed, Settings, -256.5, z, 256.5, z + CourseMap.TrickParkLength, items);
            return items;
        }

        /// <summary>A park's chunks across two lanes: the first park's rows are 65 to 68.</summary>
        public static IEnumerable<(int cx, int cz)> Chunks(int cycle = 0)
        {
            int first = (int)Math.Floor(Start(cycle) / Chunk + 0.5), last = (int)Math.Floor((Start(cycle) + CourseMap.TrickParkLength) / Chunk + 0.5);
            for (int cz = first; cz <= last; cz++)
            {
                for (int cx = -1; cx <= 2; cx++) yield return (cx, cz);
            }
        }

        /// <summary>The upright normal of triangle i of a list, as Unity draws it: (b - a) x (c - a).</summary>
        public static Vec3 Normal(List<Vec3> triangles, int i)
        {
            return Vec3.Cross(triangles[3 * i + 1] - triangles[3 * i], triangles[3 * i + 2] - triangles[3 * i]);
        }
    }
}
