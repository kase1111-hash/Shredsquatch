using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The rider's smooth body pieces. A left and right pair share one piece, and one mesh.
    /// </summary>
    public enum RiderBodyPiece
    {
        Torso,
        Head,
        UpperArm,
        Forearm,
        Hand,
        Thigh,
        Shin,
        Foot
    }

    /// <summary>
    /// An indexed, smooth-shaded mesh: shared vertices with one normal each, and three indices
    /// per triangle, wound so that cross(b - a, c - a) faces out (the side Unity draws).
    /// </summary>
    public sealed class BodyMesh
    {
        public readonly List<Vec3> Vertices = new List<Vec3>();
        public readonly List<Vec3> Normals = new List<Vec3>();
        public readonly List<int> Triangles = new List<int>();

        /// <summary>One a vertex, for the cloth the piece's outfit gives it (RiderOutfitArt.Fabric).</summary>
        public readonly List<Vec2> Uvs = new List<Vec2>();

        public int TriangleCount => Triangles.Count / 3;
    }

    /// <summary>
    /// One cross-section of a loft: at height Y, a rounded shape A across (x) and B deep (z),
    /// its middle at (Cx, Cz).
    /// </summary>
    public readonly struct BodySection
    {
        public readonly float Y;
        public readonly float A;
        public readonly float B;
        public readonly float Cx;
        public readonly float Cz;

        public BodySection(float y, float a, float b, float cx = 0f, float cz = 0f)
        {
            Y = y;
            A = a;
            B = b;
            Cx = cx;
            Cz = cz;
        }
    }

    /// <summary>
    /// A closed, smooth solid swept up +Y through its rings. Each end is rounded off: a
    /// half-ellipsoid StartCap deep below the first ring and EndCap deep above the last, drawn
    /// with CapRings more rings and closed in a point.
    /// </summary>
    public sealed class BodyLoft
    {
        public BodySection[] Rings;
        public float StartCap;
        public float EndCap;
        public int Sides;
        public int CapRings;

        /// <summary>How square the sections are: 2 is an ellipse, more is squarer.</summary>
        public float Power = 2f;
    }

    /// <summary>
    /// The rider's body as smooth, closed meshes, one per piece, each built in its socket's space
    /// (see RiderSocket) so that a piece is placed exactly like its socket: about 6,000 triangles
    /// in all. The outfits' gear is still modelled round the old primitive body (the capsules in
    /// RiderProportions); Conform refits it to these pieces, so it stays proud of them.
    /// </summary>
    public static class RiderBodyArt
    {
        /// <summary>Most triangles the whole body may have, counting both of every pair.</summary>
        public const int TriangleBudget = 7000;

        /// <summary>How far refitted gear stands off the body where it hugged the old capsule.</summary>
        public const float ConformMargin = 0.003f;

        public const float HeadRadius = RiderProportions.HeadRadius;

        /// <summary>
        /// How much of the body one tile of cloth covers, near enough: with the knit's four stitches to a
        /// tile, stitches of 3 cm, which is what a chunky jumper has to have to be seen from the chase camera.
        /// </summary>
        public const float ClothTile = 0.12f;

        /// <summary>How far the torso's back reaches behind the hips' axis, at girth 1.</summary>
        public const float TorsoBackDepth = 0.132f;

        /// <summary>How far the middle of the boot is from the ankle, towards the toes.</summary>
        public const float BootCentre = 0.035f;

        /// <summary>How far below the ankle the sole is: on the board's top.</summary>
        public const float SoleDepth = 0.08f;

        // Torso gear is refitted as if it lay between the hips and the neck: lower and higher,
        // the old capsule and the new torso no longer correspond
        private const float TorsoFitLow = 0f;
        private const float TorsoFitHigh = 0.62f;

        private static readonly BodyLoft[] _lofts =
        {
            MakeLoft(RiderBodyPiece.Torso), null, MakeLoft(RiderBodyPiece.UpperArm), MakeLoft(RiderBodyPiece.Forearm),
            null, MakeLoft(RiderBodyPiece.Thigh), MakeLoft(RiderBodyPiece.Shin), null
        };

        #region Pieces

        /// <summary>A new mesh of one piece, in its socket's space.</summary>
        public static BodyMesh Build(RiderBodyPiece piece)
        {
            switch (piece)
            {
                case RiderBodyPiece.Head: return Sphere(HeadRadius, 24, 14);
                case RiderBodyPiece.Hand: return Mitten(false);
                case RiderBodyPiece.Foot: return Boot();
                default: return BuildLoft(MakeLoft(piece));
            }
        }

        /// <summary>The right mitten closed round something that lies across the palm (HandGrip), in its socket's space.</summary>
        public static BodyMesh ClosedMitten() => Mitten(true);

        /// <summary>
        /// The loft a piece is swept from, in its socket's space: the torso up the spine from the
        /// hips, a limb down from its nearer joint. A new copy every call. Null for the head, hands
        /// and feet, which are built otherwise.
        /// </summary>
        public static BodyLoft Loft(RiderBodyPiece piece)
        {
            return MakeLoft(piece);
        }

        private static BodyLoft MakeLoft(RiderBodyPiece piece)
        {
            switch (piece)
            {
                case RiderBodyPiece.Torso:
                    return new BodyLoft
                    {
                        Sides = 24, CapRings = 3, StartCap = 0.06f, EndCap = 0.03f,
                        Rings = new[]
                        {
                            new BodySection(-0.06f, 0.150f, 0.118f, 0f, -0.004f),   // seat
                            new BodySection(0f, 0.160f, 0.126f, 0f, -0.006f),       // hips
                            new BodySection(0.08f, 0.158f, 0.122f, 0f, -0.004f),
                            new BodySection(0.16f, 0.150f, 0.116f),                 // waist
                            new BodySection(0.26f, 0.158f, 0.124f, 0f, 0.004f),
                            new BodySection(0.36f, 0.166f, 0.132f, 0f, 0.008f),     // chest
                            new BodySection(0.44f, 0.166f, 0.124f, 0f, 0.004f),
                            new BodySection(0.50f, 0.138f, 0.104f),                 // shoulders
                            new BodySection(0.545f, 0.085f, 0.075f),
                            new BodySection(0.57f, 0.058f, 0.058f, 0f, 0.004f),     // neck
                            new BodySection(0.62f, 0.055f, 0.055f, 0f, 0.008f),
                        }
                    };
                case RiderBodyPiece.UpperArm:
                    return new BodyLoft
                    {
                        Sides = 16, CapRings = 3, StartCap = 0.052f, EndCap = 0.045f,
                        Rings = new[]
                        {
                            new BodySection(0f, 0.054f, 0.054f),
                            new BodySection(0.07f, 0.054f, 0.052f),
                            new BodySection(0.17f, 0.050f, 0.048f),
                            new BodySection(0.27f, 0.046f, 0.045f),
                            new BodySection(0.32f, 0.045f, 0.045f),                 // elbow
                        }
                    };
                case RiderBodyPiece.Forearm:
                    return new BodyLoft
                    {
                        Sides = 16, CapRings = 3, StartCap = 0.044f, EndCap = 0.034f,
                        Rings = new[]
                        {
                            new BodySection(0f, 0.044f, 0.044f),
                            new BodySection(0.07f, 0.046f, 0.044f),
                            new BodySection(0.18f, 0.042f, 0.040f),
                            new BodySection(0.29f, 0.037f, 0.034f),                 // wrist
                            new BodySection(0.34f, 0.036f, 0.033f),
                        }
                    };
                case RiderBodyPiece.Thigh:
                    return new BodyLoft
                    {
                        Sides = 18, CapRings = 3, StartCap = 0.075f, EndCap = 0.058f,
                        Rings = new[]
                        {
                            new BodySection(0f, 0.078f, 0.078f),
                            new BodySection(0.08f, 0.078f, 0.077f),
                            new BodySection(0.22f, 0.071f, 0.070f),
                            new BodySection(0.36f, 0.062f, 0.060f),
                            new BodySection(0.42f, 0.058f, 0.058f),                 // knee
                        }
                    };
                case RiderBodyPiece.Shin:
                    return new BodyLoft
                    {
                        Sides = 18, CapRings = 3, StartCap = 0.058f, EndCap = 0.045f,
                        Rings = new[]
                        {
                            new BodySection(0f, 0.058f, 0.058f),
                            new BodySection(0.10f, 0.060f, 0.061f, 0f, -0.006f),    // calf, at the back (-Z; the kneecap is +Z)
                            new BodySection(0.22f, 0.054f, 0.054f, 0f, -0.003f),
                            new BodySection(0.34f, 0.047f, 0.046f),
                            new BodySection(0.42f, 0.046f, 0.045f),                 // ankle
                        }
                    };
                default:
                    return null;
            }
        }

        // A padded mitten on the hand point, built along +Y (the forearm's way, towards the
        // fingertips), with the thumb towards -Z, away from the point of the elbow
        private static BodyMesh Mitten(bool closed)
        {
            BodyMesh mitt = BuildLoft(new BodyLoft
            {
                Sides = 12, CapRings = 2, StartCap = 0.03f, EndCap = 0.035f,
                Rings = new[]
                {
                    new BodySection(-0.065f, 0.040f, 0.036f),   // cuff
                    new BodySection(-0.035f, 0.044f, 0.034f),
                    new BodySection(0f, 0.050f, 0.034f),        // palm, on the hand point
                    new BodySection(0.035f, 0.048f, 0.032f),
                    new BodySection(0.06f, 0.042f, 0.030f),     // fingers
                }
            });

            for (int i = 0; closed && i < mitt.Vertices.Count; i++)
            {
                Vec3 at = mitt.Vertices[i], normal = Vec3.Zero;
                HandGrip.Roll(ref at, ref normal);
                mitt.Vertices[i] = at;
            }

            // The thumb: a small ellipsoid 1.6 by 2.8 cm, tipped 22 degrees off the hand's line. Closed it is
            // under what is held, out from the palm
            BodyMesh thumb = Sphere(1f, 10, 6);
            float angle = (closed ? -72f : -22f) * MathF.PI / 180f, cos = MathF.Cos(angle), sin = MathF.Sin(angle);
            int first = mitt.Vertices.Count;
            foreach (Vec2 uv in thumb.Uvs) mitt.Uvs.Add(new Vec2(uv.X * 0.02f, uv.Y * 0.02f));   // sized for a ball of 1 m
            foreach (Vec3 v in thumb.Vertices)
            {
                float x = v.X * 0.016f, y = v.Y * 0.028f, z = v.Z * 0.016f;
                mitt.Vertices.Add(new Vec3(x, y * cos - z * sin + (closed ? -0.01f : 0.005f), y * sin + z * cos - (closed ? 0.045f : 0.03f)));
            }
            foreach (int index in thumb.Triangles) mitt.Triangles.Add(first + index);
            SmoothNormals(mitt);
            return mitt;
        }

        // A snowboard boot round the ankle: the foot from heel to toe along +Z with its sole flat
        // on the board's top, SoleDepth under the ankle, and its middle BootCentre towards the
        // toes; a padded shaft round the ankle above it
        private static BodyMesh Boot()
        {
            // Swept heel to toe along loft Y, A across and B (loft Z) up and down, Cz keeping the
            // sole flat: then turned so loft Y runs along +Z and loft Z up +Y
            BodyMesh foot = BuildLoft(new BodyLoft
            {
                Sides = 16, CapRings = 2, StartCap = 0.028f, EndCap = 0.036f, Power = 3f,
                Rings = new[]
                {
                    new BodySection(BootCentre - 0.125f, 0.047f, 0.0375f, 0f, -0.0425f),    // heel
                    new BodySection(BootCentre - 0.085f, 0.055f, 0.045f, 0f, -0.035f),
                    new BodySection(BootCentre, 0.060f, 0.040f, 0f, -0.040f),
                    new BodySection(BootCentre + 0.07f, 0.058f, 0.029f, 0f, -0.051f),
                    new BodySection(BootCentre + 0.11f, 0.052f, 0.024f, 0f, -0.056f),       // toe
                }
            });

            var mesh = new BodyMesh();
            foreach (Vec3 v in foot.Vertices) mesh.Vertices.Add(new Vec3(v.X, v.Z, v.Y));
            mesh.Uvs.AddRange(foot.Uvs);

            // Swapping two axes mirrors the mesh: turn every triangle round to keep it facing out
            for (int i = 0; i < foot.Triangles.Count; i += 3)
            {
                mesh.Triangles.Add(foot.Triangles[i]);
                mesh.Triangles.Add(foot.Triangles[i + 2]);
                mesh.Triangles.Add(foot.Triangles[i + 1]);
            }

            BodyMesh shaft = BuildLoft(new BodyLoft
            {
                Sides = 14, CapRings = 2, StartCap = 0.02f, EndCap = 0.02f,
                Rings = new[]
                {
                    new BodySection(-0.055f, 0.058f, 0.062f),
                    new BodySection(0.02f, 0.056f, 0.058f),
                    new BodySection(0.085f, 0.054f, 0.056f),
                }
            });
            int first = mesh.Vertices.Count;
            mesh.Vertices.AddRange(shaft.Vertices);
            mesh.Uvs.AddRange(shaft.Uvs);
            foreach (int index in shaft.Triangles) mesh.Triangles.Add(first + index);
            SmoothNormals(mesh);
            return mesh;
        }

        #endregion

        #region Lofts

        /// <summary>The closed, smooth mesh of a loft: 2 x Sides x (rings + 2 x CapRings) triangles.</summary>
        public static BodyMesh BuildLoft(BodyLoft loft)
        {
            BodySection first = loft.Rings[0], last = loft.Rings[loft.Rings.Length - 1];
            var rings = new List<BodySection>(loft.Rings.Length + 2 * loft.CapRings);
            for (int k = loft.CapRings; k >= 1; k--)
            {
                float t = k * (MathF.PI * 0.5f) / (loft.CapRings + 1);
                float across = MathF.Cos(t);
                rings.Add(new BodySection(first.Y - loft.StartCap * MathF.Sin(t), first.A * across, first.B * across, first.Cx, first.Cz));
            }
            rings.AddRange(loft.Rings);
            for (int k = 1; k <= loft.CapRings; k++)
            {
                float t = k * (MathF.PI * 0.5f) / (loft.CapRings + 1);
                float across = MathF.Cos(t);
                rings.Add(new BodySection(last.Y + loft.EndCap * MathF.Sin(t), last.A * across, last.B * across, last.Cx, last.Cz));
            }

            var mesh = new BodyMesh();
            int sides = loft.Sides;
            float power = 2f / loft.Power;
            mesh.Vertices.Add(new Vec3(first.Cx, first.Y - loft.StartCap, first.Cz));
            foreach (BodySection ring in rings)
            {
                for (int j = 0; j < sides; j++)
                {
                    float angle = j * 2f * MathF.PI / sides;
                    float sin = MathF.Sin(angle), cos = MathF.Cos(angle);
                    float x = MathF.Sign(sin) * MathF.Pow(MathF.Abs(sin), power);
                    float z = MathF.Sign(cos) * MathF.Pow(MathF.Abs(cos), power);
                    mesh.Vertices.Add(new Vec3(ring.Cx + ring.A * x, ring.Y, ring.Cz + ring.B * z));
                }
            }
            mesh.Vertices.Add(new Vec3(last.Cx, last.Y + loft.EndCap, last.Cz));
            int top = mesh.Vertices.Count - 1;

            for (int j = 0; j < sides; j++) Triangle(mesh, 0, 1 + (j + 1) % sides, 1 + j);
            for (int i = 0; i < rings.Count - 1; i++)
            {
                int a0 = 1 + i * sides, a1 = 1 + (i + 1) * sides;
                for (int j = 0; j < sides; j++)
                {
                    int jn = (j + 1) % sides;
                    Triangle(mesh, a0 + j, a0 + jn, a1 + j);
                    Triangle(mesh, a0 + jn, a1 + jn, a1 + j);
                }
            }
            int lastRing = 1 + (rings.Count - 1) * sides;
            for (int j = 0; j < sides; j++) Triangle(mesh, lastRing + j, lastRing + (j + 1) % sides, top);

            SmoothNormals(mesh);
            LayCloth(mesh, loft, rings);
            return mesh;
        }

        // The cloth's UVs. A closed mesh shares the vertices where a tile would have to start again, so the
        // cloth runs round from the front to the back on either side, a mirror image of itself: the seams
        // lie down the middle of the front (where a jacket has its zip) and the back, on a whole stitch.
        private static void LayCloth(BodyMesh mesh, BodyLoft loft, List<BodySection> rings)
        {
            float widest = 0f;
            foreach (BodySection ring in loft.Rings) widest = MathF.Max(widest, (ring.A + ring.B) * 0.5f);
            float stitches = MathF.Max(2f, MathF.Round(MathF.PI * widest / ClothTile * ArtTextureArt.KnitStitches));
            float around = stitches / ArtTextureArt.KnitStitches;

            // Up the piece it is measured along the surface, so that a shoulder has its stitches too
            float v = -loft.StartCap / ClothTile;
            mesh.Uvs.Add(new Vec2(around * 0.5f, v));
            BodySection before = new BodySection(loft.Rings[0].Y - loft.StartCap, 0f, 0f);
            foreach (BodySection ring in rings)
            {
                float up = ring.Y - before.Y, across = (ring.A + ring.B - before.A - before.B) * 0.5f;
                v += MathF.Sqrt(up * up + across * across) / ClothTile;
                before = ring;
                for (int j = 0; j < loft.Sides; j++)
                {
                    float turn = 2f * j / loft.Sides;                       // 0 in front, 1 behind, 2 in front again
                    mesh.Uvs.Add(new Vec2(around * (turn <= 1f ? turn : 2f - turn), v));
                }
            }
            v += loft.EndCap / ClothTile;
            mesh.Uvs.Add(new Vec2(around * 0.5f, v));
        }

        /// <summary>A sphere of radius r round the origin, sides round and bands from pole to pole.</summary>
        public static BodyMesh Sphere(float r, int sides, int bands)
        {
            var rings = new BodySection[bands - 1];
            for (int i = 1; i < bands; i++)
            {
                float t = -MathF.PI * 0.5f + i * MathF.PI / bands;
                rings[i - 1] = new BodySection(r * MathF.Sin(t), r * MathF.Cos(t), r * MathF.Cos(t));
            }
            return BuildLoft(new BodyLoft
            {
                Sides = sides,
                CapRings = 0,
                StartCap = r + rings[0].Y,
                EndCap = r - rings[rings.Length - 1].Y,
                Rings = rings
            });
        }

        /// <summary>Every vertex's normal: the area-weighted mean of the faces round it.</summary>
        public static void SmoothNormals(BodyMesh mesh)
        {
            var sum = new Vec3[mesh.Vertices.Count];
            for (int i = 0; i < mesh.Triangles.Count; i += 3)
            {
                int ia = mesh.Triangles[i], ib = mesh.Triangles[i + 1], ic = mesh.Triangles[i + 2];
                Vec3 a = mesh.Vertices[ia];
                Vec3 face = Vec3.Cross(mesh.Vertices[ib] - a, mesh.Vertices[ic] - a);
                sum[ia] = sum[ia] + face;
                sum[ib] = sum[ib] + face;
                sum[ic] = sum[ic] + face;
            }
            mesh.Normals.Clear();
            foreach (Vec3 n in sum) mesh.Normals.Add(n.Normalized());
        }

        /// <summary>
        /// A loft's section at height y, its rounded ends included, with its size and middle
        /// scaled across by girth (as the body piece is).
        /// </summary>
        public static BodySection At(BodyLoft loft, float y, float girth)
        {
            BodySection first = loft.Rings[0], last = loft.Rings[loft.Rings.Length - 1];
            y = Math.Clamp(y, first.Y - loft.StartCap + 0.004f, last.Y + loft.EndCap - 0.004f);
            BodySection s = last;
            if (y < first.Y)
            {
                float t = (first.Y - y) / loft.StartCap, k = MathF.Sqrt(MathF.Max(0f, 1f - t * t));
                s = new BodySection(y, first.A * k, first.B * k, first.Cx, first.Cz);
            }
            else if (y > last.Y)
            {
                float t = (y - last.Y) / loft.EndCap, k = MathF.Sqrt(MathF.Max(0f, 1f - t * t));
                s = new BodySection(y, last.A * k, last.B * k, last.Cx, last.Cz);
            }
            else
            {
                for (int i = 0; i < loft.Rings.Length - 1; i++)
                {
                    BodySection r0 = loft.Rings[i], r1 = loft.Rings[i + 1];
                    if (y > r1.Y) continue;
                    float t = (y - r0.Y) / (r1.Y - r0.Y);
                    s = new BodySection(y, r0.A + (r1.A - r0.A) * t, r0.B + (r1.B - r0.B) * t,
                        r0.Cx + (r1.Cx - r0.Cx) * t, r0.Cz + (r1.Cz - r0.Cz) * t);
                    break;
                }
            }
            return new BodySection(s.Y, s.A * girth, s.B * girth, s.Cx * girth, s.Cz * girth);
        }

        private static void Triangle(BodyMesh mesh, int a, int b, int c)
        {
            mesh.Triangles.Add(a);
            mesh.Triangles.Add(b);
            mesh.Triangles.Add(c);
        }

        #endregion

        #region Fitting gear

        /// <summary>Whether gear worn on a socket is refitted from the old capsule to the smooth body.</summary>
        public static bool Conforms(RiderSocket socket)
        {
            return OldPiece(socket, out _, out _);
        }

        /// <summary>The body slot whose colour and girth a socket's piece wears.</summary>
        public static RiderSlot SlotOf(RiderSocket socket)
        {
            switch (socket)
            {
                case RiderSocket.Head: return RiderSlot.Head;
                case RiderSocket.Torso: return RiderSlot.Torso;
                case RiderSocket.UpperArmLeft:
                case RiderSocket.UpperArmRight: return RiderSlot.UpperArm;
                case RiderSocket.ForearmLeft:
                case RiderSocket.ForearmRight: return RiderSlot.Forearm;
                case RiderSocket.HandLeft:
                case RiderSocket.HandRight:
                case RiderSocket.Weapon: return RiderSlot.Hand;
                case RiderSocket.ThighLeft:
                case RiderSocket.ThighRight: return RiderSlot.Thigh;
                case RiderSocket.ShinLeft:
                case RiderSocket.ShinRight: return RiderSlot.Shin;
                case RiderSocket.FootLeft:
                case RiderSocket.FootRight: return RiderSlot.Foot;
                default: return RiderSlot.Board;
            }
        }

        /// <summary>
        /// The radius at height y of one of the old capsule pieces (a Unity capsule stretched
        /// along +Y from its joint): length joint to joint, thickness
        /// its diameter at girth 1.
        /// </summary>
        public static float OldRadius(float length, float thickness, float girth, float y)
        {
            float width = thickness * girth, radius = width * 0.5f;
            float half = (length + width * 0.5f) * 0.25f, centre = length * 0.5f;
            y = Math.Clamp(y, centre - 2f * half + 0.004f, centre + 2f * half - 0.004f);
            float along = Math.Abs(y - centre) - half;
            if (along <= 0f) return radius;
            float t = along / half;
            return radius * MathF.Sqrt(MathF.Max(0f, 1f - t * t));
        }

        /// <summary>
        /// Gear modelled round the old capsule under a socket, moved in or out by as much as the
        /// smooth piece's surface differs from the capsule's beneath it: a band that hugged the
        /// capsule hugs the new piece ConformMargin proud of it, and anything standing off the
        /// body (a pack, a slung rifle) moves with the surface and keeps its shape. Heights stay;
        /// points near the piece's axis hardly move. Normals are made again from the moved faces.
        /// Gear on a socket that is not refitted comes back as it was.
        /// </summary>
        public static ArtModel Conform(ArtModel model, RiderSocket socket, float girth)
        {
            if (model == null || !Conforms(socket)) return model;

            var fitted = new ArtModel { Name = model.Name };
            foreach (ArtPart part in model.Parts)
            {
                ArtPart moved = part.CopyFinish();
                for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                {
                    Vec3 a = ConformPoint(socket, part.Vertices[i], girth);
                    Vec3 b = ConformPoint(socket, part.Vertices[i + 1], girth);
                    Vec3 c = ConformPoint(socket, part.Vertices[i + 2], girth);
                    Vec3 face = Vec3.Cross(b - a, c - a);
                    if (face.Length < 1e-10f) continue;     // squashed flat: nothing left to draw
                    Vec3 normal = face.Normalized();
                    moved.CarryUvs(part, i, 3);
                    moved.Vertices.Add(a);
                    moved.Vertices.Add(b);
                    moved.Vertices.Add(c);
                    moved.Normals.Add(normal);
                    moved.Normals.Add(normal);
                    moved.Normals.Add(normal);
                }
                if (moved.CreaseDegrees > 0f) ArtSmoothing.Apply(moved, moved.CreaseDegrees);
                fitted.Parts.Add(moved);
            }
            return fitted;
        }

        /// <summary>Where Conform moves one point of gear worn on a socket.</summary>
        public static Vec3 ConformPoint(RiderSocket socket, Vec3 p, float girth)
        {
            if (!OldPiece(socket, out float length, out float thickness)) return p;

            float y = socket == RiderSocket.Torso ? Math.Clamp(p.Y, TorsoFitLow, TorsoFitHigh) : p.Y;
            float oldRadius = OldRadius(length, thickness, girth, y);
            BodySection s = At(_lofts[(int)PieceOf(socket)], y, girth);
            float rho = MathF.Sqrt(p.X * p.X + p.Z * p.Z);
            if (rho < 1e-6f || oldRadius < 1e-6f) return p;

            float sx = p.X / rho, sz = p.Z / rho;
            float newRadius = 1f / MathF.Sqrt((sx / s.A) * (sx / s.A) + (sz / s.B) * (sz / s.B)) + ConformMargin;
            float weight = MathF.Min(1f, rho / (0.5f * oldRadius));
            float dx = s.Cx + sx * (newRadius - oldRadius);
            float dz = s.Cz + sz * (newRadius - oldRadius);
            return new Vec3(p.X + dx * weight, p.Y, p.Z + dz * weight);
        }

        /// <summary>
        /// Roughly how far a point (in a socket's space) is outside the body piece the socket
        /// carries, in metres; negative inside. The head is a sphere; the torso and limbs are
        /// their lofts, girth scaling them across. Sockets without a piece of their own (hands,
        /// feet, board, weapon) answer 1: outside.
        /// </summary>
        public static float Outside(RiderSocket socket, Vec3 p, float girth)
        {
            if (socket == RiderSocket.Head) return p.Length - HeadRadius;
            if (!OldPiece(socket, out _, out _)) return 1f;
            return OutsideLoft(_lofts[(int)PieceOf(socket)], p, girth);
        }

        private static float OutsideLoft(BodyLoft loft, Vec3 p, float girth)
        {
            BodySection first = loft.Rings[0], last = loft.Rings[loft.Rings.Length - 1];
            if (p.Y < first.Y) return OutsideCap(first, loft.StartCap, p, girth);
            if (p.Y > last.Y) return OutsideCap(last, loft.EndCap, p, girth);

            BodySection s = At(loft, p.Y, girth);
            float x = (p.X - s.Cx) / s.A, z = (p.Z - s.Cz) / s.B;
            return (MathF.Sqrt(x * x + z * z) - 1f) * MathF.Min(s.A, s.B);
        }

        private static float OutsideCap(BodySection end, float depth, Vec3 p, float girth)
        {
            float a = end.A * girth, b = end.B * girth;
            float x = (p.X - end.Cx * girth) / a, y = (p.Y - end.Y) / depth, z = (p.Z - end.Cz * girth) / b;
            return (MathF.Sqrt(x * x + y * y + z * z) - 1f) * MathF.Min(MathF.Min(a, b), depth);
        }

        // The old capsule under a socket: joint to joint, and its diameter. False where no capsule was.
        private static bool OldPiece(RiderSocket socket, out float length, out float thickness)
        {
            switch (socket)
            {
                case RiderSocket.Torso:
                    length = RiderProportions.NeckHeight;
                    thickness = RiderProportions.TorsoThickness;
                    return true;
                case RiderSocket.UpperArmLeft:
                case RiderSocket.UpperArmRight:
                    length = RiderProportions.UpperArmLength;
                    thickness = RiderProportions.UpperArmThickness;
                    return true;
                case RiderSocket.ForearmLeft:
                case RiderSocket.ForearmRight:
                    length = RiderProportions.ForearmLength;
                    thickness = RiderProportions.ForearmThickness;
                    return true;
                case RiderSocket.ThighLeft:
                case RiderSocket.ThighRight:
                    length = RiderProportions.ThighLength;
                    thickness = RiderProportions.ThighThickness;
                    return true;
                case RiderSocket.ShinLeft:
                case RiderSocket.ShinRight:
                    length = RiderProportions.ShinLength;
                    thickness = RiderProportions.ShinThickness;
                    return true;
                default:
                    length = 0f;
                    thickness = 0f;
                    return false;
            }
        }

        private static RiderBodyPiece PieceOf(RiderSocket socket)
        {
            switch (SlotOf(socket))
            {
                case RiderSlot.Torso: return RiderBodyPiece.Torso;
                case RiderSlot.UpperArm: return RiderBodyPiece.UpperArm;
                case RiderSlot.Forearm: return RiderBodyPiece.Forearm;
                case RiderSlot.Thigh: return RiderBodyPiece.Thigh;
                case RiderSlot.Shin: return RiderBodyPiece.Shin;
                case RiderSlot.Hand: return RiderBodyPiece.Hand;
                case RiderSlot.Foot: return RiderBodyPiece.Foot;
                default: return RiderBodyPiece.Head;
            }
        }

        #endregion
    }
}
