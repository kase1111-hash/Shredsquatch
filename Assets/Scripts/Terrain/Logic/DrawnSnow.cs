using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The snow as a chunk draws it, in the chunk's own heights and past its edges too: the planes between
    /// the grid's vertices, each vertex worked out once. The heights asked for are course heights, never the
    /// world's: a wall is built a face a frame, and when the world is moved in between (CourseOrigin) every
    /// world height changes by hundreds of metres while the course's stay what they were. Engine-free.
    /// </summary>
    public sealed class DrawnSnow
    {
        private readonly double _originX, _originZ, _spacing, _lift;
        private readonly Func<double, double, double> _courseHeight;
        private readonly Dictionary<(int, int), float> _known = new Dictionary<(int, int), float>();

        /// <summary>
        /// originX, originZ: the chunk's middle on the course. spacing: metres between vertices.
        /// middleHeight: the snow there in the chunk's own heights. courseHeight: the course height of the
        /// snow at a course (x, z), the same whenever it is asked.
        /// </summary>
        public DrawnSnow(double originX, double originZ, double spacing, double middleHeight, Func<double, double, double> courseHeight)
        {
            _originX = originX;
            _originZ = originZ;
            _spacing = spacing > 0 ? spacing : 1;
            _courseHeight = courseHeight ?? throw new ArgumentNullException(nameof(courseHeight));

            // The step from the course's heights to the chunk's own, at a vertex they share
            _lift = middleHeight - courseHeight(originX, originZ);
        }

        /// <summary>The snow's height at a course (x, z), in the chunk's own heights.</summary>
        public double At(double x, double z)
        {
            double gx = (x - _originX) / _spacing, gz = (z - _originZ) / _spacing;
            int i = (int)Math.Floor(gx), j = (int)Math.Floor(gz);
            return TerrainSurface.PlanarHeight(Vertex(i, j), Vertex(i + 1, j), Vertex(i, j + 1), Vertex(i + 1, j + 1),
                (float)(gx - i), (float)(gz - j));
        }

        private float Vertex(int i, int j)
        {
            if (!_known.TryGetValue((i, j), out float y))
            {
                y = (float)(_courseHeight(_originX + i * _spacing, _originZ + j * _spacing) + _lift);
                _known.Add((i, j), y);
            }
            return y;
        }
    }
}
