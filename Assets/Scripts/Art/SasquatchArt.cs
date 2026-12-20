namespace Shredsquatch.Art
{
    /// <summary>
    /// What turns the Sasquatch's animated body (capsules, a ball for a head) into a creature:
    /// a face, a crest, a mane across the shoulders, claws. Each model is made in the space of
    /// the body part that carries it, which is a stretched unit primitive, so the sizes here are
    /// fractions of that part and not metres:
    ///
    ///   head   a ball of radius 0.5, about 0.62 m across, +Z the way it faces
    ///   torso  a capsule of radius 0.5 from y = -1 to 1, about 1.0 m wide, 1.55 m tall, 0.75 m deep
    ///   hand   a ball of radius 0.5, 0.34 m across
    ///   foot   a box from -0.5 to 0.5, 0.32 m wide, 0.16 m tall, 0.56 m long
    ///
    /// Parts called Fur are given the body's own fur material, so a skin recolours them too.
    /// </summary>
    public static class SasquatchArt
    {
        /// <summary>The part that takes the body's fur material (and with it a skin's colour).</summary>
        public const string FurPart = "Fur";

        // Where the animator puts the eyes, in the head's space, and how big they are there
        public const float EyeX = 0.21f;
        public const float EyeY = 0.10f;
        public const float EyeZ = 0.44f;
        public const float EyeRadius = 0.075f;

        private static readonly ArtColor Fur = new ArtColor(0.30f, 0.20f, 0.10f);       // stand-in: the body's material replaces it
        private static readonly ArtColor Hide = new ArtColor(0.17f, 0.13f, 0.11f);      // bare skin of the face
        private static readonly ArtColor Maw = new ArtColor(0.06f, 0.02f, 0.02f);
        private static readonly ArtColor Ivory = new ArtColor(0.93f, 0.89f, 0.78f);
        private static readonly ArtColor Claw = new ArtColor(0.13f, 0.11f, 0.10f);

        /// <summary>
        /// The face and the fur round it. The face stops short of the eyes' fronts, so the eyes
        /// (the animator's own glowing balls) look out from under the brow.
        /// </summary>
        public static ArtModel Head()
        {
            var b = new ModelBuilder("SasquatchHead");

            b.Paint(FurPart, Fur, 0.05f);

            // The crest: a low ridge of fur swept back over the skull, not a hat
            b.Push().Translate(0f, 0.25f, -0.10f).RotateX(-22f).Cone(0.40f, 0.15f, 0.27f, 6).Pop();

            // A heavy brow in two halves that meet low in the middle: a scowl
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.19f, 0.235f, 0.41f).RotateZ(side * 13f).RotateX(14f).Box(0.40f, 0.12f, 0.22f).Pop();
            }

            // Shag hanging off the cheeks and the chin
            b.Push().Translate(-0.36f, -0.12f, 0.12f).RotateZ(-158f).Cone(0.17f, 0f, 0.40f, 5, false).Pop();
            b.Push().Translate(0.36f, -0.12f, 0.12f).RotateZ(158f).Cone(0.17f, 0f, 0.40f, 5, false).Pop();
            b.Push().Translate(0f, -0.38f, 0.24f).RotateX(172f).Cone(0.22f, 0f, 0.24f, 5, false).Pop();

            // The face: a flat plate the eyes sit proud of, and a muzzle under them
            b.Paint("Face", Hide, 0.25f);
            b.Push().Translate(0f, 0.02f, 0.40f).Box(0.58f, 0.34f, 0.12f).Pop();
            b.Push().Translate(0f, -0.35f, 0.34f).TaperedBox(0.44f, 0.44f, 0.27f, 0.34f, 0.36f).Pop();
            b.Push().Translate(0f, -0.07f, 0.575f).Box(0.17f, 0.09f, 0.07f).Pop();

            // A mouth that does not close over its teeth
            b.Paint("Mouth", Maw, 0.3f);
            b.Push().Translate(0f, -0.245f, 0.545f).Box(0.30f, 0.085f, 0.04f).Pop();

            b.Paint("Teeth", Ivory, 0.5f);
            b.Push().Translate(-0.105f, -0.205f, 0.575f).RotateX(180f).Cone(0.032f, 0f, 0.105f, 4, false).Pop();
            b.Push().Translate(0.105f, -0.205f, 0.575f).RotateX(180f).Cone(0.032f, 0f, 0.105f, 4, false).Pop();
            b.Push().Translate(-0.055f, -0.285f, 0.575f).Cone(0.024f, 0f, 0.065f, 4, false).Pop();
            b.Push().Translate(0.055f, -0.285f, 0.575f).Cone(0.024f, 0f, 0.065f, 4, false).Pop();

            return b.Build();
        }

        /// <summary>
        /// The fur that breaks the torso's outline: a hump across the shoulders, a tuft hanging
        /// off each of them and a ragged line down the spine.
        /// </summary>
        public static ArtModel Mane()
        {
            var b = new ModelBuilder("SasquatchMane");
            b.Paint(FurPart, Fur, 0.05f);

            b.Push().Translate(0f, 0.74f, -0.20f).Scale(1.45f, 0.42f, 0.95f).Ball(0.42f, 1, 0.16f, 31).Pop();

            b.Push().Translate(-0.47f, 0.74f, -0.02f).RotateZ(100f).Cone(0.17f, 0f, 0.26f, 5, false).Pop();
            b.Push().Translate(0.47f, 0.74f, -0.02f).RotateZ(-100f).Cone(0.17f, 0f, 0.26f, 5, false).Pop();

            // Down the back, each tuft a little smaller than the one above
            float[] heights = { 0.50f, 0.22f, -0.06f, -0.34f };
            for (int i = 0; i < heights.Length; i++)
            {
                float size = 1f - 0.14f * i;
                b.Push().Translate(0f, heights[i], -0.44f).RotateX(-62f).Cone(0.17f * size, 0f, 0.36f * size, 5, false).Pop();
            }


            return b.Build();
        }

        /// <summary>
        /// Claws. Variant 0 is a hand's: four, curling down and forward from under the fist.
        /// Variant 1 is a foot's: three toes' worth, straight out of the front of it.
        /// </summary>
        public static ArtModel Claws(int variant)
        {
            var b = new ModelBuilder(variant == 0 ? "SasquatchHandClaws" : "SasquatchFootClaws");
            b.Paint("Claws", Claw, 0.4f);

            if (variant == 0)
            {
                float[] across = { -0.27f, -0.09f, 0.09f, 0.27f };
                for (int i = 0; i < across.Length; i++)
                {
                    b.Push().Translate(across[i], -0.28f, 0.30f).RotateX(140f).Cone(0.085f, 0f, 0.46f, 4, false).Pop();
                }
            }
            else
            {
                // The foot is flat: twice as wide as it is tall, and long. The claws are made
                // tall here so that they come out round there.
                float[] across = { -0.30f, 0f, 0.30f };
                for (int i = 0; i < across.Length; i++)
                {
                    b.Push().Translate(across[i], -0.08f, 0.44f).Scale(1f, 2f, 1f).RotateX(96f).Cone(0.13f, 0f, 0.24f, 4, false).Pop();
                }
            }

            return b.Build();
        }
    }
}
