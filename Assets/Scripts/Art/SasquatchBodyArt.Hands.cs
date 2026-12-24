using System;

namespace Shredsquatch.Art
{
    // Hands and feet. Both are modelled for the right side
    public static partial class SasquatchBodyArt
    {
        // Half closed, as a hand is that means to have you: a broad palm, four fingers and a thumb, each with a
        // claw, and fur down the back of it. The palm faces +Z and the thumb is on +X
        private static BodyMesh Hand()
        {
            var s = new FurSculptor(61);
            FurSculptor.Sheet palm = s.Loft(new BodyLoft
            {
                Sides = 10, CapRings = 1, StartCap = 0.025f, EndCap = 0.05f, Power = 2.4f,
                Rings = new[]
                {
                    new BodySection(-0.130f, 0.118f, 0.044f, -0.002f, 0.022f),  // knuckles
                    new BodySection(-0.070f, 0.128f, 0.058f, 0f, 0.008f),
                    new BodySection(0.000f, 0.116f, 0.064f),
                    new BodySection(0.070f, 0.090f, 0.066f),                    // the wrist's end, inside the forearm
                }
            }, (p, round) => Hide(0.25f + 0.6f * (1f - Behind(round)), -p.Y));
            s.Push(palm, V(0f, -0.06f, 0.07f), V(0.06f, 0.05f, 0.03f), V(0f, 0f, -0.018f));     // the hollow of it
            s.Push(palm, V(0.10f, -0.01f, 0.04f), V(0.06f, 0.06f, 0.06f), V(0.02f, 0f, 0.018f)); // the ball of the thumb

            for (int i = 0; i < 4; i++)
            {
                float x = -0.090f + 0.060f * i, long1 = (i == 0 ? 0.80f : i == 2 ? 1.06f : 1f), spread = (i - 1.5f) * 0.11f;
                Vec3 knuckle = V(x, -0.125f, 0.018f);
                Vec3 first = knuckle + V(spread * 0.6f, -0.93f, 0.32f).Normalized() * (0.088f * long1);
                Vec3 second = first + V(spread * 0.4f, -0.62f, 0.78f).Normalized() * (0.072f * long1);
                Finger(s, knuckle, first, second, 0.035f, V(spread * 0.2f, -0.30f, 0.95f), V(0f, 0.30f, 0f), 0.085f);
            }
            Vec3 root = V(0.095f, -0.015f, 0.030f), joint = root + V(0.70f, -0.55f, 0.42f).Normalized() * 0.085f;
            Finger(s, root, joint, joint + V(0.30f, -0.72f, 0.62f).Normalized() * 0.062f, 0.038f, V(0f, -0.55f, 0.83f), V(-0.15f, 0.15f, 0f), 0.075f);
            s.Settle();

            // From the wrist down over the knuckles, on the back (which is -Z)
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.088f + 0.044f * i + (row == 0 ? 0f : 0.012f);
                    s.Lock(V(x, row == 0 ? 0.02f : -0.055f, row == 0 ? -0.055f : -0.040f), V(x * 3.4f, 0.12f, -1f), V(x * 0.8f, -1f, 0.1f),
                        0.135f, 0.085f, 0.034f, 0.10f * SasquatchCoat.FurEnd, 0.3f + 0.1f * row);
                }
            }
            return s.Mesh;
        }

        private static void Finger(FurSculptor s, Vec3 root, Vec3 joint, Vec3 end, float thick, Vec3 clawWay, Vec3 clawBend, float claw)
        {
            Vec3 back = (root - joint).Normalized();
            s.Tube(new[] { root + back * 0.02f, Vec3.Lerp(root, joint, 0.55f), joint, end }, new[] { thick, thick * 0.92f, thick * 1.0f, thick * 0.80f }, 6,
                (along, round) => Hide(0.62f - 0.34f * along, along * 0.2f));
            clawWay = clawWay.Normalized();
            s.Horn(end - clawWay * 0.008f + V(0f, 0.004f, 0f), clawWay, clawBend * -0.35f, claw, thick * 0.60f, 5, 3, SasquatchCoat.Claw);
        }

        // Long and flat, wide at the toes: what the prints in the snow are known by. The big toe is on -X
        private static BodyMesh Foot()
        {
            var s = new FurSculptor(67);
            FurSculptor.Sheet foot = s.Loft(new BodyLoft
            {
                // Swept from heel to toe: the loft's Y is along the foot, its Z up it
                Sides = 12, CapRings = 1, StartCap = 0.045f, EndCap = 0.035f, Power = 2.5f,
                Rings = new[]
                {
                    new BodySection(-0.110f, 0.088f, 0.072f, 0f, -SoleDepth + 0.072f),
                    new BodySection(-0.030f, 0.104f, 0.088f, 0f, -SoleDepth + 0.088f),
                    new BodySection(0.070f, 0.116f, 0.076f, 0f, -SoleDepth + 0.076f),
                    new BodySection(0.170f, 0.134f, 0.056f, 0f, -SoleDepth + 0.056f),
                    new BodySection(0.250f, 0.140f, 0.043f, 0f, -SoleDepth + 0.043f),
                }
            }, (p, round) => Hide(0.15f + 0.45f * (1f - Behind(round)) + 0.3f * MathF.Max(0f, Behind(round) - 0.75f), p.Y),
            p => V(p.X, p.Z, p.Y), true);
            s.Push(foot, V(0.13f, -SoleDepth, 0.05f), V(0.05f, 0.05f, 0.08f), V(-0.012f, 0f, 0f));

            float[] across = { -0.103f, -0.042f, 0.012f, 0.062f, 0.108f }, thick = { 0.044f, 0.034f, 0.033f, 0.031f, 0.029f }, reach = { 0.372f, 0.384f, 0.372f, 0.350f, 0.322f };
            for (int i = 0; i < 5; i++)
            {
                float r = thick[i], x = across[i], z = reach[i], out1 = x * 0.10f;
                s.Tube(new[] { V(x * 0.94f, -SoleDepth + r * 1.05f, 0.215f), V(x, -SoleDepth + r * 1.25f, z - 0.055f), V(x + out1, -SoleDepth + r, z) },
                    new[] { r * 0.95f, r, r * 0.82f }, 6, (along, round) => Hide(0.60f - 0.28f * along, along * 0.2f));
                s.Horn(V(x + out1, -SoleDepth + r * 1.25f, z - 0.004f), V(x * 0.4f, -0.10f, 1f), V(0f, -0.22f, 0f), 0.074f - 0.006f * i, r * 0.58f, 5, 2, SasquatchCoat.Claw);
            }
            s.Settle();

            // Over the instep, toward the toes
            for (int i = 0; i < 6; i++)
            {
                float x = -0.105f + 0.042f * i;
                s.Lock(V(x, 0.028f - MathF.Abs(x) * 0.42f, 0.055f), V(x * 6f, 1f, 0.35f), V(x * 1.5f, -0.35f, 1f), 0.165f, 0.095f, 0.022f, 0.14f * SasquatchCoat.FurEnd, 0.2f);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -0.075f + 0.05f * i;
                s.Lock(V(x, -0.036f - MathF.Abs(x) * 0.2f, 0.150f), V(x * 5f, 1f, 0.3f), V(x * 1.6f, -0.3f, 1f), 0.125f, 0.08f, 0.018f, 0.10f * SasquatchCoat.FurEnd, 0.5f);
            }
            return s.Mesh;
        }
    }
}
