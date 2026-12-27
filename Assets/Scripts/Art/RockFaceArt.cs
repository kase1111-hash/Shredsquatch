using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A cliff's face of rock: layered and fractured, truly vertical, with a broken edge. Thick beds of
    /// rock split into blocks along upright cracks, each block standing out of the wall by its own
    /// amount, with thin dark beds eaten back between them; the beds dip a little and cut across the
    /// face, so its edge and foot slice through them. Buttresses and hollows swell through the whole
    /// height and carry the edge in and out with them. Snow lies on the ledges, drifts against the foot
    /// and caps the top; beside the lane broken horns of rock rise through the cap, one here and one there with
    /// room to ride between them, and rubble lies below.
    ///
    /// Nothing hangs out further below than MostOverhang back under the edge, and nothing in the first
    /// LipClear metres under it stands out past it, so a board leaves the cap over a clean 90 degree
    /// edge. Built also: the triangles to ride into (Solid) and the flat top to ride on (Cap).
    ///
    /// Every vertex depends only on the seed, its place on the course and the two pieces of the line
    /// either side, so the pieces of one wall built by two chunks share their seam exactly.
    /// </summary>
    public static class RockFaceArt
    {
        /// <summary>Part names. The snow is GroundScatter.SnowPart, so it is drawn with the terrain's snow.</summary>
        public const string RockPart = "RockFace";
        public const string DarkPart = "RockFaceDark";

        /// <summary>No rock or snow hangs out over the rock below it by more than this (m).</summary>
        public const float MostOverhang = 0.4f;

        /// <summary>For this far (m) under the edge no rock stands out past it.</summary>
        public const float LipClear = 1.5f;

        /// <summary>The cap's solid edge stands this far (m) out past the rock, so the board never touches rock going over.</summary>
        public const float CapEdge = 0.1f;

        /// <summary>The cap's snow is this thick (m) at the edge at least; it hangs up to MoreCap thicker over the low places in the rock.</summary>
        public const float CapThickness = 0.22f;
        public const float MoreCap = 0.85f;

        /// <summary>Rubble in a lane stands no higher than this (m) over the snow, and is not solid.</summary>
        public const float ClearRubble = 0.3f;

        /// <summary>Horns over the edge stand one to this many metres at most, each no wider than HornReach, so a rider passes between any two.</summary>
        public const float HornPitch = 4f, HornReach = 2.2f;

        public const int SaltMass = 262;
        public const int SaltBlock = 263;
        public const int SaltLayer = 264;
        public const int SaltJoint = 265;
        public const int SaltHorn = 266;
        public const int SaltSnow = 267;
        public const int SaltRubble = 268;

        private const float Rough = 0.1f;           // every corner is shaken in or out by up to this much
        private const float Hollow = MostOverhang - 2f * Rough;    // the furthest a bed is eaten back
        private const float Sink = 0.9f;            // the rock reaches this far under the snow at its foot
        private const float RampLedge = 0.35f;      // the widest ledge that comes up out of falling snow: under half a rider's width
        private const float Smoothness = 0.1f;
        private static readonly ArtColor SnowColor = new ArtColor(0.95f, 0.97f, 1.00f);

        /// <summary>A face as built: the model to draw, and two triangle lists (three points each, in the same space).</summary>
        public sealed class Built
        {
            public ArtModel Model;

            /// <summary>The rock a rider can hit: fronts, sides, ledges, horns and big rubble.</summary>
            public readonly List<Vec3> Solid = new List<Vec3>();

            /// <summary>Clear ice over the rock, ridden as the cap is but with no grip on it. It lies where the cap has a hole for it.</summary>
            public readonly List<Vec3> Ice = new List<Vec3>();

            /// <summary>Further bodies of rock that stand apart from Solid, each to be a collider of its own (CragArt's pairs).</summary>
            public readonly List<List<Vec3>> MoreSolids = new List<List<Vec3>>();

            /// <summary>One more body, empty as yet.</summary>
            public List<Vec3> NewSolid()
            {
                var solid = new List<Vec3>();
                MoreSolids.Add(solid);
                return solid;
            }

            /// <summary>The top of the snow cap, out to its edge, with a short upright skirt: to be ridden on, and not rock.</summary>
            public readonly List<Vec3> Cap = new List<Vec3>();

            /// <summary>The horns' share of Solid once more, for a wall that is not ridden into block by block but along a smooth guide (CanyonFaces).</summary>
            public readonly List<Vec3> Horns = new List<Vec3>();
        }

        // One upright crack line down the face, where two blocks may meet
        private struct Station
        {
            public float X, Z;              // on the line
            public float AlongX, AlongZ;    // along the piece; zero at a corner, where cracks stay put
            public float OutX, OutZ;        // out of the wall, stretched at corners so the faces stay flat
            public float LipY, FootY;
            public float BackX, BackY, BackZ;
            public int KeyA, KeyB;          // its place on the course, for hashing
            public float[] Y;               // the height of every bed's boundary here, between foot and top
            public float SnowEdge, CapReach;
            public float RockTop;           // where the rock ends and the cap's snow starts
            public Vec3 Up;                 // the cap's slope here, for smooth shading
        }

        // The blocks between two stations, one per bed
        private struct Slice
        {
            public bool Draw, Clear, Skip;  // Skip: no length, only the cap's back edge moves
            public float Crest;
            public float Rim;               // how far the top block stands out of the line
            public float[] Depth;           // per bed
        }

        private sealed class Work
        {
            public RockFaceSpec Spec;
            public Built Out;
            public ArtPart Rock, Dark, Snow, Gravel;     // Gravel: null until there is some
            public ArtPart[] Layers;        // what the thick beds are drawn in, one after the other (RockFaceSpec.Layers); null: all in Rock
            public List<Station> Stations = new List<Station>();
            public List<Slice> Slices = new List<Slice>();
            public int Beds;                // beds run between boundaries n and n + 1; even beds are thick
            public bool[] DarkBed;
            public int First;               // the number of the lowest thick bed on the whole course
            public double DipX, DipZ;
        }

        /// <summary>Builds the face. An empty model for a line of fewer than two points.</summary>
        public static Built Build(string name, RockFaceSpec spec)
        {
            var result = new Built { Model = new ArtModel { Name = name } };
            if (spec == null || spec.Line.Count < 2) return result;

            var w = new Work { Spec = spec, Out = result };
            w.Rock = Part(result.Model, RockPart, spec.Rock, Smoothness);
            w.Dark = Part(result.Model, DarkPart, spec.Rock.Scaled(0.7f), Smoothness);
            w.Snow = Part(result.Model, GroundScatter.SnowPart, SnowColor, 0.3f);
            if (spec.Layers != null && spec.Layers.Length > 0)
            {
                w.Layers = new ArtPart[spec.Layers.Length + 1];
                w.Layers[0] = w.Rock;
                for (int k = 0; k < spec.Layers.Length; k++) w.Layers[k + 1] = Part(result.Model, RockPart + (k + 2), spec.Layers[k], Smoothness);
            }

            LayStations(w);
            LayBeds(w);
            CarveBlocks(w);
            for (int q = 0; q < w.Slices.Count; q++)
            {
                if (!w.Slices[q].Draw) continue;
                PutCap(w, q);
                if (w.Slices[q].Skip) continue;
                PutBlocks(w, q);
                PutHorns(w, q);
                PutFoot(w, q);
            }
            return result;
        }

        private static ArtPart Part(ArtModel model, string name, ArtColor color, float smoothness)
        {
            var part = new ArtPart { Name = name, Color = color, Smoothness = smoothness, Texture = name == GroundScatter.SnowPart ? ArtTexture.None : ArtTexture.Rock };
            model.Parts.Add(part);
            return part;
        }

        #region Lines, beds and blocks

        // Cuts each piece of the line into blocks' widths, and stands a station at every cut
        private static void LayStations(Work w)
        {
            List<RockFaceSpec.Point> line = w.Spec.Line;
            float block = w.Spec.DrawnBlock;
            float turn = w.Spec.Flip ? -1f : 1f;

            for (int i = 0; i + 1 < line.Count; i++)
            {
                RockFaceSpec.Point p = line[i], n = line[i + 1];
                float dx = n.X - p.X, dz = n.Z - p.Z;
                float length = MathF.Sqrt(dx * dx + dz * dz);
                bool skip = length < 0.05f;
                Station start = At(w, p, n, 0f);
                int cuts = skip ? 1 : Math.Max(1, (int)MathF.Round(length / block));
                if (cuts > 1 && !w.Spec.Light && Pick(w.Spec.Seed, start, 0, 13, SaltBlock) < 0.3) cuts++;
                float ax = skip ? 0f : dx / length, az = skip ? 0f : dz / length;

                for (int c = 0; c < cuts; c++)
                {
                    float uneven = c == 0 ? 0f : (float)Pick(w.Spec.Seed, start, c, 14, SaltBlock) - 0.5f;
                    Station s = At(w, p, n, (c + 0.5f * uneven) / cuts);
                    if (c == 0)
                    {
                        Corner(line, i, turn, out s.OutX, out s.OutZ);
                    }
                    else
                    {
                        s.OutX = -az * turn;
                        s.OutZ = ax * turn;
                        s.AlongX = ax * length / cuts;
                        s.AlongZ = az * length / cuts;
                    }
                    w.Stations.Add(s);
                    w.Slices.Add(new Slice { Draw = p.Draw, Clear = p.Clear, Crest = p.Crest, Skip = skip });
                }
            }

            RockFaceSpec.Point last = line[line.Count - 1];
            Station end = At(w, last, last, 0f);
            Corner(line, line.Count - 1, turn, out end.OutX, out end.OutZ);
            w.Stations.Add(end);
        }

        private static Station At(Work w, RockFaceSpec.Point p, RockFaceSpec.Point n, float t)
        {
            var s = new Station
            {
                X = p.X + (n.X - p.X) * t, Z = p.Z + (n.Z - p.Z) * t,
                LipY = p.LipY + (n.LipY - p.LipY) * t, FootY = p.FootY + (n.FootY - p.FootY) * t,
                BackX = p.BackX + (n.BackX - p.BackX) * t, BackY = p.BackY + (n.BackY - p.BackY) * t, BackZ = p.BackZ + (n.BackZ - p.BackZ) * t
            };
            s.KeyA = (int)Math.Round((w.Spec.OriginX + s.X) * 8);
            s.KeyB = (int)Math.Round((w.Spec.OriginZ + s.Z) * 8);
            float low = (float)Pick(w.Spec.Seed, s, 0, 15, SaltSnow);
            s.RockTop = s.LipY - CapThickness - Math.Min(MoreCap * low * low, 0.4f * Math.Max(0f, s.LipY - s.FootY));
            return s;
        }

        // The way out at a point of the line: square to it, or along the middle of the corner there
        private static void Corner(List<RockFaceSpec.Point> line, int i, float turn, out float outX, out float outZ)
        {
            bool before = Way(line, i, -1, out float ax, out float az);
            bool after = Way(line, i, 1, out float bx, out float bz);
            if (!before) { ax = bx; az = bz; }
            if (!after) { bx = ax; bz = az; }

            float mx = ax + bx, mz = az + bz;
            float length = MathF.Sqrt(mx * mx + mz * mz);
            if (length < 0.1f) { mx = ax; mz = az; length = 1f; }
            mx /= length;
            mz /= length;
            float stretch = 1f / Math.Max(0.6f, mx * ax + mz * az);
            outX = -mz * turn * stretch;
            outZ = mx * turn * stretch;
        }

        // The direction of the nearest piece with any length before (step -1) or after (step 1) point i
        private static bool Way(List<RockFaceSpec.Point> line, int i, int step, out float x, out float z)
        {
            x = z = 0f;
            for (int j = i + step; j >= 0 && j < line.Count; j += step)
            {
                x = (line[j].X - line[i].X) * step;
                z = (line[j].Z - line[i].Z) * step;
                float length = MathF.Sqrt(x * x + z * z);
                if (length < 0.05f) continue;
                x /= length;
                z /= length;
                return true;
            }
            return false;
        }

        // The beds: a thick one and mostly a thin one to every BandHeight, dipping gently across the
        // course and wandering, and where each boundary crosses every station
        private static void LayBeds(Work w)
        {
            RockFaceSpec spec = w.Spec;
            int seed = spec.Seed;
            double band = Math.Max(1f, spec.BandHeight) * (spec.Light ? 1.35 : 1);
            w.DipX = 0.05 + 0.07 * TerrainFeatures.U01(seed, 0, 1, SaltLayer);
            if (TerrainFeatures.U01(seed, 0, 2, SaltLayer) < 0.5) w.DipX = -w.DipX;
            w.DipZ = -0.12;

            double lowest = double.MaxValue, highest = double.MinValue;
            var lean = new double[w.Stations.Count];
            for (int q = 0; q < w.Stations.Count; q++)
            {
                Station s = w.Stations[q];
                double x = spec.OriginX + s.X, z = spec.OriginZ + s.Z;
                lean[q] = w.DipX * x + w.DipZ * z + 1.6 * TerrainFeatures.ValueNoise(seed, x / 31, z / 31, SaltLayer);
                lowest = Math.Min(lowest, spec.OriginY + Math.Min(s.FootY, s.LipY) - Sink - lean[q]);
                highest = Math.Max(highest, spec.OriginY + s.LipY - lean[q]);
            }

            int first = (int)Math.Floor(lowest / band) - 1;
            int count = (int)Math.Ceiling(highest / band) + 1 - first;
            w.Beds = 2 * count;
            w.First = first;
            w.DarkBed = new bool[w.Beds];
            for (int k = 0; k < count; k++)
            {
                w.DarkBed[2 * k] = TerrainFeatures.U01(seed, first + k, 3, SaltLayer) < 0.18;
                w.DarkBed[2 * k + 1] = true;
            }

            for (int q = 0; q < w.Stations.Count; q++)
            {
                Station s = w.Stations[q];
                float top = s.RockTop, bottom = Math.Min(s.FootY - Sink, top);
                s.Y = new float[w.Beds + 1];
                for (int n = 0; n <= w.Beds; n++)
                {
                    int k = first + n / 2;
                    double at = (k + 0.45 * (TerrainFeatures.U01(seed, k, 4, SaltLayer) - 0.5)) * band;
                    if (n % 2 == 1)
                    {
                        // The top of the thick bed: the thin one above it, or nothing in a quarter of them
                        double above = (k + 1 + 0.45 * (TerrainFeatures.U01(seed, k + 1, 4, SaltLayer) - 0.5)) * band;
                        double thin = TerrainFeatures.U01(seed, k, 5, SaltLayer);
                        at = above - (thin < 0.25 ? 0 : (0.05 + 0.17 * thin) * band);
                    }
                    double shake = (Pick(seed, s, 2 * k + n % 2, 0, SaltJoint) - 0.5) * 0.16 * band;
                    float y = (float)(at + shake + lean[q] - spec.OriginY);
                    s.Y[n] = n == 0 ? bottom : n == w.Beds ? top : Math.Min(Math.Max(y, bottom), top);
                    if (n > 0 && s.Y[n] < s.Y[n - 1] + 0.02f) s.Y[n] = s.Y[n - 1];
                }
                w.Stations[q] = s;
            }
        }

        // How far each block stands out of the line
        private static void CarveBlocks(Work w)
        {
            RockFaceSpec spec = w.Spec;
            int seed = spec.Seed;
            for (int q = 0; q < w.Slices.Count; q++)
            {
                Slice slice = w.Slices[q];
                Station a = w.Stations[q], b = w.Stations[q + 1];
                double x = spec.OriginX + 0.5 * (a.X + b.X), z = spec.OriginZ + 0.5 * (a.Z + b.Z);

                // A buttress or a hollow the whole height of the wall, and the top block's own place on it
                double mass = TerrainFeatures.ValueNoise(seed, x / 11, z / 11, SaltMass);
                mass = TerrainFeatures.Smooth(0.2, 0.8, mass);
                float tooth = (float)Pick(seed, Joined(w, q, -1), 0, 1, SaltBlock);
                slice.Rim = spec.Relief * (float)(0.62 * mass + 0.38 * tooth);
                slice.Depth = new float[w.Beds];
                bool chimney = Pick(seed, a, 0, 2, SaltBlock) < 0.07;

                float lip = 0.5f * (a.LipY + b.LipY);
                for (int n = 0; n < w.Beds; n++)
                {
                    float top = 0.5f * (a.Y[n + 1] + b.Y[n + 1]), middle = 0.5f * top + 0.25f * (a.Y[n] + b.Y[n]);
                    float under = lip - middle;
                    float grow = Clamp01((under - LipClear) / 3f);
                    float outBy;
                    if (chimney) outBy = -Hollow;
                    else if (n % 2 == 1) outBy = -Hollow + 0.05f * grow * under;
                    else
                    {
                        // Lower beds step out further, some blocks by a whole ledge, some hardly at all
                        double ledge = TerrainFeatures.ValueNoise(seed, x / 5.5 + 17 * n, z / 5.5 - 9 * n, SaltLayer);
                        float own = (float)Pick(seed, Joined(w, q, n), n, 3, SaltBlock);
                        outBy = grow * spec.Relief * (float)(0.07 * under * (0.3 + 1.2 * ledge) + 0.75 * (own - 0.35));
                        if (own < 0.5f) outBy -= 0.3f * (0.5f - own);
                    }
                    if (lip - top < LipClear) outBy = Math.Min(outBy, 0f);
                    slice.Depth[n] = Math.Max(-0.05f, slice.Rim + Math.Max(outBy, -Hollow));
                }

                // No block hangs out over the ones below it by more than a hollow
                float over = slice.Rim;
                for (int n = w.Beds - 1; n >= 0; n--)
                {
                    slice.Depth[n] = Math.Max(slice.Depth[n], over - Hollow);
                    if (a.Y[n + 1] + b.Y[n + 1] > a.Y[n] + b.Y[n]) over = Math.Max(over, slice.Depth[n]);
                }

                // Where the snow falls along the wall (a channel's side), a bed's top can be under the snow at one end
                // and over it at the other. No ledge to ride out onto there: a rider would leave the snow for a shelf
                // of rock that ends in the air, or be shut in under it
                float above = slice.Rim;
                for (int n = w.Beds - 1; n >= 0; n--)
                {
                    bool here = a.Y[n + 1] > a.FootY, there = b.Y[n + 1] > b.FootY;
                    if (here != there) slice.Depth[n] = Math.Min(slice.Depth[n], above + RampLedge);
                    if (a.Y[n + 1] + b.Y[n + 1] > a.Y[n] + b.Y[n]) above = slice.Depth[n];
                }
                w.Slices[q] = slice;
            }

            // Where the cap's snow ends and how far its solid edge reaches, shared by the slices either side
            for (int q = 0; q < w.Stations.Count; q++)
            {
                Station s = w.Stations[q];
                float left = Rim(w, q - 1, -1), right = Rim(w, q, 1);
                float near = Math.Min(left, right), far = Math.Max(left, right);
                double bare = Pick(seed, s, 0, 4, SaltSnow);
                s.SnowEdge = near + (bare < 0.3 ? 0.1f : 0.05f - 1.15f * (float)(bare - 0.3));
                s.CapReach = far + CapEdge;
                s.Up = CapSlope(w, q);
                w.Stations[q] = s;
            }
        }

        // Which way is up from the cap's snow at station q: across its slope out to the edge and along the edge
        private static Vec3 CapSlope(Work w, int q)
        {
            Station s = w.Stations[q];
            Station a = w.Stations[Math.Max(0, q - 1)], b = w.Stations[Math.Min(w.Stations.Count - 1, q + 1)];
            var down = new Vec3(s.X - s.BackX, s.LipY - s.BackY, s.Z - s.BackZ);
            var along = new Vec3(b.X - a.X, b.LipY - a.LipY, b.Z - a.Z);
            Vec3 up = Vec3.Cross(down.Normalized(), along.Normalized());
            if (up.Y < 0f) up = up * -1f;
            return up.Y > 0.3f * up.Length && up.Length > 0.2f ? up.Normalized() : new Vec3(0f, 1f, 0f);
        }

        // The rim of the slice at q, or of the next one the given way that has any length
        private static float Rim(Work w, int q, int step)
        {
            for (int j = q; j >= 0 && j < w.Slices.Count; j += step)
            {
                if (!w.Slices[j].Skip) return w.Slices[j].Rim;
            }
            return Rim(w, step > 0 ? q - 1 : q + 1, -step);
        }

        // The station whose hash a block takes: its own, or the one before it when the two are one block
        private static Station Joined(Work w, int q, int bed)
        {
            Station here = w.Stations[q];
            if (q == 0 || w.Slices[q - 1].Skip || here.AlongX == 0f && here.AlongZ == 0f) return here;
            return Pick(w.Spec.Seed, here, bed, 6, SaltBlock) < 0.45 ? w.Stations[q - 1] : here;
        }

        private static double Pick(int seed, in Station s, int bed, int use, int salt)
        {
            return TerrainFeatures.U01(seed, s.KeyA + 7919 * bed, s.KeyB + 104729 * use, salt);
        }

        #endregion

        #region Pieces

        // A point on boundary n at station q, standing out of the line by depth, shaken so no crack is
        // straight and no face flat. Everything that meets there asks for the same point
        private static Vec3 PointAt(Work w, int q, int n, float depth)
        {
            Station s = w.Stations[q];

            // Boundaries that meet here (a bed that thins out to nothing) are one point, or a slit would show
            while (n > 0 && s.Y[n - 1] == s.Y[n]) n--;
            float sway = (float)(Pick(w.Spec.Seed, s, n, 7, SaltJoint) - 0.5) * 0.5f;
            float shake = (float)(Pick(w.Spec.Seed, s, n, 8, SaltJoint) - 0.5) * 2f * Rough;
            float d = Math.Max(-0.05f, depth + shake);
            return new Vec3(s.X + s.AlongX * sway + s.OutX * d, s.Y[n], s.Z + s.AlongZ * sway + s.OutZ * d);
        }

        private static Vec3 Level(in Station s, float depth, float y)
        {
            return new Vec3(s.X + s.OutX * depth, y, s.Z + s.OutZ * depth);
        }

        private static Vec3 Outward(Work w, int q)
        {
            Station a = w.Stations[q], b = w.Stations[q + 1];
            float x = -(b.Z - a.Z), z = b.X - a.X;
            return new Vec3(w.Spec.Flip ? -x : x, 0f, w.Spec.Flip ? -z : z).Normalized();
        }

        private static void PutBlocks(Work w, int q)
        {
            Slice slice = w.Slices[q];
            Station a = w.Stations[q], b = w.Stations[q + 1];
            Vec3 outward = Outward(w, q);
            var along = new Vec3(b.X - a.X, 0f, b.Z - a.Z);
            int below = -1;

            for (int n = 0; n < w.Beds; n++)
            {
                if (a.Y[n + 1] == a.Y[n] && b.Y[n + 1] == b.Y[n]) continue;
                float depth = slice.Depth[n];
                ArtPart part = w.DarkBed[n] ? w.Dark : Layer(w, n);

                Vec3 a0 = PointAt(w, q, n, depth), a1 = PointAt(w, q, n + 1, depth);
                Vec3 b0 = PointAt(w, q + 1, n, depth), b1 = PointAt(w, q + 1, n + 1, depth);
                if (Pick(w.Spec.Seed, a, n, 9, SaltBlock) < 0.5)
                {
                    Tri(part, a0, b0, b1, outward, w.Out.Solid);
                    Tri(part, a0, b1, a1, outward, w.Out.Solid);
                }
                else
                {
                    Tri(part, a0, b0, a1, outward, w.Out.Solid);
                    Tri(part, b0, b1, a1, outward, w.Out.Solid);
                }

                // The side it shows past a neighbour that stands further back
                PutSide(w, q, n, depth, Neighbour(w, q, -1, n), along * -1f, part);
                PutSide(w, q + 1, n, depth, Neighbour(w, q, 1, n), along, part);

                if (below >= 0) PutLedge(w, q, n, slice.Depth[below], depth);
                below = n;
            }

            if (below >= 0) PutLedge(w, q, w.Beds, slice.Depth[below], float.NaN);
        }

        // What a thick bed is drawn in: the same all along the wall
        private static ArtPart Layer(Work w, int n)
        {
            if (w.Layers == null) return w.Rock;
            int k = (w.First + n / 2) % w.Layers.Length;
            return w.Layers[k < 0 ? k + w.Layers.Length : k];
        }

        // How far the block next to slice q in bed n stands out; far back at the end of the wall
        private static float Neighbour(Work w, int q, int step, int n)
        {
            for (int j = q + step; j >= 0 && j < w.Slices.Count; j += step)
            {
                if (!w.Slices[j].Skip) return w.Slices[j].Depth[n];
            }
            bool closed = step < 0 ? w.Spec.ClosedStart : w.Spec.ClosedEnd;
            return closed ? -2.5f : float.MaxValue;
        }

        private static void PutSide(Work w, int station, int n, float depth, float beside, Vec3 outward, ArtPart part)
        {
            if (beside > depth - 0.02f) return;
            Vec3 front0 = PointAt(w, station, n, depth), front1 = PointAt(w, station, n + 1, depth);
            Vec3 back0, back1;
            if (beside < -1f)
            {
                back0 = Level(w.Stations[station], beside, front0.Y);
                back1 = Level(w.Stations[station], beside, front1.Y);
            }
            else
            {
                back0 = PointAt(w, station, n, beside);
                back1 = PointAt(w, station, n + 1, beside);
            }
            Tri(part, back0, front0, front1, outward, w.Out.Solid);
            Tri(part, back0, front1, back1, outward, w.Out.Solid);
        }

        // Between the block below boundary n and the one above it: a ledge with snow on it, or the dark
        // underside of an overhang. At the top (above is NaN) the bare rock out from under the cap's snow
        private static void PutLedge(Work w, int q, int n, float below, float above)
        {
            Station a = w.Stations[q], b = w.Stations[q + 1];
            Vec3 a0 = PointAt(w, q, n, below), b0 = PointAt(w, q + 1, n, below);
            if (float.IsNaN(above))
            {
                Vec3 back = Level(a, Math.Min(a.SnowEdge, below) - 0.1f, a0.Y), next = Level(b, Math.Min(b.SnowEdge, below) - 0.1f, b0.Y);
                Tri(w.Rock, a0, b0, next, Vec3.Up, w.Out.Solid);
                Tri(w.Rock, a0, next, back, Vec3.Up, w.Out.Solid);
                return;
            }

            if (MathF.Abs(above - below) < 0.05f) return;
            Vec3 a1 = PointAt(w, q, n, above), b1 = PointAt(w, q + 1, n, above);
            if (above > below)
            {
                Tri(w.Dark, a0, b0, b1, Vec3.Up * -1f, null);
                Tri(w.Dark, a0, b1, a1, Vec3.Up * -1f, null);
                return;
            }

            float width = below - above;
            Solid(w.Out.Solid, a0, b0, b1, Vec3.Up);
            Solid(w.Out.Solid, a0, b1, a1, Vec3.Up);
            if (!w.Spec.SnowLedges || width < 0.26f || Pick(w.Spec.Seed, a, n, 10, SaltSnow) < 0.2)
            {
                Tri(w.Rock, a0, b0, b1, Vec3.Up, null);
                Tri(w.Rock, a0, b1, a1, Vec3.Up, null);
                return;
            }

            // Banked up against the wall behind it, lapping a little over the ledge's edge
            float bank = Math.Min(0.75f, 0.18f + 0.45f * width);
            Vec3 lap = Outward(w, q) * 0.06f;
            Vec3 left = a1 + Vec3.Up * bank, right = b1 + Vec3.Up * (bank * 0.8f);
            Vec3 frontA = a0 + lap + Vec3.Up * 0.07f, frontB = b0 + lap + Vec3.Up * 0.07f;
            Tri(w.Snow, frontA, frontB, right, Vec3.Up, null);
            Tri(w.Snow, frontA, right, left, Vec3.Up, null);
            Vec3 end = b0 - a0;
            Tri(w.Snow, a1, frontA, left, end * -1f, null);
            Tri(w.Snow, b1, frontB, right, end, null);
        }

        // The snow on top, from the slope behind out to a ragged edge, and the flat it is ridden on
        private static void PutCap(Work w, int q)
        {
            Station a = w.Stations[q], b = w.Stations[q + 1];
            var backA = new Vec3(a.BackX, a.BackY, a.BackZ);
            var backB = new Vec3(b.BackX, b.BackY, b.BackZ);

            Vec3 edgeA = Level(a, a.SnowEdge, a.LipY), edgeB = Level(b, b.SnowEdge, b.LipY);
            Smooth(w.Snow, backA, edgeA, edgeB, a.Up, a.Up, b.Up);
            Smooth(w.Snow, backA, edgeB, backB, a.Up, b.Up, b.Up);

            Vec3 reachA = Level(a, a.CapReach, a.LipY), reachB = Level(b, b.CapReach, b.LipY);
            Solid(w.Out.Cap, backA, reachA, reachB, Vec3.Up);
            Solid(w.Out.Cap, backA, reachB, backB, Vec3.Up);
            if (w.Slices[q].Skip) return;

            Vec3 outward = Outward(w, q);
            Vec3 lowA = Vec3.Up * (a.RockTop - a.LipY - 0.04f), lowB = Vec3.Up * (b.RockTop - b.LipY - 0.04f);
            Tri(w.Snow, edgeA, edgeB, edgeB + lowB, outward, null);
            Tri(w.Snow, edgeA, edgeB + lowB, edgeA + lowA, outward, null);

            Vec3 skirt = Vec3.Up * -0.4f;
            Solid(w.Out.Cap, reachA, reachB, reachB + skirt, outward);
            Solid(w.Out.Cap, reachA, reachB + skirt, reachA + skirt, outward);

            // At the end of the wall the cap's snow goes down to the ground beside it
            if (w.Spec.ClosedStart && q == 0) PutCapEnd(w, a, backA, edgeA, new Vec3(a.X - b.X, 0f, a.Z - b.Z));
            if (w.Spec.ClosedEnd && q == w.Slices.Count - 1) PutCapEnd(w, b, backB, edgeB, new Vec3(b.X - a.X, 0f, b.Z - a.Z));
        }

        private static void PutCapEnd(Work w, in Station s, Vec3 back, Vec3 edge, Vec3 outward)
        {
            Vec3 along = outward.Normalized() * 2.2f;
            Vec3 foot = Level(s, s.SnowEdge - 0.6f, s.FootY) + along;
            Vec3 behind = back + along;
            foot.Y = Math.Min(GroundAt(w, foot.X, foot.Z, s.FootY), s.LipY) - 0.25f;
            behind.Y = Math.Min(GroundAt(w, behind.X, behind.Z, back.Y - 0.5f), back.Y) - 0.25f;
            Vec3 shade = (outward.Normalized() + Vec3.Up * 2.5f).Normalized();
            Smooth(w.Snow, back, edge, foot, s.Up, shade, shade);
            Smooth(w.Snow, back, foot, behind, s.Up, shade, Vec3.Up);
            Solid(w.Out.Cap, back, edge, foot, Vec3.Up);
            Solid(w.Out.Cap, back, foot, behind, Vec3.Up);
        }

        // The broken horns of rock standing through the cap at its edge, snow on their shoulders. They stand one to
        // every HornPitch metres of the course at most, each inside the middle HornReach of its place, so there is
        // always a gap wider than a rider between two, and a horn's back is one flat side: nobody who comes
        // slowly down to the edge is held behind them (a wall of horns closed whole spurs of the cliff off)
        private static void PutHorns(Work w, int q)
        {
            Slice slice = w.Slices[q];
            if (slice.Crest < 0.3f) return;
            Station a = w.Stations[q], b = w.Stations[q + 1];
            float dx = b.X - a.X, dz = b.Z - a.Z, length = MathF.Sqrt(dx * dx + dz * dz);
            if (length < 0.7f) return;

            // Places are counted along the course's own x or z, whichever the piece runs along
            bool alongX = MathF.Abs(dx) >= MathF.Abs(dz);
            double start = alongX ? w.Spec.OriginX + a.X : w.Spec.OriginZ + a.Z, end = alongX ? w.Spec.OriginX + b.X : w.Spec.OriginZ + b.Z;
            double low = Math.Min(start, end), high = Math.Max(start, end);
            int solid = w.Out.Solid.Count;
            for (int place = (int)Math.Ceiling(low / HornPitch - 0.5); (place + 0.5) * HornPitch < high; place++)
            {
                PutHorn(w, q, place, alongX ? a.KeyB : a.KeyA, (float)(((place + 0.5) * HornPitch - start) / (end - start)), length);
            }
            for (int k = solid; k < w.Out.Solid.Count; k++) w.Out.Horns.Add(w.Out.Solid[k]);
        }

        // The horn of one place, its middle at share at of the piece from station q
        private static void PutHorn(Work w, int q, int place, int across, float at, float length)
        {
            var random = new ArtRandom(unchecked((int)TerrainFeatures.Hash(w.Spec.Seed, place, across, SaltHorn)));
            if (random.Next() < 0.32f) return;      // a wider gap in the row

            Slice slice = w.Slices[q];
            Station a = w.Stations[q], b = w.Stations[q + 1];
            Vec3 outward = Outward(w, q);
            float half = random.Range(0.62f, 1f) * HornReach * 0.5f, off = random.Range(-1f, 1f) * (HornReach * 0.5f - half);
            float from = off - half, to = off + half;

            // Behind the edge of every block it stands over
            float rim = slice.Rim;
            if (at * length + from < 0f) rim = Math.Min(rim, Rim(w, q - 1, -1));
            if (at * length + to > length) rim = Math.Min(rim, Rim(w, q + 1, 1));
            float front = rim - random.Range(0f, 0.2f), back = front - random.Range(1.2f, 2.6f);
            float tall = slice.Crest * random.Range(0.45f, 1f);

            // Half are broken: a lower shoulder on one side, its back in line with the taller part's
            float split = to;
            float low = tall * random.Range(0.35f, 0.7f);
            bool broken = !w.Spec.Light && low > 0.6f && random.Next() < 0.5f, left = random.Next() < 0.5f;
            if (broken)
            {
                split = from + (to - from) * (left ? random.Range(0.3f, 0.45f) : random.Range(0.55f, 0.7f));
                Block(w, a, b, outward, at + (left ? from : split) / length, at + (left ? split : to) / length, back,
                    front - random.Range(0f, 0.4f), -CapThickness - 0.4f, low, ref random);
            }
            Block(w, a, b, outward, at + (broken && left ? split : from) / length, at + (broken && !left ? split : to) / length, back, front,
                -CapThickness - 0.25f, tall, ref random);
        }

        // An upright block over part of a slice: leaning sides, a tilted broken top and snow lying on it
        private static void Block(Work w, in Station a, in Station b, Vec3 outward, float from, float to, float back, float front,
            float foot, float tall, ref ArtRandom random)
        {
            var low = new Vec3[4];
            var high = new Vec3[4];
            for (int c = 0; c < 4; c++)
            {
                float t = c == 0 || c == 3 ? from : to;
                float depth = c < 2 ? front : back;
                float x = a.X + (b.X - a.X) * t + outward.X * depth, z = a.Z + (b.Z - a.Z) * t + outward.Z * depth;

                // The cap falls away behind the edge line's own height as the snow there does
                float lip = a.LipY + (b.LipY - a.LipY) * t;
                float run = MathF.Sqrt((a.X - a.BackX) * (a.X - a.BackX) + (a.Z - a.BackZ) * (a.Z - a.BackZ));
                float rise = run > 0.1f ? Math.Min(Math.Max((a.BackY - a.LipY) / run, -0.6f), 0.6f) : 0f;
                float ground = lip - rise * depth;
                low[c] = new Vec3(x, ground + foot, z);

                float inT = random.Range(0.02f, 0.2f) * Math.Min(1f, 1.2f * (to - from)) * (c == 0 || c == 3 ? 1f : -1f);
                float inD = random.Range(0.02f, 0.3f) * (c < 2 ? -1f : 1f);
                high[c] = new Vec3(x + (b.X - a.X) * inT + outward.X * inD, ground + tall * random.Range(0.66f, 1.08f),
                    z + (b.Z - a.Z) * inT + outward.Z * inD);
            }

            Vec3 centre = (low[0] + low[1] + low[2] + low[3]) * 0.25f;
            for (int c = 0; c < 4; c++)
            {
                int n = (c + 1) % 4;
                Vec3 away = (low[c] + low[n]) * 0.5f - centre;
                Tri(w.Rock, low[c], low[n], high[n], away, w.Out.Solid);
                Tri(w.Rock, low[c], high[n], high[c], away, w.Out.Solid);
            }
            Solid(w.Out.Solid, high[0], high[1], high[2], Vec3.Up);
            Solid(w.Out.Solid, high[0], high[2], high[3], Vec3.Up);
            if (random.Next() < 0.3f)
            {
                Tri(w.Rock, high[0], high[1], high[2], Vec3.Up, null);
                Tri(w.Rock, high[0], high[2], high[3], Vec3.Up, null);
                return;
            }

            Vec3 top = (high[0] + high[1] + high[2] + high[3]) * 0.25f + Vec3.Up * random.Range(0.12f, 0.3f);
            for (int c = 0; c < 4; c++) Tri(w.Snow, high[c], high[(c + 1) % 4], top, Vec3.Up, null);
        }

        // The drift against the foot, and rubble lying out on the snow below
        private static void PutFoot(Work w, int q)
        {
            Slice slice = w.Slices[q];
            Station a = w.Stations[q], b = w.Stations[q + 1];
            float footA = BottomDepth(w, q), footB = BottomDepth(w, q + 1);
            float bankA = Bank(w, q), bankB = Bank(w, q + 1);
            Vec3 wallA = Level(a, footA - 0.35f, a.FootY + 0.15f + 0.85f * bankA), wallB = Level(b, footB - 0.35f, b.FootY + 0.15f + 0.85f * bankB);
            Vec3 outA = OnGround(w, a, footA + 0.9f + 2.2f * bankA), outB = OnGround(w, b, footB + 0.9f + 2.2f * bankB);
            Vec3 leanA = new Vec3(a.OutX, 2.6f, a.OutZ).Normalized(), leanB = new Vec3(b.OutX, 2.6f, b.OutZ).Normalized();
            ArtPart drift = w.Snow;
            if (w.Spec.Drift != null && w.Spec.Drift(0.5f * (a.X + b.X), 0.5f * (a.Z + b.Z)) <= 0f)
            {
                drift = w.Gravel ??= Part(w.Out.Model, MountainTermArt.GravelPart, MountainTermArt.Gravel, 0.1f);
            }
            Smooth(drift, wallA, outA, outB, leanA, Vec3.Up, Vec3.Up);
            Smooth(drift, wallA, outB, wallB, leanA, Vec3.Up, leanB);

            var random = RandomAt(w, a, SaltRubble);
            int count = random.Range(0, slice.Clear ? 2 : 4);
            if (w.Spec.Light) count = (count + 1) / 2;
            if (w.Spec.Rubble < 1f && random.Next() >= w.Spec.Rubble) count = 0;
            for (int k = 0; k < count; k++)
            {
                float t = random.Range(0f, 1f);
                bool big = !slice.Clear && random.Next() < 0.3f;
                float size = big ? random.Range(0.75f, 1.35f) : random.Range(0.28f, 0.6f);
                float depth = Math.Max(footA, footB) + size * 0.6f + random.Range(0f, big ? 1.4f : 2.8f);
                float x = a.X + (b.X - a.X) * t + (a.OutX + (b.OutX - a.OutX) * t) * depth;
                float z = a.Z + (b.Z - a.Z) * t + (a.OutZ + (b.OutZ - a.OutZ) * t) * depth;
                float ground = GroundAt(w, x, z, a.FootY + (b.FootY - a.FootY) * t);
                Rubble(w, x, ground, z, size, slice.Clear ? ClearRubble : float.MaxValue, big, ref random);
            }
        }

        // How high the drift against the foot is banked, 0 to 1, swelling slowly along the wall
        private static float Bank(Work w, int q)
        {
            Station s = w.Stations[q];
            float share = w.Spec.Drift != null ? w.Spec.Drift(s.X, s.Z) : 1f;
            return share <= 0f ? 0f : share * (float)TerrainFeatures.ValueNoise(w.Spec.Seed, (w.Spec.OriginX + s.X) / 6.5, (w.Spec.OriginZ + s.Z) / 6.5, SaltSnow);
        }

        // How far the lowest rock that shows at station q stands out
        private static float BottomDepth(Work w, int q)
        {
            Station s = w.Stations[q];
            float most = 0f;
            int bed = 0;
            while (bed < w.Beds - 1 && s.Y[bed + 1] <= s.FootY) bed++;
            int before = q - 1, after = q;
            while (before >= 0 && w.Slices[before].Skip) before--;
            while (after < w.Slices.Count && w.Slices[after].Skip) after++;
            if (before >= 0) most = Math.Max(most, w.Slices[before].Depth[bed]);
            if (after < w.Slices.Count) most = Math.Max(most, w.Slices[after].Depth[bed]);
            return most;
        }

        private static Vec3 OnGround(Work w, in Station s, float depth)
        {
            Vec3 at = Level(s, depth, s.FootY);
            at.Y = GroundAt(w, at.X, at.Z, s.FootY) - 0.06f;
            return at;
        }

        private static float GroundAt(Work w, float x, float z, float fallback)
        {
            if (w.Spec.Ground == null) return fallback;
            float y = w.Spec.Ground(x, z);
            return float.IsNaN(y) || float.IsInfinity(y) ? fallback : y;
        }

        // A fallen block, a third sunk in the snow: a squashed box with every corner knocked about
        private static void Rubble(Work w, float x, float ground, float z, float size, float most, bool solid, ref ArtRandom random)
        {
            float yaw = random.Range(0f, MathF.PI), c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            float wide = size * random.Range(0.8f, 1.3f), deep = size * random.Range(0.6f, 1f), tall = Math.Min(size * random.Range(0.45f, 0.9f), most);
            var low = new Vec3[4];
            var high = new Vec3[4];
            for (int k = 0; k < 4; k++)
            {
                float px = (k == 0 || k == 3 ? -0.5f : 0.5f) * wide, pz = (k < 2 ? 0.5f : -0.5f) * deep;
                float lx = px * random.Range(0.8f, 1.2f), lz = pz * random.Range(0.8f, 1.2f);
                low[k] = new Vec3(x + lx * c + lz * s, ground - 0.35f * size, z - lx * s + lz * c);
                float shrink = random.Range(0.45f, 0.95f);
                high[k] = new Vec3(x + (px * c + pz * s) * shrink, ground + tall * random.Range(0.55f, 1f), z + (-px * s + pz * c) * shrink);

                // Level on a slope it would stand higher over the snow at its downhill end
                if (most < float.MaxValue) high[k].Y = Math.Min(high[k].Y, GroundAt(w, high[k].X, high[k].Z, ground) + most);
            }

            var centre = new Vec3(x, ground, z);
            ArtPart part = random.Next() < 0.3f ? w.Dark : w.Rock;
            List<Vec3> hit = solid ? w.Out.Solid : null;
            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) % 4;
                Vec3 away = (low[k] + low[n]) * 0.5f - centre;
                away.Y = 0f;
                Tri(part, low[k], low[n], high[n], away, hit);
                Tri(part, low[k], high[n], high[k], away, hit);
            }
            ArtPart lid = random.Next() < 0.45f ? w.Snow : part;
            Tri(lid, high[0], high[1], high[2], Vec3.Up, hit);
            Tri(lid, high[0], high[2], high[3], Vec3.Up, hit);
        }

        private static ArtRandom RandomAt(Work w, in Station s, int salt)
        {
            return new ArtRandom(unchecked((int)TerrainFeatures.Hash(w.Spec.Seed, s.KeyA, s.KeyB, salt)));
        }

        #endregion

        #region Triangles

        // A flat-shaded triangle facing outward, wound as Unity wants it; also into solid when given
        private static void Tri(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 outward, List<Vec3> solid)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            float length = normal.Length;
            if (length < 1e-4f) return;
            if (Vec3.Dot(normal, outward) < 0f)
            {
                Vec3 swap = b;
                b = c;
                c = swap;
                length = -length;
            }

            normal = normal * (1f / length);
            part.Vertices.Add(a);
            part.Vertices.Add(b);
            part.Vertices.Add(c);
            part.Normals.Add(normal);
            part.Normals.Add(normal);
            part.Normals.Add(normal);
            if (solid == null) return;
            solid.Add(a);
            solid.Add(b);
            solid.Add(c);
        }

        // A triangle of snow facing up, shaded smoothly with its neighbours
        private static void Smooth(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 na, Vec3 nb, Vec3 nc)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-4f) return;
            bool flip = normal.Y < 0f;
            part.Vertices.Add(a);
            part.Vertices.Add(flip ? c : b);
            part.Vertices.Add(flip ? b : c);
            part.Normals.Add(na);
            part.Normals.Add(flip ? nc : nb);
            part.Normals.Add(flip ? nb : nc);
        }

        private static void Solid(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-4f) return;
            bool flip = Vec3.Dot(normal, outward) < 0f;
            solid.Add(a);
            solid.Add(flip ? c : b);
            solid.Add(flip ? b : c);
        }

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;

        #endregion
    }
}
