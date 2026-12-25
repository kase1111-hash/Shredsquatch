using System;
using System.Collections.Generic;
using Shredsquatch.Sleighs;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Art
{
    /// <summary>One skin for a whole team: every vertex with its square of LightShowPalette and the one bone it hangs on. No engine.</summary>
    public sealed class SleighSkin
    {
        public Vec3[] Vertices, Normals;
        public byte[] Cells;
        public int[] Bones;
        public int BoneCount;

        public int Triangles => Vertices.Length / 3;
    }

    /// <summary>
    /// The sleighs (SleighRig's numbers): Santa's, red and gold with lights run all round it, a sack of gifts and a wreath
    /// on its back, and the one that takes people for a ride, green, with a lap rug and a pair of lanterns; and the
    /// reindeer's harness. All of it is painted from the light show's squares, so that a sleigh is one mesh and one draw, its
    /// team another, and at night Santa's lights chase and blink with every other bulb of the show. No engine.
    /// </summary>
    public static class SleighArt
    {
        private static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);

        // The curve of the back and of the dash, from the floor up to the curl (y, z), and the rim between them, back to front
        private static readonly float[] BackY = { 0.5f, 0.62f, 0.9f, 1.32f, 1.6f, 1.7f, 1.62f }, BackZ = { -1.0f, -1.36f, -1.56f, -1.56f, -1.7f, -1.9f, -2.0f };
        private static readonly float[] DashY = { 0.5f, 0.64f, 0.9f, 1.2f, 1.42f, 1.48f, 1.38f }, DashZ = { 0.95f, 1.24f, 1.42f, 1.42f, 1.58f, 1.8f, 1.92f };
        private static readonly float[] RimY = { 1.32f, 1.2f, 1.13f, 1.1f, 1.12f, 1.2f }, RimZ = { -1.56f, -1.2f, -0.6f, 0.3f, 1.0f, 1.42f };

        private const float BodyLow = 0.62f, BodyWide = 0.8f;

        #region The sleigh

        /// <summary>The sleigh without anybody in it, its lamps with it.</summary>
        public static LightShowModel Sleigh(bool santa, bool light)
        {
            var k = new LightShowKit(santa ? "Sleigh/Santa" : "Sleigh/Ride", light);
            ShowPaint body = santa ? ShowPaint.Red : ShowPaint.Green, inside = santa ? ShowPaint.DarkRed : ShowPaint.Wood;
            ShowPaint trim = santa ? ShowPaint.Gold : ShowPaint.Cream, cushion = santa ? ShowPaint.Green : ShowPaint.Red;

            Runners(k, santa ? ShowPaint.Gold : ShowPaint.Black);
            for (int s = -1; s <= 1; s += 2) Side(k, s, body, inside, trim);
            Across(k, BackY, BackZ, body, inside, trim, -1f);
            Across(k, DashY, DashZ, body, inside, trim, 1f);
            k.Block(ShowPaint.WoodDark, 0f, SleighRig.FloorY - 0.05f, -0.02f, 1.3f, 0.1f, 2.4f);

            Bench(k, SleighRig.FrontBench, cushion, inside);
            Bench(k, SleighRig.BackBench, cushion, inside);
            for (int s = -1; s <= 1; s += 2) Lantern(k, s * 0.72f, DashY[5], DashZ[5] - 0.12f);

            if (santa) Santas(k);
            else Rides(k);
            return k.Finish();
        }

        private static void Runners(LightShowKit k, ShowPaint paint)
        {
            float r = SleighRig.RunnerWidth * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * SleighRig.RunnerHalf;
                Vec3[] line =
                {
                    V(x, 0.2f, SleighRig.RunnerBack - 0.25f), V(x, r, SleighRig.RunnerBack), V(x, r, SleighRig.RunnerFront), V(x, 0.2f, 1.9f), V(x, 0.52f, 2.2f),
                    V(x, 0.86f, 2.24f), V(x, 1.06f, 2.06f), V(x, 1.0f, 1.86f)
                };
                k.Paint(paint);
                for (int i = 0; i + 1 < line.Length; i++) k.B.Tube(line[i], line[i + 1], r, i + 2 == line.Length ? r * 0.7f : r, k.Light ? 4 : 5, false, i == 0 || i + 2 == line.Length);
                foreach (float z in new[] { -1.1f, 0f, 1.05f })
                {
                    k.B.Tube(V(x, r, z - 0.14f), V(s * 0.6f, 0.52f, z), 0.035f, 0.035f, 4, false, false);
                    k.B.Tube(V(x, r, z + 0.14f), V(s * 0.6f, 0.52f, z), 0.035f, 0.035f, 4, false, false);
                }
            }
            foreach (float z in new[] { -1.1f, 1.05f }) k.B.Tube(V(-0.62f, 0.44f, z), V(0.62f, 0.44f, z), 0.045f, 0.045f, 4, false, false);
        }

        // One side: a belly between the floor and the rim, bowed out a little, with the ends of the back and the dash in it
        private static void Side(LightShowKit k, int s, ShowPaint body, ShowPaint inside, ShowPaint trim)
        {
            const int columns = 6;
            var low = new Vec3[columns];
            var mid = new Vec3[columns];
            var top = new Vec3[columns];
            for (int i = 0; i < columns; i++)
            {
                float t = i / (columns - 1f);
                float z = -1.36f + 2.6f * t, sag = 0.14f * (2f * t - 1f) * (2f * t - 1f);
                low[i] = V(s * BodyLow, 0.48f + sag, z);
                top[i] = V(s * BodyWide, RimY[i], RimZ[i]);
                mid[i] = V(s * (BodyWide + 0.03f), (low[i].Y + top[i].Y) * 0.5f + 0.02f, (low[i].Z + top[i].Z) * 0.5f);
            }
            Vec3 outward = V(s, 0f, 0f), inward = V(-s, 0f, 0f), thick = V(-s * 0.06f, 0f, 0f);
            for (int i = 0; i + 1 < columns; i++)
            {
                k.Paint(body);
                Quad(k, low[i], low[i + 1], mid[i + 1], mid[i], outward);
                Quad(k, mid[i], mid[i + 1], top[i + 1], top[i], outward);
                k.Paint(inside);
                Quad(k, low[i] + thick, low[i + 1] + thick, top[i + 1] + thick, top[i] + thick, inward);
            }

            // The rim runs on up the back and the dash into their curls
            k.Paint(trim);
            for (int i = 0; i + 1 < columns; i++) k.B.Tube(top[i], top[i + 1], 0.045f, 0.045f, 4, false, false);
            Curl(k, s, BackY, BackZ);
            Curl(k, s, DashY, DashZ);
            for (int i = 0; i + 1 < columns; i++) k.B.Tube(low[i], low[i + 1], 0.035f, 0.035f, 4, false, false);

            // A swung line along the belly, so that the side is not one flat board
            for (int i = 1; i + 1 < columns; i++)
            {
                float up = i % 2 == 0 ? 0.13f : -0.06f, next = i % 2 == 0 ? -0.06f : 0.13f;
                k.B.Tube(mid[i] + V(s * 0.01f, up, 0f), mid[i + 1] + V(s * 0.01f, next, 0f), 0.022f, 0.022f, 3, false, false);
            }
        }

        private static void Curl(LightShowKit k, int s, float[] y, float[] z)
        {
            for (int i = 2; i + 1 < y.Length; i++)
            {
                float r = i + 2 == y.Length ? 0.03f : 0.045f;
                k.B.Tube(V(s * BodyWide, y[i], z[i]), V(s * BodyWide, y[i + 1], z[i + 1]), 0.045f, r, 4, false, i + 2 == y.Length);
            }
        }

        // The back or the dash: one sheet from side to side, seen from both sides
        private static void Across(LightShowKit k, float[] y, float[] z, ShowPaint body, ShowPaint inside, ShowPaint trim, float outward)
        {
            for (int i = 0; i + 1 < y.Length; i++)
            {
                float w0 = Wide(y[i]), w1 = Wide(y[i + 1]);
                Vec3 a = V(-w0, y[i], z[i]), b = V(w0, y[i], z[i]), c = V(w1, y[i + 1], z[i + 1]), d = V(-w1, y[i + 1], z[i + 1]);
                Vec3 from = Away(y, z, i, outward), to = Away(y, z, i + 1, outward);
                k.Paint(body);
                Quad(k, a, b, c, d, from + to);
                k.Paint(inside);
                Quad(k, a - from, b - from, c - to, d - to, (from + to) * -1f);
            }
            int last = y.Length - 1;
            k.Paint(trim);
            k.B.Tube(V(-BodyWide, y[last], z[last]), V(BodyWide, y[last], z[last]), 0.045f, 0.045f, 5);
        }

        // A plank's thickness off the sheet at one of its bends, away from the inside: square to the way it goes up there
        private static Vec3 Away(float[] y, float[] z, int i, float outward)
        {
            int before = Math.Max(0, i - 1), after = Math.Min(y.Length - 1, i + 1);
            Vec3 along = V(0f, y[after] - y[before], z[after] - z[before]).Normalized();
            return V(0f, -along.Z * outward, along.Y * outward) * 0.05f;
        }

        private static float Wide(float y) => BodyLow + (BodyWide - BodyLow) * Math.Min(1f, Math.Max(0f, (y - 0.5f) / 0.6f));

        private static void Bench(LightShowKit k, float z, ShowPaint cushion, ShowPaint wood)
        {
            float seat = SleighRig.FloorY + SleighRig.SeatHeight;
            k.Block(wood, 0f, (SleighRig.FloorY + seat - 0.1f) * 0.5f, z - 0.02f, 1.3f, seat - 0.1f - SleighRig.FloorY, 0.4f);
            k.Block(cushion, 0f, seat - 0.05f, z, 1.36f, 0.12f, 0.5f);
            k.Paint(cushion);
            k.B.Push().Translate(0f, seat + 0.26f, z - 0.29f).RotateX(-10f).Box(1.4f, 0.56f, 0.12f);
            k.B.Pop();
        }

        private static void Lantern(LightShowKit k, float x, float y, float z)
        {
            k.Limb(ShowPaint.Black, V(x, y, z), V(x, y + 0.16f, z), 0.025f, 0.025f, 4);
            k.Block(ShowPaint.Black, x, y + 0.17f, z, 0.17f, 0.04f, 0.17f);
            k.Shine(ShowLight.Warm, LightShowPalette.Steady);
            k.B.Push().Translate(x, y + 0.29f, z).Box(0.13f, 0.2f, 0.13f);
            k.B.Pop();
            k.Paint(ShowPaint.Black);
            k.B.Push().Translate(x, y + 0.39f, z).Cone(0.13f, 0.02f, 0.11f, 4);
            k.B.Pop();
            k.Lamp(V(x, y + 0.29f, z), 1.1f, ShowLight.Warm, LightShowPalette.Steady);
        }

        #endregion

        #region What only one of them has

        private static readonly ShowLight[] Garland = { ShowLight.Red, ShowLight.Gold, ShowLight.Blue, ShowLight.Pink };

        private static void Santas(LightShowKit k)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                // Light along the rim and under the belly
                var rim = new List<Vec3>();
                for (int i = 2; i < 6; i++) rim.Insert(0, V(s * 0.85f, BackY[i], BackZ[i]));
                for (int i = 1; i < RimY.Length - 1; i++) rim.Add(V(s * 0.85f, RimY[i], RimZ[i]));
                for (int i = 3; i < 6; i++) rim.Add(V(s * 0.85f, DashY[i], DashZ[i]));
                k.Rope(0.032f, ShowLight.Gold, 0, true, rim.ToArray());
                k.Rope(0.03f, ShowLight.Red, 0, true, V(s * 0.68f, 0.5f, -1.2f), V(s * 0.68f, 0.44f, -0.6f), V(s * 0.68f, 0.42f, 0f), V(s * 0.68f, 0.44f, 0.6f), V(s * 0.68f, 0.5f, 1.1f));

                // Green swags with coloured bulbs between the rim's ends
                float[] tieZ = { -1.25f, -0.4f, 0.45f, 1.25f };
                for (int i = 0; i + 1 < tieZ.Length; i++)
                {
                    Vec3 a = V(s * 0.86f, 1.17f, tieZ[i]), b = V(s * 0.88f, 0.95f, (tieZ[i] + tieZ[i + 1]) * 0.5f), c = V(s * 0.86f, 1.17f, tieZ[i + 1]);
                    k.Paint(ShowPaint.Needle);
                    k.B.Tube(a, b, 0.05f, 0.075f, 4, false, false);
                    k.B.Tube(b, c, 0.075f, 0.05f, 4, false, false);
                    k.Line(new[] { a + V(s * 0.05f, 0f, 0f), b + V(s * 0.07f, 0f, 0f), c + V(s * 0.05f, 0f, 0f) }, V(s, -0.2f, 0f), 0.24f, 0.034f, Garland, 0f, 0, i * 3);
                }
                k.Lamp(V(s * 0.95f, 1.1f, -0.6f), 0.8f, ShowLight.Gold, 2);
                k.Lamp(V(s * 0.95f, 1.1f, 0.7f), 0.8f, ShowLight.Gold, 5);
            }

            // The sack beside the elf, and more gifts than it holds
            k.Blob(ShowPaint.Plank, 0.3f, 1.4f, -0.98f, 0.46f, 0.62f, 0.42f, 1, 0.05f, 97);
            k.Limb(ShowPaint.Leather, V(0.3f, 1.86f, -0.98f), V(0.3f, 1.95f, -0.98f), 0.34f, 0.36f, 8);
            GiftAt(k, 0.12f, 1.9f, -1.05f, 22f, 0.34f, ShowPaint.Blue, ShowPaint.White, ShowLight.Ice);
            GiftAt(k, 0.48f, 1.88f, -0.92f, -28f, 0.3f, ShowPaint.Purple, ShowPaint.Gold, ShowLight.Gold);
            GiftAt(k, 0.32f, 1.86f, -1.18f, 8f, 0.26f, ShowPaint.Green, ShowPaint.Red, ShowLight.Red);

            // Who comes up from behind sees the wreath: green, a red bow, lights round it
            Vec3 middle = V(0f, 1.1f, -1.66f);
            k.Paint(ShowPaint.Needle);
            const int pieces = 9;
            for (int i = 0; i < pieces; i++) k.B.Tube(Round(middle, 0.34f, i, pieces), Round(middle, 0.34f, i + 1, pieces), 0.09f, 0.09f, 4, false, false);
            for (int i = 0; i < pieces; i++) k.Bulb(Round(middle, 0.34f, i + 0.5f, pieces) - V(0f, 0f, 0.07f), V(0f, 0f, -1f), 0.04f, Garland[i % 4], i % LightShowPalette.Chase);
            k.Paint(ShowPaint.DarkRed);
            for (int s = -1; s <= 1; s += 2)
            {
                k.B.Tube(middle + V(0f, -0.3f, -0.1f), middle + V(s * 0.2f, -0.2f, -0.13f), 0.03f, 0.09f, 4);
                k.B.Tube(middle + V(0f, -0.3f, -0.1f), middle + V(s * 0.12f, -0.52f, -0.08f), 0.025f, 0.05f, 4);
            }
            k.Rope(0.03f, ShowLight.Gold, 0, true, V(-0.76f, 1.56f, -1.74f), V(-0.38f, 1.56f, -1.74f), V(0f, 1.56f, -1.74f), V(0.38f, 1.56f, -1.74f), V(0.76f, 1.56f, -1.74f));
            k.Lamp(middle - V(0f, 0f, 0.15f), 1.6f, ShowLight.Red, LightShowPalette.Breathe);
            k.Pool(0f, 0f, 3.6f, ShowLight.Gold, LightShowPalette.Steady);
        }

        private static void Rides(LightShowKit k)
        {
            // The rug over the knees of those behind, checked, its fringe over the edge
            float lap = SleighRig.FloorY + SleighRig.SeatHeight + 0.12f;
            for (int i = 0; i < 6; i++)
            {
                k.Paint(i % 2 == 0 ? ShowPaint.Red : ShowPaint.Cream);
                float x = -0.55f + i * 0.22f;
                k.B.Push().Translate(x, lap + 0.03f, -0.58f).RotateX(4f).Box(0.22f, 0.12f, 0.5f);
                k.B.Pop();
                k.B.Push().Translate(x, lap - 0.17f, -0.32f).Box(0.22f, 0.42f, 0.05f);
                k.B.Pop();
            }

            // On its back a snowflake, painted, and a lamp to be seen by
            k.Paint(ShowPaint.Cream);
            for (int arm = 0; arm < 3; arm++)
            {
                float a = MathF.PI * arm / 3f;
                Vec3 d = V(MathF.Sin(a) * 0.27f, MathF.Cos(a) * 0.27f, 0f), at = V(0f, 1.2f, -1.58f);
                k.B.Tube(at - d, at + d, 0.028f, 0.028f, 4);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                k.Shine(ShowLight.Red, LightShowPalette.Steady);
                k.B.Push().Translate(s * 0.62f, 1.2f, -1.6f).Ball(0.055f, 0);
                k.B.Pop();
                k.Lamp(V(s * 0.62f, 1.2f, -1.64f), 0.6f, ShowLight.Red, LightShowPalette.Steady);
            }
            k.Pool(0f, 1.6f, 2.6f, ShowLight.Warm, LightShowPalette.Steady);
        }

        private static Vec3 Round(Vec3 middle, float radius, float i, int of)
        {
            float a = 2f * MathF.PI * i / of;
            return middle + V(radius * MathF.Sin(a), radius * MathF.Cos(a), 0f);
        }

        private static void GiftAt(LightShowKit k, float x, float y, float z, float turn, float size, ShowPaint paper, ShowPaint ribbon, ShowLight glow)
        {
            k.B.Push().Translate(x, y, z).RotateY(turn).RotateZ(turn * 0.4f);
            k.Gift(size, size * 1.1f, size, paper, ribbon, glow, true);
            k.B.Pop();
        }

        #endregion

        #region The team

        /// <summary>The reindeer in their harness and the lines between them, in the order of SleighTeamPose's bones.</summary>
        public static SleighSkin Team(int pairs, bool santa, bool light)
        {
            var vertices = new List<Vec3>();
            var normals = new List<Vec3>();
            var cells = new List<byte>();
            var bones = new List<int>();

            for (int deer = 0; deer < pairs * SleighRig.DeerPerPair; deer++)
            {
                int look = deer % WildlifeArt.ReindeerSets;
                ArtModel[] body = WildlifeArt.BuildBody(CritterKind.Reindeer, look);
                for (int b = 0; b < CritterRig.BoneCount; b++)
                {
                    int bone = SleighTeamPose.DeerBone(deer) + b;
                    foreach (ArtPart part in body[b].Parts)
                    {
                        byte cell = (byte)LightShowPalette.Cell(PaintOf(part.Name));
                        for (int i = 0; i < part.Vertices.Count; i++) One(part.Vertices[i], part.Normals[i], cell, bone);
                    }
                    var k = new LightShowKit("Harness", light);
                    Harness(k, (CritterBone)b, santa, deer * 3);
                    All(k, bone);
                }
            }

            int link = pairs * SleighRig.DeerPerPair * CritterRig.BoneCount;
            for (int pair = 0; pair < pairs; pair++)
            {
                for (int i = 0; i < SleighRig.LinksPerPair; i++)
                {
                    var k = new LightShowKit("Line", light);
                    Line(k, i, santa, pair * 3);
                    All(k, link++);
                }
            }

            return new SleighSkin
            {
                Vertices = vertices.ToArray(), Normals = normals.ToArray(), Cells = cells.ToArray(), Bones = bones.ToArray(), BoneCount = SleighRig.BoneCount(pairs)
            };

            void All(LightShowKit k, int bone)
            {
                LightShowModel model = k.Finish();
                for (int i = 0; i < model.Vertices.Length; i++) One(model.Vertices[i], model.Normals[i], model.Cells[i / 3], bone);
            }

            void One(Vec3 at, Vec3 normal, byte cell, int bone)
            {
                vertices.Add(at);
                normals.Add(normal);
                cells.Add(cell);
                bones.Add(bone);
            }
        }

        private static ShowPaint PaintOf(string part)
        {
            switch (part)
            {
                case "Hide": return ShowPaint.Fur;
                case WildlifeArt.LegPart: return ShowPaint.FurDark;
                case WildlifeArt.PalePart: return ShowPaint.White;
                case WildlifeArt.AntlerPart: return ShowPaint.Cream;
                default: return ShowPaint.Black;
            }
        }

        // What it wears on one bone, drawn over the animal at its own size
        private static void Harness(LightShowKit k, CritterBone bone, bool santa, int turn)
        {
            ShowPaint strap = santa ? ShowPaint.Red : ShowPaint.Leather, cloth = santa ? ShowPaint.Red : ShowPaint.Green;
            ShowPaint edge = santa ? ShowPaint.Gold : ShowPaint.Cream;
            k.B.Scale(CritterRig.ReindeerScale);
            switch (bone)
            {
                case CritterBone.Chest:
                    // The girth
                    k.Paint(strap);
                    Band(k, 0f, 0.24f, 0.36f, 0.335f, 0.395f, 0f, 360f, 9);
                    break;

                case CritterBone.Hips:
                    // The blanket over the back, its edge gold, hanging to half way down the flank
                    k.Paint(cloth);
                    Band(k, 0.01f, -0.62f, -0.06f, 0.328f, 0.385f, -118f, 118f, 7);
                    k.Paint(edge);
                    Band(k, 0.01f, -0.7f, -0.6f, 0.325f, 0.38f, -121f, 121f, 7);
                    Band(k, 0.01f, -0.08f, 0.0f, 0.335f, 0.392f, -121f, 121f, 7);
                    break;

                case CritterBone.Neck:
                {
                    // The collar, and its bells
                    const float y = 0.06f, rx = 0.255f, rz = 0.33f, z = 0.06f;
                    k.Paint(strap);
                    const int sides = 8;
                    for (int i = 0; i < sides; i++) k.B.Tube(Ring(i, sides, rx, rz, y, z), Ring(i + 1, sides, rx, rz, y, z), 0.045f, 0.045f, 3, false, false);
                    for (int i = 0; i < 5; i++)
                    {
                        // Round the front, where they swing
                        float a = (i - 2) * 38f;
                        Vec3 at = Ring(a / 360f * sides, sides, rx + 0.03f, rz + 0.03f, y - 0.02f, z);
                        if (santa) k.Shine(ShowLight.Gold, (turn + i) % LightShowPalette.Chase);
                        else k.Paint(ShowPaint.Gold);
                        k.B.Tube(at + V(0f, 0.065f, 0f), at, 0.02f, 0.06f, 4, false, false);
                        k.B.Tube(at, at - V(0f, 0.055f, 0f), 0.06f, 0f, 4, false);
                    }
                    break;
                }

                case CritterBone.Head:
                    // The bridle: round the nose, and up behind the ears
                    k.Block(strap, 0f, -0.01f, 0.3f, 0.215f, 0.215f, 0.035f);
                    k.Block(strap, 0f, 0.05f, -0.03f, 0.275f, 0.255f, 0.035f);
                    for (int s = -1; s <= 1; s += 2) k.Limb(strap, V(s * 0.128f, 0.03f, -0.02f), V(s * 0.107f, -0.02f, 0.3f), 0.018f, 0.018f, 3);
                    break;
            }
        }

        // A strap round a trunk that lies along z, from z0 to z1, by the angle from straight up (degrees)
        private static void Band(LightShowKit k, float y, float z0, float z1, float rx, float ry, float a0, float a1, int pieces)
        {
            for (int i = 0; i < pieces; i++)
            {
                Vec3 p = On(a0 + (a1 - a0) * i / pieces), q = On(a0 + (a1 - a0) * (i + 1) / pieces);
                Vec3 n = p + q;
                Quad(k, V(p.X, p.Y + y, z0), V(q.X, q.Y + y, z0), V(q.X, q.Y + y, z1), V(p.X, p.Y + y, z1), n);
            }

            Vec3 On(float degrees)
            {
                float a = degrees * MathF.PI / 180f;
                return V(rx * MathF.Sin(a), ry * MathF.Cos(a), 0f);
            }
        }

        private static Vec3 Ring(float i, int of, float rx, float rz, float y, float z)
        {
            float a = 2f * MathF.PI * i / of;
            return V(rx * MathF.Sin(a), y, z + rz * MathF.Cos(a));
        }

        // A metre of line along +Y, drawn out to its length by its bone: the pole, the bar, two reins, two traces
        private static void Line(LightShowKit k, int kind, bool santa, int turn)
        {
            if (kind == 0)
            {
                k.Paint(santa ? ShowPaint.Gold : ShowPaint.Wood);
                k.B.Tube(V(0f, 0f, 0f), V(0f, 1f, 0f), 0.045f, 0.04f, 5);
                if (!santa) return;
                // Light runs along the pole with the team
                for (int i = 0; i < 4; i++)
                {
                    k.Shine(ShowLight.Red, (turn + i) % LightShowPalette.Chase);
                    k.B.Tube(V(0f, i * 0.25f, 0.045f), V(0f, i * 0.25f + 0.25f, 0.045f), 0.032f, 0.032f, 3, false, false);
                }
                return;
            }
            float radius = kind == 1 ? 0.032f : kind < 4 ? 0.014f : 0.022f;
            k.Paint(kind == 1 ? santa ? ShowPaint.Gold : ShowPaint.Wood : santa && kind >= 4 ? ShowPaint.Red : ShowPaint.Leather);
            k.B.Tube(V(0f, 0f, 0f), V(0f, 1f, 0f), radius, radius, kind == 1 ? 5 : 3, false, kind == 1);
        }

        #endregion

        private static void Quad(LightShowKit k, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            k.B.Triangle(a, b, c, outward);
            k.B.Triangle(a, c, d, outward);
        }
    }
}
