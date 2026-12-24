using System;

namespace Shredsquatch.Art
{
    /// <summary>The Sasquatch's pieces. Those with no side are the same left and right, and share one mesh.</summary>
    public enum SasquatchPiece
    {
        Torso,
        Head,
        Jaw,
        Eyes,
        UpperArm,
        Forearm,
        HandLeft,
        HandRight,
        Thigh,
        Shin,
        FootLeft,
        FootRight
    }

    /// <summary>
    /// The Sasquatch's body the way the rider's is made (RiderBodyArt): smooth, rigid pieces in metres, each in
    /// the space of the joint it hangs from, with long locks of fur over every joint so that none shows. All but
    /// the eyes wear one picture (SasquatchCoat). The bones are SasquatchGait's, and what is worn on the ride
    /// for joy (SasquatchFilmArt: goggles, grin, hat, scarf, ropes) must still go round the head, the neck and
    /// the feet, which the tests hold.
    ///
    ///   torso         from the hips, +Y up the spine, +Z the way the chest faces
    ///   head, eyes    from the middle of the head, +Z the way it faces
    ///   jaw           from its hinge (JawHinge from the middle of the head); turned about +X it opens
    ///   arms, legs    from the nearer joint, +Y down the limb, +Z the way the elbow or the knee points
    ///   hand          from the wrist's end, +Y back up the forearm, the palm toward +Z
    ///   foot          from the ankle, +Z toward the toes, the sole SoleDepth under it
    /// </summary>
    public static partial class SasquatchBodyArt
    {
        /// <summary>Most triangles all of it may have, both of every pair counted.</summary>
        public const int TriangleBudget = 11000;

        /// <summary>How far under the ankle the sole is.</summary>
        public const float SoleDepth = 0.13f;

        /// <summary>The jaw's hinge from the middle of the head, and how far it swings open (degrees).</summary>
        public static readonly Vec3 JawHinge = new Vec3(0f, -0.09f, 0.02f);
        public const float JawOpens = 30f;

        /// <summary>How many times a piece is on the body.</summary>
        public static int Count(SasquatchPiece piece)
        {
            switch (piece)
            {
                case SasquatchPiece.UpperArm:
                case SasquatchPiece.Forearm:
                case SasquatchPiece.Thigh:
                case SasquatchPiece.Shin: return 2;
                default: return 1;
            }
        }

        /// <summary>A new mesh of one piece.</summary>
        public static BodyMesh Build(SasquatchPiece piece)
        {
            switch (piece)
            {
                case SasquatchPiece.Torso: return Torso();
                case SasquatchPiece.Head: return Head();
                case SasquatchPiece.Jaw: return Jaw();
                case SasquatchPiece.Eyes: return Eyes();
                case SasquatchPiece.UpperArm: return UpperArm();
                case SasquatchPiece.Forearm: return Forearm();
                case SasquatchPiece.HandLeft: return Tailor.Mirrored(Hand());
                case SasquatchPiece.HandRight: return Hand();
                case SasquatchPiece.Thigh: return Thigh();
                case SasquatchPiece.Shin: return Shin();
                case SasquatchPiece.FootLeft: return Tailor.Mirrored(Foot());
                default: return Foot();
            }
        }

        // Where a point of fur is on the picture: shade from 0 (the back's dark) to 1 (the chest's light), and how
        // many metres down the fur it is
        private static Vec2 Fur(float shade, float down)
        {
            return new Vec2(Math.Clamp(shade, 0.015f, 0.985f) * SasquatchCoat.FurEnd, -down / SasquatchCoat.MetresDown);
        }

        // Bare hide, from its creases (0) to its light (1)
        private static Vec2 Hide(float light, float down)
        {
            return new Vec2(SasquatchCoat.HideDark + (SasquatchCoat.HideLight - SasquatchCoat.HideDark) * Math.Clamp(light, 0f, 1f), -down / SasquatchCoat.MetresDown);
        }

        // 0 in front, 1 behind, whichever way round
        private static float Behind(float round) => 1f - MathF.Abs(1f - 2f * round);

        private static Vec3 V(float x, float y, float z) => new Vec3(x, y, z);

        #region Trunk

