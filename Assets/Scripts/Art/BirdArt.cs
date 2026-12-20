using Shredsquatch.Wildlife;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The little birds that sit in the trees: a slate-grey body with a dark hood and a pale
    /// belly and bill, small and dark so a bursting flock reads against the snow and the sky.
    /// One model per bone of the bird's rig (BirdRig), each in that bone's own space: the
    /// body (head, bill and tail ride on it) and the two wings, which share one shape. About
    /// half a metre from bill to tail, a wingspan of about 0.7 m.
    /// </summary>
    public static class BirdArt
    {
        /// <summary>The surfaces (one material each in the game).</summary>
        public const string Plumage = "Plumage";
        public const string Hood = "Hood";
        public const string Belly = "Belly";

        public static readonly ArtColor PlumageColor = new ArtColor(0.36f, 0.40f, 0.47f);
        public static readonly ArtColor HoodColor = new ArtColor(0.17f, 0.18f, 0.22f);
        public static readonly ArtColor BellyColor = new ArtColor(0.93f, 0.90f, 0.86f);

        /// <summary>Feathers have a little less shine than the riders' toy plastic.</summary>
        public const float Smoothness = 0.4f;

        /// <summary>How far a wing reaches from its shoulder, metres.</summary>
        public const float WingLength = 0.29f;

        /// <summary>One model per bone, in BirdRig's order: body, left wing, right wing.</summary>
        public static ArtModel[] BuildBones()
        {
            var bones = new ArtModel[BirdRig.BonesPerBird];
            bones[BirdRig.Body] = Body();
            bones[BirdRig.WingLeft] = Wing("BirdWingLeft");
            bones[BirdRig.WingRight] = Wing("BirdWingRight");
            return bones;
        }

        /// <summary>The body with its head, bill and tail: its centre at the origin, +Z forward.</summary>
        public static ArtModel Body()
        {
            var b = new ModelBuilder("BirdBody");

            // A round body and a fan of a tail
            b.Paint(Plumage, PlumageColor, Smoothness);
            b.Push().Scale(0.075f, 0.075f, 0.13f).Ball(1f, 0).Pop();
            b.Push().Translate(0f, 0.005f, -0.10f).RotateX(-95f).TaperedBox(0.05f, 0.016f, 0.13f, 0.10f, 0.012f).Pop();

            // The dark hood over the head
            b.Paint(Hood, HoodColor, Smoothness);
            b.Push().Translate(0f, 0.05f, 0.12f).Ball(0.055f, 0).Pop();

            // The pale belly and the stubby bill
            b.Paint(Belly, BellyColor, Smoothness);
            b.Push().Translate(0f, -0.02f, 0.05f).Scale(0.062f, 0.055f, 0.085f).Ball(1f, 0).Pop();
            b.Push().Translate(0f, 0.04f, 0.165f).RotateX(90f).Cone(0.018f, 0f, 0.05f, 4).Pop();

            return b.Build();
        }

        /// <summary>
        /// A wing: from the shoulder at the origin out along +Y, its leading edge toward +Z,
        /// flat across X. The inner half is the body's grey, the swept-back tip dark.
        /// </summary>
        public static ArtModel Wing(string name = "BirdWing")
        {
            var b = new ModelBuilder(name);

            b.Paint(Plumage, PlumageColor, Smoothness);
            b.Push().Translate(0f, 0f, -0.03f).TaperedBox(0.014f, 0.11f, 0.15f, 0.010f, 0.10f).Pop();

            b.Paint(Hood, HoodColor, Smoothness);
            b.Push().Translate(0f, 0.15f, -0.035f).RotateX(-12f).TaperedBox(0.010f, 0.10f, 0.14f, 0.004f, 0.04f).Pop();

            return b.Build();
        }
    }
}
