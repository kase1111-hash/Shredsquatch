using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The small plants of a chunk (PlantLayout) as one model in the chunk's own space, plus the few trunks that can be
    /// hit. Each kind is built once a variant and copied in, turned and scaled, into at most six parts: the terrain's own
    /// snow, green, straw, brown, red and heather. A chunk full of plants is six meshes.
    ///
    /// They are toys: few and fat stalks, big berries, round heads. From a board at speed a plant is its
    /// colour and its outline for half a second, so each kind has one of each to itself, and no white plant is all white.
    ///
    /// Beside a frozen lake there is hoarfrost on them (PlantLayout.Plant.Frosted): what looks up is white, and feathers of ice stand
    /// out from the stems into the wind, whichever way a plant is turned.
    /// </summary>
    public static class PlantArt
    {
        /// <summary>The parts. The snow is GroundScatter.SnowPart, so it is drawn with the terrain's own material.</summary>
        public const string GreenPart = "PlantGreen";
        public const string StrawPart = "PlantStraw";
        public const string BarkPart = "PlantBark";
        public const string RedPart = "PlantRed";
        public const string HeatherPart = "PlantHeather";

        /// <summary>The most triangles a chunk's plants may have: on a desktop, and on the light tier.</summary>
        public const int MaxTriangles = 6000;
        public const int LightTriangles = 3000;

        /// <summary>They are drawn while the camera is within this of a chunk's plants (m).</summary>
        public const float ShowDistance = 200f;
        public const float LightShowDistance = 140f;

        /// <summary>A plant's foot goes this far into the snow (m), so none shows a gap on a slope.</summary>
        public const float Foot = 0.12f;

        /// <summary>A dwarf pine's collider: its radius, and its height as a share of the plant's.</summary>
        public const float TrunkRadius = 0.28f;
        public const float TrunkHeight = 0.8f;

        /// <summary>Hoarfrost: how much of a plant's height is free of it, from its foot up, and how many feathers of ice grow on one at least and at most.</summary>
        public const float FrostFrom = 0.25f;
        public const int FewestFeathers = 8, MostFeathers = 14;

        // A face looks up as far as frost is concerned from this much on; a feather's length (m), and its width as a share of that
        private const float FrostUp = 0.12f, FeatherShort = 0.09f, FeatherLong = 0.17f, FeatherWide = 0.34f;

        // Deeper than the needles of the trees behind them would be on their own, and warm: against blue-white snow
        // at noon and at night alike it is warm colours that read
        private static readonly ArtColor Green = new ArtColor(0.24f, 0.50f, 0.20f);
        private static readonly ArtColor Straw = new ArtColor(0.93f, 0.70f, 0.27f);
        private static readonly ArtColor Bark = new ArtColor(0.55f, 0.26f, 0.12f);
        private static readonly ArtColor Red = new ArtColor(0.90f, 0.11f, 0.12f);
        private static readonly ArtColor Heather = new ArtColor(0.74f, 0.30f, 0.66f);
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);

        /// <summary>A chunk's plants, built.</summary>
        public sealed class ChunkPlants
        {
            public ArtModel Model;

            /// <summary>The dwarf pines' trunks, in the chunk's own space.</summary>
            public readonly List<ForestArt.Trunk> Trunks = new List<ForestArt.Trunk>();

            /// <summary>The plants that were built, in the order they were taken.</summary>
            public readonly List<PlantLayout.Plant> Drawn = new List<PlantLayout.Plant>();

            /// <summary>How many were left out to stay inside the budget.</summary>
            public int LeftOut;
        }

        private static readonly ArtModel[] Models = new ArtModel[PlantLayout.KindCount * PlantLayout.Variants];

        /// <summary>The model of a kind's variant (any variant number wraps round), built once.</summary>
        public static ArtModel Model(PlantLayout.Kind kind, int variant)
        {
            int v = PlantLayout.Wrap(variant), index = (int)kind * PlantLayout.Variants + v;
            return Models[index] ??= Build(kind, v);
        }

        // A feather of ice: where on a stem it grows, how long it is and how far up it points (m, before the plant's scale and turn)
        private struct Feather
        {
            public Vec3 Root;
            public float Length, Up, Side;
        }

        private static readonly ArtModel[] FrostedModels = new ArtModel[PlantLayout.KindCount * PlantLayout.Variants];
        private static readonly Feather[][] Feathers = new Feather[PlantLayout.KindCount * PlantLayout.Variants][];

        /// <summary>The same model with hoarfrost on all that looks up, above its lowest part. The feathers are not in it: they turn with the wind and not with the plant.</summary>
        public static ArtModel Frosted(PlantLayout.Kind kind, int variant)
        {
            int v = PlantLayout.Wrap(variant), index = (int)kind * PlantLayout.Variants + v;
            return FrostedModels[index] ??= Frost(Model(kind, v), kind, PlantLayout.Height(kind, v));
        }

        private static ArtModel Frost(ArtModel plain, PlantLayout.Kind kind, float height)
        {
            // A bush that is snowed over has its white already, and one of them a face to be seen
            if (kind == PlantLayout.Kind.SnowShrub) return plain;

            var model = new ArtModel { Name = plain.Name + "Frosted" };
            ArtPart snow = null;
            foreach (ArtPart from in plain.Parts)
            {
                ArtPart to = from.CopyFinish();
                model.Parts.Add(to);
                if (to.Name == GroundScatter.SnowPart) snow = to;
            }
            if (snow == null) model.Parts.Add(snow = new ArtPart { Name = GroundScatter.SnowPart, Color = Snow, Emission = ArtColor.Black, Smoothness = 0.3f });

            for (int p = 0; p < plain.Parts.Count; p++)
            {
                List<Vec3> points = plain.Parts[p].Vertices, normals = plain.Parts[p].Normals;
                for (int i = 0; i + 2 < points.Count; i += 3)
                {
                    bool white = (points[i].Y + points[i + 1].Y + points[i + 2].Y) / 3f > FrostFrom * height && Vec3.Cross(points[i + 1] - points[i], points[i + 2] - points[i]).Normalized().Y > FrostUp;
                    ArtPart to = white ? snow : model.Parts[p];
                    for (int k = i; k < i + 3; k++)
                    {
                        to.Vertices.Add(points[k]);
                        to.Normals.Add(normals[k]);
                    }
                }
            }
            return model;
        }

        // Where a kind's feathers grow: on its stems and leaves, wherever they have some height
        private static Feather[] FeathersOf(PlantLayout.Kind kind, int variant)
        {
            int v = PlantLayout.Wrap(variant), index = (int)kind * PlantLayout.Variants + v;
            if (Feathers[index] != null) return Feathers[index];

            ArtModel model = Model(kind, v);
            float height = PlantLayout.Height(kind, v), most = (float)PlantLayout.Reach(kind);
            var random = new ArtRandom(8803 + index * 131);
            var found = new List<Feather>();
            int wanted = FewestFeathers + index % (MostFeathers - FewestFeathers + 1);
            for (int tries = 0; tries < 400 && found.Count < wanted; tries++)
            {
                ArtPart part = model.Parts[random.Range(0, model.Parts.Count)];
                int at = 3 * random.Range(0, part.Vertices.Count / 3);
                float s = random.Next(), t = random.Next() * (1f - s);
                Vec3 root = part.Vertices[at] * (1f - s - t) + part.Vertices[at + 1] * s + part.Vertices[at + 2] * t;
                float length = random.Range(FeatherShort, FeatherLong);
                if (part.Name == GroundScatter.SnowPart || root.Y < FrostFrom * height || MathF.Sqrt(root.X * root.X + root.Z * root.Z) + 1.2f * length > most) continue;
                found.Add(new Feather { Root = root, Length = length, Up = random.Range(-0.15f, 0.75f), Side = random.Range(-0.45f, 0.45f) });
            }
            return Feathers[index] = found.ToArray();
        }

        // The frosted plants' feathers, for as many as there is room for, the first plants first
        private static int AddFeathers(ArtPart snow, List<PlantLayout.Plant> plants, double originX, double originZ, Func<float, float, float> groundHeight, int room)
        {
            int added = 0;
            foreach (PlantLayout.Plant plant in plants)
            {
                if (!plant.Frosted) continue;
                Feather[] feathers = FeathersOf(plant.Kind, plant.Variant);
                if (added + 2 * feathers.Length > room) break;

                float x = (float)(plant.X - originX), z = (float)(plant.Z - originZ), y = groundHeight(x, z);
                float yaw = plant.Yaw * (MathF.PI / 180f), cos = MathF.Cos(yaw), sin = MathF.Sin(yaw), scale = plant.Scale;
                foreach (Feather f in feathers)
                {
                    // The wind comes from the left of one who rides down, and a feather grows into it
                    var root = new Vec3(x + (cos * f.Root.X + sin * f.Root.Z) * scale, y + f.Root.Y * scale, z + (cos * f.Root.Z - sin * f.Root.X) * scale);
                    Vec3 along = new Vec3(-1f, f.Up, f.Side).Normalized() * (f.Length * scale);
                    Vec3 half = Vec3.Cross(along, new Vec3(0f, 0f, 1f)).Normalized() * (0.5f * FeatherWide * f.Length * scale), tip = root + along;
                    Vec3 low = root - half, high = root + half, normal = Vec3.Cross(high - low, tip - low).Normalized();
                    Spike(low, high, tip, normal);
                    Spike(low, tip, high, normal * -1f);
                }
                added += 2 * feathers.Length;
            }
            return added;

            void Spike(Vec3 a, Vec3 b, Vec3 c, Vec3 normal)
            {
                snow.Vertices.Add(a);
                snow.Vertices.Add(b);
                snow.Vertices.Add(c);
                for (int k = 0; k < 3; k++) snow.Normals.Add(normal);
            }
        }

        /// <summary>
        /// Builds a chunk's plants (world positions) in the space of the chunk centred on (originX, originZ). groundHeight
        /// gives the snow's height at a chunk-local point. Past maxTriangles the plants PlantLayout keeps last are left
        /// out. fewerColours paints the heather straw: one mesh less to draw, and leaves out the feathers of frost, as any chunk
        /// does that has no triangles left for them: no plant goes for a feather.
        /// </summary>
        public static ChunkPlants Build(List<PlantLayout.Plant> plants, double originX, double originZ,
            Func<float, float, float> groundHeight, int maxTriangles = MaxTriangles, bool fewerColours = false)
        {
            var chunk = new ChunkPlants { Model = new ArtModel { Name = "Plants" } };
            ArtPart snow = AddPart(chunk.Model, GroundScatter.SnowPart, Snow, 0.3f);
            ArtPart green = AddPart(chunk.Model, GreenPart, Green);
            ArtPart straw = AddPart(chunk.Model, StrawPart, Straw);
            ArtPart bark = AddPart(chunk.Model, BarkPart, Bark);
            ArtPart red = AddPart(chunk.Model, RedPart, Red);
            ArtPart heather = fewerColours ? straw : AddPart(chunk.Model, HeatherPart, Heather);
            if (plants == null || plants.Count == 0 || groundHeight == null) return chunk;

            // The ones PlantLayout keeps first come first, in a fixed order
            var order = new int[plants.Count];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            Array.Sort(order, (a, b) =>
            {
                int byKeep = plants[b].Keep.CompareTo(plants[a].Keep);
                return byKeep != 0 ? byKeep : a.CompareTo(b);
            });

            int triangles = 0;
            foreach (int n in order)
            {
                PlantLayout.Plant plant = plants[n];
                ArtModel model = plant.Frosted ? Frosted(plant.Kind, plant.Variant) : Model(plant.Kind, plant.Variant);
                if (triangles + model.TriangleCount > maxTriangles)
                {
                    chunk.LeftOut++;
                    continue;
                }

                float x = (float)(plant.X - originX), z = (float)(plant.Z - originZ);
                float y = groundHeight(x, z);
                if (float.IsNaN(y) || float.IsInfinity(y)) continue;

                float yaw = plant.Yaw * (MathF.PI / 180f), scale = plant.Scale;
                float cos = MathF.Cos(yaw), sin = MathF.Sin(yaw);

                // A mat lies on the slope it grows on; everything else stands upright
                bool lies = PlantLayout.Lies(plant.Kind);
                float reach = (float)PlantLayout.Reach(plant.Kind) * scale;
                float rightUp = lies ? Rise(groundHeight(x + reach, z), groundHeight(x - reach, z), reach) : 0f;
                float downUp = lies ? Rise(groundHeight(x, z + reach), groundHeight(x, z - reach), reach) : 0f;

                foreach (ArtPart from in model.Parts)
                {
                    ArtPart to = from.Name switch
                    {
                        GreenPart => green,
                        StrawPart => straw,
                        BarkPart => bark,
                        RedPart => red,
                        HeatherPart => heather,
                        _ => snow
                    };
                    for (int v = 0; v < from.Vertices.Count; v++)
                    {
                        Vec3 a = from.Vertices[v], normal = from.Normals[v];
                        float ax = (cos * a.X + sin * a.Z) * scale, az = (cos * a.Z - sin * a.X) * scale;
                        to.Vertices.Add(new Vec3(x + ax, y + a.Y * scale + ax * rightUp + az * downUp, z + az));

                        // Sheared up the slope, so a face's normal leans back from it
                        float nx = cos * normal.X + sin * normal.Z, nz = cos * normal.Z - sin * normal.X;
                        to.Normals.Add(lies
                            ? new Vec3(nx - normal.Y * rightUp, normal.Y, nz - normal.Y * downUp).Normalized()
                            : new Vec3(nx, normal.Y, nz));
                    }
                }

                triangles += model.TriangleCount;
                chunk.Drawn.Add(plant);
                if (!plant.Solid) continue;

                float height = plant.Height * TrunkHeight;
                chunk.Trunks.Add(new ForestArt.Trunk { X = x, Y = y + height * 0.5f, Z = z, Radius = TrunkRadius, Height = height });
            }
            if (!fewerColours) AddFeathers(snow, chunk.Drawn, originX, originZ, groundHeight, maxTriangles - triangles);
            return chunk;
        }

        // How steeply the snow rises over twice reach, held to what a mat can follow
        private static float Rise(float high, float low, float reach)
        {
            float rise = (high - low) / (2f * reach);
            return float.IsNaN(rise) ? 0f : Math.Clamp(rise, -1f, 1f);
        }

        private static ArtPart AddPart(ArtModel model, string name, ArtColor color, float smoothness = 0.1f)
        {
            var part = new ArtPart { Name = name, Color = color, Emission = ArtColor.Black, Smoothness = smoothness, Metallic = 0f }.Borrow();
            model.Parts.Add(part);
            return part;
        }

        #region The kinds

        private static ArtModel Build(PlantLayout.Kind kind, int variant)
        {
            var b = new ModelBuilder(kind.ToString() + variant);
            var random = new ArtRandom(5101 + variant * 47 + (int)kind * 1019);
            float height = PlantLayout.Height(kind, variant);
            switch (kind)
            {
                case PlantLayout.Kind.Grass: Grass(b, ref random, height, variant); break;
                case PlantLayout.Kind.SeedHeads: SeedHeads(b, ref random, height, variant); break;
                case PlantLayout.Kind.Dogwood: Dogwood(b, ref random, height, variant); break;
                case PlantLayout.Kind.Willow: Willow(b, ref random, height, variant); break;
                case PlantLayout.Kind.Holly: Holly(b, ref random, height, variant); break;
                case PlantLayout.Kind.Juniper: Juniper(b, ref random, height, variant); break;
                case PlantLayout.Kind.Heather: HeatherMat(b, ref random, height, variant); break;
                case PlantLayout.Kind.SnowShrub: SnowShrub(b, ref random, height, variant); break;
                case PlantLayout.Kind.Birch: Birch(b, ref random, height, variant); break;
                case PlantLayout.Kind.DwarfPine: DwarfPine(b, ref random, height, variant); break;
                case PlantLayout.Kind.Fern: Fern(b, ref random, height, variant); break;
                default: Cattails(b, ref random, height, variant); break;
            }
            return b.Build();
        }

        // Fat blades leaning out of the snow, the longest of them white with frost at the tip
        private static void Grass(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            int blades = 7 + variant % 2;
            for (int i = 0; i < blades; i++)
            {
                bool tall = i % 3 == 0;
                float yaw = 360f / blades * i + random.Range(-18f, 18f), lean = tall ? random.Range(6f, 18f) : random.Range(22f, 42f);
                Vec3 foot = Around(360f / blades * i, 0.11f, -Foot);
                Vec3 tip = foot + Heading(yaw, lean) * (Foot + height * (tall ? random.Range(0.92f, 1f) : random.Range(0.62f, 0.78f)));
                b.Paint(StrawPart, Straw).Tube(foot, tip, 0.080f, 0f, 3, false, false);
                if (!tall) continue;
                Vec3 frost = Vec3.Lerp(foot, tip, 0.74f);
                b.Paint(GroundScatter.SnowPart, Snow, 0.3f).Tube(frost, frost + (tip - frost) * 1.06f, 0.036f, 0f, 3, false, false);
            }
        }

        // Dry stalks in a loose bunch, each with a fat brown head
        private static void SeedHeads(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            int stalks = 5 + variant % 2;
            for (int i = 0; i < stalks; i++)
            {
                float yaw = 360f / stalks * i + random.Range(-25f, 25f);
                Vec3 foot = Around(yaw, 0.07f, -Foot);
                Vec3 top = foot + Heading(yaw, random.Range(5f, 19f)) * (Foot + height * (i == 0 ? 0.90f : random.Range(0.56f, 0.86f)));
                b.Paint(StrawPart, Straw).Tube(foot, top, 0.042f, 0f, 3, false, false);
                b.Paint(BarkPart, Bark);
                Spindle(b, top, Vec3.Up, 0.24f, 0.094f, 3);
            }
        }

        // Straight red switches in a fan, some forked: nothing else on the mountain is that red
        private static void Dogwood(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            b.Paint(RedPart, Red);
            int twigs = 9 + variant;
            for (int i = 0; i < twigs; i++)
            {
                float yaw = 360f / twigs * i + random.Range(-14f, 14f);
                float lean = i % 2 == 0 ? random.Range(5f, 16f) : random.Range(20f, 34f);
                Vec3 foot = Around(yaw, 0.09f, -Foot);
                Vec3 tip = foot + Heading(yaw, lean) * (Foot + height * (i % 2 == 0 ? random.Range(0.86f, 1f) : random.Range(0.66f, 0.84f)));
                b.Tube(foot, tip, 0.048f, 0f, 3, false, false);
                if (i % 3 != 0) continue;
                Vec3 fork = Vec3.Lerp(foot, tip, 0.5f);
                b.Tube(fork, fork + Heading(yaw + 70f, 34f) * (height * 0.34f), 0.034f, 0f, 3, false, false);
            }
            Drift(b, 0.40f, 0.14f, 5);
        }

        // A round brush of ochre rods, each bent outward and forked, with snowy buds at some of the ends
        private static void Willow(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            int rods = 5 + variant % 2;
            for (int i = 0; i < rods; i++)
            {
                float yaw = 360f / rods * i + random.Range(-15f, 15f);
                Vec3 foot = Around(yaw, 0.10f, -Foot);
                Vec3 knee = foot + Heading(yaw, random.Range(16f, 28f)) * (height * 0.52f);
                Vec3 tip = knee + Heading(yaw, random.Range(6f, 20f)) * (height * random.Range(0.46f, 0.60f));
                Vec3 side = knee + Heading(yaw + (i % 2 == 0 ? 50f : -50f), random.Range(38f, 52f)) * (height * 0.38f);
                b.Paint(StrawPart, Straw);
                b.Tube(foot, knee, 0.052f, 0.040f, 3, false, false);
                b.Tube(knee, tip, 0.040f, 0f, 3, false, false);
                b.Tube(knee, side, 0.034f, 0f, 3, false, false);
                if (i % 2 != 0) continue;
                b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
                Spindle(b, Vec3.Lerp(knee, tip, 0.78f), tip - knee, 0.21f, 0.062f, 3);
            }
        }

        // A dark dome with a cap of snow and berries you can count
        private static void Holly(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            float wide = 0.52f + 0.04f * variant, cap = height * 0.80f;
            b.Paint(GreenPart, Green);
            Dome(b, Vec3.Zero, wide, 1.12f, 0.80f, height * 0.42f, height * 0.94f, 6, variant * 19f);
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f)
                .Tube(new Vec3(0.02f, cap, 0f), new Vec3(0f, height, 0f), wide * 0.62f, 0f, 6, false, false);

            b.Paint(RedPart, Red);
            for (int i = 0; i < 7; i++)
            {
                bool high = i % 2 == 0;
                float yaw = 51f * i + random.Range(-10f, 10f), y = height * (high ? 0.66f : 0.36f);
                Spindle(b, Around(yaw, wide * (high ? 0.84f : 1.04f), y), Vec3.Up, 0.19f, 0.096f, 3);
            }
        }

        // Flat green cushions run together, one or two of them under snow
        private static void Juniper(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            int lobes = 3 + variant % 2;
            for (int i = 0; i < lobes; i++)
            {
                float yaw = 360f / lobes * i + random.Range(-20f, 20f);
                float wide = random.Range(0.62f, 0.74f), tall = height * (i == 0 ? 1f : random.Range(0.66f, 0.86f));
                Vec3 at = Around(yaw, random.Range(0.56f, 0.70f), 0f);
                b.Paint(GreenPart, Green);
                b.Push().Translate(at.X, 0f, at.Z).RotateY(random.Range(0f, 72f));
                b.Tube(new Vec3(0f, -Foot, 0f), new Vec3(0f, tall * 0.6f, 0f), wide * 1.1f, wide * 0.86f, 5, false, false);
                b.Tube(new Vec3(0f, tall * 0.6f, 0f), new Vec3(0f, tall, 0f), wide * 0.86f, 0f, 5, false, false);
                if (i % 2 != 0)
                {
                    b.Paint(GroundScatter.SnowPart, Snow, 0.3f)
                        .Tube(new Vec3(0f, tall * 0.66f, 0f), new Vec3(0f, tall * 1.14f, 0f), wide * 0.80f, 0f, 5, false, false);
                }
                b.Pop();
            }
        }

        // Purple cushions with a spike of flowers still standing on each
        private static void HeatherMat(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            b.Paint(HeatherPart, Heather);
            int tufts = 4 + variant % 2;
            for (int i = 0; i < tufts; i++)
            {
                float yaw = 360f / tufts * i + random.Range(-22f, 22f);
                float wide = random.Range(0.34f, 0.44f), tall = height * random.Range(0.60f, 0.72f);
                Vec3 at = Around(yaw, i == 0 ? 0.10f : random.Range(0.44f, 0.54f), 0f);
                b.Tube(at + new Vec3(0f, -Foot, 0f), at + new Vec3(0f, tall, 0f), wide * 1.3f, 0f, 5, false, false);
                Vec3 spike = at + new Vec3(0f, tall * 0.4f, 0f);
                b.Tube(spike, spike + Heading(yaw + 40f, 14f) * (height * 0.74f), 0.075f, 0f, 3, false, false);
            }
        }

        // A bush asleep under the snow, its twigs poking out. The last one has a face
        private static void SnowShrub(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            float wide = 0.56f + 0.03f * variant;
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
            Dome(b, Vec3.Zero, wide, 1.10f, 0.78f, height * 0.44f, height * 0.90f, 6, 30f);

            b.Paint(BarkPart, Bark);
            bool face = variant == PlantLayout.Variants - 1;
            int twigs = face ? 5 : 9;
            for (int i = 0; i < twigs; i++)
            {
                // The face's twigs are its hair, all on top
                bool low = i % 2 == 0;
                float yaw = 360f / twigs * i + random.Range(-15f, 15f);
                float up = height * (face ? 0.78f : low ? 0.36f : 0.68f);
                Vec3 from = Around(yaw, wide * (face ? 0.24f : low ? 0.90f : 0.60f), up);
                float lean = face ? random.Range(14f, 38f) : low ? random.Range(52f, 70f) : random.Range(16f, 38f);
                float most = height - up;
                b.Tube(from, from + Heading(yaw, lean) * (face ? height * 0.21f : low ? random.Range(0.32f, 0.42f) : most * 0.98f), 0.048f, 0f, 3, false, false);
            }
            if (!face) return;

            for (int side = -1; side <= 1; side += 2)
            {
                Spindle(b, Around(side * 23f, wide * 0.90f, height * 0.62f), Vec3.Up, 0.21f, 0.082f, 4);
            }
            b.Paint(RedPart, Red);
            Spindle(b, Around(0f, wide * 0.98f, height * 0.46f), new Vec3(0f, 0f, 1f), 0.30f, 0.100f, 5);
        }

        // Thin white stems with dark rings under a haze of brown twigs
        private static void Birch(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            for (int i = 0; i < 3; i++)
            {
                float yaw = 120f * i + random.Range(-25f, 25f), tall = height * (i == 0 ? 1f : random.Range(0.70f, 0.86f));
                Vec3 foot = Around(yaw, 0.16f, -Foot);
                Vec3 top = foot + Heading(yaw, i == 0 ? 3f : random.Range(6f, 12f)) * (tall + Foot * 0.9f);
                Vec3 fork = Vec3.Lerp(foot, top, 0.58f);
                b.Paint(GroundScatter.SnowPart, Snow, 0.3f).Tube(foot, fork, 0.060f, 0.042f, 3, false, false);
                b.Paint(BarkPart, Bark).Tube(fork, top, 0.042f, 0f, 3, false, false);
                for (int k = i == 0 ? 0 : 1; k < 2; k++)
                {
                    Vec3 ring = Vec3.Lerp(foot, fork, 0.44f + 0.28f * k);
                    b.Tube(ring, ring + (fork - foot) * 0.07f, 0.068f, 0.064f, 3, false, false);
                }
                for (int k = 0; k < 3; k++)
                {
                    Vec3 from = Vec3.Lerp(fork, top, 0.05f + 0.24f * k);
                    b.Tube(from, from + Heading(yaw + 130f * k + 40f * variant, 36f) * (tall * (0.20f - 0.035f * k)), 0.026f, 0f, 3, false, false);
                }
            }
        }

        // A bent trunk with flat pads of needles all blown to one side (+X), snow on the upper two
        private static void DwarfPine(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            var foot = new Vec3(0f, -Foot, 0f);
            var knee = new Vec3(-0.10f, height * 0.40f, 0.04f);
            var top = new Vec3(0.22f, height * 0.80f, 0f);
            b.Paint(BarkPart, Bark);
            b.Tube(foot, knee, 0.11f, 0.085f, 5, false, false);
            b.Tube(knee, top, 0.085f, 0.04f, 4, false, false);

            int pads = 3 + (variant > 0 ? 1 : 0);
            for (int i = 0; i < pads; i++)
            {
                bool crown = i == 0;
                float up = crown ? 0.80f : 0.34f + 0.17f * (i - 1);
                float yaw = crown ? 90f : 90f + (i % 2 == 0 ? 58f : -52f) + random.Range(-12f, 12f);
                float wide = crown ? 0.52f : random.Range(0.42f, 0.50f);
                Vec3 at = Around(yaw, crown ? 0.24f : 0.44f, height * up);
                float thick = crown ? height * 0.16f : height * 0.13f;
                b.Paint(GreenPart, Green);
                Pad(b, at, wide, thick, 6);
                if (i > 1) continue;
                b.Paint(GroundScatter.SnowPart, Snow, 0.3f)
                    .Tube(at + new Vec3(0f, thick * 0.52f, 0f), at + new Vec3(0f, thick * 1.2f, 0f), wide * 0.68f, 0f, 5, false, false);
            }
        }

        // Rust-brown and yellow fronds arching out of one crown, long and short in turn
        private static void Fern(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            int fronds = 7 + variant % 2;
            for (int i = 0; i < fronds; i++)
            {
                bool small = i % 3 == 2;
                float yaw = 360f / fronds * i + random.Range(-16f, 16f), size = small ? random.Range(0.62f, 0.74f) : random.Range(0.88f, 1f);
                Vec3 foot = Around(yaw, 0.02f, -Foot * 0.5f);
                Vec3 arch = Around(yaw, (small ? 0.26f : 0.34f) * size, height * (small ? 1.28f : 0.96f) * size);
                Vec3 tip = Around(yaw, 0.80f * size, height * (small ? 1.05f : 0.60f) * size);
                b.Paint(small ? StrawPart : BarkPart, small ? Straw : Bark);
                Leaf(b, foot, arch, tip, 0.155f * size);
            }
        }

        // Fat brown heads on straight stalks, straw blades between them
        private static void Cattails(ModelBuilder b, ref ArtRandom random, float height, int variant)
        {
            int stalks = 2 + variant % 2;
            for (int i = 0; i < stalks; i++)
            {
                float yaw = 360f / stalks * i + random.Range(-30f, 30f);
                Vec3 foot = Around(yaw, 0.08f, -Foot), up = Heading(yaw, random.Range(2f, 9f));
                float tall = height * (i == 0 ? 0.99f : random.Range(0.76f, 0.88f));
                Vec3 head = foot + up * (Foot + tall - 0.42f), top = head + up * 0.32f;
                b.Paint(StrawPart, Straw).Tube(foot, top, 0.042f, 0f, 3, false, false);
                b.Tube(top, top + up * 0.10f, 0.028f, 0f, 3, false, false);
                b.Paint(BarkPart, Bark).Tube(head, top, 0.088f, 0.080f, 4, false, true);
            }
            const int blades = 5;
            for (int i = 0; i < blades; i++)
            {
                float yaw = 36f + 72f * i + random.Range(-20f, 20f);
                Vec3 foot = Around(yaw, 0.05f, -Foot);
                b.Paint(StrawPart, Straw).Tube(foot, foot + Heading(yaw, random.Range(8f, 24f)) * (height * random.Range(0.55f, 0.82f)), 0.062f, 0f, 3, false, false);
            }
        }

        #endregion

        #region Shapes

        // A direction yaw degrees round from +Z, tipped fromVertical degrees off straight up
        private static Vec3 Heading(float yaw, float fromVertical)
        {
            float y = yaw * (MathF.PI / 180f), v = fromVertical * (MathF.PI / 180f);
            return new Vec3(MathF.Sin(v) * MathF.Sin(y), MathF.Cos(v), MathF.Sin(v) * MathF.Cos(y));
        }

        // The point r out from the middle, yaw degrees round from +Z, at height y
        private static Vec3 Around(float yaw, float r, float y)
        {
            float a = yaw * (MathF.PI / 180f);
            return new Vec3(MathF.Sin(a) * r, y, MathF.Cos(a) * r);
        }

        // The snow gathered round a plant's foot
        private static void Drift(ModelBuilder b, float radius, float height, int sides)
        {
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f)
                .Tube(new Vec3(0f, -Foot, 0f), new Vec3(0f, height, 0f), radius * (1f + Foot / height), 0f, sides, false, false);
        }

        // Two points with a waist between them: a berry, a bud, a seed head
        private static void Spindle(ModelBuilder b, Vec3 middle, Vec3 along, float length, float radius, int sides)
        {
            Vec3 half = along.Normalized() * (length * 0.5f);
            b.Tube(middle - half, middle, 0f, radius, sides, false, false);
            b.Tube(middle, middle + half, radius, 0f, sides, false, false);
        }

        // A round cushion on the snow: a foot, a waist (at waistUp, waist times as wide) and a crown to a blunt top
        private static void Dome(ModelBuilder b, Vec3 at, float radius, float waist, float shoulder, float waistUp, float height, int sides, float turn)
        {
            b.Push();
            b.Translate(at.X, at.Y, at.Z);
            b.RotateY(turn);
            float up = waistUp + (height - waistUp) * 0.62f;
            b.Tube(new Vec3(0f, -Foot, 0f), new Vec3(0f, waistUp, 0f), radius, radius * waist, sides, false, false);
            b.Tube(new Vec3(0f, waistUp, 0f), new Vec3(0f, up, 0f), radius * waist, radius * shoulder, sides, false, false);
            b.Tube(new Vec3(0f, up, 0f), new Vec3(0f, height, 0f), radius * shoulder, 0f, sides, false, false);
            b.Pop();
        }

        // A flat pad of needles in the air: a cone over a flatter one
        private static void Pad(ModelBuilder b, Vec3 at, float radius, float thick, int sides)
        {
            b.Tube(at, at + new Vec3(0f, thick, 0f), radius, 0f, sides, false, false);
            b.Tube(at - new Vec3(0f, thick * 0.4f, 0f), at, 0f, radius, sides, false, false);
        }

        // A leaf folded along its spine, seen from both sides: narrow at the foot, widest at its arch, a point at the tip
        private static void Leaf(ModelBuilder b, Vec3 foot, Vec3 arch, Vec3 tip, float half)
        {
            Vec3 across = Vec3.Cross(Vec3.Up, new Vec3(tip.X - foot.X, 0f, tip.Z - foot.Z)).Normalized() * half;
            Vec3 left = arch - across - new Vec3(0f, half * 0.7f, 0f), right = arch + across - new Vec3(0f, half * 0.7f, 0f);
            Vec3 outward = Vec3.Up + new Vec3(foot.X - tip.X, 0f, foot.Z - tip.Z) * 0.01f;
            b.Triangle(foot, left, arch, Side(foot, left, arch, true));
            b.Triangle(foot, arch, right, Side(foot, arch, right, true));
            b.Triangle(arch, left, tip, outward);
            b.Triangle(arch, right, tip, outward);
            b.Triangle(foot, left, right, Side(foot, left, right, false));
            b.Triangle(left, right, tip, new Vec3(0f, -1f, 0f));
        }

        // Which way a triangle of the rising half of a leaf faces: up and back over the plant, or out and down
        private static Vec3 Side(Vec3 a, Vec3 b, Vec3 c, bool top)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            return normal.Y >= 0f == top ? normal : normal * -1f;
        }

        #endregion
    }
}
