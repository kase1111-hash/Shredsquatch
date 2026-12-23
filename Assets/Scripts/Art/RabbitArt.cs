using Shredsquatch.Wildlife;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The little grey rabbit as a chunky flat-shaded toy: one model per bone (RabbitBone order),
    /// each in that bone's own space, skinned into one mesh by the game. Seen mostly from behind
    /// and running, so what shows from there is white on grey: the big scut and the soles of its
    /// hind feet. Its nose and the insides of its ears are pink. Four surfaces, no glow.
    /// </summary>
    public static class RabbitArt
    {
        public const string FurPart = "Fur";
        public const string WhitePart = "White";
        public const string PinkPart = "Pink";
        public const string DarkPart = "Dark";

        public const int MaxTriangles = 700;

        private static readonly ArtColor Grey = new ArtColor(0.54f, 0.55f, 0.58f);
        private static readonly ArtColor White = new ArtColor(0.96f, 0.95f, 0.94f);
        private static readonly ArtColor Pink = new ArtColor(0.93f, 0.6f, 0.62f);
        private static readonly ArtColor Dark = new ArtColor(0.07f, 0.055f, 0.06f);

        /// <summary>One model per bone, in RabbitBone order.</summary>
        public static ArtModel[] BuildBody()
        {
            var models = new ArtModel[RabbitRig.BoneCount];
            for (int i = 0; i < models.Length; i++) models[i] = BuildBone((RabbitBone)i);
            return models;
        }

        public static ArtModel BuildBone(RabbitBone bone)
        {
            var b = new ModelBuilder("Wild/Rabbit/" + bone);
            b.Push().Scale(RabbitRig.Scale);
            switch (bone)
            {
                case RabbitBone.Body:
                    Fur(b);
                    Lump(b, 0f, 0.012f, -0.012f, 0.1f, 0.112f, 0.13f, 1);
                    for (int s = -1; s <= 1; s += 2) Lump(b, s * 0.07f, -0.03f, 0.005f, 0.046f, 0.082f, 0.088f, 0);
                    break;

                case RabbitBone.Chest:
                    Fur(b);
                    Lump(b, 0f, 0f, 0.065f, 0.08f, 0.088f, 0.125f, 1);
                    Paint(b, WhitePart, White);
                    Lump(b, 0f, -0.028f, 0.135f, 0.058f, 0.062f, 0.06f, 0);
                    break;

                case RabbitBone.Head:
                    Head(b);
                    break;

                case RabbitBone.EarL:
                    Ear(b, -1f);
                    break;
                case RabbitBone.EarR:
                    Ear(b, 1f);
                    break;

                case RabbitBone.Forepaws:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float x = s * RabbitRig.ForeX;
                        Fur(b);
                        b.Tube(new Vec3(x, 0.01f, 0f), new Vec3(x, -RabbitRig.ForeLength + 0.02f, 0.004f), 0.03f, 0.02f, 4, false, false);
                        Paint(b, WhitePart, White);
                        Lump(b, x, -RabbitRig.ForeLength + 0.018f, 0.012f, 0.024f, 0.019f, 0.034f, 0);
                    }
                    break;

                case RabbitBone.HindL:
                case RabbitBone.HindR:
                    Fur(b);
                    Lump(b, 0f, 0.03f, 0.06f, 0.034f, 0.026f, 0.094f, 0);
                    Lump(b, 0f, 0.045f, 0f, 0.034f, 0.045f, 0.04f, 0);
                    Paint(b, WhitePart, White);
                    b.Push().Translate(0f, 0.006f, 0.066f).Box(0.048f, 0.012f, 0.15f).Pop();
                    break;

                case RabbitBone.Scut:
                    Paint(b, WhitePart, White);
                    b.Ball(0.054f, 1, 0.13f, 7);
                    break;
            }
            b.Pop();
            return b.Build();
        }

        private static void Head(ModelBuilder b)
        {
            Fur(b);
            Lump(b, 0f, 0.036f, 0.042f, 0.076f, 0.074f, 0.086f, 1);
            Paint(b, WhitePart, White);
            for (int s = -1; s <= 1; s += 2) Lump(b, s * 0.022f, 0.01f, 0.108f, 0.036f, 0.03f, 0.036f, 0);
            Paint(b, PinkPart, Pink);
            b.Push().Translate(0f, 0.034f, 0.139f).RotateX(75f).Cone(0.016f, 0f, 0.014f, 4, false).Pop();
            Paint(b, DarkPart, Dark, 0.85f);
            for (int s = -1; s <= 1; s += 2) Lump(b, s * 0.063f, 0.052f, 0.078f, 0.016f, 0.026f, 0.023f, 0);

            // A glint in each eye
            Paint(b, WhitePart, White);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * 0.075f, 0.062f, 0.088f).RotateY(s * 60f).RotateX(90f).Cone(0.007f, 0f, 0.006f, 4, false).Pop();
            }
        }

        // A long flat ear, widest half way up, pink inside; it leans out a little by its shape
        private static void Ear(ModelBuilder b, float side)
        {
            float half = 0.52f * RabbitRig.EarLength;
            float lean = side * 0.012f;
            var root = new Vec3(0f, -0.012f, 0f);
            var middle = new Vec3(lean, half, 0f);
            var tip = new Vec3(2f * lean, RabbitRig.EarLength, 0f);

            Fur(b);
            b.Push().Scale(1f, 1f, 0.42f);
            b.Tube(root, middle, 0.022f, 0.037f, 5, false, false);
            b.Tube(middle, tip, 0.037f, 0.006f, 5, false, false);
            b.Pop();

            Paint(b, PinkPart, Pink);
            b.Push().Translate(0f, 0f, 0.0115f).Scale(1f, 1f, 0.2f);
            b.Tube(new Vec3(0f, 0.012f, 0f), middle, 0.012f, 0.025f, 4, false, false);
            b.Tube(middle, new Vec3(1.8f * lean, 0.88f * RabbitRig.EarLength, -0.02f), 0.025f, 0f, 4, false, false);
            b.Pop();
        }

        private static void Fur(ModelBuilder b)
        {
            Paint(b, FurPart, Grey);
        }

        private static void Paint(ModelBuilder b, string name, ArtColor color, float smoothness = 0.3f)
        {
            b.Paint(name, color, smoothness);
        }

        private static void Lump(ModelBuilder b, float x, float y, float z, float rx, float ry, float rz, int detail)
        {
            b.Push().Translate(x, y, z).Scale(rx, ry, rz).Ball(1f, detail).Pop();
        }
    }
}
