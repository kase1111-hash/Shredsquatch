using Shredsquatch.Wildlife;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The four-legged animals as chunky, flat-shaded toys: one model per bone (CritterBone
    /// order), each built in that bone's own space (see CritterBone and CritterRig), so the game
    /// skins them into one mesh per animal. Hooves and paws are bones of their own, so a foot
    /// on the snow stands flat whatever angle its leg is at. A part name is one surface: the same name always
    /// has the same finish across an animal's bones, and an animal uses at most MaxParts of
    /// them. Bulls carry one of a few antler sets (variants); everything else has one look.
    /// </summary>
    public static partial class WildlifeArt
    {
        /// <summary>Surfaces (draw calls) an animal may use.</summary>
        public const int MaxParts = 6;

        public const int AntlerSets = 3;

        /// <summary>Eyes, nose, hooves and claws: dark and glossy, so they read at night.</summary>
        public const string DarkPart = "Dark";

        /// <summary>The band and the light of the tracking collar a tagged bear wears: the one thing on an animal that glows a little.</summary>
        public const string CollarPart = "Collar";

        /// <summary>The collar's box and aerial.</summary>
        public const string TrackerPart = "Tracker";

        /// <summary>The bear's looks: as it is met, its neck bare, and with the tracking collar a tag puts on it.</summary>
        public const int BareBear = 0;
        public const int CollaredBear = 1;

        /// <summary>The bear's pale snout.</summary>
        public const string MuzzlePart = "Muzzle";

        public const string AntlerPart = "Antler";

        private sealed class Finish
        {
            public string Name;
            public ArtColor Color;
            public ArtColor Emission;
            public float Smoothness;
        }

        private static Finish F(string name, float r, float g, float b, float smoothness, float glow = 0f)
        {
            var color = new ArtColor(r, g, b);
            return new Finish
            {
                Name = name,
                Color = color,
                Emission = glow > 0f ? color.Scaled(glow) : ArtColor.Black,
                Smoothness = smoothness
            };
        }

        // Elk: warm brown, a dark shaggy neck, the pale rump patch elk are known by
        private static readonly Finish ElkHide = F("Hide", 0.6f, 0.43f, 0.26f, 0.38f);
        private static readonly Finish ElkMane = F("Mane", 0.3f, 0.19f, 0.11f, 0.35f);
        private static readonly Finish ElkRump = F("Rump", 0.93f, 0.85f, 0.66f, 0.38f);
        private static readonly Finish ElkAntler = F(AntlerPart, 0.9f, 0.82f, 0.62f, 0.45f);
        private static readonly Finish ElkDark = F(DarkPart, 0.08f, 0.06f, 0.05f, 0.7f);

        // Bear: brown and round, a pale muzzle; once tagged an orange tracking collar that glows a little at dusk
        private static readonly Finish BearFur = F("Fur", 0.4f, 0.25f, 0.14f, 0.36f);
        private static readonly Finish BearMuzzle = F(MuzzlePart, 0.74f, 0.57f, 0.4f, 0.4f);
        private static readonly Finish BearDark = F(DarkPart, 0.07f, 0.05f, 0.05f, 0.7f);
        private static readonly Finish BearCollar = F(CollarPart, 1f, 0.46f, 0.06f, 0.42f, 0.3f);
        private static readonly Finish BearTracker = F(TrackerPart, 0.2f, 0.21f, 0.24f, 0.55f);

        // Fox: a white winter coat a touch warmer than the snow (0.95, 0.97, 1.00); no glow, ever
        private static readonly Finish FoxFur = F("Fur", 0.97f, 0.955f, 0.92f, 0.4f);
        private static readonly Finish FoxDark = F(DarkPart, 0.06f, 0.05f, 0.06f, 0.8f);

        /// <summary>How many looks a kind comes in (antler sets for a bull and for a reindeer, two bulls and a cow for a moose, a bare or a collared neck for a bear; one for the rest).</summary>
        public static int VariantCount(CritterKind kind)
        {
            if (kind == CritterKind.ElkBull) return AntlerSets;
            if (kind == CritterKind.Reindeer) return ReindeerSets;
            if (kind == CritterKind.Moose) return MooseLooks;
            return kind == CritterKind.Bear ? 2 : 1;
        }

        /// <summary>The look a seed picks (any int, negative ones included).</summary>
        public static int Variant(CritterKind kind, int seed)
        {
            int count = VariantCount(kind);
            return ((seed % count) + count) % count;
        }

        /// <summary>The surface that is the animal's coat: what a hiding fox turns snow-coloured.</summary>
        public static string CoatPart(CritterKind kind)
        {
            return kind == CritterKind.ElkBull || kind == CritterKind.ElkCow || kind == CritterKind.Reindeer || kind == CritterKind.Moose
                ? ElkHide.Name : "Fur";
        }

        /// <summary>
        /// Whether a surface takes on the snow along with the coat as the animal hides or fades away
        /// (CritterBody.SetCamouflage): all but the dark eyes, nose, hooves and claws, so a bear
        /// going white keeps no tan snout or orange collar to give it away.
        /// </summary>
        public static bool TakesOnSnow(string part)
        {
            return part != DarkPart;
        }

        /// <summary>The animal's body: one model per bone, in CritterBone order (bones a kind does not use are empty).</summary>
        public static ArtModel[] BuildBody(CritterKind kind, int variant = 0)
        {
            var models = new ArtModel[CritterRig.BoneCount];
            for (int i = 0; i < models.Length; i++)
            {
                models[i] = BuildBone(kind, variant, (CritterBone)i);
            }
            return models;
        }

        public static ArtModel BuildBone(CritterKind kind, int variant, CritterBone bone)
        {
            variant = Variant(kind, variant);
            string name = "Wild/" + kind + "/" + bone;
            if ((kind == CritterKind.ElkBull || kind == CritterKind.Reindeer || kind == CritterKind.Moose) && bone == CritterBone.Head) name += "/" + variant;
            if (kind == CritterKind.Bear && bone == CritterBone.Neck) name += "/" + variant;

            var b = new ModelBuilder(name);
            switch (kind)
            {
                case CritterKind.ElkBull:
                case CritterKind.ElkCow:
                    Elk(b, kind, variant, bone);
                    break;
                case CritterKind.Bear:
                    Bear(b, variant, bone);
                    break;
                case CritterKind.Reindeer:
                    Reindeer(b, variant, bone);
                    break;
                case CritterKind.Moose:
                    Moose(b, variant, bone);
                    break;
                case CritterKind.Dog:
                    Dog(b, bone);
                    break;
                default:
                    Fox(b, bone);
                    break;
            }
            return b.Build();
        }

        private static void Paint(ModelBuilder b, Finish f)
        {
            b.Paint(f.Name, f.Color, f.Emission, f.Smoothness);
        }

        private static Vec3 P(float x, float y, float z)
        {
            return new Vec3(x, y, z);
        }

        private static CritterShape Base(CritterKind kind)
        {
            return kind == CritterKind.ElkCow || kind == CritterKind.Reindeer ? CritterRig.Shape(CritterKind.ElkBull) : CritterRig.Shape(kind);
        }

        #region Elk

        private static void Elk(ModelBuilder b, CritterKind kind, int variant, CritterBone bone)
        {
            CritterShape u = Base(kind);
            b.Scale(CritterRig.Shape(kind).Scale);

            switch (bone)
            {
                case CritterBone.Chest:
                    Paint(b, ElkHide);
                    b.Push().Translate(0f, 0.02f, 0.36f).Scale(0.31f, 0.37f, 0.62f).Ball(1f, 1).Pop();
                    Paint(b, ElkMane);      // the shaggy ruff where the neck meets the chest
                    b.Push().Translate(0f, 0.08f, 0.86f).Scale(0.27f, 0.3f, 0.22f).Ball(1f, 0).Pop();
                    break;

                case CritterBone.Hips:
                    Paint(b, ElkHide);
                    b.Push().Translate(0f, 0f, -0.36f).Scale(0.3f, 0.35f, 0.62f).Ball(1f, 1).Pop();
                    Paint(b, ElkRump);
                    b.Push().Translate(0f, 0.04f, -0.93f).Scale(0.23f, 0.25f, 0.09f).Ball(1f, 0).Pop();
                    break;

                case CritterBone.Neck:
                    Paint(b, ElkMane);
                    b.Tube(P(0f, 0f, 0f), P(0f, u.NeckLength, 0f), 0.17f, 0.12f, 6);
                    // The throat mane hangs on the throat side (+Z)
                    b.Push().Translate(0f, 0.28f, 0.07f).Scale(0.13f, 0.28f, 0.14f).Ball(1f, 0).Pop();
                    break;

                case CritterBone.Head:
                    ElkHead(b, kind == CritterKind.ElkBull, variant);
                    break;

                case CritterBone.TailBase:
                    Paint(b, ElkRump);
                    b.Tube(P(0f, 0f, 0f), P(0f, u.TailBase, 0f), 0.055f, 0.03f, 5);
                    break;

                case CritterBone.FrontUpperL:
                case CritterBone.FrontUpperR:
                    ElkUpper(b, u.FrontUpper);
                    break;
                case CritterBone.HindUpperL:
                case CritterBone.HindUpperR:
                    ElkUpper(b, u.HindUpper);
                    break;
                case CritterBone.FrontLowerL:
                case CritterBone.FrontLowerR:
                    ElkLower(b, u.FrontLower);
                    break;
                case CritterBone.HindLowerL:
                case CritterBone.HindLowerR:
                    ElkLower(b, u.HindLower);
                    break;

                case CritterBone.FrontPawL:
                case CritterBone.FrontPawR:
                case CritterBone.HindPawL:
                case CritterBone.HindPawR:
                    Paint(b, ElkDark);
                    b.Push().Translate(0f, -0.045f, 0.02f).Box(0.1f, 0.09f, 0.13f).Pop();
                    break;
            }
        }

        private static void ElkUpper(ModelBuilder b, float length)
        {
            Paint(b, ElkHide);
            b.Push().Translate(0f, 0.04f, 0f).Scale(1f, 1.3f, 1.1f).Ball(0.12f, 0).Pop();
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), 0.11f, 0.065f, 6);
        }

        // Knee at the origin, down to the sole of the hoof at y = length (the hoof is its own bone)
        private static void ElkLower(ModelBuilder b, float length)
        {
            Paint(b, ElkMane);
            b.Ball(0.065f, 0);
            b.Tube(P(0f, 0f, 0f), P(0f, length - 0.05f, 0f), 0.055f, 0.045f, 5);
        }

        // Neck joint at the origin, +Y the head's up, +Z the snout
        private static void ElkHead(ModelBuilder b, bool bull, int variant)
        {
            Paint(b, ElkHide);
            b.Push().Translate(0f, 0.04f, 0.04f).Box(0.24f, 0.22f, 0.26f).Pop();
            b.Push().Translate(0f, -0.02f, 0.14f).RotateX(100f).TaperedBox(0.19f, 0.18f, 0.36f, 0.12f, 0.12f).Pop();

            Paint(b, ElkDark);
            b.Push().Translate(0f, -0.085f, 0.5f).Box(0.13f, 0.08f, 0.07f).Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * 0.115f, 0.08f, 0.1f).Box(0.04f, 0.06f, 0.06f).Pop();
            }

            Paint(b, ElkMane);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push().Translate(s * 0.12f, 0.13f, -0.05f).RotateZ(-s * 55f).Scale(1f, 1f, 0.45f).Cone(0.06f, 0f, 0.2f, 4).Pop();
            }

            if (!bull) return;
            Paint(b, ElkAntler);
            for (int s = -1; s <= 1; s += 2) Antler(b, s, variant);
        }

        // One side's antler: a beam swept back and up in two pieces, tines forward off it.
        // Beams 4.5 cm and tines 3 cm thick: thinner detail is under a pixel at 50 m.
        private static void Antler(ModelBuilder b, float s, int variant)
        {
            Vec3 root = P(s * 0.08f, 0.15f, -0.03f);
            Vec3 mid;
            Vec3 tip;
            float[] tines;      // along the beam (0 root, 0.5 bend, 1 tip), then the tine's reach x, y, z
            switch (variant)
            {
                case 1:     // wide crown with a long brow tine
                    mid = P(s * 0.42f, 0.5f, -0.3f);
                    tip = P(s * 0.62f, 0.9f, -0.1f);
                    tines = new[]
                    {
                        0.08f, 0.03f, 0.06f, 0.34f,
                        0.35f, 0.04f, 0.18f, 0.3f,
                        0.7f, 0.06f, 0.24f, 0.18f,
                        0.92f, 0.1f, 0.16f, 0.06f
                    };
                    break;
                case 2:     // a young bull: shorter, three points
                    mid = P(s * 0.26f, 0.44f, -0.24f);
                    tip = P(s * 0.36f, 0.76f, -0.14f);
                    tines = new[]
                    {
                        0.15f, 0.03f, 0.08f, 0.24f,
                        0.55f, 0.03f, 0.16f, 0.2f,
                        0.9f, 0.04f, 0.14f, 0.1f
                    };
                    break;
                default:    // the full royal rack
                    mid = P(s * 0.34f, 0.55f, -0.32f);
                    tip = P(s * 0.48f, 0.98f, -0.18f);
                    tines = new[]
                    {
                        0.12f, 0.05f, 0.1f, 0.3f,
                        0.42f, 0.02f, 0.2f, 0.28f,
                        0.75f, 0.04f, 0.22f, 0.2f,
                        0.95f, 0.06f, 0.18f, 0.12f
                    };
                    break;
            }

            b.Tube(root, mid, 0.045f, 0.04f, 5);
            b.Tube(mid, tip, 0.04f, 0.018f, 5);
            for (int i = 0; i + 3 < tines.Length; i += 4)
            {
                float t = tines[i];
                Vec3 p = t < 0.5f ? Vec3.Lerp(root, mid, t / 0.5f) : Vec3.Lerp(mid, tip, (t - 0.5f) / 0.5f);
                b.Tube(p, p + P(s * tines[i + 1], tines[i + 2], tines[i + 3]), 0.03f, 0f, 4);
            }
        }

        #endregion

        #region Bear

        private static void Bear(ModelBuilder b, int variant, CritterBone bone)
        {
            CritterShape u = CritterRig.Shape(CritterKind.Bear);
            switch (bone)
            {
                case CritterBone.Chest:
                    Paint(b, BearFur);
                    b.Push().Translate(0f, 0.04f, 0.24f).Scale(0.42f, 0.45f, 0.58f).Ball(1f, 1).Pop();
                    b.Push().Translate(0f, 0.36f, 0.34f).Scale(0.3f, 0.18f, 0.3f).Ball(1f, 0).Pop();      // shoulder hump
                    break;

                case CritterBone.Hips:
                    Paint(b, BearFur);
                    b.Push().Translate(0f, 0f, -0.22f).Scale(0.4f, 0.42f, 0.54f).Ball(1f, 1).Pop();
                    break;

                case CritterBone.Neck:
                    Paint(b, BearFur);
                    b.Tube(P(0f, 0f, 0f), P(0f, u.NeckLength, 0f), 0.26f, 0.21f, 7);
                    if (variant == CollaredBear) Collar(b);
                    break;

                case CritterBone.Head:
                    Paint(b, BearFur);
                    b.Push().Translate(0f, 0.05f, 0.08f).Ball(0.24f, 1).Pop();
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Push().Translate(s * 0.16f, 0.25f, 0.02f).Scale(1f, 1f, 0.55f).Ball(0.075f, 0).Pop();
                    }
                    Paint(b, BearMuzzle);
                    b.Push().Translate(0f, -0.03f, 0.28f).Scale(0.13f, 0.11f, 0.15f).Ball(1f, 0).Pop();
                    Paint(b, BearDark);
                    b.Push().Translate(0f, 0f, 0.43f).Scale(1.2f, 0.85f, 0.9f).Ball(0.05f, 0).Pop();
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Push().Translate(s * 0.1f, 0.12f, 0.29f).Box(0.05f, 0.06f, 0.03f).Pop();
                    }
                    break;

                case CritterBone.TailBase:
                    Paint(b, BearFur);
                    b.Push().Translate(0f, 0.05f, 0f).Ball(0.08f, 0).Pop();
                    break;

                case CritterBone.FrontUpperL:
                case CritterBone.FrontUpperR:
                    BearUpper(b, u.FrontUpper);
                    break;
                case CritterBone.HindUpperL:
                case CritterBone.HindUpperR:
                    BearUpper(b, u.HindUpper);
                    break;
                case CritterBone.FrontLowerL:
                case CritterBone.FrontLowerR:
                    BearLower(b, u.FrontLower);
                    break;
                case CritterBone.HindLowerL:
                case CritterBone.HindLowerR:
                    BearLower(b, u.HindLower);
                    break;

                case CritterBone.FrontPawL:
                case CritterBone.FrontPawR:
                case CritterBone.HindPawL:
                case CritterBone.HindPawR:
                    Paint(b, BearFur);
                    b.Push().Translate(0f, -0.06f, 0.05f).Box(0.22f, 0.12f, 0.28f).Pop();
                    Paint(b, BearDark);
                    for (int s = -1; s <= 1; s++)
                    {
                        b.Push().Translate(s * 0.065f, -0.03f, 0.19f).RotateX(90f).Cone(0.022f, 0f, 0.06f, 3).Pop();
                    }
                    break;
            }
        }

        private static void BearUpper(ModelBuilder b, float length)
        {
            Paint(b, BearFur);
            b.Push().Translate(0f, 0.05f, 0f).Scale(1f, 1.25f, 1.1f).Ball(0.17f, 0).Pop();
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), 0.16f, 0.12f, 6);
        }

        // Elbow or knee at the origin, down to the sole of the paw at y = length (the paw is its own bone)
        private static void BearLower(ModelBuilder b, float length)
        {
            Paint(b, BearFur);
            b.Ball(0.12f, 0);
            b.Tube(P(0f, 0f, 0f), P(0f, length - 0.11f, 0f), 0.115f, 0.09f, 6);
        }

        // The tracking collar in the neck's space: a band round it, a box with a light at the throat and
        // a stub of aerial at the back, where the rider behind sees it
        private static void Collar(ModelBuilder b)
        {
            Paint(b, BearCollar);
            b.Tube(P(0f, 0.05f, 0f), P(0f, 0.125f, 0f), 0.275f, 0.258f, 8, true, true);
            b.Push().Translate(0f, 0.06f, 0.36f).Box(0.05f, 0.05f, 0.03f).Pop();

            Paint(b, BearTracker);
            b.Push().Translate(0f, 0.08f, 0.295f).Box(0.15f, 0.13f, 0.1f).Pop();
            b.Push().Translate(0f, 0.09f, -0.275f).Box(0.09f, 0.09f, 0.05f).Pop();
            b.Tube(P(0f, 0.12f, -0.285f), P(0f, 0.3f, -0.34f), 0.018f, 0.012f, 4);
        }

        #endregion

        #region Fox

        private static void Fox(ModelBuilder b, CritterBone bone)
        {
            CritterShape u = CritterRig.Shape(CritterKind.Fox);
            switch (bone)
            {
                case CritterBone.Chest:
                    Paint(b, FoxFur);
                    b.Push().Translate(0f, 0.01f, 0.12f).Scale(0.14f, 0.15f, 0.26f).Ball(1f, 1).Pop();
                    b.Push().Translate(0f, -0.03f, 0.3f).Scale(0.11f, 0.12f, 0.09f).Ball(1f, 0).Pop();      // chest ruff
                    break;

                case CritterBone.Hips:
                    Paint(b, FoxFur);
                    b.Push().Translate(0f, 0f, -0.11f).Scale(0.13f, 0.14f, 0.24f).Ball(1f, 1).Pop();
                    break;

                case CritterBone.Neck:
                    Paint(b, FoxFur);
                    b.Tube(P(0f, 0f, 0f), P(0f, u.NeckLength, 0f), 0.085f, 0.07f, 6);
                    break;

                case CritterBone.Head:
                    Paint(b, FoxFur);
                    b.Push().Translate(0f, 0.04f, 0.02f).Scale(1.05f, 0.95f, 1f).Ball(0.1f, 1).Pop();
                    b.Push().Translate(0f, 0f, 0.08f).RotateX(95f).Cone(0.055f, 0.022f, 0.12f, 6).Pop();     // muzzle
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Push().Translate(s * 0.06f, 0.11f, -0.01f).RotateZ(-s * 25f).Scale(1f, 1f, 0.55f).Cone(0.045f, 0f, 0.09f, 4).Pop();
                    }
                    // Dark, glossy and big enough to give a hidden fox away: a 6 cm nose, 5 x 6.5 cm eyes
                    Paint(b, FoxDark);
                    b.Push().Translate(0f, -0.012f, 0.205f).Ball(0.03f, 0).Pop();
                    for (int s = -1; s <= 1; s += 2)
                    {
                        b.Push().Translate(s * 0.048f, 0.065f, 0.095f).Scale(1f, 1.3f, 0.6f).Ball(0.025f, 0).Pop();
                    }
                    break;

                case CritterBone.TailBase:
                    FoxTail(b, u.TailBase, 0.05f, 0.085f, false);
                    break;
                case CritterBone.TailMid:
                    FoxTail(b, u.TailMid, 0.085f, 0.095f, false);
                    break;
                case CritterBone.TailTip:
                    FoxTail(b, u.TailTip, 0.095f, 0.04f, true);
                    break;

                case CritterBone.FrontUpperL:
                case CritterBone.FrontUpperR:
                    FoxUpper(b, u.FrontUpper);
                    break;
                case CritterBone.HindUpperL:
                case CritterBone.HindUpperR:
                    FoxUpper(b, u.HindUpper);
                    break;
                case CritterBone.FrontLowerL:
                case CritterBone.FrontLowerR:
                    FoxLower(b, u.FrontLower);
                    break;
                case CritterBone.HindLowerL:
                case CritterBone.HindLowerR:
                    FoxLower(b, u.HindLower);
                    break;

                case CritterBone.FrontPawL:
                case CritterBone.FrontPawR:
                case CritterBone.HindPawL:
                case CritterBone.HindPawR:
                    Paint(b, FoxFur);
                    b.Push().Translate(0f, -0.02f, 0.02f).Box(0.06f, 0.04f, 0.08f).Pop();
                    break;
            }
        }

        // The big brush: three fat pieces, each with a joint ball so the bends stay round
        private static void FoxTail(ModelBuilder b, float length, float r0, float r1, bool tip)
        {
            Paint(b, FoxFur);
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), r0, r1, 5);
            b.Ball(r0 * 1.05f, 0);
            if (tip) b.Push().Translate(0f, length, 0f).Ball(0.05f, 0).Pop();
        }

        private static void FoxUpper(ModelBuilder b, float length)
        {
            Paint(b, FoxFur);
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), 0.045f, 0.03f, 4);
        }

        // Knee at the origin, down to the sole of the paw at y = length (the paw is its own bone)
        private static void FoxLower(ModelBuilder b, float length)
        {
            Paint(b, FoxFur);
            b.Tube(P(0f, 0f, 0f), P(0f, length - 0.02f, 0f), 0.03f, 0.026f, 4);
        }

        #endregion
    }
}
