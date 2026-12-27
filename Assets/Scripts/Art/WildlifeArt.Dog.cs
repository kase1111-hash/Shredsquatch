using Shredsquatch.Wildlife;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The dog beside the writing in the snow (SnowWriting): sandy, with a white blaze, bib, socks and tail tip, brown ears
    /// that hang, and a red kerchief. Somebody's, and nobody's in particular.
    /// </summary>
    public static partial class WildlifeArt
    {
        private static readonly Finish DogFur = F("Fur", 0.80f, 0.56f, 0.29f, 0.38f);
        private static readonly Finish DogWhite = F("White", 0.96f, 0.94f, 0.90f, 0.38f);
        private static readonly Finish DogPatch = F("Patch", 0.36f, 0.21f, 0.12f, 0.38f);
        private static readonly Finish DogKerchief = F("Kerchief", 0.82f, 0.13f, 0.12f, 0.3f);
        private static readonly Finish DogDark = F(DarkPart, 0.06f, 0.05f, 0.05f, 0.8f);

        private static void Dog(ModelBuilder b, CritterBone bone)
        {
            CritterShape u = CritterRig.Shape(CritterKind.Dog);
            switch (bone)
            {
                case CritterBone.Chest:
                    Paint(b, DogFur);
                    b.Push().Translate(0f, 0.01f, 0.17f).Scale(0.185f, 0.2f, 0.36f).Ball(1f, 1).Pop();
                    Paint(b, DogWhite);
                    b.Push().Translate(0f, -0.045f, 0.41f).Scale(0.13f, 0.155f, 0.13f).Ball(1f, 1).Pop();      // bib
                    break;

                case CritterBone.Hips:
                    Paint(b, DogFur);
                    b.Push().Translate(0f, 0f, -0.16f).Scale(0.17f, 0.18f, 0.33f).Ball(1f, 1).Pop();
                    Paint(b, DogPatch);
                    b.Push().Translate(0.035f, 0.05f, -0.12f).Scale(0.15f, 0.145f, 0.19f).Ball(1f, 1).Pop();   // the saddle, slipped to one side
                    break;

                case CritterBone.Neck:
                    Paint(b, DogFur);
                    b.Tube(P(0f, 0f, 0f), P(0f, u.NeckLength, 0f), 0.115f, 0.09f, 6);
                    Paint(b, DogKerchief);
                    b.Tube(P(0f, 0.05f, 0f), P(0f, 0.105f, 0.005f), 0.128f, 0.112f, 6);
                    b.Push().Translate(0f, 0.03f, 0.115f).RotateX(168f).Scale(1f, 1f, 0.35f).Cone(0.085f, 0f, 0.14f, 4).Pop();
                    break;

                case CritterBone.Head:
                    Paint(b, DogFur);
                    b.Push().Translate(0f, 0.065f, 0.02f).Scale(1f, 0.98f, 1.02f).Ball(0.145f, 1).Pop();
                    Paint(b, DogWhite);
                    b.Push().Translate(0f, 0.015f, 0.10f).RotateX(93f).Cone(0.082f, 0.056f, 0.15f, 6).Pop();     // a broad snout
                    b.Push().Translate(0f, 0.012f, 0.25f).Scale(1f, 0.8f, 0.6f).Ball(0.058f, 1).Pop();
                    b.Push().Translate(0f, 0.125f, 0.095f).RotateX(-38f).Scale(0.42f, 1f, 0.5f).Ball(0.085f, 0).Pop();      // the blaze
                    Paint(b, DogPatch);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        // Ears that hang down beside the face, a little out from it
                        b.Push().Translate(s * 0.135f, 0.135f, 0.005f).RotateZ(s * 164f).Scale(0.5f, 1f, 1f).Cone(0.062f, 0.04f, 0.17f, 5).Pop();
                    }
                    Paint(b, DogDark);
                    b.Push().Translate(0f, 0.045f, 0.285f).Scale(1.2f, 0.85f, 0.8f).Ball(0.034f, 0).Pop();
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Push().Translate(s * 0.064f, 0.10f, 0.135f).Scale(1f, 1.25f, 0.6f).Ball(0.027f, 0).Pop();
                    }
                    break;

                case CritterBone.TailBase:
                    DogTail(b, DogFur, u.TailBase, 0.045f, 0.042f);
                    break;
                case CritterBone.TailMid:
                    DogTail(b, DogFur, u.TailMid, 0.042f, 0.036f);
                    break;
                case CritterBone.TailTip:
                    DogTail(b, DogWhite, u.TailTip, 0.038f, 0.014f);
                    break;

                case CritterBone.FrontUpperL:
                case CritterBone.FrontUpperR:
                    DogLeg(b, DogFur, u.FrontUpper, 0.066f, 0.046f);
                    break;
                case CritterBone.HindUpperL:
                case CritterBone.HindUpperR:
                    DogLeg(b, DogFur, u.HindUpper, 0.082f, 0.048f);
                    break;
                case CritterBone.FrontLowerL:
                case CritterBone.FrontLowerR:
                    DogLeg(b, DogWhite, u.FrontLower - 0.02f, 0.045f, 0.037f);
                    break;
                case CritterBone.HindLowerL:
                case CritterBone.HindLowerR:
                    DogLeg(b, DogWhite, u.HindLower - 0.02f, 0.045f, 0.037f);
                    break;

                case CritterBone.FrontPawL:
                case CritterBone.FrontPawR:
                case CritterBone.HindPawL:
                case CritterBone.HindPawR:
                    Paint(b, DogWhite);
                    b.Push().Translate(0f, -0.029f, 0.029f).Box(0.087f, 0.058f, 0.116f).Pop();
                    break;
            }
        }

        private static void DogTail(ModelBuilder b, Finish fur, float length, float r0, float r1)
        {
            Paint(b, fur);
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), r0, r1, 5);
            b.Ball(r0 * 1.04f, 0);
        }

        private static void DogLeg(ModelBuilder b, Finish fur, float length, float r0, float r1)
        {
            Paint(b, fur);
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), r0, r1, 5);
        }
    }
}
