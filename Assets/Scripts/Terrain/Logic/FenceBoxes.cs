using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>One solid box of a fence or of a rail's side: its middle, the way it runs (unit, tipped with the slope, never rolled) and its half sizes (X across, Y up, Z along).</summary>
    public struct FenceBox
    {
        public Vec3 Centre;
        public Vec3 Forward;
        public Vec3 Half;

        /// <summary>Straight up out of the box's top.</summary>
        public Vec3 Up => (Vec3.Up - Forward * Forward.Y).Normalized();

        /// <summary>The top's height at a share of the way along (0 the uphill end, 1 the other).</summary>
        public float TopAt(float share)
        {
            return Centre.Y + Up.Y * Half.Y + Forward.Y * Half.Z * (2f * share - 1f);
        }
    }

    /// <summary>
    /// Where a fence or a rail is solid from the side: boxes up to LongestBox long under its top edge,
    /// one for every stretch that runs straight. The top of a box stays Under below the fence's own top, so
    /// a tap hop clears it with time to spare. A rail is solid only where it stands between LeastLine and
    /// RideUnder over the snow: its low end can be ridden onto, and a high one can be ridden under.
    /// FenceSolids makes the colliders. Engine-free.
    /// </summary>
    public static class FenceBoxes
    {
        /// <summary>A box's top is this far under the fence's top or the rail's riding line (m)...</summary>
        public const float Under = 0.35f;
        /// <summary>...but never this near the snow (m): over the step the rider's controller climbs (0.3).</summary>
        public const float LeastTop = 0.35f;
        /// <summary>A rail lower over the snow than this has no solid side (m): it is ridden onto here.</summary>
        public const float LeastLine = 0.5f;
        /// <summary>A rail whose line is higher than this is ridden under (m): a standing rider, a deck and some room.</summary>
        public const float RideUnder = 2.25f;
        /// <summary>A box reaches this far into the snow (m).</summary>
        public const float Deep = 1f;
        /// <summary>Longest a box may be (m).</summary>
        public const float LongestBox = 9f;
        /// <summary>A box may stand this far off the fence it stands for (m), up or across.</summary>
        public const float OffLine = 0.1f;
        /// <summary>Half the width of a thin fence's box (m).</summary>
        public const float ThinHalf = 0.1f;

        // A bit of a box shorter than this is left out (m)
        private const float LeastLength = 0.3f;

        /// <summary>
        /// The boxes of one unbroken line, added to output. line: points in riding order, Y the top edge
        /// (a fence) or the riding line (a rail); snow: the snow's height at each. ridden: a rail, solid only
        /// between LeastLine and RideUnder; else a fence, solid everywhere it stands. half: half its width.
        /// </summary>
        public static void Plan(IReadOnlyList<Vec3> line, IReadOnlyList<float> snow, float half, bool ridden, List<FenceBox> output)
        {
            if (line == null || snow == null || output == null || line.Count < 2 || snow.Count < line.Count) return;

            // The stretches to be solid, cut where the line leaves the band, as runs of points
            var points = new List<Vec3>(line.Count + 2);
            var ground = new List<float>(line.Count + 2);
            for (int i = 0; i < line.Count - 1; i++)
            {
                float from = 0f, to = 1f;
                if (ridden && !Band(line[i].Y - snow[i], line[i + 1].Y - snow[i + 1], out from, out to))
                {
                    Boxes(points, ground, half, output);
                    continue;
                }
                if (points.Count == 0 || from > 0f)
                {
                    Boxes(points, ground, half, output);
                    points.Add(Vec3.Lerp(line[i], line[i + 1], from));
                    ground.Add(snow[i] + (snow[i + 1] - snow[i]) * from);
                }
                points.Add(Vec3.Lerp(line[i], line[i + 1], to));
                ground.Add(snow[i] + (snow[i + 1] - snow[i]) * to);
                if (to < 1f) Boxes(points, ground, half, output);
            }
            Boxes(points, ground, half, output);
        }

        // The share of a stretch over which its height over the snow is in the band; false when none is
        private static bool Band(float a, float b, out float from, out float to)
        {
            from = 0f;
            to = 1f;
            float d = b - a;
            if (Math.Abs(d) < 1e-5f) return a >= LeastLine && a <= RideUnder;
            float low = (LeastLine - a) / d, high = (RideUnder - a) / d;
            from = Math.Max(0f, Math.Min(low, high));
            to = Math.Min(1f, Math.Max(low, high));
            return to > from + 1e-4f;
        }

        // One run of points as boxes, each as long as the run stays straight under it; empties the lists
        private static void Boxes(List<Vec3> points, List<float> ground, float half, List<FenceBox> output)
        {
            int first = 0;
            while (first < points.Count - 1)
            {
                int last = first + 1;
                while (last + 1 < points.Count && Straight(points, first, last + 1)) last++;
                AddBox(points, ground, first, last, half, output);
                first = last;
            }
            points.Clear();
            ground.Clear();
        }

        private static bool Straight(List<Vec3> points, int first, int last)
        {
            Vec3 a = points[first], way = points[last] - a;
            float length = way.Length;
            if (length > LongestBox || !(length > 1e-4f)) return false;
            way = way * (1f / length);
            for (int i = first + 1; i < last; i++)
            {
                Vec3 off = points[i] - a;
                off = off - way * Vec3.Dot(off, way);
                if (off.Length > OffLine) return false;
            }
            return true;
        }

        private static void AddBox(List<Vec3> points, List<float> ground, int first, int last, float half, List<FenceBox> output)
        {
            Vec3 a = points[first], b = points[last];
            float length = (b - a).Length;
            if (length < LeastLength) return;
            Vec3 forward = (b - a) * (1f / length);

            // The top under the line, and lifted as one where that would be too near the snow; the bottom under the lowest snow
            float drop = Under, depth = 0f;
            for (int i = first; i <= last; i++)
            {
                float over = LineAt(a, b, points[i]) - ground[i];
                drop = Math.Min(drop, over - LeastTop);
                depth = Math.Max(depth, over);
            }
            drop = Math.Max(0f, drop);

            float tall = depth - drop + Deep;                       // straight up and down
            float up = (float)Math.Sqrt(Math.Max(0f, 1f - forward.Y * forward.Y));
            var box = new FenceBox { Forward = forward, Half = new Vec3(half, 0.5f * tall * up, 0.5f * length) };
            box.Centre = (a + b) * 0.5f - Vec3.Up * drop - box.Up * box.Half.Y;
            output.Add(box);
        }

        // The straight line's height over a point near it
        private static float LineAt(Vec3 a, Vec3 b, Vec3 p)
        {
            float dx = b.X - a.X, dz = b.Z - a.Z;
            float plan = dx * dx + dz * dz;
            float t = plan > 1e-8f ? ((p.X - a.X) * dx + (p.Z - a.Z) * dz) / plan : 0f;
            return a.Y + (b.Y - a.Y) * Math.Max(0f, Math.Min(1f, t));
        }
    }

    /// <summary>
    /// Fence spans, given in any order that goes down each fence, joined into the unbroken fences they
    /// make, and then into their solid boxes. Engine-free.
    /// </summary>
    public sealed class FenceRuns
    {
        private sealed class Run
        {
            public readonly List<Vec3> Top = new List<Vec3>();
            public readonly List<float> Snow = new List<float>();
        }

        private readonly List<Run> _runs = new List<Run>();

        /// <summary>Unbroken fences so far.</summary>
        public int Count => _runs.Count;

        /// <summary>One span between two posts: where they stand on the snow (Y the snow), and how high its top is over it.</summary>
        public void Add(Vec3 foot, Vec3 nextFoot, float height)
        {
            Run run = null;
            for (int i = _runs.Count - 1; i >= 0 && run == null; i--)
            {
                List<Vec3> top = _runs[i].Top;
                Vec3 gap = top[top.Count - 1] - foot;
                if (gap.X * gap.X + gap.Z * gap.Z < 0.01f) run = _runs[i];
            }
            if (run == null)
            {
                run = new Run();
                run.Top.Add(foot + Vec3.Up * height);
                run.Snow.Add(foot.Y);
                _runs.Add(run);
            }
            run.Top.Add(nextFoot + Vec3.Up * height);
            run.Snow.Add(nextFoot.Y);
        }

        /// <summary>The boxes of every fence, added to output.</summary>
        public void Boxes(float half, List<FenceBox> output)
        {
            for (int i = 0; i < _runs.Count; i++) FenceBoxes.Plan(_runs[i].Top, _runs[i].Snow, half, false, output);
        }
    }
}