        // Deep chest, shoulders that slope up into the neck, a hump behind it and, because he eats well, a belly
        private static BodyMesh Torso()
        {
            var s = new FurSculptor(41);
            FurSculptor.Sheet trunk = s.Loft(new BodyLoft
            {
                Sides = 22, CapRings = 2, StartCap = 0.14f, EndCap = 0.05f,
                Rings = new[]
                {
                    new BodySection(-0.13f, 0.300f, 0.250f, 0f, -0.020f),   // seat
                    new BodySection(-0.02f, 0.385f, 0.315f, 0f, -0.030f),   // hips
                    new BodySection(0.14f, 0.405f, 0.325f, 0f, -0.005f),
                    new BodySection(0.31f, 0.405f, 0.325f, 0f, 0.025f),     // belly
                    new BodySection(0.49f, 0.420f, 0.325f, 0f, 0.015f),
                    new BodySection(0.66f, 0.460f, 0.340f, 0f, -0.005f),    // ribs
                    new BodySection(0.82f, 0.490f, 0.350f, 0f, -0.025f),    // chest
                    new BodySection(0.95f, 0.480f, 0.335f, 0f, -0.045f),    // shoulders
                    new BodySection(1.05f, 0.430f, 0.310f, 0f, -0.050f),
                    new BodySection(1.13f, 0.340f, 0.265f, 0f, -0.020f),
                    new BodySection(1.21f, 0.245f, 0.220f, 0f, 0.040f),     // neck
                    new BodySection(1.29f, 0.180f, 0.185f, 0f, 0.090f),
                }
            }, (p, round) =>
            {
                // Dark down the back and the flanks, and light in front, most of it on the chest
                float front = 1f - Behind(round);
                float chest = MathF.Exp(-MathF.Pow((p.Y - 0.72f) / 0.62f, 2f));
                return Fur(0.03f + front * (0.50f + 0.45f * chest), 1.3f - p.Y);
            });

            s.PushPair(trunk, V(0.20f, 0.84f, 0.30f), V(0.17f, 0.13f, 0.14f), V(0.01f, 0f, 0.060f));    // breast
            s.PushPair(trunk, V(0.24f, 0.88f, -0.34f), V(0.15f, 0.20f, 0.16f), V(0f, 0f, -0.045f));     // shoulder blades
            s.Push(trunk, V(0f, 1.04f, -0.30f), V(0.24f, 0.16f, 0.20f), V(0f, 0.055f, -0.070f));        // hump
            s.Push(trunk, V(0f, 0.27f, 0.32f), V(0.24f, 0.19f, 0.14f), V(0f, 0f, 0.050f));              // belly
            s.Push(trunk, V(0f, 0.45f, -0.32f), V(0.06f, 0.34f, 0.10f), V(0f, 0f, 0.030f));             // spine
            s.PushPair(trunk, V(0.45f, 0.36f, 0f), V(0.12f, 0.14f, 0.30f), V(-0.030f, 0f, 0f));         // waist
            s.Settle();

            // Rows count up from the seat: 2 is the first ring's. The fur falls against them
            s.Locks(trunk, 13.2f, 15, 0f, 1f, 0.24f, 0.15f, 0.060f, -1, 0.02f);        // round the neck
            s.Locks(trunk, 11.6f, 17, 0.09f, 0.91f, 0.30f, 0.17f, 0.075f, -1);         // the mane
            s.Locks(trunk, 10.3f, 13, 0.16f, 0.84f, 0.30f, 0.17f, 0.075f, -1);         // over the shoulders
            s.Locks(trunk, 8.9f, 11, 0.26f, 0.74f, 0.28f, 0.16f, 0.065f, -1);          // down the back
            s.Locks(trunk, 7.4f, 11, 0.24f, 0.76f, 0.27f, 0.16f, 0.060f, -1);
            s.Locks(trunk, 6.0f, 9, 0.24f, 0.76f, 0.26f, 0.16f, 0.060f, -1);
            s.Locks(trunk, 9.6f, 5, -0.10f, 0.10f, 0.22f, 0.13f, 0.045f, -1);          // a tuft on the chest
            s.Locks(trunk, 8.3f, 6, -0.13f, 0.13f, 0.22f, 0.13f, 0.045f, -1);
            s.Locks(trunk, 6.9f, 5, -0.11f, 0.11f, 0.21f, 0.13f, 0.040f, -1);          // and on the belly
            s.Locks(trunk, 5.5f, 6, -0.14f, 0.14f, 0.21f, 0.13f, 0.040f, -1);
            s.Locks(trunk, 4.1f, 18, 0f, 1f, 0.27f, 0.15f, 0.060f, -1, -0.06f);                // and a skirt over the legs' joints
            return s.Mesh;
        }

        #endregion

        #region Limbs

        // A limb's shade: dark on the side the joint points to (backLit false) or away from it, lighter opposite
        private static Func<Vec3, float, Vec2> Limb(float inFront, float behind, float from)
        {
            return (p, round) => Fur(inFront + (behind - inFront) * Behind(round), from + p.Y);
        }

