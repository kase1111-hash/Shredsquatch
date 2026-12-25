using System;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The moose: nearly black against the snow, a hump over the shoulders, pale stockings on long legs, a long face
    /// that ends in a soft drooping nose, the bell of skin at its throat, and big ears on bones of their own, because
    /// the ears say what it thinks of you. A bull carries antlers like two open hands; a cow has none. Built in metres
    /// as it stands (CritterShape.Moose is not a scaled elk).
    /// </summary>
    public static partial class WildlifeArt
    {
        /// <summary>The moose's looks: two sets of palms for the bulls, then the cow, who carries none.</summary>
        public const int MooseLooks = 3;
        public const int MooseCow = 2;

        private static readonly Finish MooseHide = F("Hide", 0.305f, 0.195f, 0.125f, 0.36f);
        private static readonly Finish MooseMane = F("Mane", 0.185f, 0.115f, 0.08f, 0.34f);
        private static readonly Finish MooseLeg = F("Stocking", 0.6f, 0.51f, 0.41f, 0.36f);
        private static readonly Finish MooseNose = F(MuzzlePart, 0.5f, 0.365f, 0.26f, 0.42f);
        private static readonly Finish MooseAntler = F(AntlerPart, 0.88f, 0.74f, 0.5f, 0.45f);
        private static readonly Finish MooseDark = F(DarkPart, 0.07f, 0.05f, 0.05f, 0.7f);

        // A palm seen flat, from where the beam opens into it: how far out along the hand and how far forward across
        // it, in metres. Every other corner is the tip of a point; the first is the wrist.
        private static readonly float[] FullPalm =
        {
            0f, 0.03f, 0.1f, 0.15f, 0.09f, 0.47f, 0.22f, 0.25f, 0.33f, 0.46f, 0.38f, 0.25f, 0.57f, 0.36f, 0.52f, 0.13f,
            0.72f, 0.1f, 0.57f, -0.03f, 0.68f, -0.2f, 0.47f, -0.17f, 0.46f, -0.38f, 0.2f, -0.2f, 0.02f, -0.05f
        };

        private static readonly float[] YoungPalm =
        {
            0f, 0.03f, 0.08f, 0.1f, 0.1f, 0.34f, 0.2f, 0.17f, 0.36f, 0.3f, 0.36f, 0.12f, 0.54f, 0.06f, 0.4f, -0.05f,
            0.44f, -0.24f, 0.18f, -0.12f, 0.02f, -0.04f
        };

        private static void Moose(ModelBuilder b, int variant, CritterBone bone)
        {
            CritterShape u = CritterRig.Shape(CritterKind.Moose);
            switch (bone)
            {
                case CritterBone.Chest:
                    Paint(b, MooseHide);
                    b.Push().Translate(0f, 0.01f, 0.44f).Scale(0.38f, 0.49f, 0.8f).Ball(1f, 1).Pop();
                    Paint(b, MooseMane);     // the hump, highest right over the shoulders
                    b.Push().Translate(0f, 0.36f, 0.64f).RotateX(8f).Scale(0.23f, 0.31f, 0.5f).Ball(1f, 1).Pop();
                    break;

                case CritterBone.Hips:
                    Paint(b, MooseHide);
                    b.Push().Translate(0f, 0.0f, -0.46f).Scale(0.35f, 0.42f, 0.76f).Ball(1f, 1).Pop();
                    break;

                case CritterBone.Neck:
                    Paint(b, MooseMane);
                    b.Tube(P(0f, -0.12f, 0.02f), P(0f, u.NeckLength, 0f), 0.29f, 0.17f, 7, false, false);
                    // The bell hangs from the throat (+Z), narrow at the top
                    b.Tube(P(0f, 0.5f, 0.1f), P(0f, 0.53f, 0.36f), 0.055f, 0.085f, 5, false, false);
                    b.Tube(P(0f, 0.53f, 0.36f), P(0f, 0.55f, 0.52f), 0.085f, 0f, 5, false);
                    break;

                case CritterBone.Head:
                    MooseHead(b, variant);
                    break;

                case CritterBone.TailBase:
                    Paint(b, MooseMane);
                    b.Tube(P(0f, 0f, 0f), P(0f, u.TailBase, 0f), 0.05f, 0.03f, 5);
                    break;
                case CritterBone.TailMid:       // the ears (CritterRig.Ear)
                case CritterBone.TailTip:
                    MooseEar(b, u.EarLength);
                    break;

                case CritterBone.FrontUpperL:
                case CritterBone.FrontUpperR:
                    MooseUpper(b, u.FrontUpper);
                    break;
                case CritterBone.HindUpperL:
                case CritterBone.HindUpperR:
                    MooseUpper(b, u.HindUpper);
                    break;
                case CritterBone.FrontLowerL:
                case CritterBone.FrontLowerR:
                    MooseLower(b, u.FrontLower);
                    break;
                case CritterBone.HindLowerL:
                case CritterBone.HindLowerR:
                    MooseLower(b, u.HindLower);
                    break;

                case CritterBone.FrontPawL:
                case CritterBone.FrontPawR:
                case CritterBone.HindPawL:
                case CritterBone.HindPawR:
                    Paint(b, MooseDark);
                    b.Push().Translate(0f, 0f, 0.0275f).RotateX(180f).TaperedBox(0.14f, 0.175f, 0.12f, 0.115f, 0.125f).Pop();
                    break;
            }
        }

        private static void MooseUpper(ModelBuilder b, float length)
        {
            Paint(b, MooseHide);
            b.Push().Translate(0f, 0.08f, 0f).Scale(0.8f, 1.5f, 1.3f).Ball(0.18f, 0).Pop();
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), 0.15f, 0.08f, 6, false, false);
        }

        // Knee at the origin, down to the hoof: a knobbly dark knee, then the pale stocking
        private static void MooseLower(ModelBuilder b, float length)
        {
            Paint(b, MooseHide);
            b.Ball(0.092f, 0);
            Paint(b, MooseLeg);
            b.Tube(P(0f, 0.02f, 0f), P(0f, length - 0.14f, 0f), 0.075f, 0.056f, 6, false, false);
            b.Tube(P(0f, length - 0.16f, 0f), P(0f, length - 0.08f, 0f), 0.056f, 0.075f, 6, false, false);
        }

        // Rooted at the origin, +Y along the ear, +Z its open side
        private static void MooseEar(ModelBuilder b, float length)
        {
            Paint(b, MooseHide);
            b.Push().Scale(1f, 1f, 0.5f);
            b.Tube(P(0f, -0.02f, 0f), P(0f, length * 0.42f, 0f), 0.045f, 0.095f, 5, false, false);
            b.Tube(P(0f, length * 0.42f, 0f), P(0f, length, 0f), 0.095f, 0f, 5, false);
            b.Pop();
        }

        // Neck joint at the origin, +Y the head's up, +Z the snout
        private static void MooseHead(ModelBuilder b, int variant)
        {
            Paint(b, MooseHide);
            b.Push().Translate(0f, 0.05f, 0.04f).Box(0.3f, 0.29f, 0.32f).Pop();
            b.Push().Translate(0f, 0.02f, 0.15f).RotateX(97f).TaperedBox(0.24f, 0.25f, 0.46f, 0.18f, 0.19f).Pop();
            Paint(b, MooseNose);        // soft, square and hanging over the lip
            b.Push().Translate(0f, -0.055f, 0.66f).RotateX(14f).Scale(0.135f, 0.155f, 0.175f).Ball(1f, 1).Pop();

            Paint(b, MooseDark);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * 0.075f, -0.03f, 0.79f).RotateY(s * 28f).Box(0.05f, 0.06f, 0.05f).Pop();
                b.Push().Translate(s * 0.145f, 0.1f, 0.13f).Box(0.045f, 0.07f, 0.075f).Pop();
            }

            if (variant == MooseCow) return;
            Paint(b, MooseAntler);
            for (int s = -1; s <= 1; s += 2) MooseAntlers(b, s, variant == 0 ? FullPalm : YoungPalm);
        }

        // One side: a short thick beam straight out from the brow, opening into a flat hand that leans up and out,
        // cupped a little forward, with the points along its edge
        private static void MooseAntlers(ModelBuilder b, float s, float[] palm)
        {
            Vec3 root = P(s * 0.1f, 0.16f, -0.02f), wrist = P(s * 0.33f, 0.24f, -0.07f);
            b.Tube(root, wrist, 0.06f, 0.055f, 5, false, false);

            Vec3 along = P(s * 0.7f, 0.68f, -0.16f).Normalized();
            Vec3 across = P(s * -0.12f, 0.24f, 0.95f).Normalized();
            Vec3 flat = Vec3.Cross(along, across).Normalized() * 0.026f;

            int corners = palm.Length / 2;
            Vec3 middle = wrist + along * (palm == FullPalm ? 0.3f : 0.22f) + across * 0.03f;
            for (int i = 0; i < corners; i++)
            {
                Vec3 p = PalmCorner(palm, i, wrist, along, across), q = PalmCorner(palm, (i + 1) % corners, wrist, along, across);
                b.Triangle(middle + flat, p + flat, q + flat, flat);
                b.Triangle(middle - flat, p - flat, q - flat, flat * -1f);
                Vec3 out_ = (p + q) * 0.5f - middle;
                b.Triangle(p + flat, q + flat, q - flat, out_);
                b.Triangle(p + flat, q - flat, p - flat, out_);
            }
        }

        // The edges bend up out of the flat, so that the palm is a shallow bowl
        private static Vec3 PalmCorner(float[] palm, int i, Vec3 wrist, Vec3 along, Vec3 across)
        {
            float a = palm[i * 2], c = palm[i * 2 + 1];
            Vec3 up = P(-along.X * 0.6f, 0.5f, 0f);
            return wrist + along * a + across * c + up * (0.5f * c * c + 0.12f * Math.Max(0f, a - 0.3f));
        }
    }
}
