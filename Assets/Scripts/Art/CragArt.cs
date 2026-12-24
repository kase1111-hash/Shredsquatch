using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.CragParts;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A crag (CragLayout) in any of its styles (CragStyle). The ridge is drawn here, every other style in a file of
    /// its own (CragFinArt, CragHoodooArt and so on), all with CragParts, and the ones that are ridden with CragDeckArt as well.
    ///
    /// The ridge is of layered rock tipped up on edge and broken across. One flank is the
    /// scarp, where the beds end: steep, blocky, with thin dark beds eaten back and snow on the ledges. The
    /// other lies along the beds: long slanting slabs that step down to the snow. Each flank is cut across
    /// into slabs by cracks of its own, and every slab has its own height, its own ledges and a leaning point
    /// for a top, so the crest is a row of broken teeth that climbs to a peak or two and falls away. The beds
    /// run on through all the slabs at one slant, which is what makes it one ridge and not a heap.
    ///
    /// Built also, for every style: the solid to ride into, a plain smooth skin round the crag's outline (Crag.HalfWidthAt)
    /// that stands outside all the rock at a rider's height, so a board slides along it and catches on nothing.
    /// Snow blown against the rock fills the narrow gap between the two, and the whole of the uphill point.
    /// </summary>
    public static class CragArt
    {
        /// <summary>The rock stands at least this far (m) inside the solid's upright part.</summary>
        public const double Inside = 0.35;

        /// <summary>The solid is upright this high (m) over the snow, then leans in to the crest. Lower towards the point, where only drifted snow is.</summary>
        public const double Upright = 4;

        /// <summary>The rock itself begins this far (m) down from the outline's point; above it is only the drift.</summary>
        public const double NoseSnow = 4.6;

        public const int SaltCragRock = 386, SaltCragBed = 387, SaltCragSnow = 388;

        // One corner of a slab's outline as cut across the ridge: how far out from the middle, how high, and what the
        // face from here to the next corner is of
        private struct Corner
        {
            public double Out0, Y0, Out1, Y1;   // at the slab's uphill and downhill ends
            public int Face;
        }

        // A crack across a flank: where it stands on the ridge, and how it leans
        private struct Crack
        {
            public double U, UpLean, OutLean;
        }

        private sealed class Work : CragFrame
        {
            public int Scarp;                   // the side (+1 or -1 across) the beds end on
            public double Slant, Band;          // the beds climb by this a metre down the ridge
            public double BaseY;                // the height the beds are counted from
            public double[] PeakAt, PeakHeight, PeakReach;
            public readonly List<Corner> Chain = new List<Corner>();
        }

        /// <summary>
        /// Builds the crag in a space whose origin stands at course (originX, originZ). snow gives the drawn
        /// snow's height in that space for a course (x, z). light: about half the faces and no dark beds, for phones.
        /// Built.Cap stays empty but for a ledge's and a slab's deck: nobody rides on the others.
        /// </summary>
        public static RockFaceArt.Built Build(string name, in Crag crag, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            var built = new RockFaceArt.Built { Model = new ArtModel { Name = name } };
            if (!(crag.Length > 0) || snow == null) return built;

            CragFrame frame = crag.Style == CragStyle.Ridge ? new Work() : new CragFrame();
            frame.Crag = crag;
            frame.Seed = crag.Id;
            frame.OriginX = originX;
            frame.OriginZ = originZ;
            frame.Ground = snow;
            frame.Light = light;
            AddParts(frame, built.Model);
            switch (crag.Style)
            {
                case CragStyle.Fins: CragFinArt.Add(frame, built); break;
                case CragStyle.Hoodoos: CragHoodooArt.Add(frame, built); break;
                case CragStyle.Arch: CragArchArt.Add(frame, built); break;
                case CragStyle.Split: CragSplitArt.Add(frame, built); break;
                case CragStyle.Needles: CragNeedleArt.Add(frame, built); break;
                case CragStyle.Ledge: CragLedgeArt.Add(frame, built); break;
                case CragStyle.Slab: CragSlabArt.Add(frame, built); break;
                case CragStyle.Tunnel: CragTunnelArt.Add(frame, built); break;
                case CragStyle.Pipes: CragPipeArt.Add(frame, built); break;
                case CragStyle.Tors: CragTorArt.Add(frame, built); break;
                case CragStyle.Serac: CragSeracArt.Add(frame, built); break;
                default: AddRidge((Work)frame, built); break;
            }
            return built;
        }

        private static void AddRidge(Work w, RockFaceArt.Built built)
        {
            Plan(w);
            AddFlank(w, -1);
            AddFlank(w, 1);
            AddDrift(w);

            // The solid's roof runs near the crest's line; the first teeth stand out of it (AddSolid's keel), where only a flying rider comes
            AddSolid(w, built.Solid, u => 0.92 * w.Crag.Height * Crest(w, u), w.Scarp * 0.3);
        }

        // Which way the beds run, how thick they are, and the peaks
        private static void Plan(Work w)
        {
            Crag crag = w.Crag;
            w.Scarp = U(w, 0, 0, SaltCragRock) < 0.5 ? -1 : 1;
            double steep = 0.16 + 0.20 * U(w, 0, 1, SaltCragRock);
            w.Slant = U(w, 0, 2, SaltCragRock) < 0.6 ? steep : -steep - 0.24;
            w.Band = (crag.Height < 11 ? 1.7 : crag.Height < 17 ? 2.1 : 2.6) * (w.Light ? 1.9 : 1);
            w.BaseY = GroundAt(w, 0, crag.Length * 0.5);

            // The peak, a lower one to one side of it and a shoulder on the other
            double peak = 0.46 + 0.16 * U(w, 1, 0, SaltCragRock), side = U(w, 1, 1, SaltCragRock) < 0.5 ? -1 : 1;
            w.PeakAt = new[] { peak, peak + side * (0.20 + 0.06 * U(w, 1, 2, SaltCragRock)), peak - side * (0.24 + 0.06 * U(w, 1, 3, SaltCragRock)) };
            w.PeakHeight = new[] { 1.0, 0.62 + 0.18 * U(w, 1, 4, SaltCragRock), 0.36 + 0.16 * U(w, 1, 5, SaltCragRock) };
            w.PeakReach = new[] { 0.40, 0.22, 0.26 };
        }

        #region The shape

        // How high the crest stands over the snow u metres down, 0 to 1 of the crag's height, before each slab has its say
        private static double Crest(Work w, double u)
        {
            double t = u / w.Crag.Length, high = 0.13;
            for (int k = 0; k < w.PeakAt.Length; k++)
            {
                double near = 1 - Math.Abs(t - w.PeakAt[k]) / w.PeakReach[k];
                if (near > 0) high = Math.Max(high, w.PeakHeight[k] * (0.25 + 0.75 * near));
            }

            // Down to nothing much at the point and at the foot
            double ends = Math.Min(1, Math.Min((t + 0.10) / 0.34, (1.10 - t) / 0.26));
            return high * ends;
        }

        // How far across the crest runs: towards the scarp, and wandering a little
        private static double CrestAcross(Work w, double u)
        {
            double wave = Math.Sin(u * 0.16 + 6.28 * U(w, 2, 0, SaltCragRock)) + 0.6 * Math.Sin(u * 0.41 + 6.28 * U(w, 2, 1, SaltCragRock));
            return Room(w, u) * (w.Scarp * 0.30 + 0.16 * wave);
        }

        #endregion

        #region Slabs

        private static void AddFlank(Work w, int side)
        {
            bool scarp = side == w.Scarp;
            double end = w.Crag.Length - 1.2, block = (w.Crag.Height < 11 ? 3.2 : w.Crag.Height < 17 ? 3.8 : 4.4) * (w.Light ? 1.7 : 1) * (scarp ? 1 : 1.1);
            Crack from = CrackAt(w, side, 0, NoseSnow);
            for (int n = 0; from.U < end - 0.8 && n < 60; n++)
            {
                // Broad slabs and splinters
                double wide = block * (0.50 + 0.85 * U(w, side, n, SaltCragRock));
                double next = from.U + wide;
                if (next > end - block * 0.45) next = end;
                Crack to = CrackAt(w, side, n + 1, next);
                AddSlab(w, side, n, scarp, in from, in to);
                from = to;
            }
        }

        private static Crack CrackAt(Work w, int side, int n, double u)
        {
            return new Crack
            {
                U = u,
                UpLean = (n == 0 ? 0.25 : 0.30 * (U(w, side * 2, n + 100, SaltCragRock) - 0.35)),
                OutLean = 0.5 * (U(w, side * 2, n + 200, SaltCragRock) - 0.5)
            };
        }

        private static void AddSlab(Work w, int side, int n, bool scarp, in Crack from, in Crack to)
        {
            int key = side * 1000 + n;
            double u0 = from.U, u1 = to.U, middle = 0.5 * (u0 + u1);
            double tall = w.Crag.Height * Crest(w, middle);

            // Its own height: most near the ridge's line, one in five broken off short, and the top leaning along the ridge to a point
            double own = U(w, key, 1, SaltCragRock);
            tall *= (n % 2 == 0 ? 1.06 : 0.93) * (own < 0.25 ? 0.50 + 0.8 * own : 0.78 + 0.32 * own);
            double point = Math.Min(0.36 * tall, 0.3 + (0.50 + 0.55 * U(w, key, 2, SaltCragRock)) * (u1 - u0));
            bool up = U(w, key, 3, SaltCragRock) < (w.Slant > 0 ? 0.3 : 0.7);
            double tall0 = tall + (up ? point * 0.5 : -point * 0.5), tall1 = tall + (up ? -point * 0.5 : point * 0.5);

            // The first rocks climb out of the drift, and the last one runs down into it
            if (u1 < 0.24 * w.Crag.Length)
            {
                tall0 = tall * (n == 0 ? 0.25 : 0.55 + 0.2 * own);
                tall1 = tall * (1.05 + 0.25 * own);
            }
            else if (u1 > w.Crag.Length - 1.3)
            {
                tall0 = tall * 1.1;
                tall1 = tall * 0.45;
            }

            double crest0 = side * CrestAcross(w, u0), crest1 = side * CrestAcross(w, u1);
            double thin = 0.6 + 0.8 * U(w, key, 4, SaltCragRock);
            double room0 = Room(w, u0), room1 = Room(w, u1);
            crest0 = Math.Min(crest0 + thin * 0.5, room0 * 0.75);
            crest1 = Math.Min(crest1 + thin * 0.5, room1 * 0.75);

            // From the lower of the snow under it and the snow at its foot
            double low0 = Math.Min(GroundAt(w, 0, u0), GroundAt(w, side * room0, u0)), low1 = Math.Min(GroundAt(w, 0, u1), GroundAt(w, side * room1, u1));
            double middle0 = GroundAt(w, 0, u0), middle1 = GroundAt(w, 0, u1);

            w.Chain.Clear();
            if (scarp) Scarp(w, key, u0, u1, room0, room1, low0 - Sink, low1 - Sink, crest0, crest1, middle0 + tall0, middle1 + tall1);
            else Slabs(w, key, room0, room1, low0 - Sink, low1 - Sink, crest0, crest1, middle0 + tall0, middle1 + tall1);

            // Up the flank to the crest, then down behind it to the snow: a slab may stand far higher than the one across the ridge
            double behind = thin + 0.4;
            Corner top = w.Chain[w.Chain.Count - 1];
            top.Face = Rock;
            w.Chain[w.Chain.Count - 1] = top;
            double drop0 = Math.Max(0.3, tall0), drop1 = Math.Max(0.3, tall1);
            w.Chain.Add(new Corner { Out0 = top.Out0 - behind * 0.5, Y0 = top.Y0 - 0.12, Out1 = top.Out1 - behind * 0.5, Y1 = top.Y1 - 0.12, Face = Rock });
            w.Chain.Add(new Corner { Out0 = top.Out0 - behind, Y0 = top.Y0 - drop0, Out1 = top.Out1 - behind, Y1 = top.Y1 - drop1, Face = Rock });

            Draw(w, side, key, in from, in to, low0 - Sink, low1 - Sink);
        }

        // The flank where the beds end: blocks one over the other, each standing out by its own amount
        private static void Scarp(Work w, int key, double u0, double u1, double room0, double room1, double foot0, double foot1,
            double crest0, double crest1, double top0, double top1)
        {
            double middle = 0.5 * (u0 + u1);
            double fault = (U(w, key, 1, SaltCragBed) - 0.5) * 0.5 * w.Band;
            double foot = Math.Max(foot0, foot1), top = Math.Min(top0, top1), tall = Math.Max(1, top - foot);
            double shoulder = foot + tall * (0.52 + 0.34 * U(w, key, 2, SaltCragBed));

            double share = 1 - 0.16 * U(w, key, 3, SaltCragBed);
            Add(w, room0 * share, foot0, room1 * share, foot1, Rock);
            int first = (int)Math.Ceiling((foot + Sink + 0.6 - w.BaseY - w.Slant * (middle - w.Crag.Length * 0.5) - fault) / w.Band);
            for (int k = first; k < first + 18; k++)
            {
                double bed = w.BaseY + fault + (k + 0.4 * (U(w, 3, k + 500, SaltCragBed) - 0.5)) * w.Band;
                double y0 = bed + w.Slant * (u0 - w.Crag.Length * 0.5), y1 = bed + w.Slant * (u1 - w.Crag.Length * 0.5);
                if (0.5 * (y0 + y1) > shoulder) break;
                y0 = Math.Min(Math.Max(y0, foot0 + 0.5), top0 - 1);
                y1 = Math.Min(Math.Max(y1, foot1 + 0.5), top1 - 1);

                // The next block up: as far out as this one, or set back by a ledge
                double high = Math.Min(1, Math.Max(0, (0.5 * (y0 + y1) - foot) / tall));
                double back = U(w, key, k + 40, SaltCragBed);
                double next = back < 0.30 ? share + 0.02 : Math.Min(share + 0.03, 1.04 - 0.55 * high * high - 0.34 * back);
                next = Math.Max(0.22, next);

                bool eaten = !w.Light && U(w, 5, k + 500, SaltCragBed) < 0.55;
                if (eaten)
                {
                    // A thin dark bed between the two, back under the block above
                    double thick = 0.28 + 0.34 * U(w, 6, k + 500, SaltCragBed), cut = 0.30 + 0.25 * U(w, key, k + 80, SaltCragBed);
                    double inner = Math.Min(share, next);
                    Add(w, Out(room0, crest0, share), y0 - thick, Out(room1, crest1, share), y1 - thick, share - next > 0.12 ? Snow : Dark);
                    Add(w, Out(room0, crest0, inner) - cut, y0 - thick + 0.06, Out(room1, crest1, inner) - cut, y1 - thick + 0.06, Dark);
                    Add(w, Out(room0, crest0, inner) - cut, y0, Out(room1, crest1, inner) - cut, y1, Dark);
                    Add(w, Out(room0, crest0, next), y0 + 0.04, Out(room1, crest1, next), y1 + 0.04, Rock);
                }
                else if (share - next > 0.07)
                {
                    // A ledge: snow lies on most of them, and slopes up to the rock behind
                    double lift = (share - next) * room0 * 0.35;
                    bool snowy = U(w, key, k + 120, SaltCragSnow) < 0.8;
                    Add(w, Out(room0, crest0, share), y0, Out(room1, crest1, share), y1, snowy ? Snow : Rock);
                    Add(w, Out(room0, crest0, next), y0 + lift, Out(room1, crest1, next), y1 + lift, U(w, 7, k + 500, SaltCragBed) < 0.2 ? Dark : Rock);
                }
                else
                {
                    continue;
                }
                share = next;
            }

            // The point: one steep broken face from the last block to the crest, with a kink in it
            double kink = 0.45 + 0.25 * U(w, key, 5, SaltCragBed), bulge = 0.10 + 0.25 * U(w, key, 6, SaltCragBed);
            Corner last = w.Chain[w.Chain.Count - 1];
            double k0 = Lerp(last.Y0, top0, kink), k1 = Lerp(last.Y1, top1, kink);
            Add(w, Lerp(last.Out0, crest0, kink * (1 - bulge * 2)), k0, Lerp(last.Out1, crest1, kink * (1 - bulge)), k1, Rock);
            Add(w, crest0, top0, crest1, top1, Rock);
        }

        // A share of the way out: 1 at the rock's foot. Never in behind the crest
        private static double Out(double room, double crest, double share) => Math.Max(crest + 0.15, room * share);

        // The flank that lies along the beds: slanting slabs, each ending in a step down to the next
        private static void Slabs(Work w, int key, double room0, double room1, double foot0, double foot1,
            double crest0, double crest1, double top0, double top1)
        {
            double tall = Math.Max(1, Math.Min(top0 - foot0, top1 - foot1));
            int count = Math.Max(1, (int)Math.Round(tall / (w.Light ? 6.5 : 4.2) + U(w, key, 1, SaltCragBed) - 0.5));
            double share = 1 - 0.14 * U(w, key, 2, SaltCragBed);
            double at0 = 0, at1 = 0;
            for (int k = 0; k < count; k++)
            {
                // Where this slab ends, up the flank: slanting along the ridge as the beds do
                double next = k == count - 1 ? 1 : (k + 1 + 0.6 * (U(w, key, k + 10, SaltCragBed) - 0.5)) / count;
                double tip = k == count - 1 ? 0 : (w.Slant > 0 ? 1 : -1) * (0.05 + 0.14 * U(w, key, k + 60, SaltCragBed));
                double next0 = Math.Max(at0 + 0.1, next - tip), next1 = Math.Max(at1 + 0.1, next + tip);
                if (k == count - 1) next0 = next1 = 1;

                double step = (k == 0 ? 0.30 : 0.16) + 0.30 * U(w, key, k + 20, SaltCragBed);
                double a0 = Lerp(room0 * share, crest0, at0), a1 = Lerp(room1 * share, crest1, at1);
                double y0 = Lerp(foot0, top0, at0), y1 = Lerp(foot1, top1, at1), n0 = Lerp(foot0, top0, next0), n1 = Lerp(foot1, top1, next1);

                // The step up, then the slab. Snow stays on some of the lower ones
                Add(w, a0, y0, a1, y1, Rock);
                double tilt = 0.7 + 0.6 * U(w, key, k + 30, SaltCragBed);
                bool snowy = k < count - 1 && U(w, key, k + 40, SaltCragSnow) < 0.3;
                Add(w, a0 - 0.06, Lerp(y0, n0, step * tilt), a1 - 0.06, Lerp(y1, n1, step), snowy ? Snow : Rock);
                if (k < count - 1)
                {
                    // A narrow ledge at the slab's head, where snow lies
                    double e0 = Lerp(room0 * share, crest0, next0), e1 = Lerp(room1 * share, crest1, next1), ledge = 0.15 + 0.7 * U(w, key, k + 50, SaltCragBed);
                    Add(w, Math.Min(a0, e0 + ledge), n0 - 0.3 * ledge, Math.Min(a1, e1 + ledge), n1 - 0.3 * ledge, U(w, key, k + 70, SaltCragSnow) < 0.75 ? Snow : Rock);
                }
                at0 = next0;
                at1 = next1;
            }
            Add(w, crest0, top0, crest1, top1, Rock);
        }

        private static void Add(Work w, double out0, double y0, double out1, double y1, int face)
        {
            // Never below the corner before it: a slab squeezed at one end folds flat there and no further
            if (w.Chain.Count > 0)
            {
                Corner last = w.Chain[w.Chain.Count - 1];
                y0 = Math.Max(y0, last.Y0);
                y1 = Math.Max(y1, last.Y1);
            }
            w.Chain.Add(new Corner { Out0 = out0, Y0 = y0, Out1 = out1, Y1 = y1, Face = face });
        }

        // The slab between its two cracks: its faces, and both its ends
        private static void Draw(Work w, int side, int key, in Crack from, in Crack to, double foot0, double foot1)
        {
            List<Corner> chain = w.Chain;
            int n = chain.Count;
            var a = new Vec3[n];
            var b = new Vec3[n];
            for (int k = 0; k < n; k++)
            {
                Corner c = chain[k];
                double shake = k == 0 || k >= n - 2 ? 0 : 0.10;
                double s0 = (U(w, key, k + 300, SaltCragRock) - 0.5) * 2 * shake, s1 = (U(w, key, k + 340, SaltCragRock) - 0.5) * 2 * shake;
                a[k] = Leant(w, side, c.Out0 + s0, c.Y0, from.U - 0.06 + from.UpLean * (c.Y0 - foot0) * 0.5 + from.OutLean * c.Out0);
                b[k] = Leant(w, side, c.Out1 + s1, c.Y1, to.U + 0.06 + to.UpLean * (c.Y1 - foot1) * 0.5 + to.OutLean * c.Out1);
            }

            for (int k = 0; k + 1 < n; k++)
            {
                ArtPart part = w.Parts[w.Light && chain[k].Face == Dark ? Rock : chain[k].Face];
                bool cut = U(w, key, k + 380, SaltCragRock) < 0.5;
                if (cut)
                {
                    Face(part, a[k], a[k + 1], b[k], side);
                    Face(part, a[k + 1], b[k + 1], b[k], side);
                }
                else
                {
                    Face(part, a[k], a[k + 1], b[k + 1], side);
                    Face(part, a[k], b[k + 1], b[k], side);
                }
            }

            // The ends, fanned from the bottom inside: seen where a slab stands out beyond the next
            Corner last = chain[n - 1];
            Vec3 in0 = Leant(w, side, last.Out0, foot0, from.U - 0.06 + from.OutLean * last.Out0), in1 = Leant(w, side, last.Out1, foot1, to.U + 0.06 + to.OutLean * last.Out1);
            ArtPart end0 = w.Parts[!w.Light && U(w, key, 7, SaltCragBed) < 0.3 ? Dark : Rock], end1 = w.Parts[!w.Light && U(w, key, 8, SaltCragBed) < 0.3 ? Dark : Rock];
            for (int k = 0; k + 1 < n; k++)
            {
                Face(end0, in0, a[k + 1], a[k], side);
                Face(end1, in1, b[k], b[k + 1], side);
            }
        }

        #endregion

    }
}
