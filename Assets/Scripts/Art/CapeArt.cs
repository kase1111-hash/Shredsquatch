using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A cape's cloth as it hangs straight down behind the rider, in Torso socket space: one sheet that is
    /// drawn twice, black outside and red inside, each vertex moved by the two joints it hangs between.
    /// </summary>
    public sealed class CapeSheet
    {
        public readonly List<Vec3> Vertices = new List<Vec3>();
        public readonly List<Vec3> Normals = new List<Vec3>();

        /// <summary>The bones a vertex follows, and how much of it the second one has. 0 is the torso, 1 to CapeArt.Joints the joints.</summary>
        public readonly List<int> First = new List<int>(), Second = new List<int>();
        public readonly List<float> Blend = new List<float>();

        /// <summary>Three indices a triangle: the cloth's outside, and the lining (its own vertices, facing the other way).</summary>
        public readonly List<int> Outside = new List<int>(), Inside = new List<int>();

        public int TriangleCount => (Outside.Count + Inside.Count) / 3;
    }

    /// <summary>
    /// The cape an outfit can have (RiderOutfitArt.HasCape): the cloth, the chain of joints it hangs on and
    /// how a joint's two angles move it. Player/CapeSwing says what the angles are.
    /// </summary>
    public static class CapeArt
    {
        public static readonly ArtColor Cloth = new ArtColor(0.11f, 0.1f, 0.13f);
        public static readonly ArtColor Lining = new ArtColor(0.66f, 0.07f, 0.1f);

        /// <summary>The panels it is made of, one below the other.</summary>
        public const int Joints = 4;

        /// <summary>One panel's length, and the first joint's place on the torso (metres).</summary>
        public const float PanelLength = 0.205f, SeamHeight = 0.475f, SeamBack = 0.15f;

        /// <summary>Half as wide as it is at the hem.</summary>
        public const float HemHalfWidth = 0.29f;

        /// <summary>How far back the folds stand off the plane the chain moves in, which is the inside of the cloth.</summary>
        public const float FoldDepth = 0.045f;

        private const float SeamHalfWidth = 0.165f;
        private const int Columns = 10, Rows = 8;

        /// <summary>Where a joint hangs at rest, in Torso socket space.</summary>
        public static Vec3 Joint(int index)
        {
            return new Vec3(0f, SeamHeight - PanelLength * index, -SeamBack);
        }

        public static CapeSheet Build()
        {
            var sheet = new CapeSheet();
            var normals = new Vec3[(Columns + 1) * (Rows + 1)];
            for (int j = 0; j <= Rows; j++)
            {
                for (int i = 0; i <= Columns; i++)
                {
                    float s = (float)i / Columns, t = (float)j / Rows, d = 0.01f;
                    Vec3 across = At(s + d, t) - At(s - d, t), down = At(s, t + d) - At(s, t - d);
                    Vec3 normal = Vec3.Cross(across, down).Normalized();
                    normals[j * (Columns + 1) + i] = normal.Z > 0f ? normal * -1f : normal;
                }
            }

            for (int side = 0; side < 2; side++)
            {
                int start = sheet.Vertices.Count;
                for (int j = 0; j <= Rows; j++)
                {
                    float hangs = (float)j / Rows * Joints + 0.5f;          // half way down a panel it is all that panel's
                    int first = Math.Min((int)hangs, Joints);
                    float blend = first == Joints ? 0f : hangs - first;
                    for (int i = 0; i <= Columns; i++)
                    {
                        Vec3 normal = normals[j * (Columns + 1) + i];
                        sheet.Vertices.Add(At((float)i / Columns, (float)j / Rows));
                        sheet.Normals.Add(side == 0 ? normal : normal * -1f);
                        sheet.First.Add(j == 0 ? 0 : first);
                        sheet.Second.Add(j == 0 ? 0 : Math.Min(first + 1, Joints));
                        sheet.Blend.Add(j == 0 ? 0f : blend);
                    }
                }

                List<int> triangles = side == 0 ? sheet.Outside : sheet.Inside;
                for (int j = 0; j < Rows; j++)
                {
                    for (int i = 0; i < Columns; i++)
                    {
                        int a = start + j * (Columns + 1) + i, b = a + 1, c = a + Columns + 1, d = c + 1;
                        Face(sheet, triangles, a, b, d);
                        Face(sheet, triangles, a, d, c);
                    }
                }
            }
            return sheet;
        }

        /// <summary>
        /// The cloth with its joints turned: back and aside in degrees, one of each a joint, the way CapeSwing
        /// gives them. For whoever has no bones to hang it on, and for looking at it.
        /// </summary>
        public static List<Vec3> Posed(CapeSheet sheet, IReadOnlyList<float> back, IReadOnlyList<float> aside, List<Vec3> normals = null)
        {
            var joints = new Vec3[Joints + 1];
            joints[0] = Joint(0);
            for (int k = 0; k < Joints; k++) joints[k + 1] = joints[k] + Turned(new Vec3(0f, -PanelLength, 0f), back[k], aside[k]);

            var posed = new List<Vec3>(sheet.Vertices.Count);
            for (int i = 0; i < sheet.Vertices.Count; i++)
            {
                Vec3 Moved(int bone)
                {
                    return bone == 0 ? sheet.Vertices[i] : joints[bone - 1] + Turned(sheet.Vertices[i] - Joint(bone - 1), back[bone - 1], aside[bone - 1]);
                }
                Vec3 Faced(int bone)
                {
                    return bone == 0 ? sheet.Normals[i] : Turned(sheet.Normals[i], back[bone - 1], aside[bone - 1]);
                }
                float blend = sheet.Blend[i];
                posed.Add(Moved(sheet.First[i]) * (1f - blend) + Moved(sheet.Second[i]) * blend);
                normals?.Add((Faced(sheet.First[i]) * (1f - blend) + Faced(sheet.Second[i]) * blend).Normalized());
            }
            return posed;
        }

        /// <summary>A direction of the torso's turned the way a joint is: to the side in the cloth's own plane, then that plane back.</summary>
        public static Vec3 Turned(Vec3 v, float back, float aside)
        {
            float a = aside * MathF.PI / 180f, b = back * MathF.PI / 180f;
            float x = v.X * MathF.Cos(a) - v.Y * MathF.Sin(a), y = v.X * MathF.Sin(a) + v.Y * MathF.Cos(a);
            return new Vec3(x, y * MathF.Cos(b) - v.Z * MathF.Sin(b), y * MathF.Sin(b) + v.Z * MathF.Cos(b));
        }

        /// <summary>The cape in one piece, streaming a little: for whoever cannot swing it (the ghost).</summary>
        public static ArtModel Still()
        {
            CapeSheet sheet = Build();
            var normals = new List<Vec3>(sheet.Vertices.Count);
            List<Vec3> posed = Posed(sheet, new[] { 24f, 36f, 44f, 38f }, new[] { 0f, 0f, 0f, 0f }, normals);
            var model = new ArtModel { Name = "Cape" };
            model.Parts.Add(Part("Cape", Cloth, sheet.Outside, posed, normals));
            model.Parts.Add(Part("Lining", Lining, sheet.Inside, posed, normals));
            return model;
        }

        private static ArtPart Part(string name, ArtColor color, List<int> triangles, List<Vec3> vertices, List<Vec3> normals)
        {
            var part = new ArtPart { Name = name, Color = color, Smoothness = 0.2f };
            foreach (int index in triangles)
            {
                part.Vertices.Add(vertices[index]);
                part.Normals.Add(normals[index]);
            }
            return part;
        }

        // A place on the cloth at rest: s from the rider's left to his right, t from the seam to the hem
        private static Vec3 At(float s, float t)
        {
            float side = s * 2f - 1f, open = MathF.Pow(MathF.Max(0f, t), 0.75f);
            float half = SeamHalfWidth + (HemHalfWidth - SeamHalfWidth) * open;

            // It lies round the shoulders at the top and falls into folds below them
            float round = 0.07f * side * side * side * side * (1f - 0.5f * open);
            float fold = (1f + MathF.Cos(side * MathF.PI * 3.5f)) * 0.5f * FoldDepth * open;
            float hem = 0.02f * MathF.Cos(side * MathF.PI) * t;
            return new Vec3(side * half, SeamHeight - PanelLength * Joints * t - hem * 0.5f, -SeamBack + round - fold);
        }

        private static void Face(CapeSheet sheet, List<int> triangles, int a, int b, int c)
        {
            Vec3 facing = Vec3.Cross(sheet.Vertices[b] - sheet.Vertices[a], sheet.Vertices[c] - sheet.Vertices[a]);
            bool flip = Vec3.Dot(facing, sheet.Normals[a] + sheet.Normals[b] + sheet.Normals[c]) < 0f;
            triangles.Add(a);
            triangles.Add(flip ? c : b);
            triangles.Add(flip ? b : c);
        }
    }
}
