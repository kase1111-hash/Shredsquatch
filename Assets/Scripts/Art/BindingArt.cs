using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The bindings of both feet as one model in the Board socket's space (the feet never leave them):
    /// for each a plate under the boot with a rail up either side that runs round the heel as a hoop, a
    /// tall highback standing on the hoop, and a padded strap over the instep and one over the toes,
    /// each on a ladder pulled tight through a steel ratchet on the outside of the foot.
    /// </summary>
    /// <remarks>
    /// Each stands over its ankle: BindingHeelward towards the heel edge, StanceHalfLength from the
    /// middle, turned by BindingAngle (RiderProportions). It is modelled for the left foot in the Foot
    /// socket's space, the outside of the foot at -X, and mirrored for the right. The straps are laid
    /// on the boot's own skin (BootArt.ShellPoint), so they fit it whatever it is shaped like. The parts
    /// wear GearLook's materials.
    /// </remarks>
    public static class BindingArt
    {
        /// <summary>The parts by name.</summary>
        public const string BindingPart = "Binding", StrapPart = "Strap", MetalPart = "Metal";

        /// <summary>How thick the plate between the board and the boot's sole is.</summary>
        public const float PlateThickness = 0.008f;

        // The board's top and the plate's, below the ankle
        private const float Deck = -RiderBodyArt.SoleDepth;
        private const float PlateTop = Deck + PlateThickness;

        // The highback: how far behind the ankle it stands on the hoop, how high it reaches above the
        // ankle, how far it leans towards the shin and how it wraps round the calf
        private const float BackFootZ = -0.129f;
        private const float BackFootY = -0.022f;
        private const float BackTopY = 0.150f;
        private const float BackLean = 0.36f;           // metres forward a metre up
        private const float BackRadius = 0.071f;
        private const float BackThickness = 0.006f;

        private const float Crease = 50f;

        public static ArtModel Build()
        {
            var b = new ModelBuilder("Bindings");
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                b.Push();
                ToFoot(b, left);
                if (!left) b.Scale(-1f, 1f, 1f);
                AddBinding(b);
                b.Pop();
            }
            return b.Build();
        }

        /// <summary>From the board's middle to a foot in its binding, as the pose solver stands them.</summary>
        internal static void ToFoot(ModelBuilder b, bool left)
        {
            b.Translate(-RiderProportions.BindingHeelward, RiderProportions.AnkleHeight,
                left ? RiderProportions.StanceHalfLength : -RiderProportions.StanceHalfLength);
            b.RotateY(left ? 90f - RiderProportions.BindingAngle : 90f + RiderProportions.BindingAngle);
        }

        private static void AddBinding(ModelBuilder b)
        {
            b.Paint(BindingPart, new ArtColor(0.14f, 0.15f, 0.18f), 0.4f).Soft(Crease);
            Plate(b);
            Hoop(b);
            Highback(b);

            // The ankle strap comes up from behind over the instep, the toe strap over the front of the toes
            Strap(b, 5.05f, 0.95f, 0.62f, -118f, 112f, 0.010f);
            Strap(b, 2.12f, 0.62f, 0.42f, -104f, 100f, 0.007f);
            Ladder(b, 5.05f, 0.30f, 0.010f);
            Ladder(b, 2.12f, 0.20f, 0.007f);
            Bolts(b);
        }

        #region Plate and hoop

        // The plate's outline sticks out all round the sole, longest under the toes
        private static void Plate(ModelBuilder b)
        {
            float[] z = { 0.158f, 0.150f, 0.115f, 0.060f, -0.010f, -0.070f, -0.100f };
            float[] half = { 0.040f, 0.055f, 0.066f, 0.069f, 0.066f, 0.062f, 0.050f };
            int rows = z.Length;
            var foot = new Vec3[2 * rows];
            var top = new Vec3[2 * rows];
            for (int i = 0; i < rows; i++)
            {
                int back = 2 * rows - 1 - i;
                foot[i] = new Vec3(-half[i], Deck, z[i]);
                foot[back] = new Vec3(half[i], Deck, z[i]);
                top[i] = new Vec3(-half[i] + 0.003f, PlateTop, z[i] - (i == 0 ? 0.003f : 0f));
                top[back] = new Vec3(half[i] - 0.003f, PlateTop, z[i] - (i == 0 ? 0.003f : 0f));
            }
            ArtSheet.Skin(b, new[] { foot, top }, true);
            for (int i = 0; i + 1 < rows; i++) ArtSheet.Quad(b, top[i + 1], top[2 * rows - 2 - i], top[2 * rows - 1 - i], top[i]);
        }

        // One bar from the outside of the ball of the foot up and back, round the heel and down the inside
        private static void Hoop(ModelBuilder b)
        {
            // Where the bar's middle runs, half of it: across, up, along; and how high the bar is there
            float[,] path =
            {
                { 0.0665f, -0.0730f, 0.098f, 0.006f },
                { 0.0670f, -0.0600f, 0.074f, 0.013f },
                { 0.0665f, -0.0490f, 0.040f, 0.017f },
                { 0.0660f, -0.0420f, -0.010f, 0.019f },
                { 0.0655f, -0.0360f, -0.056f, 0.022f },
                { 0.0610f, -0.0310f, -0.090f, 0.024f },
                { 0.0440f, -0.0270f, -0.118f, 0.024f },
                { 0.0180f, -0.0250f, -0.131f, 0.024f }
            };
            const float Thick = 0.0062f;
            int half = path.GetLength(0), count = 2 * half;
            var rows = new Vec3[3][];
            for (int r = 0; r < 3; r++) rows[r] = new Vec3[count];
            var at = new Vec3[count];
            var high = new float[count];
            for (int i = 0; i < count; i++)
            {
                int k = i < half ? i : count - 1 - i;
                at[i] = new Vec3(i < half ? -path[k, 0] : path[k, 0], path[k, 1], path[k, 2]);
                high[i] = path[k, 3];
            }
            for (int i = 0; i < count; i++)
            {
                Vec3 along = at[Math.Min(i + 1, count - 1)] - at[Math.Max(i - 1, 0)];
                Vec3 out_ = Vec3.Cross(new Vec3(0f, 1f, 0f), new Vec3(along.X, 0f, along.Z)).Normalized();
                Vec3 up = new Vec3(0f, high[i] * 0.5f, 0f), over = out_ * (Thick * 0.5f);
                rows[0][i] = at[i] + over - up;
                rows[1][i] = at[i] + over + up;
                rows[2][i] = at[i] - over + up;
            }
            // Outside and top; the inside lies against the boot, and nobody looks up from the plate
            ArtSheet.Strip(b, rows[0], rows[1]);
            ArtSheet.Strip(b, rows[1], rows[2]);

            // What holds it up over the plate on either side: the opening ahead of it shows the boot
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.0635f;
                ArtSheet.Block(b, new Vec3(x, PlateTop - 0.002f, -0.028f), new Vec3(1f, 0f, 0f), new Vec3(0f, 1f, 0f), new Vec3(0f, 0f, 1f),
                    0.0065f, 0.032f, 0.050f, 0f);
            }
        }

        #endregion

        #region Highback

        // A curved shield of cells, some of them open: both of its skins, and a wall wherever a cell ends
        private const int BackAcross = 6;
        private const int BackUp = 5;

        // From the hoop up; the openings leave a spine between them and a frame round them
        private static readonly string[] BackCells =
        {
            "######",
            "#o##o#",
            "######",
            "##oo##",
            "######"
        };

        // How far up each line between two rows of cells is
        private static readonly float[] BackLines = { 0f, 0.17f, 0.52f, 0.64f, 0.84f, 1f };

        private static void Highback(ModelBuilder b)
        {
            var outer = new Vec3[BackUp + 1][];
            var inner = new Vec3[BackUp + 1][];
            for (int r = 0; r <= BackUp; r++)
            {
                outer[r] = new Vec3[BackAcross + 1];
                inner[r] = new Vec3[BackAcross + 1];
                for (int c = 0; c <= BackAcross; c++)
                {
                    outer[r][c] = BackPoint(c, r, BackThickness);
                    inner[r][c] = BackPoint(c, r, 0f);
                }
            }

            for (int r = 0; r < BackUp; r++)
            {
                for (int c = 0; c < BackAcross; c++)
                {
                    if (!Solid(c, r)) continue;
                    ArtSheet.Quad(b, outer[r][c], outer[r][c + 1], outer[r + 1][c + 1], outer[r + 1][c]);
                    ArtSheet.Quad(b, inner[r][c + 1], inner[r][c], inner[r + 1][c], inner[r + 1][c + 1]);
                    if (r > 0 && !Solid(c, r - 1)) ArtSheet.Quad(b, inner[r][c], inner[r][c + 1], outer[r][c + 1], outer[r][c]);
                    if (!Solid(c, r + 1)) ArtSheet.Quad(b, outer[r + 1][c], outer[r + 1][c + 1], inner[r + 1][c + 1], inner[r + 1][c]);
                    if (!Solid(c - 1, r)) ArtSheet.Quad(b, inner[r][c], outer[r][c], outer[r + 1][c], inner[r + 1][c]);
                    if (!Solid(c + 1, r)) ArtSheet.Quad(b, outer[r][c + 1], inner[r][c + 1], inner[r + 1][c + 1], outer[r + 1][c + 1]);
                }
            }

            // The block that sets its forward lean, against the hoop
            Vec3 at = BackPoint(BackAcross * 0.5f, 0.9f, BackThickness - 0.001f);
            Vec3 up = (BackPoint(BackAcross * 0.5f, 2f, 0f) - BackPoint(BackAcross * 0.5f, 0f, 0f)).Normalized();
            var right = new Vec3(1f, 0f, 0f);
            Vec3 out_ = Vec3.Cross(right, up) * -1f;
            ArtSheet.Block(b, at, right * -1f, out_, up, 0.026f, 0.008f, 0.034f, 0.003f);
        }

        private static bool Solid(int c, int r)
        {
            return c >= 0 && r >= 0 && c < BackAcross && r < BackUp && BackCells[r][c] == '#';
        }

        // Seen from behind, c runs from its left edge to its right and r from the hoop to its top
        private static Vec3 BackPoint(float c, float r, float off)
        {
            float t = BackAt(r), u = 2f * c / BackAcross - 1f;

            // It narrows a little below the calf, is widest there, and its top corners are round. The
            // outside of the foot reaches higher than the inside.
            float wrap = (58f + 10f * MathF.Sin(MathF.PI * MathF.Min(1f, t * 1.15f)) - 18f * t * t * t) * (MathF.PI / 180f);
            float round = 0.030f * MathF.Pow(MathF.Abs(u), 2.6f) + 0.006f * u;
            float y = BackFootY + (BackTopY - BackFootY - round) * t;

            float a = u * wrap, radius = BackRadius + off;
            float z = BackFootZ + BackRadius + BackLean * (y - BackFootY) - radius * MathF.Cos(a);
            return new Vec3(radius * MathF.Sin(a), y, z);
        }

        private static float BackAt(float r)
        {
            int i = Math.Clamp((int)r, 0, BackUp - 1);
            return BackLines[i] + (BackLines[i + 1] - BackLines[i]) * (r - i);
        }

        #endregion

        #region Straps

        // A padded band on the boot's skin round a station of it: half (in stations) at its middle, less at
        // its ends, from an angle on the outside of the foot to one on the inside
        private static void Strap(ModelBuilder b, float station, float half, float endHalf, float from, float to, float pad)
        {
            b.Paint(StrapPart, new ArtColor(0.23f, 0.25f, 0.29f), 0.35f).Soft(Crease);
            const int Steps = 8;
            var rows = new Vec3[4][];
            for (int r = 0; r < rows.Length; r++) rows[r] = new Vec3[Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                float t = (float)i / Steps, angle = from + (to - from) * t;
                float full = MathF.Sqrt(MathF.Max(0f, MathF.Sin(MathF.PI * t)));
                float h = endHalf + (half - endHalf) * full, off = 0.004f + (pad - 0.004f) * full;
                float s = StrapStation(station, angle);
                rows[0][i] = BootArt.ShellPoint(s - h, angle, 0f);
                rows[1][i] = BootArt.ShellPoint(s - h * 0.8f, angle, off);
                rows[2][i] = BootArt.ShellPoint(s + h * 0.8f, angle, off);
                rows[3][i] = BootArt.ShellPoint(s + h, angle, 0f);
            }
            ArtSheet.Skin(b, rows, false, true);
        }

        // Where the ankle strap crosses the skin at an angle: its ends are drawn back to the rails
        private static float StrapStation(float station, float angle)
        {
            if (station < 4f) return station;
            float down = MathF.Max(0f, MathF.Abs(angle) - 50f) / 65f;
            return station - 0.35f * down;
        }

        // The toothed end that comes down the outside to the rail, and the ratchet it is pulled through
        private static void Ladder(ModelBuilder b, float station, float half, float pad)
        {
            b.Paint(BindingPart, new ArtColor(0.14f, 0.15f, 0.18f), 0.4f);
            const int Teeth = 7;
            var low = new Vec3[Teeth + 1];
            var high = new Vec3[Teeth + 1];
            for (int i = 0; i <= Teeth; i++)
            {
                float angle = -66f - 6f * i, at = StrapStation(station, angle), off = pad * 0.95f + (i % 2 == 0 ? 0.004f : 0.001f);
                low[i] = BootArt.ShellPoint(at - half * 0.7f, angle, off);
                high[i] = BootArt.ShellPoint(at + half * 0.7f, angle, off);
            }
            ArtSheet.Strip(b, low, high);

            const float At = -54f;
            float s = StrapStation(station, At);
            Vec3 foot = BootArt.ShellPoint(s, At, pad * 0.8f);
            Vec3 down = (BootArt.ShellPoint(s, At - 8f, pad) - BootArt.ShellPoint(s, At + 8f, pad)).Normalized();
            Vec3 along = (BootArt.ShellPoint(s + 0.1f, At, pad) - BootArt.ShellPoint(s - 0.1f, At, pad)).Normalized();
            Vec3 up = Vec3.Cross(down, along).Normalized();
            if (Vec3.Dot(up, foot - new Vec3(0f, -0.02f, foot.Z)) < 0f) up = up * -1f;
            along = Vec3.Cross(down, up);
            float width = 0.030f * MathF.Sqrt(half / 0.3f);

            // Its housing, and the steel lever over it, its free end towards the instep and lifted a little
            ArtSheet.Block(b, foot, down, up, along, 0.030f, 0.008f, width, 0.0015f);
            b.Paint(MetalPart, new ArtColor(0.62f, 0.65f, 0.7f), 0.55f, 0.4f).Soft(30f);
            Vec3 free = (down * 0.985f - up * 0.17f).Normalized();
            ArtSheet.Block(b, foot + up * 0.0075f - down * 0.008f, free, Vec3.Cross(along, free), along, 0.036f, 0.004f, width * 0.66f, 0.0015f, true);
        }

        // What the straps and the highback turn on, on the rails: low six-sided heads
        private static void Bolts(ModelBuilder b)
        {
            float[,] at = { { -0.0390f, 0.002f }, { -0.0330f, -0.078f }, { -0.0585f, 0.070f } };
            for (int i = 0; i < at.GetLength(0); i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = i == 1 ? 0.0635f : 0.0690f;
                    b.Tube(new Vec3(side * x, at[i, 0], at[i, 1]), new Vec3(side * (x + 0.0028f), at[i, 0], at[i, 1]),
                        0.0078f, 0f, 6, false, false);
                }
            }
        }

        #endregion
    }
}
