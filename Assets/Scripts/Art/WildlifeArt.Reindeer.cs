using Shredsquatch.Wildlife;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The reindeer: the elk's build at a smaller size (CritterRig.ReindeerScale), greyer and stockier, with
    /// the great pale ruff that hangs from the throat, white socks over wide hooves, and antlers that sweep back and
    /// come round over the head again. Bare: what they wear before a sleigh is SleighArt's.
    /// </summary>
    public static partial class WildlifeArt
    {
        /// <summary>How many sets of antlers they come with.</summary>
        public const int ReindeerSets = 2;

        /// <summary>The ruff, the socks, the ring round the nose and the rump.</summary>
        public const string PalePart = "Pale";

        /// <summary>The dark legs, ears and face.</summary>
        public const string LegPart = "Mane";

        private static readonly Finish ReindeerHide = F("Hide", 0.52f, 0.38f, 0.27f, 0.36f);
        private static readonly Finish ReindeerLeg = F(LegPart, 0.31f, 0.21f, 0.15f, 0.35f);
        private static readonly Finish ReindeerPale = F(PalePart, 0.94f, 0.91f, 0.85f, 0.38f);
        private static readonly Finish ReindeerAntler = F(AntlerPart, 0.86f, 0.74f, 0.52f, 0.45f);
        private static readonly Finish ReindeerDark = F(DarkPart, 0.08f, 0.06f, 0.05f, 0.7f);

        private static void Reindeer(ModelBuilder b, int variant, CritterBone bone)
        {
            CritterShape u = Base(CritterKind.Reindeer);
            b.Scale(CritterRig.Shape(CritterKind.Reindeer).Scale);

            switch (bone)
            {
                case CritterBone.Chest:
                    Paint(b, ReindeerHide);
                    b.Push().Translate(0f, 0f, 0.34f).Scale(0.32f, 0.38f, 0.62f).Ball(1f, 1).Pop();
                    Paint(b, ReindeerPale);     // the ruff where the neck meets the chest, hanging well below it
                    b.Push().Translate(0f, 0.03f, 0.86f).Scale(0.26f, 0.34f, 0.22f).Ball(1f, 0).Pop();
                    b.Push().Translate(0f, -0.3f, 0.2f).Scale(0.2f, 0.1f, 0.46f).Ball(1f, 0).Pop();
                    break;

                case CritterBone.Hips:
                    Paint(b, ReindeerHide);
                    b.Push().Translate(0f, 0.01f, -0.36f).Scale(0.3f, 0.35f, 0.62f).Ball(1f, 1).Pop();
                    Paint(b, ReindeerPale);
                    b.Push().Translate(0f, 0.0f, -0.93f).Scale(0.2f, 0.25f, 0.08f).Ball(1f, 0).Pop();
                    break;

                case CritterBone.Neck:
                    Paint(b, ReindeerHide);
                    b.Tube(P(0f, -0.05f, -0.02f), P(0f, u.NeckLength, -0.01f), 0.2f, 0.13f, 6, false, false);
                    Paint(b, ReindeerPale);     // the beard of the throat (+Z), ragged below
                    b.Push().Translate(0f, 0.22f, 0.1f).Scale(0.15f, 0.34f, 0.2f).Ball(1f, 0).Pop();
                    b.Push().Translate(0f, 0.1f, 0.26f).RotateX(120f).Cone(0.1f, 0f, 0.24f, 4).Pop();
                    b.Push().Translate(0f, 0.32f, 0.2f).RotateX(120f).Cone(0.09f, 0f, 0.22f, 4).Pop();
                    break;

                case CritterBone.Head:
                    ReindeerHead(b, variant);
                    break;

                case CritterBone.TailBase:
                    Paint(b, ReindeerPale);
                    b.Tube(P(0f, 0f, 0f), P(0f, u.TailBase, 0f), 0.06f, 0.025f, 5);
                    break;

                case CritterBone.FrontUpperL:
                case CritterBone.FrontUpperR:
                    ReindeerUpper(b, u.FrontUpper);
                    break;
                case CritterBone.HindUpperL:
                case CritterBone.HindUpperR:
                    ReindeerUpper(b, u.HindUpper);
                    break;
                case CritterBone.FrontLowerL:
                case CritterBone.FrontLowerR:
                    ReindeerLower(b, u.FrontLower);
                    break;
                case CritterBone.HindLowerL:
                case CritterBone.HindLowerR:
                    ReindeerLower(b, u.HindLower);
                    break;

                case CritterBone.FrontPawL:
                case CritterBone.FrontPawR:
                case CritterBone.HindPawL:
                case CritterBone.HindPawR:
                    // Wide and splayed: they carry it over the snow
                    Paint(b, ReindeerDark);
                    b.Push().Translate(0f, 0f, 0.025f).RotateX(180f).TaperedBox(0.14f, 0.15f, 0.09f, 0.1f, 0.11f).Pop();
                    break;
            }
        }

        private static void ReindeerUpper(ModelBuilder b, float length)
        {
            Paint(b, ReindeerHide);
            b.Push().Translate(0f, 0.05f, 0f).Scale(1f, 1.35f, 1.2f).Ball(0.13f, 0).Pop();
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), 0.115f, 0.066f, 5, false, false);
        }

        // Knee at the origin, down to the sole of the hoof at y = length: dark, with a white sock over the hoof
        private static void ReindeerLower(ModelBuilder b, float length)
        {
            Paint(b, ReindeerLeg);
            b.Tube(P(0f, -0.05f, 0f), P(0f, 0.06f, 0f), 0.068f, 0.06f, 5, true, false);
            b.Tube(P(0f, 0.06f, 0f), P(0f, length - 0.17f, 0f), 0.06f, 0.047f, 5, false, false);
            Paint(b, ReindeerPale);
            b.Tube(P(0f, length - 0.19f, 0f), P(0f, length - 0.06f, 0f), 0.062f, 0.07f, 5, true, false);
        }

        // Neck joint at the origin, +Y the head's up, +Z the snout: shorter and blunter than an elk's
        private static void ReindeerHead(ModelBuilder b, int variant)
        {
            Paint(b, ReindeerHide);
            b.Push().Translate(0f, 0.04f, 0.04f).Box(0.25f, 0.23f, 0.27f).Pop();
            Paint(b, ReindeerLeg);
            b.Push().Translate(0f, 0f, 0.14f).RotateX(98f).TaperedBox(0.2f, 0.19f, 0.26f, 0.15f, 0.15f).Pop();
            Paint(b, ReindeerPale);
            b.Push().Translate(0f, -0.035f, 0.435f).Box(0.17f, 0.16f, 0.1f).Pop();

            Paint(b, ReindeerDark);
            b.Push().Translate(0f, -0.005f, 0.495f).Box(0.12f, 0.08f, 0.05f).Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * 0.12f, 0.085f, 0.11f).Box(0.04f, 0.065f, 0.065f).Pop();
            }

            Paint(b, ReindeerHide);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * 0.11f, 0.11f, -0.07f).RotateZ(-s * 70f).Scale(1f, 1f, 0.5f).Cone(0.065f, 0f, 0.2f, 4).Pop();
            }

            Paint(b, ReindeerAntler);
            for (int s = -1; s <= 1; s += 2) ReindeerAntlers(b, s, variant);
        }

        // Back and out from the brow, up, and round forward again over the head, with the points on the outside
        // of the bow and one flat brow tine down over the nose
        private static void ReindeerAntlers(ModelBuilder b, float s, int variant)
        {
            bool wide = variant == 1;
            float across = wide ? 1.2f : 1f, up = wide ? 0.9f : 1f;
            Vec3 root = P(s * 0.075f, 0.15f, -0.02f);
            Vec3 low = P(s * 0.24f * across, 0.38f * up, -0.27f);
            Vec3 high = P(s * 0.43f * across, 0.74f * up, -0.27f);
            Vec3 tip = P(s * 0.4f * across, 1.02f * up, 0.02f);

            b.Tube(root, low, 0.046f, 0.043f, 4, false, false);
            b.Tube(low, high, 0.043f, 0.037f, 4, false, false);
            b.Tube(high, tip, 0.037f, 0f, 4, false);

            b.Tube(P(s * 0.08f, 0.2f, 0f), P(s * (wide ? 0.13f : 0.06f), 0.3f, 0.34f), 0.03f, 0.055f, 3, false);      // the brow tine's flat end
            b.Tube(Vec3.Lerp(root, low, 0.75f), P(s * 0.32f, 0.5f, 0.06f), 0.032f, 0f, 3, false);
            b.Tube(Vec3.Lerp(low, high, 0.9f), high + P(s * 0.1f, 0.14f, -0.2f), 0.032f, 0f, 3, false);
            b.Tube(Vec3.Lerp(high, tip, 0.4f), Vec3.Lerp(high, tip, 0.4f) + P(s * 0.06f, 0.22f, -0.08f), 0.03f, 0f, 3, false);
            if (wide) return;
            b.Tube(Vec3.Lerp(high, tip, 0.75f), Vec3.Lerp(high, tip, 0.75f) + P(s * 0.06f, 0.17f, 0.02f), 0.028f, 0f, 3, false);
        }
    }
}
