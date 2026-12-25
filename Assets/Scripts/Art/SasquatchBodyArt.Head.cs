using System;

namespace Shredsquatch.Art
{
    // The head: a crested skull in fur, a bare face let into it, a jaw that opens, and the eyes
    public static partial class SasquatchBodyArt
    {
        /// <summary>Where an eye is from the middle of the head (the other is its mirror image), and its size.</summary>
        public static readonly Vec3 Eye = new Vec3(0.104f, 0.046f, 0.246f);
        public const float EyeRadius = 0.046f;

        private static readonly BodyLoft SkullLoft = new BodyLoft
        {
            Sides = 18, CapRings = 1, StartCap = 0.05f, EndCap = 0.04f,
            Rings = new[]
            {
                new BodySection(-0.225f, 0.150f, 0.160f, 0f, -0.030f),
                new BodySection(-0.140f, 0.225f, 0.215f, 0f, -0.025f),
                new BodySection(-0.040f, 0.268f, 0.262f, 0f, -0.020f),
                new BodySection(0.060f, 0.280f, 0.285f, 0f, -0.025f),
                new BodySection(0.140f, 0.262f, 0.280f, 0f, -0.040f),
                new BodySection(0.215f, 0.210f, 0.250f, 0f, -0.060f),
                new BodySection(0.280f, 0.140f, 0.205f, 0f, -0.080f),
                new BodySection(0.330f, 0.080f, 0.150f, 0f, -0.095f),       // the crest
            }
        };

        // The upper lip's edge at x: a scowl, its corners down
        private static float LipLine(float x) => -0.168f - 1.1f * x * x;

        private static float Bump(float at, float middle, float size)
        {
            float d = (at - middle) / size;
            return MathF.Exp(-d * d);
        }

        // How far forward the face is: the skull's own front, with a heavy brow that is lowest in the middle, the
        // hollows of the eyes under it, cheekbones, the bridge of the nose and a muzzle
        private static float FaceAt(float x, float y)
        {
            BodySection ring = RiderBodyArt.At(SkullLoft, y, 1f);
            float side = MathF.Min(0.96f, MathF.Abs(x) / ring.A);
            float z = ring.Cz + ring.B * MathF.Sqrt(1f - side * side) + 0.010f;
            float ax = MathF.Abs(x);
            float brow = 0.112f + 0.30f * ax - 0.55f * ax * ax;
            z += 0.082f * Bump(y, brow, 0.040f) * (1f - Smooth(0.15f, 0.235f, ax));
            z -= 0.022f * Bump(ax, 0.106f, 0.052f) * Bump(y, 0.040f, 0.045f);
            z += 0.034f * Bump(ax, 0.165f, 0.050f) * Bump(y, -0.030f, 0.040f);
            z += 0.050f * Bump(x, 0f, 0.038f) * Smooth(0.13f, 0.02f, y) * Smooth(-0.16f, -0.06f, y);
            float muzzle = MathF.Pow(MathF.Abs(x) / 0.158f, 4f) + MathF.Pow(MathF.Abs(y + 0.150f) / 0.105f, 3f);
            z += 0.175f * MathF.Exp(-muzzle) * Smooth(0.02f, -0.09f, y) ;
            return z;
        }

        /// <summary>
        /// How far forward the closed mouth is at x, lips, muzzle and cheeks alike: what the film's grin is laid on
        /// (SasquatchFilmArt). The tusks stand out through it.
        /// </summary>
        public static float MouthFront(float x)
        {
            float t = MathF.Min(1f, MathF.Abs(x) / 0.172f);
            float muzzle = 0.225f + 0.170f * MathF.Sqrt(1f - MathF.Pow(t, 2.4f));
            return MathF.Max(muzzle, MathF.Max(FaceAt(x, -0.06f), FaceAt(x, -0.02f)));
        }