        private static BodyMesh UpperArm()
        {
            var s = new FurSculptor(43);
            FurSculptor.Sheet arm = s.Loft(new BodyLoft
            {
                Sides = 14, CapRings = 2, StartCap = 0.15f, EndCap = 0.10f,
                Rings = new[]
                {
                    new BodySection(-0.01f, 0.178f, 0.180f),
                    new BodySection(0.10f, 0.198f, 0.196f),                 // the shoulder's cap
                    new BodySection(0.26f, 0.178f, 0.180f),
                    new BodySection(0.42f, 0.146f, 0.158f, 0f, -0.012f),    // the arm's own muscle, inside
                    new BodySection(0.58f, 0.128f, 0.136f),
                    new BodySection(0.70f, 0.124f, 0.126f),
                    new BodySection(0.78f, 0.122f, 0.122f),                 // elbow
                }
            }, Limb(0.05f, 0.44f, 0f));
            s.Settle();
            s.Locks(arm, 0.9f, 7, 0f, 1f, 0.24f, 0.17f, 0.022f, 1);
            s.Locks(arm, 2.6f, 9, 0.05f, 1.05f, 0.27f, 0.16f, 0.045f, 1);
            s.Locks(arm, 4.0f, 9, 0.05f, 1.05f, 0.25f, 0.14f, 0.045f, 1);
            s.Locks(arm, 6.0f, 10, 0f, 1f, 0.24f, 0.13f, 0.055f, 1);                   // over the elbow
            return s.Mesh;
        }

        // Thicker than the arm above it: what the lunge is made with. A fringe hangs off the outside of it
        private static BodyMesh Forearm()
        {
            var s = new FurSculptor(47);
            FurSculptor.Sheet arm = s.Loft(new BodyLoft
            {
                Sides = 14, CapRings = 2, StartCap = 0.11f, EndCap = 0.07f,
                Rings = new[]
                {
                    new BodySection(0f, 0.122f, 0.124f),
                    new BodySection(0.13f, 0.156f, 0.154f),
                    new BodySection(0.28f, 0.162f, 0.154f),
                    new BodySection(0.45f, 0.140f, 0.128f),
                    new BodySection(0.60f, 0.106f, 0.096f),
                    new BodySection(0.72f, 0.090f, 0.078f),                 // wrist
                    new BodySection(0.78f, 0.088f, 0.074f),
                }
            }, Limb(0.03f, 0.40f, 0.78f));
            s.Settle();
            s.Locks(arm, 2.6f, 5, -0.17f, 0.17f, 0.30f, 0.15f, 0.090f, 1);
            s.Locks(arm, 4.0f, 9, 0f, 1f, 0.26f, 0.14f, 0.055f, 1);
            s.Locks(arm, 5.4f, 5, -0.2f, 0.2f, 0.28f, 0.13f, 0.085f, 1);
            s.Locks(arm, 6.6f, 10, 0.03f, 1.03f, 0.22f, 0.11f, 0.055f, 1);             // over the wrist
            return s.Mesh;
        }

        private static BodyMesh Thigh()
        {
            var s = new FurSculptor(53);
            FurSculptor.Sheet leg = s.Loft(new BodyLoft
            {
                Sides = 12, CapRings = 2, StartCap = 0.17f, EndCap = 0.13f,
                Rings = new[]
                {
                    new BodySection(-0.02f, 0.195f, 0.205f),
                    new BodySection(0.12f, 0.226f, 0.236f, 0f, 0.010f),
                    new BodySection(0.30f, 0.208f, 0.220f, 0f, 0.012f),
                    new BodySection(0.48f, 0.168f, 0.180f, 0f, 0.008f),
                    new BodySection(0.64f, 0.138f, 0.148f),
                    new BodySection(0.75f, 0.134f, 0.142f),                 // knee
                }
            }, Limb(0.48f, 0.06f, 0f));
            s.Settle();
            s.Locks(leg, 2.7f, 10, 0f, 1f, 0.28f, 0.17f, 0.060f, 1);
            s.Locks(leg, 4.3f, 10, 0.05f, 1.05f, 0.27f, 0.15f, 0.055f, 1);
            s.Locks(leg, 5.8f, 10, 0f, 1f, 0.22f, 0.13f, 0.045f, 1);                   // over the knee
            return s.Mesh;
        }

        private static BodyMesh Shin()
        {
            var s = new FurSculptor(59);
            FurSculptor.Sheet leg = s.Loft(new BodyLoft
            {
                Sides = 12, CapRings = 2, StartCap = 0.13f, EndCap = 0.06f,
                Rings = new[]
                {
                    new BodySection(0f, 0.134f, 0.140f),
                    new BodySection(0.14f, 0.152f, 0.166f, 0f, -0.026f),    // calf
                    new BodySection(0.30f, 0.140f, 0.152f, 0f, -0.018f),
                    new BodySection(0.47f, 0.112f, 0.114f, 0f, -0.006f),
                    new BodySection(0.62f, 0.092f, 0.094f),
                    new BodySection(0.72f, 0.092f, 0.094f),                 // ankle
                }
            }, Limb(0.42f, 0.05f, 0.75f));
            s.Settle();
            s.Locks(leg, 3.0f, 9, 0f, 1f, 0.27f, 0.14f, 0.055f, 1);
            s.Locks(leg, 4.5f, 9, 0.05f, 1.05f, 0.26f, 0.13f, 0.060f, 1);
            s.Locks(leg, 5.7f, 11, 0f, 1f, 0.18f, 0.12f, 0.060f, 1);                   // over the instep and the heel
            return s.Mesh;
        }

        #endregion
    }
}
