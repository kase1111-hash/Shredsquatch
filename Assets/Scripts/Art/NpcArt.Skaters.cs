using System;
using Shredsquatch.Lake;
using Shredsquatch.Npc;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Everybody on the lake's ice in skates (RinkLooks), on the riders' bones and in the palette's colours as
    /// the people of the town are: the skating school, the star, the family, the learner with a penguin on
    /// runners, and two hockey teams with their goalies.
    /// </summary>
    public static partial class NpcArt
    {
        /// <summary>A skater's body: one model a bone, in NpcBone order. A stick is on PoleR, the penguin on Board.</summary>
        public static ArtModel[] BuildSkater(RinkShape shape)
        {
            Outfit outfit = SkaterOutfit(shape);
            var models = new ArtModel[NpcRig.BoneCount];
            for (int i = 0; i < models.Length; i++)
            {
                var bone = (NpcBone)i;
                if (bone == NpcBone.PoleR || bone == NpcBone.Board)
                {
                    var b = new ModelBuilder("");
                    if (bone == NpcBone.Board && shape == RinkShape.Learner) Penguin(b, outfit);
                    else if (bone == NpcBone.PoleR && shape == RinkShape.Goalie) HockeyStick(b, outfit, NpcPose.GoalieStickLength, 0.13f, 0.30f);
                    else if (bone == NpcBone.PoleR && outfit.Detail == Detail.Jersey) HockeyStick(b, outfit, NpcPose.StickLength, 0.085f, 0.28f);
                    models[i] = b.Build();
                }
                else models[i] = BuildBone(NpcArchetype.HotDogger, outfit, bone, NpcKit.Skates);
                models[i].Name = "Skater/" + shape + "/" + bone;
            }
            return models;
        }

        private static Outfit SkaterOutfit(RinkShape shape)
        {
            switch (shape)
            {
                case RinkShape.Coach: return PersonOutfit(PersonShape.Puffy);
                case RinkShape.Scarf: return PersonOutfit(PersonShape.Scarf);
                case RinkShape.Jumper: return PersonOutfit(PersonShape.Jumper);
                case RinkShape.Kid:
                case RinkShape.Learner: return PersonOutfit(PersonShape.Snowsuit);
            }

            Outfit o = PersonOutfit(PersonShape.Robe);
            if (shape == RinkShape.Star)
            {
                o.Detail = Detail.SkateDress;
                o.Hair = Hair.Bun;
                o.Bulk = 0.92f;
                return o;
            }

            o.Hat = Hat.HockeyHelmet;
            o.Hair = shape == RinkShape.LeftWing ? Hair.LowTail : Hair.SideTufts;
            o.HatBand = Tone(PersonTone.Trim);
            o.Socks = true;
            o.Detail = shape == RinkShape.Goalie ? Detail.GoaliePads : Detail.Jersey;
            o.Bulk = shape == RinkShape.Goalie ? 1.3f : 1.2f;
            o.Number = shape == RinkShape.Goalie ? "1" : shape == RinkShape.Centre ? "9" : shape == RinkShape.LeftWing ? "7" : "4";
            return o;
        }

        private static void SkaterDetail(ModelBuilder b, Outfit o, float front)
        {
            float k = o.Bulk;
            switch (o.Detail)
            {
                case Detail.SkateDress:
                    // A short skirt that stands out all round, a sash, a band of white at the neck
                    Paint(b, o.Accent);
                    b.Tube(P(0f, -0.17f, 0f), P(0f, 0.045f, 0f), 0.315f, 0.165f, 10, false, false);
                    b.Tube(P(0f, 0.042f, 0f), P(0f, -0.168f, 0f), 0.16f, 0.308f, 10, false, false);
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, 0.065f, 0f).Box(0.345f * k, 0.05f, 0.25f * k).Pop();
                    b.Tube(P(0f, 0.465f, 0f), P(0f, 0.51f, 0f), 0.09f, 0.084f, 8);
                    b.Push().Translate(-0.05f, 0.30f, front + 0.004f).RotateZ(38f).Box(0.30f, 0.035f, 0.014f).Pop();
                    break;

                case Detail.Jersey:
                case Detail.GoaliePads:
                    // It hangs loose over the breeches, a white hem and yoke, the number big front and back
                    Paint(b, o.Top);
                    b.Push().Translate(0f, -0.02f, 0f).TaperedBox(0.40f * k, 0.285f * k, 0.16f, 0.37f * k, 0.262f * k).Pop();
                    Paint(b, o.Stripe);
                    b.Push().Translate(0f, -0.075f, 0f).Box(0.408f * k, 0.045f, 0.293f * k).Pop();
                    b.Push().Translate(0f, 0.495f, 0f).Box(0.36f * k, 0.03f, 0.262f * k).Pop();
                    b.Push().Translate(0f, 0.27f, -front - 0.012f);
                    PropArt.BlockText(b, o.Number, 0.052f, 0f);
                    b.Pop();
                    b.Push().Translate(0f, 0.27f, front + 0.012f).RotateY(180f);
                    PropArt.BlockText(b, o.Number, 0.045f, 0f);
                    b.Pop();
                    break;
            }
        }

        private static void SkaterHat(ModelBuilder b, Outfit o, float c)
        {
            if (o.Hat != Hat.HockeyHelmet) return;

            // A shell that leaves the face free, a white stripe over the top, guards over the ears and a strap
            Paint(b, o.Top);
            b.Tube(P(0f, c + 0.052f, -0.008f), P(0f, c + 0.125f, -0.008f), 0.184f, 0.17f, 10, false, false);
            b.Push().Translate(0f, c + 0.125f, -0.008f).Cone(0.17f, 0.10f, 0.07f, 10).Pop();
            b.Push().Translate(0f, c - 0.005f, -0.105f).Box(0.27f, 0.13f, 0.12f).Pop();
            for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * 0.158f, c + 0.005f, -0.01f).Box(0.032f, 0.11f, 0.11f).Pop();
            Paint(b, o.Stripe);
            b.Push().Translate(0f, c + 0.188f, -0.008f).Box(0.055f, 0.022f, 0.20f).Pop();
            b.Push().Translate(0f, c + 0.135f, 0.148f).RotateX(-26f).Box(0.055f, 0.09f, 0.02f).Pop();
            b.Push().Translate(0f, c + 0.062f, 0.172f).Box(0.20f, 0.02f, 0.03f).Pop();
            if (o.Detail != Detail.GoaliePads) return;

            // The goalie's cage: a few bars, with the smile behind them
            for (int i = -1; i <= 1; i += 2) b.Push().Translate(i * 0.105f, c - 0.03f, 0.165f).Box(0.013f, 0.17f, 0.013f).Pop();
            b.Push().Translate(0f, c - 0.022f, 0.205f).Box(0.21f, 0.012f, 0.012f).Pop();
            b.Push().Translate(0f, c - 0.112f, 0.165f).Box(0.22f, 0.014f, 0.05f).Pop();
        }

        // Elbow at the origin: the goalie's mitt on the left hand, the blocker's board on the right one
        private static void GoalieHand(ModelBuilder b, Outfit o, bool left)
        {
            const float hand = NpcRig.ForearmLength;
            if (left)
            {
                Paint(b, o.Gloves);
                b.Push().Translate(0f, hand + 0.05f, 0.03f).Scale(1.15f, 1.25f, 0.62f).Ball(0.15f, 1).Pop();
                Paint(b, o.Dark);
                b.Push().Translate(0f, hand + 0.07f, 0.115f).Scale(1f, 1.1f, 0.35f).Ball(0.095f, 0).Pop();
                Paint(b, o.Stripe);
                b.Tube(P(0f, 0.13f, 0f), P(0f, 0.22f, 0f), 0.105f, 0.115f, 8);
                return;
            }
            Paint(b, o.Stripe);
            b.Push().Translate(0f, 0.20f, 0.09f).Box(0.20f, 0.34f, 0.055f).Pop();
            Paint(b, o.Accent);
            b.Push().Translate(0f, 0.20f, 0.121f).Box(0.13f, 0.055f, 0.012f).Pop();
        }

        // Knee at the origin: big white pads down the front of a goalie's shins, a team band across them;
        // two white rings round anybody else's socks
        private static void HockeyShin(ModelBuilder b, Outfit o)
        {
            const float length = NpcRig.ShinLength;
            if (o.Detail == Detail.GoaliePads)
            {
                Paint(b, o.Stripe);
                b.Push().Translate(0f, 0.03f, 0.115f).TaperedBox(0.27f, 0.10f, 0.46f, 0.24f, 0.13f).Pop();
                b.Push().Translate(0.125f, 0.03f, 0.06f).Box(0.045f, 0.41f, 0.14f).Pop();
                b.Push().Translate(-0.125f, 0.03f, 0.06f).Box(0.045f, 0.41f, 0.14f).Pop();
                Paint(b, o.Accent);
                b.Push().Translate(0f, -0.05f, 0.175f).Box(0.262f, 0.055f, 0.02f).Pop();
                b.Push().Translate(0f, 0.13f, 0.175f).Box(0.262f, 0.055f, 0.02f).Pop();
                return;
            }
            float k = o.Bulk;
            Paint(b, o.Stripe);
            b.Tube(P(0f, length * 0.32f, 0f), P(0f, length * 0.45f, 0f), 0.0875f * k, 0.0865f * k, 6, false, false);
            b.Tube(P(0f, length * 0.62f, 0f), P(0f, length * 0.72f, 0f), 0.0845f * k, 0.0835f * k, 6, false, false);
        }

        // Ankle at the origin: a blade under the boot on two posts, a little longer than it
        private static void SkateBlade(ModelBuilder b)
        {
            const float sole = NpcRig.DeckHeight - NpcRig.AnkleHeight, under = -NpcPose.SkateAnkleHeight;
            Finish steel = Tone(PersonTone.Lens);
            Paint(b, steel);
            b.Push().Translate(0f, (under + sole) * 0.5f - 0.012f, 0.04f).Box(0.018f, 0.034f, 0.37f).Pop();
            b.Push().Translate(0f, sole - 0.012f, 0.13f).Box(0.045f, 0.03f, 0.05f).Pop();
            b.Push().Translate(0f, sole - 0.012f, -0.05f).Box(0.045f, 0.03f, 0.05f).Pop();
        }

        // Its end at the origin, the shaft down -Y to the heel of the blade, the blade out along +Z on the ice
        private static void HockeyStick(ModelBuilder b, Outfit o, float length, float bladeHeight, float bladeLength)
        {
            Paint(b, o.Dark);
            b.Push().Translate(0f, -length * 0.5f + 0.02f, 0f).Box(0.034f, length - 0.04f, 0.045f).Pop();
            // White tape at the hands and a bright band at the blade, so the stick is seen against the ice
            Paint(b, o.Stripe);
            b.Push().Translate(0f, -0.04f, 0f).Box(0.044f, 0.13f, 0.055f).Pop();
            Paint(b, o.Dark);
            b.Push().Translate(0f, -length + bladeHeight * 0.45f, bladeLength * 0.42f).RotateX(16f).Box(0.036f, bladeHeight, bladeLength).Pop();
            Paint(b, o.Accent);
            b.Push().Translate(0f, -length + bladeHeight * 1.9f, 0f).Box(0.04f, 0.16f, 0.051f).Pop();
        }

        // The ice under its feet at the origin, looking the way it goes: a penguin on two runners, flippers out for handles
        private static void Penguin(ModelBuilder b, Outfit o)
        {
            Finish black = o.Dark, white = o.Stripe, orange = Tone(PersonTone.Lens);
            Paint(b, black);
            b.Push().Translate(0f, 0.40f, 0f).Scale(1f, 1.42f, 0.95f).Ball(0.235f, 1).Pop();
            b.Push().Translate(0f, 0.80f, 0.02f).Ball(0.165f, 1).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                // Up and back to the hands
                b.Tube(P(side * 0.17f, 0.60f, 0f), P(side * 0.215f, NpcPose.PenguinGrip, -0.05f), 0.045f, 0.03f, 6);
                b.Push().Translate(side * 0.10f, 0.022f, 0.02f).Box(0.03f, 0.035f, 0.52f).Pop();
            }
            Paint(b, white);
            b.Push().Translate(0f, 0.38f, 0.075f).Scale(0.8f, 1.35f, 0.72f).Ball(0.225f, 1).Pop();
            b.Push().Translate(-0.062f, 0.835f, 0.135f).Ball(0.052f, 0).Pop();
            b.Push().Translate(0.062f, 0.835f, 0.135f).Ball(0.052f, 0).Pop();
            Paint(b, black);
            b.Push().Translate(-0.062f, 0.838f, 0.18f).Box(0.026f, 0.034f, 0.02f).Pop();
            b.Push().Translate(0.062f, 0.838f, 0.18f).Box(0.026f, 0.034f, 0.02f).Pop();
            Paint(b, orange);
            b.Push().Translate(0f, 0.775f, 0.16f).RotateX(90f).Cone(0.045f, 0f, 0.13f, 6).Pop();
            b.Push().Translate(-0.10f, 0.055f, 0.07f).Box(0.13f, 0.045f, 0.22f).Pop();
            b.Push().Translate(0.10f, 0.055f, 0.07f).Box(0.13f, 0.045f, 0.22f).Pop();
            // A red scarf, or whatever the learner's hat is made of
            Paint(b, o.Accent);
            b.Tube(P(0f, 0.635f, 0.01f), P(0f, 0.695f, 0.015f), 0.17f, 0.155f, 8);
            b.Push().Translate(0.085f, 0.55f, 0.205f).RotateZ(8f).Box(0.07f, 0.17f, 0.03f).Pop();
        }
    }
}