        private static float Smooth(float from, float to, float at)
        {
            float t = Math.Clamp((at - from) / (to - from), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        // Half the bare face's width at a height: a mask wide at the cheeks, round over the brow
        private static float MaskWidth(float y)
        {
            if (y > 0.10f) return 0.215f * MathF.Sqrt(MathF.Max(0.05f, 1f - 0.45f * MathF.Pow((y - 0.10f) / 0.080f, 2f)));
            return 0.215f - 0.055f * Smooth(0.02f, -0.19f, y);
        }

        private static BodyMesh Head()
        {
            var s = new FurSculptor(71);
            FurSculptor.Sheet skull = s.Loft(SkullLoft, (p, round) => Fur(0.10f + 0.42f * (1f - Behind(round)), 0.4f - p.Y));

            // The skull gives way behind the eyes
            s.PushPair(skull, V(0.13f, 0.045f, 0.23f), V(0.11f, 0.075f, 0.12f), V(0f, 0f, -0.075f));

            // The face, from the brow's top edge down over the upper lip and back into the mouth
            const int columns = 14, rows = 15;
            s.Patch(columns, rows, (across, up) =>
            {
                float t = 2f * across - 1f;
                float x = MathF.Sign(t) * MathF.Pow(MathF.Abs(t), 0.92f);
                if (up < 2.5f / rows)
                {
                    // Under the lip and back: rows 0 and 1 are in the dark, row 2 is the lip's own underside
                    int row = (int)(up * rows + 0.5f);
                    float in1 = x * (row == 0 ? 0.118f : row == 1 ? 0.140f : 0.156f), lip = LipLine(in1);
                    float z = FaceAt(in1, lip + 0.02f);
                    if (row == 0) return (V(in1, lip + 0.030f, 0.13f), new Vec2(SasquatchCoat.Maw, 0.5f));
                    if (row == 1) return (V(in1, lip + 0.004f, z - 0.050f), new Vec2(SasquatchCoat.Maw, 0.5f));
                    return (V(in1, lip - 0.010f, z - 0.014f), new Vec2(SasquatchCoat.Lip, 0.5f));
                }
                float h = (up * rows - 3f) / (rows - 3f);
                float low = LipLine(x * 0.158f) + 0.006f, y = low + (0.180f - low) * h;
                float wide = x * MaskWidth(y);
                float edge = MathF.Pow(MathF.Abs(x), 8f) + (h > 0.88f ? (h - 0.88f) * 12f : 0f);
                float front = FaceAt(wide, y);
                // The edge goes in under the fur
                var point = V(wide, y, front - 0.035f * MathF.Min(1f, edge));
                if (h < 0.01f) return (point, new Vec2(SasquatchCoat.Lip, 0.5f));

                // Dark in the hollows of the eyes and under the brow, light on what stands out
                float ax = MathF.Abs(wide);
                float light = 0.50f + 0.30f * Bump(y, 0.135f + 0.2f * ax, 0.035f) + 0.35f * Bump(ax, 0.16f, 0.05f) * Bump(y, -0.03f, 0.05f)
                    + 0.38f * Bump(y, -0.135f, 0.05f) - 0.85f * Bump(ax, 0.106f, 0.065f) * Bump(y, 0.040f, 0.048f) - 0.45f * edge;
                return (point, Hide(light, -y));
            });

            // Behind the teeth: the dark of the throat
            s.Patch(6, 3, (across, up) =>
            {
                float x = (2f * across - 1f) * 0.150f, y = -0.285f + 0.150f * up;
                float z = 0.175f - 1.6f * x * x;
                return (V(x, y, z), new Vec2(SasquatchCoat.Maw, 0.5f));
            });

            Nose(s);
            for (int side = -1; side <= 1; side += 2) Lids(s, side);
            for (int side = -1; side <= 1; side += 2) Ear(s, side);

            // The upper teeth stand behind the lip: small ones, and a fang on either side
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * 0.0275f;
                s.Horn(V(x, LipLine(x) + 0.012f, FaceAt(x, LipLine(x) + 0.02f) - 0.034f), V(0f, -1f, 0f), V(0f, 0f, 0f), 0.040f, 0.0165f, 6, 2, SasquatchCoat.Ivory);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.093f;
                s.Horn(V(x, LipLine(x) + 0.014f, FaceAt(x, LipLine(x) + 0.02f) - 0.034f), V(side * 0.05f, -1f, 0.05f), V(0f, 0f, -0.12f), 0.066f, 0.0165f, 6, 3, SasquatchCoat.Ivory);
            }
            s.Settle();

            // Brows that would do for a moustache
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = 0.022f + 0.042f * i, y = 0.128f + 0.34f * x;
                    var at = V(side * x, y, FaceAt(x, y) + 0.004f);
                    s.Lock(at, V(side * x * 1.6f, 0.55f, 1f), V(side * 0.9f, 0.60f - 0.06f * i, 0.10f), 0.105f, 0.066f, 0.050f, 0.10f * SasquatchCoat.FurEnd, 0.35f);
                }
            }

