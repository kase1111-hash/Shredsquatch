using System;
using Shredsquatch.Npc;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The riders on the slope as chunky, flat-shaded toys: one model per bone (NpcBone order),
    /// each built in that bone's own space (see NpcBone and NpcRig), so the game can skin them
    /// into one mesh per rider. A part name is one surface: the same name always has the same
    /// finish across a rider's bones, and a rider uses at most eight of them. Outfits are
    /// original designs in the spirit of 80s and 90s ski films.
    /// </summary>
    public static class NpcArt
    {
        public const int MaxParts = 8;

        private sealed class Finish
        {
            public string Name;
            public ArtColor Color;
            public ArtColor Emission;
            public float Smoothness;
            public float Metallic;
        }

        private enum Hat { None, Headband, Beanie, Helmet, FurHat, BobbleCap, Earmuffs }

        private enum Hair { None, Mullet, Tufts, Ponytail, SideTufts, Slicked }

        private enum Eyewear { None, Aviators, Shades, Goggles }

        private enum Detail { Flash, Plaid, ChestStripe, FurCollar, Chevron, FairIsle, Fluffy, SuitAndTie }

        private sealed class Outfit
        {
            public NpcStyle Style;
            public Finish Top, Bottom, Accent, Skin, HairColour, Gear, Dark;
            public Finish Gloves, Boots, Cuffs, Poles, Grips, Lens, Stripe;
            public Hat Hat;
            public Hair Hair;
            public Eyewear Eyewear;
            public Detail Detail;
            public bool Moustache, Beard, GogglesUp, Socks;

            /// <summary>A briefcase hangs from the left glove by its handle.</summary>
            public bool Briefcase;

            /// <summary>Baggy clothes: wider torso and limbs.</summary>
            public float Bulk = 1f;
        }

        /// <summary>The rider's body: one model per bone, in NpcBone order (bones a style does not use are empty).</summary>
        public static ArtModel[] BuildBody(NpcArchetype archetype)
        {
            return BuildBody(archetype, true);
        }

        /// <summary>
        /// The body with or without its skis (skis false: a skier's boots alone, for the business
        /// mogul sitting in the snow once he has been mugged). Boarders keep their board either way.
        /// </summary>
        public static ArtModel[] BuildBody(NpcArchetype archetype, bool skis)
        {
            Outfit outfit = OutfitFor(archetype);
            var models = new ArtModel[NpcRig.BoneCount];
            for (int i = 0; i < models.Length; i++)
            {
                models[i] = BuildBone(archetype, outfit, (NpcBone)i, skis);
            }
            return models;
        }

        /// <summary>
        /// The business mogul's gold (his skis, poles and clasps) as a bare surface with no
        /// triangles: the material the gold flecks of a mug are drawn with, the same as his skis'.
        /// </summary>
        public static ArtPart GoldFinish()
        {
            Finish f = OutfitFor(NpcArchetype.BusinessMogul).Gear;
            return new ArtPart { Name = f.Name, Color = f.Color, Emission = f.Emission, Smoothness = f.Smoothness, Metallic = f.Metallic };
        }

        public static ArtModel BuildBone(NpcArchetype archetype, NpcBone bone)
        {
            return BuildBone(archetype, OutfitFor(archetype), bone, true);
        }

        /// <summary>One bone's model, with or without the skis (see BuildBody).</summary>
        public static ArtModel BuildBone(NpcArchetype archetype, NpcBone bone, bool skis)
        {
            return BuildBone(archetype, OutfitFor(archetype), bone, skis);
        }

        private static ArtModel BuildBone(NpcArchetype archetype, Outfit o, NpcBone bone, bool skis)
        {
            var b = new ModelBuilder("Npc/" + archetype + "/" + bone + (skis ? "" : "/NoSkis"));
            switch (bone)
            {
                case NpcBone.Torso: Torso(b, o); break;
                case NpcBone.Head: Head(b, o); break;
                case NpcBone.UpperArmL:
                case NpcBone.UpperArmR: UpperArm(b, o); break;
                case NpcBone.ForearmL: Forearm(b, o, true); break;
                case NpcBone.ForearmR: Forearm(b, o, false); break;
                case NpcBone.ThighL:
                case NpcBone.ThighR: Thigh(b, o); break;
                case NpcBone.ShinL:
                case NpcBone.ShinR: Shin(b, o); break;
                case NpcBone.FootL:
                case NpcBone.FootR: Foot(b, o, skis); break;
                case NpcBone.PoleL:
                case NpcBone.PoleR: if (o.Style == NpcStyle.Skier) Pole(b, o); break;
                case NpcBone.Board: if (o.Style == NpcStyle.Boarder) Board(b, o); break;
            }
            return b.Build();
        }

        #region Outfits

        private static Finish F(string name, float r, float g, float b, float smoothness, float metallic = 0f, float glow = 0f)
        {
            var color = new ArtColor(r, g, b);
            return new Finish
            {
                Name = name,
                Color = color,
                Emission = glow > 0f ? color.Scaled(glow) : ArtColor.Black,
                Smoothness = smoothness,
                Metallic = metallic
            };
        }

        private static Outfit OutfitFor(NpcArchetype archetype)
        {
            switch (archetype)
            {
                case NpcArchetype.PowderBro: return PowderBro();
                case NpcArchetype.Instructor: return Instructor();
                case NpcArchetype.LodgeSnob: return LodgeSnob();
                case NpcArchetype.Rival: return Rival();
                case NpcArchetype.OldTimer: return OldTimer();
                case NpcArchetype.SkiBunny: return SkiBunny();
                case NpcArchetype.BusinessMogul: return BusinessMogul();
                default: return HotDogger();
            }
        }

        // Teal one-piece with a hot pink flash, pink headband, blond mullet, red skis
        private static Outfit HotDogger()
        {
            Finish suit = F("Suit", 0.10f, 0.76f, 0.71f, 0.25f);
            Finish flash = F("Flash", 1.00f, 0.25f, 0.64f, 0.25f, 0f, 0.22f);
            Finish white = F("White", 0.95f, 0.96f, 1.00f, 0.25f);
            Finish dark = F("Dark", 0.12f, 0.12f, 0.15f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = suit, Bottom = suit, Accent = flash,
                Skin = F("Skin", 1.00f, 0.80f, 0.66f, 0.25f),
                HairColour = F("Hair", 1.00f, 0.86f, 0.35f, 0.30f),
                Gear = F("Skis", 0.90f, 0.12f, 0.14f, 0.50f),
                Dark = dark, Gloves = white, Boots = white, Cuffs = flash, Poles = dark, Grips = flash,
                Stripe = flash, Lens = dark,
                Hat = Hat.Headband, Hair = Hair.Mullet, Eyewear = Eyewear.None, Detail = Detail.Flash
            };
        }

        // Baggy red flannel, olive pants, orange beanie with lime goggles up, lime board
        private static Outfit PowderBro()
        {
            Finish dark = F("Dark", 0.13f, 0.13f, 0.16f, 0.25f);
            Finish beanie = F("Beanie", 1.00f, 0.52f, 0.08f, 0.10f, 0f, 0.10f);
            Finish board = F("Board", 0.55f, 0.90f, 0.15f, 0.50f, 0f, 0.08f);
            return new Outfit
            {
                Style = NpcStyle.Boarder,
                Top = F("Flannel", 0.85f, 0.16f, 0.14f, 0.12f),
                Bottom = F("Pants", 0.42f, 0.48f, 0.22f, 0.12f),
                Accent = beanie,
                Skin = F("Skin", 0.86f, 0.62f, 0.44f, 0.25f),
                HairColour = F("Hair", 0.42f, 0.26f, 0.12f, 0.25f),
                Gear = board, Dark = dark, Gloves = beanie, Boots = dark, Cuffs = dark,
                Poles = dark, Grips = dark, Stripe = dark, Lens = board,
                Hat = Hat.Beanie, Hair = Hair.Tufts, Eyewear = Eyewear.None, Detail = Detail.Plaid,
                GogglesUp = true, Bulk = 1.12f
            };
        }

        // Red jacket with a white stripe, white trousers, aviators, mullet and moustache, navy skis
        private static Outfit Instructor()
        {
            Finish white = F("White", 0.95f, 0.96f, 1.00f, 0.25f);
            Finish dark = F("Dark", 0.10f, 0.10f, 0.12f, 0.25f);
            Finish skis = F("Skis", 0.12f, 0.18f, 0.48f, 0.50f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = F("Jacket", 0.88f, 0.12f, 0.12f, 0.25f),
                Bottom = white, Accent = white,
                Skin = F("Skin", 0.96f, 0.74f, 0.58f, 0.25f),
                HairColour = F("Hair", 0.45f, 0.27f, 0.12f, 0.30f),
                Gear = skis, Dark = dark, Gloves = dark, Boots = dark, Cuffs = white, Poles = skis, Grips = dark,
                Stripe = white, Lens = F("Lens", 0.15f, 0.55f, 0.65f, 0.90f, 0.35f, 0.15f),
                Hat = Hat.None, Hair = Hair.Mullet, Eyewear = Eyewear.Aviators, Detail = Detail.ChestStripe,
                Moustache = true
            };
        }

        // Gold jacket, fur hat, collar and cuffs, black stretch pants, shades, white skis, gold poles
        private static Outfit LodgeSnob()
        {
            Finish gold = F("Gold", 0.98f, 0.74f, 0.18f, 0.30f, 0f, 0.06f);
            Finish fur = F("Fur", 0.96f, 0.92f, 0.82f, 0.06f);
            Finish black = F("Pants", 0.10f, 0.10f, 0.12f, 0.30f);
            Finish skis = F("Skis", 0.95f, 0.95f, 0.98f, 0.50f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = gold, Bottom = black, Accent = fur,
                Skin = F("Skin", 1.00f, 0.84f, 0.74f, 0.25f),
                HairColour = fur,
                Gear = skis, Dark = black, Gloves = black, Boots = skis, Cuffs = fur, Poles = gold, Grips = black,
                Stripe = gold, Lens = F("Shades", 0.06f, 0.06f, 0.08f, 0.90f, 0.30f),
                Hat = Hat.FurHat, Hair = Hair.None, Eyewear = Eyewear.Shades, Detail = Detail.FurCollar
            };
        }

        // Blue team suit with a yellow chevron, navy pants, helmet, orange mirrored goggles, white board
        private static Outfit Rival()
        {
            Finish team = F("Team", 0.12f, 0.36f, 0.95f, 0.30f);
            Finish stripe = F("Stripe", 1.00f, 0.85f, 0.10f, 0.25f, 0f, 0.14f);
            Finish dark = F("Dark", 0.10f, 0.10f, 0.12f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Boarder,
                Top = team, Bottom = F("Pants", 0.08f, 0.12f, 0.35f, 0.25f), Accent = stripe,
                Skin = F("Skin", 0.55f, 0.36f, 0.24f, 0.25f),
                HairColour = dark,
                Gear = F("Board", 0.95f, 0.95f, 0.98f, 0.50f), Dark = dark, Gloves = dark, Boots = dark,
                Cuffs = stripe, Poles = dark, Grips = dark, Stripe = stripe,
                Lens = F("Mirror", 1.00f, 0.55f, 0.15f, 0.90f, 0.40f, 0.15f),
                Hat = Hat.Helmet, Hair = Hair.None, Eyewear = Eyewear.Goggles, Detail = Detail.Chevron
            };
        }

        // Cream jumper with red bands, red bobble cap and socks, tweed breeches, white beard, wooden skis
        private static Outfit OldTimer()
        {
            Finish wool = F("Wool", 0.93f, 0.88f, 0.76f, 0.08f);
            Finish knit = F("Knit", 0.80f, 0.16f, 0.16f, 0.10f, 0f, 0.08f);
            Finish tweed = F("Tweed", 0.48f, 0.33f, 0.20f, 0.12f);
            Finish wood = F("Wood", 0.72f, 0.47f, 0.24f, 0.45f);
            Finish dark = F("Dark", 0.14f, 0.11f, 0.10f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = wool, Bottom = tweed, Accent = knit,
                Skin = F("Skin", 0.98f, 0.72f, 0.60f, 0.25f),
                HairColour = F("Beard", 0.92f, 0.92f, 0.94f, 0.15f),
                Gear = wood, Dark = dark, Gloves = knit, Boots = tweed, Cuffs = knit, Poles = wood, Grips = dark,
                Stripe = knit, Lens = dark,
                Hat = Hat.BobbleCap, Hair = Hair.SideTufts, Eyewear = Eyewear.None, Detail = Detail.FairIsle,
                Beard = true, Socks = true
            };
        }

        // Pastel pink one-piece, white fluffy trim and earmuffs, mint belt, ponytail, lilac board
        private static Outfit SkiBunny()
        {
            Finish pastel = F("Pastel", 1.00f, 0.72f, 0.86f, 0.25f);
            Finish mint = F("Mint", 0.55f, 0.95f, 0.80f, 0.25f, 0f, 0.14f);
            Finish fluff = F("Fluff", 0.98f, 0.98f, 1.00f, 0.08f);
            Finish dark = F("Dark", 0.12f, 0.10f, 0.12f, 0.25f);
            return new Outfit
            {
                Style = NpcStyle.Boarder,
                Top = pastel, Bottom = pastel, Accent = mint,
                Skin = F("Skin", 0.66f, 0.45f, 0.30f, 0.25f),
                HairColour = F("Hair", 0.24f, 0.14f, 0.08f, 0.30f),
                Gear = F("Board", 0.74f, 0.58f, 1.00f, 0.50f), Dark = dark, Gloves = fluff, Boots = fluff,
                Cuffs = fluff, Poles = dark, Grips = dark, Stripe = mint, Lens = dark,
                Hat = Hat.Earmuffs, Hair = Hair.Ponytail, Eyewear = Eyewear.None, Detail = Detail.Fluffy
            };
        }

        // Charcoal suit, white shirt and red tie, slicked-back black hair, dark shades, a black
        // briefcase, gold skis and gold poles
        private static Outfit BusinessMogul()
        {
            Finish suit = F("Suit", 0.16f, 0.17f, 0.22f, 0.25f);
            Finish shirt = F("Shirt", 0.96f, 0.96f, 0.98f, 0.25f);
            Finish dark = F("Dark", 0.07f, 0.07f, 0.08f, 0.30f);
            Finish gold = F("Skis", 1.00f, 0.80f, 0.22f, 0.55f, 0.40f, 0.30f);
            return new Outfit
            {
                Style = NpcStyle.Skier,
                Top = suit, Bottom = suit, Accent = F("Tie", 0.85f, 0.10f, 0.14f, 0.25f),
                Skin = F("Skin", 0.98f, 0.78f, 0.64f, 0.25f),
                HairColour = F("Hair", 0.10f, 0.08f, 0.07f, 0.50f),
                Gear = gold, Dark = dark, Gloves = dark, Boots = dark, Cuffs = shirt, Poles = gold, Grips = dark,
                Stripe = shirt, Lens = F("Shades", 0.05f, 0.05f, 0.07f, 0.85f),
                Hat = Hat.None, Hair = Hair.Slicked, Eyewear = Eyewear.Shades, Detail = Detail.SuitAndTie,
                Briefcase = true
            };
        }

        #endregion

        #region Bones

        private static void Paint(ModelBuilder b, Finish f)
        {
            b.Paint(f.Name, f.Color, f.Emission, f.Smoothness, f.Metallic);
        }

        private static Vec3 P(float x, float y, float z)
        {
            return new Vec3(x, y, z);
        }

        // Pelvis at the origin, the spine up +Y, the chest toward +Z
        private static void Torso(ModelBuilder b, Outfit o)
        {
            float k = o.Bulk;

            Paint(b, o.Bottom);
            b.Push().Translate(0f, -0.11f, -0.01f).TaperedBox(0.30f * k, 0.22f * k, 0.20f, 0.33f * k, 0.23f * k).Pop();

            Paint(b, o.Top);
            b.Push().Translate(0f, 0.06f, 0f).TaperedBox(0.33f * k, 0.235f * k, 0.34f, 0.42f * k, 0.26f * k).Pop();
            b.Push().Translate(0f, 0.445f, 0f).Box(0.47f * k, 0.11f, 0.25f * k).Pop();

            Paint(b, o.Skin);
            b.Tube(P(0f, 0.48f, 0f), P(0f, 0.57f, 0f), 0.062f, 0.058f, 6);

            float front = 0.13f * k;
            switch (o.Detail)
            {
                case Detail.Flash:
                    // A lightning flash across the chest and back, a zip and a neon collar
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.25f, front + 0.005f).RotateZ(28f).Box(0.40f, 0.075f, 0.02f).Pop();
                    b.Push().Translate(0f, 0.25f, -front - 0.005f).RotateZ(-28f).Box(0.40f, 0.075f, 0.02f).Pop();
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.52f, 0f), 0.085f, 0.08f, 8);
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, 0.27f, front + 0.008f).Box(0.022f, 0.30f, 0.012f).Pop();
                    break;

                case Detail.Plaid:
                    // Flannel checks: dark bands round the body and down the front
                    Paint(b, o.Dark);
                    b.Push().Translate(0f, 0.16f, 0f).Box(0.375f * k, 0.045f, 0.255f * k).Pop();
                    b.Push().Translate(0f, 0.31f, 0f).Box(0.41f * k, 0.045f, 0.265f * k).Pop();
                    b.Push().Translate(-0.08f, 0.24f, front + 0.004f).Box(0.035f, 0.34f, 0.012f).Pop();
                    b.Push().Translate(0.08f, 0.24f, front + 0.004f).Box(0.035f, 0.34f, 0.012f).Pop();
                    break;

                case Detail.ChestStripe:
                    // A white band across the chest and a white collar
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.30f, 0f).Box(0.405f * k, 0.07f, 0.268f * k).Pop();
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.53f, 0f), 0.085f, 0.08f, 8);
                    break;

                case Detail.FurCollar:
                    // A big fur collar and a row of black buttons
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0.43f, 0f), P(0f, 0.55f, 0f), 0.125f, 0.105f, 8);
                    Paint(b, o.Dark);
                    for (int i = 0; i < 3; i++)
                    {
                        b.Push().Translate(0f, 0.12f + 0.09f * i, front + 0.004f).Box(0.03f, 0.03f, 0.02f).Pop();
                    }
                    break;

                case Detail.Chevron:
                    // Team colours: a chevron on the chest and a band over the shoulders
                    Paint(b, o.Stripe);
                    b.Push().Translate(-0.075f, 0.26f, front + 0.005f).RotateZ(-35f).Box(0.21f, 0.055f, 0.02f).Pop();
                    b.Push().Translate(0.075f, 0.26f, front + 0.005f).RotateZ(35f).Box(0.21f, 0.055f, 0.02f).Pop();
                    b.Push().Translate(0f, 0.40f, 0f).Box(0.48f * k, 0.035f, 0.262f * k).Pop();
                    break;

                case Detail.FairIsle:
                    // Knitted bands and a roll neck
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.18f, 0f).Box(0.38f * k, 0.05f, 0.256f * k).Pop();
                    b.Push().Translate(0f, 0.36f, 0f).Box(0.42f * k, 0.06f, 0.268f * k).Pop();
                    Paint(b, o.Top);
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.56f, 0f), 0.078f, 0.072f, 8);
                    break;

                case Detail.Fluffy:
                    // A fluffy collar and a mint belt
                    Paint(b, o.Cuffs);
                    b.Tube(P(0f, 0.45f, 0f), P(0f, 0.54f, 0f), 0.1f, 0.09f, 6);
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.085f, 0f).Box(0.345f * k, 0.05f, 0.245f * k).Pop();
                    break;

                case Detail.SuitAndTie:
                    // The shirt in the open front of the jacket and its collar, a tie down the middle
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.33f, front + 0.004f).Box(0.13f, 0.20f, 0.012f).Pop();
                    b.Tube(P(0f, 0.46f, 0f), P(0f, 0.52f, 0f), 0.075f, 0.072f, 8);
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.415f, front + 0.012f).Box(0.05f, 0.04f, 0.02f).Pop();
                    b.Push().Translate(0f, 0.30f, front + 0.012f).Box(0.045f, 0.20f, 0.012f).Pop();
                    b.Push().Translate(0f, 0.195f, front + 0.012f).RotateZ(45f).Box(0.032f, 0.032f, 0.012f).Pop();
                    break;
            }
        }

        // Neck at the origin, the head's centre HeadCentre above it, the face toward +Z
        private static void Head(ModelBuilder b, Outfit o)
        {
            const float c = NpcRig.HeadCentre;
            const float r = NpcRig.HeadRadius;

            Paint(b, o.Skin);
            b.Push().Translate(0f, c, 0f).Ball(r, 1).Pop();
            b.Push().Translate(0f, c - 0.01f, r - 0.005f).Box(0.045f, 0.05f, 0.05f).Pop();

            Paint(b, o.Dark);
            if (o.Eyewear == Eyewear.None)
            {
                b.Push().Translate(-0.055f, c + 0.025f, r - 0.01f).Box(0.032f, 0.048f, 0.02f).Pop();
                b.Push().Translate(0.055f, c + 0.025f, r - 0.01f).Box(0.032f, 0.048f, 0.02f).Pop();
            }
            b.Push().Translate(0f, c - 0.065f, r - 0.022f).Box(0.06f, 0.016f, 0.02f).Pop();

            HeadHair(b, o, c);
            HeadWear(b, o, c, r);
            HeadEyewear(b, o, c, r);

            if (o.Moustache)
            {
                Paint(b, o.HairColour);
                b.Push().Translate(0f, c - 0.035f, r - 0.012f).Box(0.11f, 0.028f, 0.03f).Pop();
                b.Push().Translate(-0.056f, c - 0.055f, r - 0.02f).Box(0.026f, 0.045f, 0.026f).Pop();
                b.Push().Translate(0.056f, c - 0.055f, r - 0.02f).Box(0.026f, 0.045f, 0.026f).Pop();
            }

            if (o.Beard)
            {
                Paint(b, o.HairColour);
                b.Push().Translate(0f, c - 0.085f, 0.075f).Scale(1.15f, 1f, 0.85f).Ball(0.105f, 0).Pop();
            }
        }

        private static void HeadHair(ModelBuilder b, Outfit o, float c)
        {
            switch (o.Hair)
            {
                case Hair.Mullet:
                    // Big on top, business at the back
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, c + 0.07f, -0.005f).TaperedBox(0.33f, 0.33f, 0.11f, 0.25f, 0.26f).Pop();
                    b.Push().Translate(0f, c - 0.05f, -0.115f).Box(0.27f, 0.21f, 0.1f).Pop();
                    break;

                case Hair.Tufts:
                    // Scruff under a beanie
                    Paint(b, o.HairColour);
                    b.Push().Translate(-0.15f, c + 0.0f, -0.02f).Box(0.05f, 0.07f, 0.09f).Pop();
                    b.Push().Translate(0.15f, c + 0.0f, -0.02f).Box(0.05f, 0.07f, 0.09f).Pop();
                    b.Push().Translate(0f, c - 0.03f, -0.13f).Box(0.2f, 0.09f, 0.06f).Pop();
                    break;

                case Hair.Ponytail:
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, c + 0.07f, -0.005f).TaperedBox(0.33f, 0.33f, 0.11f, 0.25f, 0.26f).Pop();
                    b.Tube(P(0f, c + 0.1f, -0.15f), P(0f, c - 0.13f, -0.27f), 0.06f, 0.03f, 6);
                    Paint(b, o.Accent);
                    b.Tube(P(0f, c + 0.1f, -0.14f), P(0f, c + 0.065f, -0.16f), 0.066f, 0.064f, 6);
                    break;

                case Hair.SideTufts:
                    Paint(b, o.HairColour);
                    b.Push().Translate(-0.152f, c + 0.01f, -0.03f).Box(0.04f, 0.07f, 0.08f).Pop();
                    b.Push().Translate(0.152f, c + 0.01f, -0.03f).Box(0.04f, 0.07f, 0.08f).Pop();
                    break;

                case Hair.Slicked:
                    // Combed straight back, close to the head, with a neat edge at the nape
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, c + 0.035f, -0.02f).TaperedBox(0.322f, 0.31f, 0.135f, 0.25f, 0.25f).Pop();
                    b.Push().Translate(0f, c - 0.035f, -0.125f).Box(0.26f, 0.12f, 0.07f).Pop();
                    break;
            }
        }

        private static void HeadWear(ModelBuilder b, Outfit o, float c, float r)
        {
            switch (o.Hat)
            {
                case Hat.Headband:
                    Paint(b, o.Accent);
                    b.Tube(P(0f, c + 0.03f, 0f), P(0f, c + 0.072f, 0f), 0.168f, 0.166f, 10, false, false);
                    break;

                case Hat.Beanie:
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, c + 0.04f, -0.01f).RotateX(-12f).Cone(0.172f, 0.09f, 0.17f, 8).Pop();
                    b.Tube(P(0f, c + 0.03f, -0.005f), P(0f, c + 0.085f, -0.005f), 0.178f, 0.176f, 8, false, false);
                    if (o.GogglesUp)
                    {
                        Paint(b, o.Dark);
                        b.Tube(P(0f, c + 0.09f, -0.01f), P(0f, c + 0.12f, -0.01f), 0.172f, 0.165f, 8, false, false);
                        Paint(b, o.Lens);
                        b.Push().Translate(0f, c + 0.105f, 0.155f).RotateX(-15f).Box(0.2f, 0.065f, 0.045f).Pop();
                    }
                    break;

                case Hat.Helmet:
                    Paint(b, o.Top);
                    b.Push().Translate(0f, c + 0.06f, -0.005f).Scale(1.04f, 0.92f, 1.08f).Ball(0.172f, 1).Pop();
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, c + 0.218f, -0.005f).Box(0.05f, 0.03f, 0.3f).Pop();
                    break;

                case Hat.FurHat:
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, c + 0.055f, 0f).Cone(0.185f, 0.2f, 0.21f, 10).Pop();
                    break;

                case Hat.BobbleCap:
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, c + 0.05f, 0f).Cone(0.168f, 0.1f, 0.13f, 8).Pop();
                    Paint(b, o.Top);
                    b.Tube(P(0f, c + 0.045f, 0f), P(0f, c + 0.085f, 0f), 0.174f, 0.172f, 8, false, false);
                    b.Push().Translate(0f, c + 0.21f, 0f).Ball(0.06f, 0).Pop();
                    break;

                case Hat.Earmuffs:
                    Paint(b, o.Cuffs);
                    b.Push().Translate(-0.158f, c - 0.005f, 0f).Ball(0.068f, 0).Pop();
                    b.Push().Translate(0.158f, c - 0.005f, 0f).Ball(0.068f, 0).Pop();
                    Paint(b, o.Accent);
                    b.Tube(P(-0.15f, c + 0.04f, 0f), P(0f, c + 0.195f, 0f), 0.018f, 0.018f, 5);
                    b.Tube(P(0f, c + 0.195f, 0f), P(0.15f, c + 0.04f, 0f), 0.018f, 0.018f, 5);
                    break;
            }
        }

        private static void HeadEyewear(ModelBuilder b, Outfit o, float c, float r)
        {
            switch (o.Eyewear)
            {
                case Eyewear.Aviators:
                    Paint(b, o.Lens);
                    b.Push().Translate(-0.052f, c + 0.022f, r).Box(0.075f, 0.058f, 0.02f).Pop();
                    b.Push().Translate(0.052f, c + 0.022f, r).Box(0.075f, 0.058f, 0.02f).Pop();
                    Paint(b, o.Dark);
                    b.Push().Translate(0f, c + 0.042f, r + 0.002f).Box(0.032f, 0.012f, 0.012f).Pop();
                    b.Push().Translate(-0.149f, c + 0.035f, 0.07f).Box(0.01f, 0.012f, 0.15f).Pop();
                    b.Push().Translate(0.149f, c + 0.035f, 0.07f).Box(0.01f, 0.012f, 0.15f).Pop();
                    break;

                case Eyewear.Shades:
                    Paint(b, o.Lens);
                    b.Push().Translate(0f, c + 0.024f, r - 0.002f).Box(0.21f, 0.05f, 0.022f).Pop();
                    b.Push().Translate(-0.149f, c + 0.03f, 0.07f).Box(0.01f, 0.014f, 0.15f).Pop();
                    b.Push().Translate(0.149f, c + 0.03f, 0.07f).Box(0.01f, 0.014f, 0.15f).Pop();
                    break;

                case Eyewear.Goggles:
                    Paint(b, o.Dark);
                    b.Push().Translate(0f, c + 0.025f, 0.178f).Box(0.27f, 0.1f, 0.03f).Pop();
                    b.Push().Translate(-0.172f, c + 0.025f, 0.06f).Box(0.02f, 0.035f, 0.17f).Pop();
                    b.Push().Translate(0.172f, c + 0.025f, 0.06f).Box(0.02f, 0.035f, 0.17f).Pop();
                    Paint(b, o.Lens);
                    b.Push().Translate(0f, c + 0.025f, 0.19f).Box(0.24f, 0.078f, 0.03f).Pop();
                    break;
            }
        }

        // Shoulder at the origin, the elbow UpperArmLength along +Y
        private static void UpperArm(ModelBuilder b, Outfit o)
        {
            float k = o.Bulk;
            const float length = NpcRig.UpperArmLength;

            Paint(b, o.Top);
            b.Push().Translate(0f, 0.02f, 0f).Ball(0.088f * k, 0).Pop();
            b.Tube(P(0f, 0f, 0f), P(0f, length, 0f), 0.078f * k, 0.068f * k, 6);
            b.Push().Translate(0f, length, 0f).Ball(0.066f * k, 0).Pop();

            switch (o.Detail)
            {
                case Detail.Plaid:
                    Paint(b, o.Dark);
                    b.Tube(P(0f, 0.12f, 0f), P(0f, 0.17f, 0f), 0.081f * k, 0.079f * k, 6);
                    break;
                case Detail.FairIsle:
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0.1f, 0f), P(0f, 0.15f, 0f), 0.081f * k, 0.079f * k, 6);
                    break;
                case Detail.Chevron:
                case Detail.Flash:
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0.04f, 0f), P(0f, 0.08f, 0f), 0.084f * k, 0.082f * k, 6);
                    break;
            }
        }

        // Elbow at the origin, the middle of the hand ForearmLength along +Y
        private static void Forearm(ModelBuilder b, Outfit o, bool left)
        {
            float k = o.Bulk;
            const float length = NpcRig.ForearmLength;

            Paint(b, o.Top);
            b.Tube(P(0f, 0f, 0f), P(0f, 0.2f, 0f), 0.066f * k, 0.058f * k, 6);

            Paint(b, o.Cuffs);
            b.Tube(P(0f, 0.18f, 0f), P(0f, 0.226f, 0f), 0.072f * k, 0.07f * k, 6);

            Paint(b, o.Gloves);
            b.Push().Translate(0f, length, 0f).Scale(1f, 1.15f, 0.9f).Ball(0.068f, 0).Pop();
            b.Push().Translate(0f, length - 0.02f, 0.055f).Box(0.035f, 0.055f, 0.035f).Pop();

            if (left && o.Briefcase) Briefcase(b, o, length);
        }

        // A briefcase held by its handle in the left glove. The left forearm rides pointing
        // forward, down and in, so in the bone's own space the way down is about (0.61, 0.66,
        // -0.43) whether the rider leans, plants a pole or stands: the case hangs that way
        // (its +Y up toward the hand, its length along the way the rider goes).
        private static void Briefcase(ModelBuilder b, Outfit o, float length)
        {
            b.Push().Translate(0f, length, 0f).RotateX(-44f).RotateY(-14f).RotateZ(141f);

            Paint(b, o.Dark);
            b.Push().Translate(0f, -0.06f, 0f).Box(0.02f, 0.05f, 0.10f).Pop();
            b.Push().Translate(0f, -0.195f, 0f).Box(0.075f, 0.22f, 0.32f).Pop();

            // Gold clasps on the outer face
            Paint(b, o.Gear);
            b.Push().Translate(-0.0425f, -0.11f, -0.09f).Box(0.012f, 0.025f, 0.035f).Pop();
            b.Push().Translate(-0.0425f, -0.11f, 0.09f).Box(0.012f, 0.025f, 0.035f).Pop();

            b.Pop();
        }

        // Hip at the origin, the knee ThighLength along +Y
        private static void Thigh(ModelBuilder b, Outfit o)
        {
            float k = o.Bulk;
            Paint(b, o.Bottom);
            b.Push().Translate(0f, 0.02f, 0f).Ball(0.1f * k, 0).Pop();
            b.Tube(P(0f, 0f, 0f), P(0f, NpcRig.ThighLength, 0f), 0.098f * k, 0.088f * k, 6);
        }

        // Knee at the origin, the ankle ShinLength along +Y
        private static void Shin(ModelBuilder b, Outfit o)
        {
            float k = o.Bulk;
            Paint(b, o.Bottom);
            b.Ball(0.09f * k, 0);

            Paint(b, o.Socks ? o.Accent : o.Bottom);
            float flare = o.Style == NpcStyle.Boarder ? 1.12f : 1f;
            b.Tube(P(0f, 0f, 0f), P(0f, NpcRig.ShinLength, 0f), 0.085f * k, 0.075f * k * flare, 6);
        }

        // Ankle at the origin, the deck (ski or board top) under the sole, the toe toward +Z
        private static void Foot(ModelBuilder b, Outfit o, bool skis)
        {
            float sole = NpcRig.DeckHeight - NpcRig.AnkleHeight;     // -0.10

            Paint(b, o.Boots);
            b.Push().Translate(0f, sole + 0.07f, 0.035f).Box(0.13f, 0.14f, 0.28f).Pop();
            b.Push().Translate(0f, 0.06f, 0f).Box(0.15f, 0.12f, 0.16f).Pop();

            if (o.Style != NpcStyle.Skier) return;

            if (skis)
            {
                // A ski under the boot: flat on the snow, its tip turned up, a little kick at the tail
                float bottom = -NpcRig.AnkleHeight;
                float mid = bottom + NpcRig.DeckHeight * 0.5f;
                Paint(b, o.Gear);
                b.Push().Translate(0f, mid, 0.05f).Box(0.095f, NpcRig.DeckHeight, 1.36f).Pop();
                b.Push().Translate(0f, mid, 0.73f).RotateX(-24f).Translate(0f, 0f, 0.09f).Box(0.095f, NpcRig.DeckHeight, 0.18f).Pop();
                b.Push().Translate(0f, mid, -0.63f).RotateX(12f).Translate(0f, 0f, -0.05f).Box(0.095f, NpcRig.DeckHeight, 0.1f).Pop();
            }

            Paint(b, o.Dark);
            b.Push().Translate(0f, sole + 0.008f, 0.035f).Box(0.11f, 0.025f, 0.32f).Pop();
        }

        // Grip at the origin, the shaft down -Y to the tip
        private static void Pole(ModelBuilder b, Outfit o)
        {
            float tip = -NpcRig.PoleLength;

            Paint(b, o.Poles);
            b.Tube(P(0f, tip + 0.03f, 0f), P(0f, -0.1f, 0f), 0.011f, 0.014f, 5, false, false);
            b.Tube(P(0f, tip, 0f), P(0f, tip + 0.03f, 0f), 0f, 0.011f, 5, false, false);

            Paint(b, o.Grips);
            b.Tube(P(0f, -0.13f, 0f), P(0f, 0.06f, 0f), 0.026f, 0.023f, 6);
            b.Tube(P(0f, tip + 0.12f, 0f), P(0f, tip + 0.15f, 0f), 0.055f, 0.055f, 6);
        }

        // The rows of the board's outline ahead of its middle, and again behind it. It lies flat out to
        // where its rider rests it on the snow (NpcRig.GearReach).
        private static readonly float[] BoardRows = { 0f, 0.3f, 0.57f, 0.66f, 0.72f, 0.745f };

        // The board's middle on the snow at the origin, its nose toward +Z: the player's board
        // (BoardArt) in fewer faces
        private static void Board(ModelBuilder b, Outfit o)
        {
            const float deck = NpcRig.DeckHeight;
            const float stretch = NpcRig.BoardLength / RiderProportions.BoardLength;
            const float widen = NpcRig.BoardWidth / RiderProportions.BoardWidth;

            // Round the outline from the tail's left corner: up the right side, down the left
            int rows = 2 * BoardRows.Length - 1, count = 2 * rows;
            var foot = new Vec3[count];
            var top = new Vec3[count];
            for (int i = 0; i < rows; i++)
            {
                int row = i - (BoardRows.Length - 1);
                float z = MathF.Sign(row) * BoardRows[Math.Abs(row)], half = BoardArt.HalfWidth(z) * widen, up = BoardArt.Kick(z);
                foot[i] = P(half, up, z * stretch);
                foot[count - 1 - i] = P(-half, up, z * stretch);
                top[i] = P(half - 0.005f, up + deck, z * stretch);
                top[count - 1 - i] = P(-half + 0.005f, up + deck, z * stretch);
            }

            Paint(b, o.Gear);
            b.Soft(40f);
            ArtSheet.Strip(b, foot, top, true);
            for (int i = 0; i + 1 < rows; i++)
            {
                int left = count - 1 - i;
                ArtSheet.Quad(b, top[left], top[i], top[i + 1], top[left - 1]);
                ArtSheet.Quad(b, foot[i], foot[left], foot[left - 1], foot[i + 1]);
            }

            Vec3 right = P(1f, 0f, 0f), upwards = P(0f, 1f, 0f), ahead = P(0f, 0f, 1f);
            Paint(b, o.Stripe);
            ArtSheet.Block(b, P(0f, deck, 0f), right, upwards, ahead, 0.07f, 0.005f, 1.04f, 0.005f);

            Paint(b, o.Dark);
            for (int end = -1; end <= 1; end += 2)
            {
                ArtSheet.Block(b, P(0f, deck, end * NpcRig.StanceHalf), right, upwards, ahead, 0.24f, 0.03f, 0.15f, 0.012f);
            }
        }

        #endregion
    }
}
