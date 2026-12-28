using System;
using System.Collections.Generic;
using Shredsquatch.Sleighs;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A dogsled's team (DogTeamRig's numbers): huskies in thick fur, with white faces under a dark cap, pricked ears, pale eyes, their
    /// tongues out and their tails curled over the back, each coat its own; in harness, with boots on in the team's colour; and their
    /// lines. A team may be led by the sandy one with the kerchief, who is drawn as everywhere else (WildlifeArt.Dog). A whole team is one
    /// skin painted from the light show's squares, as the reindeer are. No engine.
    /// </summary>
    public static class HuskyArt
    {
        private static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);

        // A coat's four colours: most of it, the saddle and the cap, what is pale, and the eyes
        private struct Coat
        {
            public ShowPaint Main, Dark, Pale, Eye;
        }

        private static Coat Of(DogCoat coat)
        {
            switch (coat)
            {
                case DogCoat.Black: return new Coat { Main = ShowPaint.CoatBlack, Dark = ShowPaint.CoatBlack, Pale = ShowPaint.White, Eye = ShowPaint.IceEye };
                case DogCoat.Copper: return new Coat { Main = ShowPaint.CoatCopper, Dark = ShowPaint.CoatCopper, Pale = ShowPaint.White, Eye = ShowPaint.IceEye };
                case DogCoat.Pale: return new Coat { Main = ShowPaint.White, Dark = ShowPaint.CoatPale, Pale = ShowPaint.White, Eye = ShowPaint.IceEye };
                case DogCoat.Sable: return new Coat { Main = ShowPaint.CoatSable, Dark = ShowPaint.CoatBlack, Pale = ShowPaint.CoatPale, Eye = ShowPaint.Gold };
                default: return new Coat { Main = ShowPaint.CoatGrey, Dark = ShowPaint.CoatBlack, Pale = ShowPaint.White, Eye = ShowPaint.IceEye };
            }
        }

        #region The team

        /// <summary>The whole team in one skin: every dog on its own bones, then every row's lines (DogTeamPose's order).</summary>
        public static SleighSkin Team(in DogTeamLook look)
        {
            var skin = new Sewn();
            for (int dog = 0; dog < look.Dogs; dog++)
            {
                DogCoat coat = look.Coat(dog);
                bool hurt = look.Hurt && dog == DogTeamRig.Leader(look.Dogs);
                List<(LightShowModel model, int bone)> sandy = coat == DogCoat.Sandy ? Sandy() : null;
                for (int b = 0; b < DogTeamRig.DogBones; b++)
                {
                    var bone = (DogBone)b;
                    int at = DogTeamPose.DogBoneAt(dog) + b;
                    var k = new LightShowKit("Dog", look.Light);
                    if (sandy == null) Husky(k, bone, Of(coat), !look.Loose, look.Colour);
                    else foreach ((LightShowModel model, int own) in sandy) if (own == b) skin.Add(model, at);
                    Wear(k, bone, look, hurt, sandy != null);
                    skin.Add(k.Finish(), at);
                }
            }

            if (!look.Loose)
            {
                int first = look.Dogs * DogTeamRig.DogBones;
                for (int row = 0; row < look.Rows; row++)
                {
                    for (int i = 0; i < DogTeamRig.LinesPerRow; i++)
                    {
                        if (!IsTied(look.Dogs, row, i)) continue;
                        var k = new LightShowKit("Line", look.Light);
                        Line(k, i, look.Colour);
                        skin.Add(k.Finish(), first + row * DogTeamRig.LinesPerRow + i);
                    }
                }
            }
            return skin.Finish(look.BoneCount);
        }

        /// <summary>Whether there is such a line: the leaders are tied to each other only, and one that runs alone to nobody.</summary>
        public static bool IsTied(int dogs, int row, int line)
        {
            bool leads = row == DogTeamRig.Rows(dogs) - 1, alone = leads && (dogs & 1) != 0;
            switch (line)
            {
                case DogTeamRig.LineOn: return !alone;
                case DogTeamRig.TugLeft + 1: return !alone;
                case DogTeamRig.NeckLeft:
                case DogTeamRig.NeckLeft + 1: return !leads;
                default: return true;
            }
        }

        // The parts of a skin as they are sewn on, bone after bone
        private sealed class Sewn
        {
            private readonly List<Vec3> _vertices = new List<Vec3>(12000), _normals = new List<Vec3>(12000);
            private readonly List<byte> _cells = new List<byte>(12000);
            private readonly List<int> _bones = new List<int>(12000);

            public void Add(LightShowModel model, int bone)
            {
                for (int i = 0; i < model.Vertices.Length; i++)
                {
                    _vertices.Add(model.Vertices[i]);
                    _normals.Add(model.Normals[i]);
                    _cells.Add(model.Cells[i / 3]);
                    _bones.Add(bone);
                }
            }

            public SleighSkin Finish(int bones)
            {
                return new SleighSkin { Vertices = _vertices.ToArray(), Normals = _normals.ToArray(), Cells = _cells.ToArray(), Bones = _bones.ToArray(), BoneCount = bones };
            }
        }

        // A line lies along its bone, a metre long: its bone is drawn out to where it is tied
        private static void Line(LightShowKit k, int line, ShowPaint colour)
        {
            bool gang = line <= DogTeamRig.LineOn;
            k.Paint(gang ? colour : ShowPaint.Black);
            float r = gang ? 0.017f : 0.012f;
            k.B.Tube(V(0f, 0f, 0f), V(0f, 1f, 0f), r, r, 3, false, false);
        }

        #endregion

        #region A husky

        private static void Husky(LightShowKit k, DogBone bone, in Coat c, bool boots, ShowPaint boot)
        {
            CritterShape u = DogTeamRig.Dog;
            int round = k.Light ? 0 : 1, sides = k.Light ? 4 : 5;
            switch (bone)
            {
                case DogBone.Chest:
                    Egg(k, c.Main, 0f, 0.005f, 0.17f, 0.18f, 0.205f, 0.36f, round);
                    // The pale bib, down between the forelegs
                    Egg(k, c.Pale, 0f, -0.05f, 0.39f, 0.14f, 0.175f, 0.155f, 0);
                    if (!k.Light) Egg(k, c.Pale, 0f, -0.075f, 0.14f, 0.135f, 0.14f, 0.28f, 0);
                    break;

                case DogBone.Hips:
                    Egg(k, c.Main, 0f, 0f, -0.16f, 0.165f, 0.18f, 0.34f, round);
                    if (c.Dark != c.Main) Egg(k, c.Dark, 0f, 0.055f, -0.08f, 0.15f, 0.145f, 0.33f, round);
                    if (!k.Light) Egg(k, c.Pale, 0f, -0.03f, -0.4f, 0.115f, 0.12f, 0.115f, 0);
                    break;

                case DogBone.Neck:
                    // The ruff: thicker than the neck in it, white at the throat
                    k.Paint(c.Main);
                    k.B.Tube(V(0f, -0.03f, 0f), V(0f, u.NeckLength * 0.55f, 0f), 0.135f, 0.15f, k.Light ? 5 : 7, false, false);
                    k.B.Tube(V(0f, u.NeckLength * 0.55f, 0f), V(0f, u.NeckLength + 0.02f, 0f), 0.15f, 0.1f, k.Light ? 5 : 7, false, false);
                    Egg(k, c.Pale, 0f, 0.09f, 0.065f, 0.105f, 0.135f, 0.105f, 0);
                    break;

                case DogBone.Head:
                    Head(k, c, round);
                    break;

                case DogBone.TailRoot:
                    k.Paint(c.Main);
                    k.B.Tube(V(0f, 0f, 0f), V(0f, DogPose.TailRoot, 0f), 0.05f, 0.075f, sides, false, false);
                    break;

                case DogBone.TailEnd:
                    // A plume: fattest in the middle, the tip white
                    k.Paint(c.Dark);
                    k.B.Tube(V(0f, -0.03f, 0f), V(0f, DogPose.TailEnd * 0.5f, 0f), 0.072f, 0.082f, sides, true, false);
                    k.Paint(c.Pale);
                    k.B.Tube(V(0f, DogPose.TailEnd * 0.5f, 0f), V(0f, DogPose.TailEnd * 1.15f, 0f), 0.082f, 0.02f, sides, false, true);
                    break;

                case DogBone.FrontUpperL:
                case DogBone.FrontUpperR:
                    k.Limb(c.Main, V(0f, -0.02f, 0f), V(0f, u.FrontUpper + 0.012f, 0f), 0.075f, 0.05f, sides);
                    break;
                case DogBone.HindUpperL:
                case DogBone.HindUpperR:
                    k.Limb(c.Main, V(0f, -0.02f, 0f), V(0f, u.HindUpper + 0.012f, 0f), 0.092f, 0.052f, sides);
                    break;
                default:
                    Shank(k, bone < DogBone.HindLowerL ? u.FrontLower : u.HindLower, c.Pale, boots ? boot : c.Pale);
                    break;
            }
        }

        // From the knee down, and the foot: its sole at the end of the bone
        private static void Shank(LightShowKit k, float length, ShowPaint fur, ShowPaint foot)
        {
            k.Paint(fur);
            k.B.Tube(V(0f, -0.022f, 0f), V(0f, length - 0.03f, 0f), 0.046f, 0.037f, k.Light ? 4 : 5, true, false);
            k.Block(foot, 0f, length - 0.032f, 0.018f, 0.088f, 0.064f, 0.125f);
        }

        private static void Head(LightShowKit k, in Coat c, int round)
        {
            // The skull, dark on top, and the pale mask that comes round from the cheeks
            Egg(k, c.Main, 0f, 0.07f, 0.0f, 0.145f, 0.14f, 0.14f, round);
            if (!k.Light || c.Dark != c.Main) Egg(k, c.Dark, 0f, 0.105f, 0.005f, 0.128f, 0.118f, 0.128f, 0);
            Egg(k, c.Pale, 0f, 0.035f, 0.05f, 0.137f, 0.1f, 0.115f, round);
            k.Paint(c.Pale);
            k.B.Push().Translate(0f, 0.03f, 0.115f).RotateX(94f).Cone(0.078f, 0.046f, 0.155f, k.Light ? 5 : 6);
            k.B.Pop();
            // The jaw, a little open, and what hangs out of it
            k.B.Push().Translate(0f, -0.032f, 0.16f).RotateX(16f).Box(0.066f, 0.026f, 0.13f);
            k.B.Pop();
            k.Paint(ShowPaint.Tongue);
            k.B.Push().Translate(0.014f, -0.02f, 0.225f).RotateX(24f).Box(0.046f, 0.014f, 0.075f);
            k.B.Pop();
            k.B.Push().Translate(0.02f, -0.065f, 0.262f).RotateX(76f).Box(0.05f, 0.014f, 0.08f);
            k.B.Pop();
            Egg(k, ShowPaint.Black, 0f, 0.048f, 0.272f, 0.036f, 0.028f, 0.028f, 0);

            for (int s = -1; s <= 1; s += 2)
            {
                // Ears that stand up, a little forward and out, the fur in them pale
                k.Paint(c.Dark);
                k.B.Push().Translate(s * 0.083f, 0.165f, -0.02f).RotateZ(s * -11f).RotateX(8f).Scale(1f, 1f, 0.6f).Cone(0.063f, 0.004f, 0.155f, 4);
                k.B.Pop();
                if (!k.Light)
                {
                    k.Paint(ShowPaint.Skin);
                    k.B.Push().Translate(s * 0.083f, 0.165f, -0.02f).RotateZ(s * -11f).RotateX(8f)
                        .Triangle(V(-0.032f, 0.012f, 0.037f), V(0.032f, 0.012f, 0.037f), V(0f, 0.112f, 0.016f), V(0f, 0.2f, 1f));
                    k.B.Pop();
                    // The spot over each eye
                    Egg(k, c.Pale, s * 0.045f, 0.158f, 0.108f, 0.024f, 0.018f, 0.018f, 0);
                }
                Egg(k, ShowPaint.Black, s * 0.06f, 0.102f, 0.13f, 0.031f, 0.031f, 0.02f, 0);
                Egg(k, c.Eye, s * 0.062f, 0.104f, 0.143f, 0.019f, 0.02f, 0.014f, 0);
            }
        }

        private static void Egg(LightShowKit k, ShowPaint paint, float x, float y, float z, float rx, float ry, float rz, int detail)
        {
            k.Paint(paint);
            k.B.Push().Translate(x, y, z).Scale(rx, ry, rz).Ball(1f, detail);
            k.B.Pop();
        }

        #endregion

        #region What they wear

        private static void Wear(LightShowKit k, DogBone bone, in DogTeamLook look, bool hurt, bool sandy)
        {
            CritterShape u = DogTeamRig.Dog;
            ShowPaint strap = look.Colour;
            switch (bone)
            {
                case DogBone.Chest:
                    if (look.Loose) break;
                    // Round the ribs, and from there up over the shoulders to the collar
                    Girth(k, strap, 0.05f, 0.186f, 0.212f, 0.03f);
                    for (int s = -1; s <= 1; s += 2) k.B.Tube(V(s * 0.1f, 0.185f, 0.06f), V(s * 0.11f, 0.13f, 0.4f), 0.02f, 0.02f, 3, false, false);
                    break;

                case DogBone.Hips:
                    if (look.Loose) break;
                    // Back along both flanks to the ring over the tail
                    k.Paint(strap);
                    for (int s = -1; s <= 1; s += 2) k.B.Tube(V(s * 0.155f, 0.125f, -0.03f), DogTeamRig.TugRing + V(s * 0.01f, 0f, 0f), 0.02f, 0.02f, 3, false, false);
                    k.Paint(ShowPaint.Gold);
                    k.B.Push().Translate(DogTeamRig.TugRing.X, DogTeamRig.TugRing.Y, DogTeamRig.TugRing.Z).Box(0.045f, 0.03f, 0.045f);
                    k.B.Pop();
                    break;

                case DogBone.Neck:
                    // The sandy one has its kerchief there
                    if (sandy) break;
                    k.Paint(strap);
                    k.B.Tube(V(0f, 0.035f, 0f), V(0f, 0.08f, 0f), 0.156f, 0.158f, k.Light ? 5 : 7, false, false);
                    break;

                case DogBone.FrontLowerL:
                case DogBone.FrontLowerR:
                case DogBone.HindLowerL:
                case DogBone.HindLowerR:
                    if (hurt && bone == DogBone.FrontLowerL) Bandage(k, u.FrontLower);
                    if (!sandy || look.Loose) break;
                    float length = bone < DogBone.HindLowerL ? u.FrontLower : u.HindLower;
                    k.Block(strap, 0f, length - 0.032f, 0.022f, 0.096f, 0.07f, 0.128f);
                    break;
            }
        }

        private static void Girth(LightShowKit k, ShowPaint paint, float z, float rx, float ry, float wide)
        {
            int pieces = k.Light ? 6 : 9;
            k.Paint(paint);
            for (int i = 0; i < pieces; i++)
            {
                Vec3 a = Round(i, pieces, rx, ry), b = Round(i + 1, pieces, rx, ry), off = V(0f, 0f, wide), at = V(0f, 0f, z), way = a + b;
                k.B.Triangle(at + a - off, at + b - off, at + b + off, way);
                k.B.Triangle(at + a - off, at + b + off, at + a + off, way);
            }

            Vec3 Round(int i, int of, float x, float y)
            {
                float a = 2f * MathF.PI * i / of;
                return V(MathF.Sin(a) * x, 0.005f + MathF.Cos(a) * y, 0f);
            }
        }

        // Wound round the leg from the knee to the foot, thick and clean, with a strip of blue to hold it
        private static void Bandage(LightShowKit k, float length)
        {
            k.Paint(ShowPaint.White);
            const int turns = 4;
            for (int i = 0; i < turns; i++)
            {
                float y0 = 0.015f + (length - 0.075f) * i / turns, y1 = 0.015f + (length - 0.075f) * (i + 1) / turns;
                k.B.Tube(V(0f, y0, 0f), V(0f, y1, 0f), 0.069f, 0.061f, 6, i == 0, true);
            }
            k.Paint(ShowPaint.Blue);
            k.B.Tube(V(0f, 0.07f, 0f), V(0f, 0.093f, 0f), 0.072f, 0.072f, 6);
            k.B.Tube(V(0.05f, 0.08f, 0.045f), V(0.075f, 0.125f, 0.085f), 0.014f, 0.004f, 3);
        }

        #endregion

        #region The sandy one

        // The pieces of WildlifeArt's dog on this skin's bones: the feet joined to the legs, the tail's end to its middle
        private static List<(LightShowModel model, int bone)> Sandy()
        {
            CritterShape u = DogTeamRig.Dog;
            ArtModel[] own = WildlifeArt.BuildBody(CritterKind.Dog, 0);
            var made = new List<(LightShowModel, int)>();
            for (int i = 0; i < own.Length; i++)
            {
                var from = (CritterBone)i;
                DogBone to = Bone(from);
                float drop = 0f;
                bool foot = from >= CritterBone.FrontPawL;
                if (foot) drop = (to < DogBone.HindLowerL ? u.FrontLower : u.HindLower) - SoleBelow;
                else if (from == CritterBone.TailTip) drop = u.TailMid;
                made.Add((Painted(own[i], drop, foot), (int)to));
            }
            return made;
        }

        // Its feet are drawn from the ankle, with their soles this far below it
        private const float SoleBelow = 0.058f;

        private static LightShowModel Painted(ArtModel model, float drop, bool upsideDown)
        {
            int count = 0;
            foreach (ArtPart part in model.Parts) count += part.Vertices.Count;
            var made = new LightShowModel { Vertices = new Vec3[count], Normals = new Vec3[count], Cells = new byte[count / 3], Lamps = Array.Empty<ShowLamp>() };
            int at = 0;
            foreach (ArtPart part in model.Parts)
            {
                byte cell = (byte)LightShowPalette.Cell(PaintOf(part.Name));
                for (int i = 0; i < part.Vertices.Count; i++, at++)
                {
                    Vec3 p = part.Vertices[i], n = part.Normals[i];
                    // A leg's bone runs down: its foot, drawn standing up, is turned about the way it points
                    if (upsideDown)
                    {
                        p = V(-p.X, -p.Y, p.Z);
                        n = V(-n.X, -n.Y, n.Z);
                    }
                    made.Vertices[at] = V(p.X, p.Y + drop, p.Z);
                    made.Normals[at] = n;
                    made.Cells[at / 3] = cell;
                }
            }
            return made;
        }

        private static ShowPaint PaintOf(string part)
        {
            switch (part)
            {
                case "Fur": return ShowPaint.CoatSand;
                case "White": return ShowPaint.White;
                case "Patch": return ShowPaint.FurDark;
                case "Kerchief": return ShowPaint.Red;
                default: return ShowPaint.Black;
            }
        }

        private static DogBone Bone(CritterBone bone)
        {
            switch (bone)
            {
                case CritterBone.Hips: return DogBone.Hips;
                case CritterBone.Chest: return DogBone.Chest;
                case CritterBone.Neck: return DogBone.Neck;
                case CritterBone.Head: return DogBone.Head;
                case CritterBone.TailBase: return DogBone.TailRoot;
                case CritterBone.TailMid:
                case CritterBone.TailTip: return DogBone.TailEnd;
                case CritterBone.FrontUpperL: return DogBone.FrontUpperL;
                case CritterBone.FrontUpperR: return DogBone.FrontUpperR;
                case CritterBone.HindUpperL: return DogBone.HindUpperL;
                case CritterBone.HindUpperR: return DogBone.HindUpperR;
                case CritterBone.FrontLowerL:
                case CritterBone.FrontPawL: return DogBone.FrontLowerL;
                case CritterBone.FrontLowerR:
                case CritterBone.FrontPawR: return DogBone.FrontLowerR;
                case CritterBone.HindLowerL:
                case CritterBone.HindPawL: return DogBone.HindLowerL;
                default: return DogBone.HindLowerR;
            }
        }

        #endregion
    }
}
