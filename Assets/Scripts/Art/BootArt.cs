using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The snowboard boot every outfit wears but the toy soldier: a stiff shell with a rubber outsole, a
    /// tongue under criss-crossed laces and a strap round the heel, and above it a padded shaft. The
    /// shell never moves in its binding while the shin leans every way over it, so the shaft is a model
    /// of its own on the shin, and turns in the shell's collar on a ball round the ankle.
    /// </summary>
    /// <remarks>
    /// The shell is in the Foot socket's space: the ankle, +Z from heel to toe, the board's top SoleDepth
    /// (RiderBodyArt) down. It stands on the binding's plate, BindingArt.PlateThickness above that. The
    /// shaft is in the Shin socket's space: +Y down from the knee, +Z towards the kneecap. The parts wear
    /// GearLook's materials: the boots' own colour, and a trim made from it for rubber, tongue and laces.
    /// </remarks>
    public static class BootArt
    {
        /// <summary>The parts by name.</summary>
        public const string BootPart = "Boot", TrimPart = "BootTrim";

        /// <summary>How far below the ankle the outsole ends.</summary>
        public const float SoleY = -RiderBodyArt.SoleDepth + BindingArt.PlateThickness;

        /// <summary>The ball round the ankle on which the shaft turns inside the shell's collar.</summary>
        public const float BallRadius = 0.056f;

        /// <summary>
        /// What an outfit wears at the end of its shins (a flared hem, a fur cuff, a leg warmer) is modelled
        /// down to the ankle; over a shaft it goes this much higher up the leg, and this much wider.
        /// </summary>
        public const float CuffLift = 0.1f, CuffWiden = 1.12f;

        // The shell is a row of cross-sections that fan out round the bend of the foot: across it at the
        // toes, level at the collar. Each runs from a point under or behind the foot to one on its front.
        private readonly struct Section
        {
            public readonly float BackZ, BackY, FrontZ, FrontY, Half, BackPower, FrontPower;

            public Section(float backZ, float backY, float frontZ, float frontY, float half, float backPower, float frontPower)
            {
                BackZ = backZ;
                BackY = backY;
                FrontZ = frontZ;
                FrontY = frontY;
                Half = half;
                BackPower = backPower;      // 2 is round, more is squarer
                FrontPower = frontPower;
            }

            // One step along a smooth curve through four neighbours, from b (0) to c (1)
            public static Section Between(in Section a, in Section b, in Section c, in Section d, float t)
            {
                return new Section(
                    Curve(a.BackZ, b.BackZ, c.BackZ, d.BackZ, t), Curve(a.BackY, b.BackY, c.BackY, d.BackY, t),
                    Curve(a.FrontZ, b.FrontZ, c.FrontZ, d.FrontZ, t), Curve(a.FrontY, b.FrontY, c.FrontY, d.FrontY, t),
                    Curve(a.Half, b.Half, c.Half, d.Half, t), Curve(a.BackPower, b.BackPower, c.BackPower, d.BackPower, t),
                    Curve(a.FrontPower, b.FrontPower, c.FrontPower, d.FrontPower, t));
            }

            private static float Curve(float a, float b, float c, float d, float t)
            {
                return b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));
            }
        }

        private static readonly Section[] Shell =
        {
            new Section(0.170f, -0.058f, 0.169f, -0.034f, 0.022f, 2.6f, 2.2f),    // 0 the toe's end
            new Section(0.160f, -0.066f, 0.153f, -0.013f, 0.042f, 3f, 2.4f),
            new Section(0.130f, -0.066f, 0.122f, -0.001f, 0.055f, 4f, 2.4f),    // 2 over the toes
            new Section(0.090f, -0.066f, 0.090f, 0.007f, 0.057f, 4f, 2.3f),
            new Section(0.045f, -0.066f, 0.070f, 0.022f, 0.054f, 4f, 2.2f),     // 4 the instep
            new Section(-0.010f, -0.066f, 0.063f, 0.039f, 0.053f, 3.4f, 2.2f),
            new Section(-0.070f, -0.064f, 0.063f, 0.053f, 0.054f, 2.8f, 2.2f),  // 6 the heel's foot
            new Section(-0.107f, -0.040f, 0.065f, 0.063f, 0.056f, 2.4f, 2.2f),
            new Section(-0.100f, 0.002f, 0.067f, 0.070f, 0.058f, 2.2f, 2.2f),   // 8 the back of the heel
            new Section(-0.079f, 0.040f, 0.069f, 0.075f, 0.061f, 2.1f, 2.1f)    // 9 the collar
        };

        /// <summary>The stations a point on the shell can be asked for at, from the toe's end to the collar.</summary>
        internal const float CollarStation = 9f;

        // The big toe is on the inside of the foot: the shell bends that way over its front half
        private const float ToeBend = 0.008f;

        // The shaft from its top to the ankle, down the shin: height below the knee, across and deep
        private const float Knee = RiderProportions.ShinLength;
        private const float ShaftTop = Knee - 0.150f;

        private const float Crease = 55f;
        private static readonly ArtColor ShellColor = new ArtColor(0.2f, 0.16f, 0.12f);
        private static readonly ArtColor TrimColor = new ArtColor(0.45f, 0.42f, 0.38f);

        /// <summary>One boot's shell, without its shaft; the right one is the left one's mirror image.</summary>
        public static ArtModel Build(bool left)
        {
            var b = new ModelBuilder(left ? "BootLeft" : "BootRight");
            AddShell(b, left);
            return b.Build();
        }

        /// <summary>
        /// Both shells in one model in the Board socket's space, where the feet stand in their bindings and
        /// never move: half as much to draw as one on each foot.
        /// </summary>
        public static ArtModel BuildPair()
        {
            var b = new ModelBuilder("Boots");
            for (int i = 0; i < 2; i++)
            {
                b.Push();
                BindingArt.ToFoot(b, i == 0);
                AddShell(b, i == 0);
                b.Pop();
            }
            return b.Build();
        }

        /// <summary>An outfit's own shin gear (a hem, a fur cuff) moved up and widened to lie over the shaft.</summary>
        public static ArtModel OverTheBoot(ArtModel cuff)
        {
            var over = new ArtModel { Name = cuff.Name };
            foreach (ArtPart part in cuff.Parts)
            {
                ArtPart moved = part.CopyFinish();
                moved.CarryUvs(part, 0, part.Vertices.Count);
                for (int i = 0; i < part.Vertices.Count; i++)
                {
                    Vec3 v = part.Vertices[i], n = part.Normals[i];
                    moved.Vertices.Add(new Vec3(v.X * CuffWiden, v.Y - CuffLift, v.Z * CuffWiden));
                    moved.Normals.Add(new Vec3(n.X / CuffWiden, n.Y, n.Z / CuffWiden).Normalized());
                }
                over.Parts.Add(moved);
            }
            return over;
        }

        /// <summary>
        /// The padded shaft round the end of the shin, the same for both legs. girth is how much thicker than
        /// the plain body the outfit's shins are (RiderOutfitArt.Girth): the shaft goes over the trousers.
        /// </summary>
        public static ArtModel BuildShaft(float girth)
        {
            var b = new ModelBuilder("BootShaft");
            Paint(b, false);

            float wide = MathF.Max(1f, girth * 0.93f);
            const int Sides = 12;
            var rows = new[]
            {
                // The ball in the shell's collar, then up the leg to the padded rim
                ShaftRing(Knee + 0.038f, 0.041f, 0.041f, 0f, Sides),
                ShaftRing(Knee + 0.018f, 0.053f, 0.053f, 0f, Sides),
                ShaftRing(Knee - 0.012f, 0.0565f, 0.056f, 0f, Sides),
                ShaftRing(Knee - 0.070f, 0.0585f * wide, 0.061f * wide, -0.002f, Sides),
                ShaftRing(Knee - 0.128f, 0.063f * wide, 0.068f * wide, -0.004f, Sides)
            };
            ArtSheet.Skin(b, rows, true);

            // The rim: a soft roll in the trim's colour, closed in to the leg
            Paint(b, true);
            var rim = new[]
            {
                rows[rows.Length - 1],
                ShaftRing(ShaftTop + 0.012f, 0.0665f * wide, 0.0715f * wide, -0.004f, Sides),
                ShaftRing(ShaftTop - 0.003f, 0.061f * wide, 0.065f * wide, -0.004f, Sides),
                ShaftRing(ShaftTop + 0.004f, 0.049f * wide, 0.050f * wide, -0.003f, Sides)
            };
            ArtSheet.Skin(b, rim, true);

            // Its tongue and laces up the front
            Func<float, float, float, Vec3> skin = (s, angle, off) => ShaftPoint(s, angle, off, wide);
            Tongue(b, skin, 0.10f, 1f, 2, 25f, true);
            for (int i = 0; i < 2; i++) Lace(b, skin, 0.33f + 0.36f * i, 0.30f, 33f, true);
            return b.Build();
        }

        /// <summary>
        /// A point on the left boot's shell, off metres out of it. station counts along the sections from the
        /// toe's end (0) to the collar (CollarStation), angle goes round in degrees: 0 on the front, 90 on
        /// the inside (+X), 180 underneath or behind, -90 on the outside.
        /// </summary>
        internal static Vec3 ShellPoint(float station, float angle, float off)
        {
            Vec3 p = ShellSkin(station, angle);
            if (off == 0f) return p;

            // The two ways along the skin, looked up a little to either side
            const float Step = 0.05f, Turn = 2f;
            Vec3 round = ShellSkin(station, angle + Turn) - ShellSkin(station, angle - Turn);
            Vec3 along = ShellSkin(MathF.Min(station + Step, CollarStation), angle) - ShellSkin(MathF.Max(station - Step, 0f), angle);
            Vec3 normal = Vec3.Cross(round, along);
            return normal.Length > 1e-12f ? p + normal.Normalized() * off : p;
        }

        private static void Paint(ModelBuilder b, bool trim)
        {
            if (trim) b.Paint(TrimPart, TrimColor, 0.25f).Soft(Crease);
            else b.Paint(BootPart, ShellColor, 0.3f).Soft(Crease);
        }

        #region Shell

        private static void AddShell(ModelBuilder b, bool left)
        {
            b.Push();
            if (!left) b.Scale(-1f, 1f, 1f);

            // The skin, from the toes round the bend of the ankle to the collar. What the outsole covers is
            // left out: the sole's rim stands higher than where the skin ends.
            Paint(b, false);
            const int Sides = 14;
            int last = Shell.Length - 1;
            var skin = new Vec3[last + 1][];
            for (int i = 0; i <= last; i++) skin[i] = Ring(i, Sides);
            for (int i = 0; i < last; i++)
            {
                for (int j = 0; j < Sides; j++)
                {
                    float middle = MathF.Abs((j + 0.5f) * 360f / Sides - 180f);
                    if (i < 6 && middle < 30f) continue;
                    int k = (j + 1) % Sides;
                    ArtSheet.Quad(b, skin[i][k], skin[i][j], skin[i + 1][j], skin[i + 1][k]);
                }
            }
            Vec3 toe = (ShellSkin(0f, 0f) + ShellSkin(0f, 180f)) * 0.5f + new Vec3(0f, 0f, 0.004f);
            for (int j = 0; j < Sides; j++) ArtSheet.Face(b, skin[0][(j + 1) % Sides], skin[0][j], toe);

            Paint(b, true);
            Collar(b, skin[last], Sides);
            Outsole(b);

            // The tongue lies up the front from behind the toe strap; the laces cross over it
            Tongue(b, ShellPoint, 2.7f, CollarStation, 5, 24f, false);
            Lace(b, ShellPoint, 3.45f, 0.95f, 33f, false);
            Lace(b, ShellPoint, 7.45f, 1.7f, 33f, false);

            // The strap that pulls the heel in: round the back, from one side of the instep to the other
            const int Steps = 7;
            var low = new Vec3[Steps + 1];
            var lowIn = new Vec3[Steps + 1];
            var high = new Vec3[Steps + 1];
            var highIn = new Vec3[Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                float t = (float)i / Steps, angle = 62f + 236f * t, half = 0.42f + 0.16f * MathF.Sin(MathF.PI * t);
                low[i] = ShellPoint(7.55f - half, angle, 0.0035f);
                high[i] = ShellPoint(7.55f + half, angle, 0.0035f);
                lowIn[i] = ShellPoint(7.55f - half - 0.05f, angle, -0.001f);
                highIn[i] = ShellPoint(7.55f + half + 0.05f, angle, -0.001f);
            }
            ArtSheet.Skin(b, new[] { lowIn, low, high, highIn }, false, true);
            b.Pop();
        }

        private static Vec3[] Ring(float station, int sides)
        {
            var ring = new Vec3[sides];
            for (int j = 0; j < sides; j++) ring[j] = ShellSkin(station, j * 360f / sides);
            return ring;
        }

        private static Vec3 ShellSkin(float station, float angle)
        {
            int last = Shell.Length - 1, i = Math.Clamp((int)station, 0, last - 1);
            Section s = Section.Between(Shell[Math.Max(i - 1, 0)], Shell[i], Shell[i + 1], Shell[Math.Min(i + 2, last)], station - i);

            float radians = angle * (MathF.PI / 180f), sin = MathF.Sin(radians), cos = MathF.Cos(radians);
            float power = 2f / (cos < 0f ? s.BackPower : s.FrontPower);
            float across = MathF.Sign(sin) * MathF.Pow(MathF.Abs(sin), power), front = MathF.Sign(cos) * MathF.Pow(MathF.Abs(cos), power);
            float z = 0.5f * (s.FrontZ + s.BackZ + (s.FrontZ - s.BackZ) * front);
            float y = 0.5f * (s.FrontY + s.BackY + (s.FrontY - s.BackY) * front);
            return new Vec3(s.Half * across + Bend(z), y, z);
        }

        private static float Bend(float z)
        {
            float t = Math.Clamp((z - 0.02f) / 0.15f, 0f, 1f);
            return ToeBend * t * t;
        }

        // The collar's padded rim, and the way down inside it to the ball
        private static void Collar(ModelBuilder b, Vec3[] edge, int sides)
        {
            var up = new Vec3(0f, 1f, 0f);
            var rows = new Vec3[3][];
            for (int r = 0; r < rows.Length; r++) rows[r] = new Vec3[sides];
            for (int j = 0; j < sides; j++)
            {
                // Round in from the skin's last ring towards the leg
                var out_ = new Vec3(edge[j].X, 0f, edge[j].Z);
                Vec3 away = out_.Normalized();
                rows[0][j] = edge[j];
                rows[1][j] = edge[j] + away * 0.001f + up * 0.009f;
                rows[2][j] = edge[j] + away * -0.012f + up * 0.006f;
            }
            ArtSheet.Skin(b, rows, true, true);

            // The liner, down behind the ball: with the knee far over the toes one looks in there
            var floor = new Vec3(0f, -0.012f, -0.015f);
            for (int j = 0; j < sides; j++) ArtSheet.Face(b, rows[2][j], rows[2][(j + 1) % sides], floor);
        }

        // Rubber under the whole foot, its rim drawn a little way up the shell
        private static void Outsole(ModelBuilder b)
        {
            const int Side = 8;
            var foot = new Vec3[2 * Side];
            var rim = new Vec3[2 * Side];
            var inner = new Vec3[2 * Side];
            for (int i = 0; i < 2 * Side; i++)
            {
                // Round from the toe down the outside (-X) to the heel and back up the inside
                float a = 2f * MathF.PI * (i + 0.5f) / (2 * Side), sin = MathF.Sin(a), cos = MathF.Cos(a);
                float z = 0.033f + 0.145f * MathF.Sign(cos) * MathF.Pow(MathF.Abs(cos), 0.72f);
                float half = SoleHalf(z) * MathF.Pow(MathF.Abs(sin), 0.45f);
                float x = -MathF.Sign(sin) * half + Bend(z);
                Vec3 middle = new Vec3(Bend(z), 0f, 0.033f + (z - 0.033f) * 0.7f), at = new Vec3(x, 0f, z);
                Vec3 out_ = (at - middle).Normalized();
                foot[i] = at - out_ * 0.003f + new Vec3(0f, SoleY, 0f);
                float toeUp = MathF.Max(0f, (z - 0.13f) / 0.05f), heelUp = MathF.Max(0f, (-0.06f - z) / 0.05f);
                float top = SoleY + 0.018f + 0.005f * MathF.Min(1f, toeUp) + 0.005f * MathF.Min(1f, heelUp);
                rim[i] = at + new Vec3(0f, top, 0f) - out_ * 0.0005f;
                inner[i] = at + new Vec3(0f, top + 0.002f, 0f) - out_ * 0.012f;
            }
            ArtSheet.Skin(b, new[] { foot, rim, inner }, true, false);

            // Seen when the board is up in a grab: the toes and heels look out over its edges
            var under = new Vec3(0f, SoleY, 0.033f);
            for (int i = 0; i < foot.Length; i++) ArtSheet.Face(b, foot[i], foot[(i + 1) % foot.Length], under);
        }

        // Half the outsole's width: heel, waist, ball and toes
        private static float SoleHalf(float z)
        {
            if (z < -0.01f) return Ease(0.049f, 0.0475f, (z + 0.08f) / 0.07f);
            return z < 0.09f ? Ease(0.0475f, 0.0605f, (z + 0.01f) / 0.10f) : Ease(0.0605f, 0.056f, (z - 0.09f) / 0.09f);
        }

        private static float Ease(float from, float to, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return from + (to - from) * t * t * (3f - 2f * t);
        }

        #endregion

        #region Tongue and laces

        // A padded strip up the front of a skin, from one station to another, halfWidth degrees each way.
        // mirrored says that the skin's angle runs the other way round (the shaft's, whose +Y is down)
        private static void Tongue(ModelBuilder b, Func<float, float, float, Vec3> skin, float from, float to, int steps, float halfWidth, bool mirrored)
        {
            var rows = new Vec3[steps + 2][];
            for (int i = 0; i <= steps; i++)
            {
                float s = from + (to - from) * i / steps;
                rows[i + 1] = new[]
                {
                    skin(s, -halfWidth, -0.001f), skin(s, -halfWidth * 0.75f, 0.004f),
                    skin(s, halfWidth * 0.75f, 0.004f), skin(s, halfWidth, -0.001f)
                };
            }

            // Its lower end runs down into the skin
            rows[0] = new Vec3[rows[1].Length];
            float end = from - 0.03f * (to - from);
            for (int j = 0; j < rows[0].Length; j++) rows[0][j] = skin(end, halfWidth * (j - 1.5f) / 1.5f, -0.001f);
            ArtSheet.Skin(b, rows, false, !mirrored);
        }

        // Two flat laces that cross over the tongue, at a station and rising by rise to either side; their
        // ends go into the skin beside it. In the boots' own colour, which the tongue sets off.
        private static void Lace(ModelBuilder b, Func<float, float, float, Vec3> skin, float station, float rise, float halfWidth, bool mirrored)
        {
            Paint(b, false);
            const int Steps = 4;
            for (int way = -1; way <= 1; way += 2)
            {
                var low = new Vec3[Steps + 1];
                var high = new Vec3[Steps + 1];
                for (int i = 0; i <= Steps; i++)
                {
                    float t = 2f * i / Steps - 1f, s = station + way * t * rise * 0.5f, wide = rise * 0.17f;
                    float over = MathF.Abs(t) == 1f ? -0.0015f : way > 0 ? 0.0085f : 0.007f;
                    low[i] = skin(s - wide, halfWidth * t, over);
                    high[i] = skin(s + wide, halfWidth * t, over);
                }
                ArtSheet.Strip(b, low, high, false, !mirrored);
            }
            Paint(b, true);
        }

        #endregion

        #region Shaft

        // A level ring round the shin at a height below the knee, its middle at z, seen up the leg: from
        // the left of somebody in front of it to his right and on round the back
        private static Vec3[] ShaftRing(float y, float across, float deep, float z, int sides)
        {
            var ring = new Vec3[sides];
            for (int j = 0; j < sides; j++)
            {
                float a = j * 2f * MathF.PI / sides;
                ring[j] = new Vec3(across * MathF.Sin(a), y, z + deep * MathF.Cos(a));
            }
            return ring;
        }

        // A point on the front of the shaft, from the ankle (0) to its rim (1), off metres out
        private static Vec3 ShaftPoint(float s, float angle, float off, float wide)
        {
            float y = Knee - 0.012f - 0.138f * s, a = angle * (MathF.PI / 180f);
            float across = 0.0565f + 0.0065f * s, deep = 0.056f + 0.0125f * s;
            float grown = 1f + (wide - 1f) * MathF.Min(1f, s * 3f);
            return new Vec3((across * grown + off) * MathF.Sin(a), y, -0.004f * s + (deep * grown + off) * MathF.Cos(a));
        }

        #endregion
    }
}
