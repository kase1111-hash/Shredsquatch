using System;
using Shredsquatch.Npc;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The camp of the musher who cannot race, at the head of the ice river: her tent, what is left of her sled, the box she sits on with the one
    /// her leg lies on and her crutch, the cast itself, the fire, her dog's blanket, the board over the mat and the mat; and the gate the dogsled
    /// race starts through. Painted from the light show's squares, one draw each, so that the lanterns and the fire burn at night. Every thing
    /// stands on the snow at its own origin. No engine.
    /// </summary>
    public static class SledCampArt
    {
        private static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);

        private static void Quad(LightShowKit k, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            k.B.Triangle(a, b, c, outward);
            k.B.Triangle(a, c, d, outward);
        }

        #region The tent

        /// <summary>The tent's half width and half length on the snow, and its ridge (m).</summary>
        public const float TentHalfWidth = 1.65f, TentHalfLength = 1.95f, TentHeight = 2.2f;

        /// <summary>A canvas ridge tent, its door toward +Z: lit from inside, a stove's pipe through its roof, snow banked up against it.</summary>
        public static LightShowModel Tent(bool light)
        {
            var k = new LightShowKit("SledCampTent", light);
            const float w = TentHalfWidth, l = TentHalfLength, h = TentHeight, wall = 0.55f, eave = 1.28f;

            // The canvas in broad stripes: a low wall and the roof, sagging a little between the poles
            int panels = light ? 3 : 6;
            for (int i = 0; i < panels; i++)
            {
                float z0 = -l + 2f * l * i / panels, z1 = -l + 2f * l * (i + 1) / panels;
                float t0 = h - Sag(z0 / l), t1 = h - Sag(z1 / l);
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Paint((i & 1) == 0 ? ShowPaint.Cream : ShowPaint.Orange);
                    Quad(k, V(s * w, -0.2f, z0), V(s * w, -0.2f, z1), V(s * eave * 1.12f, wall, z1), V(s * eave * 1.12f, wall, z0), V(s, 0.2f, 0f));
                    Quad(k, V(s * eave * 1.12f, wall, z0), V(s * eave * 1.12f, wall, z1), V(0f, t1, z1), V(0f, t0, z0), V(s, 0.7f, 0f));
                    // Snow that has stayed on it
                    if (i > 0 && i + 1 < panels)
                    {
                        k.Paint(ShowPaint.Snow);
                        Vec3 up = V(s * 0.035f, 0.05f, 0f);
                        float low = 0.34f + 0.12f * ((i * 7 + s) % 3);
                        Vec3 a = Vec3.Lerp(V(0f, t0, z0), V(s * eave * 1.12f, wall, z0), low) + up, b = Vec3.Lerp(V(0f, t1, z1), V(s * eave * 1.12f, wall, z1), low + 0.1f) + up;
                        Quad(k, a, b, V(0f, t1 + 0.06f, z1), V(0f, t0 + 0.06f, z0), V(s, 0.7f, 0f));
                    }
                }
            }

            // The back, and inside the door the dark with a lamp in it
            k.Paint(ShowPaint.Cream);
            Gable(k, -l, w, eave * 1.12f, wall, h, -1f);
            k.Paint(ShowPaint.WoodDark);
            Gable(k, l - 0.55f, w * 0.97f, eave * 1.08f, wall, h * 0.96f, 1f);
            // The door's two cloths, tied back
            for (int s = -1; s <= 1; s += 2)
            {
                k.Paint(ShowPaint.Orange);
                Vec3 top = V(0f, h, l), corner = V(s * eave * 1.12f, wall, l), foot = V(s * w, -0.2f, l), tied = V(s * 0.74f, 0.82f, l + 0.12f), hem = V(s * 0.98f, -0.1f, l + 0.18f);
                foreach (float way in new[] { 1f, -1f })
                {
                    k.B.Triangle(top, corner, tied, V(0f, 0f, way));
                    Quad(k, tied, corner, foot, hem, V(0f, 0f, way));
                }
                k.Limb(ShowPaint.Red, tied + V(-0.05f * s, -0.03f, -0.02f), tied + V(0.12f * s, 0.04f, 0.03f), 0.05f, 0.05f, 5);
            }

            // Its poles, and the ropes out to their pegs
            foreach (float z in new[] { l + 0.06f, -l - 0.05f }) k.Limb(ShowPaint.Wood, V(0f, -0.2f, z), V(0f, h + 0.16f, z), 0.045f, 0.04f, 6);
            k.Limb(ShowPaint.Wood, V(0f, h + 0.03f, -l - 0.12f), V(0f, h + 0.03f, l + 0.14f), 0.035f, 0.035f, 5);
            for (int e = -1; e <= 1; e += 2)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vec3 peg = V(s * (w + 0.75f), 0f, e * (l + 0.35f));
                    k.Limb(ShowPaint.White, V(s * eave * 1.12f, wall + 0.02f, e * l), peg, 0.012f, 0.012f, 3);
                    k.Limb(ShowPaint.Wood, peg + V(-s * 0.03f, -0.2f, 0f), peg + V(s * 0.06f, 0.16f, 0f), 0.028f, 0.022f, 4);
                }
            }

            // The stove's pipe, crooked, with its little hat
            Vec3 elbow = V(0.62f, 1.55f, -0.75f);
            k.Limb(ShowPaint.Steel, V(0.62f, 1.05f, -0.75f), elbow + V(0f, 0.65f, 0f), 0.07f, 0.07f, 6);
            k.Limb(ShowPaint.Black, elbow + V(0f, 0.72f, 0f), elbow + V(0f, 0.86f, 0f), 0.14f, 0.02f, 6);

            // Snow banked up against the walls
            for (int s = -1; s <= 1; s += 2)
            {
                int lumps = light ? 2 : 4;
                for (int i = 0; i < lumps; i++) k.Blob(ShowPaint.Snow, s * (w + 0.06f), -0.08f, -l * 0.8f + 1.6f * l * i / (lumps - 1f), 0.42f, 0.3f + 0.05f * (i & 1), 0.75f, 1, 0.1f, 3 + i + s);
            }
            k.Blob(ShowPaint.Snow, 0.1f, -0.1f, -l - 0.15f, 1.4f, 0.34f, 0.4f, 1, 0.1f, 9);

            // What is seen of the inside: a bedroll and a lantern on its hook
            k.Limb(ShowPaint.Red, V(-0.75f, 0.16f, l - 0.32f), V(0.1f, 0.16f, l - 0.32f), 0.15f, 0.15f, 7);
            k.Limb(ShowPaint.Blue, V(0.25f, 0.13f, l - 0.36f), V(0.8f, 0.13f, l - 0.36f), 0.12f, 0.12f, 7);
            Lantern(k, V(0f, 1.42f, l - 0.3f), 1.15f);
            k.Pool(0f, l + 1.0f, 2.0f, ShowLight.Warm, LightShowPalette.Breathe);
            return k.Finish();
        }

        private static float Sag(float along) => 0.09f * (1f - along * along);

        private static void Gable(LightShowKit k, float z, float foot, float eave, float wall, float top, float way)
        {
            Vec3 n = V(0f, 0f, way);
            Quad(k, V(-foot, -0.2f, z), V(foot, -0.2f, z), V(eave, wall, z), V(-eave, wall, z), n);
            k.B.Triangle(V(-eave, wall, z), V(eave, wall, z), V(0f, top, z), n);
        }

        /// <summary>A lantern that hangs from its ring at a place.</summary>
        private static void Lantern(LightShowKit k, Vec3 at, float glow)
        {
            k.Limb(ShowPaint.Steel, at, at + V(0f, 0.09f, 0f), 0.008f, 0.008f, 3);
            k.Block(ShowPaint.Black, at.X, at.Y - 0.19f, at.Z, 0.13f, 0.028f, 0.13f);
            k.Shine(ShowLight.Warm, LightShowPalette.Breathe);
            k.B.Push().Translate(at.X, at.Y - 0.105f, at.Z).Box(0.095f, 0.14f, 0.095f);
            k.B.Pop();
            k.Paint(ShowPaint.Black);
            k.B.Push().Translate(at.X, at.Y - 0.035f, at.Z).Cone(0.095f, 0.015f, 0.06f, k.Light ? 4 : 6);
            k.B.Pop();
            k.Lamp(at + V(0f, -0.105f, 0f), glow, ShowLight.Warm, LightShowPalette.Breathe);
        }

        #endregion

        #region The wreck

        /// <summary>How far the wreck reaches along and across (m, from its middle).</summary>
        public const float WreckHalfLength = 1.25f, WreckHalfWidth = 0.75f;

        /// <summary>
        /// Her sled, lying on its side against a drift with its front up: a runner snapped in two, slats gone, the handlebar askew and its cover
        /// hanging off. Lies along Z, its front toward +Z.
        /// </summary>
        public static LightShowModel Wreck(bool light)
        {
            var k = new LightShowKit("SledCampWreck", light);
            int sides = light ? 3 : 5;
            k.Blob(ShowPaint.Snow, -0.3f, -0.1f, -0.45f, 0.62f, 0.36f, 0.75f, 1, 0.12f, 4);
            k.Blob(ShowPaint.Snow, 0.1f, -0.12f, 0.75f, 0.45f, 0.26f, 0.5f, 1, 0.12f, 6);
            k.B.Push().Translate(0.1f, 0.42f, 0f).RotateX(-13f).RotateZ(52f);

            const float rail = 0.27f, deck = 0f, low = -0.29f;
            // The whole runner, with its curled nose
            Vec3[] whole = { V(rail, low, -1.25f), V(rail, low, 0.85f), V(rail, low + 0.09f, 1.06f), V(rail, low + 0.26f, 1.17f), V(rail, low + 0.4f, 1.12f) };
            k.Paint(ShowPaint.Wood);
            for (int i = 0; i + 1 < whole.Length; i++) k.B.Tube(whole[i], whole[i + 1], 0.028f, 0.028f, sides, i == 0, i + 2 == whole.Length);

            // The other snapped in the middle: its back half hangs, the front half points up, white wood where it broke
            k.Limb(ShowPaint.Wood, V(-rail, low, -1.2f), V(-rail - 0.03f, low - 0.04f, -0.12f), 0.028f, 0.028f, sides);
            k.Limb(ShowPaint.Wood, V(-rail - 0.02f, low + 0.22f, 0.2f), V(-rail, low + 0.02f, 0.95f), 0.028f, 0.028f, sides);
            k.Limb(ShowPaint.Wood, V(-rail, low + 0.02f, 0.95f), V(-rail, low + 0.26f, 1.13f), 0.028f, 0.028f, sides);
            for (int i = 0; i < (light ? 2 : 4); i++)
            {
                float a = i * 1.7f;
                k.Limb(ShowPaint.Cream, V(-rail - 0.03f, low - 0.04f, -0.13f), V(-rail - 0.03f + 0.03f * MathF.Cos(a), low - 0.03f + 0.03f * MathF.Sin(a), 0.0f + 0.03f * i), 0.016f, 0.002f, 3);
                k.Limb(ShowPaint.Cream, V(-rail - 0.02f, low + 0.22f, 0.21f), V(-rail - 0.02f + 0.03f * MathF.Sin(a), low + 0.25f + 0.02f * i, 0.09f - 0.02f * i), 0.016f, 0.002f, 3);
            }

            // The posts, the cross bars and what is left of the slats
            for (int s = -1; s <= 1; s += 2)
            {
                foreach (float z in new[] { -0.5f, 0.12f, 0.74f })
                {
                    if (s < 0 && z > 0f && z < 0.5f) continue;
                    k.Limb(ShowPaint.Wood, V(s * rail, low, z), V(s * rail, deck + 0.27f, z), 0.021f, 0.018f, 4);
                }
                k.Limb(ShowPaint.Wood, V(s * rail, deck + 0.27f, -0.5f), V(s * rail, deck + 0.18f, s < 0 ? 0.3f : 0.95f), 0.02f, 0.02f, sides);
            }
            foreach (float z in new[] { -0.5f, 0.12f, 0.74f }) k.Limb(ShowPaint.Wood, V(-rail, deck, z), V(rail, deck, z), 0.02f, 0.02f, 4);
            foreach ((float x, float z0, float z1, float turn) in new[] { (-0.17f, -0.55f, 0.85f, 0f), (0f, -0.55f, 0.2f, 0f), (0.17f, -0.55f, 0.85f, 0f), (0.02f, 0.45f, 0.95f, 24f) })
            {
                k.Paint(ShowPaint.Plank);
                k.B.Push().Translate(x, deck + 0.02f, (z0 + z1) * 0.5f).RotateY(turn).Box(0.075f, 0.018f, z1 - z0);
                k.B.Pop();
            }

            // The handlebar, broken loose on one side
            k.Limb(ShowPaint.Wood, V(rail, deck + 0.27f, -0.5f), V(rail - 0.02f, 0.62f, -0.56f), 0.02f, 0.02f, sides);
            k.Limb(ShowPaint.Black, V(rail - 0.02f, 0.62f, -0.56f), V(-0.12f, 0.5f, -0.72f), 0.023f, 0.023f, sides);
            k.Limb(ShowPaint.Wood, V(-0.12f, 0.5f, -0.72f), V(-0.2f, 0.28f, -0.78f), 0.02f, 0.008f, sides);

            // The bow, whole, for its one job
            Vec3 last = default;
            const int pieces = 5;
            for (int i = 0; i <= pieces; i++)
            {
                float a = MathF.PI * i / pieces;
                Vec3 at = V(-MathF.Cos(a) * rail, 0.13f, 1.1f + 0.18f * MathF.Sin(a));
                if (i > 0) k.Limb(ShowPaint.Wood, last, at, 0.025f, 0.025f, sides);
                last = at;
            }
            k.B.Pop();

            // The cover slid off it on to the snow, and a line in loose rings
            k.Paint(ShowPaint.Green);
            Vec3[] cloth = { V(0.05f, 0.78f, -0.35f), V(0.1f, 0.72f, 0.5f), V(0.5f, 0.32f, 0.62f), V(0.52f, 0.36f, -0.5f), V(0.92f, 0.03f, 0.42f), V(0.95f, 0.04f, -0.66f) };
            foreach (float way in new[] { 1f, -1f })
            {
                Quad(k, cloth[0], cloth[1], cloth[2], cloth[3], V(0.7f * way, 0.7f * way, 0f));
                Quad(k, cloth[3], cloth[2], cloth[4], cloth[5], V(0.5f * way, 0.8f * way, 0f));
            }
            k.Paint(ShowPaint.Cream);
            for (int ring = 0; ring < (light ? 1 : 2); ring++)
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = MathF.PI * 0.25f * i, b = MathF.PI * 0.25f * (i + 1), r = 0.2f + 0.05f * ring;
                    k.B.Tube(V(0.55f + r * MathF.Cos(a), 0.05f + 0.03f * ring, 1.05f + r * MathF.Sin(a)), V(0.55f + r * MathF.Cos(b), 0.05f + 0.03f * ring, 1.05f + r * MathF.Sin(b)), 0.014f, 0.014f, 3, false, false);
                }
            }
            return k.Finish();
        }

        #endregion

        #region Where she sits

        /// <summary>
        /// What Hattie has about her, in the space of her own pose (NpcPose.SolveCast, +Z the way she faces) at a body's size: the box she sits on
        /// with a folded blanket, the one her heel lies on, her crutch against the seat, a flask and a mug, and a lantern on a stick.
        /// </summary>
        public static LightShowModel Seat(bool light)
        {
            var k = new LightShowKit("SledCampSeat", light);
            const float seat = NpcPose.CastSeat;
            Crate(k, 0f, 0f, -0.04f, 0.62f, seat - 0.05f, 0.44f, 0f);
            k.Block(ShowPaint.Red, 0f, seat - 0.025f, -0.03f, 0.56f, 0.05f, 0.46f);
            k.Block(ShowPaint.Cream, 0f, seat - 0.024f, -0.03f, 0.14f, 0.053f, 0.465f);

            NpcPose.CastLeg(out _, out _, out Vec3 ankle);
            float top = ankle.Y - CastRadius - 0.1f;
            Crate(k, ankle.X, 0f, ankle.Z - NpcPose.CastBoxBack, 0.42f, top, 0.36f, 0f);
            k.Blob(ShowPaint.Blue, ankle.X, top + 0.045f, ankle.Z - NpcPose.CastBoxBack, 0.2f, 0.07f, 0.16f, 1);

            // The crutch, its pad in the crook of the box's corner
            Vec3 foot = V(0.62f, -0.05f, 0.42f), head = V(0.34f, 1.12f, -0.34f), along = (head - foot).Normalized();
            Vec3 across = Vec3.Cross(along, V(0f, 0f, 1f)).Normalized(), hold = Vec3.Lerp(foot, head, 0.62f), split = Vec3.Lerp(foot, head, 0.36f);
            k.Limb(ShowPaint.Black, foot, foot + along * 0.05f, 0.026f, 0.024f, 5);
            k.Limb(ShowPaint.Plank, foot + along * 0.05f, split, 0.018f, 0.018f, 5);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Limb(ShowPaint.Plank, split, hold + across * (0.055f * s), 0.013f, 0.013f, 4);
                k.Limb(ShowPaint.Plank, hold + across * (0.055f * s), head + across * (0.07f * s), 0.013f, 0.013f, 4);
            }
            k.Limb(ShowPaint.WoodDark, hold - across * 0.06f, hold + across * 0.06f, 0.017f, 0.017f, 5);
            k.Limb(ShowPaint.Red, head - across * 0.1f, head + across * 0.1f, 0.034f, 0.034f, 6);

            // The lantern on its bent stick behind her, and the flask by her foot
            k.Limb(ShowPaint.Wood, V(-0.62f, -0.2f, -0.42f), V(-0.6f, 1.5f, -0.38f), 0.028f, 0.022f, 5);
            k.Limb(ShowPaint.Wood, V(-0.6f, 1.5f, -0.38f), V(-0.42f, 1.6f, -0.2f), 0.022f, 0.016f, 4);
            Lantern(k, V(-0.42f, 1.5f, -0.2f), 1.2f);
            k.Limb(ShowPaint.Green, V(0.42f, -0.02f, 0.2f), V(0.42f, 0.23f, 0.2f), 0.05f, 0.05f, 6);
            k.Limb(ShowPaint.Steel, V(0.42f, 0.23f, 0.2f), V(0.42f, 0.3f, 0.2f), 0.036f, 0.034f, 6);
            k.Blob(ShowPaint.Snow, -0.02f, -0.08f, -0.2f, 0.62f, 0.16f, 0.4f, 1, 0.1f, 2);
            k.Pool(0f, 0.7f, 1.6f, ShowLight.Warm, LightShowPalette.Breathe);
            return k.Finish();
        }

        // A box of slats with its corners bound
        private static void Crate(LightShowKit k, float x, float y, float z, float w, float h, float d, float turn)
        {
            k.B.Push().Translate(x, y, z).RotateY(turn);
            k.Paint(ShowPaint.WoodDark);
            k.B.Push().Translate(0f, h * 0.5f - 0.04f, 0f).Box(w - 0.03f, h + 0.06f, d - 0.03f);
            k.B.Pop();
            int slats = k.Light ? 2 : 3;
            for (int i = 0; i < slats; i++)
            {
                float each = h / slats;
                k.Paint(i % 2 == 0 ? ShowPaint.Plank : ShowPaint.Wood);
                k.B.Push().Translate(0f, (i + 0.5f) * each, 0f).Box(w, each - 0.025f, d);
                k.B.Pop();
            }
            k.B.Pop();
        }

        /// <summary>The cast's radius about the shin (m).</summary>
        public const float CastRadius = 0.092f;

        /// <summary>
        /// The cast on her left leg, in the space of her pose: white from above the knee to the toes, which look out of it in a red sock, with a
        /// few names and a paw painted on.
        /// </summary>
        public static LightShowModel Cast(bool light)
        {
            var k = new LightShowKit("SledCampCast", light);
            NpcPose.CastLeg(out Vec3 hip, out Vec3 knee, out Vec3 ankle);
            int sides = light ? 6 : 9;
            Vec3 thigh = (knee - hip).Normalized(), shin = (ankle - knee).Normalized(), start = knee - thigh * 0.17f, heel = ankle + shin * 0.075f;
            k.Paint(ShowPaint.White);
            k.B.Tube(start, knee, CastRadius + 0.024f, CastRadius + 0.012f, sides, true, false);
            k.B.Tube(knee, ankle, CastRadius + 0.012f, CastRadius, sides, false, false);
            k.B.Tube(ankle, heel, CastRadius, CastRadius * 0.86f, sides, false, true);
            // The foot of it, up from the heel
            Vec3 up = (Vec3.Up - V(1f, 0f, 0f) * 0.18f - shin * Vec3.Dot(Vec3.Up - V(1f, 0f, 0f) * 0.18f, shin)).Normalized(), sole = ankle + shin * 0.015f;
            k.B.Tube(sole - up * 0.04f, sole + up * 0.17f, CastRadius * 0.92f, CastRadius * 0.86f, sides, true, true);
            // Toes in a sock
            k.Paint(ShowPaint.Red);
            k.B.Tube(sole + up * 0.165f, sole + up * 0.235f, CastRadius * 0.72f, CastRadius * 0.4f, sides, false, true);

            // Turns of bandage, and what people have written on it
            foreach (float at in new[] { 0.02f, 0.97f })
            {
                Vec3 p = Vec3.Lerp(knee, ankle, at);
                k.Paint(ShowPaint.SnowShade);
                k.B.Tube(p - shin * 0.014f, p + shin * 0.014f, CastRadius + 0.017f - 0.012f * at, CastRadius + 0.017f - 0.012f * at, sides, true, true);
            }
            if (light) return k.Finish();
            Vec3 side = Vec3.Cross(shin, up).Normalized();
            Squiggle(k, Vec3.Lerp(knee, ankle, 0.2f), shin, up, side, ShowPaint.Blue, 0.5f);
            Squiggle(k, Vec3.Lerp(knee, ankle, 0.62f), shin, up, side, ShowPaint.Pink, -0.5f);
            Paw(k, Vec3.Lerp(knee, ankle, 0.45f), shin, up, side);
            return k.Finish();
        }

        // A name nobody can read, on the round of the cast
        private static void Squiggle(LightShowKit k, Vec3 at, Vec3 along, Vec3 up, Vec3 side, ShowPaint ink, float round)
        {
            Vec3 On(float a, float b)
            {
                Vec3 n = up * MathF.Cos(a) + side * MathF.Sin(a);
                return at + along * b + n * (CastRadius + 0.012f);
            }
            float[] zig = { 0f, 0.3f, -0.1f, 0.32f, -0.12f, 0.14f, 0.02f };
            k.Paint(ink);
            for (int i = 0; i + 1 < zig.Length; i++) k.B.Tube(On(round + zig[i], 0.022f * i), On(round + zig[i + 1], 0.022f * (i + 1)), 0.006f, 0.006f, 3, false, false);
        }

        private static void Paw(LightShowKit k, Vec3 at, Vec3 along, Vec3 up, Vec3 side)
        {
            Vec3 On(float a, float b, float over) => at + along * b + (up * MathF.Cos(a) + side * MathF.Sin(a)) * (CastRadius + over);
            k.Paint(ShowPaint.Leather);
            Dot(k, On, 0.05f, 0f, 0.026f);
            foreach ((float a, float b) in new[] { (-0.38f, -0.024f), (-0.13f, -0.042f), (0.2f, -0.042f), (0.44f, -0.024f) }) Dot(k, On, a, b, 0.011f);
        }

        private static void Dot(LightShowKit k, Func<float, float, float, Vec3> on, float a, float b, float r)
        {
            const float lift = 0.011f;
            Vec3 mid = on(a, b, lift + 0.003f);
            for (int i = 0; i < 6; i++)
            {
                float t = MathF.PI * i / 3f, u = MathF.PI * (i + 1) / 3f;
                Vec3 p = on(a + r * MathF.Cos(t) / CastRadius, b + r * MathF.Sin(t), lift), q = on(a + r * MathF.Cos(u) / CastRadius, b + r * MathF.Sin(u), lift);
                k.B.Triangle(mid, p, q, mid - on(a, b, 0f));
            }
        }

        #endregion

        #region The fire and the blanket

        /// <summary>A small fire in a ring of stones, with a pot on a hook over it.</summary>
        public static LightShowModel Fire(bool light)
        {
            var k = new LightShowKit("SledCampFire", light);
            int stones = light ? 6 : 9;
            for (int i = 0; i < stones; i++)
            {
                float a = 2f * MathF.PI * i / stones;
                k.Blob(i % 3 == 0 ? ShowPaint.Steel : ShowPaint.Stone, 0.42f * MathF.Cos(a), 0.02f, 0.42f * MathF.Sin(a), 0.13f, 0.1f + 0.02f * (i % 2), 0.12f, 0, 0.15f, i + 1);
            }
            k.Paint(ShowPaint.Black);
            k.B.Push().Translate(0f, -0.02f, 0f).Cone(0.4f, 0.34f, 0.05f, 8);
            k.B.Pop();
            for (int i = 0; i < 4; i++)
            {
                float a = i * MathF.PI * 0.5f + 0.4f;
                k.Limb(i % 2 == 0 ? ShowPaint.WoodDark : ShowPaint.Wood, V(0.32f * MathF.Cos(a), 0.05f, 0.32f * MathF.Sin(a)), V(-0.06f * MathF.Cos(a), 0.26f, -0.06f * MathF.Sin(a)), 0.045f, 0.035f, 5);
            }
            int tongues = light ? 3 : 5;
            for (int i = 0; i < tongues; i++)
            {
                float a = i * 2.4f, r = i == 0 ? 0f : 0.11f;
                Vec3 foot = V(r * MathF.Cos(a), 0.08f, r * MathF.Sin(a)), tip = V(r * 0.5f * MathF.Cos(a) + 0.03f, i == 0 ? 0.62f : 0.4f + 0.06f * (i % 3), r * 0.5f * MathF.Sin(a));
                Vec3 mid = Vec3.Lerp(foot, tip, 0.35f);
                k.Shine(i % 2 == 0 ? ShowLight.Orange : ShowLight.Gold, LightShowPalette.Twinkle + i % LightShowPalette.Twinkles);
                k.B.Tube(foot, mid, 0.05f, 0.085f, 5, false, false);
                k.B.Tube(mid, tip, 0.085f, 0f, 5, false, false);
            }
            // The pot over it
            for (int s = -1; s <= 1; s += 2)
            {
                k.Limb(ShowPaint.Wood, V(s * 0.62f, -0.15f, -0.08f), V(s * 0.6f, 1.02f, 0f), 0.026f, 0.022f, 4);
                k.Limb(ShowPaint.Wood, V(s * 0.6f, 0.92f, 0f), V(s * 0.72f, 1.06f, 0.02f), 0.018f, 0.014f, 3);
            }
            k.Limb(ShowPaint.Wood, V(-0.72f, 1.0f, 0f), V(0.72f, 1.0f, 0f), 0.02f, 0.02f, 4);
            k.Limb(ShowPaint.Black, V(0f, 1f, 0f), V(0f, 0.93f, 0f), 0.009f, 0.009f, 3);
            k.Limb(ShowPaint.Black, V(0f, 0.7f, 0f), V(0f, 0.88f, 0f), 0.1f, 0.13f, light ? 6 : 8);
            k.Limb(ShowPaint.Steel, V(0f, 0.88f, 0f), V(0f, 0.9f, 0f), 0.14f, 0.13f, light ? 6 : 8);
            k.Lamp(V(0f, 0.42f, 0f), 1.5f, ShowLight.Orange, LightShowPalette.Breathe);
            k.Pool(0f, 0f, 2.8f, ShowLight.Orange, LightShowPalette.Breathe);
            return k.Finish();
        }

        /// <summary>The blanket the hurt lead dog lies on, along Z with its head toward +Z: straw under it, a bowl and a bone beside.</summary>
        public static LightShowModel Blanket(bool light)
        {
            var k = new LightShowKit("SledCampBlanket", light);
            k.Blob(ShowPaint.Straw, 0f, -0.05f, 0f, 0.72f, 0.1f, 0.95f, 1, 0.16f, 6);

            // Squares of two reds with a cream hem, laid over the straw
            const int across = 4, along = 6;
            float Y(int i, int j) => 0.055f - 0.03f * (Math.Abs(i - across / 2) / 2f) - 0.03f * MathF.Pow(Math.Abs(j - along / 2f) / 3f, 2f);
            for (int i = 0; i < across; i++)
            {
                for (int j = 0; j < along; j++)
                {
                    float x0 = -0.54f + 0.27f * i, z0 = -0.81f + 0.27f * j;
                    k.Paint((i + j) % 2 == 0 ? ShowPaint.Blue : ShowPaint.DarkBlue);
                    Quad(k, V(x0, Y(i, j), z0), V(x0 + 0.27f, Y(i + 1, j), z0), V(x0 + 0.27f, Y(i + 1, j + 1), z0 + 0.27f), V(x0, Y(i, j + 1), z0 + 0.27f), Vec3.Up);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                k.Limb(ShowPaint.Cream, V(-0.56f, Y(0, 0) + 0.002f, s * 0.82f), V(0f, Y(2, 0) + 0.01f, s * 0.83f), 0.018f, 0.018f, 3);
                k.Limb(ShowPaint.Cream, V(0f, Y(2, 0) + 0.01f, s * 0.83f), V(0.56f, Y(4, 0) + 0.002f, s * 0.82f), 0.018f, 0.018f, 3);
                k.Limb(ShowPaint.Cream, V(s * 0.55f, Y(0, 0), -0.82f), V(s * 0.55f, Y(0, 3), 0f), 0.018f, 0.018f, 3);
                k.Limb(ShowPaint.Cream, V(s * 0.55f, Y(0, 3), 0f), V(s * 0.55f, Y(0, 6), 0.82f), 0.018f, 0.018f, 3);
            }
            // The bowl, full, and the bone
            k.Limb(ShowPaint.Red, V(0.86f, -0.02f, 0.66f), V(0.86f, 0.09f, 0.66f), 0.15f, 0.12f, light ? 6 : 9);
            k.Limb(ShowPaint.Leather, V(0.86f, 0.07f, 0.66f), V(0.86f, 0.1f, 0.66f), 0.1f, 0.06f, light ? 6 : 9);
            Vec3 a = V(-0.84f, 0.03f, 0.5f), b = V(-0.76f, 0.03f, 0.78f);
            k.Limb(ShowPaint.Cream, a, b, 0.018f, 0.018f, 5);
            foreach (Vec3 end in new[] { a, b }) for (int s = -1; s <= 1; s += 2) k.Blob(ShowPaint.Cream, end.X + 0.025f * s, end.Y, end.Z, 0.032f, 0.026f, 0.03f, 0);
            return k.Finish();
        }

        #endregion

        #region The board and the mat

        /// <summary>The board over the head of the mat: how far apart its posts stand and how high its lower edge is (m).</summary>
        public const float BoardHalfWidth = 2.45f, BoardUnder = 2.45f;

        /// <summary>A board between two posts with the camp's words on both faces, snow on it and a lantern at either end. The words face -Z, up the hill.</summary>
        public static LightShowModel Board(string words, bool light)
        {
            var k = new LightShowKit("SledCampBoard", light);
            const float high = 0.74f, cell = 0.078f, mid = BoardUnder + high * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                k.Limb(ShowPaint.Wood, V(s * BoardHalfWidth, -0.7f, 0f), V(s * BoardHalfWidth, BoardUnder + high + 0.12f, 0f), 0.085f, 0.07f, 6);
                k.Blob(ShowPaint.Snow, s * BoardHalfWidth, -0.06f, 0f, 0.34f, 0.22f, 0.34f, 1, 0.1f, 5 + s);
                Lantern(k, V(s * (BoardHalfWidth - 0.24f), BoardUnder - 0.1f, 0f), 1f);
                k.Pool(s * (BoardHalfWidth - 0.24f), 0f, 1.5f, ShowLight.Warm, LightShowPalette.Breathe);
            }
            float width = 2f * BoardHalfWidth - 0.1f;
            int planks = light ? 1 : 3;
            for (int i = 0; i < planks; i++)
            {
                float each = high / planks;
                k.Block(i % 2 == 0 ? ShowPaint.DarkRed : ShowPaint.Red, 0f, BoardUnder + (i + 0.5f) * each, 0f, width, each - (light ? 0f : 0.012f), 0.07f);
            }
            k.Block(ShowPaint.Snow, 0f, BoardUnder + high + 0.045f, 0f, width + 0.16f, 0.11f, 0.17f);
            k.Paint(ShowPaint.White);
            k.B.Push().Translate(0f, mid, 0f);
            Words(k, words, cell);
            k.B.RotateY(180f);
            Words(k, words, cell);
            k.B.Pop();
            return k.Finish();
        }

        // The letters, and the two dots of a colon, which they lack
        private static void Words(LightShowKit k, string words, float cell)
        {
            const float z = -0.035f - 0.012f;
            PropArt.BlockText(k.B, words, cell, z);
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i] != ':') continue;
                float x = -PropArt.TextWidth(words, cell) * 0.5f + (4 * i + 0.5f) * cell;
                foreach (float y in new[] { cell, -cell }) Quad(k, V(x - cell * 0.5f, y - cell * 0.5f, z), V(x + cell * 0.5f, y - cell * 0.5f, z), V(x + cell * 0.5f, y + cell * 0.5f, z), V(x - cell * 0.5f, y + cell * 0.5f, z), V(0f, 0f, -1f));
            }
        }

        /// <summary>The mat's half width and its length (m).</summary>
        public const float MatHalfWidth = 1.9f, MatLength = 5f;

        /// <summary>The mat, from z 0 down to its length: a green carpet with a cream border and a big paw.</summary>
        public static LightShowModel Mat(bool light)
        {
            var k = new LightShowKit("SledCampMat", light);
            const float edge = 0.24f, lift = 0.02f;
            k.Block(ShowPaint.Cream, 0f, -0.07f, MatLength * 0.5f, 2f * MatHalfWidth, 0.26f, MatLength);
            k.Block(ShowPaint.Green, 0f, -0.05f, MatLength * 0.5f, 2f * (MatHalfWidth - edge), 0.26f, MatLength - 2f * edge);
            k.Paint(ShowPaint.Gold);
            const float top = 0.08f + lift, mid = MatLength * 0.5f;
            Oval(k, 0f, top, mid + 0.55f, 0.78f, 0.62f, light);
            foreach ((float x, float z, float r) in new[] { (-0.95f, -0.25f, 0.27f), (-0.36f, -0.78f, 0.31f), (0.36f, -0.78f, 0.31f), (0.95f, -0.25f, 0.27f) }) Oval(k, x, top, mid + z, r, r * 1.35f, light);
            return k.Finish();
        }

        private static void Oval(LightShowKit k, float x, float y, float z, float rx, float rz, bool light)
        {
            int sides = light ? 7 : 12;
            for (int i = 0; i < sides; i++)
            {
                float a = 2f * MathF.PI * i / sides, b = 2f * MathF.PI * (i + 1) / sides;
                k.B.Triangle(V(x, y, z), V(x + rx * MathF.Cos(a), y, z + rz * MathF.Sin(a)), V(x + rx * MathF.Cos(b), y, z + rz * MathF.Sin(b)), Vec3.Up);
            }
        }

        #endregion

        #region The gate of the race

        /// <summary>The gate's posts over the snow, and the cloth between them: its height and its lower edge below the posts' tops (m).</summary>
        public const float GateHeight = 5.4f, ClothHeight = 1.7f, ClothUnder = 1.95f;

        /// <summary>One post of the gate, striped in the colours of the wands along the way, with a string of lights round it and a pennant on top.</summary>
        public static LightShowModel GatePost(bool light)
        {
            var k = new LightShowKit("DogRaceGatePost", light);
            k.Limb(ShowPaint.Wood, V(0f, -1.6f, 0f), V(0f, 0.1f, 0f), 0.17f, 0.17f, 6);
            k.Stripes(V(0f, 0.1f, 0f), V(0f, GateHeight, 0f), 0.15f, light ? 5 : 9, light ? 5 : 8, ShowPaint.Orange, ShowPaint.Blue);
            k.WrapTube(V(0f, 0.4f, 0f), V(0f, GateHeight - 0.2f, 0f), 0.17f, 0.17f, 5f, 26, 0.045f, new[] { ShowLight.Gold, ShowLight.Ice, ShowLight.Orange });
            k.Blob(ShowPaint.Gold, 0f, GateHeight + 0.13f, 0f, 0.2f, 0.2f, 0.2f, 1);
            k.Limb(ShowPaint.Wood, V(0f, GateHeight + 0.3f, 0f), V(0f, GateHeight + 1.25f, 0f), 0.03f, 0.02f, 4);
            Vec3 a = V(0f, GateHeight + 1.22f, 0f), b = V(0f, GateHeight + 0.72f, 0f), tip = V(0.86f, GateHeight + 0.9f, 0.1f);
            k.Paint(ShowPaint.Red);
            k.B.Triangle(a, b, tip, V(0f, 0f, 1f));
            k.B.Triangle(a, b, tip, V(0f, 0f, -1f));
            k.Blob(ShowPaint.Snow, 0f, -0.05f, 0f, 0.62f, 0.4f, 0.62f, 1, 0.1f, 7);
            // Straw round its foot, for whoever steers into it
            k.Block(ShowPaint.Straw, 0f, 0.25f, -0.42f, 0.95f, 0.46f, 0.42f);
            k.Block(ShowPaint.Leather, -0.24f, 0.25f, -0.42f, 0.03f, 0.47f, 0.43f);
            k.Block(ShowPaint.Leather, 0.24f, 0.25f, -0.42f, 0.03f, 0.47f, 0.43f);
            return k.Finish();
        }

        /// <summary>
        /// The cloth between the posts, from -halfWidth to halfWidth and hung from its upper edge at y 0: the words on both faces between two
        /// chequered ends, a rope along both edges and lights on the upper one. The words that face -Z are read from the sleds.
        /// </summary>
        public static LightShowModel GateCloth(string words, float halfWidth, bool light)
        {
            var k = new LightShowKit("DogRaceGateCloth", light);
            const float squares = 0.34f;
            float height = 5f * squares, cell = height * 0.62f / 5f, text = PropArt.TextWidth(words, cell);
            float inner = halfWidth - 0.35f;
            int columns = Math.Max(1, (int)((inner - text * 0.5f - 0.5f) / squares));
            // The cloth sags: in pieces, all straight down
            k.Block(ShowPaint.DarkBlue, 0f, -height * 0.5f, 0f, 2f * (inner - columns * squares), height, 0.03f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < columns; i++)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        k.Block((i + j) % 2 == 0 ? ShowPaint.Black : ShowPaint.White, s * (inner - (i + 0.5f) * squares), -(j + 0.5f) * squares, 0f, squares, squares, 0.03f);
                    }
                }
                foreach (float y in new[] { 0f, -height }) k.Limb(ShowPaint.Cream, V(s * inner, y, 0f), V(s * halfWidth, y * 1.02f + 0.02f, 0f), 0.02f, 0.02f, 4);
            }
            foreach (float y in new[] { 0f, -height }) k.Limb(ShowPaint.Gold, V(-inner, y, 0f), V(inner, y, 0f), 0.045f, 0.045f, 4);
            k.Paint(ShowPaint.White);
            k.B.Push().Translate(0f, -height * 0.5f, 0f);
            PropArt.BlockText(k.B, words, cell, -0.015f - 0.02f);
            k.B.RotateY(180f);
            PropArt.BlockText(k.B, words, cell, -0.015f - 0.02f);
            k.B.Pop();
            k.Line(new[] { V(-inner, 0.05f, -0.03f), V(inner, 0.05f, -0.03f) }, V(0f, 0.6f, -0.8f), 0.42f, 0.06f, new[] { ShowLight.Gold, ShowLight.Orange, ShowLight.Ice });
            return k.Finish();
        }

        #endregion
    }
}
