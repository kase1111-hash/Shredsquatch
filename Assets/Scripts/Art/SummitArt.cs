using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The busy top of the mountain (SummitLayout): a warming hut with a terrace full of tables, the ski patrol's hut and the ski school's,
    /// racks of skis, benches, flags and a finger post, all as one model that follows the snow it stands on; the board on the
    /// lift's top station; and the two who ride on its chairs. Engine-free: TerrainGenerator.Summit and LiftDirector make the objects.
    /// </summary>
    public static class SummitArt
    {
        /// <summary>The most triangles of it all, the most on phones, and the most paints (each is one draw).</summary>
        public const int MostTriangles = 13000, MostTrianglesLight = 7500, MostParts = 9;

        /// <summary>The words on the boards.</summary>
        public const string WarmingWords = "WARMING HUT", PatrolWords = "SKI PATROL", SchoolWords = "SKI SCHOOL", LiftWords = "SUMMIT LIFT", RentalWords = "SKI RENTAL", MapWords = "TRAIL MAP",
            GreenWords = "SNOWBALL ALLEY", BlueWords = "MARMOT MILE", BlackWords = "BIG GRIN";

        public const string WoodPart = "SummitWood", SlatePart = "SummitSlate", RedPart = "SummitRed", BluePart = "SummitBlue", YellowPart = "SummitYellow",
            TealPart = "SummitTeal", WhitePart = "SummitWhite", GlowPart = "SummitGlow";

        /// <summary>A floor lies this far over the highest snow under it, and its walls go this far under the lowest (m).</summary>
        public const float FloorLift = 0.1f, Buried = 0.6f;

        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f), Wood = new ArtColor(0.70f, 0.44f, 0.24f), Slate = new ArtColor(0.23f, 0.25f, 0.30f);
        private static readonly ArtColor Red = new ArtColor(0.80f, 0.17f, 0.15f), Blue = new ArtColor(0.16f, 0.42f, 0.75f), Yellow = new ArtColor(1.00f, 0.76f, 0.20f);
        private static readonly ArtColor Teal = new ArtColor(0.10f, 0.66f, 0.58f), White = new ArtColor(0.96f, 0.96f, 0.93f), Glow = new ArtColor(1.00f, 0.80f, 0.42f);

        /// <summary>A box that is hit, square to the course: its middle and its size (m). Deck: it is stood and ridden on.</summary>
        public struct Block
        {
            public Vec3 Middle, Size;
            public bool Deck;
        }

        /// <summary>All of it, in the space whose origin was asked for.</summary>
        public sealed class Built
        {
            public ArtModel Model;
            public readonly List<Block> Blocks = new List<Block>();
        }

        // Where the space lies on the course and the snow there, while it is being built
        private sealed class Site
        {
            public ModelBuilder B;
            public Built Built;
            public double OriginX, OriginZ;
            public Func<double, double, double> Snow;
            public bool Light;

            /// <summary>The lowest and the highest snow under a rectangle.</summary>
            public void Under(double x, double z, double halfX, double halfZ, out float low, out float high)
            {
                const int steps = 6;
                double least = double.MaxValue, most = double.MinValue;
                for (int i = 0; i <= steps; i++)
                {
                    for (int k = 0; k <= steps; k++)
                    {
                        double y = Snow(x + halfX * (2.0 * i / steps - 1), z + halfZ * (2.0 * k / steps - 1));
                        least = Math.Min(least, y);
                        most = Math.Max(most, y);
                    }
                }
                low = (float)least;
                high = (float)most;
            }

            /// <summary>Until Pop, the space's origin is at a course place, at this height; up the hill is -z.</summary>
            public void At(double x, float y, double z) => B.Push().Translate((float)(x - OriginX), y, (float)(z - OriginZ));

            public void Solid(double x, double z, float halfX, float halfZ, float bottom, float top, bool deck = false)
            {
                Built.Blocks.Add(new Block
                {
                    Middle = new Vec3((float)(x - OriginX), 0.5f * (bottom + top), (float)(z - OriginZ)),
                    Size = new Vec3(2f * halfX, top - bottom, 2f * halfZ),
                    Deck = deck
                });
            }
        }

        /// <summary>
        /// Builds everything in SummitLayout.Places. originX and originZ are the course place of the space's origin; snow is the drawn snow's
        /// height at a course (x, z), in that space. light: fewer small things, for phones. The model's lists are borrowed: ArtModel.Release.
        /// </summary>
        public static Built Build(double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            if (snow == null) throw new ArgumentNullException(nameof(snow));
            var site = new Site { B = new ModelBuilder("Summit", true), Built = new Built(), OriginX = originX, OriginZ = originZ, Snow = snow, Light = light };
            int flags = 0, racks = 0, crowds = 0;
            foreach (SummitPlace place in SummitLayout.Places)
            {
                switch (place.Thing)
                {
                    case SummitThing.WarmingHut: AddWarmingHut(site, in place); break;
                    case SummitThing.Terrace: AddTerrace(site, in place); break;
                    case SummitThing.PatrolHut: AddPatrolHut(site, in place); break;
                    case SummitThing.SchoolHut: AddSchoolHut(site, in place); break;
                    case SummitThing.FingerPost: AddFingerPost(site, in place); break;
                    case SummitThing.SkiRack: AddRack(site, in place, racks++); break;
                    case SummitThing.Bench: AddBench(site, in place); break;
                    case SummitThing.Flag: AddFlag(site, in place, flags++); break;
                    case SummitThing.Sled: AddSled(site, in place); break;
                    case SummitThing.RentalHut: AddRentalHut(site, in place); break;
                    case SummitThing.TrailMap: AddTrailMap(site, in place); break;
                    case SummitThing.Crowd: AddCrowd(site, in place, crowds++); break;
                    case SummitThing.LiftQueue: AddLiftQueue(site, in place); break;
                }
            }
            site.Built.Model = site.B.Build();
            return site.Built;
        }

        #region Paints and boards

        private static ModelBuilder Use(ModelBuilder b, string part)
        {
            switch (part)
            {
                case GroundScatter.SnowPart: return b.Paint(part, Snow);
                case WoodPart: return b.Paint(part, Wood).Texture(ArtTexture.Wood);
                case SlatePart: return b.Paint(part, Slate, 0.25f);
                case RedPart: return b.Paint(part, Red);
                case BluePart: return b.Paint(part, Blue);
                case YellowPart: return b.Paint(part, Yellow, Yellow.Scaled(0.06f));
                case TealPart: return b.Paint(part, Teal, Teal.Scaled(0.06f));
                case WhitePart: return b.Paint(part, White, White.Scaled(0.12f));
                default: return b.Paint(GlowPart, Glow, Glow.Scaled(0.75f));
            }
        }

        private static void Box(ModelBuilder b, float x, float y, float z, float width, float height, float depth)
        {
            b.Push().Translate(x, y, z).Box(width, height, depth).Pop();
        }

        /// <summary>How thick a board with words on it is (m).</summary>
        private const float BoardThick = 0.10f;

        // A dark board with white words, its back on z = 0 and to be read from -z
        private static void AddBoard(ModelBuilder b, string words, float cell, string frame)
        {
            float wide = PropArt.TextWidth(words, cell) + 4f * cell, high = 8f * cell;
            Use(b, frame);
            Box(b, 0f, 0f, -0.35f * BoardThick, wide + 0.14f, high + 0.14f, 0.7f * BoardThick);
            Use(b, SlatePart);
            Box(b, 0f, 0f, -0.5f * BoardThick, wide, high, BoardThick);
            Use(b, WhitePart);
            PropArt.BlockText(b, words, cell, -BoardThick - PropArt.DecalLift);
        }

        #endregion

        #region The huts

        // One hut, its ridge up and down the hill: what it stands on, its walls, gables and roof. On return the space is the hut's own: the floor
        // at y = 0 in the middle of it, up the hill -z. The caller adds the rest and calls Pop
        private static void Hut(Site site, in SummitPlace place, float eave, float ridge, string walls, string trim, float floor, float low)
        {
            ModelBuilder b = site.B;
            float halfX = (float)place.HalfX, halfZ = (float)place.HalfZ, deep = floor - low + Buried;
            const float over = 0.45f, post = 0.2f;
            site.Solid(place.X, place.Z, halfX, halfZ, floor - deep, floor + 0.5f * (eave + ridge));
            site.At(place.X, floor, place.Z);

            // A base of stone down to the snow, wherever that is, and the walls on it
            Use(b, SlatePart);
            b.Push().Translate(0f, 0.5f * (0.12f - deep), 0f).Sleeve(2f * halfX + 0.16f, deep + 0.12f, 2f * halfZ + 0.16f).Pop();
            Use(b, walls);
            b.Push().Translate(0f, 0.5f * eave, 0f).Sleeve(2f * halfX, eave, 2f * halfZ).Pop();
            for (int end = -1; end <= 1; end += 2)
            {
                b.Triangle(new Vec3(-halfX, eave, end * halfZ), new Vec3(halfX, eave, end * halfZ), new Vec3(0f, ridge, end * halfZ), new Vec3(0f, 0f, end));
            }

            // Posts at the corners
            Use(b, trim);
            for (int corner = 0; corner < 4; corner++)
            {
                Box(b, ((corner & 1) == 0 ? -1f : 1f) * halfX, 0.5f * eave, ((corner & 2) == 0 ? -1f : 1f) * halfZ, post, eave - 0.02f, post);
            }

            // Two slabs of snow for a roof, a board under each, and a bargeboard up the gable toward the rider
            float run = halfX + over, fall = (ridge - eave) * run / halfX, slope = MathF.Sqrt(run * run + fall * fall), deck = 2f * (halfZ + over);
            float lean = MathF.Atan2(ridge - eave, halfX) * (180f / MathF.PI);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Push().Translate(0f, ridge, 0f).RotateZ(-side * lean).Translate(side * slope * 0.5f, 0f, 0f);
                Use(b, SlatePart);
                Box(b, 0f, 0.04f, 0f, slope, 0.09f, deck);
                Use(b, trim);
                Box(b, 0f, 0.02f, -0.5f * deck - 0.03f, slope, 0.24f, 0.07f);
                Use(b, GroundScatter.SnowPart);
                b.Push().Translate(0f, 0.08f, 0f).TaperedBox(slope + 0.12f, deck + 0.04f, 0.34f, slope - 0.16f, deck - 0.2f).Pop();
                b.Pop();
            }
        }

        // A lit window in a frame, on the wall at z = 0 and seen from -z
        private static void AddWindow(ModelBuilder b, float x, float y, float width, float height, string frame)
        {
            Use(b, frame);
            Box(b, x, y, -0.02f, width + 0.18f, height + 0.18f, 0.08f);
            Use(b, GlowPart);
            Box(b, x, y, -0.05f, width, height, 0.08f);
            Use(b, frame);
            Box(b, x, y, -0.075f, 0.06f, height, 0.07f);
        }

        // A door with a lit pane and a step, the same way about
        private static void AddDoor(ModelBuilder b, float x, string paint, string frame)
        {
            Use(b, frame);
            Box(b, x, 1.08f, -0.02f, 1.24f, 2.2f, 0.08f);
            Use(b, paint);
            Box(b, x, 1.05f, -0.05f, 1.0f, 2.1f, 0.08f);
            Use(b, GlowPart);
            Box(b, x, 1.55f, -0.085f, 0.5f, 0.5f, 0.05f);
        }

        // To draw on a hut's wall: its middle, to be seen from up the hill, or from the side the belt is on
        private static void OnUphillWall(ModelBuilder b, in SummitPlace place) => b.Push().Translate(0f, 0f, -(float)place.HalfZ);

        private static void OnBeltWall(ModelBuilder b, in SummitPlace place)
        {
            float side = place.X < 0 ? 1f : -1f;
            b.Push().Translate(side * (float)place.HalfX, 0f, 0f).RotateY(-90f * side);
        }

        // The hut and the terrace beside it have one floor, over the snow under both
        private static float WarmFloor(Site site, out float low)
        {
            low = float.MaxValue;
            float top = float.MinValue;
            foreach (SummitPlace place in SummitLayout.Places)
            {
                if (place.Thing != SummitThing.WarmingHut && place.Thing != SummitThing.Terrace) continue;
                site.Under(place.X, place.Z, place.HalfX, place.HalfZ, out float under, out float over);
                low = Math.Min(low, under);
                top = Math.Max(top, over);
            }
            return top + FloorLift;
        }

        private static void AddWarmingHut(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            const float eave = 3.0f, ridge = 5.2f;
            float floor = WarmFloor(site, out float low);
            Hut(site, in place, eave, ridge, WoodPart, RedPart, floor, low);

            // Up the hill: the name, a window, and the window soup is served from, under an awning
            OnUphillWall(b, in place);
            b.Push().Translate(0f, 2.68f, 0f);
            AddBoard(b, WarmingWords, 0.12f, RedPart);
            b.Pop();
            AddWindow(b, -2.2f, 1.35f, 1.3f, 0.9f, RedPart);
            AddWindow(b, 1.9f, 1.4f, 1.9f, 0.85f, WhitePart);
            Use(b, WoodPart);
            Box(b, 1.9f, 0.9f, -0.22f, 2.2f, 0.08f, 0.44f);
            const int stripes = 6;
            for (int i = 0; i < stripes; i++)
            {
                Use(b, (i & 1) == 0 ? RedPart : WhitePart);
                b.Push().Translate(1.9f + (i - 0.5f * (stripes - 1)) * 0.38f, 1.98f, -0.4f).RotateX(-22f).Box(0.38f, 0.05f, 0.85f).Pop();
            }
            b.Pop();

            // To the terrace: the door, the name again, and a window
            OnBeltWall(b, in place);
            AddDoor(b, -1.4f, RedPart, WhitePart);
            AddWindow(b, 1.2f, 1.45f, 1.5f, 0.9f, RedPart);
            b.Push().Translate(0f, 2.62f, 0f);
            AddBoard(b, WarmingWords, 0.075f, RedPart);
            b.Pop();
            b.Pop();

            // The stovepipe
            Use(b, SlatePart);
            b.Tube(new Vec3(-2.2f, 3.6f, 1.2f), new Vec3(-2.2f, 6.0f, 1.2f), 0.16f, 0.16f, site.Light ? 6 : 8, false, true);
            b.Push().Translate(-2.2f, 6.1f, 1.2f).Cone(0.3f, 0.05f, 0.22f, site.Light ? 6 : 8).Pop();
            b.Pop();
        }

        private static void AddPatrolHut(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            site.Under(place.X, place.Z, place.HalfX, place.HalfZ, out float low, out float high);
            Hut(site, in place, 2.8f, 4.6f, RedPart, WhitePart, high + FloorLift, low);

            OnUphillWall(b, in place);
            b.Push().Translate(0f, 2.42f, 0f);
            AddBoard(b, PatrolWords, 0.12f, WhitePart);
            b.Pop();
            AddWindow(b, 0.1f, 1.3f, 1.4f, 0.9f, WhitePart);
            AddWindow(b, 2.2f, 1.3f, 1.0f, 0.9f, WhitePart);

            // Their mark is a snowflake: three bars across one another
            Use(b, WhitePart);
            for (int bar = 0; bar < 3; bar++)
            {
                b.Push().Translate(0f, 3.55f, -0.04f - 0.004f * bar).RotateZ(60f * bar).Box(0.13f, 1.0f, 0.08f).Pop();
            }
            b.Pop();

            OnBeltWall(b, in place);
            AddDoor(b, -1.2f, WhitePart, SlatePart);
            AddWindow(b, 1.4f, 1.4f, 1.3f, 0.9f, WhitePart);
            b.Pop();
            b.Pop();
        }

        private static void AddSchoolHut(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            site.Under(place.X, place.Z, place.HalfX, place.HalfZ, out float low, out float high);
            Hut(site, in place, 2.8f, 4.6f, BluePart, YellowPart, high + FloorLift, low);

            OnUphillWall(b, in place);
            b.Push().Translate(0f, 2.42f, 0f);
            AddBoard(b, SchoolWords, 0.12f, YellowPart);
            b.Pop();
            AddWindow(b, 1.7f, 1.3f, 1.6f, 0.9f, YellowPart);

            // Small skis for small people, in a row against the wall
            int pairs = site.Light ? 3 : 5;
            for (int i = 0; i < pairs; i++)
            {
                Use(b, i % 3 == 0 ? RedPart : i % 3 == 1 ? YellowPart : TealPart);
                for (int k = 0; k < 2; k++)
                {
                    b.Push().Translate(-2.7f + 0.5f * i + 0.13f * k, 0.48f, -0.19f).RotateX(12f).Box(0.09f, 1.05f, 0.04f).Pop();
                }
            }
            b.Pop();

            OnBeltWall(b, in place);
            AddDoor(b, 1.2f, YellowPart, WhitePart);
            AddWindow(b, -1.4f, 1.4f, 1.3f, 0.9f, YellowPart);
            b.Pop();
            b.Pop();
        }

        private static void AddRentalHut(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            site.Under(place.X, place.Z, place.HalfX, place.HalfZ, out float low, out float high);
            Hut(site, in place, 2.8f, 4.6f, TealPart, YellowPart, high + FloorLift, low);

            OnUphillWall(b, in place);
            b.Push().Translate(0f, 2.66f, 0f);          // clear of the door's frame and the window's
            AddBoard(b, RentalWords, 0.10f, YellowPart);
            b.Pop();
            AddDoor(b, -2.1f, YellowPart, WhitePart);
            AddWindow(b, 1.0f, 1.4f, 2.6f, 0.9f, YellowPart);

            // What is lent out, against the wall under the window
            int boards = site.Light ? 3 : 6;
            for (int i = 0; i < boards; i++)
            {
                Use(b, SkiPaints[(i + 1) % SkiPaints.Length] == TealPart ? RedPart : SkiPaints[(i + 1) % SkiPaints.Length]);
                b.Push().Translate(-0.4f + i * (site.Light ? 1.1f : 0.52f), 0.42f, -0.24f).RotateX(12f).Box(0.24f, 1.1f, 0.04f).Pop();
            }
            b.Pop();

            OnBeltWall(b, in place);
            AddWindow(b, 1.4f, 1.4f, 1.3f, 0.9f, YellowPart);
            AddWindow(b, -1.4f, 1.4f, 1.3f, 0.9f, YellowPart);
            b.Pop();
            b.Pop();
        }

        private static void AddSled(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            site.At(place.X, (float)site.Snow(place.X, place.Z), place.Z);
            b.Push().Translate(0f, 0.92f, 0.04f).RotateX(12f);
            Use(b, YellowPart);
            Box(b, 0f, 0f, 0f, 0.56f, 1.9f, 0.09f);
            Use(b, SlatePart);
            for (int side = -1; side <= 1; side += 2) Box(b, side * 0.22f, 0f, -0.08f, 0.05f, 2.0f, 0.08f);
            Use(b, WhitePart);
            Box(b, 0f, 0.3f, -0.06f, 0.56f, 0.12f, 0.04f);
            Box(b, 0f, -0.3f, -0.06f, 0.56f, 0.12f, 0.04f);
            b.Pop();
            b.Pop();
        }

        #endregion

        #region The terrace

        // Tables, course metres off the terrace's middle: the first two under a parasol and with somebody at either end
        private static readonly float[] TableX = { -0.9f, 0.8f, -1.1f }, TableZ = { -0.6f, 1.7f, 2.0f };

        /// <summary>How many sit at the tables: part of the model, they never move.</summary>
        public const int Figures = 4;

        private static void AddTerrace(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            float floor = WarmFloor(site, out float low), halfX = (float)place.HalfX, halfZ = (float)place.HalfZ, deep = floor - low + Buried;
            site.Solid(place.X, place.Z, halfX, halfZ, floor - deep, floor, true);
            site.At(place.X, floor, place.Z);

            // Planks on a base of stone
            Use(b, WoodPart);
            Box(b, 0f, -0.07f, 0f, 2f * halfX, 0.14f, 2f * halfZ);
            Use(b, SlatePart);
            b.Push().Translate(0f, -0.5f * (0.14f + deep), 0f).Sleeve(2f * halfX - 0.1f, deep - 0.14f, 2f * halfZ - 0.1f).Pop();

            // A rail toward the belt and one down the hill; the hut is the third side, and up the hill it is open
            Use(b, WoodPart);
            const float rail = 1.0f, inset = 0.1f;
            float right = halfX - inset, down = halfZ - inset;
            int posts = site.Light ? 3 : 5;
            for (int i = 0; i <= posts; i++)
            {
                float z = -down + 2f * down * i / posts;
                Box(b, right, 0.5f * rail, z, 0.1f, rail, 0.1f);
            }
            for (int i = 0; i < 3; i++) Box(b, -halfX + 0.15f + i * (2f * halfX - 0.25f) / 3f, 0.5f * rail, down, 0.1f, rail, 0.1f);
            for (int bar = 0; bar < 2; bar++)
            {
                float y = bar == 0 ? rail : 0.52f;
                Box(b, right, y, 0f, 0.09f, 0.08f, 2f * down);
                Box(b, 0f, y, down, 2f * halfX - 0.2f, 0.08f, 0.09f);
            }
            Use(b, GroundScatter.SnowPart);
            Box(b, right, rail + 0.07f, 0f, 0.12f, 0.07f, 2f * down);

            int sides = site.Light ? 6 : 10;
            for (int t = 0; t < TableX.Length; t++)
            {
                b.Push().Translate(TableX[t], 0f, TableZ[t]);
                Use(b, WoodPart);
                b.Tube(new Vec3(0f, 0.70f, 0f), new Vec3(0f, 0.76f, 0f), 0.46f, 0.46f, sides, false, true);
                Use(b, SlatePart);
                b.Tube(Vec3.Zero, new Vec3(0f, 0.70f, 0f), 0.05f, 0.05f, 5, false, false);
                bool busy = t < Figures / 2;
                if (busy)
                {
                    b.Tube(new Vec3(0f, 0.76f, 0f), new Vec3(0f, 2.55f, 0f), 0.03f, 0.03f, 5, false, false);
                    Use(b, t == 0 ? YellowPart : TealPart);
                    b.Push().Translate(0f, 2.35f, 0f).Cone(1.15f, 0.06f, 0.42f, sides).Pop();
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    // On phones nobody's stool is an empty one
                    if (!busy && site.Light) continue;
                    Use(b, WoodPart);
                    b.Tube(new Vec3(0f, 0f, end * 0.8f), new Vec3(0f, 0.45f, end * 0.8f), 0.14f, 0.18f, site.Light ? 5 : 7, false, true);
                    if (busy)
                    {
                        b.Push().Translate(0f, 0.45f, end * 0.8f).RotateY(end < 0 ? 0f : 180f);
                        AddFigure(b, t * 2 + (end < 0 ? 0 : 1));
                        b.Pop();
                    }
                    if (site.Light) continue;
                    Use(b, end < 0 ? RedPart : WhitePart);
                    b.Tube(new Vec3(0.12f, 0.76f, end * 0.22f), new Vec3(0.12f, 0.87f, end * 0.22f), 0.045f, 0.045f, 6, false, true);
                }
                b.Pop();
            }
            b.Pop();
        }

        private static readonly string[] Coats = { TealPart, RedPart, BluePart, YellowPart }, Hats = { RedPart, YellowPart, WhitePart, BluePart };

        // Somebody sitting on y = 0 with their knees toward +z and their elbows on a table. Their skin is the wood's paint without its grain
        private static void AddFigure(ModelBuilder b, int n)
        {
            Use(b, SlatePart);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(b, side * 0.10f, 0.08f, 0.17f, 0.15f, 0.16f, 0.46f);
                Box(b, side * 0.10f, -0.20f, 0.36f, 0.14f, 0.50f, 0.16f);
            }
            Use(b, Coats[n % Coats.Length]);
            b.Push().Translate(0f, 0.08f, 0f).TaperedBox(0.44f, 0.30f, 0.56f, 0.38f, 0.24f).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(new Vec3(side * 0.23f, 0.56f, 0.02f), new Vec3(side * 0.15f, 0.36f, 0.42f), 0.075f, 0.06f, 5, false, true);
            }
            Use(b, WoodPart).Plain(true);
            b.Push().Translate(0f, 0.78f, 0.01f).Ball(0.145f, 1).Pop();
            b.Plain(false);
            Use(b, Hats[n % Hats.Length]);
            b.Push().Translate(0f, 0.83f, -0.01f).Cone(0.165f, 0.09f, 0.17f, 7).Pop();
            Use(b, SlatePart);
            for (int side = -1; side <= 1; side += 2) Box(b, side * 0.05f, 0.79f, 0.145f, 0.03f, 0.04f, 0.02f);
        }

        #endregion

        #region Those who stand about

        // One place of a crowd: where in it, and which way they look (degrees, 0 down the hill)
        private static readonly (float X, float Z, float Yaw)[] Ring = { (-0.55f, -0.35f, 62f), (0.58f, -0.45f, -50f), (0.45f, 0.5f, -140f), (-0.5f, 0.55f, 135f) };

        private static void AddCrowd(Site site, in SummitPlace place, int n)
        {
            site.Under(place.X, place.Z, place.HalfX, place.HalfZ, out float low, out float high);
            site.Solid(place.X, place.Z, (float)place.HalfX, (float)place.HalfZ, low - Buried, high + 1.5f);
            int many = site.Light ? 2 : 3 + (n & 1);
            for (int i = 0; i < many; i++)
            {
                (float x, float z, float yaw) = Ring[(i * (site.Light ? 2 : 1) + n) % Ring.Length];
                AddStander(site, place.X + x, place.Z + z, yaw, n * 3 + i, (i + n) % 3);
            }
        }

        // Two by two between two ropes, their skis on, waiting for a chair
        private static void AddLiftQueue(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            float halfX = (float)place.HalfX, halfZ = (float)place.HalfZ;
            site.Under(place.X, place.Z, halfX, halfZ, out float low, out float high);
            site.Solid(place.X, place.Z, halfX, halfZ, low - Buried, high + 1.3f);
            int rows = site.Light ? 2 : 4;
            for (int i = 0; i < 2 * rows; i++)
            {
                AddStander(site, place.X + ((i & 1) == 0 ? -0.42f : 0.42f), place.Z + halfZ - 0.8f - (i / 2) * 1.4f, 0f, i + 5, 3);
            }

            // Three posts a side, and the rope from one to the next
            for (int side = -1; side <= 1; side += 2)
            {
                double x = place.X + side * (halfX - 0.03);
                for (int k = 0; k < 3; k++)
                {
                    double z = place.Z + (k - 1) * (halfZ - 0.05);
                    float y = (float)site.Snow(x, z);
                    site.At(x, y, z);
                    Use(b, SlatePart);
                    Box(b, 0f, 0.35f, 0f, 0.07f, 1.3f, 0.07f);
                    b.Pop();
                    if (k == 2) continue;
                    double on = z + halfZ - 0.05;
                    float dy = (float)site.Snow(x, on) - y, dz = (float)(on - z);
                    site.At(x, y + 0.92f, z);
                    Use(b, YellowPart);
                    b.Tube(Vec3.Zero, new Vec3(0f, 0.5f * dy - 0.12f, 0.5f * dz), 0.025f, 0.025f, 4, false, false);
                    b.Tube(new Vec3(0f, 0.5f * dy - 0.12f, 0.5f * dz), new Vec3(0f, dy, dz), 0.025f, 0.025f, 4, false, false);
                    b.Pop();
                }
            }
        }

        // Somebody on their feet, looking down the hill at yaw 0. gear: 0 none, 1 a board under the arm, 2 skis on the shoulder, 3 skis on the feet
        private static void AddStander(Site site, double x, double z, float yaw, int n, int gear)
        {
            ModelBuilder b = site.B;
            float tall = 0.88f + 0.06f * (n * 5 % 4);
            site.At(x, (float)site.Snow(x, z), z);
            b.Push().RotateY(yaw).Scale(tall, tall, tall);

            string coat = Coats[n % Coats.Length], other = Hats[(n / 2) % Hats.Length] == coat ? WhitePart : Hats[(n / 2) % Hats.Length];
            Use(b, SlatePart);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(b, side * 0.12f, 0.40f, 0f, 0.17f, 0.86f, 0.19f);
                Box(b, side * 0.12f, 0.02f, 0.05f, 0.19f, 0.22f, 0.34f);
            }
            Use(b, coat);
            b.Push().Translate(0f, 0.76f, 0f).TaperedBox(0.50f, 0.32f, 0.66f, 0.42f, 0.25f).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Tube(new Vec3(side * 0.25f, 1.34f, 0f), new Vec3(side * 0.31f, 0.98f, side > 0 || gear == 0 ? 0.20f : 0.06f), 0.085f, 0.07f, site.Light ? 4 : 5, false, true);
            }
            Use(b, WoodPart).Plain(true);
            b.Push().Translate(0f, 1.56f, 0.01f).Ball(0.15f, site.Light ? 0 : 1).Pop();
            b.Plain(false);
            Use(b, other);
            b.Push().Translate(0f, 1.61f, -0.01f).Cone(0.17f, 0.09f, 0.19f, site.Light ? 5 : 7).Pop();
            Box(b, 0f, 1.41f, 0f, 0.27f, 0.09f, 0.26f);
            Use(b, SlatePart);
            Box(b, 0f, 1.58f, 0.13f, 0.22f, 0.07f, 0.07f);

            Use(b, SkiPaints[(n + 1) % SkiPaints.Length]);
            if (gear == 1) b.Push().Translate(-0.40f, 0.86f, 0.02f).RotateX(8f).Box(0.05f, 1.42f, 0.26f).Pop();
            else if (gear == 2)
            {
                for (int k = 0; k < 2; k++) b.Push().Translate(-0.24f + 0.1f * k, 1.50f, -0.15f).RotateX(-62f).Box(0.08f, 1.6f, 0.035f).Pop();
            }
            else if (gear == 3)
            {
                // They lie along the slope, tips down it
                float tip = MathF.Atan((float)((site.Snow(x, z - 0.6) - site.Snow(x, z + 0.6)) / 1.2)) * 180f / MathF.PI;
                for (int side = -1; side <= 1; side += 2) b.Push().Translate(side * 0.12f, 0.02f, 0f).RotateX(tip).Translate(0f, 0f, 0.05f).Box(0.09f, 0.04f, 1.3f).Pop();
            }
            b.Pop();
            b.Pop();
        }

        #endregion

        #region Clutter

        // A board on two posts with the mountain on it, and three ways down it in their colours
        private static void AddTrailMap(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            float snow = Stand(site, in place), halfX = (float)place.HalfX;
            site.Solid(place.X, place.Z, halfX, (float)place.HalfZ, snow - Buried, snow + 2.6f);
            site.At(place.X, snow, place.Z);
            Use(b, WoodPart);
            for (int side = -1; side <= 1; side += 2) Box(b, side * (halfX - 0.07f), 0.5f * (2.6f - Buried), 0f, 0.14f, 2.6f + Buried, 0.14f);
            Box(b, 0f, 2.62f, -0.06f, 2f * halfX, 0.1f, 0.3f);
            Use(b, BluePart);
            Box(b, 0f, 1.42f, -0.08f, 2f * halfX - 0.08f, 1.5f, 0.06f);
            b.Push().Translate(0f, 2.36f, -0.08f + 0.5f * BoardThick - 0.02f);
            AddBoard(b, MapWords, 0.03f, YellowPart);
            b.Pop();

            var toward = new Vec3(0f, 0f, -1f);
            const float face = -0.11f - PropArt.DecalLift;
            Use(b, WhitePart);
            b.Triangle(new Vec3(-0.88f, 0.74f, face), new Vec3(0.62f, 0.74f, face), new Vec3(-0.16f, 2.08f, face), toward);
            b.Triangle(new Vec3(0.1f, 0.74f, face), new Vec3(0.88f, 0.74f, face), new Vec3(0.52f, 1.66f, face), toward);
            Run(b, RedPart, face, -0.17f, 1.86f, -0.30f, 1.42f, -0.12f, 1.12f, -0.42f, 0.82f);
            Run(b, TealPart, face, -0.13f, 1.86f, 0.04f, 1.50f, -0.02f, 1.18f, 0.26f, 0.82f);
            Run(b, BluePart, face, 0.52f, 1.48f, 0.44f, 1.22f, 0.60f, 1.02f, 0.52f, 0.82f);
            b.Pop();
        }

        // A way down on the map: a stripe through four points
        private static void Run(ModelBuilder b, string paint, float face, params float[] at)
        {
            const float half = 0.028f, z = PropArt.DecalLift;
            var toward = new Vec3(0f, 0f, -1f);
            Use(b, paint);
            for (int i = 0; i + 3 < at.Length; i += 2)
            {
                Vec3 a = new Vec3(at[i] - half, at[i + 1], face - z), c = new Vec3(at[i] + half, at[i + 1], face - z);
                Vec3 d = new Vec3(at[i + 2] - half, at[i + 3], face - z), e = new Vec3(at[i + 2] + half, at[i + 3], face - z);
                b.Triangle(a, c, e, toward);
                b.Triangle(a, e, d, toward);
            }
        }

        // How far over the lowest snow under it something stands, so that no foot hangs in the air
        private static float Stand(Site site, in SummitPlace place)
        {
            site.Under(place.X, place.Z, place.HalfX, place.HalfZ, out float low, out float high);
            return 0.5f * (low + high);
        }

        private static void AddFingerPost(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            float snow = Stand(site, in place);
            site.Solid(place.X, place.Z, (float)place.HalfX, (float)place.HalfZ, snow - Buried, snow + 3.1f);
            site.At(place.X, snow, place.Z);
            Use(b, WoodPart);
            b.Tube(new Vec3(0f, -Buried, 0f), new Vec3(0f, 3.1f, 0f), 0.11f, 0.09f, 6, false, true);
            Use(b, GroundScatter.SnowPart);
            b.Push().Translate(0f, 3.08f, 0f).Cone(0.17f, 0.05f, 0.14f, 6).Pop();
            Finger(b, GreenWords, 2.75f, 0);
            Finger(b, BlueWords, 2.3f, 1);
            Finger(b, BlackWords, 1.85f, 2);
            b.Pop();
        }

        // One arm of the post, all of them on the side away from the belt: a run's mark, its name, and a point at the end
        private static void Finger(ModelBuilder b, string words, float y, int mark)
        {
            const float cell = 0.042f, high = 0.36f, thick = 0.07f, from = -0.55f, room = 0.42f;
            float text = PropArt.TextWidth(words, cell), wide = text + room + 0.18f, middle = from + 0.5f * wide;
            b.Push().Translate(0f, y, -0.10f);
            Use(b, WhitePart);
            Box(b, middle, 0f, -0.5f * thick, wide, high, thick);
            float end = from + wide;
            var toward = new Vec3(0f, 0f, -1f);
            b.Triangle(new Vec3(end, -0.5f * high, -thick), new Vec3(end, 0.5f * high, -thick), new Vec3(end + 0.22f, 0f, -thick), toward);
            b.Triangle(new Vec3(end, -0.5f * high, 0f), new Vec3(end, 0.5f * high, 0f), new Vec3(end + 0.22f, 0f, 0f), new Vec3(0f, 0f, 1f));

            float at = from + 0.23f, front = -thick - PropArt.DecalLift;
            if (mark == 0)
            {
                Use(b, TealPart);
                b.Tube(new Vec3(at, 0f, -0.5f * thick), new Vec3(at, 0f, front), 0.115f, 0.115f, 10, false, true);
            }
            else
            {
                Use(b, mark == 1 ? BluePart : SlatePart);
                b.Push().Translate(at, 0f, 0.5f * front).RotateZ(mark == 1 ? 0f : 45f).Box(0.2f, 0.2f, -front).Pop();
            }
            Use(b, SlatePart);
            b.Push().Translate(from + room + 0.5f * text, 0f, 0f);
            PropArt.BlockText(b, words, cell, front);
            b.Pop();
            b.Pop();
        }

        private static readonly string[] SkiPaints = { RedPart, TealPart, YellowPart, BluePart, WhitePart };

        // Two posts and a bar up and down the hill, eight pairs of skis leaning on it from the belt's side
        private static void AddRack(Site site, in SummitPlace place, int n)
        {
            ModelBuilder b = site.B;
            float snow = Stand(site, in place), half = (float)place.HalfZ, side = place.X < 0 ? 1f : -1f;
            site.Under(place.X, place.Z, place.HalfX, half, out float low, out _);
            site.Solid(place.X, place.Z, (float)place.HalfX, half, low - Buried, snow + 1.4f);
            site.At(place.X, snow, place.Z);
            Use(b, WoodPart);
            for (int end = -1; end <= 1; end += 2) Box(b, 0f, 0.3f, end * (half - 0.05f), 0.1f, 1.6f, 0.1f);
            Box(b, 0f, 0.95f, 0f, 0.09f, 0.1f, 2f * half);
            Box(b, 0f, 0.3f, 0f, 0.09f, 0.1f, 2f * half);

            const int pairs = 8;
            if (site.Light)
            {
                Use(b, SkiPaints[n % SkiPaints.Length]);
                b.Push().Translate(side * 0.16f, 0.66f, 0f).RotateZ(side * 9f).Box(0.05f, 1.4f, 2f * half - 0.35f).Pop();
                b.Pop();
                return;
            }
            float slope = (float)(site.Snow(place.X, place.Z + half) - site.Snow(place.X, place.Z - half)) / (2f * half);
            for (int i = 0; i < pairs; i++)
            {
                Use(b, SkiPaints[(i * 2 + n) % SkiPaints.Length]);
                float z = (i - 0.5f * (pairs - 1)) * 0.24f;
                for (int k = 0; k < 2; k++)
                {
                    float at = z + (k - 0.5f) * 0.1f;
                    b.Push().Translate(side * 0.16f, 0.66f + slope * at, at).RotateZ(side * 9f).Box(0.04f, 1.45f - 0.08f * (i % 3), 0.08f).Pop();
                }
            }
            b.Pop();
        }

        private static void AddBench(Site site, in SummitPlace place)
        {
            ModelBuilder b = site.B;
            float snow = (float)site.Snow(place.X, place.Z), half = (float)place.HalfZ, away = place.X < 0 ? -1f : 1f;
            site.Solid(place.X, place.Z, (float)place.HalfX, half, snow - Buried, snow + 0.9f);
            site.At(place.X, snow, place.Z);
            Use(b, WoodPart);
            Box(b, 0f, 0.42f, 0f, 0.44f, 0.06f, 2f * half);
            b.Push().Translate(away * 0.26f, 0.72f, 0f).RotateZ(-away * 8f).Box(0.05f, 0.34f, 2f * half).Pop();
            Use(b, SlatePart);
            for (int end = -1; end <= 1; end += 2)
            {
                Box(b, 0f, -0.05f, end * (half - 0.2f), 0.36f, 0.9f, 0.08f);
                Box(b, away * 0.22f, 0.55f, end * (half - 0.2f), 0.05f, 0.6f, 0.08f);
            }
            b.Pop();
        }

        // A thin pole that gives when somebody brushes past, with a pennant that blows away from the belt. Nothing to run into
        private static void AddFlag(Site site, in SummitPlace place, int n)
        {
            // Two a row: on phones every other row
            int row = n / 2;
            if (site.Light && (row & 1) != 0) return;

            ModelBuilder b = site.B;
            float away = place.X < 0 ? -1f : 1f;
            site.At(place.X, (float)site.Snow(place.X, place.Z), place.Z);
            Use(b, WhitePart);
            b.Tube(new Vec3(0f, -0.4f, 0f), new Vec3(0f, 3.2f, 0f), 0.035f, 0.025f, 5, false, true);
            Use(b, (row & 1) == 0 ? YellowPart : TealPart);
            Vec3 top = new Vec3(0f, 3.1f, 0f), low = new Vec3(0f, 2.4f, 0f), tip = new Vec3(away * 1.05f, 2.68f, 0.12f);
            b.Triangle(top, low, tip, new Vec3(0f, 0f, -1f));
            b.Triangle(top, low, tip, new Vec3(0f, 0f, 1f));
            b.Pop();
        }

        #endregion

        #region On the lift

        /// <summary>How wide and high the board on the lift's top station is (m).</summary>
        public const float LiftBoardWide = 6.1f, LiftBoardHigh = 1.1f;

        /// <summary>The board on the lift's top station: its back on z = 0, to be read from -z, its middle at the origin.</summary>
        public static ArtModel LiftBoard()
        {
            const float cell = 0.132f;
            var b = new ModelBuilder("SummitLiftBoard");
            Use(b, YellowPart);
            Box(b, 0f, 0f, -0.03f, LiftBoardWide, LiftBoardHigh, 0.08f);
            Use(b, SlatePart);
            Box(b, 0f, 0f, -0.05f, LiftBoardWide - 0.16f, LiftBoardHigh - 0.16f, 0.1f);
            Use(b, WhitePart);
            PropArt.BlockText(b, LiftWords, cell, -0.1f - PropArt.DecalLift);
            return b.Build();
        }

        /// <summary>
        /// Two skiers side by side on a chair (its seat's middle at y 0, looking along +z), their skis hanging under them. light: in one colour of coat, for phones.
        /// </summary>
        public static ArtModel Pair(bool light)
        {
            var b = new ModelBuilder(light ? "ChairPairLight" : "ChairPair");
            for (int n = 0; n < 2; n++)
            {
                b.Push().Translate(n == 0 ? -0.36f : 0.36f, 0.04f, 0f);
                Use(b, SlatePart);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(b, side * 0.11f, 0.08f, 0.2f, 0.15f, 0.16f, 0.5f);
                    Box(b, side * 0.11f, -0.24f, 0.42f, 0.14f, 0.5f, 0.15f);
                    b.Push().Translate(side * 0.11f, -0.52f, 0.5f).RotateX(14f).Box(0.09f, 0.03f, 1.35f).Pop();
                }

                // The goggles, across a head that is all helmet
                Box(b, 0f, 0.82f, 0.1f, 0.24f, 0.09f, 0.12f);

                Use(b, light || n == 0 ? RedPart : TealPart);
                b.Push().Translate(0f, 0.06f, 0f).TaperedBox(0.44f, 0.28f, 0.60f, 0.38f, 0.22f).Pop();
                b.Push().Translate(0f, 0.82f, 0.01f).Ball(0.155f, light ? 0 : 1).Pop();
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Tube(new Vec3(side * 0.22f, 0.58f, 0.02f), new Vec3(side * 0.15f, 0.27f, 0.32f), 0.075f, 0.06f, 5, false, true);
                }
                b.Pop();
            }
            return b.Build();
        }

        #endregion
    }
}
