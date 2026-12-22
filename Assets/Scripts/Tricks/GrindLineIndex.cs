using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// Grind lines by 32 m cell (GrindLineRules.CellOf), so GrindLineGate looks only at the lines
    /// near the rider. A line registers in its Start and leaves in OnDisable/OnDestroy. Nothing
    /// moves once registered: lines are built in place and lift cables stand still.
    /// </summary>
    public static class GrindLineIndex
    {
        private static readonly Dictionary<long, List<GrindSurface>> _cells = new Dictionary<long, List<GrindSurface>>();
        private static readonly Dictionary<GrindSurface, List<long>> _lineCells = new Dictionary<GrindSurface, List<long>>();
        private static readonly Stack<List<GrindSurface>> _spareCellLists = new Stack<List<GrindSurface>>();
        private static readonly Stack<List<long>> _spareKeyLists = new Stack<List<long>>();

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _cells.Clear();
            _lineCells.Clear();
            _spareCellLists.Clear();
            _spareKeyLists.Clear();
        }

        /// <summary>Lines registered.</summary>
        public static int Count => _lineCells.Count;

        /// <summary>Adds a line to every cell its points' XZ box (plus CaptureHalfWidth) touches; idempotent.</summary>
        public static void Register(GrindSurface line)
        {
            if (line == null || _lineCells.ContainsKey(line)) return;

            Vector3[] points = line.LocalPoints;
            Transform t = line.transform;
            Vector3 first = t.position;
            float minX = first.x, maxX = first.x, minZ = first.z, maxZ = first.z;
            if (points != null)
            {
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 w = t.TransformPoint(points[i]);
                    minX = Mathf.Min(minX, w.x);
                    maxX = Mathf.Max(maxX, w.x);
                    minZ = Mathf.Min(minZ, w.z);
                    maxZ = Mathf.Max(maxZ, w.z);
                }
            }

            float pad = GrindLineRules.CaptureHalfWidth;
            int x0 = Cell(minX - pad), x1 = Cell(maxX + pad), z0 = Cell(CourseOrigin.CourseZ(minZ - pad)), z1 = Cell(CourseOrigin.CourseZ(maxZ + pad));
            List<long> keys = _spareKeyLists.Count > 0 ? _spareKeyLists.Pop() : new List<long>();
            for (int cx = x0; cx <= x1; cx++)
            {
                for (int cz = z0; cz <= z1; cz++)
                {
                    long key = GrindLineRules.CellOf((cx + 0.5f) * GrindLineRules.CellSize, (cz + 0.5f) * GrindLineRules.CellSize);
                    if (!_cells.TryGetValue(key, out List<GrindSurface> list))
                    {
                        list = _spareCellLists.Count > 0 ? _spareCellLists.Pop() : new List<GrindSurface>();
                        _cells[key] = list;
                    }
                    list.Add(line);
                    keys.Add(key);
                }
            }
            _lineCells[line] = keys;
        }

        /// <summary>Removes a line from every cell.</summary>
        public static void Unregister(GrindSurface line)
        {
            if (ReferenceEquals(line, null) || !_lineCells.TryGetValue(line, out List<long> keys)) return;

            for (int i = 0; i < keys.Count; i++)
            {
                if (!_cells.TryGetValue(keys[i], out List<GrindSurface> list)) continue;
                list.Remove(line);
                if (list.Count == 0)
                {
                    _cells.Remove(keys[i]);
                    _spareCellLists.Push(list);
                }
            }
            _lineCells.Remove(line);
            keys.Clear();
            _spareKeyLists.Push(keys);
        }

        /// <summary>Clears results and fills it with the lines within radius of world (by cell), each once, none destroyed.</summary>
        public static void Query(Vector3 world, float radius, List<GrindSurface> results)
        {
            if (results == null) return;
            results.Clear();
            if (_cells.Count == 0) return;

            int x0 = Cell(world.x - radius), x1 = Cell(world.x + radius);
            int z0 = Cell(CourseOrigin.CourseZ(world.z - radius)), z1 = Cell(CourseOrigin.CourseZ(world.z + radius));
            for (int cx = x0; cx <= x1; cx++)
            {
                for (int cz = z0; cz <= z1; cz++)
                {
                    long key = GrindLineRules.CellOf((cx + 0.5f) * GrindLineRules.CellSize, (cz + 0.5f) * GrindLineRules.CellSize);
                    if (!_cells.TryGetValue(key, out List<GrindSurface> list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        GrindSurface line = list[i];
                        if (line == null || results.Contains(line)) continue;
                        results.Add(line);
                    }
                }
            }
        }

        // Cells count along the course (z through CourseOrigin), so a line keeps its cells when the
        // world moves under it
        private static int Cell(double v)
        {
            return (int)System.Math.Floor(v / GrindLineRules.CellSize);
        }
    }
}
