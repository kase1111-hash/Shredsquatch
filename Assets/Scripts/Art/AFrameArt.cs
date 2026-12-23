using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The A-frame cabins (AFrameLayout): a steep roof deep in snow that comes down to the ground on both sides, a gable all of
    /// lit glass behind dark bars, a bright door, a deck with a rail, a wood pile, a bench and a pair of skis, strings of small lights
    /// along the gable, and a stovepipe that smokes (ChimneySmoke). In the cabin's own space the floor is y = 0, the ridge runs
    /// along z and the glass looks to +z (AFrameCabin).
    /// </summary>
    public static class AFrameArt
    {
        public const string WoodPart = "AFrameWood", TrimPart = "AFrameTrim", DoorPart = "AFrameDoor";

        /// <summary>The floor lies this far over the highest snow under the hall and the deck (m).</summary>
        public const double FloorLift = 0.12;

        /// <summary>The walls go this far under the floor, past the lowest snow there may be (AFrameLayout.MostFall).</summary>
        public const float PlinthDeep = 6.5f;

        /// <summary>The roof climbs this much a metre in: a rider who comes down on it slides off, and it is still a roof to WallRules, not a wall.</summary>
        public const float Slope = 1.6f;

        /// <summary>Where the snow on the roof meets the sides (m over the floor), and how high the sides are to hit.</summary>
        public const float Eave = 0.45f, SkirtTop = 1.1f;

        /// <summary>How deep the snow on the roof is (m), measured upright, and how far the roof stands out over the glass and at the back.</summary>
        public const float RoofSnow = 0.55f, FrontOver = 0.8f, BackOver = 0.35f;

        /// <summary>The snow banked against the sides stands out this far from them to be hit (m).</summary>
        public const float SideOut = 0.3f;

        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f), Trim = new ArtColor(0.23f, 0.15f, 0.11f);
        private static readonly ArtColor[] Woods = { new ArtColor(0.74f, 0.48f, 0.25f), new ArtColor(0.52f, 0.43f, 0.36f) };

        /// <summary>Red, teal, mustard, green and plum.</summary>
        public static readonly ArtColor[] Doors =
        {
            new ArtColor(0.82f, 0.16f, 0.14f), new ArtColor(0.08f, 0.56f, 0.58f), new ArtColor(0.93f, 0.66f, 0.14f), new ArtColor(0.20f, 0.52f, 0.26f), new ArtColor(0.52f, 0.22f, 0.50f)
        };

        // By size, by the side its deck's things are on, and light or not
        private static readonly ArtModel[] Shapes = new ArtModel[AFrameCabin.Sizes * 4];

        /// <summary>A chunk's cabins, in the chunk's space.</summary>
        public sealed class Built
        {
            public ArtModel Model;

            /// <summary>Loose triangles, three points each: what a rider runs into, and the roofs and decks that are ridden.</summary>
            public readonly List<Vec3> Walls = new List<Vec3>(), Roofs = new List<Vec3>();

            /// <summary>The top of every stovepipe.</summary>
            public readonly List<Vec3> Chimneys = new List<Vec3>();
        }

        /// <summary>Half the hall's width to the outside of its sides, and how high the roof's snow is over the floor along the ridge (m).</summary>
        public static float RidgeY(float halfWidth) => Eave + Slope * halfWidth;

        /// <summary>
        /// Merges a chunk's cabins. ground is the drawn snow's height at a course (x, z), in the chunk's space; originX and originZ
        /// are the course place of that space's origin. light: fewer small things and one colour of light, for phones.
        /// </summary>
        public static Built Build(List<AFrameCabin> cabins, double originX, double originZ, Func<double, double, double> ground, bool light)
        {
            if (ground == null) throw new ArgumentNullException(nameof(ground));
            var built = new Built { Model = new ArtModel { Name = "AFrames" } };
            for (int i = 0; cabins != null && i < cabins.Count; i++)
            {
                AFrameCabin at = cabins[i];
                int side = SideOf(in at);
                var place = new Place(in at, originX, originZ, FloorOver(in at, ground), ground);
                Merge(built.Model, Shape(at.Size, side, light), in place, at.Door, at.Wood);
                AddBanks(built.Model, in at, in place, light);
                AddSolids(built, in at, in place);
                built.Chimneys.Add(place.Of(Chimney(at.Size, side)));
            }
            return built;
        }

        /// <summary>The side (+1 or -1 across) a cabin has its stovepipe and its wood pile on.</summary>
        public static int SideOf(in AFrameCabin cabin) => (cabin.Id & 1) == 0 ? 1 : -1;

        /// <summary>The height of a cabin's floor: over the highest snow under its hall and deck.</summary>
        public static double FloorOver(in AFrameCabin cabin, Func<double, double, double> ground)
        {
            double high = double.MinValue, half = 0.5 * cabin.Width, back = -0.5 * cabin.Length, front = 0.5 * cabin.Length + cabin.Deck;
            for (int i = 0; i <= 4; i++)
            {
                for (int k = -1; k <= 1; k++)
                {
                    cabin.At(k * half, back + (front - back) * i / 4, out double x, out double z);
                    high = Math.Max(high, ground(x, z));
                }
            }
            return high + FloorLift;
        }

        // A cabin's place in the chunk's space
        private readonly struct Place
        {
            private readonly float _x, _y, _z, _cos, _sin;
            private readonly AFrameCabin _cabin;
            private readonly Func<double, double, double> _ground;

            public Place(in AFrameCabin cabin, double originX, double originZ, double floor, Func<double, double, double> ground)
            {
                _cabin = cabin;
                _ground = ground;
                _x = (float)(cabin.X - originX);
                _y = (float)floor;
                _z = (float)(cabin.Z - originZ);
                _cos = (float)Math.Cos(cabin.Yaw);
                _sin = (float)Math.Sin(cabin.Yaw);
            }

            public Vec3 Way(Vec3 v) => new Vec3(_cos * v.X + _sin * v.Z, v.Y, _cos * v.Z - _sin * v.X);
            public Vec3 Of(Vec3 v) => new Vec3(_x, _y, _z) + Way(v);

            /// <summary>The snow at a place beside the cabin, over its floor.</summary>
            public float Snow(float across, float along)
            {
                _cabin.At(across, along, out double x, out double z);
                return (float)_ground(x, z) - _y;
            }
        }

        #region The shape

        private static Vec3 Chimney(int size, int side)
        {
            var c = new AFrameCabin { Size = size };
            float half = 0.5f * (float)c.Width;
            return new Vec3(side * 0.42f * half, RidgeY(half) + 0.75f, -0.18f * (float)c.Length);
        }

        /// <summary>A cabin, floor at y = 0. side: where its stovepipe and wood pile are (+1 or -1 across).</summary>
        public static ArtModel Shape(int size, int side, bool light)
        {
            int index = size * 4 + (side > 0 ? 2 : 0) + (light ? 1 : 0);
            if (Shapes[index] != null) return Shapes[index];

            var c = new AFrameCabin { Size = size };
            float half = 0.5f * (float)c.Width, front = 0.5f * (float)c.Length, deck = (float)c.Deck, top = RidgeY(half) - RoofSnow - 0.04f, wall = top / Slope;
            var b = new ModelBuilder("AFrame" + index);

            // The hall: a wooden gable at each end down into the snow, and the boards under the roof
            b.Paint(WoodPart, Woods[0], 0.1f).Texture(ArtTexture.Wood);
            for (int end = -1; end <= 1; end += 2)
            {
                float z = end * front;
                var way = new Vec3(0f, 0f, end);
                b.Triangle(new Vec3(-wall, 0f, z), new Vec3(wall, 0f, z), new Vec3(0f, top, z), way);
                Quad(b, new Vec3(-half, 0f, z), new Vec3(half, 0f, z), new Vec3(half, -PlinthDeep, z), new Vec3(-half, -PlinthDeep, z), way);
            }
            b.Push().Translate(0f, -0.10f, front + 0.5f * deck).Box(2f * half, 0.2f, deck).Pop();

            b.Paint(TrimPart, Trim, 0.15f).Texture(ArtTexture.Wood);
            Quad(b, new Vec3(-half, -0.2f, front + deck - 0.1f), new Vec3(half, -0.2f, front + deck - 0.1f), new Vec3(half, -PlinthDeep, front + deck - 0.1f), new Vec3(-half, -PlinthDeep, front + deck - 0.1f), new Vec3(0f, 0f, 1f));
            for (int e = -1; e <= 1; e += 2)
            {
                // The sides, from the eave down, and the deck's below them
                Quad(b, new Vec3(e * half, Eave, -front), new Vec3(e * half, Eave, front), new Vec3(e * half, -PlinthDeep, front), new Vec3(e * half, -PlinthDeep, -front), new Vec3(e, 0f, 0f));
                Quad(b, new Vec3(e * (half - 0.05f), -0.2f, front), new Vec3(e * (half - 0.05f), -0.2f, front + deck), new Vec3(e * (half - 0.05f), -PlinthDeep, front + deck), new Vec3(e * (half - 0.05f), -PlinthDeep, front), new Vec3(e, 0f, 0f));
                Roof(b, e, half, front);
            }
            Front(b, half, front, top, wall, light);
            Back(b, front, top);
            Deck(b, half, front, deck, side, size, light);

            // The stovepipe, with a hat
            Vec3 pipe = Chimney(size, side);
            b.Paint(TrimPart, Trim, 0.15f);
            b.Plain(true).Tube(pipe + new Vec3(0f, -2.2f - 0.4f * half, 0f), pipe + new Vec3(0f, -0.25f, 0f), 0.17f, 0.17f, light ? 5 : 7, false, false);
            b.Tube(pipe + new Vec3(0f, -0.25f, 0f), pipe + new Vec3(0f, -0.02f, 0f), 0.30f, 0.05f, light ? 5 : 7).Plain(false);
            Lights(b, half, front, light);
            return Shapes[index] = b.Build();
        }

        // One slope: the boards, seen from under the overhang, the board along the gable's edge, and the snow
        private static void Roof(ModelBuilder b, int e, float half, float front)
        {
            float ridge = RidgeY(half), from = -front - BackOver, to = front + FrontOver;
            Vec3 At(float x, float drop, float z) => new Vec3(e * x, ridge - Slope * x - drop, z);
            var up = new Vec3(e * Slope, 1f, 0f);

            b.Paint(TrimPart, Trim, 0.15f).Texture(ArtTexture.Wood);
            float under = RoofSnow + 0.05f, board = RoofSnow + 0.42f, foot = half + 0.05f;
            Quad(b, At(0f, under, front), At(foot, under, front), At(foot, under, to), At(0f, under, to), up * -1f);
            Quad(b, At(0f, RoofSnow - 0.1f, to), At(foot, RoofSnow - 0.1f, to), At(foot, board, to), At(0f, board, to), new Vec3(0f, 0f, 1f));
            Quad(b, At(0f, RoofSnow - 0.1f, from), At(foot, RoofSnow - 0.1f, from), At(foot, board, from), At(0f, board, from), new Vec3(0f, 0f, -1f));

            // The snow: thick, rounded over the ridge, a soft lip at both ends
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
            float lip = 0.12f, crown = 0.34f, flat = 0.42f;
            Vec3 a0 = At(0f, 0.18f, from + lip), a1 = At(crown, 0.02f, from + lip), a2 = At(half, 0f, from + lip), c0 = At(0f, 0.18f, to - lip), c1 = At(crown, 0.02f, to - lip), c2 = At(half, 0f, to - lip);
            Quad(b, a0, a1, c1, c0, up + new Vec3(0f, 2f, 0f));
            Quad(b, a1, a2, c2, c1, up);
            Vec3 e0 = At(0f, flat, to + 0.06f), e2 = At(half, flat, to + 0.06f), f0 = At(0f, flat, from - 0.06f), f2 = At(half, flat, from - 0.06f);
            Quad(b, c0, c2, e2, e0, new Vec3(e * 0.4f, 0.4f, 1f));
            Quad(b, a0, a2, f2, f0, new Vec3(e * 0.4f, 0.4f, -1f));
            Quad(b, a2, c2, e2, f2, new Vec3(e, 0f, 0f));
        }

        // The gable of glass: lit panes in dark bars, and the door in the middle
        private static void Front(ModelBuilder b, float half, float front, float top, float wall, bool light)
        {
            const float DoorHalf = 0.55f, DoorTop = 2.05f;
            float z = front + 0.03f, slope = top / wall, sill = 0.35f, rail = DoorTop + 0.28f;
            float Edge(float y) => (top - y) / slope - 0.28f;       // how far across the glass goes, that high

            b.Paint(LodgeArt.WindowPart, LodgeArt.WindowColor, LodgeArt.WindowGlow);
            var ahead = new Vec3(0f, 0f, 1f);
            for (int e = -1; e <= 1; e += 2)
            {
                Quad(b, new Vec3(e * (DoorHalf + 0.12f), sill, z), new Vec3(e * Edge(sill), sill, z), new Vec3(e * Edge(DoorTop), DoorTop, z), new Vec3(e * (DoorHalf + 0.12f), DoorTop, z), ahead);
            }
            Quad(b, new Vec3(-Edge(rail), rail, z), new Vec3(Edge(rail), rail, z), new Vec3(0.02f, top - 0.28f * slope, z), new Vec3(-0.02f, top - 0.28f * slope, z), ahead);

            // The bars: one across, and uprights that end at the slope
            b.Paint(TrimPart, Trim, 0.15f).Texture(ArtTexture.Wood);
            b.Push().Translate(0f, 0.5f * (DoorTop + rail), front + 0.05f).Box(2f * Edge(DoorTop) + 0.4f, rail - DoorTop, 0.1f).Pop();
            Bar(b, 0f, rail, top - 0.4f, front, 0.12f);
            for (int e = -1; e <= 1; e += 2)
            {
                Bar(b, e * (DoorHalf + 0.06f), 0f, DoorTop, front, 0.13f);
                float middle = 0.5f * (DoorHalf + Edge(DoorTop));
                if (middle > DoorHalf + 0.5f) Bar(b, e * middle, sill, DoorTop, front, 0.09f);
                float upper = 0.5f * Edge(rail);
                if (!light && upper > 0.5f) Bar(b, e * upper, rail, top - slope * (upper + 0.35f), front, 0.09f);
            }

            // The door, with a small lit pane of its own and a round knob
            b.Paint(DoorPart, Doors[0], 0.35f);
            b.Push().Translate(0f, 0.5f * DoorTop, front + 0.05f).Box(2f * DoorHalf, DoorTop, 0.1f).Pop();
            b.Paint(LodgeArt.WindowPart, LodgeArt.WindowColor, LodgeArt.WindowGlow);
            b.Tube(new Vec3(0f, 1.45f, front + 0.09f), new Vec3(0f, 1.45f, front + 0.13f), 0.24f, 0.24f, light ? 6 : 8, false);
            if (!light) b.Push().Translate(0.38f, 1f, front + 0.14f).Box(0.09f, 0.09f, 0.08f).Pop();
        }

        private static void Bar(ModelBuilder b, float x, float from, float to, float front, float wide)
        {
            if (to - from > 0.15f) b.Push().Translate(x, 0.5f * (from + to), front + 0.05f).Box(wide, to - from, 0.1f).Pop();
        }

        // The back gable: one round window
        private static void Back(ModelBuilder b, float front, float top)
        {
            float y = 0.42f * top, r = 0.13f * top;
            b.Paint(TrimPart, Trim, 0.15f).Texture(ArtTexture.Wood);
            b.Tube(new Vec3(0f, y, -front), new Vec3(0f, y, -front - 0.06f), r + 0.13f, r + 0.13f, 8, false);
            b.Push().Translate(0f, y, -front - 0.10f).Box(0.08f, 2f * r, 0.05f).Pop();
            b.Push().Translate(0f, y, -front - 0.10f).Box(2f * r, 0.08f, 0.05f).Pop();
            b.Paint(LodgeArt.WindowPart, LodgeArt.WindowColor, LodgeArt.WindowGlow);
            b.Tube(new Vec3(0f, y, -front - 0.05f), new Vec3(0f, y, -front - 0.09f), r, r, 8, false);
        }

        // The rail with its snow, the wood pile, the bench and the skis
        private static void Deck(ModelBuilder b, float half, float front, float deck, int side, int size, bool light)
        {
            float end = front + deck, gap = 0.85f, out1 = half - 0.1f;
            for (int e = -1; e <= 1; e += 2)
            {
                b.Paint(WoodPart, Woods[0], 0.1f).Texture(ArtTexture.Wood);
                b.Push().Translate(e * out1, 0.85f, front + 0.5f * deck + 0.1f).Box(0.09f, 0.1f, deck - 0.2f).Pop();
                b.Push().Translate(e * 0.5f * (gap + out1), 0.85f, end - 0.08f).Box(out1 - gap, 0.1f, 0.09f).Pop();
                int posts = light ? 2 : 3;
                for (int k = 0; k < posts; k++)
                {
                    float x = gap + (out1 - gap) * k / (posts - 1);
                    b.Push().Translate(e * x, 0.42f, end - 0.08f).Box(0.1f, 0.84f, 0.1f).Pop();
                }

                b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
                b.Push().Translate(e * 0.5f * (gap + out1), 0.9f, end - 0.08f).TaperedBox(out1 - gap + 0.06f, 0.16f, 0.1f, out1 - gap - 0.1f, 0.06f).Pop();
                if (!light) b.Push().Translate(e * out1, 0.9f, front + 0.5f * deck + 0.1f).TaperedBox(0.16f, deck - 0.2f, 0.1f, 0.06f, deck - 0.4f).Pop();
            }

            // Split logs beside the door, with pale ends toward the rider and snow on top
            float pile = side * (half - 1.05f), radius = 0.13f;
            int rows = light ? 2 : 3;
            for (int row = 0; row < rows; row++)
            {
                int count = (light ? 3 : 5) - row;
                for (int k = 0; k < count; k++)
                {
                    float x = pile + (k - 0.5f * (count - 1)) * 2.05f * radius, y = radius + row * 1.75f * radius;
                    b.Paint(TrimPart, Trim, 0.15f);
                    b.Tube(new Vec3(x, y, front + 0.35f), new Vec3(x, y, front + 0.95f), radius, radius, 5, false, false);
                    b.Paint(WoodPart, Woods[0], 0.1f).Plain(true);
                    b.Tube(new Vec3(x, y, front + 0.94f), new Vec3(x, y, front + 0.951f), radius * 0.86f, radius * 0.86f, 5, false).Plain(false);
                }
            }
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
            b.Push().Translate(pile, (rows * 1.75f + 0.1f) * radius, front + 0.65f).TaperedBox(light ? 0.5f : 0.85f, 0.66f, 0.12f, light ? 0.3f : 0.5f, 0.4f).Pop();

            // The other side of the door: a bench, and on the larger decks a pair of skis stuck in the snow
            float seat = -side * (half - 1.15f);
            b.Paint(WoodPart, Woods[0], 0.1f).Texture(ArtTexture.Wood);
            b.Push().Translate(seat, 0.42f, front + 0.55f).Box(1.1f, 0.08f, 0.38f).Pop();
            for (int e = -1; e <= 1; e += 2) b.Push().Translate(seat + e * 0.42f, 0.19f, front + 0.55f).Box(0.09f, 0.38f, 0.32f).Pop();
            if (size == 0 && light) return;
            b.Paint(DoorPart, Doors[0], 0.35f);
            for (int e = -1; e <= 1; e += 2)
            {
                b.Push().Translate(-side * (out1 - 0.32f) + e * 0.09f, 0.95f, end - 0.28f).RotateZ(e * 3f).Box(0.09f, 1.9f, 0.03f).Pop();
                b.Push().Translate(-side * (out1 - 0.32f) + e * 0.04f, 1.95f, end - 0.24f).RotateX(35f).Box(0.09f, 0.22f, 0.03f).Pop();
            }
        }

        // Small bulbs down both edges of the gable: warm ones, and red and green between them
        private static void Lights(ModelBuilder b, float half, float front, bool light)
        {
            float ridge = RidgeY(half), z = front + FrontOver + 0.05f, step = light ? 1.5f : 0.75f, size = light ? 0.12f : 0.10f;
            int count = (int)((half - 0.4f) * 1.887f / step);
            for (int e = -1; e <= 1; e += 2)
            {
                for (int k = e < 0 ? 1 : 0; k <= count; k++)
                {
                    float x = k * step / 1.887f, y = ridge - Slope * x - RoofSnow - 0.50f - (k % 2 == 0 ? 0f : 0.05f);
                    int colour = light ? 0 : (k + (e > 0 ? 0 : 2)) % 4;
                    if (colour == 1) b.Paint(RunLiningArt.BulbRedPart, RunLiningArt.BulbRed, RunLiningArt.BulbRed, RunLiningArt.Glass);
                    else if (colour == 3) b.Paint(RunLiningArt.BulbGreenPart, RunLiningArt.BulbGreen, RunLiningArt.BulbGreen, RunLiningArt.Glass);
                    else b.Paint(LodgeArt.WindowPart, LodgeArt.WindowColor, LodgeArt.WindowGlow);
                    b.Tube(new Vec3(e * x, y + size, z), new Vec3(e * x, y, z), 0f, size, 4, false, false);
                    b.Tube(new Vec3(e * x, y, z), new Vec3(e * x, y - size, z), size, 0f, 4, false, false);
                }
            }
        }

        private static void Quad(ModelBuilder b, Vec3 p, Vec3 q, Vec3 r, Vec3 s, Vec3 outward)
        {
            b.Triangle(p, q, r, outward);
            b.Triangle(p, r, s, outward);
        }

        #endregion

        // The shape's copy at its place, its door and its wood in the cabin's colours
        private static void Merge(ArtModel into, ArtModel shape, in Place place, int door, int wood)
        {
            for (int p = 0; p < shape.Parts.Count; p++)
            {
                ArtPart from = shape.Parts[p];
                if (from.Vertices.Count == 0) continue;
                string name = from.Name == DoorPart ? DoorPart + door : from.Name == WoodPart ? WoodPart + wood : from.Name;
                ArtPart to = null;
                for (int i = 0; i < into.Parts.Count && to == null; i++) if (into.Parts[i].Name == name) to = into.Parts[i];
                if (to == null)
                {
                    to = from.CopyFinish();
                    to.Name = name;
                    if (from.Name == DoorPart) to.Color = Doors[door];
                    else if (from.Name == WoodPart) to.Color = Woods[wood];
                    into.Parts.Add(to);
                }
                to.CarryUvs(from, 0, from.Vertices.Count);
                for (int i = 0; i < from.Vertices.Count; i++)
                {
                    to.Vertices.Add(place.Of(from.Vertices[i]));
                    to.Normals.Add(place.Way(from.Normals[i]));
                }
            }
        }

        // The snow that has slid off the roof and lies along both sides, and the ramp of snow up to the deck. It follows the ground
        private static void AddBanks(ArtModel into, in AFrameCabin c, in Place place, bool light)
        {
            var b = new ModelBuilder("Banks");
            b.Paint(GroundScatter.SnowPart, Snow, 0.3f);
            float half = 0.5f * (float)c.Width, front = 0.5f * (float)c.Length, end = front + (float)c.Deck, wide = (float)AFrameCabin.Bank;
            int steps = light ? 2 : 4;
            for (int e = -1; e <= 1; e += 2)
            {
                Vec3 lastIn = default, lastTop = default, lastOut = default;
                for (int k = 0; k <= steps; k++)
                {
                    float z = -front - BackOver + (2f * front + BackOver) * k / steps, x = half + wide;
                    float snow = place.Snow(e * x, z), high = Math.Min(SkirtTop - 0.1f, Math.Max(0.55f, snow + 0.9f));
                    if (k == 0 || k == steps) high = Math.Max(snow + 0.1f, high - 0.55f);
                    var in1 = new Vec3(e * (half - 0.45f), high + 0.25f, z);
                    var top1 = new Vec3(e * (half + 0.12f), high, z);
                    var out1 = new Vec3(e * x, Math.Min(snow, high) - 0.12f, z);
                    if (k > 0)
                    {
                        var up = new Vec3(e, 1f, 0f);
                        Quad(b, lastIn, in1, top1, lastTop, up);
                        Quad(b, lastTop, top1, out1, lastOut, up);
                    }
                    lastIn = in1;
                    lastTop = top1;
                    lastOut = out1;
                }

                // Its lower end is closed
                b.Triangle(new Vec3(e * (half + 0.12f), lastTop.Y, lastTop.Z), lastOut, new Vec3(e * (half - 0.05f), lastOut.Y, lastTop.Z), new Vec3(0f, 0f, 1f));
            }

            RampCorners(in c, in place, out Vec3 p, out Vec3 q, out Vec3 r, out Vec3 s);
            Quad(b, p, q, r, s, new Vec3(0f, 1f, 0.5f));
            Merge(into, b.Build(), in place, 0, 0);
        }

        // Up from the snow before the deck to its edge
        private static void RampCorners(in AFrameCabin c, in Place place, out Vec3 p, out Vec3 q, out Vec3 r, out Vec3 s)
        {
            float half = 0.5f * (float)c.Width, end = 0.5f * (float)c.Length + (float)c.Deck, foot = end + (float)AFrameCabin.Steps;
            p = new Vec3(-half, 0.01f, end - 0.1f);
            q = new Vec3(half, 0.01f, end - 0.1f);
            r = new Vec3(half, Math.Min(-0.02f, place.Snow(half, foot) - 0.12f), foot);
            s = new Vec3(-half, Math.Min(-0.02f, place.Snow(-half, foot) - 0.12f), foot);
        }

        #region Solids

        // Walls: upright sides at the banks and a gable at each end, no higher than the roof over them. Roofs: the two slopes, the deck and its ramp
        private static void AddSolids(Built built, in AFrameCabin c, in Place place)
        {
            float half = 0.5f * (float)c.Width, front = 0.5f * (float)c.Length, end = front + (float)c.Deck, ridge = RidgeY(half), side = half + SideOut, inner = half - (SkirtTop - Eave) / Slope;
            Place at = place;
            void Four(List<Vec3> into, Vec3 p, Vec3 q, Vec3 r, Vec3 s, Vec3 outward)
            {
                Three(into, p, q, r, outward);
                Three(into, p, r, s, outward);
            }
            void Three(List<Vec3> into, Vec3 p, Vec3 q, Vec3 r, Vec3 outward)
            {
                bool turned = Vec3.Dot(Vec3.Cross(q - p, r - p), outward) < 0f;
                into.Add(at.Of(p));
                into.Add(at.Of(turned ? r : q));
                into.Add(at.Of(turned ? q : r));
            }

            for (int e = -1; e <= 1; e += 2)
            {
                float z = e * front, over = e > 0 ? front + FrontOver : -front - BackOver;
                Four(built.Walls, new Vec3(-side, SkirtTop, z), new Vec3(side, SkirtTop, z), new Vec3(side, -PlinthDeep, z), new Vec3(-side, -PlinthDeep, z), new Vec3(0f, 0f, e));
                Three(built.Walls, new Vec3(-inner, SkirtTop, z), new Vec3(inner, SkirtTop, z), new Vec3(0f, ridge, z), new Vec3(0f, 0f, e));
                Four(built.Walls, new Vec3(e * side, SkirtTop, -front), new Vec3(e * side, SkirtTop, front), new Vec3(e * side, -PlinthDeep, front), new Vec3(e * side, -PlinthDeep, -front), new Vec3(e, 0f, 0f));
                Four(built.Walls, new Vec3(e * side, SkirtTop, -front), new Vec3(e * side, SkirtTop, front), new Vec3(e * inner, SkirtTop, front), new Vec3(e * inner, SkirtTop, -front), Vec3.Up);
                Four(built.Roofs, new Vec3(0f, ridge, -front - BackOver), new Vec3(0f, ridge, front + FrontOver), new Vec3(e * inner, SkirtTop, front + FrontOver), new Vec3(e * inner, SkirtTop, -front - BackOver), new Vec3(e * Slope, 1f, 0f));

                // The deck's sides, slanting out to the hall's: a step between the two would catch a rider who slides along them
                Four(built.Walls, new Vec3(e * side, 0f, front), new Vec3(e * half, 0f, end), new Vec3(e * half, -PlinthDeep, end), new Vec3(e * side, -PlinthDeep, front), new Vec3(e, 0f, 0f));
            }
            Four(built.Roofs, new Vec3(-side, 0f, front), new Vec3(side, 0f, front), new Vec3(half, 0f, end), new Vec3(-half, 0f, end), Vec3.Up);
            RampCorners(in c, in place, out Vec3 a, out Vec3 b, out Vec3 d, out Vec3 f);
            Four(built.Roofs, a, b, d, f, new Vec3(0f, 1f, 0.5f));
        }

        #endregion
    }
}
