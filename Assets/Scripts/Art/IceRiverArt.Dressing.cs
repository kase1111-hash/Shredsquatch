using System;
using System.Collections.Generic;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    public static partial class IceRiverArt
    {
        // The palette of what stands about
        private static readonly ArtColor Bark = new ArtColor(0.33f, 0.23f, 0.15f), CutWood = new ArtColor(0.80f, 0.63f, 0.42f), PoleWood = new ArtColor(0.40f, 0.27f, 0.17f);
        private static readonly ArtColor White = new ArtColor(0.97f, 0.98f, 1.00f), Orange = new ArtColor(1.00f, 0.42f, 0.06f), Navy = new ArtColor(0.04f, 0.26f, 0.62f), Cyan = new ArtColor(0.10f, 0.62f, 0.86f);
        // The river is ridden by night on most runs: its bark has frost on it that still shows then, and its signs are lit from inside
        private static readonly ArtColor BarkFrost = new ArtColor(0.0045f, 0.0060f, 0.0078f), SignWhite = new ArtColor(0.48f, 0.54f, 0.60f);
        private static readonly ArtColor Water = new ArtColor(0.06f, 0.36f, 0.52f), WaterGlow = new ArtColor(0.0020f, 0.0340f, 0.0700f), Shallow = new ArtColor(0.34f, 0.62f, 0.74f), ShallowGlow = new ArtColor(0.0040f, 0.0300f, 0.0520f);

        // What the signs' boards, the pennants and the flags give off themselves
        private static readonly ArtColor NavyGlow = new ArtColor(0.002f, 0.022f, 0.122f), OrangeGlow = new ArtColor(0.343f, 0.055f, 0.003f);
        private static readonly ArtColor PennantGlow = new ArtColor(0.040f, 0.0096f, 0.0010f), CyanGlow = new ArtColor(0.0010f, 0.0080f, 0.0130f);

        /// <summary>The words over the two ways down.</summary>
        public const string OverWord = "OVER", UnderWord = "UNDER";

        /// <summary>Where the signs over the two ways stand (m into the section), and how far to the side of the river's line the ones over the ice are.</summary>
        public const float SignV = 44f, OverU = 42f;

        /// <summary>The lowest a rider going through under a sign finds anything (m over the snow).</summary>
        public const float SignRoom = 5.6f;

        public const int SaltIceRiverSnow = 671;

        /// <summary>Everything of a stretch that is only looked at: snow on the ice and over its edges, the logs, water in the bed, wands, flags and signs.</summary>
        public static ArtModel Dressing(in RiverStretch s)
        {
            var b = new ModelBuilder("IceRiver");
            var snow = NewSnow();
            Shore(in s, snow);
            Lips(in s, snow);
            Patches(in s, snow);
            Logs(in s, b, snow);
            Streams(in s, b);
            Wands(in s, b);
            Flags(in s, b);
            Signs(in s, b);
            ArtModel model = b.Build();
            if (snow.Vertices.Count > 0) model.Parts.Add(snow);
            return model;
        }

        #region Snow

        // The bank's snow drifts out over the edge of the ice, in one long line that hides the steps of the grid under it
        private static readonly double[] ShoreOut = { -2.9, -1.9, 0.2, 2.2, 3.9 }, ShoreUp = { -0.09, 0.06, 0.13, 0.10, -0.14 };

        private static void Shore(in RiverStretch s, ArtPart snow)
        {
            int first = (int)Math.Floor(Math.Max(s.From, IceRiverLayout.SheetFrom - 8) / Cell), last = (int)Math.Ceiling(Math.Min(s.To, IceRiverLayout.SheetTo) / Cell), count = ShoreOut.Length;
            foreach (int side in new[] { -1, 1 })
            {
                var here = new Vec3[count];
                var next = new Vec3[count];
                for (int j = first; j <= last; j++)
                {
                    double v = j * Cell, near = 4 * (1 - TerrainFeatures.Smooth(IceRiverLayout.MouthTo - 14, IceRiverLayout.MouthTo + 8, v)), line = s.Line(v);
                    double wander = 0.9 * Math.Sin(v / 7.3 + side) + 0.6 * Math.Sin(v / 3.1 + 2 * side);
                    for (int k = 0; k < count; k++)
                    {
                        double x = line + side * (IceRiverLayout.BankHalf - near + ShoreOut[k] + (k < 2 ? wander : 0));
                        next[k] = s.At(x, Math.Max(0, s.Snow(x, v)) + ShoreUp[k], v);
                    }
                    for (int k = 0; j > first && k + 1 < count; k++) Bent(snow, here[k], next[k], here[k + 1], next[k + 1]);
                    (here, next) = (next, here);
                }
            }
        }

        // A little snow heaped along every rim, so that a hole is seen from above long before it is met
        private static readonly double[] LipBack = { -0.12, 0.35, 1.2, 2.3 }, LipUp = { -0.08, 0.15, 0.10, -0.06 };

        private static void Lips(in RiverStretch s, ArtPart snow)
        {
            var edges = new List<List<RimPoint>>();
            Edges(in s, edges);
            foreach (List<RimPoint> edge in edges)
            {
                for (int n = 0; n + 1 < edge.Count; n++)
                {
                    if (!s.Owns(edge[n].V, edge[n + 1].V)) continue;
                    for (int k = 0; k + 1 < LipBack.Length; k++) Bent(snow, LipAt(in s, edge[n], k), LipAt(in s, edge[n + 1], k), LipAt(in s, edge[n], k + 1), LipAt(in s, edge[n + 1], k + 1));
                }
            }
        }

        private static Vec3 LipAt(in RiverStretch s, in RimPoint p, int k)
        {
            double loose = TerrainFeatures.U01(s.Seed, (int)Math.Round(p.X * 4), (int)Math.Round(p.V * 4), SaltIceRiverSnow);
            double back = LipBack[k] + (k == 3 ? 1.3 * loose : 0), up = LipUp[k] > 0 ? LipUp[k] * (0.55 + 0.7 * loose) : LipUp[k];
            return s.At(p.X - p.OutX * back, up, p.V - p.OutV * back);
        }

        // Snow blown together on the ice: long flat tongues, down the river
        private static void Patches(in RiverStretch s, ArtPart snow)
        {
            const double pitch = 16;
            int spots = s.Light ? 2 : 4;
            RiverStretch place = s;
            for (int j = (int)Math.Floor(s.From / pitch); j * pitch < s.To; j++)
            {
                for (int i = 0; i < spots; i++)
                {
                    double R(int k) => TerrainFeatures.U01(place.Seed, unchecked((place.Cycle * 65536 + place.Lane) * 4096 + j), i * 8 + k, SaltIceRiverSnow);
                    double v = (j + R(0)) * pitch, u = (R(1) * 2 - 1) * 27, wide = 0.8 + 2.6 * R(2) * R(2), long_ = wide * (1.6 + 2.2 * R(3)), turn = (R(4) - 0.5) * 0.9;
                    if (v < s.From || v >= s.To || v - long_ < IceRiverLayout.SheetFrom + 4 || v + long_ > IceRiverLayout.SheetTo - 20) continue;
                    if (v > IceRiverLayout.GauntletFrom - 2 && v < IceRiverLayout.GauntletTo + 2) continue;
                    double x = s.Line(v) + u;
                    int hole = NearHole(in s, x, v, wide + 3, long_ + 3);
                    if (hole >= 0) continue;

                    const int corners = 18;
                    Vec3 middle = s.At(x, 0.02, v), up = new Vec3(0f, 1f, 0f);
                    Vec3 Edge(int n, double share, double height)
                    {
                        double a = 2 * Math.PI * n / corners, r = share * (0.85 + 0.17 * Math.Sin(2 * a + 6 * R(5)) + 0.08 * Math.Sin(3 * a + 6 * R(6)));
                        double du = Math.Cos(a) * wide * r, dv = Math.Sin(a) * long_ * r;
                        return place.At(x + du * Math.Cos(turn) + dv * Math.Sin(turn), height, v + dv * Math.Cos(turn) - du * Math.Sin(turn));
                    }
                    for (int n = 0; n < corners; n++)
                    {
                        int m = (n + 1) % corners;
                        Vec3 a = Edge(n, 0.7, 0.006), b = Edge(m, 0.7, 0.006), c = Edge(n, 1, -0.026), d = Edge(m, 1, -0.026);
                        Oriented(snow, middle, a, b, up, up, up);
                        Oriented(snow, a, c, b, up, up, up);
                        Oriented(snow, b, c, d, up, up, up);
                    }
                }
            }
        }

        private static int NearHole(in RiverStretch s, double x, double v, double beside, double along)
        {
            for (int i = 0; i < IceRiverLayout.Holes(s.Seed, s.Cycle, s.Lane); i++)
            {
                RiverHole h = IceRiverLayout.Hole(s.Seed, s.Cycle, s.Lane, i);
                if (Math.Abs(v - h.V) < h.HalfLong + along && Math.Abs(x - s.Mid(h.V) - h.U) < h.HalfWide + 4 + beside) return i;
            }
            return -1;
        }

        // Four corners of a drift, facing up, each triangle with its own normal
        private static void Bent(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 d)
        {
            Vec3 n = Vec3.Cross(b - a, d - a) + Vec3.Cross(d - a, c - a);
            if (n.Length < 1e-6f) return;
            if (n.Y < 0f) n = n * -1f;
            n = n.Normalized();
            Oriented(part, a, b, c, n, n, n);
            Oriented(part, b, d, c, n, n, n);
        }

        #endregion

        #region Logs

        private static void Logs(in RiverStretch s, ModelBuilder b, ArtPart snow)
        {
            float lane = s.Lane * (float)IceRiverLayout.LanePitch;
            for (int i = 0; i < IceRiverLayout.Logs(s.Seed, s.Cycle, s.Lane); i++)
            {
                RiverLog log = IceRiverLayout.Log(s.Seed, s.Cycle, s.Lane, i);
                if (log.FootV < s.From || log.FootV >= s.To) continue;
                float rise = (log.TipHeight - log.FootHeight) / (log.TipV - log.FootV);
                Trunk(in s, b, snow, log.X - lane, log.FootV - 1.5f, log.FootHeight - 1.5f * rise, log.TipV + 0.6f, log.TipHeight + 0.6f * rise, i);
            }
            for (int i = 0; i < IceRiverLayout.Slides(s.Seed, s.Cycle, s.Lane); i++)
            {
                RiverSlide log = IceRiverLayout.Slide(s.Seed, s.Cycle, s.Lane, i);
                if (log.TopV < s.From || log.TopV >= s.To) continue;
                float fall = (log.FootHeight - log.TopHeight) / (log.FootV - log.TopV);
                Trunk(in s, b, snow, log.X - lane, log.TopV - 0.6f, log.TopHeight - 0.1f * fall, log.FootV + 1.2f, log.FootHeight + 1.2f * fall, i + 16);
            }
        }

        // A trunk from end to end, given by the height of its top: bark, two cut ends, and what is left of its branches
        private static void Trunk(in RiverStretch s, ModelBuilder b, ArtPart snow, float x, float v, float height, float toV, float toHeight, int number)
        {
            const float r = IceRiverLayout.LogRadius;
            Vec3 top = s.At(x, height, v), end = s.At(x, toHeight, toV), along = (end - top).Normalized();
            var side = new Vec3(1f, 0f, 0f);
            Vec3 up = Vec3.Cross(along, side).Normalized();
            Vec3 from = top - up * r, to = end - up * r;
            b.Paint("RiverBark", Bark, BarkFrost).Soft(50f).Texture(ArtTexture.Bark).Tube(from, to, r, r, s.Light ? 8 : 12, false, false);
            b.Paint("RiverCut", CutWood).Tube(to, to + along * 0.02f, r, r * 0.9f, 12, false, true);
            b.Tube(from, from - along * 0.02f, r, r * 0.9f, 12, false, true);

            // Snow lies along its top as it fell, a finger deep and broken here and there: it shows the way along it
            int bits = Math.Max(1, (int)((to - from).Length / 3f));
            for (int n = 0; n < bits; n++)
            {
                float a0 = 0.75f * ((n * 5 % 7) / 7f), wide = r * (0.52f + 0.16f * (n * 3 % 5) / 5f);
                Vec3 a = from + (to - from) * ((n + 0.1f * a0) / bits), c = from + (to - from) * ((n + 0.86f + 0.14f * a0) / bits);
                float drop = r - MathF.Sqrt(r * r - wide * wide) - 0.012f;
                Vec3 crown = up * (r + 0.014f), edge = up * (r - drop);
                foreach (float s_ in new[] { -1f, 1f })
                {
                    Vec3 low = edge + side * (wide * s_), n_ = (up * 2f + side * s_).Normalized();
                    Oriented(snow, a + crown, c + crown, a + low, up, up, n_);
                    Oriented(snow, c + crown, c + low, a + low, up, n_, n_);
                }
            }

            // Never over the top, where the board goes
            var random = new ArtRandom(s.Seed * 31 + number * 7 + s.Lane + 5);
            float whole = (to - from).Length;
            b.Paint("RiverBark", Bark, BarkFrost).Soft(50f).Texture(ArtTexture.Bark);
            for (int n = 0; n < (s.Light ? 4 : 9); n++)
            {
                float a = random.Range(8f, 80f) * (MathF.PI / 180f), long_ = random.Range(0.25f, 1.1f), lean = random.Range(0.1f, 0.7f);
                Vec3 at = from + along * (whole * (n + random.Next()) / 9f);
                Vec3 out_ = (side * ((n & 1) == 0 ? MathF.Cos(a) : -MathF.Cos(a)) - up * MathF.Sin(a) - along * lean).Normalized();
                b.Tube(at + out_ * (r * 0.8f), at + out_ * (r + long_), 0.09f, 0.045f, 5);
            }
        }

        #endregion

        #region Water

        // What is left of the river: a shallow stream down either side of the bed, here a pool, there run dry. It lies on the snow, and nobody gets wet
        private static void Streams(in RiverStretch s, ModelBuilder b)
        {
            int first = (int)Math.Floor(Math.Max(s.From, 256) / Cell), last = (int)Math.Ceiling(Math.Min(s.To, 1976) / Cell);
            foreach (int side in new[] { -1, 1 })
            {
                double turn = 6.28 * TerrainFeatures.U01(s.Seed, unchecked(s.Cycle * 65536 + s.Lane), side + 1, SaltIceRiverSnow);
                Vec3 l = default, r = default, ol = default, or = default;
                double had = 0;
                for (int j = first; j <= last; j++)
                {
                    double v = j * Cell, half = 1.1 * Math.Sin(v / 17 + turn) + 0.7 * Math.Sin(v / 5.3 + 2 * turn) + 0.15;
                    half = Math.Max(0, Math.Min(1.7, half));
                    double x = s.Line(v) + side * (17.1 + 1.1 * Math.Sin(v / 13 + turn) + 0.5 * Math.Sin(v / 4.1 + 3 * turn)), floor = -IceRiverLayout.DepthAt(v);
                    Vec3 nl = s.At(x - half, floor + 0.03, v), nr = s.At(x + half, floor + 0.03, v), nol = s.At(x - half - 0.45, floor + 0.018, v), nor = s.At(x + half + 0.45, floor + 0.018, v);
                    if (j > first && half + had > 0)
                    {
                        var up = new Vec3(0f, 1f, 0f);
                        b.Paint("RiverWater", Water, WaterGlow, 0.92f);
                        if (half > 0) b.Triangle(l, nr, nl, up);
                        if (had > 0) b.Triangle(l, r, nr, up);
                        // It runs out in a shallow edge
                        b.Paint("RiverShallows", Shallow, ShallowGlow, 0.8f);
                        b.Triangle(ol, l, nl, up);
                        b.Triangle(ol, nl, nol, up);
                        b.Triangle(r, or, nor, up);
                        b.Triangle(r, nor, nr, up);
                    }
                    l = nl;
                    r = nr;
                    ol = nol;
                    or = nor;
                    had = half;
                }
            }
        }

        #endregion

        #region Wands, flags and signs

        // Bamboo with a pennant round every hole and along the river's end: whoever rides on top sees them over the snow
        private static void Wands(in RiverStretch s, ModelBuilder b)
        {
            var edges = new List<List<RimPoint>>();
            Edges(in s, edges);
            foreach (List<RimPoint> edge in edges)
            {
                for (int n = 1; n + 1 < edge.Count; n += s.Light ? 5 : 3)
                {
                    RimPoint p = edge[n];
                    if (p.V < s.From || p.V >= s.To || p.V < IceRiverLayout.SheetFrom + 4 || Math.Abs(p.X - s.Mid(p.V)) > IceRiverLayout.BankHalf - 3) continue;
                    double x = p.X - p.OutX * 1.5, v = p.V - p.OutV * 1.5;
                    if (OnLog(in s, x, v)) continue;
                    Vec3 foot = s.At(x, -0.2, v), top = s.At(x, 1.7, v);
                    b.Paint("RiverOrange", Orange, PennantGlow);
                    b.Tube(foot, top, 0.035f, 0.025f, 4);
                    Vec3 low = top + new Vec3(0f, -0.38f, 0f), tip = top + new Vec3(0.55f, -0.22f, 0.12f);
                    b.Triangle(top, low, tip, new Vec3(0f, 0f, -1f));
                    b.Triangle(top, low, tip, new Vec3(0f, 0f, 1f));
                }
            }
        }

        // In the way of who comes up on to the ice by a log, or goes down by one
        private static bool OnLog(in RiverStretch s, double x, double v)
        {
            float lane = s.Lane * (float)IceRiverLayout.LanePitch;
            for (int i = 0; i < IceRiverLayout.Logs(s.Seed, s.Cycle, s.Lane); i++)
            {
                RiverLog log = IceRiverLayout.Log(s.Seed, s.Cycle, s.Lane, i);
                if (Math.Abs(x + lane - log.X) < 3 && v > log.FootV && v < log.TipV + 4) return true;
            }
            for (int i = 0; i < IceRiverLayout.Slides(s.Seed, s.Cycle, s.Lane); i++)
            {
                RiverSlide log = IceRiverLayout.Slide(s.Seed, s.Cycle, s.Lane, i);
                if (Math.Abs(x + lane - log.X) < 3 && v > log.TopV - 4 && v < log.FootV) return true;
            }
            return false;
        }

        // Tall banners on the banks, left and right in turn, which show from far off where the river runs
        private static void Flags(in RiverStretch s, ModelBuilder b)
        {
            const int pitch = 64;
            for (int j = (int)Math.Ceiling(s.From / pitch); j * pitch < s.To; j++)
            {
                double v = j * pitch;
                if (v < 128 || v > 2050) continue;
                int side = (j & 1) == 0 ? -1 : 1;
                double x = s.Line(v) + side * 38.5, ground = s.Snow(x, v);
                Vec3 foot = s.At(x, ground - 0.6, v), top = s.At(x, ground + 5.2, v);
                b.Paint("RiverWood", PoleWood).Tube(foot, top, 0.06f, 0.04f, 5);
                bool light = (j & 2) == 0;
                if (light) b.Paint("RiverCyan", Cyan, CyanGlow);
                else b.Paint("RiverOrange", Orange, PennantGlow);
                // A sail: narrow at the foot, bellied, cut off slanting at the top
                var out_ = new Vec3(side * 1f, 0f, 0.18f);
                Vec3 a = top + new Vec3(0f, -0.05f, 0f), c = top + new Vec3(0f, -3.6f, 0f), m = top + new Vec3(0f, -1.7f, 0f);
                Vec3 oa = a + out_ * 0.75f + new Vec3(0f, 0.25f, 0f), om = m + out_ * 1.05f, oc = c + out_ * 0.55f;
                foreach (float face in new[] { -1f, 1f })
                {
                    var toward = new Vec3(0f, 0f, face);
                    b.Triangle(a, oa, om, toward);
                    b.Triangle(a, om, m, toward);
                    b.Triangle(m, om, oc, toward);
                    b.Triangle(m, oc, c, toward);
                }
            }
        }

        private static void Signs(in RiverStretch s, ModelBuilder b)
        {
            if (SignV < s.From || SignV >= s.To) return;
            Sign(in s, b, 0, 12.2f, 0.62f, UnderWord, Navy, NavyGlow, -1);
            Sign(in s, b, -OverU, 9.8f, 0.56f, OverWord, Orange, OrangeGlow, 1);
            Sign(in s, b, OverU, 9.8f, 0.56f, OverWord, Orange, OrangeGlow, 1);
        }

        // Two poles and a board between them, a word on it with an arrow at each end: up (over the ice) or down (under it)
        private static void Sign(in RiverStretch s, ModelBuilder b, double x, float across, float cell, string word, ArtColor board, ArtColor glow, int way)
        {
            float high = cell * 5f + 1.1f;
            double low = Math.Min(s.Snow(x - across, SignV), s.Snow(x + across, SignV)), most = Math.Max(Math.Max(s.Snow(x - across, SignV), s.Snow(x + across, SignV)), s.Snow(x, SignV));
            Vec3 middle = s.At(x, most + SignRoom + high * 0.5, SignV);
            b.Push().Translate(middle.X, middle.Y, middle.Z);
            float foot = (float)(low - most) - SignRoom - high * 0.5f - 0.8f, top = high * 0.5f + 0.7f;
            for (int side = -1; side <= 1; side += 2)
            {
                b.Paint("RiverWood", PoleWood).Texture(ArtTexture.Wood);
                b.Tube(new Vec3(side * across, foot, 0.2f), new Vec3(side * across, top, 0.2f), 0.2f, 0.15f, 8);
                b.Paint("RiverSnowCap", White).Push().Translate(side * across, top, 0.2f).Ball(0.26f, 1).Pop();
            }
            b.Paint("RiverWood", PoleWood).Texture(ArtTexture.Wood);
            b.Tube(new Vec3(-across - 0.4f, high * 0.5f + 0.2f, 0.2f), new Vec3(across + 0.4f, high * 0.5f + 0.2f, 0.2f), 0.13f, 0.13f, 6);
            float wide = 2f * across - 0.9f;
            b.Paint("RiverWhite", White, SignWhite);
            b.Box(wide, high, 0.12f);
            b.Paint("RiverBoard" + word, board, glow);
            b.Box(wide - 0.24f, high - 0.24f, 0.2f);
            b.Paint("RiverWhite", White, SignWhite);
            const float face = -0.1f - PropArt.DecalLift;
            PropArt.BlockText(b, word, cell, face);
            float beside = (PropArt.TextWidth(word, cell) + wide) * 0.25f, r = cell * 2.4f;
            var toward = new Vec3(0f, 0f, -1f);
            for (int side = -1; side <= 1; side += 2)
            {
                float cx = side * beside;
                Vec3 P(float px, float py) => new Vec3(cx + px * r, way * py * r, face);
                b.Triangle(P(0f, 1f), P(-0.85f, 0.05f), P(0.85f, 0.05f), toward);
                b.Triangle(P(-0.34f, 0.05f), P(0.34f, 0.05f), P(0.34f, -1f), toward);
                b.Triangle(P(-0.34f, 0.05f), P(0.34f, -1f), P(-0.34f, -1f), toward);
            }
            b.Pop();
        }

        #endregion

        #region Light

        private static readonly ArtColor Shaft = new ArtColor(0.52f, 0.80f, 1.00f), Dark = new ArtColor(0.004f, 0.022f, 0.050f);

        // The daylight falls in slanting: so far down the river and across it on its way to the bed (m)
        private const double ShaftDown = 5, ShaftAcross = 2.5;

        // The dark in the tunnel's mouth, as it is seen from outside: veils one behind the other, each this thick
        private static readonly double[] VeilV = { 300, 262, 232, 210 };
        private static readonly float[] VeilThick = { 0.42f, 0.36f, 0.30f, 0.20f };

        /// <summary>How many points and corners Glow needs at the most for one stretch.</summary>
        public const int GlowPoints = 480, GlowCorners = 1500;

        /// <summary>
        /// The light that falls through a stretch's holes, and the dark in the tunnel's mouth, as see-through sheets for the Soft Trail
        /// shader: they add nothing to what is ridden on. The furthest first, for who comes down the river. night: 0 by day to 1, when
        /// only the moon and the snow's own shimmer come down.
        /// </summary>
        public static void Glow(in RiverStretch s, SoftMesh mesh, float night)
        {
            ArtColor shaft = Shaft.Scaled(1f - 0.68f * Math.Max(0f, Math.Min(1f, night)));
            Gloom(in s, mesh);
            for (int i = IceRiverLayout.Holes(s.Seed, s.Cycle, s.Lane) - 1; i >= 0; i--)
            {
                RiverHole h = IceRiverLayout.Hole(s.Seed, s.Cycle, s.Lane, i);
                if (h.V < s.From || h.V >= s.To) continue;
                for (int n = s.Light ? 1 : 2; n >= 0; n--)
                {
                    double v = h.V - h.HalfLong + 2 * h.HalfLong * (n + 0.5) / (s.Light ? 2 : 3), x = s.Mid(v) + h.U;
                    Curtain(in s, mesh, shaft, x, h.HalfWide - 0.4, v);
                }
                Pool(in s, mesh, shaft, s.Mid(h.V) + h.U + ShaftAcross, h.V + ShaftDown, h.HalfWide * 1.15, h.HalfLong * 1.1);
            }
            for (int n = 0; n < VeilV.Length; n++)
            {
                double v = VeilV[n];
                if (v < s.From || v >= s.To) continue;
                float mid = s.Line(v);
                double floor = -IceRiverLayout.DepthAt(v);
                int a = Point(in s, mesh, mid - 31, -Thick * 0.5, v, Dark, VeilThick[n], 0f), b = Point(in s, mesh, mid + 31, -Thick * 0.5, v, Dark, VeilThick[n], 0f);
                int c = Point(in s, mesh, mid + 31, floor - 0.5, v, Dark, VeilThick[n] * 0.55f, 0f), d = Point(in s, mesh, mid - 31, floor - 0.5, v, Dark, VeilThick[n] * 0.55f, 0f);
                mesh.Quad(a, b, c, d);
            }
        }

        // The bed's snow lies in the ice's shade; but shadows are only drawn near the camera, and from outside it would shine. So a thin dark
        // cover lies on it over the first stretch, which is gone where a rider's eyes have got used to it
        private const double GloomFrom = 194, GloomFull = 206, GloomLast = 300, GloomGone = 372;
        private const float GloomThick = 0.55f;

        private static void Gloom(in RiverStretch s, SoftMesh mesh)
        {
            int before = -1;
            // On every row of the snow's own grid, so that it lies on it nowhere deeper than anywhere else
            int first = (int)Math.Ceiling(Math.Max(s.From, 192) / Cell), last = (int)Math.Floor(Math.Min(s.To, 376) / Cell);
            for (int j = first; j <= last; j++)
            {
                double v = j * Cell, floor = -IceRiverLayout.DepthAt(v) + 0.05;
                float line = s.Line(v), thick = GloomThick * (float)(TerrainFeatures.Smooth(GloomFrom, GloomFull, v) * (1 - TerrainFeatures.Smooth(GloomLast, GloomGone, v)));
                int a = Point(in s, mesh, line - 22.5, floor, v, Dark, thick, 0f), b = Point(in s, mesh, line + 22.5, floor, v, Dark, thick, 0f);
                if (before >= 0) mesh.Quad(before, before + 1, b, a);
                before = a;
            }
        }

        private static int Point(in RiverStretch s, SoftMesh mesh, double x, double height, double v, ArtColor color, float alpha, float add)
        {
            return mesh.Add(s.At(x, height, v), color, alpha, SoftAtlas.SolidU, SoftAtlas.SolidV, add);
        }

        // One sheet of falling light, square to the river, thin at its sides and at its foot
        private static void Curtain(in RiverStretch s, SoftMesh mesh, ArtColor shaft, double x, double half, double v)
        {
            double floor = -IceRiverLayout.DepthAt(v) + 0.05, top = -0.35;
            const int rows = 4, columns = 5;
            int first = mesh.VertexCount;
            for (int j = 0; j < rows; j++)
            {
                double down = j / (double)(rows - 1);
                float strong = 0.17f * (1f - 0.72f * (float)down);
                for (int i = 0; i < columns; i++)
                {
                    double across = i / (double)(columns - 1) * 2 - 1;
                    float side = (float)(1 - across * across);
                    Point(in s, mesh, x + across * half * (1 + 0.2 * down) + ShaftAcross * down, top + (floor - top) * down, v + ShaftDown * down, shaft, strong * side, 1f);
                }
            }
            for (int j = 0; j + 1 < rows; j++)
                for (int i = 0; i + 1 < columns; i++) mesh.Quad(first + j * columns + i, first + j * columns + i + 1, first + (j + 1) * columns + i + 1, first + (j + 1) * columns + i);
        }

        // The bright place on the bed where it lands
        private static void Pool(in RiverStretch s, SoftMesh mesh, ArtColor shaft, double x, double v, double half, double halfLong)
        {
            const int corners = 14;
            double Floor(double at) => -IceRiverLayout.DepthAt(at) + 0.045;
            int middle = Point(in s, mesh, x, Floor(v), v, shaft, 0.22f, 1f), first = mesh.VertexCount;
            for (int ring = 0; ring < 2; ring++)
            {
                for (int n = 0; n < corners; n++)
                {
                    double a = 2 * Math.PI * n / corners, r = ring == 0 ? 0.6 : 1.1, at = v + Math.Sin(a) * halfLong * r;
                    Point(in s, mesh, x + Math.Cos(a) * half * r, Floor(at), at, shaft, ring == 0 ? 0.14f : 0f, 1f);
                }
            }
            for (int n = 0; n < corners; n++)
            {
                int m = (n + 1) % corners;
                mesh.Quad(middle, first + n, first + m, middle);
                mesh.Quad(first + n, first + corners + n, first + corners + m, first + m);
            }
        }

        #endregion
    }
}
