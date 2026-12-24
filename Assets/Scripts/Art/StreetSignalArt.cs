using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A traffic signal's post with its arm over the lane it is for and its one head (StreetSignalHead's measures): a
    /// dark housing with a pale edge that stands out against snow, wood and night alike, and its three dark
    /// lenses. The lamp that is lit is not drawn here but by StreetSignalLamps. For the art of any place with
    /// streets: it brings its own colours. No engine.
    /// </summary>
    public static class StreetSignalArt
    {
        /// <summary>The most triangles one takes, and in the Light look.</summary>
        public const int Triangles = 46, LightTriangles = 22;

        /// <summary>The post goes down past its snow (m).</summary>
        private const float Footing = 0.4f;

        /// <summary>
        /// Adds one at b's transform: its origin on the snow at the post's foot, +Z down the hill. paint selects
        /// the surface for "Metal" (dark), "Trim" (pale) and "Glass" (a lens; not asked for in the Light look).
        /// </summary>
        public static void Add(ModelBuilder b, int way, bool light, Action<ModelBuilder, string> paint)
        {
            StreetSignalHead.Arm(way, out int armX, out int armZ);
            StreetSignalHead.Facing(way, out int faceX, out int faceZ);
            const float Arm = StreetSignalHead.ArmHeight, Reach = StreetSignalHead.ArmReach;
            const float Wide = StreetSignalHead.HeadWidth, Tall = StreetSignalHead.HeadTall, Deep = StreetSignalHead.HeadDeep;

            paint(b, "Metal");
            b.Push().Translate(0f, (Arm + 0.1f - Footing) * 0.5f, 0f).Sleeve(0.18f, Arm + 0.1f + Footing, 0.18f).Pop();
            b.Push().Translate(armX * Reach * 0.5f, Arm, armZ * Reach * 0.5f).RotateY(armZ != 0 ? 90f : 0f).RotateZ(90f).Sleeve(0.13f, Reach, 0.13f).Pop();

            // The head: local +Z the way it faces
            b.Push().Translate(armX * Reach, StreetSignalHead.HeadHeight, armZ * Reach).RotateY(faceX > 0 ? 90f : faceX < 0 ? -90f : faceZ < 0 ? 180f : 0f);
            if (light)
            {
                Face(b, Wide - 0.2f, Tall - 0.2f, Deep * 0.5f, 1f);
                Face(b, Wide, Tall, -Deep * 0.5f + 0.05f, -1f);
                paint(b, "Trim");
                Face(b, Wide, Tall, Deep * 0.5f - 0.15f, 1f);
            }
            else
            {
                b.Push().Translate(0f, 0f, 0.05f).Box(Wide - 0.2f, Tall - 0.2f, Deep - 0.1f).Pop();
                paint(b, "Trim");
                b.Push().Translate(0f, 0f, -Deep * 0.5f + 0.05f).Box(Wide, Tall, 0.1f).Pop();
                paint(b, "Glass");
                for (int i = 0; i < 3; i++)
                {
                    b.Push().Translate(0f, (i - 1) * StreetSignalHead.LampPitch, 0f);
                    Face(b, 0.6f, 0.6f, Deep * 0.5f + 0.03f, 1f);
                    b.Pop();
                }
            }
            b.Pop();
        }

        private static void Face(ModelBuilder b, float wide, float tall, float z, float outward)
        {
            float x = wide * 0.5f, y = tall * 0.5f;
            var a = new Vec3(-x, -y, z);
            var c = new Vec3(x, y, z);
            var out_ = new Vec3(0f, 0f, outward);
            b.Triangle(a, new Vec3(x, -y, z), c, out_);
            b.Triangle(a, c, new Vec3(-x, y, z), out_);
        }
    }
}