            // The fur round the face, then the crest back over the head, then what hangs down the nape
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float y = 0.165f - 0.062f * i, x = MaskWidth(y) * 0.97f;
                    s.Lock(V(side * x, y, FaceAt(x, y) - 0.022f), V(side * 1f, 0.1f, 0.75f), V(side * 0.40f, -1f, -0.10f),
                        0.125f + 0.012f * i, 0.088f, i < 3 ? 0.018f : 0.034f, 0.46f * SasquatchCoat.FurEnd, 0.4f + 0.09f * i);
                }
            }
            for (int i = 0; i < 7; i++)
            {
                float x = -0.105f + 0.035f * i;
                s.Lock(V(x, 0.192f - 0.7f * x * x, FaceAt(x, 0.185f) - 0.012f), V(x, 0.9f, 0.6f), V(x * 2.2f, 0.62f, -0.75f), 0.170f, 0.095f, 0.026f, 0.16f * SasquatchCoat.FurEnd, 0.2f);
            }
            for (int i = 0; i < 6; i++) s.Lock(V((i % 2 - 0.5f) * 0.045f, 0.315f - 0.004f * i * i, 0.045f - 0.062f * i), V(0f, 1f, 0.05f - 0.10f * i), V(0f, -0.05f, -1f), 0.165f, 0.105f, 0.042f, 0.08f * SasquatchCoat.FurEnd, 0.1f * i);
            s.Locks(skull, 5.5f, 9, 0.20f, 0.80f, 0.19f, 0.12f, 0.022f, -1);
            s.Locks(skull, 3.6f, 7, 0.31f, 0.69f, 0.21f, 0.13f, 0.045f, -1);
            s.Locks(skull, 1.9f, 9, 0.19f, 0.81f, 0.21f, 0.13f, 0.055f, -1);
            return s.Mesh;
        }

        // Broad, flat and black, with two holes in it
        private static void Nose(FurSculptor s)
        {
            const float y = -0.072f, z = 0.352f;
            FurSculptor.Sheet nose = s.Loft(new BodyLoft
            {
                Sides = 12, CapRings = 1, StartCap = 0.018f, EndCap = 0.022f, Power = 2.3f,
                Rings = new[]
                {
                    new BodySection(y - 0.020f, 0.050f, 0.046f, 0f, z - 0.004f),
                    new BodySection(y, 0.056f, 0.050f, 0f, z),
                    new BodySection(y + 0.018f, 0.044f, 0.044f, 0f, z - 0.004f),
                }
            }, (p, round) => new Vec2(SasquatchCoat.Nose, 0.08f + 0.42f * Smooth(y - 0.03f, y + 0.035f, p.Y)));
            s.PushPair(nose, V(0.024f, y - 0.022f, z + 0.044f), V(0.013f, 0.014f, 0.022f), V(0f, 0.006f, -0.026f));
        }

        // Lids like a shutter half down: lowest at the nose, which is a scowl, and a rim under the eye
        private static void Lids(FurSculptor s, int side)
        {
            const float r = EyeRadius * 1.13f;
            Vec3 On(float round, float up, float size)
            {
                float a = round * MathF.PI / 180f, e = up * MathF.PI / 180f;
                return V(side * Eye.X + size * MathF.Sin(a) * MathF.Cos(e), Eye.Y + size * MathF.Sin(e), Eye.Z + size * MathF.Cos(a) * MathF.Cos(e));
            }
            s.Patch(7, 3, (across, up) =>
            {
                float round = -100f + 200f * across, outward = round * side / 100f;
                float edge = 25f * MathF.Cos(round * MathF.PI / 215f) - 1f + 13f * outward;
                bool rim = up < 0.01f;
                return (On(round, rim ? edge - 4f : edge + (88f - edge) * up * up, rim ? EyeRadius * 0.98f : r), rim ? new Vec2(SasquatchCoat.Lip, 0.5f) : Hide(0.16f + 0.25f * up, 0f));
            });
            s.Patch(6, 3, (across, up) =>
            {
                float round = -95f + 190f * across;
                bool rim = up > 0.99f;
                float edge = 3f - 27f * MathF.Cos(round * MathF.PI / 215f);
                return (On(round, rim ? edge + 4f : -92f + (edge + 92f) * up * 1.5f, rim ? EyeRadius * 0.98f : r), rim ? new Vec2(SasquatchCoat.Lip, 0.5f) : Hide(0.10f + 0.2f * up, 0f));
            });
        }

        // Small round ears, low at the sides, where a strap goes over them
        private static void Ear(FurSculptor s, int side)
        {
            s.Loft(new BodyLoft
            {
                Sides = 10, CapRings = 1, StartCap = 0.030f, EndCap = 0.032f,
                Rings = new[]
                {
                    new BodySection(-0.028f, 0.030f, 0.046f),
                    new BodySection(0.012f, 0.032f, 0.056f),
                }
            }, (p, round) =>
            {
                // The hollow of it faces ahead and out
                bool inside = p.Z > -0.01f && Bump(p.X * side, 0.03f, 0.05f) > 0.2f && MathF.Abs(p.Y) < 0.045f;
                return inside ? Hide(0.15f + 9f * MathF.Abs(p.Y), 0f) : Hide(0.72f, 0f);
            }, p =>
            {
                float x = p.X, z = p.Z;
                if (z > 0f) z *= 0.35f;                                    // dished in front
                float out1 = 0.312f + x + 0.35f * z;
                return V(side * out1, -0.035f + p.Y * 1.15f, -0.035f - x * 0.6f + z);
            }, side < 0);
        }

        // From its hinge: a wide underlip pushed out ahead of the upper one, two tusks that stand up outside the
        // mouth, a tongue, and a beard
        private static BodyMesh Jaw()
        {
            var s = new FurSculptor(73);
            Vec3 h = JawHinge;
            Vec3 At(float x, float y, float z) => V(x - h.X, y - h.Y, z - h.Z);

            // Rings from under the chin up to the lip, over it and down inside to the floor of the mouth
            const int sides = 14;
            float[] ys = { -0.348f, -0.325f, -0.285f, -0.240f, -0.206f, -0.194f, -0.200f, -0.240f };
            float[] wide = { 0.012f, 0.105f, 0.142f, 0.158f, 0.162f, 0.152f, 0.138f, 0.118f };
            float[] deep = { 0.010f, 0.090f, 0.126f, 0.146f, 0.154f, 0.146f, 0.130f, 0.108f };
            const float middle = 0.228f;
            s.Patch(sides, ys.Length, (across, up) =>
            {
                float a = 2f * MathF.PI * (across - 0.5f);
                int i = (int)(up * ys.Length + 0.5f);
                if (i == ys.Length) return (At(0f, -0.232f, middle + 0.02f), new Vec2(SasquatchCoat.Tongue, 0.5f));
                float sin = MathF.Sin(a), cos = MathF.Cos(a);
                float x = wide[i] * MathF.Sign(sin) * MathF.Pow(MathF.Abs(sin), 0.86f), z = middle + deep[i] * MathF.Sign(cos) * MathF.Pow(MathF.Abs(cos), 0.86f);
                float y = ys[i];
                if (i >= 4) y += LipLine(x) - LipLine(0f) + (i < 7 ? 0.010f * Bump(MathF.Abs(x), 0.085f, 0.03f) : 0f);
                // Behind the corners of the mouth it is cheek, up into the skull: a mouth ends somewhere
                float cheek = i >= 3 ? Smooth(0.42f, 0.05f, cos) : 0f;
                y += cheek * (i == 3 ? 0.030f : 0.062f);
                x *= 1f - 0.10f * cheek;
                Vec2 uv = i < 4 || cheek > 0.5f ? Hide(0.25f + 0.17f * MathF.Min(i, 3) + 0.15f * Bump(x, 0f, 0.05f), -y) : i < 6 ? new Vec2(SasquatchCoat.Lip, 0.5f) : new Vec2(i == 6 ? SasquatchCoat.Maw : SasquatchCoat.Tongue, 0.4f);
                return (At(x, y, z), uv);
            });

            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 0.030f;
                s.Horn(At(x, LipLine(x) - 0.044f, 0.352f), V(0f, 1f, 0f), V(0f, 0f, 0f), 0.036f, 0.0145f, 5, 2, SasquatchCoat.Ivory);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                s.Horn(At(side * 0.082f, -0.212f, 0.348f), V(side * 0.22f, 1f, 0.16f), V(side * 0.10f, 0f, -0.06f), 0.098f, 0.0215f, 7, 4, SasquatchCoat.Ivory);
            }
            s.Settle();

            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 7; i++)
                {
                    float a = (i - 3f) * (row == 0 ? 0.52f : 0.46f), sin = MathF.Sin(a), cos = MathF.Cos(a);
                    float r = row == 0 ? 0.124f : 0.095f, y = row == 0 ? -0.288f : -0.322f;
                    s.Lock(At(r * 1.06f * sin, y, middle + r * cos), V(sin, -0.35f, cos), V(sin * 0.25f, -1f, 0.18f * cos), 0.135f, 0.085f, 0.022f,
                        (0.62f + 0.1f * row) * SasquatchCoat.FurEnd, 0.3f + 0.2f * row);
                }
            }
            return s.Mesh;
        }

        // Both in one: balls that look ahead and a little at each other
        private static BodyMesh Eyes()
        {
            var both = new BodyMesh();
            for (int side = -1; side <= 1; side += 2)
            {
                BodyMesh ball = RiderBodyArt.Sphere(EyeRadius, 12, 7);
                int first = both.Vertices.Count;
                for (int i = 0; i < ball.Vertices.Count; i++)
                {
                    Vec3 v = ball.Vertices[i];
                    both.Vertices.Add(v + V(side * Eye.X, Eye.Y, Eye.Z));
                    both.Normals.Add(ball.Normals[i]);
                    // The picture is laid on from in front; what is behind is never seen
                    both.Uvs.Add(new Vec2(0.5f + 0.5f * (v.X / EyeRadius + side * 0.14f) * 0.96f, 0.5f + 0.5f * (v.Y / EyeRadius + 0.04f) * 0.96f));
                }
                foreach (int index in ball.Triangles) both.Triangles.Add(first + index);
            }
            return both;
        }
    }
}
