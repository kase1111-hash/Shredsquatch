using System;
using Shredsquatch.Npc;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The people of the town and the lodge, on the riders' bones and in the riders' style, on foot. Their
    /// parts are named after the palette's colours (PersonTone) and carry no colour of their own: every
    /// look of a shape is the same mesh on another row of the palette.
    /// </summary>
    public static partial class NpcArt
    {
        /// <summary>One smoothness for all of a person: it is one draw.</summary>
        public const float PersonSmoothness = 0.18f;

        /// <summary>A person's body: one model a bone, in NpcBone order.</summary>
        public static ArtModel[] BuildPerson(PersonShape shape)
        {
            Outfit outfit = PersonOutfit(shape);
            var models = new ArtModel[NpcRig.BoneCount];
            for (int i = 0; i < models.Length; i++)
            {
                models[i] = BuildBone(NpcArchetype.HotDogger, outfit, (NpcBone)i, NpcKit.OnFoot);
                models[i].Name = "Person/" + shape + "/" + (NpcBone)i;
            }
            return models;
        }

        private static Finish Tone(PersonTone tone)
        {
            return F(tone.ToString(), 1f, 1f, 1f, PersonSmoothness);
        }

        private static Outfit PersonOutfit(PersonShape shape)
        {
            Finish trim = Tone(PersonTone.Trim), dark = Tone(PersonTone.Dark), accent = Tone(PersonTone.Accent);
            var o = new Outfit
            {
                Style = NpcStyle.OnFoot, Smile = true,
                Top = Tone(PersonTone.Top), Bottom = Tone(PersonTone.Bottom), Accent = accent,
                Skin = Tone(PersonTone.Skin), HairColour = Tone(PersonTone.Hair),
                Gear = dark, Dark = dark, Gloves = Tone(PersonTone.Hands), Boots = Tone(PersonTone.Boots), Cuffs = trim,
                Poles = dark, Grips = dark, Stripe = trim, Lens = Tone(PersonTone.Lens)
            };

            switch (shape)
            {
                case PersonShape.Puffy:
                    o.Detail = Detail.Puffy;
                    o.Hat = Hat.Beanie;
                    o.Hair = Hair.Tufts;
                    o.Bulk = 1.24f;
                    break;
                case PersonShape.FurCoat:
                    o.Detail = Detail.FurCollar;
                    o.Hat = Hat.FurHat;
                    o.Hair = Hair.SideTufts;
                    o.Bulk = 1.1f;
                    break;
                case PersonShape.Jumper:
                    o.Detail = Detail.FairIsle;
                    o.Hat = Hat.Headband;
                    o.Hair = Hair.Ponytail;
                    break;
                case PersonShape.Flannel:
                    o.Detail = Detail.Plaid;
                    o.Hat = Hat.FlatCap;
                    o.Hair = Hair.SideTufts;
                    o.Beard = true;
                    o.Bulk = 1.1f;
                    break;
                case PersonShape.Curls:
                    o.Detail = Detail.ChestStripe;
                    o.Hair = Hair.Curls;
                    break;
                case PersonShape.Granny:
                    o.Detail = Detail.Scarf;
                    o.Hair = Hair.Bun;
                    o.Eyewear = Eyewear.Aviators;
                    o.Bulk = 1.08f;
                    break;
                case PersonShape.Snowsuit:
                    o.Detail = Detail.Fluffy;
                    o.Hat = Hat.BobbleCap;
                    o.Hair = Hair.Tufts;
                    o.Bulk = 1.2f;
                    break;
                case PersonShape.Apron:
                    o.Detail = Detail.Apron;
                    o.Hair = Hair.Slicked;
                    o.Moustache = true;
                    o.Bulk = 1.05f;
                    break;
                case PersonShape.Baker:
                    o.Detail = Detail.Apron;
                    o.Hat = Hat.BakerCap;
                    o.Hair = Hair.Bun;
                    break;
                case PersonShape.Concierge:
                    o.Detail = Detail.SuitAndTie;
                    o.Hair = Hair.Slicked;
                    break;
                case PersonShape.Robe:
                    o.Detail = Detail.Fluffy;
                    o.Hair = Hair.Bun;
                    o.Bulk = 1.15f;
                    break;
                case PersonShape.Bather:
                    o.Detail = Detail.Towel;
                    o.Hat = Hat.BobbleCap;
                    // Not in the colour of bare shoulders
                    o.HatBand = o.Bottom;
                    o.Bulk = 0.92f;
                    break;
                case PersonShape.Soaker:
                    o.Detail = Detail.Towel;
                    o.Hat = Hat.SteamHat;
                    o.Beard = true;
                    o.Bulk = 0.98f;
                    break;
                case PersonShape.Hiker:
                    // The Lost Hiker's clothes (RiderGearArt), red over white
                    o.Detail = Detail.Stripes;
                    o.Hat = Hat.StripedCap;
                    o.Hair = Hair.Tufts;
                    o.Eyewear = Eyewear.Round;
                    o.Beard = true;
                    o.Smile = false;
                    o.Cuffs = accent;
                    break;
                case PersonShape.Santa:
                    o.Detail = Detail.Santa;
                    o.Hat = Hat.SantaHat;
                    o.Hair = Hair.SideTufts;
                    o.Beard = o.Moustache = true;
                    o.Bulk = 1.42f;
                    break;
                case PersonShape.Elf:
                    o.Detail = Detail.Elf;
                    o.Hat = Hat.ElfHat;
                    o.Hair = Hair.Tufts;
                    break;
                case PersonShape.Chris:
                    o.Detail = Detail.FairIsle;
                    o.Hat = Hat.Beanie;
                    o.Hair = Hair.Tufts;
                    o.Eyewear = Eyewear.Clear;
                    o.Bulk = 1.06f;
                    break;
                default:
                    o.Detail = Detail.Scarf;
                    o.Hat = Hat.BobbleCap;
                    o.Hair = Hair.Tufts;
                    o.Bulk = 1.1f;
                    break;
            }
            return o;
        }

        private static void PersonDetail(ModelBuilder b, Outfit o, float front)
        {
            float k = o.Bulk;
            switch (o.Detail)
            {
                case Detail.Scarf:
                    // Wound twice round the neck, one end down the front, the other over the shoulder
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0.455f, 0.01f), P(0f, 0.555f, 0.005f), 0.118f, 0.1f, 8);
                    b.Push().Translate(0.065f, 0.33f, front + 0.012f).RotateZ(5f).Box(0.085f, 0.27f, 0.025f).Pop();
                    b.Push().Translate(-0.075f, 0.36f, -front - 0.012f).RotateZ(-6f).Box(0.085f, 0.21f, 0.025f).Pop();
                    Paint(b, o.Stripe);
                    b.Push().Translate(0.052f, 0.2f, front + 0.013f).RotateZ(5f).Box(0.09f, 0.03f, 0.028f).Pop();
                    b.Push().Translate(0f, 0.17f, 0f).Box(0.38f * k, 0.03f, 0.26f * k).Pop();
                    break;

                case Detail.Puffy:
                    // Quilted rolls, a tall collar and a zip
                    Paint(b, o.Top);
                    for (int i = 0; i < 3; i++) b.Push().Translate(0f, 0.115f + 0.115f * i, 0f).Box((0.372f + 0.022f * i) * k, 0.082f, (0.262f + 0.007f * i) * k).Pop();
                    b.Tube(P(0f, 0.46f, 0f), P(0f, 0.55f, 0f), 0.112f, 0.1f, 8);
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.25f, front + 0.012f).Box(0.024f, 0.42f, 0.012f).Pop();
                    break;

                case Detail.Apron:
                    // A bib, a skirt of it to the thighs, straps over the shoulders and a pocket
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.30f, front + 0.008f).Box(0.24f, 0.24f, 0.016f).Pop();
                    b.Push().Translate(0f, 0.06f, front + 0.004f).Box(0.34f * k, 0.26f, 0.018f).Pop();
                    b.Push().Translate(0f, -0.125f, front + 0.012f).Box(0.36f * k, 0.13f, 0.018f).Pop();
                    b.Push().Translate(0f, 0.085f, 0f).Box(0.362f * k, 0.035f, 0.256f * k).Pop();
                    for (int side = -1; side <= 1; side += 2)
                    {
                        b.Push().Translate(side * 0.095f, 0.505f, 0f).Box(0.04f, 0.014f, 0.255f * k).Pop();
                        b.Push().Translate(side * 0.095f, 0.45f, front + 0.004f).Box(0.04f, 0.1f, 0.016f).Pop();
                    }
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.07f, front + 0.018f).Box(0.17f, 0.09f, 0.012f).Pop();
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.525f, 0f), 0.082f, 0.076f, 8);
                    break;

                case Detail.Towel:
                    // Round the neck, its two ends down the front
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0.465f, -0.01f), P(0f, 0.535f, -0.01f), 0.125f, 0.1f, 8);
                    for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * 0.095f, 0.37f, front + 0.012f).Box(0.09f, 0.2f, 0.028f).Pop();
                    break;

                case Detail.Stripes:
                    // Red rings round a white jumper and a red roll neck; a rucksack, and a stick strapped behind it
                    Paint(b, o.Accent);
                    for (int i = 0; i < 4; i++)
                    {
                        float y = 0.075f + 0.107f * i, up = Math.Min(1f, (y - 0.04f) / 0.34f);
                        b.Push().Scale((0.352f + 0.095f * up) * k, 1f, (0.256f + 0.014f * up) * k).RotateY(45f);
                        b.Tube(P(0f, y, 0f), P(0f, y + 0.046f, 0f), SquareRadius, SquareRadius, 4, false, false);
                        b.Pop();
                    }
                    b.Tube(P(0f, 0.475f, 0f), P(0f, 0.545f, 0f), 0.084f, 0.077f, 6, false, false);
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.27f, -front - 0.075f).Box(0.27f, 0.30f, 0.13f).Pop();
                    Paint(b, o.Gloves);
                    b.Push().Translate(0f, 0.40f, -front - 0.076f).Box(0.28f, 0.065f, 0.142f).Pop();
                    for (int side = -1; side <= 1; side += 2) Panel(b, side * 0.13f, 0.29f, front + 0.016f, 0.018f, 0.17f, 4, 45f);
                    Paint(b, o.HairColour);
                    b.Tube(P(0.17f, -0.10f, -front - 0.165f), P(-0.17f, 0.74f, -front - 0.165f), 0.018f, 0.016f, 3);
                    break;

                case Detail.Santa:
                    // White fur down the front, round the hem and the neck, a wide belt with a gold buckle, and a beard to the chest
                    Paint(b, o.Stripe);
                    b.Tube(P(0f, 0.455f, 0f), P(0f, 0.555f, 0f), 0.135f, 0.115f, 6, false, true);
                    b.Push().Translate(0f, 0.27f, front + 0.008f).Box(0.07f, 0.36f, 0.03f).Pop();
                    b.Push().Translate(0f, -0.06f, 0f).Box(0.365f * k, 0.085f, 0.275f * k).Pop();
                    Paint(b, o.Dark);
                    b.Push().Translate(0f, 0.1f, 0f).Box(0.375f * k, 0.075f, 0.28f * k).Pop();
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, 0.1f, front + 0.018f).Box(0.13f, 0.105f, 0.02f).Pop();
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, 0.475f, front - 0.01f).Scale(1.2f, 1.25f, 0.6f).Ball(0.13f, 0).Pop();
                    break;

                case Detail.Elf:
                    // A jagged collar and a jagged hem in the other colour, a belt and two gold buttons
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0.47f, 0f), P(0f, 0.535f, 0f), 0.1f, 0.08f, 8);
                    for (int i = 0; i < 8; i++)
                    {
                        b.Push().RotateY(45f * i);
                        Vec3 outward = P(0f, 0.2f, 1f).Normalized();
                        Vec3 tip = P(0f, 0.43f, 0.225f), l = P(-0.07f, 0.505f, 0.1f), r = P(0.07f, 0.505f, 0.1f);
                        b.Triangle(l, r, tip, outward);
                        l = P(-0.085f, 0.06f, 0.17f); r = P(0.085f, 0.06f, 0.17f); tip = P(0f, -0.13f, 0.235f);
                        b.Triangle(l, r, tip, outward);
                        // Its inside, for who looks up at it from behind
                        b.Triangle(l, r, tip, P(0f, -0.2f, -1f).Normalized());
                        b.Pop();
                    }
                    Paint(b, o.Dark);
                    b.Push().Translate(0f, 0.085f, 0f).Box(0.35f * k, 0.05f, 0.25f * k).Pop();
                    Paint(b, o.Stripe);
                    for (int i = 0; i < 2; i++) b.Push().Translate(0f, 0.22f + 0.11f * i, front + 0.012f).RotateZ(45f).Box(0.036f, 0.036f, 0.016f).Pop();
                    b.Push().Translate(0f, 0.085f, front + 0.008f).Box(0.07f, 0.065f, 0.016f).Pop();
                    break;

                default:
                    SkaterDetail(b, o, front);
                    break;
            }
        }

        private static void PersonHair(ModelBuilder b, Outfit o, float c)
        {
            switch (o.Hair)
            {
                case Hair.Bun:
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, c + 0.045f, -0.02f).TaperedBox(0.325f, 0.31f, 0.13f, 0.24f, 0.24f).Pop();
                    b.Push().Translate(0f, c - 0.03f, -0.12f).Box(0.26f, 0.13f, 0.075f).Pop();
                    b.Push().Translate(0f, c + 0.17f, -0.10f).Ball(0.085f, 0).Pop();
                    break;

                case Hair.LowTail:
                    // Out from under a helmet, down the back
                    Paint(b, o.HairColour);
                    b.Tube(P(0f, c - 0.05f, -0.15f), P(0f, c - 0.24f, -0.235f), 0.055f, 0.022f, 6);
                    break;

                case Hair.Curls:
                    // A cloud of curls that leaves the face clear
                    Paint(b, o.HairColour);
                    b.Push().Translate(0f, c + 0.13f, -0.02f).Scale(1.25f, 0.8f, 1.1f).Ball(0.15f, 0).Pop();
                    b.Push().Translate(0f, c - 0.01f, -0.13f).Scale(1.3f, 1.1f, 0.7f).Ball(0.14f, 0).Pop();
                    for (int side = -1; side <= 1; side += 2)
                    {
                        b.Push().Translate(side * 0.155f, c + 0.05f, -0.02f).Ball(0.09f, 0).Pop();
                        b.Push().Translate(side * 0.15f, c - 0.055f, -0.05f).Ball(0.075f, 0).Pop();
                    }
                    break;
            }
        }

        private static void PersonHat(ModelBuilder b, Outfit o, float c)
        {
            switch (o.Hat)
            {
                case Hat.FlatCap:
                    Paint(b, o.Accent);
                    b.Push().Translate(0f, c + 0.055f, -0.005f).RotateX(8f).Scale(1f, 1f, 1.08f).Cone(0.178f, 0.125f, 0.11f, 8).Pop();
                    b.Push().Translate(0f, c + 0.07f, 0.16f).RotateX(14f).Box(0.2f, 0.022f, 0.12f).Pop();
                    break;

                case Hat.BakerCap:
                    // A band and a soft top a size too big for it
                    Paint(b, o.Stripe);
                    b.Tube(P(0f, c + 0.075f, 0f), P(0f, c + 0.135f, 0f), 0.158f, 0.15f, 8, false, false);
                    b.Push().Translate(0f, c + 0.195f, 0f).Scale(1f, 0.55f, 1f).Ball(0.19f, 0).Pop();
                    break;

                case Hat.SteamHat:
                    // A tall felt bell with a turned-up brim, tipped back a little, a loop on top to hang it up by
                    b.Push().Translate(0f, c + 0.06f, -0.005f).RotateX(-7f);
                    Paint(b, o.Accent);
                    b.Tube(P(0f, 0f, 0f), P(0f, 0.13f, 0f), 0.18f, 0.15f, 8, false, false);
                    b.Push().Translate(0f, 0.13f, 0f).Cone(0.15f, 0.045f, 0.16f, 8, false).Pop();
                    Paint(b, o.Stripe);
                    b.Tube(P(0f, -0.02f, 0f), P(0f, 0.035f, 0f), 0.2f, 0.212f, 8, false, false);
                    b.Push().Translate(0f, 0.31f, 0f).Ball(0.035f, 0).Pop();
                    b.Pop();
                    break;

                case Hat.StripedCap:
                    // Knitted in rings, red, white and red again, with a red bobble
                    Paint(b, o.Top);
                    b.Push().Translate(0f, c + 0.05f, 0f).Cone(0.172f, 0.045f, 0.175f, 8, false).Pop();
                    Paint(b, o.Accent);
                    b.Tube(P(0f, c + 0.045f, 0f), P(0f, c + 0.09f, 0f), 0.178f, 0.170f, 8, false, false);
                    b.Tube(P(0f, c + 0.132f, 0f), P(0f, c + 0.172f, 0f), 0.120f, 0.090f, 8, false, false);
                    b.Push().Translate(0f, c + 0.245f, 0f).Ball(0.058f, 0).Pop();
                    break;

                case Hat.SantaHat:
                    // Fur round the brim, the top flopped over to one side with its bobble
                    Paint(b, o.Top);
                    b.Tube(P(0f, c + 0.08f, 0f), P(0.03f, c + 0.225f, -0.02f), 0.158f, 0.095f, 8, false, true);
                    b.Tube(P(0.025f, c + 0.205f, -0.02f), P(0.175f, c + 0.2f, -0.05f), 0.085f, 0.03f, 5, false, false);
                    Paint(b, o.Stripe);
                    b.Tube(P(0f, c + 0.045f, 0f), P(0f, c + 0.105f, 0f), 0.183f, 0.183f, 8, false, true);
                    b.Push().Translate(0.2f, c + 0.175f, -0.055f).Ball(0.058f, 0).Pop();
                    break;

                case Hat.ElfHat:
                    // Tall and pointed, bent at the top, a bell on the end; the ears stick out from under it
                    Paint(b, o.Top);
                    b.Tube(P(0f, c + 0.075f, 0f), P(0f, c + 0.25f, -0.015f), 0.16f, 0.085f, 8, false, false);
                    b.Tube(P(0f, c + 0.25f, -0.015f), P(0.06f, c + 0.385f, -0.06f), 0.085f, 0.018f, 6, false, true);
                    Paint(b, o.Accent);
                    b.Tube(P(0f, c + 0.045f, 0f), P(0f, c + 0.095f, 0f), 0.176f, 0.17f, 8, false, true);
                    Paint(b, o.Stripe);
                    b.Push().Translate(0.07f, c + 0.405f, -0.07f).Ball(0.034f, 0).Pop();
                    Paint(b, o.Skin);
                    for (int side = -1; side <= 1; side += 2) b.Tube(P(side * 0.135f, c - 0.005f, 0f), P(side * 0.265f, c + 0.055f, -0.03f), 0.04f, 0.006f, 4, false, false);
                    break;

                default:
                    SkaterHat(b, o, c);
                    break;
            }
        }

        // A square of this radius is a metre a side
        private const float SquareRadius = 0.70710678f;

        // Round lenses in dark rims, on the bridge of the nose
        private static void RoundGlasses(ModelBuilder b, Outfit o, float c, float r, float rim = 0.052f, float lens = 0.038f)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Paint(b, o.Dark);
                Panel(b, side * 0.056f, c + 0.024f, r + 0.006f, rim, rim, 8, 22.5f);
                Paint(b, o.Lens);
                Panel(b, side * 0.056f, c + 0.024f, r + 0.011f, lens, lens, 8, 22.5f);
            }
        }

        // A flat piece that looks ahead, cut with this many corners, halfWide by halfHigh (a square's by its sides, not its corners)
        private static void Panel(ModelBuilder b, float x, float y, float z, float halfWide, float halfHigh, int corners, float turnDegrees)
        {
            float reach = corners == 4 ? 2f * SquareRadius : 1f, turn = turnDegrees * MathF.PI / 180f;
            Vec3 At(int i)
            {
                float a = turn + 2f * MathF.PI * i / corners;
                return P(x + halfWide * reach * MathF.Cos(a), y + halfHigh * reach * MathF.Sin(a), z);
            }
            for (int i = 1; i + 1 < corners; i++) b.Triangle(At(0), At(i), At(i + 1), P(0f, 0f, 1f));
        }

        // A red ring round a white sleeve, at metres along it
        private static void SleeveStripe(ModelBuilder b, Outfit o, float at, float radius)
        {
            Paint(b, o.Accent);
            b.Tube(P(0f, at, 0f), P(0f, at + 0.05f, 0f), radius, radius - 0.002f, 6, false, false);
        }
    }
}
