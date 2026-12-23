using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What stands below the lips of the cliff section besides its trees (CliffField): split boulders and
    /// cabins, and the poles that mark a landing lane on the approach (CliffSectionLayout.Poles). A chunk's
    /// share is merged into two models: Field, which casts shadows, and Markers, which do not. Solid, Walls and
    /// Roofs are light shells for the mesh colliders: the boulders and the cabins' walls to crash into, and the
    /// cabins' roofs to ride. The poles are canes and give way.
    ///
    /// The boulders are cheap and angular, a cut hull rather than a ball, since low ones are strewn by the dozen.
    /// </summary>
    public static class CliffFieldArt
    {
        public const string RockPart = "CliffRock";
        public const string LogPart = "CliffLogs";
        public const string TrimPart = "CliffTrim";
        public const string WindowPart = "CliffWindows";
        public const string GlowPart = "CliffMarkerGlow";
        public const string BandPart = "CliffMarkerBand";

        public const int BoulderVariants = 8;
        public const int CabinVariants = 4;

        /// <summary>How high a marker pole stands over the snow (m).</summary>
        public const float PoleHeight = 7f;

        /// <summary>
        /// A cabin's floor stands this far over the snow at its middle, and its roof's ridge this far over the
        /// floor (m): as steep as a rider coming down on it can still ride up it (44 degrees; a controller climbs 45).
        /// </summary>
        public const float FloorLift = 1.1f;
        public const float RidgeRise = 6.85f;

        // The rock is the faces' own, so they share a material; so is the cabins' chimney and the wall they stand on
        private static readonly ArtColor Rock = new RockFaceSpec().Rock;
        private const float RockSmoothness = 0.1f;
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private const float SnowSmoothness = 0.3f;
        private static readonly ArtColor Logs = new ArtColor(0.58f, 0.36f, 0.20f);
        private static readonly ArtColor Trim = new ArtColor(0.24f, 0.17f, 0.12f);

        // Green for go, and bright: seen against snow by day, and its own light at night and in a storm
        private static readonly ArtColor Glow = new ArtColor(0.16f, 0.86f, 0.36f);
        private static readonly ArtColor GlowLight = new ArtColor(0.10f, 0.78f, 0.28f);
        private static readonly ArtColor Band = new ArtColor(0.08f, 0.10f, 0.12f);

        private const float WallHalfX = 3.5f, WallHalfZ = 4.4f;
        private const float RoofHalfX = (float)CliffField.CabinHalfX, RoofHalfZ = (float)CliffField.CabinHalfZ;
        private const float EaveY = 2.35f;               // the roof's underside, at the eaves
        private const float RoofThick = 0.5f;
        private const float PlinthDeep = 4.2f;

        private static readonly ArtModel[] Boulders = new ArtModel[BoulderVariants];
        private static readonly ArtModel[] Cabins = new ArtModel[CabinVariants];
        private static readonly ArtModel[] Poles = new ArtModel[2];

        /// <summary>A chunk's share, in the chunk's space.</summary>
        public sealed class Built
        {
            public ArtModel Field, Markers;

            /// <summary>Loose triangles, three points each: the boulders to crash into.</summary>
            public readonly List<Vec3> Solid = new List<Vec3>();

            /// <summary>The same of the cabins: what stands under their roofs, and the snow on the roofs, which is ridden.</summary>
            public readonly List<Vec3> Walls = new List<Vec3>(), Roofs = new List<Vec3>();
        }

        /// <summary>
        /// Merges a chunk's boulders, cabins and poles. ground is the drawn snow's height at a course (x, z), in the
        /// chunk's space; originX and originZ are the course place of that space's origin.
        /// </summary>
        public static Built Build(List<CliffBoulder> boulders, List<CliffCabin> cabins, List<CliffPole> poles, double originX, double originZ,
            Func<double, double, double> ground)
        {
            if (ground == null) throw new ArgumentNullException(nameof(ground));
            var built = new Built { Field = new ArtModel { Name = "CliffField" }, Markers = new ArtModel { Name = "CliffMarkers" } };

            for (int i = 0; boulders != null && i < boulders.Count; i++)
            {
                CliffBoulder at = boulders[i];
                ArtModel shape = Boulder(at.Variant);
                var foot = new Vec3((float)(at.X - originX), (float)ground(at.X, at.Z), (float)(at.Z - originZ));
                Merge(built.Field, shape, foot, at.Yaw, at.Height);
                if (at.Height >= CliffField.SolidBoulder) AddSolid(built.Solid, shape, foot, at.Yaw, at.Height);
            }

            for (int i = 0; cabins != null && i < cabins.Count; i++)
            {
                CliffCabin at = cabins[i];
                var floor = new Vec3((float)(at.X - originX), (float)ground(at.X, at.Z) + FloorLift, (float)(at.Z - originZ));
                Merge(built.Field, Cabin(at.Variant), floor, at.Yaw, 1f);
                AddSolid(built.Walls, CabinShell(), floor, at.Yaw, 1f);
                AddSolid(built.Roofs, CabinRoof(), floor, at.Yaw, 1f);
            }

            for (int i = 0; poles != null && i < poles.Count; i++)
            {
                CliffPole at = poles[i];
                var foot = new Vec3((float)(at.X - originX), (float)ground(at.X, at.Z), (float)(at.Z - originZ));
                Merge(built.Markers, Pole(at.Side), foot, 0f, 1f);
            }
            return built;
        }

        #region Shapes

        /// <summary>A boulder 1 m high over the snow, standing on y = 0 and sunk 0.35 m into it.</summary>
        public static ArtModel Boulder(int variant)
        {
            variant = ((variant % BoulderVariants) + BoulderVariants) % BoulderVariants;
            if (Boulders[variant] != null) return Boulders[variant];

            const int Sides = 6;
            var random = new ArtRandom(911 + variant * 131);
            var b = new ModelBuilder("CliffBoulder" + variant);
            float wide = random.Range(0.72f, 0.88f), deep = random.Range(0.6f, 0.8f);
            float leanX = random.Range(-0.22f, 0.22f), leanZ = random.Range(-0.2f, 0.2f);

            // Three rings of corners, each knocked about; the top one tilts like a broken face
            var foot = new Vec3[Sides];
            var waist = new Vec3[Sides];
            var brow = new Vec3[Sides];
            for (int i = 0; i < Sides; i++)
            {
                float a = MathF.PI * 2f * (i + random.Range(-0.3f, 0.3f)) / Sides;
                float x = MathF.Sin(a) * wide, z = MathF.Cos(a) * deep;
                float bulge = random.Range(0.94f, 1.12f), inset = random.Range(0.42f, 0.72f);
                foot[i] = new Vec3(x * 0.95f, -0.35f, z * 0.95f);
                waist[i] = new Vec3(x * bulge, random.Range(0.22f, 0.5f), z * bulge);
                brow[i] = new Vec3(x * inset + leanX, 0.84f + 0.5f * (leanX * MathF.Sin(a) + leanZ * MathF.Cos(a)) + random.Range(-0.05f, 0.05f), z * inset + leanZ);
            }
            var top = new Vec3(leanX, 0.97f, leanZ);

            b.Paint(RockPart, Rock, RockSmoothness).Texture(ArtTexture.Rock);
            for (int i = 0; i < Sides; i++)
            {
                int n = (i + 1) % Sides;
                Vec3 away = foot[i] + foot[n] - new Vec3(0f, 2f * foot[i].Y, 0f);
                b.Triangle(foot[i], waist[i], waist[n], away);
                b.Triangle(foot[i], waist[n], foot[n], away);
                if ((i + variant) % 2 == 0)
                {
                    b.Triangle(waist[i], brow[i], brow[n], away + Vec3.Up);
                    b.Triangle(waist[i], brow[n], waist[n], away + Vec3.Up);
                }
                else
                {
                    b.Triangle(waist[i], brow[i], waist[n], away + Vec3.Up);
                    b.Triangle(waist[n], brow[i], brow[n], away + Vec3.Up);
                }
            }

            // Snow lies on top and laps over the uphill side
            b.Paint(GroundScatter.SnowPart, Snow, SnowSmoothness);
            Vec3 cap = top + Vec3.Up * 0.09f;
            for (int i = 0; i < Sides; i++)
            {
                int n = (i + 1) % Sides;
                Vec3 lift = Vec3.Up * 0.05f;
                b.Triangle(brow[i] + lift, brow[n] + lift, cap, Vec3.Up);
                b.Triangle(brow[i] + lift, brow[n] + lift, (waist[i] + waist[n]) * 0.15f + (brow[i] + brow[n]) * 0.35f + Vec3.Up * 0.04f,
                    brow[i] + brow[n] - top * 2f + Vec3.Up * 0.2f);
            }
            return Boulders[variant] = b.Build();
        }

        /// <summary>
        /// A log cabin on a stone wall, floor at y = 0 and its ridge along z: a steep roof deep in snow, a lit window at
        /// each end and along each side, a chimney. Drawn all round, for it is seen from above, passed and looked back at.
        /// </summary>
        public static ArtModel Cabin(int variant)
        {
            variant = ((variant % CabinVariants) + CabinVariants) % CabinVariants;
            if (Cabins[variant] != null) return Cabins[variant];

            var b = new ModelBuilder("CliffCabin" + variant);
            int hand = (variant & 1) == 0 ? 1 : -1;
            bool porchUp = variant >= 2;
            float ridge = RidgeRise - RoofThick;
            float slope = (ridge - EaveY) / RoofHalfX;      // the underside of the roof
            float wallTop = ridge - slope * WallHalfX;

            // The stone it stands on, down past the snow on the low side
            b.Paint(RockPart, Rock, RockSmoothness).Texture(ArtTexture.Rock);
            b.Push().Translate(0f, -PlinthDeep, 0f).TaperedBox(2f * WallHalfX + 0.9f, 2f * WallHalfZ + 0.9f, PlinthDeep, 2f * WallHalfX + 0.3f, 2f * WallHalfZ + 0.3f).Pop();
            b.Push().Translate(hand * 1.9f, ridge - slope * 1.9f - 0.6f, 1.2f).TaperedBox(1.3f, 1.3f, 3.1f, 1.05f, 1.05f).Pop();

            // Walls in thick courses of logs, their ends standing out at the corners
            b.Paint(LogPart, Logs, 0.1f).Texture(ArtTexture.Wood);
            const int Courses = 5;
            float course = wallTop / Courses;
            for (int i = 0; i < Courses; i++)
            {
                float y = (i + 0.5f) * course, out1 = i % 2 == 0 ? 0.35f : 0f, out2 = 0.35f - out1;
                b.Push().Translate(0f, y, 0f);
                b.Push().Translate(-WallHalfX, 0f, 0f).Box(0.42f, course * 0.86f, 2f * WallHalfZ + 2f * out1).Pop();
                b.Push().Translate(WallHalfX, 0f, 0f).Box(0.42f, course * 0.86f, 2f * WallHalfZ + 2f * out1).Pop();
                b.Push().Translate(0f, 0f, -WallHalfZ).Box(2f * WallHalfX + 2f * out2, course * 0.86f, 0.42f).Pop();
                b.Push().Translate(0f, 0f, WallHalfZ).Box(2f * WallHalfX + 2f * out2, course * 0.86f, 0.42f).Pop();
                b.Pop();
            }
            for (int end = -1; end <= 1; end += 2)
            {
                float z = end * (WallHalfZ + 0.12f);
                b.Triangle(new Vec3(-WallHalfX, wallTop, z), new Vec3(WallHalfX, wallTop, z), new Vec3(0f, ridge, z), new Vec3(0f, 0f, end));
            }

            // The dark between the logs, the boards under the roof, the door and the frames
            b.Paint(TrimPart, Trim, 0.1f).Texture(ArtTexture.Wood);
            b.Push().Translate(0f, wallTop * 0.5f, 0f).Box(2f * WallHalfX + 0.2f, wallTop, 2f * WallHalfZ + 0.2f).Pop();
            for (int side = -1; side <= 1; side += 2) RoofSlab(b, side, ridge, slope, 0f, 0.16f, RoofHalfZ + 0.06f, 0.06f);
            int front = porchUp ? -1 : 1;
            Panel(b, 1.35f * hand, 1.05f, front, 1.05f, 2.1f, 0.1f);

            // Lit windows: two in each end, two along each side
            for (int end = -1; end <= 1; end += 2)
            {
                bool door = end == front;
                float across = door ? -1.3f * hand : 0f;
                Window(b, across, 1.45f, end, 1.25f, 1.15f);
                Window(b, 0f, wallTop + 1.1f, end, 0.9f, 1.1f, 0.12f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    b.Paint(TrimPart, Trim, 0.1f).Texture(ArtTexture.Wood);
                    b.Push().Translate(side * (WallHalfX + 0.24f), 1.35f, k * 2.1f).Box(0.1f, 1.25f, 1.35f).Pop();
                    b.Paint(WindowPart, LodgeArt.WindowColor, LodgeArt.WindowGlow);
                    b.Push().Translate(side * (WallHalfX + 0.28f), 1.35f, k * 2.1f).Box(0.08f, 1f, 1.1f).Pop();
                }
            }

            // Snow: deep on the roof with a soft edge, on the chimney, and banked against the uphill wall
            b.Paint(GroundScatter.SnowPart, Snow, SnowSmoothness);
            for (int side = -1; side <= 1; side += 2) RoofSlab(b, side, ridge, slope, 0.16f, RoofThick, RoofHalfZ - 0.08f, -0.1f);
            b.Push().Translate(hand * 1.9f, ridge - slope * 1.9f + 2.5f, 1.2f).TaperedBox(1.2f, 1.2f, 0.35f, 0.7f, 0.7f).Pop();
            b.Push().Translate(0f, -1.2f, -WallHalfZ - 0.9f).TaperedBox(2f * WallHalfX + 2f, 2.6f, 2f, 2f * WallHalfX - 1f, 0.9f).Pop();
            return Cabins[variant] = b.Build();
        }

        // One slope of the roof between two depths over its underside, reaching halfZ along and over past the eave
        private static void RoofSlab(ModelBuilder b, int side, float ridge, float slope, float from, float to, float halfZ, float over)
        {
            float eaveX = RoofHalfX + over;
            var low = new Vec3(side * eaveX, ridge - slope * eaveX + from, 0f);
            var high = new Vec3(side * eaveX, ridge - slope * eaveX + to, 0f);
            var lowTop = new Vec3(0f, ridge + from, 0f);
            var highTop = new Vec3(0f, ridge + to, 0f);
            var a = new Vec3(0f, 0f, -halfZ);
            var c = new Vec3(0f, 0f, halfZ);
            var up = new Vec3(side * slope, 1f, 0f);
            Quad(b, highTop + a, high + a, high + c, highTop + c, up);
            Quad(b, lowTop + a, low + a, low + c, lowTop + c, up * -1f);
            Quad(b, low + a, high + a, high + c, low + c, new Vec3(side, 0f, 0f));
            Quad(b, lowTop + a, low + a, high + a, highTop + a, new Vec3(0f, 0f, -1f));
            Quad(b, lowTop + c, low + c, high + c, highTop + c, new Vec3(0f, 0f, 1f));
        }

        private static void Quad(ModelBuilder b, Vec3 p, Vec3 q, Vec3 r, Vec3 s, Vec3 outward)
        {
            b.Triangle(p, q, r, outward);
            b.Triangle(p, r, s, outward);
        }

        private static void Panel(ModelBuilder b, float x, float y, int end, float width, float height, float thick, float outBy = 0.24f)
        {
            b.Push().Translate(x, y, end * (WallHalfZ + outBy)).Box(width, height, thick).Pop();
        }

        private static void Window(ModelBuilder b, float x, float y, int end, float width, float height, float outBy = 0.24f)
        {
            b.Paint(TrimPart, Trim, 0.1f).Texture(ArtTexture.Wood);
            Panel(b, x, y, end, width + 0.25f, height + 0.25f, 0.1f, outBy);
            b.Paint(WindowPart, LodgeArt.WindowColor, LodgeArt.WindowGlow);
            Panel(b, x, y, end, width, height, 0.08f, outBy + 0.04f);
        }

        /// <summary>
        /// A marker pole: a tall cane banded in glowing green, a lamp on top, and a pennant that flies away from the
        /// lane (toward +x for side 1), so a pair of them reads as a gate.
        /// </summary>
        public static ArtModel Pole(int side)
        {
            int index = side < 0 ? 0 : 1;
            if (Poles[index] != null) return Poles[index];

            const int Bands = 5;
            const float Foot = -0.5f, Radius = 0.13f;
            var b = new ModelBuilder("CliffMarker" + index);
            float band = (PoleHeight - Foot) / Bands;
            for (int k = 0; k < Bands; k++)
            {
                if (k % 2 == 0) b.Paint(GlowPart, Glow, GlowLight, 0.4f);
                else b.Paint(BandPart, Band, 0.4f);
                b.Tube(new Vec3(0f, Foot + band * k, 0f), new Vec3(0f, Foot + band * (k + 1), 0f), Radius, Radius, 5, false, false);
            }

            b.Paint(GlowPart, Glow, GlowLight, 0.4f).Soft(PropArt.RoundCrease);
            b.Push().Translate(0f, PoleHeight + 0.2f, 0f).Ball(0.34f, 0).Pop();
            float s = side < 0 ? -1f : 1f;
            var high = new Vec3(s * Radius, PoleHeight - 0.15f, 0f);
            var low = new Vec3(s * Radius, PoleHeight - 1.35f, 0f);
            var tip = new Vec3(s * 1.9f, PoleHeight - 0.75f, 0f);
            b.Triangle(high, low, tip, new Vec3(0f, 0f, 1f));
            b.Triangle(high, low, tip, new Vec3(0f, 0f, -1f));
            return Poles[index] = b.Build();
        }

        #endregion

        #region Merging

        // The walls end this far under the snow on the roof and this far inside its edges, out of the way of a rider on it
        private const float UnderRoof = 0.45f, InsideRoof = 0.3f;

        private static ArtModel _shell, _roof;

        // What a cabin is to ride into: the wall it stands on, its walls and its gables, as plain as can be
        private static ArtModel CabinShell()
        {
            if (_shell != null) return _shell;
            var b = new ModelBuilder("CliffCabinShell");
            b.Push().Translate(0f, -PlinthDeep, 0f).TaperedBox(2f * WallHalfX + 0.9f, 2f * WallHalfZ + 0.9f, PlinthDeep + EaveY,
                2f * WallHalfX + 0.6f, 2f * WallHalfZ + 0.6f).Pop();
            float eaveX = RoofHalfX - InsideRoof;
            var eave = new Vec3(eaveX, RoofTop(eaveX) - UnderRoof, 0f);
            var away = new Vec3(-eave.X, eave.Y, 0f);
            var top = new Vec3(0f, RidgeRise - UnderRoof, 0f);
            var z = new Vec3(0f, 0f, RoofHalfZ - InsideRoof);
            for (int side = -1; side <= 1; side += 2) b.Triangle(eave + z * side, away + z * side, top + z * side, new Vec3(0f, 0f, side));
            Quad(b, eave - z, eave + z, away + z, away - z, Vec3.Up * -1f);
            return _shell = b.Build();
        }

        // And what is ridden: the top of the snow on its two slopes, as the roof is drawn
        private static ArtModel CabinRoof()
        {
            if (_roof != null) return _roof;
            var b = new ModelBuilder("CliffCabinRoof");
            var top = new Vec3(0f, RidgeRise, 0f);
            var z = new Vec3(0f, 0f, RoofHalfZ);
            for (int side = -1; side <= 1; side += 2)
            {
                var low = new Vec3(side * RoofHalfX, RoofTop(RoofHalfX), 0f);
                Quad(b, top - z, low - z, low + z, top + z, new Vec3(side, 0.8f, 0f));
            }
            return _roof = b.Build();
        }

        // The snow's height over the floor, x from the ridge
        private static float RoofTop(float x) => RidgeRise - (RidgeRise - RoofThick - EaveY) / RoofHalfX * x;

        private static void AddSolid(List<Vec3> into, ArtModel shape, Vec3 at, float yaw, float scale)
        {
            float cos = MathF.Cos(yaw * (MathF.PI / 180f)), sin = MathF.Sin(yaw * (MathF.PI / 180f));
            for (int p = 0; p < shape.Parts.Count; p++)
            {
                List<Vec3> points = shape.Parts[p].Vertices;
                for (int i = 0; i < points.Count; i++) into.Add(at + Turn(points[i], cos, sin) * scale);
            }
        }

        private static void Merge(ArtModel into, ArtModel shape, Vec3 at, float yaw, float scale)
        {
            float cos = MathF.Cos(yaw * (MathF.PI / 180f)), sin = MathF.Sin(yaw * (MathF.PI / 180f));
            for (int p = 0; p < shape.Parts.Count; p++)
            {
                ArtPart from = shape.Parts[p];
                ArtPart to = null;
                for (int i = 0; i < into.Parts.Count && to == null; i++)
                {
                    if (into.Parts[i].Name == from.Name) to = into.Parts[i];
                }
                if (to == null)
                {
                    to = from.CopyFinish();
                    into.Parts.Add(to);
                }
                to.CarryUvs(from, 0, from.Vertices.Count);
                for (int i = 0; i < from.Vertices.Count; i++)
                {
                    to.Vertices.Add(at + Turn(from.Vertices[i], cos, sin) * scale);
                    to.Normals.Add(Turn(from.Normals[i], cos, sin));
                }
            }
        }

        private static Vec3 Turn(Vec3 v, float cos, float sin) => new Vec3(cos * v.X + sin * v.Z, v.Y, cos * v.Z - sin * v.X);

        #endregion
    }
}
