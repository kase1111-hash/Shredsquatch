using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The couloir's rock: the lines its faces stand on, for RockFaceArt, and one smooth wall in front of
    /// them for a rider to slide along. The snow steps on its 4 m grid, but the rock follows the gully's
    /// own smooth curve, CouloirProfile.StepBehind in front of the step, so the walls bend with the gully
    /// instead of in square corners. Engine-free. Course space in, the drawing chunk's space out.
    /// </summary>
    public static class CouloirFaces
    {
        /// <summary>Faces one behind the other on every wall.</summary>
        public const int Tiers = 3;

        /// <summary>Metres down the slope between two points of a face's line: two rows of the snow's grid.</summary>
        public const double Step = 8;

        /// <summary>The smooth wall stands this far (m) out from the rock's line at the foot: at its buttresses' fronts, so nobody rides into a corner between two blocks.</summary>
        public const float Guide = 1.2f;

        /// <summary>This near a tunnel's end (m) the first face's line has twice as many points: its foot is cut away over the arch.</summary>
        public const double FineBy = 48;

        public const int SaltCouloirHorns = 318;

        private const double Cell = CliffStep.Cell;
        private const double CapLift = 0.04;        // the caps lie this far over the snow they lap onto
        private const float GuideFoot = 2f;         // the smooth wall goes this far under the snow,
        private const float GuideOver = 0.3f;       // but over a tunnel only this far under its foot,
        private const float GuideUpright = 4f;      // stands straight for this far over it,
        private const float GuideLip = 2f;          // and leans back to the line this far under the edge
        private const float GuideTop = 0.35f;       // it ends just under the cap

        /// <summary>
        /// The line of one face for the part of a gully in [minZ, maxZ): side -1 is the gully's left wall,
        /// +1 its right wall; tier 1 is the face at the floor. snow gives the drawn snow's height at a course
        /// (x, z), with nothing cut out of it. tunnels: the tunnels through the ridges go in and come out under the first face (SnowTunnelThrough).
        /// Null where the face has no line there.
        /// </summary>
        public static RockFaceSpec Line(int seed, int cycle, int gully, int side, int tier, double minZ, double maxZ,
            double originX, double originZ, Func<double, double, double> snow, bool light, bool tunnels = false)
        {
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
            CourseMap.CouloirFaceSpan(tier, out double from, out double to);
            from += start;
            to += start;
            if (to <= minZ || from >= maxZ) return null;

            var spec = new RockFaceSpec
            {
                Seed = seed,
                OriginX = originX,
                OriginZ = originZ,
                Flip = side < 0,
                Light = light,
                ClosedStart = from >= minZ,
                ClosedEnd = to <= maxZ
            };
            // The first face is met at arm's length; the ones above it are CouloirCragArt's
            spec.BlockWidth = light ? 9.5f : 8f;
            spec.BandHeight = light ? 11.2f : 5.9f;
            spec.Relief = 1.1f;
            spec.SnowLedges = !light;
            spec.Rubble = 0.35f;                   // less of it: the floor below is where the rider rides

            int ridge = side < 0 ? gully - 1 : gully;
            var wall = new Wall(seed, cycle, ridge, -side, tier, start, snow, tunnels && tier == 1);

            double z0 = Math.Max(from, minZ - 2 * Step), z1 = Math.Min(to, maxZ + 2 * Step);
            Add(spec, wall, z0, minZ, maxZ);
            for (double z = (Math.Floor(z0 / Step) + 1) * Step; z < z1 - 1e-6; z += Step)
            {
                if (z - 0.5 * Step > z0 + 1e-6 && wall.AtAnEnd(z - 0.5 * Step)) Add(spec, wall, z - 0.5 * Step, minZ, maxZ);
                Add(spec, wall, z, minZ, maxZ);
            }
            Add(spec, wall, z1, minZ, maxZ);
            spec.Ground = wall.Foot(originX, originZ);
            return spec;
        }

        private static void Add(RockFaceSpec spec, Wall wall, double z, double minZ, double maxZ)
        {
            CouloirProfile p = wall.At(z);
            double metres = p.W(wall.Tier), back = wall.CapStart(z);
            double x = wall.X(z, metres), backX = wall.X(z, back), over = wall.Over(x, z);
            spec.Line.Add(new RockFaceSpec.Point
            {
                X = (float)(x - spec.OriginX),
                Z = (float)(z - spec.OriginZ),
                LipY = (float)(wall.Bare(x, z) + p.Y(wall.Tier)),
                FootY = (float)(wall.Bare(x, z) + (over < 0 ? p.Below(wall.Tier, metres) : over)),
                BackX = (float)(backX - spec.OriginX),
                BackZ = (float)(z - spec.OriginZ),
                BackY = (float)(wall.Bare(backX, z) + p.OnTop(wall.Tier, back) + CapLift),
                Crest = wall.Tier == 1 && !spec.Light ? wall.Horns(z) : 0f,
                Clear = true,
                Over = over > 0,
                Draw = z >= minZ - 1e-6 && z < maxZ - 1e-6
            });
        }

        /// <summary>
        /// The smooth wall in front of a face, three points a triangle: upright where a rider meets it,
        /// then leaning back to the face's own line under its edge. At the point where a face begins or ends
        /// the two sides of the ridge meet.
        /// </summary>
        public static void AddGuide(RockFaceSpec spec, List<Vec3> solid)
        {
            if (spec == null) return;
            float turn = spec.Flip ? 1f : -1f;
            int last = spec.Line.Count - 1;
            var here = new Vec3[4];
            var next = new Vec3[4];
            for (int i = 0; i < last; i++)
            {
                if (!spec.Line[i].Draw) continue;
                Rail(spec, i, turn, here);
                Rail(spec, i + 1, turn, next);
                for (int k = 0; k < 3; k++)
                {
                    var outward = new Vec3(turn * (next[k].Z - here[k].Z), 0f, -turn * (next[k].X - here[k].X));
                    Put(solid, here[k], next[k], next[k + 1], outward);
                    Put(solid, here[k], next[k + 1], here[k + 1], outward);
                }
            }
        }

        // The four corners up the smooth wall at one point of a face's line
        private static void Rail(RockFaceSpec spec, int i, float turn, Vec3[] up)
        {
            RockFaceSpec.Point p = spec.Line[i];
            bool tip = i == 0 && spec.ClosedStart, tail = i == spec.Line.Count - 1 && spec.ClosedEnd;
            float height = p.LipY - p.FootY;
            var foot = tip || tail
                ? new Vec3(p.X, 0f, p.Z + (tip ? -Guide : Guide))
                : new Vec3(p.X + turn * Guide, 0f, p.Z);
            var lip = new Vec3(p.X, 0f, p.Z);
            up[0] = foot + Vec3.Up * (p.FootY - (p.Over ? GuideOver : GuideFoot));
            up[1] = foot + Vec3.Up * (p.FootY + Math.Min(GuideUpright, 0.35f * height));
            up[2] = lip + Vec3.Up * (p.LipY - Math.Min(GuideLip, 0.25f * height));
            up[3] = lip + Vec3.Up * (p.LipY - GuideTop);
        }

        private static void Put(List<Vec3> solid, Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-4f) return;
            bool flip = Vec3.Dot(normal, outward) < 0f;
            solid.Add(a);
            solid.Add(flip ? c : b);
            solid.Add(flip ? b : c);
        }

        /// <summary>
        /// Adds one face to a wall as built: its rock and snow (RockFaceArt's for the first face,
        /// CouloirCragArt's for the ones above it), its cap to stand on, and the smooth wall in front of it as
        /// the rock to ride into.
        /// </summary>
        public static void AddTo(RockFaceArt.Built into, RockFaceSpec spec, int cycle, int gully, int side, int tier)
        {
            if (into == null || spec == null) return;
            if (tier == 1) Merge(RockFaceArt.Build("CouloirFace", spec), into);
            else CouloirCragArt.Add(spec, ((cycle * 1024 + gully) * 2 + (side > 0 ? 1 : 0)) * 4 + tier, tier == Tiers, into);
            AddGuide(spec, into.Solid);
        }

        // The face's drawn parts and its cap (parts of the same name become one), not its blocky solid
        internal static void Merge(RockFaceArt.Built face, RockFaceArt.Built into)
        {
            for (int i = 0; i < face.Model.Parts.Count; i++)
            {
                ArtPart part = face.Model.Parts[i], all = null;
                for (int k = 0; k < into.Model.Parts.Count && all == null; k++)
                {
                    if (into.Model.Parts[k].Name == part.Name) all = into.Model.Parts[k];
                }
                if (all == null)
                {
                    into.Model.Parts.Add(part);
                    continue;
                }
                all.CarryUvs(part, 0, part.Vertices.Count);
                all.Vertices.AddRange(part.Vertices);
                all.Normals.AddRange(part.Normals);
            }
            into.Cap.AddRange(face.Cap);
        }

        /// <summary>
        /// The gullies whose rock the chunk-sized cell centred on (x, z) builds: those whose middle, on the
        /// cell's middle line, lies in [minX, maxX). Each gully of the couloir belongs to one cell in every row.
        /// </summary>
        public static void GulliesOf(int seed, double minX, double maxX, double minZ, double maxZ, List<CouloirGully> output)
        {
            double middle = 0.5 * (minZ + maxZ);
            int cycle = CourseMap.CycleOf(Math.Max(maxZ, CourseMap.HighCountryZ));
            for (int c = Math.Max(0, cycle - 1); c <= cycle; c++)
            {
                double start = CourseMap.SectionStart(CourseSection.Couloir, c), end = CourseMap.SectionEnd(CourseSection.Couloir, c);
                if (maxZ <= start || minZ >= end) continue;

                double spread = CourseMap.CouloirSway + CourseMap.GullyJitter;
                int g0 = (int)Math.Floor((minX - CourseMap.GullyPitch - spread) / CourseMap.GullyPitch);
                int g1 = (int)Math.Ceiling((maxX + spread) / CourseMap.GullyPitch);
                for (int g = g0; g <= g1; g++)
                {
                    double x = CourseMap.GullyCentreX(seed, c, g, middle);
                    if (x >= minX && x < maxX) output.Add(new CouloirGully { Cycle = c, Index = g, CentreX = x });
                }
            }
        }

        // From this far down the entry the ridges hide one gully from the next, until this far from the end
        private const double OpenAbove = 60, OpenBelow = 380, EndShown = 260;

        /// <summary>
        /// Whether the rock of a gully (its part from minZ to maxZ) can be seen by an eye at course (x, z): the
        /// eye's own gully always; its neighbours' from above the couloir and below it, where no ridge stands
        /// between, near its end, where the ridges run out, and where a snow tunnel goes
        /// from one to the other.
        /// </summary>
        public static bool Shows(int seed, int cycle, int gully, double minZ, double maxZ, double x, double z)
        {
            double into = z - CourseMap.SectionStart(CourseSection.Couloir, cycle);
            if (into < OpenAbove || into >= CourseMap.CouloirLength) return true;
            if (into > CourseMap.CouloirLength - OpenBelow
                && maxZ > CourseMap.SectionEnd(CourseSection.Couloir, cycle) - EndShown) return true;
            return CourseMap.TryGetGully(seed, x, z, out CouloirGully own) && (own.Index == gully || SnowTunnelThrough.Joins(seed, cycle, own.Index, gully, z));
        }

        /// <summary>One side of one ridge, and the snow it stands on.</summary>
        private sealed class Wall
        {
            public readonly int Tier;
            private readonly int _seed, _cycle, _ridge, _side;
            private readonly double _start;
            private readonly Func<double, double, double> _snow;
            private readonly Dictionary<long, double> _bare = new Dictionary<long, double>();
            private readonly bool _tunnels;

            public Wall(int seed, int cycle, int ridge, int side, int tier, double start, Func<double, double, double> snow, bool tunnels)
            {
                _tunnels = tunnels;
                _seed = seed;
                _cycle = cycle;
                _ridge = ridge;
                _side = side;
                Tier = tier;
                _start = start;
                _snow = snow;
            }

            public CouloirProfile At(double z) => CourseMap.CouloirSide(_seed, _cycle, _ridge, _side, z - _start);

            /// <summary>True beside an arch in this wall.</summary>
            public bool AtAnEnd(double z)
            {
                if (!_tunnels) return false;
                foreach (SnowTunnel t in SnowTunnelThrough.Of(_seed, _cycle, _ridge))
                {
                    if (Math.Abs(z - (_side == t.Dir ? t.EndZ : t.StartZ)) < FineBy) return true;
                }
                return false;
            }

            /// <summary>
            /// The height of the face's foot over the floor where a tunnel goes under it, or where the bank it stands on is cut away beside one; less than 0 elsewhere.
            /// </summary>
            public double Over(double x, double z)
            {
                if (!AtAnEnd(z)) return -1;
                double lift = SnowTunnelHood.RockLift(_seed, x, z);
                return lift > 0 ? lift : NearSlot(x, z) ? 0 : -1;
            }

            private bool NearSlot(double x, double z)
            {
                for (int k = 0; k < 4; k++) if (SnowTunnelThrough.InSlot(_seed, x + (k < 2 ? -Cell : Cell), z + ((k & 1) == 0 ? -Cell : Cell))) return true;
                return false;
            }

            /// <summary>How high rock may stand through the snow at the first face's edge: here and there, a few metres of it at a time.</summary>
            public float Horns(double z)
            {
                double many = TerrainFeatures.ValueNoise(_seed, (z - _start) / 21, _cycle * 8192.0 + 2 * _ridge + _side, SaltCouloirHorns);
                return many > 0.62 ? 2.4f : 0f;
            }

            /// <summary>Course x this far out from the ridge line on the wall's side.</summary>
            public double X(double z, double metres) => CourseMap.CouloirRidgeX(_seed, _cycle, _ridge, z - _start) + _side * metres;

            /// <summary>
            /// Where the cap starts, metres from the ridge line: a metre behind the first grid vertex that stands
            /// up on the step in any row from the line's last point to its next one, or at the ridge line where
            /// the step is narrower than that, or the fin's, which has no snow under it.
            /// </summary>
            public double CapStart(double z)
            {
                if (Tier == 3) return 0;
                double ridge = X(z, 0), back = double.MaxValue;
                double row = Math.Floor(z / Cell + 1e-6);
                for (int k = -2; k <= 2; k++) back = Math.Min(back, _side * (FirstUp((row + k) * Cell, ridge) - ridge));
                return Math.Max(0, Math.Min(back - 1, At(z).W(Tier)));
            }

            // Course x of the grid column nearest the gully that stands up on the step in the row at z; else none
            private double FirstUp(double z, double none)
            {
                if (z < _start || z >= _start + CourseMap.CouloirLength) return none;
                double step = At(z).W(Tier) - CouloirProfile.StepBehind;
                if (step <= 0) return none;

                // Less than step metres from the row's own ridge line
                double ridge = X(z, 0);
                return Cell * (_side > 0 ? Math.Ceiling((ridge + step) / Cell) - 1 : Math.Floor((ridge - step) / Cell) + 1);
            }

            /// <summary>The height of the snow at a course (x, z) as it would be without the couloir's walls: the planes between the grid's vertices.</summary>
            public double Bare(double x, double z)
            {
                int i = (int)Math.Floor(x / Cell), j = (int)Math.Floor(z / Cell);
                double u = x / Cell - i, v = z / Cell - j;
                double a = Vertex(i, j), d = Vertex(i + 1, j + 1);
                if (u >= v)
                {
                    double b = Vertex(i + 1, j);
                    return a + (b - a) * u + (d - b) * v;
                }
                double c = Vertex(i, j + 1);
                return a + (c - a) * v + (d - c) * u;
            }

            private double Vertex(int i, int j)
            {
                long key = ((long)i << 32) ^ (uint)j;
                if (_bare.TryGetValue(key, out double y)) return y;
                double x = i * Cell, z = j * Cell;
                y = _snow(x, z) - CourseMap.CouloirWall(_seed, x, z);
                _bare[key] = y;
                return y;
            }

            /// <summary>The snow a face stands on, in the drawing chunk's space.</summary>
            public Func<float, float, float> Foot(double originX, double originZ)
            {
                return (localX, localZ) =>
                {
                    double x = originX + localX, z = originZ + localZ;
                    double metres = _side * (x - X(z, 0));

                    // At a tunnel it is the snow heaped over the arch
                    if (AtAnEnd(z) && SnowTunnelThrough.InSlot(_seed, x, z)) return (float)(Bare(x, z) + SnowTunnelHood.HeightAt(_seed, x, z));
                    return (float)(Bare(x, z) + At(z).Below(Tier, metres));
                };
            }
        }
    }
}
