using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The fishers' villages on the frozen lake (LakeLayout.ShacksInRect, HolesInRect): four kinds of little
    /// painted shack, each with a stove pipe and its puff of smoke, lit windows, a fish over the door, skis on
    /// the wall and a sled; the holes in the ice with a crate to sit on, a rod and a little flag; and a string of
    /// pennants between two neighbours. A chunk's share is merged into one model in the chunk's space.
    ///
    /// A shack's own space: the floor's middle on the ice, the door toward +Z, inside its LakeShack box but for
    /// eaves, pipe, skis and sled. The box is what is hit (LakeSolids); nothing here is ridden. No UnityEngine.
    /// </summary>
    public static class LakeShackArt
    {
        public const string PaintPart = "LakePaint", TrimPart = "LakeTrim", WoodPart = "LakeWood", IronPart = "LakeIron", WindowPart = "LakeWindow";
        public const string WaterPart = "LakeWater";

        /// <summary>The most triangles one shack may have, and in the light build.</summary>
        public const int MaxTriangles = 320, LightMaxTriangles = 200;

        /// <summary>The most of one hole with its crate, rod and flag.</summary>
        public const int MaxHoleTriangles = 90;

        /// <summary>A hole's radius (m).</summary>
        public const float HoleRadius = 0.35f;

        public const int Kinds = 4, Paints = 6;

        // The light build draws its shacks in the first half of the paints: neighbours still differ
        private const int LightPaints = 3;

        private static readonly ArtColor[] Colours =
        {
            new ArtColor(0.80f, 0.20f, 0.17f), new ArtColor(0.93f, 0.68f, 0.18f), new ArtColor(0.13f, 0.55f, 0.56f),
            new ArtColor(0.52f, 0.25f, 0.48f), new ArtColor(0.20f, 0.45f, 0.28f), new ArtColor(0.36f, 0.62f, 0.88f)
        };

        private static readonly ArtColor Trim = new ArtColor(0.97f, 0.93f, 0.82f);
        private static readonly ArtColor Wood = new ArtColor(0.52f, 0.34f, 0.20f);
        private static readonly ArtColor Iron = new ArtColor(0.22f, 0.23f, 0.27f);
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor WindowColor = new ArtColor(1.00f, 0.80f, 0.42f);
        private static readonly ArtColor WindowGlow = new ArtColor(0.90f, 0.58f, 0.20f);

        /// <summary>Water, wherever the lake shows some: dark, and not see-through.</summary>
        internal static readonly ArtColor Water = new ArtColor(0.05f, 0.13f, 0.19f);

        // Walls reach this far under the ice: it falls a little across a floor (m)
        private const float Sunk = 0.18f;

        private static readonly ArtModel[] Models = new ArtModel[Kinds * Paints * 2];

        /// <summary>One shack, built once a kind and a paint.</summary>
        public static ArtModel Shack(LakeShackKind kind, int paint, bool light)
        {
            int k = Wrap((int)kind, Kinds), p = Wrap(paint, light ? LightPaints : Paints);
            int index = (k * Paints + p) * 2 + (light ? 1 : 0);
            return Models[index] ??= BuildShack((LakeShackKind)k, p, light);
        }

        /// <summary>
        /// A chunk's shacks, holes and pennants merged, in the space of the chunk centred on (originX, originZ).
        /// ground gives the ice's height at a chunk-local point. In the light build the Extra ones are left out.
        /// </summary>
        public static ArtModel Build(List<LakeShack> shacks, List<LakeHole> holes, double originX, double originZ, Func<float, float, float> ground, bool light)
        {
            var into = new ArtModel { Name = "LakeVillage" };
            for (int i = 0; shacks != null && i < shacks.Count; i++)
            {
                LakeShack at = shacks[i];
                if (light && at.Extra) continue;
                float x = (float)(at.X - originX), z = (float)(at.Z - originZ);
                LakeArtKit.Merge(into, Shack(at.Kind, at.Paint, light), new Vec3(x, ground(x, z), z), (float)at.Yaw);
            }

            for (int i = 0; holes != null && i < holes.Count; i++)
            {
                LakeHole at = holes[i];
                if (light && at.Extra) continue;
                float x = (float)(at.X - originX), z = (float)(at.Z - originZ);
                LakeArtKit.Merge(into, Hole(i % 2 == 1), new Vec3(x, ground(x, z), z), HoleYaw(shacks, at));
            }

            if (!light) HangPennants(into, shacks, originX, originZ, ground);
            return into;
        }

        // Its fisher looks away from the shack they sit by, and so does what stands round the hole
        private static float HoleYaw(List<LakeShack> shacks, in LakeHole hole)
        {
            for (int i = 0; shacks != null && i < shacks.Count; i++)
            {
                if (shacks[i].Village == hole.Village && shacks[i].Index == hole.Index && Math.Abs(shacks[i].Z - hole.Z) + Math.Abs(shacks[i].X - hole.X) < 12) return (float)shacks[i].Yaw;
            }
            return 0f;
        }

        #region Shacks

        private static ArtModel BuildShack(LakeShackKind kind, int paint, bool light)
        {
            var b = new ModelBuilder("LakeShack" + kind + paint);
            switch (kind)
            {
                case LakeShackKind.RoundTin: RoundTin(b, paint, light); break;
                case LakeShackKind.Tent: Tent(b, paint, light); break;
                case LakeShackKind.Tall: Tall(b, paint, light); break;
                default: Plank(b, paint, light); break;
            }
            return b.Build();
        }

        // The colour for what is drawn next. Every kind of shack in it is one part, so one finish: boards, or plain for tin and cloth
        private static void Coat(ModelBuilder b, int paint, bool boards)
        {
            b.Paint(PaintPart + paint, Colours[paint], 0.15f).Texture(ArtTexture.Wood).Plain(!boards);
        }

        private static void Timber(ModelBuilder b)
        {
            b.Paint(WoodPart, Wood, 0.15f).Texture(ArtTexture.Wood).Plain(false);
        }

        // Boards, a pitched roof deep in snow, a window either side
        private static void Plank(ModelBuilder b, int paint, bool light)
        {
            const float w = 2.24f, l = 2.84f, eaves = 1.78f, ridge = 2.36f;
            Coat(b, paint, true);
            Walls(b, w, l, eaves);
            Gables(b, w, l, eaves, ridge);
            if (!light) CornerBoards(b, w, l, eaves);
            Roof(b, w, l, eaves, ridge);

            Door(b, -0.32f, l * 0.5f, 0.86f, 1.62f);
            Window(b, 0.66f, 1.12f, l * 0.5f, 0.5f, 0.5f, 0f);
            Window(b, 0f, 1.12f, w * 0.5f, 0.8f, 0.56f, 90f);
            Window(b, 0f, 1.12f, l * 0.5f, 0.8f, 0.56f, 180f);
            Fish(b, 0f, 2.0f, l * 0.5f, 0.62f, 0f);
            Fish(b, 0f, 1.76f, l * 0.5f, 0.72f, 180f);

            Pipe(b, new Vec3(0.55f, 1.9f, -0.7f), 0.95f, 0f, light);
            if (light) return;
            Skis(b, -w * 0.5f);
            Sled(b, 1.62f, 0.3f);
        }

        // A half barrel of ribbed tin
        private static void RoundTin(ModelBuilder b, int paint, bool light)
        {
            const float half = 1.13f, l = 2.84f, low = 0.7f, top = 1.98f;
            const int steps = 8;
            var arch = new Vec3[steps + 3];
            arch[0] = new Vec3(half, -Sunk, 0f);
            for (int i = 0; i <= steps; i++)
            {
                float a = MathF.PI * i / steps;
                arch[i + 1] = new Vec3(half * MathF.Cos(a), low + (top - low) * MathF.Sin(a), 0f);
            }
            arch[steps + 2] = new Vec3(-half, -Sunk, 0f);

            Coat(b, paint, false);
            var middle = new Vec3(0f, 0.6f, 0f);
            Arch(b, arch, -l * 0.5f, l * 0.5f, middle);
            for (int end = -1; end <= 1; end += 2)
            {
                var to = new Vec3(0f, 0f, end);
                for (int i = 1; i + 1 < arch.Length; i++) b.Triangle(arch[0] + to * (l * 0.5f), arch[i] + to * (l * 0.5f), arch[i + 1] + to * (l * 0.5f), to);
            }

            // Hoops round it, and the snow that has not slid off
            b.Paint(TrimPart, Trim, 0.2f);
            for (int hoop = -1; !light && hoop <= 1; hoop++) Arch(b, Grown(arch, middle, 0.035f), hoop * 0.98f - 0.05f, hoop * 0.98f + 0.05f, middle);
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
            Vec3[] cap = Grown(arch, middle, 0.07f);
            for (int i = 3; i <= steps - 2; i++) Strip(b, cap[i], cap[i + 1], -l * 0.5f - 0.06f, l * 0.5f + 0.06f, middle);
            for (int i = 3; i <= steps - 2; i++)
            {
                Rim(b, arch[i], arch[i + 1], cap[i], cap[i + 1], l * 0.5f + 0.06f, 1f);
                Rim(b, arch[i], arch[i + 1], cap[i], cap[i + 1], l * 0.5f + 0.06f, -1f);
            }

            Door(b, 0f, l * 0.5f, 0.8f, 1.45f);
            Window(b, 0f, 1.05f, l * 0.5f, 0.85f, 0.55f, 180f);
            Fish(b, 0f, 1.72f, l * 0.5f, 0.6f, 0f);
            Fish(b, 0f, 1.6f, l * 0.5f, 0.6f, 180f);
            Pipe(b, new Vec3(0.5f, 1.7f, 0.5f), 0.95f, 0f, light);
            if (light) return;
            Sled(b, -1.62f, -0.4f);
        }

        // Canvas over crossed poles, on a sled to be pulled where the fish are
        private static void Tent(ModelBuilder b, int paint, bool light)
        {
            const float w = 2.1f, l = 2.5f, floor = 0.3f, top = 1.98f, ridge = 1.3f;
            Timber(b);
            b.Push().Translate(0f, floor - 0.06f, 0f).Box(w + 0.1f, 0.12f, l + 0.1f).Pop();
            b.Paint(IronPart, Iron, 0.4f, 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * 0.78f, 0.1f, 0f).Box(0.1f, 0.2f + 0.1f, l + 0.3f).Pop();
            }

            Coat(b, paint, false);
            var ridgeBack = new Vec3(0f, top, -ridge * 0.5f);
            var ridgeFront = new Vec3(0f, top, ridge * 0.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                var back = new Vec3(side * w * 0.5f, floor, -l * 0.5f);
                var front = new Vec3(side * w * 0.5f, floor, l * 0.5f);
                var way = new Vec3(side, 0.5f, 0f);
                b.Triangle(back, front, ridgeFront, way);
                b.Triangle(back, ridgeFront, ridgeBack, way);
            }
            b.Triangle(new Vec3(-w * 0.5f, floor, l * 0.5f), new Vec3(w * 0.5f, floor, l * 0.5f), ridgeFront, new Vec3(0f, 0.3f, 1f));
            b.Triangle(new Vec3(-w * 0.5f, floor, -l * 0.5f), new Vec3(w * 0.5f, floor, -l * 0.5f), ridgeBack, new Vec3(0f, 0.3f, -1f));

            // The flap, folded back, with the light behind it
            var face = new Vec3(0f, top - floor, -(l - ridge) * 0.5f);      // up the front canvas
            var foot = new Vec3(0f, floor, l * 0.5f);
            var off = new Vec3(0f, 0.012f, 0.03f);
            var right = new Vec3(1f, 0f, 0f);
            b.Paint(WindowPart, WindowColor, WindowGlow, 0.4f);
            b.Triangle(foot + off - right * 0.36f, foot + off + right * 0.36f, foot + face * 0.68f + off, new Vec3(0f, 0.3f, 1f));
            b.Paint(TrimPart, Trim, 0.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Triangle(foot + off * 1.6f + right * (side * 0.36f), foot + off * 1.6f + right * (side * 0.62f), foot + face * 0.72f + off * 1.6f, new Vec3(0f, 0.3f, 1f));
            }

            // A patch of window up the back, seen from the slope above, and the fish on both long sides
            var up = new Vec3(0f, top - floor, (l - ridge) * 0.5f);
            var heel = new Vec3(0f, floor, -l * 0.5f);
            var behind = new Vec3(0f, 0.012f, -0.03f);
            b.Paint(WindowPart, WindowColor, WindowGlow, 0.4f);
            Vec3 lo = heel + up * 0.24f + behind, hi = heel + up * 0.52f + behind;
            b.Triangle(lo - right * 0.38f, lo + right * 0.38f, hi + right * 0.24f, new Vec3(0f, 0.3f, -1f));
            b.Triangle(lo - right * 0.38f, hi + right * 0.24f, hi - right * 0.24f, new Vec3(0f, 0.3f, -1f));
            float lean = MathF.Atan2(w * 0.5f, top - floor) * 180f / MathF.PI;
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(side * w * 0.25f, (floor + top) * 0.5f, 0f).RotateY(side * 90f).RotateX(-lean);
                Fish(b, 0f, -0.1f, 0f, 0.8f, 0f);
                b.Pop();
            }

            // The poles come out at the top
            Timber(b);
            for (int end = -1; end <= 1; end += 2)
            {
                float z = end * ridge * 0.5f;
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Tube(new Vec3(side * 0.09f, top - 0.16f, z), new Vec3(-side * 0.17f, top + 0.24f, z), 0.028f, 0.022f, 4, false, true);
                }
            }
            Pipe(b, new Vec3(0.42f, 1.3f, -0.2f), 1.0f, 0f, light);
            if (light) return;
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
            b.Push().Translate(0f, top - 0.03f, 0f).TaperedBox(0.26f, ridge + 0.1f, 0.1f, 0.05f, ridge - 0.1f).Pop();
        }

        // One and a half storeys on the ground of a wardrobe, all of it a little out of true
        private static void Tall(ModelBuilder b, int paint, bool light)
        {
            const float w = 1.62f, l = 1.82f, eaves = 2.45f, ridge = 3.12f;
            b.Push().RotateZ(1.6f);
            Coat(b, paint, true);
            Walls(b, w, l, eaves);
            Gables(b, w, l, eaves, ridge);
            if (!light) CornerBoards(b, w, l, eaves);
            Roof(b, w, l, eaves, ridge);
            Door(b, 0f, l * 0.5f, 0.78f, 1.66f);
            Window(b, 0f, 2.3f, l * 0.5f, 0.5f, 0.5f, 0f);
            Window(b, 0f, 2.15f, l * 0.5f, 0.55f, 0.6f, 180f);
            Window(b, 0f, 1.2f, w * 0.5f, 0.6f, 0.6f, -90f);
            Fish(b, 0f, 1.35f, l * 0.5f, 0.72f, 180f);
            Pipe(b, new Vec3(0.42f, 2.6f, -0.35f), 0.95f, 0.2f, light);
            b.Pop();
            if (light) return;
            Skis(b, w * 0.5f);
            Sled(b, -1.25f, 0.2f);
        }

        private static void Walls(ModelBuilder b, float w, float l, float eaves)
        {
            b.Push().Translate(0f, (eaves - Sunk) * 0.5f, 0f).Sleeve(w, eaves + Sunk, l).Pop();
        }

        private static void Gables(ModelBuilder b, float w, float l, float eaves, float ridge)
        {
            for (int end = -1; end <= 1; end += 2)
            {
                float z = end * l * 0.5f;
                b.Triangle(new Vec3(-w * 0.5f, eaves, z), new Vec3(w * 0.5f, eaves, z), new Vec3(0f, ridge, z), new Vec3(0f, 0f, end));
            }
        }

        private static void CornerBoards(ModelBuilder b, float w, float l, float eaves)
        {
            b.Paint(TrimPart, Trim, 0.2f);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2) b.Push().Translate(x * w * 0.5f, (eaves - Sunk) * 0.5f, z * l * 0.5f).Sleeve(0.13f, eaves + Sunk, 0.13f).Pop();
            }
        }

        // Two slabs of snow, thick as a mattress, over the edge all round
        private static void Roof(ModelBuilder b, float w, float l, float eaves, float ridge)
        {
            const float thick = 0.16f, over = 0.13f;
            float rise = ridge - eaves, half = w * 0.5f;
            float pitch = MathF.Atan2(rise, half), length = MathF.Sqrt(rise * rise + half * half) + over;
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(0f, ridge, 0f).RotateZ(-side * pitch * 180f / MathF.PI).Translate(side * length * 0.5f, thick * 0.45f, 0f)
                    .Box(length, thick, l + 2f * over).Pop();
            }
        }

        private static void Door(ModelBuilder b, float x, float z, float width, float height)
        {
            b.Paint(TrimPart, Trim, 0.2f);
            b.Push().Translate(x, height * 0.5f - 0.02f, z).Box(width, height, 0.07f).Pop();
            Timber(b);
            b.Push().Translate(x, height * 0.5f - 0.06f, z + 0.02f).Box(width - 0.18f, height - 0.14f, 0.07f).Pop();
        }

        // On the wall that faces degrees round from the door's, from the middle of it
        private static void Window(ModelBuilder b, float x, float y, float out1, float width, float height, float degrees)
        {
            b.Push().RotateY(degrees).Translate(x, y, out1);
            b.Paint(TrimPart, Trim, 0.2f).Box(width + 0.16f, height + 0.16f, 0.06f);
            b.Paint(WindowPart, WindowColor, WindowGlow, 0.4f);
            b.Push().Translate(0f, 0f, PropArt.DecalLift).Box(width, height, 0.06f).Pop();
            b.Pop();
        }

        /// <summary>A flat fish of a sign, length metres from nose to tail, facing degrees round from +Z.</summary>
        private static void Fish(ModelBuilder b, float x, float y, float out1, float length, float degrees)
        {
            b.Paint(TrimPart, Trim, 0.2f);
            b.Push().RotateY(degrees).Translate(x, y, out1 + 0.03f).Scale(length);
            var toward = new Vec3(0f, 0f, 1f);
            var nose = new Vec3(0.5f, 0f, 0f);
            Vec3 upper = new Vec3(0.16f, 0.19f, 0f), lower = new Vec3(0.16f, -0.19f, 0f), back = new Vec3(-0.14f, 0.12f, 0f), belly = new Vec3(-0.14f, -0.12f, 0f);
            var root = new Vec3(-0.28f, 0f, 0f);
            b.Triangle(nose, upper, lower, toward);
            b.Triangle(upper, back, belly, toward);
            b.Triangle(upper, belly, lower, toward);
            b.Triangle(back, root, belly, toward);
            b.Triangle(new Vec3(-0.22f, 0f, 0f), new Vec3(-0.5f, 0.2f, 0f), new Vec3(-0.5f, -0.2f, 0f), toward);
            float eye = PropArt.DecalLift / length;
            b.Paint(IronPart, Iron, 0.4f, 0.3f);
            b.Triangle(new Vec3(0.26f, 0.08f, eye), new Vec3(0.34f, 0.05f, eye), new Vec3(0.26f, 0.0f, eye), toward);
            b.Pop();
        }

        // The stove's pipe with its little hat, and the smoke standing over it. crooked: how far its elbow is out
        private static void Pipe(ModelBuilder b, Vec3 foot, float height, float crooked, bool light)
        {
            b.Paint(IronPart, Iron, 0.4f, 0.3f);
            Vec3 top = foot + new Vec3(0f, height, 0f);
            if (crooked > 0f)
            {
                Vec3 elbow = foot + new Vec3(0f, height * 0.4f, 0f), knee = foot + new Vec3(crooked, height * 0.68f, 0.03f);
                top = knee + new Vec3(-0.05f, height * 0.5f, 0f);
                b.Tube(foot, elbow, 0.085f, 0.085f, 5, false, false);
                b.Tube(elbow, knee, 0.085f, 0.085f, 5, false, false);
                b.Tube(knee, top, 0.085f, 0.085f, 5, false, false);
            }
            else
            {
                b.Tube(foot, top, 0.085f, 0.085f, 5, false, false);
            }
            b.Tube(top + new Vec3(0f, 0.03f, 0f), top + new Vec3(0f, 0.16f, 0f), 0.17f, 0f, 5, true, false);

            b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
            b.Push().Translate(top.X + 0.08f, top.Y + 0.42f, top.Z + 0.1f).Ball(0.17f, 0, 0.12f, 5).Pop();
            if (!light) b.Push().Translate(top.X + 0.26f, top.Y + 0.86f, top.Z + 0.28f).Ball(0.26f, 0, 0.12f, 8).Pop();
        }

        // A pair hung crossed on the wall at x
        private static void Skis(ModelBuilder b, float x)
        {
            Timber(b);
            float side = MathF.Sign(x);
            for (int i = -1; i <= 1; i += 2)
            {
                b.Push().Translate(x + side * 0.05f, 1.02f, -0.62f).RotateX(i * 14f).Sleeve(0.035f, 1.5f, 0.09f).Pop();
            }
        }

        private static void Sled(ModelBuilder b, float x, float z)
        {
            Timber(b);
            b.Push().Translate(x, 0f, z).RotateY(12f);
            b.Push().Translate(0f, 0.24f, 0f).Box(0.42f, 0.05f, 0.95f).Pop();
            b.Paint(IronPart, Iron, 0.4f, 0.3f);
            for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * 0.17f, 0.09f, 0f).Sleeve(0.04f, 0.28f, 1.05f).Pop();
            b.Pop();
        }

        #endregion

        #region Holes

        // A hole's own space: its middle on the ice, its fisher WhereFisher metres behind it on -Z, looking to +Z
        private static readonly ArtModel[] HoleModels = new ArtModel[2];
        private const float WhereFisher = 0.95f;

        /// <summary>A hole through the ice with everything for one fisher: the crate they sit on, the rod in their hands with its line down, a bucket, and on every other one the little flag that jumps at a bite.</summary>
        public static ArtModel Hole(bool flag)
        {
            int index = flag ? 1 : 0;
            return HoleModels[index] ??= BuildHole(flag);
        }

        private static ArtModel BuildHole(bool flag)
        {
            var b = new ModelBuilder("LakeHole" + (flag ? "Flag" : ""));
            LakeArtKit.Disc(b.Paint(WaterPart, Water, 0.9f), HoleRadius, 8, 0.03f, 0.2f, 3);
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
            LakeArtKit.Ring(b, HoleRadius * 0.92f, HoleRadius + 0.17f, 8, 0.045f, 0.02f, 3);

            Timber(b);
            float crate = (float)LakeLayout.CrateHeight;
            b.Push().Translate(0f, crate * 0.5f - 0.03f, -WhereFisher).Box(0.5f, crate + 0.06f, 0.4f).Pop();
            b.Tube(new Vec3(0.12f, 0.62f, -WhereFisher + 0.36f), new Vec3(0.05f, 1.06f, 0.02f), 0.016f, 0.009f, 4, false, false);
            b.Paint(IronPart, Iron, 0.4f, 0.3f);
            b.Tube(new Vec3(0.05f, 1.06f, 0.02f), new Vec3(0.02f, 0.02f, 0.03f), 0.006f, 0.006f, 3, false, false);
            b.Push().Translate(-0.52f, -0.02f, -0.62f).Cone(0.11f, 0.15f, 0.27f, 6, false, true).Pop();
            if (!flag) return b.Build();

            // Two sticks across the ice and a flag on a third: red, for orange is the poles' that mean thin ice
            Coat(b, 0, false);
            b.Triangle(new Vec3(0.55f, 0.62f, 0.32f), new Vec3(0.55f, 0.40f, 0.32f), new Vec3(0.86f, 0.51f, 0.32f), new Vec3(0f, 0f, 1f));
            b.Triangle(new Vec3(0.55f, 0.62f, 0.318f), new Vec3(0.55f, 0.40f, 0.318f), new Vec3(0.86f, 0.51f, 0.318f), new Vec3(0f, 0f, -1f));
            Timber(b);
            b.Tube(new Vec3(0.55f, -0.04f, 0.32f), new Vec3(0.55f, 0.66f, 0.32f), 0.016f, 0.016f, 3, false, false);
            return b.Build();
        }

        #endregion

        #region Pennants

        private const float PennantMast = 3.35f;
        private const int Pennants = 13;

        // Between a village's first two shacks when both stand on this chunk: a mast at each and a string that hangs over a rider's head
        private static void HangPennants(ArtModel into, List<LakeShack> shacks, double originX, double originZ, Func<float, float, float> ground)
        {
            for (int i = 0; shacks != null && i < shacks.Count; i++)
            {
                if (shacks[i].Index != 0) continue;
                for (int j = 0; j < shacks.Count; j++)
                {
                    if (shacks[j].Village != shacks[i].Village || shacks[j].Index != 1) continue;
                    Vec3 from = Mast(shacks[i], originX, originZ, ground), to = Mast(shacks[j], originX, originZ, ground);
                    var b = new ModelBuilder("LakePennants");
                    b.Paint(IronPart, Iron, 0.4f, 0.3f);
                    foreach (Vec3 foot in new[] { from, to }) b.Tube(foot, foot + new Vec3(0f, PennantMast, 0f), 0.045f, 0.03f, 4, false, true);
                    Vec3 across = new Vec3(to.Z - from.Z, 0f, from.X - to.X).Normalized();
                    Vec3 Along(float t) => Vec3.Lerp(from, to, t) + new Vec3(0f, PennantMast - 0.06f - 0.6f * 4f * t * (1f - t), 0f);
                    for (int k = 0; k < Pennants; k++)
                    {
                        float a = (k + 0.12f) / Pennants, c = (k + 0.88f) / Pennants;
                        Vec3 left = Along(a), right = Along(c), tip = Vec3.Lerp(left, right, 0.5f) - new Vec3(0f, 0.42f, 0f);
                        if (k % 2 == 0) b.Paint(TrimPart, Trim, 0.2f);
                        else Coat(b, 0, false);
                        b.Triangle(left, right, tip, across);
                        b.Triangle(left, right, tip, across * -1f);
                    }
                    LakeArtKit.Merge(into, b.Build(), Vec3.Zero, 0f);
                }
            }
        }

        // Beside the shack's door, on the ice
        private static Vec3 Mast(in LakeShack shack, double originX, double originZ, Func<float, float, float> ground)
        {
            float cos = (float)Math.Cos(shack.Yaw), sin = (float)Math.Sin(shack.Yaw);
            float side = (float)shack.Width * 0.5f + 0.08f, front = (float)shack.Length * 0.5f + 0.08f;
            float x = (float)(shack.X - originX) + cos * side + sin * front, z = (float)(shack.Z - originZ) + cos * front - sin * side;
            return new Vec3(x, ground(x, z) - 0.1f, z);
        }

        #endregion

        // ---- Arches ------------------------------------------------------------------------

        private static Vec3[] Grown(Vec3[] arch, Vec3 middle, float by)
        {
            var grown = new Vec3[arch.Length];
            for (int i = 0; i < arch.Length; i++)
            {
                Vec3 d = arch[i] - middle;
                if (i == 0 || i == arch.Length - 1) d.Y = 0f;
                grown[i] = arch[i] + d.Normalized() * by;
            }
            return grown;
        }

        private static void Arch(ModelBuilder b, Vec3[] arch, float z0, float z1, Vec3 middle)
        {
            for (int i = 0; i + 1 < arch.Length; i++) Strip(b, arch[i], arch[i + 1], z0, z1, middle);
        }

        private static void Strip(ModelBuilder b, Vec3 p, Vec3 q, float z0, float z1, Vec3 middle)
        {
            Vec3 a0 = new Vec3(p.X, p.Y, z0), a1 = new Vec3(p.X, p.Y, z1), c0 = new Vec3(q.X, q.Y, z0), c1 = new Vec3(q.X, q.Y, z1);
            Vec3 away = (p + q) * 0.5f - middle;
            b.Triangle(a0, a1, c1, away);
            b.Triangle(a0, c1, c0, away);
        }

        // The end of a layer lying on an arch
        private static void Rim(ModelBuilder b, Vec3 p, Vec3 q, Vec3 up, Vec3 uq, float z, float end)
        {
            var way = new Vec3(0f, 0f, end);
            Vec3 a = new Vec3(p.X, p.Y, z * end), c = new Vec3(q.X, q.Y, z * end), ua = new Vec3(up.X, up.Y, z * end), uc = new Vec3(uq.X, uq.Y, z * end);
            b.Triangle(a, c, uc, way);
            b.Triangle(a, uc, ua, way);
        }

        private static int Wrap(int i, int count) => ((i % count) + count) % count;
    }
}
