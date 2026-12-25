using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    public static partial class TitleArt
    {
        private const int Seed = 1967;

        // Where the letters stand: the snow needs room over them, and the foot under
        private const float SideRoom = 26f;
        private const float FootLine = 214f;

        private static readonly ArtColor Rim = new ArtColor(0.12f, 0.055f, 0.105f);
        private static readonly ArtColor HairTop = new ArtColor(1f, 0.62f, 0.2f);
        private static readonly ArtColor HairBottom = new ArtColor(0.76f, 0.25f, 0.06f);
        private static readonly ArtColor RootTop = new ArtColor(0.86f, 0.36f, 0.07f);
        private static readonly ArtColor RootBottom = new ArtColor(0.47f, 0.12f, 0.05f);
        private static readonly ArtColor ShineTop = new ArtColor(1f, 0.84f, 0.45f);
        private static readonly ArtColor ShineBottom = new ArtColor(0.95f, 0.47f, 0.14f);
        private static readonly ArtColor Snow = new ArtColor(0.985f, 0.995f, 1f);
        private static readonly ArtColor SnowShade = new ArtColor(0.55f, 0.74f, 0.94f);
        private static readonly ArtColor Hollow = new ArtColor(0.1f, 0.05f, 0.13f);
        private static readonly ArtColor EyeWhite = new ArtColor(1f, 0.97f, 0.86f);
        private static readonly ArtColor Sole = new ArtColor(0.93f, 0.68f, 0.5f);

        private struct P
        {
            public float X, Y;

            public P(float x, float y)
            {
                X = x;
                Y = y;
            }

            public static P operator +(P a, P b) => new P(a.X + b.X, a.Y + b.Y);
            public static P operator -(P a, P b) => new P(a.X - b.X, a.Y - b.Y);
            public static P operator *(P a, float k) => new P(a.X * k, a.Y * k);
            public static float Length(P a) => (float)Math.Sqrt(a.X * a.X + a.Y * a.Y);
            public static float Dot(P a, P b) => a.X * b.X + a.Y * b.Y;
            public static P Mix(P a, P b, float t) => a + (b - a) * t;

            public static P Unit(P a)
            {
                float length = Length(a);
                return length > 1e-6f ? a * (1f / length) : new P(0f, 1f);
            }

            /// <summary>So far from at toward to, and never past the middle.</summary>
            public static P Toward(P at, P to, float far)
            {
                float length = Length(to - at);
                return length > 1e-6f ? Mix(at, to, Math.Min(0.5f, far / length)) : at;
            }
        }

        /// <summary>
        /// The drawing, bottom layer first: made anew at each call, since it is asked for once a session. Every
        /// line lies inside the picture.
        /// </summary>
        public static List<Layer> Layers()
        {
            var rim = new Layer { Name = "rim", Top = Rim, Bottom = Rim };
            var shadow = new Layer { Name = "shadow", Top = Rim, Bottom = Rim, Alpha = 0.45f, Of = rim, Right = 5f, Down = 9f };
            var hair = new Layer { Name = "hair", Top = HairTop, Bottom = HairBottom, TopY = 50f, BottomY = 226f };
            var roots = new Layer { Name = "roots", Top = RootTop, Bottom = RootBottom, TopY = 50f, BottomY = 226f };
            var shine = new Layer { Name = "shine", Top = ShineTop, Bottom = ShineBottom, TopY = 50f, BottomY = 226f };
            var chill = new Layer { Name = "chill", Top = Rim, Bottom = Rim, Alpha = 0.38f };
            var snowRim = new Layer { Name = "snow rim", Top = Rim, Bottom = Rim };
            var snowShade = new Layer { Name = "snow shade", Top = SnowShade, Bottom = SnowShade };
            var snow = new Layer { Name = "snow", Top = Snow, Bottom = Snow };

            float unit = (Width - 2f * SideRoom) / WordWide();
            float x = SideRoom;
            var random = new ArtRandom(Seed);
            var body = new List<List<P>>();
            for (int i = 0; i < Word.Length; i++)
            {
                Glyph glyph = Cut(Word[i]);
                body.Clear();
                foreach (float[] line in glyph.Lines) body.Add(Place(line, x, unit, glyph.Wide, i));

                for (int k = 0; k < body.Count; k++)
                {
                    bool hole = k > 0;
                    Grow(body[k], hole, 1f, ref random, hair, rim);
                    if (!hole || Word[i] == 'D') Settle(body[k], hole, ref random, snow, snowShade, snowRim, chill);
                }
                Comb(body, 1f, ref random, roots, shine);
                x += (glyph.Wide + Gap) * unit;
            }

            var layers = new List<Layer> { shadow, rim, hair, roots, shine, chill, snowRim, snowShade, snow };
            AddFace(layers, unit, ref random);
            return layers;
        }

        /// <summary>A line of a letter where it stands in the picture, leaning, its corners round. y runs down from here on.</summary>
        private static List<P> Place(float[] line, float x, float unit, float wide, int index)
        {
            double lean = Lean[index] * Math.PI / 180.0;
            float cos = (float)Math.Cos(lean), sin = (float)Math.Sin(lean);
            var corners = new List<P>(line.Length / 2);
            for (int i = 0; i < line.Length; i += 2)
            {
                float px = (line[i] - wide * 0.5f) * unit, py = (50f - line[i + 1]) * unit;
                corners.Add(new P(x + wide * 0.5f * unit + px * cos - py * sin, FootLine - 50f * unit - Lift[index] + px * sin + py * cos));
            }
            return Smooth(corners, 13f, 4f);
        }

        private static P Outward(List<P> line, int i)
        {
            int n = line.Count;
            P along = P.Unit(line[(i + 1) % n] - line[(i + n - 1) % n]);
            return new P(along.Y, -along.X);
        }

        private static float Area(List<P> line)
        {
            float sum = 0f;
            for (int i = 0; i < line.Count; i++)
            {
                P a = line[i], b = line[(i + 1) % line.Count];
                sum += a.X * b.Y - b.X * a.Y;
            }
            return sum * 0.5f;
        }

        /// <summary>The outside of a letter runs one way round and its holes the other: outward is then always out of the hair.</summary>
        private static void Orient(List<P> line, bool hole)
        {
            if (Area(line) < 0f != hole) line.Reverse();
        }

        /// <summary>
        /// Tufts all along an edge, hanging: next to nothing on what looks up, slanting down the sides, and a
        /// proper fringe under what looks down. The rim is the same tufts a size larger.
        /// </summary>
        private static void Grow(List<P> line, bool hole, float shag, ref ArtRandom random, Layer hair, Layer rim)
        {
            Orient(line, hole);
            var tufts = new List<P>();
            var edge = new List<P>();
            int n = line.Count;
            int i = 0;
            float rimWide = hole ? 3.2f : 5.5f;
            while (i < n)
            {
                int wide = Math.Min(n - i, random.Range(2, 5));
                P a = line[i], b = line[(i + wide) % n];
                P oa = Outward(line, i), ob = Outward(line, (i + wide) % n);
                P o = P.Unit(oa + ob);

                // y runs down: 1 looks straight down
                float down = o.Y;
                float length = down < -0.5f ? 3f : down < 0.4f ? 8f + 4f * down : 13f;
                length *= shag * random.Range(0.55f, 1.4f) * (hole ? 0.55f : 1f) * (0.55f + 0.15f * wide);
                // Here and there a lock that got away
                if (!hole && down > -0.2f && random.Next() < 0.12f) length *= 1.5f;
                P way = P.Unit(o + new P(random.Range(-0.3f, 0.3f), down < -0.5f ? 0f : 0.95f));
                P tip = P.Mix(a, b, 0.55f) + way * length;
                // Bent a little, as hair is
                P belly = P.Mix(a, tip, 0.5f) + new P(-way.Y, way.X) * (length * 0.12f);

                tufts.Add(a);
                tufts.Add(belly);
                tufts.Add(tip);

                edge.Add(a + oa * rimWide);
                edge.Add(belly + P.Unit(oa + way) * rimWide);
                edge.Add(tip + way * (rimWide * 1.25f));
                i += wide;
            }
            hair.Lines.Add(Flat(tufts, 0f, 0f));
            rim.Lines.Add(Flat(edge, 0f, 0f));
        }

        /// <summary>Hair over the face of the letter, darker and lighter by turns, falling a little to one side and then the other.</summary>
        private static void Comb(List<List<P>> body, float size, ref ArtRandom random, Layer roots, Layer shine)
        {
            float left = float.MaxValue, right = float.MinValue, top = float.MaxValue, bottom = float.MinValue;
            foreach (P p in body[0])
            {
                left = Math.Min(left, p.X);
                right = Math.Max(right, p.X);
                top = Math.Min(top, p.Y);
                bottom = Math.Max(bottom, p.Y);
            }

            float across = 14.5f * size, apart = 13.5f * size;
            int rows = 0;
            for (float y = top + 8f; y < bottom; y += apart, rows++)
            {
                for (float x = left + (rows % 2) * across * 0.5f; x < right; x += across)
                {
                    var root = new P(x + random.Range(-4f, 4f), y + random.Range(-3f, 3f));
                    float pick = random.Next();
                    float length = random.Range(16f, 36f) * size, wide = random.Range(2f, 3.7f);
                    float sway = 0.35f * (float)Math.Sin(root.X * 0.045f + root.Y * 0.03f) + random.Range(-0.12f, 0.12f);
                    P way = P.Unit(new P(sway, 1f));
                    P tip = root + way * length;
                    if (Inside(body, root) < 5f || Inside(body, tip) < 1f) continue;

                    P side = new P(way.Y, -way.X);
                    P belly = P.Mix(root, tip, 0.35f) + side * (sway * 9f);
                    Layer layer = pick < 0.55f ? roots : shine;
                    if (pick > 0.93f) continue;
                    var lock_ = new List<P> { root, belly + side * (wide * 0.8f), tip, belly - side * wide };
                    if (Area(lock_) < 0f) lock_.Reverse();
                    layer.Lines.Add(Flat(lock_, 0f, 0f));
                }
            }
        }

        /// <summary>How far inside the letter a point is, in the picture's units; less than nothing outside it or in a hole.</summary>
        private static float Inside(List<List<P>> body, P p)
        {
            float nearest = float.MaxValue;
            bool inside = false;
            foreach (List<P> line in body)
            {
                for (int i = 0, j = line.Count - 1; i < line.Count; j = i++)
                {
                    P a = line[i], b = line[j];
                    if (a.Y > p.Y != b.Y > p.Y && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
                    nearest = Math.Min(nearest, P.Length(p - a));
                }
            }
            return inside ? nearest : -nearest;
        }

        /// <summary>
        /// Snow on every stretch of the edge that looks up: a heap with a lumpy top, thicker the longer the stretch,
        /// hanging over the front in drips.
        /// </summary>
        private static void Settle(List<P> line, bool hole, ref ArtRandom random, Layer snow, Layer shade, Layer rim, Layer chill)
        {
            const float up = -0.62f;
            int n = line.Count;
            int start = 0;
            while (start < n && Outward(line, start).Y < up) start++;
            if (start == n) return;

            for (int k = 0; k < n; k++)
            {
                int i = (start + k) % n;
                if (Outward(line, i).Y >= up) continue;

                int count = 0;
                while (k + count < n && Outward(line, (i + count) % n).Y < up) count++;
                k += count;
                float length = count * 4f;
                if (length < 22f) continue;

                // Heaps on the letters; on the ledges inside them only a dusting, or the gaps would close
                bool ledge = hole || line[i].Y > FootLine - 120f;
                float high = ledge ? 4f : Math.Min(18f, 4f + length * 0.13f);
                float deep = ledge ? 5f : high * 0.75f;

                var over = new List<P>();
                var under = new List<P>();
                float lump = random.Range(0f, 6f), drip = random.Range(0f, 6f), beat = random.Range(0.16f, 0.22f);
                for (int c = -1; c <= count; c++)
                {
                    P at = line[(i + c + n) % n];
                    float t = (c + 1f) / (count + 1f);
                    float heap = (float)Math.Pow(Math.Max(0f, 4f * t * (1f - t)), 0.5f);
                    float rise = high * heap * (1f + 0.2f * (float)Math.Sin(c * 0.31f + lump));
                    float wave = (float)Math.Sin(c * 4f * beat * 0.55f + drip) + 0.5f * (float)Math.Sin(c * 4f * beat * 1.27f + lump);
                    float hang = heap * (deep + high * 0.5f * Math.Max(-0.8f, wave));
                    over.Add(new P(at.X, at.Y - rise));
                    under.Add(new P(at.X, at.Y + hang + 1f));
                }

                // A little past the edge at both ends, the way it lies on a branch
                float lap = ledge ? 1f : 5f;
                snow.Lines.Add(Heap(over, under, 0f, 0f, lap));
                shade.Lines.Add(Heap(over, under, 1.2f, 3.6f, lap + 1f));
                rim.Lines.Add(Heap(over, under, 4.6f, 3.8f, lap + 4.5f));
                if (!ledge) chill.Lines.Add(Heap(over, under, 0f, 11f, lap));
            }
        }

        /// <summary>The heap's outline, its top moved up and its foot down by so much, and both ends out.</summary>
        private static float[] Heap(List<P> over, List<P> under, float up, float down, float ends)
        {
            var line = new List<P>(over.Count * 2);
            int last = over.Count - 1;
            // Every other point will do, but for the ends, which are round
            for (int i = 0; i <= last; i += i < 3 || i > last - 5 ? 1 : 2) line.Add(Out(over[i], i, last, -up, ends));
            for (int i = last; i >= 0; i -= i < 5 || i > last - 3 ? 1 : 2) line.Add(Out(under[i], i, last, down, ends));
            if (Area(line) < 0f) line.Reverse();
            return Flat(line, 0f, 0f);
        }

        private static P Out(P at, int i, int last, float down, float ends)
        {
            float near = Math.Min(i, last - i);
            float side = Math.Max(0f, 1f - near / 4f) * ends;
            return new P(at.X + (2 * i < last ? -side : side), at.Y + down);
        }

        /// <summary>What lives in the Q: two eyes and one good tooth in the dark, and the foot it stands on.</summary>
        private static void AddFace(List<Layer> layers, float unit, ref ArtRandom random)
        {
            int q = Word.IndexOf('Q');
            float x = SideRoom;
            for (int i = 0; i < q; i++) x += (Cut(Word[i]).Wide + Gap) * unit;
            Glyph glyph = Cut('Q');

            // The hollow goes under the hair, which hangs into it
            var hollow = new Layer { Name = "hollow", Top = Hollow, Bottom = Hollow };
            List<P> hole = Place(glyph.Lines[1], x, unit, glyph.Wide, q);
            Orient(hole, false);
            hollow.Lines.Add(Flat(hole, 0f, 0f));
            layers.Insert(2, hollow);

            var middle = new P(x + 52f * unit, FootLine - 50f * unit - Lift[q]);
            var white = new Layer { Name = "eyes and teeth", Top = EyeWhite, Bottom = EyeWhite };
            var dark = new Layer { Name = "pupils", Top = Hollow, Bottom = Hollow };
            var glint = new Layer { Name = "glints", Top = Snow, Bottom = Snow };
            white.Lines.Add(Oval(middle + new P(-18f, -16f), 16f, 19f));
            white.Lines.Add(Oval(middle + new P(19f, -18f), 18f, 22f));
            // A grin with a tooth gone
            white.Lines.Add(Around(middle, -27f, 13f, -14f, 19f, -14f, 32f, -25f, 25f));
            white.Lines.Add(Around(middle, -11f, 20f, 3f, 21f, 3f, 34f, -11f, 33f));
            white.Lines.Add(Around(middle, 15f, 20f, 29f, 13f, 27f, 25f, 15f, 32f));
            dark.Lines.Add(Oval(middle + new P(-13f, -11f), 7.5f, 9.5f));
            dark.Lines.Add(Oval(middle + new P(25f, -12f), 8.5f, 10.5f));
            glint.Lines.Add(Oval(middle + new P(-15.5f, -15f), 2.6f, 3.2f));
            glint.Lines.Add(Oval(middle + new P(22f, -16.5f), 3f, 3.6f));

            layers.Add(white);
            layers.Add(dark);
            layers.Add(glint);

            // The foot: the same hair, over the letter, with bare toes
            var leg = new List<P>();
            for (int i = 0; i < Leg.Length; i += 2) leg.Add(new P(x + Leg[i] * unit, FootLine - Leg[i + 1] * unit - Lift[q]));
            var shin = new List<List<P>> { Smooth(leg, 14f, 4f) };
            var hair = new Layer { Name = "leg", Top = HairTop, Bottom = HairBottom, TopY = 50f, BottomY = 226f };
            var rim = new Layer { Name = "leg rim", Top = Rim, Bottom = Rim };
            var roots = new Layer { Name = "leg roots", Top = RootTop, Bottom = RootBottom, TopY = 50f, BottomY = 226f };
            var shine = new Layer { Name = "leg shine", Top = ShineTop, Bottom = ShineBottom, TopY = 50f, BottomY = 226f };
            var toes = new Layer { Name = "toes", Top = Sole, Bottom = Sole };
            var toeRim = new Layer { Name = "toe rim", Top = Rim, Bottom = Rim };
            Grow(shin[0], false, 0.6f, ref random, hair, rim);
            Comb(shin, 0.6f, ref random, roots, shine);
            for (int i = 0; i < Toes.Length; i += 3)
            {
                var toe = new P(x + Toes[i] * unit, FootLine - Toes[i + 1] * unit - Lift[q]);
                toeRim.Lines.Add(Oval(toe, Toes[i + 2] + 4f, Toes[i + 2] + 5f));
                toes.Lines.Add(Oval(toe, Toes[i + 2], Toes[i + 2] + 1f));
            }
            layers.Add(rim);
            layers.Add(hair);
            layers.Add(roots);
            layers.Add(shine);
            layers.Add(toeRim);
            layers.Add(toes);
        }

        /// <summary>A shape by its corners from a middle, x and y by turns.</summary>
        private static float[] Around(P middle, params float[] corners)
        {
            for (int i = 0; i < corners.Length; i += 2)
            {
                corners[i] += middle.X;
                corners[i + 1] += middle.Y;
            }
            return corners;
        }

        private static float[] Oval(P middle, float wide, float high)
        {
            const int sides = 14;
            var line = new float[sides * 2];
            for (int i = 0; i < sides; i++)
            {
                double turn = 2.0 * Math.PI * i / sides;
                line[2 * i] = middle.X + wide * (float)Math.Cos(turn);
                line[2 * i + 1] = middle.Y + high * (float)Math.Sin(turn);
            }
            return line;
        }

        private static float[] Flat(List<P> line, float right, float down)
        {
            var flat = new float[line.Count * 2];
            for (int i = 0; i < line.Count; i++)
            {
                flat[2 * i] = Math.Max(0f, Math.Min(Width, line[i].X + right));
                flat[2 * i + 1] = Math.Max(0f, Math.Min(Height, line[i].Y + down));
            }
            return flat;
        }
    }
}
