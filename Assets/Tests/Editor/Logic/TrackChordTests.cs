using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A line's straight segments against the snow as it is drawn: flat triangles on the game's
    /// 4 m grid, folded along the grid lines and the cells' diagonals. Each segment starts and
    /// ends TrackProfile.SurfaceLift above the snow and sags toward it over a convex fold; what
    /// sinks below the snow is hidden. Over the rollers the crease rule never fires (it compares
    /// the smooth normal, taken a grid spacing either side), so the spacing alone keeps a line on
    /// the snow there.
    /// </summary>
    [TestFixture]
    public class TrackChordTests
    {
        // The game's mountain (GameScene): vertices 4 m apart (256 m chunks, 65 a side), falling at
        // the course's grade (CourseMap.Drop), here with the rollers on it and no other feature
        private const float Grid = 4f;

        // A rider at an NPC's pace, moved once a frame at 60 frames a second
        private const float Speed = 27f;
        private const float FrameStep = Speed / 60f;

        // Each line runs this far down, straight or in S-turns swinging this far either side
        // (the riders swing 5-8 m), on this many lines through each roller field
        private const float Stretch = 400f;
        private const float Swing = 6f;
        private const int Columns = 3;

        // Where the rollers have grown to 1.25 m (past the forest's start) and to 1.6 m (past the
        // steep zone's start), and how far down to look for a field of them at full strength
        private static readonly float[] RollerZones = { 2400f, 5600f };
        private const float SearchDepth = 2000f;

        private static readonly int[] Seeds = { 42, 777 };

        private readonly TerrainFeatureSettings _rollers = new TerrainFeatureSettings
        {
            Chutes = false,
            Drops = false,
            ParkLines = false,
            Cliffs = false,
            Runs = false,
            Glacier = false
        };

        private readonly List<float> _breaks = new List<float>();
        private int _seed;

        /// <summary>How much of the lines ridden lay under the snow.</summary>
        private struct Sag
        {
            public double Length;     // metres of line laid
            public double Under;      // metres of it below the drawn snow
            public double Deepest;    // metres below at the worst
        }

        private struct Direction
        {
            public float X, Y, Z;
        }

        [Test]
        public void OverRollers_AnNpcLine_StaysOnTheSnow_AsWellAsTheBoards()
        {
            foreach (int seed in Seeds)
            {
                _seed = seed;
                foreach (float zone in RollerZones)
                {
                    float top = FindField(zone, out List<float> columns);
                    Assert.AreEqual(Columns, columns.Count, $"seed {seed}: no rollers at full strength below {zone} m to ride");

                    Sag npc = default, board = default, sparse = default;
                    foreach (float x in columns)
                    {
                        foreach (bool turns in new[] { false, true })
                        {
                            Ride(new TrackPen(TrackProfile.NpcMinSpacing, TrackProfile.NpcMaxSpacing), x, top, turns, ref npc);
                            Ride(new TrackPen(), x, top, turns, ref board);
                            Ride(new TrackPen(TrackProfile.NpcMinSpacing, 2.5f), x, top, turns, ref sparse);
                        }
                    }

                    string where = $"seed {seed}, the rollers from {top} m";
                    Assert.Greater(npc.Length, Columns * 2 * Stretch * 0.95, where + ": the lines should be laid all the way down");
                    Assert.LessOrEqual(npc.Under, board.Under + 0.01,
                        where + $": an NPC line lay {npc.Under:F2} m under the snow, the board's {board.Under:F2} m");
                    Assert.LessOrEqual(npc.Deepest, board.Deepest + 1e-4,
                        where + $": an NPC line sank {npc.Deepest * 100:F2} cm, the board's {board.Deepest * 100:F2} cm");

                    // These rollers are steep enough to tell: segments 2.5 m long sink several times as much
                    // (the rollers grown with the grade sink the board's own a little more)
                    Assert.Greater(sparse.Under, 1.0 + 3 * board.Under,
                        where + $": a line laid every 2.5 m lay only {sparse.Under:F2} m under the snow");
                }
            }
        }

        // The first stretch below zone with Columns lines down it where the rollers are at full strength all the way
        private float FindField(float zone, out List<float> columns)
        {
            columns = new List<float>();
            for (float top = zone; top < zone + SearchDepth; top += 200f)
            {
                columns.Clear();
                for (float x = -6000f; x < 6000f && columns.Count < Columns; x += 23f)
                {
                    if (FullStrength(x, top)) columns.Add(x);
                }
                if (columns.Count == Columns) return top;
            }
            return zone;
        }

        private bool FullStrength(float x, float top)
        {
            for (float z = top; z <= top + Stretch; z += 10f)
            {
                if (TerrainFeatures.RollerWeight(_seed, x, z) < 0.999) return false;
            }
            return true;
        }

        // One line from (x0, top) down Stretch metres, laid by the pen as SnowTrackSystem lays a
        // stroke: the crease rule is told how far the smooth normal has turned since the last
        // section, and every section lies on the drawn snow plus the lift
        private void Ride(TrackPen pen, float x0, float top, bool turns, ref Sag sag)
        {
            float wavelength = NpcSteering.CarveWavelength(Speed, Swing);
            float lastX = 0f, lastZ = 0f;
            Direction lastNormal = default;
            bool hasSection = false;

            for (float z = top; z < top + Stretch; z += FrameStep)
            {
                float phase = 2f * MathF.PI * (z - top) / wavelength;
                float x = turns ? x0 + Swing * MathF.Sin(phase) : x0;
                float heading = turns ? MathF.Atan(Swing * 2f * MathF.PI / wavelength * MathF.Cos(phase)) : 0f;
                float fold = hasSection ? Angle(Normal(x, z), lastNormal) : 0f;

                PenStep step = pen.Move(x, z, heading, true, fold);
                if (step == PenStep.Started)
                {
                    lastX = x;
                    lastZ = z;
                    lastNormal = Normal(x, z);
                    hasSection = true;
                    continue;
                }

                for (int k = 0; k < pen.Count; k++)
                {
                    pen.Section(k, out float sx, out float sz, out _, out _);
                    Segment(lastX, lastZ, sx, sz, ref sag);
                    lastX = sx;
                    lastZ = sz;
                    lastNormal = Normal(sx, sz);
                }
            }
        }

        // The gap between a segment and the snow is straight between the grid lines and diagonals
        // it crosses (the snow is flat in between), so those points and its ends tell all of it
        private void Segment(float ax, float az, float bx, float bz, ref Sag sag)
        {
            float ay = Drawn(ax, az) + TrackProfile.SurfaceLift;
            float by = Drawn(bx, bz) + TrackProfile.SurfaceLift;
            float length = MathF.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));

            _breaks.Clear();
            _breaks.Add(0f);
            _breaks.Add(1f);
            Crossings(ax, bx);
            Crossings(az, bz);
            Crossings(ax - az, bx - bz);    // the diagonals run along x - z = a multiple of the grid
            _breaks.Sort();

            float lastT = 0f, lastGap = 0f;
            for (int k = 0; k < _breaks.Count; k++)
            {
                float t = _breaks[k];
                float gap = ay + (by - ay) * t - Drawn(ax + (bx - ax) * t, az + (bz - az) * t);
                if (-gap > sag.Deepest) sag.Deepest = -gap;
                if (k > 0) sag.Under += length * (t - lastT) * Below(lastGap, gap);
                lastT = t;
                lastGap = gap;
            }
            sag.Length += length;
        }

        // Where the way from a to b crosses a multiple of the grid, as shares of the way along
        private void Crossings(float a, float b)
        {
            if (a == b) return;
            float low = Math.Min(a, b);
            float high = Math.Max(a, b);
            for (float line = MathF.Ceiling(low / Grid) * Grid; line < high; line += Grid)
            {
                _breaks.Add((line - a) / (b - a));
            }
        }

        // The share of a stretch below the snow, its gap going straight from a to b
        private static float Below(float a, float b)
        {
            if (a >= 0f && b >= 0f) return 0f;
            if (a <= 0f && b <= 0f) return 1f;
            return a < 0f ? a / (a - b) : b / (b - a);
        }

        // The snow at grid point (i, j): the grade and the rollers, as TerrainGenerator adds them
        private float Vertex(int i, int j)
        {
            double x = i * (double)Grid;
            double z = j * (double)Grid;
            return (float)(-CourseMap.Drop(z) + TerrainFeatures.HeightOffset(_seed, _rollers, x, z));
        }

        // The snow as it is drawn: the flat triangle under (x, z)
        private float Drawn(float x, float z)
        {
            Cell(x, z, out float h00, out float h10, out float h01, out float h11, out float tx, out float tz);
            return TerrainSurface.PlanarHeight(h00, h10, h01, h11, tx, tz);
        }

        // The smooth height TerrainGenerator.TryGetGroundHeight gives
        private float Smooth(float x, float z)
        {
            Cell(x, z, out float h00, out float h10, out float h01, out float h11, out float tx, out float tz);
            return TerrainSurface.BilinearHeight(h00, h10, h01, h11, tx, tz);
        }

        private void Cell(float x, float z, out float h00, out float h10, out float h01, out float h11,
            out float tx, out float tz)
        {
            int i = (int)MathF.Floor(x / Grid);
            int j = (int)MathF.Floor(z / Grid);
            tx = x / Grid - i;
            tz = z / Grid - j;
            h00 = Vertex(i, j);
            h10 = Vertex(i + 1, j);
            h01 = Vertex(i, j + 1);
            h11 = Vertex(i + 1, j + 1);
        }

        // SnowTrackSystem's smooth normal: central differences of the smooth height, a grid spacing either side
        private Direction Normal(float x, float z)
        {
            float east = Smooth(x + Grid, z);
            float west = Smooth(x - Grid, z);
            float south = Smooth(x, z + Grid);
            float north = Smooth(x, z - Grid);

            var normal = new Direction { X = west - east, Y = 2f * Grid, Z = north - south };
            float length = MathF.Sqrt(normal.X * normal.X + normal.Y * normal.Y + normal.Z * normal.Z);
            normal.X /= length;
            normal.Y /= length;
            normal.Z /= length;
            return normal;
        }

        // Degrees between two unit normals (Vector3.Angle)
        private static float Angle(Direction a, Direction b)
        {
            float dot = a.X * b.X + a.Y * b.Y + a.Z * b.Z;
            return MathF.Acos(Math.Clamp(dot, -1f, 1f)) * 57.29578f;
        }
    }
}
